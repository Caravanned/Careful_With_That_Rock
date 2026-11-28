using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;
using CarefulWithThatRock.Core;
using CarefulWithThatRock.Runtime;

namespace CarefulWithThatRock.Patches
{
    public static class Patch_ProjectileImpactDodge
    {
        public struct ImpactGuardState
        {
            public bool Pushed;
            public Projectile Previous;
        }

        [ThreadStatic]
        private static Projectile _activeImpactProjectile;

        private static readonly List<MethodInfo> _patchedImpactMethods = new List<MethodInfo>();
        private static bool _appliedLowPriority = true;
        private static readonly Func<Projectile, float> _getStartingTicksDelegate = CreateStartingTicksDelegate();

        public static void ApplyPatches(Harmony harmony, CWTR_Settings settings)
        {
            if (harmony == null)
            {
                return;
            }

            _patchedImpactMethods.Clear();
            bool useLow = settings == null || settings.lowImpactPatchPriority;
            _appliedLowPriority = useLow;
            int priority = useLow ? Priority.Low : Priority.Normal;

            Type[] impactSig = new Type[] { typeof(Thing), typeof(bool) };
            MethodInfo prefixMethod = AccessTools.Method(typeof(Patch_ProjectileImpactDodge), "Impact_Prefix");
            MethodInfo finalizerMethod = AccessTools.Method(typeof(Patch_ProjectileImpactDodge), "Impact_Finalizer");

            HashSet<MethodInfo> targets = new HashSet<MethodInfo>();
            MethodInfo baseImpact = AccessTools.Method(typeof(Projectile), "Impact", impactSig);
            if (baseImpact != null)
            {
                targets.Add(baseImpact);
            }

            List<Type> subclasses = GenTypes.AllSubclassesNonAbstract(typeof(Projectile));
            if (subclasses != null)
            {
                for (int i = 0; i < subclasses.Count; i++)
                {
                    Type sub = subclasses[i];
                    if (sub == null)
                    {
                        continue;
                    }
                    MethodInfo subImpact = sub.GetMethod(
                        "Impact",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly,
                        null,
                        impactSig,
                        null);
                    if (subImpact != null)
                    {
                        targets.Add(subImpact);
                    }
                }
            }

            foreach (MethodInfo target in targets)
            {
                HarmonyMethod prefix = new HarmonyMethod(prefixMethod);
                prefix.priority = priority;
                HarmonyMethod finalizer = new HarmonyMethod(finalizerMethod);
                harmony.Patch(target, prefix, null, null, finalizer);
                _patchedImpactMethods.Add(target);
            }
        }

        public static void RefreshImpactPriority(Harmony harmony, CWTR_Settings settings)
        {
            if (harmony == null || settings == null)
            {
                return;
            }
            bool wantLow = settings.lowImpactPatchPriority;
            if (wantLow == _appliedLowPriority)
            {
                return;
            }

            MethodInfo prefixMethod = AccessTools.Method(typeof(Patch_ProjectileImpactDodge), "Impact_Prefix");
            MethodInfo finalizerMethod = AccessTools.Method(typeof(Patch_ProjectileImpactDodge), "Impact_Finalizer");
            int newPriority = wantLow ? Priority.Low : Priority.Normal;

            for (int i = 0; i < _patchedImpactMethods.Count; i++)
            {
                MethodInfo target = _patchedImpactMethods[i];
                if (target == null)
                {
                    continue;
                }
                harmony.Unpatch(target, prefixMethod);
                harmony.Unpatch(target, finalizerMethod);
                HarmonyMethod prefix = new HarmonyMethod(prefixMethod);
                prefix.priority = newPriority;
                harmony.Patch(target, prefix, null, null, new HarmonyMethod(finalizerMethod));
            }
            _appliedLowPriority = wantLow;
        }

        public static bool Impact_Prefix(
            Projectile __instance,
            Thing hitThing,
            bool blockedByShield,
            bool ___landed,
            Vector3 ___origin,
            Vector3 ___destination,
            out ImpactGuardState __state)
        {
            __state = new ImpactGuardState();
            if (__instance == null)
            {
                return true;
            }

            if (ReferenceEquals(_activeImpactProjectile, __instance))
            {
                return true;
            }

            CompatLocks locks = CWTR_ModContext.Locks;
            if (locks != null && locks.CEStandby)
            {
                PushImpactGuard(__instance, ref __state);
                return true;
            }

            CWTR_Settings settings = CWTR_ModContext.Settings;
            if (settings == null)
            {
                PushImpactGuard(__instance, ref __state);
                return true;
            }

            long startTimestamp = (Prefs.DevMode && settings.showTelemetryHud) ? Stopwatch.GetTimestamp() : 0L;
            try
            {
                Pawn defender = hitThing as Pawn;
                bool isDestroyedOrLanded = __instance.Destroyed || !__instance.Spawned || ___landed;
                bool targetIsLivePawn = defender != null && !defender.Destroyed && !defender.Dead && defender.Spawned;

                if (isDestroyedOrLanded || !settings.enableProjectileDodging)
                {
                    PushImpactGuard(__instance, ref __state);
                    return true;
                }

                ProjectileProperties props = __instance.def != null ? __instance.def.projectile : null;
                ICWTR_FlightRegistry registry = CWTR_ModContext.FlightRegistry;
                ProjectileInstanceData projData = null;
                if (registry != null)
                {
                    registry.TryGetProjectileData(__instance, out projData);
                }

                float effectiveSpeed = ResolveEffectiveProjectileSpeed(__instance, props, projData, locks, ___origin, ___destination);
                bool isExplosive = (__instance is Projectile_Explosive)
                    || (__instance is Projectile_DoomsdayRocket)
                    || (__instance is Projectile_HellsphereCannon)
                    || (props != null && props.explosionRadius > 0.0f)
                    || (projData != null && projData.IsExplosive);

                // Ground-targeted explosive scan (hitThing == null): let nimble pawns dive clear before detonation!
                if (!targetIsLivePawn)
                {
                    if (isExplosive && settings.enableExplosiveDiveDodge && __instance.Map != null)
                    {
                        float expRad = props != null ? props.explosionRadius : 2.5f;
                        TryEvaluateGroundExplosiveDive(__instance, projData, locks, settings, effectiveSpeed, expRad);
                    }
                    PushImpactGuard(__instance, ref __state);
                    return true;
                }

                bool isSpecialExcluded = IsSpecialExcludedProjectile(__instance, props);

                bool isShieldBlocked = blockedByShield;
                if (!isShieldBlocked && settings.shieldResolvesBeforeDodge)
                {
                    isShieldBlocked = HasActiveAbsorbingShield(defender, __instance.DamageDef);
                }

                ICWTR_PawnSnapshotCache snapshots = CWTR_ModContext.Snapshots;
                SnapshotPayload snap = snapshots != null ? snapshots.GetSnapshot(defender) : null;

                bool isShambler = defender.IsShambler;
                bool incapacitatedOrImmobile = (snap == null)
                    || (!snap.CanAttemptDodge);

                int currentTick = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
                int lastDodgeTick = -1;
                int recentDodges = snapshots != null
                    ? snapshots.GetRecentDodgeCount(defender, currentTick, out lastDodgeTick)
                    : 0;

                bool isFriendlyFire = IsFriendlyFireShot(__instance, projData, defender);
                float ffBonus = (locks != null && locks.YieldFriendlyFireToExternal)
                    ? 0.0f
                    : settings.friendlyFireDodgeBonus;
                DodgeArbitrationMode arbMode = locks != null ? locks.DodgeArbitration : DodgeArbitrationMode.Full;

                float dodgeChance = 0.0f;
                if (!isSpecialExcluded && !isShieldBlocked && !incapacitatedOrImmobile && effectiveSpeed <= settings.undodgeableVelocityThreshold)
                {
                    int interceptCode = CWTR_CompanionCombatBridge.TryIntercept(__instance, defender, effectiveSpeed, isExplosive);
                    if (interceptCode > 0)
                    {
                        if (registry != null)
                        {
                            registry.UnregisterProjectile(__instance);
                        }
                        if (!__instance.Destroyed)
                        {
                            __instance.Destroy(DestroyMode.Vanish);
                        }
                        return false;
                    }

                    dodgeChance = CWTR_Math.ComputeDodgeChance(
                        snap.RawMoveSpeed,
                        snap.RawManip,
                        snap.RawSight,
                        snap.RawBodySize,
                        effectiveSpeed,
                        recentDodges,
                        snap.PreShotEvasion,
                        arbMode,
                        settings.baseDodgeChance,
                        settings.maxDodgeChance,
                        settings.burstFatigueDecay,
                        settings.useSightAwareness,
                        settings.sightFloor,
                        settings.sightCap,
                        isFriendlyFire,
                        ffBonus);

                    float cwtsBonus = CWTR_CompanionCombatBridge.GetExtraDodgeBonus(defender, effectiveSpeed);
                    if (cwtsBonus > 0.0f)
                    {
                        dodgeChance = CWTR_Math.Clamp(dodgeChance + cwtsBonus, 0.0f, settings.maxDodgeChance);
                    }
                    if (locks != null && locks.DiminishDodgeForPostImpactDeflect)
                    {
                        dodgeChance *= 0.50f;
                    }
                }

                float roll = Rand.Value;

                ImpactGateInput gateInput = new ImpactGateInput();
                gateInput.IsDestroyedOrLanded = isDestroyedOrLanded;
                gateInput.TargetIsLivePawn = targetIsLivePawn;
                gateInput.IsSpecialProjExcluded = isSpecialExcluded;
                gateInput.IsBlockedByShield = isShieldBlocked;
                gateInput.AlreadyDeflectedOrParried = false;
                gateInput.EffectiveProjSpeed = effectiveSpeed;
                gateInput.UndodgeableSpeedCeiling = settings.undodgeableVelocityThreshold;
                gateInput.DefenderIncapacitatedOrImmobile = incapacitatedOrImmobile;
                gateInput.DefenderHasStasisHediff = false; // Included in snap.CanAttemptDodge
                gateInput.IsShambler = isShambler;
                gateInput.AllowShamblersToDodge = settings.allowShamblersToDodge;
                gateInput.DodgeEnabled = settings.enableProjectileDodging;
                gateInput.ComputedDodgeChance = dodgeChance;
                gateInput.RandomRoll01 = roll;
                gateInput.IsExplosive = isExplosive;

                ImpactGateOutcome outcome = CWTR_StateMachineLogic.EvaluateImpactGates(gateInput);

                if (CWTR_Debug.Enabled(CWTR_DebugChannel.DodgeTrace))
                {
                    TraceDodgeEvaluation(__instance, defender, effectiveSpeed, gateInput, snap, recentDodges, isFriendlyFire, dodgeChance, roll, outcome);
                }

                if (outcome == ImpactGateOutcome.DodgedClean)
                {
                    if (snapshots != null)
                    {
                        snapshots.RecordDodge(defender, currentTick);
                    }
                    bool didSidestep = false;
                    if (settings.enableExplosiveDiveDodge && effectiveSpeed <= 45.0f)
                    {
                        didSidestep = CWTR_DiveDodgeUtility.TryExecuteSidestepOrDive(
                            defender, __instance.Position, false, settings, snapshots, snap, currentTick);
                    }
                    if (!didSidestep)
                    {
                        PlayDodgeFeedback(defender, settings);
                    }

                    if (registry != null)
                    {
                        registry.UnregisterProjectile(__instance);
                    }
                    if (!__instance.Destroyed)
                    {
                        __instance.Destroy(DestroyMode.Vanish);
                    }
                    return false;
                }

                if (outcome == ImpactGateOutcome.DodgedDirect_ExplosiveDetonates)
                {
                    if (snapshots != null)
                    {
                        snapshots.RecordDodge(defender, currentTick);
                    }
                    bool dived = CWTR_DiveDodgeUtility.TryExecuteSidestepOrDive(
                        defender, __instance.Position, true, settings, snapshots, snap, currentTick);
                    if (!dived)
                    {
                        PlayDodgeFeedback(defender, settings);
                    }

                    if (__instance is Projectile_Explosive || __instance is Projectile_DoomsdayRocket || __instance is Projectile_HellsphereCannon)
                    {
                        PushImpactGuard(__instance, ref __state);
                        return true;
                    }

                    TriggerFallbackTileExplosion(__instance, props);
                    if (registry != null)
                    {
                        registry.UnregisterProjectile(__instance);
                    }
                    if (!__instance.Destroyed)
                    {
                        __instance.Destroy(DestroyMode.Vanish);
                    }
                    return false;
                }

                PushImpactGuard(__instance, ref __state);
                return true;
            }
            catch (Exception ex)
            {
                CWTR_Debug.LogErrorOnce("CWTR Impact_Prefix error: " + ex.Message, 8920201);
                PushImpactGuard(__instance, ref __state);
                return true;
            }
            finally
            {
                if (startTimestamp != 0L)
                {
                    CWTR_Debug.RecordHookTiming(Stopwatch.GetTimestamp() - startTimestamp);
                }
            }
        }

        public static void Impact_Finalizer(ImpactGuardState __state)
        {
            if (__state.Pushed)
            {
                _activeImpactProjectile = __state.Previous;
            }
        }

        private static void PushImpactGuard(Projectile proj, ref ImpactGuardState state)
        {
            state.Previous = _activeImpactProjectile;
            state.Pushed = true;
            _activeImpactProjectile = proj;
        }

        private static float ResolveEffectiveProjectileSpeed(
            Projectile proj,
            ProjectileProperties props,
            ProjectileInstanceData projData,
            CompatLocks locks,
            Vector3 origin,
            Vector3 destination)
        {
            if (projData != null && projData.EffectiveSpeed > 0.0f)
            {
                return projData.EffectiveSpeed;
            }

            if (locks != null && (locks.SpeedOwner == SpeedOwnerMode.ExternalPassthrough_MuscleOnly || locks.SpeedOwner == SpeedOwnerMode.ExternalPassthrough_ReadOnly))
            {
                float dist = (origin - destination).magnitude;
                float startTicks = _getStartingTicksDelegate != null ? _getStartingTicksDelegate(proj) : 0.0f;
                if (dist > 0.01f && startTicks > 0.001f)
                {
                    return (dist / startTicks) * 100.0f;
                }
            }

            if (props != null)
            {
                float tilesPerTick = props.SpeedTilesPerTick;
                if (tilesPerTick > 0.0f)
                {
                    return tilesPerTick * 100.0f;
                }
                return Math.Max(1.0f, props.speed);
            }

            return 45.0f;
        }

        private static bool IsSpecialExcludedProjectile(Projectile proj, ProjectileProperties props)
        {
            if (props != null && props.speed >= 250.0f)
            {
                return true;
            }

            string projTypeName = proj.GetType().Name;
            if (!string.IsNullOrEmpty(projTypeName))
            {
                if (projTypeName.IndexOf("LaserBeam", StringComparison.OrdinalIgnoreCase) >= 0
                    || string.Equals(projTypeName, "Beam", StringComparison.OrdinalIgnoreCase)
                    || projTypeName.IndexOf("BeamProjectile", StringComparison.OrdinalIgnoreCase) >= 0
                    || projTypeName.IndexOf("Expandable", StringComparison.OrdinalIgnoreCase) >= 0
                    || projTypeName.IndexOf("FlameThrower", StringComparison.OrdinalIgnoreCase) >= 0
                    || projTypeName.IndexOf("Projectile_Healing", StringComparison.OrdinalIgnoreCase) >= 0
                    || projTypeName.IndexOf("AbilityProjectile", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            ThingDef eqDef = proj.EquipmentDef;
            if (eqDef != null)
            {
                WeaponClassificationRecord rec = CWTR_ModContext.GetRecord(eqDef);
                if (rec != null && (rec.HasTrait(WeaponTraitFlags.HitscanOrBeam) || rec.HasTrait(WeaponTraitFlags.FlameOrSpray)))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasActiveAbsorbingShield(Pawn defender, DamageDef dmgDef)
        {
            if (defender == null || defender.apparel == null || dmgDef == null)
            {
                return false;
            }
            if (dmgDef.ignoreShields || (!dmgDef.isRanged && !dmgDef.isExplosive))
            {
                return false;
            }

            List<Apparel> worn = defender.apparel.WornApparel;
            if (worn == null)
            {
                return false;
            }
            for (int i = 0; i < worn.Count; i++)
            {
                Apparel app = worn[i];
                if (app == null)
                {
                    continue;
                }
                CompShield shield = app.GetComp<CompShield>();
                if (shield != null && shield.ShieldState == ShieldState.Active)
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsFriendlyFireShot(Projectile proj, ProjectileInstanceData projData, Pawn defender)
        {
            Faction defFaction = defender.Faction;
            if (defFaction == null)
            {
                return false;
            }

            Thing launcher = proj.Launcher;
            Faction atkFaction = launcher != null ? launcher.Faction : null;
            if (atkFaction != null)
            {
                return !atkFaction.HostileTo(defFaction);
            }

            if (projData != null && projData.LauncherWasAlliedOrPlayer)
            {
                return defFaction == Faction.OfPlayer || !defFaction.HostileTo(Faction.OfPlayer);
            }

            return false;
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

        private static void PlayDodgeFeedback(Pawn defender, CWTR_Settings settings)
        {
            if (defender == null || defender.Map == null)
            {
                return;
            }
            if (settings.showDodgedFloatingText)
            {
                string label = SafeTranslate("CWTR_DodgedMote", "Dodged");
                MoteMaker.ThrowText(defender.DrawPos, defender.Map, label, 1.9f);
            }
            if (settings.playDodgeMissSound && SoundDefOf.Pawn_Melee_Punch_Miss != null)
            {
                SoundDefOf.Pawn_Melee_Punch_Miss.PlayOneShot(new TargetInfo(defender.Position, defender.Map, false));
            }
        }

        private static void TriggerFallbackTileExplosion(Projectile proj, ProjectileProperties props)
        {
            if (proj == null || proj.Map == null || props == null || props.explosionRadius <= 0.0f)
            {
                return;
            }
            GenExplosion.DoExplosion(
                proj.Position,
                proj.Map,
                props.explosionRadius,
                proj.DamageDef,
                proj.Launcher,
                proj.DamageAmount,
                proj.ArmorPenetration,
                props.soundExplode,
                proj.EquipmentDef,
                proj.def,
                null,
                props.postExplosionSpawnThingDef,
                props.postExplosionSpawnChance,
                props.postExplosionSpawnThingCount,
                props.postExplosionGasType,
                null,
                255,
                props.applyDamageToExplosionCellsNeighbors,
                props.preExplosionSpawnThingDef,
                props.preExplosionSpawnChance,
                props.preExplosionSpawnThingCount,
                props.explosionChanceToStartFire,
                props.explosionDamageFalloff,
                null,
                null,
                null,
                props.doExplosionVFX,
                proj.DamageDef != null ? proj.DamageDef.expolosionPropagationSpeed : 1.0f,
                0.0f,
                true,
                props.postExplosionSpawnThingDefWater,
                props.screenShakeFactor,
                null,
                null,
                props.postExplosionSpawnSingleThingDef,
                props.preExplosionSpawnSingleThingDef);
        }

        private static void TraceDodgeEvaluation(
            Projectile proj,
            Pawn defender,
            float effectiveSpeed,
            ImpactGateInput input,
            SnapshotPayload snap,
            int recentDodges,
            bool isFriendlyFire,
            float dodgeChance,
            float roll,
            ImpactGateOutcome outcome)
        {
            string projName = proj.def != null ? proj.def.defName : "?";
            string shooterName = proj.Launcher != null ? proj.Launcher.LabelShort : "?";
            string targetName = defender != null ? defender.LabelShort : "?";
            float move = snap != null ? snap.RawMoveSpeed : 0.0f;
            float manip = snap != null ? snap.RawManip : 0.0f;
            float sight = snap != null ? snap.RawSight : 0.0f;
            float bodySize = snap != null ? snap.RawBodySize : 1.0f;
            float preEvasion = snap != null ? snap.PreShotEvasion : 0.0f;

            CWTR_Debug.Log(
                CWTR_DebugChannel.DodgeTrace,
                string.Format(
                    "Proj={0} Shooter={1} Target={2} P_eff={3:F1} Gates=[G1:{4} G2:{5} G3:{6} G5:{7} G6:{8}] Stats=[move={9:F2} manip={10:F2} sight={11:F2} size={12:F2} fat={13} preEv={14:F2} ff={15}] Chance={16:P1} Roll={17:F3} -> {18}",
                    projName,
                    shooterName,
                    targetName,
                    effectiveSpeed,
                    (!input.IsDestroyedOrLanded && input.TargetIsLivePawn) ? "OK" : "STOP",
                    !input.IsSpecialProjExcluded ? "OK" : "EXCL",
                    !input.IsBlockedByShield ? "OK" : "SHIELD",
                    (input.DodgeEnabled && input.EffectiveProjSpeed <= input.UndodgeableSpeedCeiling) ? "OK" : "FAST",
                    (!input.DefenderIncapacitatedOrImmobile && (!input.IsShambler || input.AllowShamblersToDodge)) ? "OK" : "INCAP",
                    move,
                    manip,
                    sight,
                    bodySize,
                    recentDodges,
                    preEvasion,
                    isFriendlyFire,
                    dodgeChance,
                    roll,
                    outcome));
        }

        private static void TryEvaluateGroundExplosiveDive(
            Projectile proj,
            ProjectileInstanceData projData,
            CompatLocks locks,
            CWTR_Settings settings,
            float effectiveSpeed,
            float explosionRadius)
        {
            if (proj == null || proj.Map == null || effectiveSpeed > settings.undodgeableVelocityThreshold)
            {
                return;
            }
            ICWTR_PawnSnapshotCache snapshots = CWTR_ModContext.Snapshots;
            if (snapshots == null)
            {
                return;
            }

            Map map = proj.Map;
            IntVec3 center = proj.Position;
            float scanRadius = Math.Min(3.5f, Math.Max(1.2f, explosionRadius + 0.5f));
            int currentTick = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            DodgeArbitrationMode arbMode = locks != null ? locks.DodgeArbitration : DodgeArbitrationMode.Full;
            float ffBonus = (locks != null && locks.YieldFriendlyFireToExternal) ? 0.0f : settings.friendlyFireDodgeBonus;

            List<Pawn> candidates = new List<Pawn>(4);
            foreach (IntVec3 cell in GenRadial.RadialCellsAround(center, scanRadius, true))
            {
                if (!cell.InBounds(map)) continue;
                List<Thing> things = cell.GetThingList(map);
                if (things == null) continue;
                for (int i = 0; i < things.Count; i++)
                {
                    Pawn p = things[i] as Pawn;
                    if (p != null && !p.Dead && !p.Downed && p.Spawned && !candidates.Contains(p))
                    {
                        candidates.Add(p);
                        if (candidates.Count >= 8) break;
                    }
                }
                if (candidates.Count >= 8) break;
            }

            for (int i = 0; i < candidates.Count; i++)
            {
                Pawn p = candidates[i];
                if (p.IsShambler && !settings.allowShamblersToDodge) continue;
                SnapshotPayload snap = snapshots.GetSnapshot(p);
                if (snap == null || !snap.CanAttemptDodge) continue;
                if (settings.shieldResolvesBeforeDodge && HasActiveAbsorbingShield(p, proj.DamageDef)) continue;

                int lastDive = snapshots.GetLastDiveTick(p);
                if (currentTick >= lastDive && (currentTick - lastDive) < 180) continue;

                int lastDodgeTick;
                int recentDodges = snapshots.GetRecentDodgeCount(p, currentTick, out lastDodgeTick);
                bool isFriendlyFire = IsFriendlyFireShot(proj, projData, p);

                float chance = CWTR_Math.ComputeDodgeChance(
                    snap.RawMoveSpeed,
                    snap.RawManip,
                    snap.RawSight,
                    snap.RawBodySize,
                    effectiveSpeed,
                    recentDodges,
                    snap.PreShotEvasion,
                    arbMode,
                    settings.baseDodgeChance,
                    settings.maxDodgeChance,
                    settings.burstFatigueDecay,
                    settings.useSightAwareness,
                    settings.sightFloor,
                    settings.sightCap,
                    isFriendlyFire,
                    ffBonus);

                float cwtsBonus = CWTR_CompanionCombatBridge.GetExtraDodgeBonus(p, effectiveSpeed);
                if (cwtsBonus > 0.0f)
                {
                    chance = CWTR_Math.Clamp(chance + cwtsBonus, 0.0f, settings.maxDodgeChance);
                }

                if (chance > 0.0f && Rand.Value < chance)
                {
                    if (CWTR_DiveDodgeUtility.TryExecuteSidestepOrDive(p, center, true, settings, snapshots, snap, currentTick))
                    {
                        snapshots.RecordDodge(p, currentTick);
                    }
                }
            }
        }

        private static string SafeTranslate(string key, string fallback)
        {
            try
            {
                if (!string.IsNullOrEmpty(key) && LanguageDatabase.activeLanguage != null && Translator.CanTranslate(key))
                {
                    return key.Translate();
                }
            }
            catch
            {
            }
            return fallback;
        }

        private static Func<Projectile, float> CreateStartingTicksDelegate()
        {
            try
            {
                MethodInfo getter = AccessTools.PropertyGetter(typeof(Projectile), "StartingTicksToImpact");
                if (getter == null)
                {
                    return null;
                }
                DynamicMethod dm = new DynamicMethod(
                    "CWTR_GetStartingTicksToImpact",
                    typeof(float),
                    new Type[] { typeof(Projectile) },
                    typeof(Projectile),
                    true);
                ILGenerator il = dm.GetILGenerator();
                il.Emit(OpCodes.Ldarg_0);
                il.Emit(OpCodes.Callvirt, getter);
                il.Emit(OpCodes.Ret);
                return (Func<Projectile, float>)dm.CreateDelegate(typeof(Func<Projectile, float>));
            }
            catch
            {
                return null;
            }
        }
    }
}
