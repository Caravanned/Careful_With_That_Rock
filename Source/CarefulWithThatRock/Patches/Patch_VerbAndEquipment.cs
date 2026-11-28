using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using CarefulWithThatRock.Core;
using CarefulWithThatRock.Runtime;

namespace CarefulWithThatRock.Patches
{
    public static class Patch_VerbAndEquipment
    {
        public static void ApplyPatches(Harmony harmony)
        {
            if (harmony == null)
            {
                return;
            }

            MethodInfo mAdjRange = AccessTools.Method(
                typeof(VerbProperties),
                "AdjustedRange",
                new Type[] { typeof(Verb), typeof(Thing) });
            MethodInfo mAdjRangePostfix = AccessTools.Method(typeof(Patch_VerbAndEquipment), "AdjustedRange_Postfix");
            if (mAdjRange != null && mAdjRangePostfix != null)
            {
                harmony.Patch(mAdjRange, null, new HarmonyMethod(mAdjRangePostfix));
            }

            MethodInfo mTryCastShot = AccessTools.Method(typeof(Verb_LaunchProjectile), "TryCastShot");
            MethodInfo mTryCastShotPostfix = AccessTools.Method(typeof(Patch_VerbAndEquipment), "TryCastShot_Postfix");
            if (mTryCastShot != null && mTryCastShotPostfix != null)
            {
                harmony.Patch(mTryCastShot, null, new HarmonyMethod(mTryCastShotPostfix));
            }

            MethodInfo mAvailable = AccessTools.Method(typeof(Verb_LaunchProjectile), "Available");
            MethodInfo mAvailablePostfix = AccessTools.Method(typeof(Patch_VerbAndEquipment), "Available_Postfix");
            if (mAvailable != null && mAvailablePostfix != null)
            {
                harmony.Patch(mAvailable, null, new HarmonyMethod(mAvailablePostfix));
            }

            MethodInfo mCanEquip = AccessTools.Method(
                typeof(EquipmentUtility),
                "CanEquip",
                new Type[]
                {
                    typeof(Thing),
                    typeof(Pawn),
                    typeof(string).MakeByRefType(),
                    typeof(bool)
                });
            MethodInfo mCanEquipPostfix = AccessTools.Method(typeof(Patch_VerbAndEquipment), "CanEquip_Postfix");
            if (mCanEquip != null && mCanEquipPostfix != null)
            {
                harmony.Patch(mCanEquip, null, new HarmonyMethod(mCanEquipPostfix));
            }

            MethodInfo mGetGizmos = AccessTools.Method(typeof(Pawn_EquipmentTracker), "GetGizmos");
            MethodInfo mGetGizmosPostfix = AccessTools.Method(typeof(Patch_VerbAndEquipment), "GetGizmos_Postfix");
            if (mGetGizmos != null && mGetGizmosPostfix != null)
            {
                harmony.Patch(mGetGizmos, null, new HarmonyMethod(mGetGizmosPostfix));
            }

            MethodInfo mDrawStatsThing = AccessTools.Method(
                typeof(StatsReportUtility),
                "DrawStatsReport",
                new Type[] { typeof(Rect), typeof(Thing) });
            MethodInfo mDrawStatsPrefix = AccessTools.Method(typeof(Patch_VerbAndEquipment), "DrawStatsReport_ThingPrefix");
            MethodInfo mDrawStatsPostfix = AccessTools.Method(typeof(Patch_VerbAndEquipment), "DrawStatsReport_ThingPostfix");
            if (mDrawStatsThing != null && mDrawStatsPrefix != null && mDrawStatsPostfix != null)
            {
                harmony.Patch(mDrawStatsThing, new HarmonyMethod(mDrawStatsPrefix), new HarmonyMethod(mDrawStatsPostfix));
            }

            MethodInfo mSpecialDisplayStats = AccessTools.Method(typeof(ThingWithComps), "SpecialDisplayStats", Type.EmptyTypes);
            MethodInfo mSpecialDisplayPostfix = AccessTools.Method(typeof(Patch_VerbAndEquipment), "ThingWithComps_SpecialDisplayStats_Postfix");
            if (mSpecialDisplayStats != null && mSpecialDisplayPostfix != null)
            {
                harmony.Patch(mSpecialDisplayStats, null, new HarmonyMethod(mSpecialDisplayPostfix));
            }

            MethodInfo mEqAdded = AccessTools.Method(typeof(Pawn_EquipmentTracker), "Notify_EquipmentAdded", new Type[] { typeof(ThingWithComps) });
            MethodInfo mEqRemoved = AccessTools.Method(typeof(Pawn_EquipmentTracker), "Notify_EquipmentRemoved", new Type[] { typeof(ThingWithComps) });
            MethodInfo mEqChangedPostfix = AccessTools.Method(typeof(Patch_VerbAndEquipment), "EquipmentTracker_InvalidatePostfix");
            if (mEqAdded != null && mEqChangedPostfix != null)
            {
                harmony.Patch(mEqAdded, null, new HarmonyMethod(mEqChangedPostfix));
            }
            if (mEqRemoved != null && mEqChangedPostfix != null)
            {
                harmony.Patch(mEqRemoved, null, new HarmonyMethod(mEqChangedPostfix));
            }

            MethodInfo mHotReload = AccessTools.Method(typeof(Pawn), "Notify_DefsHotReloaded");
            MethodInfo mPawnInvalidatePostfix = AccessTools.Method(typeof(Patch_VerbAndEquipment), "Pawn_InvalidatePostfix");
            if (mHotReload != null && mPawnInvalidatePostfix != null)
            {
                harmony.Patch(mHotReload, null, new HarmonyMethod(mPawnInvalidatePostfix));
            }

            MethodInfo mAddHediff = AccessTools.Method(
                typeof(Pawn_HealthTracker),
                "AddHediff",
                new Type[]
                {
                    typeof(Hediff),
                    typeof(BodyPartRecord),
                    typeof(DamageInfo?),
                    typeof(DamageWorker.DamageResult)
                });
            MethodInfo mRemoveHediff = AccessTools.Method(typeof(Pawn_HealthTracker), "RemoveHediff", new Type[] { typeof(Hediff) });
            MethodInfo mNotifyHediff = AccessTools.Method(typeof(Pawn_HealthTracker), "Notify_HediffChanged", new Type[] { typeof(Hediff) });
            MethodInfo mHealthInvalidatePostfix = AccessTools.Method(typeof(Patch_VerbAndEquipment), "HealthTracker_InvalidatePostfix");
            if (mAddHediff != null && mHealthInvalidatePostfix != null)
            {
                harmony.Patch(mAddHediff, null, new HarmonyMethod(mHealthInvalidatePostfix));
            }
            if (mRemoveHediff != null && mHealthInvalidatePostfix != null)
            {
                harmony.Patch(mRemoveHediff, null, new HarmonyMethod(mHealthInvalidatePostfix));
            }
            if (mNotifyHediff != null && mHealthInvalidatePostfix != null)
            {
                harmony.Patch(mNotifyHediff, null, new HarmonyMethod(mHealthInvalidatePostfix));
            }

            MethodInfo mAddGene = AccessTools.Method(typeof(Pawn_GeneTracker), "AddGene", new Type[] { typeof(Gene), typeof(bool) });
            MethodInfo mRemoveGene = AccessTools.Method(typeof(Pawn_GeneTracker), "RemoveGene", new Type[] { typeof(Gene) });
            MethodInfo mGeneInvalidatePostfix = AccessTools.Method(typeof(Patch_VerbAndEquipment), "GeneTracker_InvalidatePostfix");
            if (mAddGene != null && mGeneInvalidatePostfix != null)
            {
                harmony.Patch(mAddGene, null, new HarmonyMethod(mGeneInvalidatePostfix));
            }
            if (mRemoveGene != null && mGeneInvalidatePostfix != null)
            {
                harmony.Patch(mRemoveGene, null, new HarmonyMethod(mGeneInvalidatePostfix));
            }

            MethodInfo mGainTrait = AccessTools.Method(typeof(TraitSet), "GainTrait", new Type[] { typeof(Trait), typeof(bool) });
            MethodInfo mRemoveTrait = AccessTools.Method(typeof(TraitSet), "RemoveTrait", new Type[] { typeof(Trait), typeof(bool) });
            MethodInfo mTraitInvalidatePostfix = AccessTools.Method(typeof(Patch_VerbAndEquipment), "TraitSet_InvalidatePostfix");
            if (mGainTrait != null && mTraitInvalidatePostfix != null)
            {
                harmony.Patch(mGainTrait, null, new HarmonyMethod(mTraitInvalidatePostfix));
            }
            if (mRemoveTrait != null && mTraitInvalidatePostfix != null)
            {
                harmony.Patch(mRemoveTrait, null, new HarmonyMethod(mTraitInvalidatePostfix));
            }
        }

        public static void AdjustedRange_Postfix(VerbProperties __instance, Verb ownerVerb, Thing attacker, ref float __result)
        {
            if (__instance == null || ownerVerb == null || ownerVerb is Verb_LaunchProjectile || !__instance.Ranged || ownerVerb.EquipmentSource == null)
            {
                return;
            }

            CompatLocks locks = CWTR_ModContext.Locks;
            if (locks != null && locks.CEStandby)
            {
                return;
            }

            CWTR_Settings settings = CWTR_ModContext.Settings;
            if (settings == null)
            {
                return;
            }

            try
            {
                ThingWithComps eq = ownerVerb.EquipmentSource;
                if (eq.def == null)
                {
                    return;
                }

                WeaponClassificationRecord rec = CWTR_ModContext.GetRecord(eq.def);
                if (rec == null || rec.WeaponClass == CWTR_WeaponClass.Ignored)
                {
                    return;
                }

                bool isCompoundLight = rec.WeaponClass == CWTR_WeaponClass.Mechanical_Compound
                    && settings.enableCombatScaling
                    && settings.enableCompoundBowLightScaling;
                bool canScaleRange = rec.HasEntitlement(WeaponEntitlementFlags.ScaleRange) || isCompoundLight;
                bool canFiringModes = rec.HasEntitlement(WeaponEntitlementFlags.FiringModes) && settings.enableFiringModes;

                if (!canScaleRange && !canFiringModes)
                {
                    return;
                }

                Pawn pawn = attacker as Pawn;
                if (pawn == null)
                {
                    pawn = ownerVerb.CasterPawn;
                }
                if (pawn == null)
                {
                    return;
                }

                float factorRng = 1.0f;
                if (canScaleRange && settings.enableCombatScaling && CWTR_ModContext.Snapshots != null)
                {
                    SnapshotPayload snap = CWTR_ModContext.Snapshots.GetSnapshot(pawn);
                    if (snap != null && snap.IsScalingEligiblePawn)
                    {
                        float intensity = isCompoundLight
                            ? (settings.globalScalingIntensity * 0.25f)
                            : settings.globalScalingIntensity;
                        factorRng = CWTR_Math.ComputePhysicalRangeFactor(
                            intensity,
                            snap.ManipMult,
                            rec.WManipulation,
                            snap.MeleeSkillMult,
                            rec.WMeleeSkill,
                            snap.MeleeDamageMult,
                            rec.WMeleeDamage,
                            snap.BodySizeRng,
                            rec.WBodySize,
                            settings.rangeClampMin,
                            settings.rangeClampMax);
                    }
                }

                float modeRng = 1.0f;
                if (canFiringModes && CWTR_ModContext.AutoStore != null)
                {
                    FiringMode mode = CWTR_ModContext.AutoStore.GetActiveFiringMode(eq, pawn);
                    float dTmp;
                    float apTmp;
                    float sTmp;
                    float psTmp;
                    float wTmp;
                    CWTR_Math.GetModeMultipliers(mode, out dTmp, out apTmp, out modeRng, out sTmp, out psTmp, out wTmp);
                }

                float totalMult = factorRng * modeRng;
                if (Math.Abs(totalMult - 1.0f) > 0.0001f)
                {
                    __result = Math.Max(1.0f, __result * totalMult);
                }
            }
            catch (Exception ex)
            {
                CWTR_Debug.LogErrorOnce("CWTR AdjustedRange_Postfix error: " + ex.Message, 8920301);
            }
        }

        public static void TryCastShot_Postfix(Verb_LaunchProjectile __instance, bool __result)
        {
            if (!__result || __instance == null)
            {
                return;
            }

            CompatLocks locks = CWTR_ModContext.Locks;
            if (locks != null && locks.CEStandby)
            {
                return;
            }

            try
            {
                ICWTR_AutoStoreService autoStore = CWTR_ModContext.AutoStore;
                if (autoStore != null)
                {
                    autoStore.HandlePostShotWearAndAutoStore(__instance.CasterPawn, __instance.EquipmentSource, __instance, __result);
                }
            }
            catch (Exception ex)
            {
                CWTR_Debug.LogErrorOnce("CWTR TryCastShot_Postfix error: " + ex.Message, 8920302);
            }
        }

        public static void Available_Postfix(Verb_LaunchProjectile __instance, ref bool __result)
        {
            if (!__result || __instance == null)
            {
                return;
            }

            CompatLocks locks = CWTR_ModContext.Locks;
            if (locks != null && locks.CEStandby)
            {
                return;
            }

            ThingWithComps eq = __instance.EquipmentSource;
            if (eq == null)
            {
                return;
            }

            ICWTR_AutoStoreService autoStore = CWTR_ModContext.AutoStore;
            if (autoStore != null && autoStore.IsLowDurabilityLocked(eq))
            {
                __result = false;
            }
        }

        public static void CanEquip_Postfix(Thing thing, Pawn pawn, ref string cantReason, ref bool __result)
        {
            if (!__result || thing == null)
            {
                return;
            }

            CompatLocks locks = CWTR_ModContext.Locks;
            if (locks != null && locks.CEStandby)
            {
                return;
            }

            ICWTR_AutoStoreService autoStore = CWTR_ModContext.AutoStore;
            if (autoStore != null && autoStore.IsLowDurabilityLocked(thing))
            {
                __result = false;
                CWTR_Settings s = CWTR_ModContext.Settings;
                float unlockPct = s != null ? (s.autoStoreThresholdPct + s.autoStoreHysteresisPct) * 100.0f : 25.0f;
                int pctInt = Mathf.Clamp(Mathf.CeilToInt(unlockPct), 1, 99);
                cantReason = SafeTranslateArgs(
                    "CWTR_LowDurabilityCanEquipReason",
                    "Stowed at low durability (repair above {0}% or unlock manually)",
                    pctInt);
            }
        }

        public static IEnumerable<Gizmo> GetGizmos_Postfix(IEnumerable<Gizmo> __result, Pawn_EquipmentTracker __instance)
        {
            CWTR_InfoCardRefreshUtility.FlushPendingMainThreadRefreshIfNeeded();
            CompatLocks locks = CWTR_ModContext.Locks;
            bool skipCwtr = locks != null && locks.CEStandby;
            ICWTR_AutoStoreService autoStore = skipCwtr ? null : CWTR_ModContext.AutoStore;

            if (__result != null)
            {
                foreach (Gizmo g in __result)
                {
                    if (autoStore != null && g != null)
                    {
                        TryAnnotateLockedVerbGizmo(g, autoStore);
                    }
                    yield return g;
                }
            }

            if (autoStore != null && __instance != null && __instance.pawn != null && __instance.Primary != null)
            {
                List<Gizmo> extra = CollectEquippedGizmosSafely(autoStore, __instance.Primary, __instance.pawn);
                if (extra != null)
                {
                    for (int i = 0; i < extra.Count; i++)
                    {
                        yield return extra[i];
                    }
                }
            }
        }

        public static void DrawStatsReport_ThingPrefix(Thing thing, out string __state)
        {
            __state = null;
            CompatLocks locks = CWTR_ModContext.Locks;
            if (locks != null && locks.CEStandby)
            {
                return;
            }
            CWTR_InfoCardRefreshUtility.OnBeforeDrawStatsReport(thing, out __state);
        }

        public static void DrawStatsReport_ThingPostfix(string __state)
        {
            if (string.IsNullOrEmpty(__state))
            {
                return;
            }
            CWTR_InfoCardRefreshUtility.OnAfterDrawStatsReport(__state);
        }

        public static IEnumerable<StatDrawEntry> ThingWithComps_SpecialDisplayStats_Postfix(
            IEnumerable<StatDrawEntry> __result,
            ThingWithComps __instance)
        {
            if (__result != null)
            {
                foreach (StatDrawEntry entry in __result)
                {
                    yield return entry;
                }
            }

            if (__instance == null || __instance.def == null || __instance.GetComp<CompMuscleRanged>() != null)
            {
                yield break;
            }

            WeaponClassificationRecord rec = CWTR_ModContext.GetRecord(__instance.def);
            if (rec == null || rec.WeaponClass == CWTR_WeaponClass.Ignored)
            {
                yield break;
            }

            foreach (StatDrawEntry extra in CWTR_WeaponInfoUtility.BuildSpecialDisplayStats(__instance))
            {
                yield return extra;
            }
        }

        public static void EquipmentTracker_InvalidatePostfix(Pawn_EquipmentTracker __instance)
        {
            Pawn p = __instance != null ? __instance.pawn : null;
            if (p != null && CWTR_ModContext.Snapshots != null)
            {
                CWTR_ModContext.Snapshots.InvalidatePawn(p);
            }
            CWTR_InfoCardRefreshUtility.RequestRefreshIfRelevant(p);
        }

        public static void Pawn_InvalidatePostfix(Pawn __instance)
        {
            if (__instance != null && CWTR_ModContext.Snapshots != null)
            {
                CWTR_ModContext.Snapshots.InvalidatePawn(__instance);
            }
            CWTR_InfoCardRefreshUtility.RequestRefreshIfRelevant(__instance);
        }

        public static void HealthTracker_InvalidatePostfix(Pawn ___pawn)
        {
            if (___pawn != null && CWTR_ModContext.Snapshots != null)
            {
                CWTR_ModContext.Snapshots.InvalidatePawn(___pawn);
            }
            CWTR_InfoCardRefreshUtility.RequestRefreshIfRelevant(___pawn);
        }

        public static void GeneTracker_InvalidatePostfix(Pawn_GeneTracker __instance)
        {
            Pawn p = __instance != null ? __instance.pawn : null;
            if (p != null && CWTR_ModContext.Snapshots != null)
            {
                CWTR_ModContext.Snapshots.InvalidatePawn(p);
            }
            CWTR_InfoCardRefreshUtility.RequestRefreshIfRelevant(p);
        }

        public static void TraitSet_InvalidatePostfix(Pawn ___pawn)
        {
            if (___pawn != null && CWTR_ModContext.Snapshots != null)
            {
                CWTR_ModContext.Snapshots.InvalidatePawn(___pawn);
            }
            CWTR_InfoCardRefreshUtility.RequestRefreshIfRelevant(___pawn);
        }

        private static void TryAnnotateLockedVerbGizmo(Gizmo gizmo, ICWTR_AutoStoreService autoStore)
        {
            try
            {
                Command_VerbTarget cvt = gizmo as Command_VerbTarget;
                if (cvt == null || cvt.verb == null || cvt.verb.EquipmentSource == null)
                {
                    return;
                }
                if (autoStore.IsLowDurabilityLocked(cvt.verb.EquipmentSource))
                {
                    cvt.Disable(SafeTranslate("CWTR_LowDurabilityBlockedReason", "Weapon durability too low to fire safely"));
                }
            }
            catch (Exception ex)
            {
                CWTR_Debug.LogErrorOnce("CWTR TryAnnotateLockedVerbGizmo error: " + ex.Message, 8920303);
            }
        }

        private static List<Gizmo> CollectEquippedGizmosSafely(ICWTR_AutoStoreService autoStore, ThingWithComps primary, Pawn pawn)
        {
            try
            {
                IEnumerable<Gizmo> gizmos = autoStore.GetEquippedWeaponGizmos(primary, pawn);
                if (gizmos == null)
                {
                    return null;
                }
                List<Gizmo> list = new List<Gizmo>();
                foreach (Gizmo g in gizmos)
                {
                    if (g != null)
                    {
                        list.Add(g);
                    }
                }
                return list;
            }
            catch (Exception ex)
            {
                CWTR_Debug.LogErrorOnce("CWTR GetEquippedWeaponGizmos error: " + ex.Message, 8920304);
                return null;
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

        private static string SafeTranslateArgs(string key, string fallbackFormat, params object[] args)
        {
            try
            {
                if (!string.IsNullOrEmpty(key) && LanguageDatabase.activeLanguage != null && Translator.CanTranslate(key))
                {
                    NamedArgument[] namedArgs = new NamedArgument[args.Length];
                    for (int i = 0; i < args.Length; i++)
                    {
                        namedArgs[i] = new NamedArgument(args[i], string.Empty);
                    }
                    return TranslatorFormattedStringExtensions.Translate(key, namedArgs);
                }
            }
            catch
            {
            }
            return string.Format(fallbackFormat, args);
        }
    }
}
