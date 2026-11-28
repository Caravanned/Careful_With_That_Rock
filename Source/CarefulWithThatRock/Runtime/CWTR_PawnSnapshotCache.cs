using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;
using RimWorld;
using Verse;
using CarefulWithThatRock.Core;

namespace CarefulWithThatRock.Runtime
{
    public sealed class CWTR_PawnSnapshotCache : ICWTR_PawnSnapshotCache
    {
        private const int SnapshotTtlTicks = 20;
        private const long PausedTtlMs = 250L;
        private const int DodgeDecayWindowTicks = 60;
        private const int MaxMemoizedBodySizes = 512;
        private const float StrainFlushThreshold = 0.03f;
        private const int StrainFlushIntervalTicks = 15;
        private const int CoverCheckTtlTicks = 30;

        private sealed class Entry
        {
            public readonly object DodgeLock = new object();
            public readonly object StrainLock = new object();
            public SnapshotPayload Payload;
            public int LastDodgeTick = -1;
            public int RecentDodgeCount = 0;

            public float PendingStrainDelta = 0.0f;
            public int LastStrainFlushTick = -1;

            public int RecoilWindowStartTick = -1;
            public float RecoilWindowUsed = 0.0f;

            public IntVec3 LastCoverCell = IntVec3.Invalid;
            public int LastCoverCheckTick = -1;
            public bool CachedBracedInCover = false;
            public int LastDiveTick = -9999;
        }

        private struct BodySizeFactors
        {
            public float BodySizeDmg;
            public float BodySizeRng;
        }

        private static readonly SnapshotPayload NeutralNullPayload = CreateNeutralPayload(-1, 0L, 1, 0, 0);

        private readonly ConditionalWeakTable<Pawn, Entry> _table = new ConditionalWeakTable<Pawn, Entry>();
        private readonly object _powLock = new object();
        private readonly Dictionary<int, BodySizeFactors> _powMemo = new Dictionary<int, BodySizeFactors>();
        private int _cacheGeneration = 1;

        public CWTR_PawnSnapshotCache()
        {
        }

        public SnapshotPayload GetSnapshot(Pawn pawn)
        {
            return GetSnapshot(pawn, false);
        }

        public SnapshotPayload GetSnapshot(Pawn pawn, bool forceRefresh)
        {
            if (pawn == null)
            {
                return NeutralNullPayload;
            }

            Entry entry = _table.GetOrCreateValue(pawn);
            int currentTick = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            bool isPaused = Find.TickManager != null && Find.TickManager.Paused;
            long nowMs = GetWallClockMs();
            int settingsGen = CWTR_ModContext.SettingsGenerationId;
            int cacheGen = Volatile.Read(ref _cacheGeneration);
            int weaponDefHash = ComputePrimaryWeaponHash(pawn);

            SnapshotPayload current = Volatile.Read(ref entry.Payload);
            if (!forceRefresh
                && current != null
                && current.CachedTick >= 0
                && current.SettingsGen == settingsGen
                && current.CacheGeneration == cacheGen
                && current.WeaponDefHash == weaponDefHash)
            {
                bool freshByTime = isPaused
                    ? (nowMs >= current.CachedWallClockMs && (nowMs - current.CachedWallClockMs) < PausedTtlMs)
                    : (currentTick >= current.CachedTick && (currentTick - current.CachedTick) < SnapshotTtlTicks);

                if (freshByTime)
                {
                    CWTR_Debug.RecordSnapshotHit();
                    return current;
                }
            }

            CWTR_Debug.RecordSnapshotMiss();
            SnapshotPayload fresh = BuildPayload(pawn, currentTick, nowMs, cacheGen, settingsGen, weaponDefHash);
            Volatile.Write(ref entry.Payload, fresh);

            if (CWTR_Debug.Enabled(CWTR_DebugChannel.StatCache))
            {
                CWTR_Debug.Log(
                    CWTR_DebugChannel.StatCache,
                    string.Format(
                        "Snapshot rebuilt for {0}: eligible={1}, dodge={2}, M={3:F2}, D={4:F2}, B={5:F2}, tick={6}",
                        pawn.LabelShortCap,
                        fresh.IsScalingEligiblePawn,
                        fresh.CanAttemptDodge,
                        fresh.RawManip,
                        fresh.RawMeleeDamage,
                        fresh.RawBodySize,
                        currentTick));
            }

            return fresh;
        }

        public void InvalidatePawn(Pawn pawn)
        {
            if (pawn == null)
            {
                return;
            }
            Entry entry;
            if (_table.TryGetValue(pawn, out entry))
            {
                Volatile.Write(
                    ref entry.Payload,
                    CreateNeutralPayload(-1, 0L, Volatile.Read(ref _cacheGeneration), CWTR_ModContext.SettingsGenerationId, 0));
            }
        }

        public void InvalidateAll()
        {
            Interlocked.Increment(ref _cacheGeneration);
        }

        public int GetRecentDodgeCount(Pawn pawn, int currentTick, out int lastDodgeTick)
        {
            if (pawn == null)
            {
                lastDodgeTick = -1;
                return 0;
            }
            Entry entry;
            if (!_table.TryGetValue(pawn, out entry))
            {
                lastDodgeTick = -1;
                return 0;
            }
            lock (entry.DodgeLock)
            {
                if (entry.LastDodgeTick < 0 || currentTick < entry.LastDodgeTick || (currentTick - entry.LastDodgeTick) >= DodgeDecayWindowTicks)
                {
                    entry.RecentDodgeCount = 0;
                    lastDodgeTick = entry.LastDodgeTick;
                    return 0;
                }
                lastDodgeTick = entry.LastDodgeTick;
                return entry.RecentDodgeCount;
            }
        }

        public void RecordDodge(Pawn pawn, int currentTick)
        {
            if (pawn == null)
            {
                return;
            }
            Entry entry = _table.GetOrCreateValue(pawn);
            lock (entry.DodgeLock)
            {
                if (entry.LastDodgeTick < 0 || currentTick < entry.LastDodgeTick || (currentTick - entry.LastDodgeTick) >= DodgeDecayWindowTicks)
                {
                    entry.RecentDodgeCount = 1;
                }
                else
                {
                    entry.RecentDodgeCount++;
                }
                entry.LastDodgeTick = currentTick;
            }
        }

        public bool AccumulateAndTryFlushStrain(Pawn pawn, float strainDelta, int currentTick, out float flushedDelta)
        {
            flushedDelta = 0.0f;
            if (pawn == null || strainDelta <= 0.0f)
            {
                return false;
            }
            Entry entry = _table.GetOrCreateValue(pawn);
            lock (entry.StrainLock)
            {
                entry.PendingStrainDelta += strainDelta;
                bool intervalElapsed = entry.LastStrainFlushTick < 0
                    || currentTick < entry.LastStrainFlushTick
                    || (currentTick - entry.LastStrainFlushTick) >= StrainFlushIntervalTicks;
                if (entry.PendingStrainDelta >= StrainFlushThreshold || (intervalElapsed && entry.PendingStrainDelta > 0.001f))
                {
                    flushedDelta = entry.PendingStrainDelta;
                    entry.PendingStrainDelta = 0.0f;
                    entry.LastStrainFlushTick = currentTick;
                    return true;
                }
                return false;
            }
        }

        public bool CheckAndReserveRecoilBudget(Pawn pawn, float requestedDelta, float maxPerSecond, int currentTick, out float grantedDelta)
        {
            grantedDelta = 0.0f;
            if (pawn == null || requestedDelta <= 0.0f)
            {
                return false;
            }
            if (maxPerSecond <= 0.0f)
            {
                grantedDelta = requestedDelta;
                return true;
            }
            Entry entry = _table.GetOrCreateValue(pawn);
            lock (entry.StrainLock)
            {
                if (entry.RecoilWindowStartTick < 0 || currentTick < entry.RecoilWindowStartTick || (currentTick - entry.RecoilWindowStartTick) >= 60)
                {
                    entry.RecoilWindowStartTick = currentTick;
                    entry.RecoilWindowUsed = 0.0f;
                }
                float remaining = maxPerSecond - entry.RecoilWindowUsed;
                if (remaining <= 0.0001f)
                {
                    return false;
                }
                grantedDelta = requestedDelta <= remaining ? requestedDelta : remaining;
                entry.RecoilWindowUsed += grantedDelta;
                return grantedDelta > 0.0001f;
            }
        }

        public bool GetCachedBracedInCover(Pawn pawn, int currentTick)
        {
            if (pawn == null || !pawn.Spawned || pawn.Map == null)
            {
                return false;
            }
            Entry entry = _table.GetOrCreateValue(pawn);
            IntVec3 pos = pawn.Position;
            if (entry.LastCoverCell == pos
                && entry.LastCoverCheckTick >= 0
                && currentTick >= entry.LastCoverCheckTick
                && (currentTick - entry.LastCoverCheckTick) < CoverCheckTtlTicks)
            {
                return entry.CachedBracedInCover;
            }

            bool braced = false;
            Map map = pawn.Map;
            IntVec3[] dirs = GenAdj.CardinalDirections;
            for (int i = 0; i < dirs.Length; i++)
            {
                IntVec3 c = pos + dirs[i];
                if (!c.InBounds(map))
                {
                    continue;
                }
                Building edifice = c.GetEdifice(map);
                if (edifice != null && edifice.def != null && edifice.def.Fillage != FillCategory.None)
                {
                    braced = true;
                    break;
                }
            }

            entry.LastCoverCell = pos;
            entry.LastCoverCheckTick = currentTick;
            entry.CachedBracedInCover = braced;
            return braced;
        }

        public int GetLastDiveTick(Pawn pawn)
        {
            if (pawn == null) return -9999;
            Entry entry;
            if (!_table.TryGetValue(pawn, out entry)) return -9999;
            lock (entry.DodgeLock)
            {
                return entry.LastDiveTick;
            }
        }

        public void SetLastDiveTick(Pawn pawn, int tick)
        {
            if (pawn == null) return;
            Entry entry = _table.GetOrCreateValue(pawn);
            lock (entry.DodgeLock)
            {
                entry.LastDiveTick = tick;
            }
        }

        private static int ComputePrimaryWeaponHash(Pawn pawn)
        {
            if (pawn.equipment == null)
            {
                return 0;
            }
            ThingWithComps primary = pawn.equipment.Primary;
            if (primary == null || primary.def == null)
            {
                return 0;
            }
            return primary.def.shortHash != 0 ? (int)primary.def.shortHash : primary.def.GetHashCode();
        }

        private SnapshotPayload BuildPayload(
            Pawn pawn,
            int currentTick,
            long wallClockMs,
            int cacheGen,
            int settingsGen,
            int weaponDefHash)
        {
            SnapshotPayload payload = CreateNeutralPayload(currentTick, wallClockMs, cacheGen, settingsGen, weaponDefHash);

            bool isVehicle = IsVehiclePawn(pawn);
            RaceProperties race = pawn.RaceProps;
            bool isHumanlike = race != null && race.Humanlike && !isVehicle;
            bool isMechOrVehicle = isVehicle || race == null || race.IsMechanoid || (!race.Humanlike && !race.Animal);
            payload.IsMechanoidOrVehicle = isMechOrVehicle;

            bool invalidBody = pawn.Destroyed
                || !pawn.Spawned
                || pawn.Dead
                || pawn.health == null
                || pawn.health.capacities == null;

            if (invalidBody || isVehicle || race == null)
            {
                payload.IsScalingEligiblePawn = false;
                payload.CanAttemptDodge = false;
                return payload;
            }

            float rawManip = SanitizeNonNegative(pawn.health.capacities.GetLevel(PawnCapacityDefOf.Manipulation), 0.0f);
            float rawMoving = SanitizeNonNegative(pawn.health.capacities.GetLevel(PawnCapacityDefOf.Moving), 0.0f);
            float rawSight = SanitizeNonNegative(pawn.health.capacities.GetLevel(PawnCapacityDefOf.Sight), 0.0f);
            float rawConsc = SanitizeNonNegative(pawn.health.capacities.GetLevel(PawnCapacityDefOf.Consciousness), 0.0f);

            float rawBodySize = Math.Max(0.05f, SanitizeNonNegative(pawn.BodySize, 1.0f));
            float rawMeleeDmg = Math.Max(0.01f, SanitizeNonNegative(SafeGetStat(pawn, StatDefOf.MeleeDamageFactor, 1.0f), 1.0f));
            float rawMoveSpeed = SanitizeNonNegative(SafeGetStat(pawn, StatDefOf.MoveSpeed, 0.0f), 0.0f);

            payload.RawBodySize = rawBodySize;
            payload.RawManip = rawManip;
            payload.RawMeleeDamage = rawMeleeDmg;
            payload.RawMoveSpeed = rawMoveSpeed;
            payload.RawSight = rawSight;
            payload.RawMovingCapacity = rawMoving;
            payload.RawConsciousness = rawConsc;

            if (pawn.skills != null)
            {
                SkillRecord meleeRec = pawn.skills.GetSkill(SkillDefOf.Melee);
                SkillRecord shootRec = pawn.skills.GetSkill(SkillDefOf.Shooting);
                payload.RawMeleeSkill = meleeRec != null ? meleeRec.Level : 6;
                payload.RawShootingSkill = shootRec != null ? shootRec.Level : 6;
            }
            else
            {
                payload.RawMeleeSkill = 6;
                payload.RawShootingSkill = 6;
            }

            bool scalingEligible = isHumanlike && pawn.skills != null;
            payload.IsScalingEligiblePawn = scalingEligible;

            if (scalingEligible)
            {
                CWTR_Settings settings = CWTR_ModContext.Settings ?? new CWTR_Settings();
                payload.ManipMult = CWTR_Math.ComputeManipulationMult(rawManip, settings.manipSoftCap, settings.manipSoftSlope, settings.manipHardCap);
                payload.MeleeSkillMult = CWTR_Math.ComputeMeleeSkillMult(payload.RawMeleeSkill);
                payload.MeleeDamageMult = CWTR_Math.ComputeMeleeDamageMult(
                    rawMeleeDmg,
                    settings.meleeDmgSoftCap,
                    settings.meleeDmgSoftSlope,
                    settings.meleeDmgHardCap);

                float bDmg;
                float bRng;
                GetMemoizedBodySizeFactors(rawBodySize, out bDmg, out bRng);
                payload.BodySizeDmg = bDmg;
                payload.BodySizeRng = bRng;
            }

            bool stunned = pawn.stances != null && pawn.stances.stunner != null && pawn.stances.stunner.Stunned;
            bool awake = SafeAwake(pawn);
            bool inBed = SafeInBed(pawn);
            bool hasStasis = CWTR_CompatEnvironment.HasStasisHediff(pawn);

            payload.CanAttemptDodge = !pawn.Dead
                && !pawn.Downed
                && pawn.Spawned
                && awake
                && !inBed
                && !stunned
                && rawMoving >= 0.15f
                && rawConsc >= 0.30f
                && rawMoveSpeed >= 0.50f
                && !hasStasis;

            if (payload.CanAttemptDodge)
            {
                payload.PreShotEvasion = CWTR_CompatEnvironment.GetPreShotEvasion(pawn);
            }

            CompatLocks locks = CWTR_ModContext.Locks;
            if (locks != null && locks.HasHoldBack && isHumanlike)
            {
                payload.HoldBackNonLethalActive = CWTR_CompatEnvironment.IsHoldBackActive(pawn);
            }

            if (isHumanlike)
            {
                float healFactor = Math.Max(0.05f, SanitizeNonNegative(SafeGetStat(pawn, StatDefOf.InjuryHealingFactor, 1.0f), 1.0f));
                payload.InjuryHealingRecoveryMult = CWTR_Math.ComputeInjuryHealingRecoveryMult(healFactor);

                float fleshyRatio;
                BodyPartRecord[] fleshyParts;
                CWTR_MuscleStrainUtility.EvaluateFleshyManipulationLimbs(pawn, out fleshyRatio, out fleshyParts);
                payload.FleshyManipulationLimbRatio = fleshyRatio;
                payload.EligibleFleshyManipulationParts = fleshyParts;

                if (locks != null && locks.HasRimBody)
                {
                    payload.CachedRimBodyComp = CWTR_RimBodyBridge.TryGetCompPhysique(pawn);
                }
            }

            return payload;
        }

        private void GetMemoizedBodySizeFactors(float bodySize, out float bDmg, out float bRng)
        {
            if (Math.Abs(bodySize - 1.0f) < 0.001f)
            {
                bDmg = 1.0f;
                bRng = 1.0f;
                return;
            }

            int key = (int)Math.Round(bodySize * 1000.0f);
            lock (_powLock)
            {
                BodySizeFactors cached;
                if (_powMemo.TryGetValue(key, out cached))
                {
                    bDmg = cached.BodySizeDmg;
                    bRng = cached.BodySizeRng;
                    return;
                }
            }

            bDmg = CWTR_Math.ComputeBodySizeDmg(bodySize);
            bRng = CWTR_Math.ComputeBodySizeRng(bodySize);

            lock (_powLock)
            {
                if (_powMemo.Count < MaxMemoizedBodySizes && !_powMemo.ContainsKey(key))
                {
                    BodySizeFactors f = new BodySizeFactors();
                    f.BodySizeDmg = bDmg;
                    f.BodySizeRng = bRng;
                    _powMemo[key] = f;
                }
            }
        }

        private static bool SafeAwake(Pawn pawn)
        {
            try
            {
                return RestUtility.Awake(pawn);
            }
            catch
            {
                return false;
            }
        }

        private static bool SafeInBed(Pawn pawn)
        {
            try
            {
                return RestUtility.InBed(pawn);
            }
            catch
            {
                return false;
            }
        }

        private static bool IsVehiclePawn(Pawn pawn)
        {
            string typeName = pawn.GetType().FullName;
            if (string.IsNullOrEmpty(typeName))
            {
                return false;
            }
            return typeName.IndexOf("Vehicle", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static float SafeGetStat(Pawn pawn, StatDef stat, float fallback)
        {
            if (stat == null)
            {
                return fallback;
            }
            try
            {
                return pawn.GetStatValue(stat, true, -1);
            }
            catch
            {
                return fallback;
            }
        }

        private static float SanitizeNonNegative(float val, float fallback)
        {
            if (float.IsNaN(val) || float.IsInfinity(val))
            {
                return fallback;
            }
            return val < 0.0f ? 0.0f : val;
        }

        private static long GetWallClockMs()
        {
            long freq = Stopwatch.Frequency;
            if (freq <= 0L)
            {
                return 0L;
            }
            return (Stopwatch.GetTimestamp() * 1000L) / freq;
        }

        private static SnapshotPayload CreateNeutralPayload(
            int cachedTick,
            long wallClockMs,
            int cacheGen,
            int settingsGen,
            int weaponDefHash)
        {
            SnapshotPayload payload = new SnapshotPayload();
            payload.CachedTick = cachedTick;
            payload.CachedWallClockMs = wallClockMs;
            payload.CacheGeneration = cacheGen;
            payload.SettingsGen = settingsGen;
            payload.WeaponDefHash = weaponDefHash;
            payload.IsScalingEligiblePawn = false;
            payload.IsMechanoidOrVehicle = false;
            payload.ManipMult = 1.0f;
            payload.MeleeSkillMult = 1.0f;
            payload.MeleeDamageMult = 1.0f;
            payload.BodySizeDmg = 1.0f;
            payload.BodySizeRng = 1.0f;
            payload.RawBodySize = 1.0f;
            payload.RawManip = 1.0f;
            payload.RawMeleeDamage = 1.0f;
            payload.RawMeleeSkill = 6;
            payload.RawShootingSkill = 6;
            payload.RawMoveSpeed = 0.0f;
            payload.RawSight = 1.0f;
            payload.RawMovingCapacity = 0.0f;
            payload.RawConsciousness = 0.0f;
            payload.CanAttemptDodge = false;
            payload.PreShotEvasion = 0.0f;
            payload.HoldBackNonLethalActive = false;
            payload.FleshyManipulationLimbRatio = 0.0f;
            payload.EligibleFleshyManipulationParts = null;
            payload.InjuryHealingRecoveryMult = 1.0f;
            payload.CachedRimBodyComp = null;
            return payload;
        }
    }
}
