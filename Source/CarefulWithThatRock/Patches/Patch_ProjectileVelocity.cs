using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using CarefulWithThatRock.Core;
using CarefulWithThatRock.Runtime;

namespace CarefulWithThatRock.Patches
{
    public static class Patch_ProjectileVelocity
    {
        public static void ApplyPatches(Harmony harmony)
        {
            if (harmony == null)
            {
                return;
            }

            MethodInfo mLaunch = AccessTools.Method(
                typeof(Projectile),
                "Launch",
                new Type[]
                {
                    typeof(Thing),
                    typeof(Vector3),
                    typeof(LocalTargetInfo),
                    typeof(LocalTargetInfo),
                    typeof(ProjectileHitFlags),
                    typeof(bool),
                    typeof(Thing),
                    typeof(ThingDef)
                });
            MethodInfo mLaunchPostfix = AccessTools.Method(typeof(Patch_ProjectileVelocity), "Launch_Postfix");
            if (mLaunch != null && mLaunchPostfix != null)
            {
                harmony.Patch(mLaunch, null, new HarmonyMethod(mLaunchPostfix));
            }

            MethodInfo mStartTicks = AccessTools.PropertyGetter(typeof(Projectile), "StartingTicksToImpact");
            MethodInfo mStartTicksPostfix = AccessTools.Method(typeof(Patch_ProjectileVelocity), "StartingTicksToImpact_Postfix");
            if (mStartTicks != null && mStartTicksPostfix != null)
            {
                harmony.Patch(mStartTicks, null, new HarmonyMethod(mStartTicksPostfix));
            }

            MethodInfo mSuppressPrefix = AccessTools.Method(typeof(Patch_ProjectileVelocity), "SuppressWeaponStatParts_Prefix");
            MethodInfo mSuppressFinalizer = AccessTools.Method(typeof(Patch_ProjectileVelocity), "SuppressWeaponStatParts_Finalizer");

            MethodInfo mDamage = AccessTools.PropertyGetter(typeof(Projectile), "DamageAmount");
            MethodInfo mDamagePostfix = AccessTools.Method(typeof(Patch_ProjectileVelocity), "DamageAmount_Postfix");
            if (mDamage != null && mDamagePostfix != null)
            {
                harmony.Patch(
                    mDamage,
                    mSuppressPrefix != null ? new HarmonyMethod(mSuppressPrefix) : null,
                    new HarmonyMethod(mDamagePostfix),
                    null,
                    mSuppressFinalizer != null ? new HarmonyMethod(mSuppressFinalizer) : null);
            }

            MethodInfo mArmorPen = AccessTools.PropertyGetter(typeof(Projectile), "ArmorPenetration");
            MethodInfo mArmorPenPostfix = AccessTools.Method(typeof(Patch_ProjectileVelocity), "ArmorPenetration_Postfix");
            if (mArmorPen != null && mArmorPenPostfix != null)
            {
                harmony.Patch(
                    mArmorPen,
                    mSuppressPrefix != null ? new HarmonyMethod(mSuppressPrefix) : null,
                    new HarmonyMethod(mArmorPenPostfix),
                    null,
                    mSuppressFinalizer != null ? new HarmonyMethod(mSuppressFinalizer) : null);
            }

            MethodInfo mDestroy = AccessTools.Method(typeof(ThingWithComps), "Destroy", new Type[] { typeof(DestroyMode) });
            MethodInfo mDeSpawn = AccessTools.Method(typeof(ThingWithComps), "DeSpawn", new Type[] { typeof(DestroyMode) });
            MethodInfo mCleanupPostfix = AccessTools.Method(typeof(Patch_ProjectileVelocity), "ThingCleanup_Postfix");
            if (mDestroy != null && mCleanupPostfix != null)
            {
                harmony.Patch(mDestroy, null, new HarmonyMethod(mCleanupPostfix));
            }
            if (mDeSpawn != null && mCleanupPostfix != null)
            {
                harmony.Patch(mDeSpawn, null, new HarmonyMethod(mCleanupPostfix));
            }
        }

        public static void SuppressWeaponStatParts_Prefix(Projectile __instance, out bool __state)
        {
            __state = false;
            if (__instance == null)
            {
                return;
            }
            ICWTR_FlightRegistry registry = CWTR_ModContext.FlightRegistry;
            ProjectileInstanceData data;
            if (registry != null && registry.TryGetProjectileData(__instance, out data) && data != null)
            {
                CWTR_WeaponStatHelper.SuppressWeaponDamageApStatPartsDepth++;
                __state = true;
            }
        }

        public static void SuppressWeaponStatParts_Finalizer(bool __state)
        {
            if (__state && CWTR_WeaponStatHelper.SuppressWeaponDamageApStatPartsDepth > 0)
            {
                CWTR_WeaponStatHelper.SuppressWeaponDamageApStatPartsDepth--;
            }
        }

        public static void SpeedTilesPerTick_Postfix(ProjectileProperties __instance, ref float __result)
        {
            if (__instance == null)
            {
                return;
            }
            ICWTR_WeaponClassifier classifier = CWTR_ModContext.Classifier;
            if (classifier == null)
            {
                return;
            }
            float nativeXmlSpeed;
            if (classifier.TryGetNativeSpeed(__instance, out nativeXmlSpeed) && nativeXmlSpeed > 0.0f)
            {
                __result = nativeXmlSpeed / 100.0f;
            }
        }

        public static void Launch_Postfix(
            Projectile __instance,
            Thing launcher,
            Vector3 origin,
            LocalTargetInfo usedTarget,
            LocalTargetInfo intendedTarget,
            Thing equipment,
            ThingDef ___equipmentDef,
            Vector3 ___destination,
            ref int ___ticksToImpact,
            ref int ___lifetime)
        {
            if (__instance == null || __instance.Destroyed || __instance.def == null || __instance.def.projectile == null)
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

            long startTimestamp = (Prefs.DevMode && settings.showTelemetryHud) ? Stopwatch.GetTimestamp() : 0L;
            try
            {
                ThingDef eqDef = equipment != null ? equipment.def : (___equipmentDef ?? __instance.EquipmentDef);
                WeaponClassificationRecord rec = CWTR_ModContext.GetRecord(eqDef);
                if (rec == null || rec.WeaponClass == CWTR_WeaponClass.Ignored)
                {
                    return;
                }

                if (rec.HasTrait(WeaponTraitFlags.HitscanOrBeam) || rec.HasTrait(WeaponTraitFlags.FlameOrSpray))
                {
                    return;
                }

                ProjectileProperties projProps = __instance.def.projectile;
                string projClassName = __instance.def.thingClass != null ? __instance.def.thingClass.Name : string.Empty;
                if (IsExcludedRuntimeProjectile(projProps, projClassName))
                {
                    return;
                }

                SpeedOwnerMode speedOwner = locks != null ? locks.SpeedOwner : SpeedOwnerMode.CWTR_NativeSpeed;
                bool isCompoundLight = rec.WeaponClass == CWTR_WeaponClass.Mechanical_Compound
                    && settings.enableCombatScaling
                    && settings.enableCompoundBowLightScaling;
                bool canScaleDmgAp = rec.HasEntitlement(WeaponEntitlementFlags.ScaleDmgAP) || isCompoundLight;
                bool canScaleMuscleSpeed = rec.HasEntitlement(WeaponEntitlementFlags.ScaleProjSpeedMuscle)
                    && settings.enableMuscleProjectileSpeed;
                bool canFiringModes = rec.HasEntitlement(WeaponEntitlementFlags.FiringModes)
                    && settings.enableFiringModes;

                if (speedOwner == SpeedOwnerMode.CWTR_NativeSpeed
                    && !canScaleDmgAp
                    && !canScaleMuscleSpeed
                    && !canFiringModes)
                {
                    CWTR_Debug.RecordNativeOnlyShot();
                    return;
                }

                Pawn shooter = launcher as Pawn;
                SnapshotPayload snap = (shooter != null && CWTR_ModContext.Snapshots != null)
                    ? CWTR_ModContext.Snapshots.GetSnapshot(shooter)
                    : null;
                bool eligibleShooter = snap != null && snap.IsScalingEligiblePawn;

                FiringMode mode = FiringMode.Normal;
                if (canFiringModes && equipment != null && CWTR_ModContext.AutoStore != null)
                {
                    mode = CWTR_ModContext.AutoStore.GetActiveFiringMode(equipment, shooter);
                }

                float dmgMult = 1.0f;
                float apMult = 1.0f;
                bool lockDmgForExplosive = rec.WeaponClass == CWTR_WeaponClass.Physical_Thrown_Explosive
                    || (!settings.scaleExplosiveBowDamage
                        && rec.HasTrait(WeaponTraitFlags.SpecialPayload)
                        && projProps.explosionRadius > 0.0f);

                if (canScaleDmgAp && !lockDmgForExplosive)
                {
                    float factorDmg = 1.0f;
                    if (settings.enableCombatScaling && eligibleShooter)
                    {
                        float intensity = isCompoundLight
                            ? (settings.globalScalingIntensity * 0.25f)
                            : settings.globalScalingIntensity;
                        factorDmg = CWTR_Math.ComputePhysicalDamageFactor(
                            intensity,
                            snap.ManipMult,
                            rec.WManipulation,
                            snap.MeleeSkillMult,
                            rec.WMeleeSkill,
                            snap.MeleeDamageMult,
                            rec.WMeleeDamage,
                            snap.BodySizeDmg,
                            rec.WBodySize,
                            settings.dmgApClampMin,
                            settings.dmgApClampMax);
                        factorDmg = CWTR_Math.ApplyLightThrownDamageGuardrail(
                            rec.WeaponClass,
                            rec.BaseMass,
                            settings.capLightThrownDamage,
                            settings.lightThrownMaxMassKg,
                            settings.lightThrownDamageCap,
                            factorDmg);
                    }

                    float modeDmgMult = 1.0f;
                    float modeApMult = 1.0f;
                    if (canFiringModes)
                    {
                        float rTmp;
                        float sTmp;
                        float psTmp;
                        float wTmp;
                        CWTR_Math.GetModeMultipliers(mode, out modeDmgMult, out modeApMult, out rTmp, out sTmp, out psTmp, out wTmp);
                    }

                    dmgMult = factorDmg * modeDmgMult;
                    apMult = factorDmg * modeApMult;
                }

                bool appliedNonLethal = false;
                if (canFiringModes && mode == FiringMode.NonLethal && __instance.damageDefOverride == null && projProps.explosionRadius <= 0.0f)
                {
                    DamageDef baseDmg = __instance.DamageDef;
                    string baseDmgName = baseDmg != null ? baseDmg.defName : string.Empty;
                    if (CWTR_ClassifierRules.IsKineticNonLethalWhitelisted(baseDmgName)
                        && !HasUniqueWeaponDamageTraits(equipment)
                        && !CWTR_CompatEnvironment.HasModExtensionTypeName(eqDef, "StatusAfflicter")
                        && !CWTR_CompatEnvironment.HasModExtensionTypeName(__instance.def, "StatusAfflicter"))
                    {
                        __instance.damageDefOverride = DamageDefOf.Blunt;
                        appliedNonLethal = true;
                    }
                }

                bool isNativeOwner = speedOwner == SpeedOwnerMode.CWTR_NativeSpeed;
                float catMult = 1.0f;
                float globalMult = 1.0f;
                if (isNativeOwner)
                {
                    catMult = CWTR_ClassifierRules.GetNativeSpeedCategoryMultiplier(
                        rec.SpeedCategory,
                        settings.nativeSpeedPreset,
                        settings.customSpeedThrown,
                        settings.customSpeedArrows,
                        settings.customSpeedBullets,
                        settings.customSpeedEnergy);
                    globalMult = Math.Max(0.01f, settings.globalProjectileSpeedMultiplier);
                }

                float dist = (origin - ___destination).magnitude;
                float externalSpeed = (dist > 0.01f && ___ticksToImpact > 0)
                    ? (dist / (float)___ticksToImpact) * 100.0f
                    : Math.Max(1.0f, projProps.SpeedTilesPerTick * 100.0f);

                bool applyMuscleSpeed = canScaleMuscleSpeed
                    && eligibleShooter
                    && (speedOwner == SpeedOwnerMode.CWTR_NativeSpeed || speedOwner == SpeedOwnerMode.ExternalPassthrough_MuscleOnly);

                float physSpeedMult = 1.0f;
                if (applyMuscleSpeed)
                {
                    physSpeedMult = CWTR_Math.ComputeOptionAPhysicalSpeedMult(
                        rec.WeaponClass,
                        snap.RawMeleeDamage,
                        snap.RawBodySize,
                        snap.RawShootingSkill,
                        canFiringModes ? mode : FiringMode.Normal,
                        settings.bowSpeedCapMin,
                        settings.bowSpeedCapMax,
                        settings.thrownSpeedCapMin,
                        settings.thrownSpeedCapMax,
                        settings.whipSpeedCapMin,
                        settings.whipSpeedCapMax);
                }

                float slowestBullet = CWTR_ModContext.Classifier != null
                    ? CWTR_ModContext.Classifier.SlowestDetectedBulletSpeed
                    : 92.0f;

                float pEff = CWTR_Math.ComputeEffectiveProjectileSpeed(
                    projProps.speed,
                    catMult,
                    globalMult,
                    settings.nativeSpeedCeiling,
                    isNativeOwner,
                    externalSpeed,
                    rec.WeaponClass,
                    physSpeedMult,
                    applyMuscleSpeed,
                    settings.capPhysicalSpeedBelowFirearms,
                    slowestBullet,
                    settings.thrownSpeedCeiling);

                float pNative = isNativeOwner
                    ? Math.Min(settings.nativeSpeedCeiling, projProps.speed * catMult * globalMult)
                    : Math.Max(1.0f, externalSpeed);

                bool speedChanged = applyMuscleSpeed && Math.Abs(pEff - pNative) >= 0.01f;
                int overrideTicks = speedChanged
                    ? CWTR_Math.ComputeOverrideStartingTicks(dist, pEff)
                    : 0;

                bool needsTrackedData = speedChanged
                    || Math.Abs(dmgMult - 1.0f) >= 0.001f
                    || Math.Abs(apMult - 1.0f) >= 0.001f
                    || appliedNonLethal;

                if (!needsTrackedData)
                {
                    if (isNativeOwner)
                    {
                        CWTR_Debug.RecordNativeOnlyShot();
                    }
                    return;
                }

                if (speedChanged)
                {
                    int safeTicks = Math.Max(1, overrideTicks);
                    ___ticksToImpact = safeTicks;
                    ___lifetime = safeTicks;
                }

                ICWTR_FlightRegistry registry = CWTR_ModContext.FlightRegistry;
                if (registry != null)
                {
                    ProjectileInstanceData data = new ProjectileInstanceData();
                    data.EffectiveSpeed = pEff;
                    data.OverrideStartingTicks = overrideTicks;
                    data.DamageMultiplier = dmgMult;
                    data.ArmorPenMultiplier = apMult;
                    data.IsNonLethal = appliedNonLethal;
                    data.LauncherThingId = launcher != null ? launcher.thingIDNumber : -1;
                    data.EquipmentDefName = eqDef != null ? eqDef.defName : null;
                    data.EquipmentThingId = equipment != null ? equipment.thingIDNumber : -1;
                    data.IsExplosive = (__instance is Projectile_Explosive) || projProps.explosionRadius > 0.0f;
                    data.LauncherWasAlliedOrPlayer = launcher != null
                        && launcher.Faction != null
                        && (launcher.Faction == Faction.OfPlayer || !launcher.Faction.HostileTo(Faction.OfPlayer));

                    registry.RegisterProjectile(__instance, data);
                }

                if (CWTR_Debug.Enabled(CWTR_DebugChannel.Velocity))
                {
                    CWTR_Debug.Log(
                        CWTR_DebugChannel.Velocity,
                        string.Format(
                            "Launch {0} ({1}): cls={2}, mode={3}, P_base={4:F1}, P_nat={5:F1}, M_phys={6:F2}, P_eff={7:F1}, ticks={8}, dmgMult={9:F2}, apMult={10:F2}, nonLethal={11}",
                            eqDef != null ? eqDef.defName : "unknown",
                            __instance.def.defName,
                            rec.WeaponClass,
                            mode,
                            projProps.speed,
                            pNative,
                            physSpeedMult,
                            pEff,
                            overrideTicks,
                            dmgMult,
                            apMult,
                            appliedNonLethal));
                }
            }
            catch (Exception ex)
            {
                CWTR_Debug.LogErrorOnce("CWTR Launch_Postfix error: " + ex.Message, 8920101);
            }
            finally
            {
                if (startTimestamp != 0L)
                {
                    CWTR_Debug.RecordHookTiming(Stopwatch.GetTimestamp() - startTimestamp);
                }
            }
        }

        public static void StartingTicksToImpact_Postfix(Projectile __instance, ref float __result)
        {
            if (__instance == null)
            {
                return;
            }
            ICWTR_FlightRegistry registry = CWTR_ModContext.FlightRegistry;
            if (registry == null)
            {
                return;
            }
            ProjectileInstanceData data;
            if (registry.TryGetProjectileData(__instance, out data) && data != null && data.OverrideStartingTicks > 0)
            {
                __result = data.OverrideStartingTicks;
            }
        }

        public static void DamageAmount_Postfix(Projectile __instance, ref int __result)
        {
            if (__instance == null || __result <= 0)
            {
                return;
            }
            ICWTR_FlightRegistry registry = CWTR_ModContext.FlightRegistry;
            if (registry == null)
            {
                return;
            }
            ProjectileInstanceData data;
            if (registry.TryGetProjectileData(__instance, out data) && data != null)
            {
                if (Math.Abs(data.DamageMultiplier - 1.0f) >= 0.0001f)
                {
                    int raw = __result;
                    __result = Math.Max(1, Mathf.RoundToInt(__result * data.DamageMultiplier));
                    if (CWTR_Debug.Enabled(CWTR_DebugChannel.Velocity))
                    {
                        CWTR_Debug.Log(
                            CWTR_DebugChannel.Velocity,
                            string.Format(
                                "Impact DamageAmount {0}: raw={1} * {2:F2} -> {3}",
                                __instance.def != null ? __instance.def.defName : "unknown",
                                raw,
                                data.DamageMultiplier,
                                __result));
                    }
                }
            }
        }

        public static void ArmorPenetration_Postfix(Projectile __instance, ref float __result)
        {
            if (__instance == null || __result <= 0.0f)
            {
                return;
            }
            ICWTR_FlightRegistry registry = CWTR_ModContext.FlightRegistry;
            if (registry == null)
            {
                return;
            }
            ProjectileInstanceData data;
            if (registry.TryGetProjectileData(__instance, out data) && data != null)
            {
                if (Math.Abs(data.ArmorPenMultiplier - 1.0f) >= 0.0001f)
                {
                    __result = Math.Max(0.0f, __result * data.ArmorPenMultiplier);
                }
            }
        }

        public static void ThingCleanup_Postfix(ThingWithComps __instance)
        {
            if (CWTR_Debug.ActiveTrackedProjectiles <= 0 || __instance == null)
            {
                return;
            }
            Projectile proj = __instance as Projectile;
            if (proj == null)
            {
                return;
            }
            ICWTR_FlightRegistry registry = CWTR_ModContext.FlightRegistry;
            if (registry != null)
            {
                registry.UnregisterProjectile(proj);
            }
        }

        private static bool IsExcludedRuntimeProjectile(ProjectileProperties projProps, string projClassName)
        {
            if (projProps != null && projProps.speed >= 250.0f)
            {
                return true;
            }
            if (string.IsNullOrEmpty(projClassName))
            {
                return false;
            }
            return projClassName.IndexOf("LaserBeam", StringComparison.OrdinalIgnoreCase) >= 0
                || string.Equals(projClassName, "Beam", StringComparison.OrdinalIgnoreCase)
                || projClassName.IndexOf("BeamProjectile", StringComparison.OrdinalIgnoreCase) >= 0
                || projClassName.IndexOf("Expandable", StringComparison.OrdinalIgnoreCase) >= 0
                || projClassName.IndexOf("FlameThrower", StringComparison.OrdinalIgnoreCase) >= 0
                || projClassName.IndexOf("Projectile_Healing", StringComparison.OrdinalIgnoreCase) >= 0
                || projClassName.IndexOf("AbilityProjectile", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool HasUniqueWeaponDamageTraits(Thing equipment)
        {
            ThingWithComps twc = equipment as ThingWithComps;
            if (twc == null)
            {
                return false;
            }
            CompUniqueWeapon uniqueComp = twc.GetComp<CompUniqueWeapon>();
            if (uniqueComp == null)
            {
                return false;
            }
            List<WeaponTraitDef> traits = uniqueComp.TraitsListForReading;
            if (traits == null)
            {
                return false;
            }
            for (int i = 0; i < traits.Count; i++)
            {
                WeaponTraitDef t = traits[i];
                if (t == null)
                {
                    continue;
                }
                if (t.damageDefOverride != null || !t.extraDamages.NullOrEmpty())
                {
                    return true;
                }
            }
            return false;
        }
    }
}
