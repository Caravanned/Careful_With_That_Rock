using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using CarefulWithThatRock.Core;
using CarefulWithThatRock.Runtime;
using LudeonTK;
using RimWorld;
using UnityEngine;
using Verse;

namespace CarefulWithThatRock.Diagnostics
{
    /// <summary>
    /// Summary of an automated self-test / invariant run usable both in-game and from the Mod Menu.
    /// </summary>
    public sealed class CWTR_SelfTestSummary
    {
        public int PassedCount;
        public int FailedCount;
        public List<string> Lines = new List<string>();
    }

    /// <summary>
    /// Dev-Mode toolkit containing all 7 [DebugAction("CWTR", ...)] diagnostics and invariant verification commands.
    /// </summary>
    public static class CWTR_DebugActions
    {
        [DebugAction("CWTR", "CWTR: Dump Weapon Classification Report",
            actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.Entry | AllowedGameStates.PlayingOnMap)]
        public static void DumpWeaponClassificationReport()
        {
            ICWTR_WeaponClassifier classifier = CWTR_ModContext.Classifier;
            if (classifier == null)
            {
                Verse.Log.Warning("[CWTR] Weapon classifier is not initialized yet.");
                return;
            }

            IList<WeaponClassificationRecord> records = classifier.AllWeaponRecords;
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("=== CWTR Weapon Classification Report ===");
            sb.AppendLine(string.Format("Total Records: {0} | SlowestDetectedBulletSpeed: {1:F1} t/s",
                records != null ? records.Count : 0, classifier.SlowestDetectedBulletSpeed));
            sb.AppendLine("defName | mod | class | rule | speedCat | baseSpeed -> nativeSpeed | traits | entitlements | yieldVEF");

            if (records != null)
            {
                for (int i = 0; i < records.Count; i++)
                {
                    WeaponClassificationRecord r = records[i];
                    if (r == null || r.WeaponDef == null) continue;
                    sb.AppendLine(string.Format("{0} | {1} | {2} | {3} | {4} | {5:F1} -> {6:F1} | {7} | {8} | {9}",
                        r.WeaponDef.defName,
                        r.SourceModName ?? "Core",
                        r.WeaponClass.ToString(),
                        r.MatchedRuleId ?? string.Empty,
                        r.SpeedCategory.ToString(),
                        r.PrimaryBaseSpeed,
                        r.PrimaryNativeSpeed,
                        r.Traits.ToString(),
                        r.Entitlements.ToString(),
                        r.YieldWearToVEF));
                }
            }

            Verse.Log.Message(sb.ToString());
            Messages.Message(string.Format("[CWTR] Dumped {0} weapon records to log.", records != null ? records.Count : 0),
                MessageTypeDefOf.NeutralEvent, false);
        }

        [DebugAction("CWTR", "CWTR: Dump Live CompatLocks & Harmony Map",
            actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.Entry | AllowedGameStates.PlayingOnMap)]
        public static void DumpLiveCompatLocksAndHarmonyMap()
        {
            CompatLocks locks = CWTR_ModContext.Locks ?? new CompatLocks();
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("=== CWTR Live CompatLocks & Harmony Map ===");
            sb.AppendLine(string.Format("CEActive={0} | CEStandby={1}", locks.CEActive, locks.CEStandby));
            sb.AppendLine(string.Format("SpeedOwner={0} (Tier1={1}, Tier2={2})",
                locks.SpeedOwner, locks.Tier1SpeedModFound, locks.Tier2HarmonySpeedPatchFound));
            sb.AppendLine(string.Format("DodgeArbitration={0}", locks.DodgeArbitration));
            sb.AppendLine(string.Format("ManipCooldownOwner={0}", locks.ManipCooldownOwner));
            sb.AppendLine(string.Format("NonLethalBridge={0}", locks.NonLethalBridge));
            sb.AppendLine(string.Format("YieldFriendlyFireToExternal={0}", locks.YieldFriendlyFireToExternal));
            sb.AppendLine(string.Format("ParallelSafeMode={0}", locks.ParallelSafeMode));
            sb.AppendLine(string.Format("Active Mods: VEF={0}, VCO={1}, HoldBack={2}, Overclock={3}, YeetBlades={4}, AlphaArmoury={5}, DynamicCD={6}, FFTweaks={7}, SimpleSidearms={8}",
                locks.HasVEF, locks.HasVCO, locks.HasHoldBack, locks.HasOverclock, locks.HasYeetBlades,
                locks.HasAlphaArmoury, locks.HasDynamicCooldown, locks.HasFriendlyFireTweaks, locks.HasSimpleSidearms));

            sb.AppendLine("Detected Speed Sources:");
            if (locks.DetectedSpeedSources != null && locks.DetectedSpeedSources.Count > 0)
            {
                for (int i = 0; i < locks.DetectedSpeedSources.Count; i++)
                {
                    sb.AppendLine("  - " + locks.DetectedSpeedSources[i]);
                }
            }
            else
            {
                sb.AppendLine("  (none)");
            }

            sb.AppendLine("Detected Harmony Owners Summary:");
            if (CWTR_ModContext.HarmonyController != null)
            {
                List<string> owners = CWTR_ModContext.HarmonyController.GetDetectedPatchOwnersSummary();
                if (owners != null && owners.Count > 0)
                {
                    for (int i = 0; i < owners.Count; i++)
                    {
                        sb.AppendLine("  - " + owners[i]);
                    }
                }
                else
                {
                    sb.AppendLine("  (none)");
                }
            }
            else
            {
                sb.AppendLine("  (HarmonyController not initialized)");
            }

            Verse.Log.Message(sb.ToString());
            Messages.Message("[CWTR] Dumped CompatLocks & Harmony patch map to log.", MessageTypeDefOf.NeutralEvent, false);
        }

        [DebugAction("CWTR", "CWTR: Inspect Pawn CWTR Snapshot",
            actionType = DebugActionType.ToolMapForPawns,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void InspectPawnCwtrSnapshot(Pawn pawn)
        {
            if (pawn == null) return;

            CWTR_Settings settings = CWTR_ModContext.Settings ?? new CWTR_Settings();
            SnapshotPayload snap = CWTR_ModContext.Snapshots != null ? CWTR_ModContext.Snapshots.GetSnapshot(pawn) : null;
            int tick = Find.TickManager != null ? Find.TickManager.TicksGame : 0;
            int lastDodgeTick = -1;
            int recentDodges = CWTR_ModContext.Snapshots != null
                ? CWTR_ModContext.Snapshots.GetRecentDodgeCount(pawn, tick, out lastDodgeTick)
                : 0;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Format("=== CWTR Pawn Snapshot: {0} ({1}) ===", pawn.LabelShortCap, pawn.ThingID));
            if (snap != null)
            {
                sb.AppendLine(string.Format("Eligible={0}, MechOrVeh={1}, CachedTick={2}, SettingsGen={3}",
                    snap.IsScalingEligiblePawn, snap.IsMechanoidOrVehicle, snap.CachedTick, snap.SettingsGen));
                sb.AppendLine(string.Format("Multipliers: M_mult={0:F3}, S_mult={1:F3}, D_mult={2:F3}, B_dmg={3:F3}, B_rng={4:F3}",
                    snap.ManipMult, snap.MeleeSkillMult, snap.MeleeDamageMult, snap.BodySizeDmg, snap.BodySizeRng));
                sb.AppendLine(string.Format("Raw: BodySize={0:F2}, Manip={1:F2}, MeleeDmg={2:F2}, Melee={3}, Shoot={4}, MoveSpeed={5:F2}, Sight={6:F2}, Moving={7:F2}, Consc={8:F2}",
                    snap.RawBodySize, snap.RawManip, snap.RawMeleeDamage, snap.RawMeleeSkill, snap.RawShootingSkill,
                    snap.RawMoveSpeed, snap.RawSight, snap.RawMovingCapacity, snap.RawConsciousness));
                sb.AppendLine(string.Format("Dodge: CanAttempt={0}, PreShotEvasion={1:P1}, RecentDodges={2} (lastTick={3}), HoldBackActive={4}",
                    snap.CanAttemptDodge, snap.PreShotEvasion, recentDodges, lastDodgeTick, snap.HoldBackNonLethalActive));
            }
            else
            {
                sb.AppendLine("SnapshotCache unavailable.");
            }

            ThingWithComps eq = pawn.equipment != null ? pawn.equipment.Primary : null;
            if (eq != null)
            {
                WeaponClassificationRecord rec = CWTR_ModContext.GetRecord(eq.def);
                FiringMode mode = CWTR_ModContext.AutoStore != null
                    ? CWTR_ModContext.AutoStore.GetActiveFiringMode(eq, pawn)
                    : FiringMode.Normal;
                bool isProtected = CWTR_ModContext.AutoStore != null
                    && CWTR_ModContext.AutoStore.IsProtectedRangedWeapon(eq, pawn, settings);
                bool isLocked = CWTR_ModContext.AutoStore != null
                    && CWTR_ModContext.AutoStore.IsLowDurabilityLocked(eq);
                float wear = (CWTR_ModContext.AutoStore != null && rec != null)
                    ? CWTR_ModContext.AutoStore.ComputeWearPerShotForWeapon(eq, pawn, rec, mode, settings)
                    : 0.0f;

                sb.AppendLine(string.Format("Primary Weapon: {0} [{1}] HP={2}/{3}",
                    eq.LabelCap, eq.def.defName, eq.HitPoints, eq.MaxHitPoints));
                sb.AppendLine(string.Format("Class={0}, Traits={1}, Mode={2}, Protected={3}, LowHpLocked={4}, Wear/Shot={5:F3}",
                    rec != null ? rec.WeaponClass.ToString() : "Unclassified",
                    rec != null ? rec.Traits.ToString() : "None",
                    mode.ToString(),
                    isProtected,
                    isLocked,
                    wear));
                sb.AppendLine(string.Format("Special Comps: Unique={0}, Bladelink={1}, Biocoded={2}, Relic={3}, DeleteOnDrop={4}",
                    eq.GetComp<CompUniqueWeapon>() != null,
                    eq.GetComp<CompBladelinkWeapon>() != null,
                    CompBiocodable.IsBiocoded(eq),
                    eq.StyleSourcePrecept is Precept_Relic,
                    CWTR_CompatEnvironment.HasDeleteOnDropCompDef(eq.def)));
                AppendCompMuscleRangedDebug(eq, sb);
            }
            else
            {
                sb.AppendLine("Primary Weapon: (none)");
            }

            Verse.Log.Message(sb.ToString());
            Messages.Message(string.Format("[CWTR] Logged snapshot for {0}.", pawn.LabelShortCap),
                new LookTargets(pawn), MessageTypeDefOf.NeutralEvent, false);
        }

        [DebugAction("CWTR", "CWTR: Simulate 1,000 Shots & Dodge Monte Carlo",
            actionType = DebugActionType.ToolMapForPawns,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void Simulate1000ShotsAndDodgeMonteCarlo(Pawn shooter)
        {
            if (shooter == null) return;

            Messages.Message(string.Format("[CWTR] Shooter selected: {0}. Now click target pawn.", shooter.LabelShortCap),
                MessageTypeDefOf.NeutralEvent, false);

            TargetingParameters tp = TargetingParameters.ForPawns();
            Find.Targeter.BeginTargeting(tp, delegate(LocalTargetInfo targetInfo)
            {
                Pawn target = targetInfo.Thing as Pawn;
                if (target == null)
                {
                    Messages.Message("[CWTR] Target must be a Pawn.", MessageTypeDefOf.RejectInput, false);
                    return;
                }
                ExecuteMonteCarloSimulation(shooter, target);
            }, shooter, null, null, false);
        }

        private static void ExecuteMonteCarloSimulation(Pawn shooter, Pawn defender)
        {
            CWTR_Settings settings = CWTR_ModContext.Settings ?? new CWTR_Settings();
            CompatLocks locks = CWTR_ModContext.Locks ?? new CompatLocks();
            ICWTR_WeaponClassifier classifier = CWTR_ModContext.Classifier;

            ThingWithComps eq = shooter.equipment != null ? shooter.equipment.Primary : null;
            if (eq == null)
            {
                Messages.Message("[CWTR] Shooter has no primary weapon equipped.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            WeaponClassificationRecord rec = CWTR_ModContext.GetRecord(eq.def);
            SnapshotPayload sSnap = CWTR_ModContext.Snapshots != null ? CWTR_ModContext.Snapshots.GetSnapshot(shooter) : null;
            SnapshotPayload dSnap = CWTR_ModContext.Snapshots != null ? CWTR_ModContext.Snapshots.GetSnapshot(defender) : null;
            if (sSnap == null || dSnap == null)
            {
                Verse.Log.Warning("[CWTR] Snapshot cache unavailable for Monte Carlo simulation.");
                return;
            }

            VerbProperties verb = null;
            if (eq.def.Verbs != null)
            {
                for (int i = 0; i < eq.def.Verbs.Count; i++)
                {
                    if (eq.def.Verbs[i] != null && eq.def.Verbs[i].defaultProjectile != null)
                    {
                        verb = eq.def.Verbs[i];
                        break;
                    }
                }
            }
            if (verb == null || verb.defaultProjectile == null || verb.defaultProjectile.projectile == null)
            {
                Messages.Message("[CWTR] Shooter's weapon has no projectile verb.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            ProjectileProperties proj = verb.defaultProjectile.projectile;
            CWTR_WeaponClass cls = rec != null ? rec.WeaponClass : CWTR_WeaponClass.Firearm_Light;
            FiringMode mode = CWTR_ModContext.AutoStore != null
                ? CWTR_ModContext.AutoStore.GetActiveFiringMode(eq, shooter)
                : FiringMode.Normal;

            float dmgMult = 1.0f;
            float apMult = 1.0f;
            float rngMult = 1.0f;
            float modeDmg, modeAp, modeRng, modeDraw, modeProjSpd, modeWear;
            CWTR_Math.GetModeMultipliers(mode, out modeDmg, out modeAp, out modeRng, out modeDraw, out modeProjSpd, out modeWear);

            if (rec != null && rec.HasEntitlement(WeaponEntitlementFlags.ScaleDmgAP) && settings.enableCombatScaling && sSnap.IsScalingEligiblePawn)
            {
                bool skipExplosive = !settings.scaleExplosiveBowDamage
                    && rec.HasTrait(WeaponTraitFlags.SpecialPayload)
                    && proj.explosionRadius > 0.0f;
                if (!skipExplosive)
                {
                    float fDmg = CWTR_Math.ComputePhysicalDamageFactor(
                        settings.globalScalingIntensity,
                        sSnap.ManipMult, rec.WManipulation,
                        sSnap.MeleeSkillMult, rec.WMeleeSkill,
                        sSnap.MeleeDamageMult, rec.WMeleeDamage,
                        sSnap.BodySizeDmg, rec.WBodySize,
                        settings.dmgApClampMin, settings.dmgApClampMax);
                    dmgMult = fDmg * modeDmg;
                    apMult = fDmg * modeAp;
                }
            }

            if (rec != null && rec.HasEntitlement(WeaponEntitlementFlags.ScaleRange) && settings.enableCombatScaling && sSnap.IsScalingEligiblePawn)
            {
                float fRng = CWTR_Math.ComputePhysicalRangeFactor(
                    settings.globalScalingIntensity,
                    sSnap.ManipMult, rec.WManipulation,
                    sSnap.MeleeSkillMult, rec.WMeleeSkill,
                    sSnap.MeleeDamageMult, rec.WMeleeDamage,
                    sSnap.BodySizeRng, rec.WBodySize,
                    settings.rangeClampMin, settings.rangeClampMax);
                rngMult = fRng * modeRng;
            }

            float catMult = rec != null
                ? CWTR_ClassifierRules.GetNativeSpeedCategoryMultiplier(
                    rec.SpeedCategory,
                    settings.nativeSpeedPreset,
                    settings.customSpeedThrown,
                    settings.customSpeedArrows,
                    settings.customSpeedBullets,
                    settings.customSpeedEnergy)
                : 1.0f;
            bool isNative = locks.SpeedOwner == SpeedOwnerMode.CWTR_NativeSpeed;
            float physSpdMult = CWTR_Math.ComputeOptionAPhysicalSpeedMult(
                cls,
                sSnap.RawMeleeDamage,
                sSnap.RawBodySize,
                sSnap.RawShootingSkill,
                mode,
                settings.bowSpeedCapMin, settings.bowSpeedCapMax,
                settings.thrownSpeedCapMin, settings.thrownSpeedCapMax,
                settings.whipSpeedCapMin, settings.whipSpeedCapMax);

            float slowestBullet = classifier != null ? classifier.SlowestDetectedBulletSpeed : 92.0f;
            float pEff = CWTR_Math.ComputeEffectiveProjectileSpeed(
                proj.speed,
                catMult,
                settings.globalProjectileSpeedMultiplier,
                settings.nativeSpeedCeiling,
                isNative,
                proj.SpeedTilesPerTick * 100.0f,
                cls,
                physSpdMult,
                settings.enableMuscleProjectileSpeed,
                settings.capPhysicalSpeedBelowFirearms,
                slowestBullet,
                settings.thrownSpeedCeiling);

            float baseDmg;
            float baseAp;
            CWTR_WeaponStatHelper.SuppressWeaponDamageApStatPartsDepth++;
            try
            {
                baseDmg = proj.GetDamageAmount(eq, null);
                baseAp = proj.GetArmorPenetration(eq, null);
            }
            finally
            {
                if (CWTR_WeaponStatHelper.SuppressWeaponDamageApStatPartsDepth > 0)
                {
                    CWTR_WeaponStatHelper.SuppressWeaponDamageApStatPartsDepth--;
                }
            }
            float effDmg = baseDmg * dmgMult;
            float effAp = baseAp * apMult;
            float effRng = verb.range * rngMult;

            float wearPerShot = (CWTR_ModContext.AutoStore != null && rec != null)
                ? CWTR_ModContext.AutoStore.ComputeWearPerShotForWeapon(eq, shooter, rec, mode, settings)
                : 0.0f;

            // Simulate 1,000 shots with consecutive burst/shot tick cadence
            int ticksBetweenShots = Math.Max(6, verb.ticksBetweenBurstShots > 0 ? verb.ticksBetweenBurstShots : 20);
            int simTick = 0;
            int simLastDodgeTick = -1000;
            int simRecentDodges = 0;
            int dodgeSuccesses = 0;
            float minChance = 1.0f;
            float maxChance = 0.0f;
            double sumChance = 0.0;
            double sumFatigue = 0.0;

            bool isFriendly = shooter.Faction != null && defender.Faction != null
                && !shooter.Faction.HostileTo(defender.Faction)
                && !locks.YieldFriendlyFireToExternal;

            System.Random rng = new System.Random(1337);
            const int Shots = 1000;
            for (int i = 0; i < Shots; i++)
            {
                if (simTick - simLastDodgeTick >= 60)
                {
                    simRecentDodges = 0;
                }

                float chance = 0.0f;
                if (settings.enableProjectileDodging && dSnap.CanAttemptDodge && pEff <= settings.undodgeableVelocityThreshold
                    && (rec == null || (!rec.HasTrait(WeaponTraitFlags.HitscanOrBeam) && !rec.HasTrait(WeaponTraitFlags.FlameOrSpray))))
                {
                    chance = CWTR_Math.ComputeDodgeChance(
                        dSnap.RawMoveSpeed,
                        dSnap.RawManip,
                        dSnap.RawSight,
                        dSnap.RawBodySize,
                        pEff,
                        simRecentDodges,
                        dSnap.PreShotEvasion,
                        locks.DodgeArbitration,
                        settings.baseDodgeChance,
                        settings.maxDodgeChance,
                        settings.burstFatigueDecay,
                        settings.useSightAwareness,
                        settings.sightFloor,
                        settings.sightCap,
                        isFriendly,
                        settings.friendlyFireDodgeBonus);
                }

                float fFatigue = (float)Math.Pow(CWTR_Math.Clamp(settings.burstFatigueDecay, 0.10f, 1.0f), simRecentDodges);
                sumFatigue += fFatigue;
                sumChance += chance;
                if (chance < minChance) minChance = chance;
                if (chance > maxChance) maxChance = chance;

                if ((float)rng.NextDouble() < chance)
                {
                    dodgeSuccesses++;
                    simRecentDodges++;
                    simLastDodgeTick = simTick;
                }

                simTick += ticksBetweenShots;
            }

            int thresholdHp = CWTR_Math.ComputeEffectiveAutoStoreThreshold(eq.MaxHitPoints, settings.autoStoreThresholdPct, settings.autoStoreMinHpFloor);
            int hpRemainingAboveThreshold = Math.Max(0, eq.HitPoints - thresholdHp);
            string shotsToThreshStr = wearPerShot > 0.0001f
                ? ((int)Math.Ceiling(hpRemainingAboveThreshold / wearPerShot)).ToString()
                : "Infinite";

            string report = string.Format(
                "=== CWTR 1,000-Shot Monte Carlo ===\n"
                + "Shooter: {0} | Weapon: {1} ({2}, Mode={3}) -> Target: {4}\n"
                + "Dmg: {5:F1} (base {6:F1}) | AP: {7:P1} | Range: {8:F1} | P_eff: {9:F1} t/s\n"
                + "Wear/Shot: {10:F3} HP | Est. Shots to Auto-Store Threshold ({11} HP): {12}\n"
                + "Dodge Chance: min={13:P1}, avg={14:P1}, max={15:P1} | Avg F_fatigue: {16:F3} | Dodged: {17}/1000 ({18:F1}%)",
                shooter.LabelShortCap, eq.LabelCap, cls, mode, defender.LabelShortCap,
                effDmg, baseDmg, effAp, effRng, pEff,
                wearPerShot, thresholdHp, shotsToThreshStr,
                minChance, (float)(sumChance / Shots), maxChance,
                (float)(sumFatigue / Shots), dodgeSuccesses, dodgeSuccesses * 0.1f);

            Verse.Log.Message(report);
            Messages.Message(string.Format("[CWTR] Monte Carlo done: Avg Dodge {0:P1}, Dmg {1:F1}, P_eff {2:F1} t/s (see log).",
                (float)(sumChance / Shots), effDmg, pEff), MessageTypeDefOf.NeutralEvent, false);
        }

        [DebugAction("CWTR", "CWTR: Force Weapon To Low-HP Threshold",
            actionType = DebugActionType.ToolMapForPawns,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void ForceWeaponToLowHpThreshold(Pawn pawn)
        {
            if (pawn == null) return;
            ThingWithComps eq = pawn.equipment != null ? pawn.equipment.Primary : null;
            if (eq == null)
            {
                Messages.Message("[CWTR] Pawn has no primary weapon equipped.", MessageTypeDefOf.RejectInput, false);
                return;
            }
            if (!eq.def.useHitPoints || eq.MaxHitPoints <= 1)
            {
                Messages.Message("[CWTR] Weapon does not use HitPoints.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            CWTR_Settings settings = CWTR_ModContext.Settings ?? new CWTR_Settings();
            int thresh = CWTR_Math.ComputeEffectiveAutoStoreThreshold(eq.MaxHitPoints, settings.autoStoreThresholdPct, settings.autoStoreMinHpFloor);
            int targetHp = Math.Min(eq.MaxHitPoints, Math.Max(2, thresh + 1));
            eq.HitPoints = targetHp;

            if (CWTR_ModContext.AutoStore != null)
            {
                CWTR_ModContext.AutoStore.RefreshLowDurabilityLock(eq, settings);
            }

            string msg = string.Format("[CWTR] Set {0}'s {1} to {2}/{3} HP (Auto-Store threshold={4} HP). Next shot triggers SM-4B.",
                pawn.LabelShortCap, eq.LabelCap, eq.HitPoints, eq.MaxHitPoints, thresh);
            Verse.Log.Message(msg);
            Messages.Message(msg, new LookTargets(pawn), MessageTypeDefOf.CautionInput, false);
        }

        [DebugAction("CWTR", "CWTR: Force +500 HP Wear Spike",
            actionType = DebugActionType.ToolMapForPawns,
            allowedGameStates = AllowedGameStates.PlayingOnMap)]
        public static void Force500HpWearSpike(Pawn pawn)
        {
            if (pawn == null) return;
            ThingWithComps eq = pawn.equipment != null ? pawn.equipment.Primary : null;
            if (eq == null)
            {
                Messages.Message("[CWTR] Pawn has no primary weapon equipped.", MessageTypeDefOf.RejectInput, false);
                return;
            }
            if (!eq.def.useHitPoints)
            {
                Messages.Message("[CWTR] Weapon does not use HitPoints.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            CWTR_Settings settings = CWTR_ModContext.Settings ?? new CWTR_Settings();
            int beforeHp = eq.HitPoints;
            bool isProtected = CWTR_ModContext.AutoStore != null
                && CWTR_ModContext.AutoStore.IsProtectedRangedWeapon(eq, pawn, settings);
            bool questCanUnequip = EquipmentUtility.QuestLodgerCanUnequip(eq, pawn);
            bool hasInv = pawn.inventory != null && pawn.inventory.innerContainer != null;
            bool hasDeleteOnDrop = CWTR_CompatEnvironment.HasDeleteOnDropCompDef(eq.def);

            AutoStoreDecision decision = CWTR_StateMachineLogic.EvaluateAutoStoreDecision(
                settings.autoStoreLowHpEnabled,
                isProtected,
                beforeHp,
                eq.MaxHitPoints,
                500,
                settings.autoStoreThresholdPct,
                settings.autoStoreMinHpFloor,
                settings.autoStoreActionMode,
                questCanUnequip,
                hasInv,
                hasDeleteOnDrop);

            eq.HitPoints = decision.HpAfterClamp;
            string actionTaken = "None";

            if (decision.ShouldShatter)
            {
                string eqLabel = eq.LabelCap;
                if (!eq.Destroyed)
                {
                    eq.Destroy(DestroyMode.Vanish);
                }
                actionTaken = "Shattered (Unprotected)";
                Messages.Message(string.Format("[CWTR] +500 HP spike shattered unprotected {0} (was {1} HP).",
                    eqLabel, beforeHp), new LookTargets(pawn), MessageTypeDefOf.NegativeEvent, false);
            }
            else if (decision.ShouldTriggerProtection)
            {
                if (CWTR_ModContext.AutoStore != null)
                {
                    CWTR_ModContext.AutoStore.SetLowDurabilityLock(eq, true);
                }
                if (pawn.stances != null)
                {
                    pawn.stances.CancelBusyStanceSoft();
                }

                if (decision.ResolvedAction == AutoStoreActionMode.StoreToInventory && hasInv && pawn.equipment != null)
                {
                    bool moved = pawn.equipment.TryTransferEquipmentToContainer(eq, pawn.inventory.innerContainer);
                    actionTaken = moved ? "StoreToInventory" : "KeepEquippedAt1HP (TransferFailed)";
                }
                else if (decision.ResolvedAction == AutoStoreActionMode.DropAtFeet && pawn.equipment != null)
                {
                    ThingWithComps dropped;
                    bool droppedOk = pawn.equipment.TryDropEquipment(eq, out dropped, pawn.Position, true);
                    actionTaken = droppedOk ? "DropAtFeet" : "KeepEquippedAt1HP (DropFailed)";
                }
                else
                {
                    actionTaken = "KeepEquippedAt1HP";
                }

                Messages.Message(string.Format("[CWTR] +500 HP spike clamped {0} at {1}/{2} HP -> {3}.",
                    eq.LabelCap, eq.HitPoints, eq.MaxHitPoints, actionTaken),
                    new LookTargets(pawn), MessageTypeDefOf.CautionInput, false);
            }

            Verse.Log.Message(string.Format(
                "[CWTR:WearSpikeTest] Pawn={0}, Weapon={1}, Protected={2}, DeleteOnDrop={3}, QuestCanUnequip={4}, HP: {5} -> {6}, Action={7}",
                pawn.LabelShortCap, eq.def.defName, isProtected, hasDeleteOnDrop, questCanUnequip,
                beforeHp, decision.HpAfterClamp, actionTaken));
        }

        [DebugAction("CWTR", "CWTR: Run Automated In-Game Invariant Suite",
            actionType = DebugActionType.Action,
            allowedGameStates = AllowedGameStates.Entry | AllowedGameStates.PlayingOnMap)]
        public static void RunAutomatedInGameInvariantSuite()
        {
            CWTR_SelfTestSummary summary = RunSelfTestSuite(true);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Format("=== CWTR Automated In-Game Invariant Suite ({0} Passed, {1} Failed) ===",
                summary.PassedCount, summary.FailedCount));
            for (int i = 0; i < summary.Lines.Count; i++)
            {
                sb.AppendLine(summary.Lines[i]);
            }

            if (summary.FailedCount > 0)
            {
                Verse.Log.Error(sb.ToString());
                Messages.Message(string.Format("[CWTR] Invariant Suite: {0} FAILED, {1} passed (see log).",
                    summary.FailedCount, summary.PassedCount), MessageTypeDefOf.NegativeEvent, false);
            }
            else
            {
                Verse.Log.Message(sb.ToString());
                Messages.Message(string.Format("[CWTR] Invariant Suite: ALL {0} checks PASSED.",
                    summary.PassedCount), MessageTypeDefOf.PositiveEvent, false);
            }
        }

        /// <summary>
        /// Runs core pure-logic tests (T-MATH, T-CLS, T-SM) and optional live DefDatabase/Classifier invariants.
        /// Shared between Tab 5 "Run Self-Test Diagnostics" and the Dev-Mode DebugAction.
        /// </summary>
        public static CWTR_SelfTestSummary RunSelfTestSuite(bool includeLiveDefs)
        {
            CWTR_SelfTestSummary summary = new CWTR_SelfTestSummary();

            // Pure Math Checks (T-MATH)
            float m1 = CWTR_Math.ComputeManipulationMult(1.2f, 2.0f, 0.25f, 3.0f);
            float s1 = CWTR_Math.ComputeMeleeSkillMult(14);
            float d1 = CWTR_Math.ComputeMeleeDamageMult(1.5f);
            float bDmg = CWTR_Math.ComputeBodySizeDmg(1.5f);
            float bRng = CWTR_Math.ComputeBodySizeRng(1.5f);
            float greatbowDmgFactor = CWTR_Math.ComputePhysicalDamageFactor(1.0f, m1, 0.3f, s1, 0.2f, d1, 0.8f, bDmg, 0.8f, 0.35f, 5.0f);
            float greatbowNormalDmg = (float)Math.Round(17.0f * greatbowDmgFactor);
            CheckNear(summary, "T-MATH Greatbow Normal Dmg (~33)", greatbowNormalDmg, 33.0f, 1.0f);

            float greatbowRngFactor = CWTR_Math.ComputePhysicalRangeFactor(1.0f, m1, 0.3f, s1, 0.2f, d1, 0.8f, bRng, 0.8f, 0.60f, 1.75f);
            CheckNear(summary, "T-MATH Greatbow Normal Rng (~50.4)", 30.0f * greatbowRngFactor, 50.4f, 0.6f);

            float masterGiantSpd = CWTR_Math.ComputeOptionAPhysicalSpeedMult(
                CWTR_WeaponClass.Physical_HeavyBow, 2.0f, 2.0f, 20, FiringMode.Normal,
                0.75f, 1.35f, 0.70f, 1.85f, 0.80f, 1.35f);
            CheckNear(summary, "T-MATH Master Giant Bow Cap (1.35x)", masterGiantSpd, 1.35f, 0.001f);

            float blindDodge = CWTR_Math.ComputeDodgeChance(
                4.6f, 1.0f, 0.0f, 1.0f, 45.0f, 0, 0.0f,
                DodgeArbitrationMode.Full, 0.15f, 0.65f, 0.75f,
                true, 0.15f, 1.25f, false, 0.25f);
            CheckNear(summary, "T-MATH Blind F_sight Floor (0.15 * 0.15 = 2.25%)", blindDodge, 0.0225f, 0.001f);

            float shurikenMax = CWTR_Math.ComputeEffectiveProjectileSpeed(
                80.0f, 1.0f, 1.0f, 260.0f, true, 80.0f,
                CWTR_WeaponClass.Physical_Thrown_Reusable, 1.85f,
                true, true, 92.0f, 75.0f);
            CheckNear(summary, "T-MATH Shuriken 80 t/s preserved by Max(P_native, P_thrown_ceil)", shurikenMax, 80.0f, 0.01f);

            float zeroGuardDmg = CWTR_Math.ComputeManipulationMult(0.0f, 2.0f, 0.25f, 3.0f);
            CheckTrue(summary, "T-MATH Zero/NaN Guard Manip >= 0.25", !float.IsNaN(zeroGuardDmg) && zeroGuardDmg >= 0.25f);

            // Pure Classifier Rule Checks (T-CLS)
            WeaponClassificationInput grenadeIn = new WeaponClassificationInput();
            grenadeIn.DefName = "Weapon_GrenadeFrag";
            grenadeIn.Label = "frag grenades";
            grenadeIn.EquipmentTypeIsPrimary = true;
            grenadeIn.VerbClassName = "Verb_LaunchProjectile";
            grenadeIn.DefaultProjectileDefName = "Proj_GrenadeFrag";
            grenadeIn.ProjectileDamageDefName = "Bomb";
            grenadeIn.ProjectileExplosionRadius = 2.9f;
            grenadeIn.ProjectileBaseSpeed = 12.0f;
            WeaponClassificationResult grenadeOut = CWTR_ClassifierRules.Classify(grenadeIn);
            CheckTrue(summary, "T-CLS Frag Grenade -> Physical_Thrown_Explosive (No Dmg/Wear/Comp)",
                grenadeOut.WeaponClass == CWTR_WeaponClass.Physical_Thrown_Explosive
                && (grenadeOut.Entitlements & WeaponEntitlementFlags.ScaleDmgAP) == 0
                && (grenadeOut.Entitlements & WeaponEntitlementFlags.RawWear) == 0
                && (grenadeOut.Entitlements & WeaponEntitlementFlags.InjectComp) == 0);

            WeaponClassificationInput compoundIn = new WeaponClassificationInput();
            compoundIn.DefName = "VWE_Bow_Compound";
            compoundIn.Label = "compound bow";
            compoundIn.EquipmentTypeIsPrimary = true;
            compoundIn.VerbClassName = "Verb_Shoot";
            compoundIn.DefaultProjectileDefName = "Arrow_Compound";
            compoundIn.ProjectileDamageDefName = "ArrowHighVelocity";
            compoundIn.ProjectileBaseSpeed = 55.0f;
            compoundIn.WeaponTags = new List<string> { "SniperRifle" };
            WeaponClassificationResult compoundOut = CWTR_ClassifierRules.Classify(compoundIn);
            CheckTrue(summary, "T-CLS Compound Bow -> Mechanical_Compound despite SniperRifle tag",
                compoundOut.WeaponClass == CWTR_WeaponClass.Mechanical_Compound);

            // Pure State Machine Checks (T-SM)
            AutoStoreDecision smProt = CWTR_StateMachineLogic.EvaluateAutoStoreDecision(
                true, true, 20, 100, 500, 0.15f, 5, AutoStoreActionMode.DropAtFeet, true, true, true);
            CheckTrue(summary, "T-SM DeleteOnDrop blocks DropAtFeet & clamps HP to 1",
                smProt.HpAfterClamp == 1 && smProt.ShouldTriggerProtection && !smProt.ShouldShatter
                && smProt.ResolvedAction == AutoStoreActionMode.StoreToInventory);

            ImpactGateInput gateIn = new ImpactGateInput();
            gateIn.TargetIsLivePawn = true;
            gateIn.DodgeEnabled = true;
            gateIn.EffectiveProjSpeed = 200.0f;
            gateIn.UndodgeableSpeedCeiling = 180.0f;
            gateIn.ComputedDodgeChance = 0.50f;
            gateIn.RandomRoll01 = 0.01f;
            CheckTrue(summary, "T-SM Gate 5 Unavoidable above 180 t/s",
                CWTR_StateMachineLogic.EvaluateImpactGates(gateIn) == ImpactGateOutcome.UnavoidableHit);

            // Live DefDatabase & Classifier Checks
            if (includeLiveDefs)
            {
                ICWTR_WeaponClassifier classifier = CWTR_ModContext.Classifier;
                CheckTrue(summary, "LIVE Classifier Present & Non-Empty",
                    classifier != null && classifier.TotalClassifiedWeapons > 0);

                if (classifier != null)
                {
                    CWTR_Settings settings = CWTR_ModContext.Settings ?? new CWTR_Settings();
                    CompatLocks locks = CWTR_ModContext.Locks ?? new CompatLocks();

                    CheckTrue(summary, "LIVE SlowestDetectedBulletSpeed Valid",
                        !float.IsNaN(classifier.SlowestDetectedBulletSpeed) && classifier.SlowestDetectedBulletSpeed >= 40.0f);

                    if (locks.SpeedOwner == SpeedOwnerMode.CWTR_NativeSpeed
                        && settings.capPhysicalSpeedBelowFirearms
                        && settings.nativeSpeedPreset == NativeSpeedPreset.CWTR_Balanced)
                    {
                        float pBowCeil = CWTR_Math.ComputePhysicalCeiling(CWTR_WeaponClass.Physical_HeavyBow, classifier.SlowestDetectedBulletSpeed, 85.0f, settings.thrownSpeedCeiling);
                        CheckTrue(summary, "LIVE P_bow_ceil < SlowestDetectedBulletSpeed",
                            pBowCeil < classifier.SlowestDetectedBulletSpeed);
                    }

                    // Zero NaNs / Infinities across all records
                    bool allSpeedsFinite = true;
                    IList<WeaponClassificationRecord> allRecs = classifier.AllWeaponRecords;
                    if (allRecs != null)
                    {
                        for (int i = 0; i < allRecs.Count; i++)
                        {
                            WeaponClassificationRecord r = allRecs[i];
                            if (r == null) continue;
                            if (float.IsNaN(r.PrimaryBaseSpeed) || float.IsInfinity(r.PrimaryBaseSpeed)
                                || float.IsNaN(r.PrimaryNativeSpeed) || float.IsInfinity(r.PrimaryNativeSpeed))
                            {
                                allSpeedsFinite = false;
                                break;
                            }
                        }
                    }
                    CheckTrue(summary, "LIVE Zero NaN/Infinity in NativeSpeedTable & Records", allSpeedsFinite);

                    ThingDef mortar = DefDatabase<ThingDef>.GetNamedSilentFail("Artillery_Mortar");
                    if (mortar != null)
                    {
                        WeaponClassificationRecord mRec = classifier.GetRecord(mortar);
                        CheckTrue(summary, "LIVE Artillery_Mortar Ignored",
                            mRec == null || mRec.WeaponClass == CWTR_WeaponClass.Ignored);
                    }

                    ThingDef frag = DefDatabase<ThingDef>.GetNamedSilentFail("Weapon_GrenadeFrag");
                    if (frag != null)
                    {
                        WeaponClassificationRecord fRec = classifier.GetRecord(frag);
                        CheckTrue(summary, "LIVE Weapon_GrenadeFrag -> Physical_Thrown_Explosive",
                            fRec != null && fRec.WeaponClass == CWTR_WeaponClass.Physical_Thrown_Explosive);
                    }

                    ThingDef compBow = DefDatabase<ThingDef>.GetNamedSilentFail("VWE_Bow_Compound");
                    if (compBow != null)
                    {
                        WeaponClassificationRecord cRec = classifier.GetRecord(compBow);
                        CheckTrue(summary, "LIVE VWE_Bow_Compound -> Mechanical_Compound",
                            cRec != null && cRec.WeaponClass == CWTR_WeaponClass.Mechanical_Compound);
                    }

                    // YeetBlades checks (if loaded)
                    List<ThingDef> defs = DefDatabase<ThingDef>.AllDefsListForReading;
                    int yeetChecked = 0;
                    bool yeetOk = true;
                    int laserChecked = 0;
                    bool laserOk = true;
                    for (int i = 0; i < defs.Count; i++)
                    {
                        ThingDef td = defs[i];
                        if (td == null || string.IsNullOrEmpty(td.defName)) continue;
                        if (td.defName.StartsWith("YeetBlade_", StringComparison.OrdinalIgnoreCase) && td.equipmentType == EquipmentType.Primary)
                        {
                            yeetChecked++;
                            WeaponClassificationRecord yRec = classifier.GetRecord(td);
                            if (yRec == null || yRec.WeaponClass != CWTR_WeaponClass.Physical_Thrown_Reusable || !yRec.HasTrait(WeaponTraitFlags.BrawlerHybrid))
                            {
                                yeetOk = false;
                            }
                        }
                        if (td.defName.StartsWith("VWEL_", StringComparison.OrdinalIgnoreCase) && td.equipmentType == EquipmentType.Primary && td.Verbs != null && td.Verbs.Count > 0)
                        {
                            VerbProperties vp = td.Verbs[0];
                            if (vp != null && vp.defaultProjectile != null && vp.defaultProjectile.thingClass != null
                                && vp.defaultProjectile.thingClass.Name.IndexOf("LaserBeam", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                laserChecked++;
                                WeaponClassificationRecord lRec = classifier.GetRecord(td);
                                if (lRec == null || !lRec.HasTrait(WeaponTraitFlags.HitscanOrBeam) || lRec.SpeedCategory != NativeSpeedCategory.Excluded)
                                {
                                    laserOk = false;
                                }
                            }
                        }
                    }
                    if (yeetChecked > 0)
                    {
                        CheckTrue(summary, string.Format("LIVE YeetBlades ({0} defs) -> Physical_Thrown_Reusable + BrawlerHybrid", yeetChecked), yeetOk);
                    }
                    if (laserChecked > 0)
                    {
                        CheckTrue(summary, string.Format("LIVE VWEL LaserBeams ({0} defs) -> HitscanOrBeam + Excluded", laserChecked), laserOk);
                    }
                }
            }

            return summary;
        }

        private static void CheckTrue(CWTR_SelfTestSummary summary, string label, bool condition)
        {
            if (condition)
            {
                summary.PassedCount++;
                summary.Lines.Add("[PASS] " + label);
            }
            else
            {
                summary.FailedCount++;
                summary.Lines.Add("[FAIL] " + label);
            }
        }

        private static void CheckNear(CWTR_SelfTestSummary summary, string label, float actual, float expected, float tolerance)
        {
            bool ok = !float.IsNaN(actual) && Math.Abs(actual - expected) <= tolerance;
            if (ok)
            {
                summary.PassedCount++;
                summary.Lines.Add(string.Format("[PASS] {0}: {1:F3}", label, actual));
            }
            else
            {
                summary.FailedCount++;
                summary.Lines.Add(string.Format("[FAIL] {0}: got {1:F3}, expected {2:F3} +/- {3:F3}", label, actual, expected, tolerance));
            }
        }

        private static void AppendCompMuscleRangedDebug(ThingWithComps eq, StringBuilder sb)
        {
            if (eq == null || eq.AllComps == null) return;
            for (int i = 0; i < eq.AllComps.Count; i++)
            {
                ThingComp comp = eq.AllComps[i];
                if (comp != null && comp.GetType().Name == "CompMuscleRanged")
                {
                    Type t = comp.GetType();
                    object acc = ReadFieldOrNull(t, comp, "wearAccumulator");
                    object lck = ReadFieldOrNull(t, comp, "lockedLowDurability");
                    object pin = ReadFieldOrNull(t, comp, "manualProtectPinned");
                    sb.AppendLine(string.Format("CompMuscleRanged: wearAccumulator={0}, lockedLowDurability={1}, manualProtectPinned={2}",
                        acc ?? "?", lck ?? "?", pin ?? "?"));
                    break;
                }
            }
        }

        private static object ReadFieldOrNull(Type t, object inst, string fieldName)
        {
            FieldInfo fi = t.GetField(fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (fi == null) return null;
            return fi.GetValue(inst);
        }
    }
}
