using System;
using System.Collections.Generic;
using System.Threading;
using CarefulWithThatRock.Core;
using CarefulWithThatRock.Runtime;
using UnityEngine;
using Verse;

namespace CarefulWithThatRock.UI
{
    /// <summary>
    /// RimWorld Mod entry point for Careful With That Rock.
    /// Owns persistent ModSettings loading, settings window rendering, and live cache/lock rebuilds.
    /// </summary>
    public class CWTR_Mod : Mod
    {
        public static CWTR_Mod Instance;
        public static bool PendingRebuild;

        private static bool _rebuiltThisFrame;
        private static bool _suppressWriteSettingsRebuild;
        private static bool _suppressCompanionFlush;

        public CWTR_Mod(ModContentPack content) : base(content)
        {
            Instance = this;
            CWTR_Settings loaded = GetSettings<CWTR_Settings>();
            if (loaded.userWeaponOverrides == null)
            {
                loaded.userWeaponOverrides = new Dictionary<string, WeaponClassOverride>();
            }
            CWTR_ModContext.Settings = loaded;
        }

        public override string SettingsCategory()
        {
            if (CWTR_UnifiedUiBridge.IsCompanionRegistered)
            {
                if (LanguageDatabase.activeLanguage != null && "CWTR_SuiteTitle".CanTranslate())
                {
                    return (string)"CWTR_SuiteTitle".Translate();
                }
                return "Careful With That Suite (Rock & Stick)";
            }
            if (LanguageDatabase.activeLanguage != null && "CWTR_ModTitle".CanTranslate())
            {
                return (string)"CWTR_ModTitle".Translate();
            }
            return "Careful With That Rock";
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            CWTR_Settings settings = CWTR_ModContext.Settings;
            if (settings == null)
            {
                settings = GetSettings<CWTR_Settings>();
                CWTR_ModContext.Settings = settings;
            }
            if (settings.userWeaponOverrides == null)
            {
                settings.userWeaponOverrides = new Dictionary<string, WeaponClassOverride>();
            }

            _rebuiltThisFrame = false;
            int beforeSig = ComputeSettingsSignature(settings);

            CWTR_SettingsWindowUI.DrawSettingsWindow(inRect, settings);

            int afterSig = ComputeSettingsSignature(settings);
            if (!_rebuiltThisFrame && beforeSig != afterSig)
            {
                PendingRebuild = true;
            }
        }

        public override void WriteSettings()
        {
            if (!_suppressWriteSettingsRebuild && PendingRebuild)
            {
                RebuildCoreInternal();
            }
            base.WriteSettings();
            if (!_suppressCompanionFlush)
            {
                CWTR_UnifiedUiBridge.FlushCompanionWriteSettings();
            }
        }

        /// <summary>
        /// Marks that settings have changed and the weapon classifier / dynamic Harmony locks require a rebuild.
        /// </summary>
        public static void MarkPendingRebuild()
        {
            PendingRebuild = true;
        }

        /// <summary>
        /// Atomically commits settings, probes Tier-1/Tier-2 compatibility locks, rebuilds the weapon classifier
        /// and NativeSpeedTable, refreshes dynamic Harmony patches, and writes ModSettings to disk.
        /// </summary>
        public static void ApplyAndRebuildCache()
        {
            RebuildCoreInternal();
            CWTR_UnifiedUiBridge.ApplyCompanionRebuild();

            if (Instance != null)
            {
                _suppressWriteSettingsRebuild = true;
                _suppressCompanionFlush = true;
                try
                {
                    Instance.WriteSettings();
                }
                finally
                {
                    _suppressWriteSettingsRebuild = false;
                    _suppressCompanionFlush = false;
                }
            }
        }

        private static void RebuildCoreInternal()
        {
            CWTR_Settings settings = CWTR_ModContext.Settings;
            if (settings == null && Instance != null)
            {
                settings = Instance.GetSettings<CWTR_Settings>();
                CWTR_ModContext.Settings = settings;
            }
            if (settings == null)
            {
                settings = new CWTR_Settings();
                CWTR_ModContext.Settings = settings;
            }

            Interlocked.Increment(ref CWTR_ModContext.SettingsGenerationId);

            CompatLocks locks = CWTR_CompatEnvironment.ProbeTier1(settings);
            CWTR_CompatEnvironment.ProbeTier2HarmonyPatches(locks, settings);
            CWTR_ModContext.Locks = locks;

            if (CWTR_ModContext.Classifier != null)
            {
                CWTR_ModContext.Classifier.RebuildAll(settings, locks);
            }
            if (CWTR_ModContext.HarmonyController != null)
            {
                CWTR_ModContext.HarmonyController.ApplyOrRefreshDynamicPatches(locks);
            }
            if (CWTR_ModContext.Snapshots != null)
            {
                CWTR_ModContext.Snapshots.InvalidateAll();
            }

            PendingRebuild = false;
            _rebuiltThisFrame = true;
            CWTR_SettingsWindowUI.NotifyCacheRebuilt();
            CWTR_InfoCardRefreshUtility.RequestRefresh();
        }

        private static int ComputeSettingsSignature(CWTR_Settings s)
        {
            if (s == null) return 0;
            unchecked
            {
                int h = 17;
                h = h * 31 + s.enableCombatScaling.GetHashCode();
                h = h * 31 + (int)s.bowScalingModel;
                h = h * 31 + s.capLightThrownDamage.GetHashCode();
                h = h * 31 + s.lightThrownMaxMassKg.GetHashCode();
                h = h * 31 + s.lightThrownDamageCap.GetHashCode();
                h = h * 31 + s.enableHeavyFirearmHandling.GetHashCode();
                h = h * 31 + s.exemptMechanoidsFromHeavyGunPenalty.GetHashCode();
                h = h * 31 + s.enableHeavyRecoilStrain.GetHashCode();
                h = h * 31 + s.recoilStrainMultiplier.GetHashCode();
                h = h * 31 + s.maxRecoilStrainPerSecond.GetHashCode();
                h = h * 31 + s.enableFiringModes.GetHashCode();
                h = h * 31 + s.enableRealismExertionHediff.GetHashCode();
                h = h * 31 + s.enablePulledMuscleInjury.GetHashCode();
                h = h * 31 + s.showPulledMuscleMote.GetHashCode();
                h = h * 31 + s.globalScalingIntensity.GetHashCode();
                h = h * 31 + s.enableCompoundBowLightScaling.GetHashCode();
                h = h * 31 + s.scaleExplosiveBowDamage.GetHashCode();
                h = h * 31 + s.heavyFirearmMinMassKg.GetHashCode();
                h = h * 31 + s.heavyFirearmFullScaleMassKg.GetHashCode();
                h = h * 31 + (int)s.holdBackBridgeMode;
                h = h * 31 + s.manipSoftCap.GetHashCode();
                h = h * 31 + s.manipSoftSlope.GetHashCode();
                h = h * 31 + s.manipHardCap.GetHashCode();
                h = h * 31 + s.meleeDmgSoftCap.GetHashCode();
                h = h * 31 + s.meleeDmgSoftSlope.GetHashCode();
                h = h * 31 + s.meleeDmgHardCap.GetHashCode();
                h = h * 31 + s.dmgApClampMin.GetHashCode();
                h = h * 31 + s.dmgApClampMax.GetHashCode();
                h = h * 31 + s.rangeClampMin.GetHashCode();
                h = h * 31 + s.rangeClampMax.GetHashCode();
                h = h * 31 + s.speedClampMin.GetHashCode();
                h = h * 31 + s.speedClampMax.GetHashCode();

                h = h * 31 + s.enableWeaponWear.GetHashCode();
                h = h * 31 + s.globalWearMultiplier.GetHashCode();
                h = h * 31 + s.mechanicalWearScalar.GetHashCode();
                h = h * 31 + s.maxRawWearPerShot.GetHashCode();
                h = h * 31 + s.baseWearBow.GetHashCode();
                h = h * 31 + s.baseWearWhip.GetHashCode();
                h = h * 31 + s.baseWearThrown.GetHashCode();
                h = h * 31 + s.baseWearMechanical.GetHashCode();
                h = h * 31 + s.autoStoreLowHpEnabled.GetHashCode();
                h = h * 31 + (int)s.autoStoreScope;
                h = h * 31 + s.autoStorePlayerFactionOnly.GetHashCode();
                h = h * 31 + s.includePlayerAlliesGuests.GetHashCode();
                h = h * 31 + s.autoStoreThresholdPct.GetHashCode();
                h = h * 31 + s.autoStoreMinHpFloor;
                h = h * 31 + s.autoStoreHysteresisPct.GetHashCode();
                h = h * 31 + (int)s.autoStoreActionMode;
                h = h * 31 + s.protectVEFHeavyUniqueFirearms.GetHashCode();
                h = h * 31 + s.autoStoreCautionMessage.GetHashCode();
                h = h * 31 + s.lowDurabilityWarningThresholdPct.GetHashCode();

                h = h * 31 + (int)s.speedOwnerOverride;
                h = h * 31 + s.enableSpeedModule.GetHashCode();
                h = h * 31 + (int)s.nativeSpeedPreset;
                h = h * 31 + s.globalProjectileSpeedMultiplier.GetHashCode();
                h = h * 31 + s.nativeSpeedCeiling.GetHashCode();
                h = h * 31 + s.customSpeedThrown.GetHashCode();
                h = h * 31 + s.customSpeedArrows.GetHashCode();
                h = h * 31 + s.customSpeedBullets.GetHashCode();
                h = h * 31 + s.customSpeedEnergy.GetHashCode();
                h = h * 31 + s.enableMuscleProjectileSpeed.GetHashCode();
                h = h * 31 + s.capPhysicalSpeedBelowFirearms.GetHashCode();
                h = h * 31 + s.bowSpeedCapMin.GetHashCode();
                h = h * 31 + s.bowSpeedCapMax.GetHashCode();
                h = h * 31 + s.thrownSpeedCapMin.GetHashCode();
                h = h * 31 + s.thrownSpeedCapMax.GetHashCode();
                h = h * 31 + s.whipSpeedCapMin.GetHashCode();
                h = h * 31 + s.whipSpeedCapMax.GetHashCode();
                h = h * 31 + s.thrownSpeedCeiling.GetHashCode();
                h = h * 31 + s.enableProjectileDodging.GetHashCode();
                h = h * 31 + s.baseDodgeChance.GetHashCode();
                h = h * 31 + s.maxDodgeChance.GetHashCode();
                h = h * 31 + s.undodgeableVelocityThreshold.GetHashCode();
                h = h * 31 + s.useSightAwareness.GetHashCode();
                h = h * 31 + s.sightFloor.GetHashCode();
                h = h * 31 + s.sightCap.GetHashCode();
                h = h * 31 + s.burstFatigueDecay.GetHashCode();
                h = h * 31 + s.friendlyFireDodgeBonus.GetHashCode();
                h = h * 31 + s.allowShamblersToDodge.GetHashCode();
                h = h * 31 + s.lowImpactPatchPriority.GetHashCode();
                h = h * 31 + s.shieldResolvesBeforeDodge.GetHashCode();
                h = h * 31 + s.showDodgedFloatingText.GetHashCode();
                h = h * 31 + s.playDodgeMissSound.GetHashCode();
                h = h * 31 + s.enableExplosiveDiveDodge.GetHashCode();
                h = h * 31 + s.protectDraftedCoverFromAutoDive.GetHashCode();
                h = h * 31 + s.ignoreFallbackModdedWeapons.GetHashCode();

                h = h * 31 + s.enableCEBridge.GetHashCode();
                h = h * 31 + s.enableRimBodyBridge.GetHashCode();
                h = h * 31 + s.rimBodyHealingSpeedRecovery.GetHashCode();
                h = h * 31 + (int)s.dodgeArbitrationOverride;
                h = h * 31 + s.autoDodgeArbitration.GetHashCode();
                h = h * 31 + s.suppressManipCooldownIfExternalActive.GetHashCode();
                h = h * 31 + s.syncNonLethalWithHoldBack.GetHashCode();
                h = h * 31 + s.autoYieldToExternalCombatMods.GetHashCode();
                h = h * 31 + (int)s.debugChannels;
                h = h * 31 + s.showTelemetryHud.GetHashCode();

                if (s.userWeaponOverrides != null)
                {
                    h = h * 31 + s.userWeaponOverrides.Count;
                    foreach (KeyValuePair<string, WeaponClassOverride> kv in s.userWeaponOverrides)
                    {
                        int kh = kv.Key != null ? kv.Key.GetHashCode() : 0;
                        h ^= (kh * 397) ^ ((int)kv.Value + 1);
                    }
                }
                return h;
            }
        }
    }
}
