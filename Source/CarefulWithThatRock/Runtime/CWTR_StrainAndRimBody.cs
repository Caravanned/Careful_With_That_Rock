using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using CarefulWithThatRock.Core;

namespace CarefulWithThatRock.Runtime
{
    public class HediffCompProperties_CWTR_StrainRecovery : HediffCompProperties
    {
        public float baseSeverityPerDay = -4.0f;
        public float restBonusMultiplier = 1.5f;

        public HediffCompProperties_CWTR_StrainRecovery()
        {
            compClass = typeof(HediffComp_CWTR_StrainRecovery);
        }
    }

    public class HediffComp_CWTR_StrainRecovery : HediffComp
    {
        private const int IntervalTicks = 250;

        public HediffCompProperties_CWTR_StrainRecovery Props
        {
            get { return (HediffCompProperties_CWTR_StrainRecovery)props; }
        }

        public override void CompPostTick(ref float severityAdjustment)
        {
            Pawn pawn = Pawn;
            if (pawn == null || !pawn.IsHashIntervalTick(IntervalTicks))
            {
                return;
            }

            HediffCompProperties_CWTR_StrainRecovery p = Props;
            float basePerDay = p != null ? p.baseSeverityPerDay : -4.0f;
            float restBonus = p != null ? p.restBonusMultiplier : 1.5f;

            float healMult = 1.0f;
            if (CWTR_ModContext.Snapshots != null)
            {
                SnapshotPayload snap = CWTR_ModContext.Snapshots.GetSnapshot(pawn);
                if (snap != null && snap.InjuryHealingRecoveryMult > 0.01f)
                {
                    healMult = snap.InjuryHealingRecoveryMult;
                }
            }

            float postureMult = 1.0f;
            try
            {
                if (!RestUtility.Awake(pawn) || RestUtility.InBed(pawn))
                {
                    postureMult = Math.Max(1.0f, restBonus);
                }
            }
            catch
            {
            }

            // 60000 ticks per day; IntervalTicks = 250 -> 250 / 60000 = 1 / 240 day
            float delta = (basePerDay * healMult * postureMult) * ((float)IntervalTicks / 60000.0f);
            severityAdjustment += delta;
        }
    }

    public static class CWTR_RimBodyBridge
    {
        private static bool _initialized;
        private static bool _available;
        private static Type _compPhysiqueType;
        private static Action<ThingComp, List<int>, float> _addPartFatigueDelegate;
        private static MethodInfo _restorePartFatigueMethod;
        private static bool _restorePatched;

        // RimBody upper-body / arm muscle group indices (pre-allocated to avoid per-call allocations).
        private static readonly List<int> UpperBodyPartIndices = new List<int> { 0, 1 };

        public static bool IsAvailable
        {
            get { return _available; }
        }

        public static void Initialize()
        {
            if (_initialized)
            {
                return;
            }
            _initialized = true;

            try
            {
                _compPhysiqueType = AccessTools.TypeByName("Maux36.Rimbody.CompPhysique");
                if (_compPhysiqueType == null)
                {
                    _compPhysiqueType = GenTypes.GetTypeInAnyAssembly("Maux36.Rimbody.CompPhysique");
                }
                if (_compPhysiqueType == null)
                {
                    return;
                }

                MethodInfo addFatigue = AccessTools.Method(
                    _compPhysiqueType,
                    "AddPartFatigue",
                    new Type[] { typeof(List<int>), typeof(float) });
                if (addFatigue != null)
                {
                    _addPartFatigueDelegate = (Action<ThingComp, List<int>, float>)Delegate.CreateDelegate(
                        typeof(Action<ThingComp, List<int>, float>),
                        null,
                        addFatigue,
                        false);
                }

                _restorePartFatigueMethod = AccessTools.Method(
                    _compPhysiqueType,
                    "RestorePartFatigue",
                    new Type[] { typeof(float) });

                _available = _addPartFatigueDelegate != null || _restorePartFatigueMethod != null;
            }
            catch (Exception ex)
            {
                CWTR_Debug.LogErrorOnce("CWTR RimBody bridge init warning: " + ex.Message, 8930101);
                _available = false;
            }
        }

        public static void ApplyHarmonyPatch(Harmony harmony)
        {
            if (harmony == null || _restorePatched)
            {
                return;
            }
            Initialize();
            if (_restorePartFatigueMethod == null)
            {
                return;
            }
            try
            {
                MethodInfo prefix = AccessTools.Method(typeof(CWTR_RimBodyBridge), "RestorePartFatigue_Prefix");
                if (prefix != null)
                {
                    harmony.Patch(_restorePartFatigueMethod, new HarmonyMethod(prefix), null);
                    _restorePatched = true;
                }
            }
            catch (Exception ex)
            {
                CWTR_Debug.LogErrorOnce("CWTR RimBody RestorePartFatigue patch warning: " + ex.Message, 8930102);
            }
        }

        public static ThingComp TryGetCompPhysique(Pawn pawn)
        {
            if (pawn == null || _compPhysiqueType == null || pawn.AllComps == null)
            {
                return null;
            }
            List<ThingComp> comps = pawn.AllComps;
            for (int i = 0; i < comps.Count; i++)
            {
                ThingComp c = comps[i];
                if (c != null && _compPhysiqueType.IsInstanceOfType(c))
                {
                    return c;
                }
            }
            return null;
        }

        public static void AddUpperBodyFatigue(ThingComp compPhysique, float fatigueAmount)
        {
            if (!_available || compPhysique == null || _addPartFatigueDelegate == null || fatigueAmount <= 0.0001f)
            {
                return;
            }
            try
            {
                _addPartFatigueDelegate(compPhysique, UpperBodyPartIndices, fatigueAmount);
            }
            catch (Exception ex)
            {
                CWTR_Debug.LogErrorOnce("CWTR RimBody AddPartFatigue error: " + ex.Message, 8930103);
            }
        }

        public static void RestorePartFatigue_Prefix(ThingComp __instance, ref float multiplier)
        {
            if (__instance == null || multiplier <= 0.0f)
            {
                return;
            }
            CWTR_Settings s = CWTR_ModContext.Settings;
            if (s == null || !s.enableRimBodyBridge || !s.rimBodyHealingSpeedRecovery)
            {
                return;
            }
            Pawn pawn = __instance.parent as Pawn;
            if (pawn == null || CWTR_ModContext.Snapshots == null)
            {
                return;
            }
            SnapshotPayload snap = CWTR_ModContext.Snapshots.GetSnapshot(pawn);
            if (snap != null && snap.InjuryHealingRecoveryMult > 0.01f && Math.Abs(snap.InjuryHealingRecoveryMult - 1.0f) > 0.001f)
            {
                multiplier *= snap.InjuryHealingRecoveryMult;
            }
        }
    }

    public static class CWTR_MuscleStrainUtility
    {
        private static bool _defsResolved;
        private static HediffDef _strainDef;
        private static HediffDef _pulledMuscleDef;

        public static HediffDef StrainDef
        {
            get
            {
                EnsureDefsResolved();
                return _strainDef;
            }
        }

        public static HediffDef PulledMuscleDef
        {
            get
            {
                EnsureDefsResolved();
                return _pulledMuscleDef;
            }
        }

        private static void EnsureDefsResolved()
        {
            if (_defsResolved)
            {
                return;
            }
            _defsResolved = true;
            _strainDef = DefDatabase<HediffDef>.GetNamedSilentFail("CWTR_MuscleStrain");
            _pulledMuscleDef = DefDatabase<HediffDef>.GetNamedSilentFail("CWTR_PulledMuscle");
        }

        public static void EvaluateFleshyManipulationLimbs(Pawn pawn, out float fleshyRatio, out BodyPartRecord[] eligibleParts)
        {
            fleshyRatio = 0.0f;
            eligibleParts = null;

            if (pawn == null || pawn.health == null || pawn.health.hediffSet == null || pawn.RaceProps == null || pawn.RaceProps.body == null)
            {
                return;
            }
            if (!pawn.RaceProps.Humanlike || pawn.RaceProps.IsMechanoid)
            {
                return;
            }

            List<BodyPartRecord> allParts = pawn.RaceProps.body.AllParts;
            if (allParts == null || allParts.Count == 0)
            {
                return;
            }

            HediffSet hediffSet = pawn.health.hediffSet;
            int totalManipLimbs = 0;
            List<BodyPartRecord> fleshyList = null;

            for (int i = 0; i < allParts.Count; i++)
            {
                BodyPartRecord part = allParts[i];
                if (part == null || part.def == null || part.def.tags == null)
                {
                    continue;
                }
                if (!IsPrimaryManipulationLimb(part))
                {
                    continue;
                }
                if (hediffSet.PartIsMissing(part))
                {
                    continue;
                }

                totalManipLimbs++;
                if (!IsPartOrAncestorSolidMechanical(hediffSet, part))
                {
                    if (fleshyList == null)
                    {
                        fleshyList = new List<BodyPartRecord>(2);
                    }
                    fleshyList.Add(part);
                }
            }

            if (totalManipLimbs <= 0 || fleshyList == null || fleshyList.Count == 0)
            {
                fleshyRatio = 0.0f;
                eligibleParts = null;
                return;
            }

            fleshyRatio = CWTR_Math.Clamp((float)fleshyList.Count / (float)totalManipLimbs, 0.0f, 1.0f);
            eligibleParts = fleshyList.ToArray();
        }

        private static bool IsPrimaryManipulationLimb(BodyPartRecord part)
        {
            List<BodyPartTagDef> tags = part.def.tags;
            for (int i = 0; i < tags.Count; i++)
            {
                BodyPartTagDef tag = tags[i];
                if (tag == BodyPartTagDefOf.ManipulationLimbCore || tag == BodyPartTagDefOf.ManipulationLimbSegment)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsPartOrAncestorSolidMechanical(HediffSet hediffSet, BodyPartRecord part)
        {
            BodyPartRecord cursor = part;
            while (cursor != null)
            {
                List<Hediff> hediffs = hediffSet.hediffs;
                for (int i = 0; i < hediffs.Count; i++)
                {
                    Hediff_AddedPart added = hediffs[i] as Hediff_AddedPart;
                    if (added != null && added.Part == cursor && added.def != null && added.def.addedPartProps != null && added.def.addedPartProps.solid)
                    {
                        return true;
                    }
                }
                cursor = cursor.parent;
            }
            return false;
        }

        public static void ApplyBatchedStrainAndMaybePullMuscle(
            Pawn shooter,
            float rawStrainDelta,
            int currentTick,
            CWTR_Settings settings,
            SnapshotPayload snap)
        {
            if (shooter == null || shooter.Dead || shooter.health == null || rawStrainDelta <= 0.0001f || settings == null || snap == null)
            {
                return;
            }
            if (snap.FleshyManipulationLimbRatio <= 0.001f)
            {
                return;
            }

            ICWTR_PawnSnapshotCache snapshots = CWTR_ModContext.Snapshots;
            if (snapshots == null)
            {
                return;
            }

            float flushedDelta;
            if (!snapshots.AccumulateAndTryFlushStrain(shooter, rawStrainDelta, currentTick, out flushedDelta))
            {
                return;
            }

            HediffDef sDef = StrainDef;
            if (sDef != null)
            {
                HealthUtility.AdjustSeverity(shooter, sDef, flushedDelta);
            }

            CompatLocks locks = CWTR_ModContext.Locks;
            if (settings.enableRimBodyBridge && locks != null && locks.HasRimBody && snap.CachedRimBodyComp != null)
            {
                // Scale RimBody fatigue proportionally to flushed strain and fleshy limb ratio.
                CWTR_RimBodyBridge.AddUpperBodyFatigue(snap.CachedRimBodyComp, flushedDelta * 8.0f * snap.FleshyManipulationLimbRatio);
            }

            if (!settings.enablePulledMuscleInjury || sDef == null)
            {
                return;
            }

            Hediff currentStrain = shooter.health.hediffSet != null
                ? shooter.health.hediffSet.GetFirstHediffOfDef(sDef)
                : null;
            if (currentStrain == null || currentStrain.Severity < 0.70f)
            {
                return;
            }

            BodyPartRecord[] fleshyParts = snap.EligibleFleshyManipulationParts;
            if (fleshyParts == null || fleshyParts.Length == 0)
            {
                return;
            }

            float chance = CWTR_Math.ComputePulledMuscleRiskChance(currentStrain.Severity, snap.FleshyManipulationLimbRatio);
            if (chance <= 0.0f || Rand.Value >= chance)
            {
                return;
            }

            HediffDef pulledDef = PulledMuscleDef;
            if (pulledDef == null)
            {
                return;
            }

            BodyPartRecord targetPart = fleshyParts[Rand.Range(0, fleshyParts.Length)];
            if (targetPart == null)
            {
                return;
            }

            // Option B: Direct Hediff_Injury via AddHediff — 100% immune to external TakeDamage / armor / stance patches.
            Hediff_Injury injury = HediffMaker.MakeHediff(pulledDef, shooter, targetPart) as Hediff_Injury;
            if (injury == null)
            {
                return;
            }
            injury.Severity = Rand.Range(1.5f, 3.0f);
            shooter.health.AddHediff(injury, targetPart);

            if (settings.showPulledMuscleMote && shooter.Spawned && shooter.Map != null)
            {
                MoteMaker.ThrowText(shooter.DrawPos, shooter.Map, "Pulled muscle!", new Color(0.95f, 0.70f, 0.35f), 2.1f);
            }
        }
    }
}
