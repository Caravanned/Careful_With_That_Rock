using System;
using System.Collections.Generic;
using Verse;

namespace CarefulWithThatRock.Core
{
    public class CWTR_Settings : ModSettings
    {
        public int settingsSchemaVersion = 1;

        // Tab 1: General & Scaling
        public bool enableCombatScaling = true;
        public BowScalingModel bowScalingModel = BowScalingModel.MechanicalHandlingOnly;
        public bool capLightThrownDamage = true;
        public float lightThrownMaxMassKg = 1.0f;
        public float lightThrownDamageCap = 2.75f;
        public bool enableHeavyFirearmHandling = true;
        public bool exemptMechanoidsFromHeavyGunPenalty = true;
        public bool enableHeavyRecoilStrain = true;
        public float recoilStrainMultiplier = 1.00f;
        public float maxRecoilStrainPerSecond = 0.12f;
        public bool enableFiringModes = true;
        public bool enableRealismExertionHediff = false;
        public bool enablePulledMuscleInjury = true;
        public bool showPulledMuscleMote = true;
        public float globalScalingIntensity = 1.00f;
        public bool enableCompoundBowLightScaling = false;
        public bool scaleExplosiveBowDamage = false;
        public float heavyFirearmMinMassKg = 4.0f;
        public float heavyFirearmFullScaleMassKg = 10.0f;
        public NonLethalBridgeMode holdBackBridgeMode = NonLethalBridgeMode.CoexistWithHoldBack;

        // Combat Clamps
        public float manipSoftCap = 2.0f;
        public float manipSoftSlope = 0.25f;
        public float manipHardCap = 3.0f;
        public float meleeDmgSoftCap = 3.0f;
        public float meleeDmgSoftSlope = 0.50f;
        public float meleeDmgHardCap = 6.0f;
        public float dmgApClampMin = 0.35f;
        public float dmgApClampMax = 5.00f;
        public float rangeClampMin = 0.60f;
        public float rangeClampMax = 1.75f;
        public float speedClampMin = 0.40f;
        public float speedClampMax = 2.50f;

        // Tab 2: Wear & Auto-Store
        public bool enableWeaponWear = true;
        public float globalWearMultiplier = 0.50f;
        public float mechanicalWearScalar = 0.50f;
        public float maxRawWearPerShot = 2.5f;
        public float baseWearBow = 0.25f;
        public float baseWearWhip = 0.35f;
        public float baseWearThrown = 0.40f;
        public float baseWearMechanical = 0.15f;

        public bool autoStoreLowHpEnabled = true;
        public AutoStoreScope autoStoreScope = AutoStoreScope.UniquePersonaRelics;
        public bool autoStorePlayerFactionOnly = true;
        public bool includePlayerAlliesGuests = false;
        public float autoStoreThresholdPct = 0.15f;
        public int autoStoreMinHpFloor = 5;
        public float autoStoreHysteresisPct = 0.10f;
        public AutoStoreActionMode autoStoreActionMode = AutoStoreActionMode.StoreToInventory;
        public bool protectVEFHeavyUniqueFirearms = true;
        public bool autoStoreCautionMessage = true;
        public float lowDurabilityWarningThresholdPct = 0.25f;

        // Tab 3: Speed & Dodging
        public SpeedOwnerOverride speedOwnerOverride = SpeedOwnerOverride.Auto;
        public bool enableSpeedModule = true;
        public NativeSpeedPreset nativeSpeedPreset = NativeSpeedPreset.CWTR_Balanced;
        public float globalProjectileSpeedMultiplier = 1.00f;
        public float nativeSpeedCeiling = 260.0f;
        public float customSpeedThrown = 1.00f;
        public float customSpeedArrows = 1.15f;
        public float customSpeedBullets = 2.00f;
        public float customSpeedEnergy = 2.50f;

        public bool enableMuscleProjectileSpeed = true;
        public bool capPhysicalSpeedBelowFirearms = true;
        public float bowSpeedCapMin = 0.75f;
        public float bowSpeedCapMax = 1.35f;
        public float thrownSpeedCapMin = 0.70f;
        public float thrownSpeedCapMax = 1.85f;
        public float whipSpeedCapMin = 0.80f;
        public float whipSpeedCapMax = 1.35f;
        public float thrownSpeedCeiling = 75.0f;

        public bool enableProjectileDodging = true;
        public float baseDodgeChance = 0.15f;
        public float maxDodgeChance = 0.65f;
        public float undodgeableVelocityThreshold = 180.0f;
        public bool useSightAwareness = true;
        public float sightFloor = 0.15f;
        public float sightCap = 1.25f;
        public float burstFatigueDecay = 0.75f;
        public float friendlyFireDodgeBonus = 0.25f;
        public bool allowShamblersToDodge = false;
        public bool lowImpactPatchPriority = true;
        public bool shieldResolvesBeforeDodge = true;
        public bool showDodgedFloatingText = true;
        public bool playDodgeMissSound = true;
        public bool enableExplosiveDiveDodge = true;
        public bool protectDraftedCoverFromAutoDive = true;

        // Tab 4: User Weapon Overrides (by defName)
        public bool ignoreFallbackModdedWeapons = false;
        public Dictionary<string, WeaponClassOverride> userWeaponOverrides = new Dictionary<string, WeaponClassOverride>();

        // Tab 5: Compatibility Overrides & Debug
        public bool enableCEBridge = false;
        public bool enableRimBodyBridge = true;
        public bool rimBodyHealingSpeedRecovery = true;
        public DodgeArbitrationMode dodgeArbitrationOverride = DodgeArbitrationMode.DiminishingWithPreShotEvasion;
        public bool autoDodgeArbitration = true;
        public bool suppressManipCooldownIfExternalActive = true;
        public bool syncNonLethalWithHoldBack = false;
        public bool autoYieldToExternalCombatMods = true;
        public CWTR_DebugChannel debugChannels = CWTR_DebugChannel.None;
        public bool showTelemetryHud = false;

        public void ResetToDefaults()
        {
            settingsSchemaVersion = 1;
            enableCombatScaling = true;
            bowScalingModel = BowScalingModel.MechanicalHandlingOnly;
            capLightThrownDamage = true;
            lightThrownMaxMassKg = 1.0f;
            lightThrownDamageCap = 2.75f;
            enableHeavyFirearmHandling = true;
            exemptMechanoidsFromHeavyGunPenalty = true;
            enableHeavyRecoilStrain = true;
            recoilStrainMultiplier = 1.00f;
            maxRecoilStrainPerSecond = 0.12f;
            enableFiringModes = true;
            enableRealismExertionHediff = false;
            enablePulledMuscleInjury = true;
            showPulledMuscleMote = true;
            globalScalingIntensity = 1.00f;
            enableCompoundBowLightScaling = false;
            scaleExplosiveBowDamage = false;
            heavyFirearmMinMassKg = 4.0f;
            heavyFirearmFullScaleMassKg = 10.0f;
            holdBackBridgeMode = NonLethalBridgeMode.CoexistWithHoldBack;

            manipSoftCap = 2.0f;
            manipSoftSlope = 0.25f;
            manipHardCap = 3.0f;
            meleeDmgSoftCap = 3.0f;
            meleeDmgSoftSlope = 0.50f;
            meleeDmgHardCap = 6.0f;
            dmgApClampMin = 0.35f;
            dmgApClampMax = 5.00f;
            rangeClampMin = 0.60f;
            rangeClampMax = 1.75f;
            speedClampMin = 0.40f;
            speedClampMax = 2.50f;

            enableWeaponWear = true;
            globalWearMultiplier = 0.50f;
            mechanicalWearScalar = 0.50f;
            maxRawWearPerShot = 2.5f;
            baseWearBow = 0.25f;
            baseWearWhip = 0.35f;
            baseWearThrown = 0.40f;
            baseWearMechanical = 0.15f;

            autoStoreLowHpEnabled = true;
            autoStoreScope = AutoStoreScope.UniquePersonaRelics;
            autoStorePlayerFactionOnly = true;
            includePlayerAlliesGuests = false;
            autoStoreThresholdPct = 0.15f;
            autoStoreMinHpFloor = 5;
            autoStoreHysteresisPct = 0.10f;
            autoStoreActionMode = AutoStoreActionMode.StoreToInventory;
            protectVEFHeavyUniqueFirearms = true;
            autoStoreCautionMessage = true;
            lowDurabilityWarningThresholdPct = 0.25f;

            speedOwnerOverride = SpeedOwnerOverride.Auto;
            enableSpeedModule = true;
            nativeSpeedPreset = NativeSpeedPreset.CWTR_Balanced;
            globalProjectileSpeedMultiplier = 1.00f;
            nativeSpeedCeiling = 260.0f;
            customSpeedThrown = 1.00f;
            customSpeedArrows = 1.15f;
            customSpeedBullets = 2.00f;
            customSpeedEnergy = 2.50f;

            enableMuscleProjectileSpeed = true;
            capPhysicalSpeedBelowFirearms = true;
            bowSpeedCapMin = 0.75f;
            bowSpeedCapMax = 1.35f;
            thrownSpeedCapMin = 0.70f;
            thrownSpeedCapMax = 1.85f;
            whipSpeedCapMin = 0.80f;
            whipSpeedCapMax = 1.35f;
            thrownSpeedCeiling = 75.0f;

            enableProjectileDodging = true;
            baseDodgeChance = 0.15f;
            maxDodgeChance = 0.65f;
            undodgeableVelocityThreshold = 180.0f;
            useSightAwareness = true;
            sightFloor = 0.15f;
            sightCap = 1.25f;
            burstFatigueDecay = 0.75f;
            friendlyFireDodgeBonus = 0.25f;
            allowShamblersToDodge = false;
            lowImpactPatchPriority = true;
            shieldResolvesBeforeDodge = true;
            showDodgedFloatingText = true;
            playDodgeMissSound = true;
            enableExplosiveDiveDodge = true;
            protectDraftedCoverFromAutoDive = true;
            ignoreFallbackModdedWeapons = false;

            if (userWeaponOverrides == null)
            {
                userWeaponOverrides = new Dictionary<string, WeaponClassOverride>();
            }
            else
            {
                userWeaponOverrides.Clear();
            }

            enableCEBridge = false;
            enableRimBodyBridge = true;
            rimBodyHealingSpeedRecovery = true;
            autoDodgeArbitration = true;
            dodgeArbitrationOverride = DodgeArbitrationMode.DiminishingWithPreShotEvasion;
            suppressManipCooldownIfExternalActive = true;
            syncNonLethalWithHoldBack = false;
            autoYieldToExternalCombatMods = true;
            debugChannels = CWTR_DebugChannel.None;
            showTelemetryHud = false;
        }

        public void ApplyProfilePreset(CWTR_ProfilePreset preset)
        {
            Dictionary<string, WeaponClassOverride> savedOverrides = userWeaponOverrides != null
                ? new Dictionary<string, WeaponClassOverride>(userWeaponOverrides)
                : new Dictionary<string, WeaponClassOverride>();

            ResetToDefaults();

            if (userWeaponOverrides == null)
            {
                userWeaponOverrides = new Dictionary<string, WeaponClassOverride>();
            }
            foreach (KeyValuePair<string, WeaponClassOverride> kv in savedOverrides)
            {
                userWeaponOverrides[kv.Key] = kv.Value;
            }

            if (preset == CWTR_ProfilePreset.ProlongedCombatLowWear)
            {
                globalWearMultiplier = 0.20f;
                maxRawWearPerShot = 1.0f;
                enablePulledMuscleInjury = false;
                autoStoreScope = AutoStoreScope.HighQualityAndSpecial;
            }
            else if (preset == CWTR_ProfilePreset.HardcoreRealism)
            {
                globalScalingIntensity = 1.25f;
                globalWearMultiplier = 1.25f;
                maxRawWearPerShot = 5.0f;
                baseDodgeChance = 0.10f;
                maxDodgeChance = 0.50f;
                enableRealismExertionHediff = true;
                enableHeavyRecoilStrain = true;
                enablePulledMuscleInjury = true;
            }
            else if (preset == CWTR_ProfilePreset.SuperPawnFriendly)
            {
                globalWearMultiplier = 0.35f;
                maxRawWearPerShot = 1.5f;
                autoStoreScope = AutoStoreScope.HighQualityAndSpecial;
                capPhysicalSpeedBelowFirearms = false;
                capLightThrownDamage = false;
                meleeDmgHardCap = 8.0f;
                dmgApClampMax = 8.00f;
            }
            else if (preset == CWTR_ProfilePreset.VanillaPlusMinimal)
            {
                nativeSpeedPreset = NativeSpeedPreset.VanillaNative;
                enableCombatScaling = true;
                enableProjectileDodging = true;
                enableWeaponWear = false;
                globalWearMultiplier = 0.00f;
                maxRawWearPerShot = 0.0f;
                enableHeavyRecoilStrain = false;
                enablePulledMuscleInjury = false;
                autoStoreScope = AutoStoreScope.PinnedOnly;
            }
        }

        public override void ExposeData()
        {
            Scribe_Values.Look(ref settingsSchemaVersion, "settingsSchemaVersion", 1);

            Scribe_Values.Look(ref enableCombatScaling, "enableCombatScaling", true);
            Scribe_Values.Look(ref bowScalingModel, "bowScalingModel", BowScalingModel.MechanicalHandlingOnly);
            Scribe_Values.Look(ref capLightThrownDamage, "capLightThrownDamage", true);
            Scribe_Values.Look(ref lightThrownMaxMassKg, "lightThrownMaxMassKg", 1.0f);
            Scribe_Values.Look(ref lightThrownDamageCap, "lightThrownDamageCap", 2.75f);
            Scribe_Values.Look(ref enableHeavyFirearmHandling, "enableHeavyFirearmHandling", true);
            Scribe_Values.Look(ref exemptMechanoidsFromHeavyGunPenalty, "exemptMechanoidsFromHeavyGunPenalty", true);
            Scribe_Values.Look(ref enableHeavyRecoilStrain, "enableHeavyRecoilStrain", true);
            Scribe_Values.Look(ref recoilStrainMultiplier, "recoilStrainMultiplier", 1.00f);
            Scribe_Values.Look(ref maxRecoilStrainPerSecond, "maxRecoilStrainPerSecond", 0.12f);
            Scribe_Values.Look(ref enableFiringModes, "enableFiringModes", true);
            Scribe_Values.Look(ref enableRealismExertionHediff, "enableRealismExertionHediff", false);
            Scribe_Values.Look(ref enablePulledMuscleInjury, "enablePulledMuscleInjury", true);
            Scribe_Values.Look(ref showPulledMuscleMote, "showPulledMuscleMote", true);
            Scribe_Values.Look(ref globalScalingIntensity, "globalScalingIntensity", 1.00f);
            Scribe_Values.Look(ref enableCompoundBowLightScaling, "enableCompoundBowLightScaling", false);
            Scribe_Values.Look(ref scaleExplosiveBowDamage, "scaleExplosiveBowDamage", false);
            Scribe_Values.Look(ref heavyFirearmMinMassKg, "heavyFirearmMinMassKg", 4.0f);
            Scribe_Values.Look(ref heavyFirearmFullScaleMassKg, "heavyFirearmFullScaleMassKg", 10.0f);
            Scribe_Values.Look(ref holdBackBridgeMode, "holdBackBridgeMode", NonLethalBridgeMode.CoexistWithHoldBack);

            Scribe_Values.Look(ref manipSoftCap, "manipSoftCap", 2.0f);
            Scribe_Values.Look(ref manipSoftSlope, "manipSoftSlope", 0.25f);
            Scribe_Values.Look(ref manipHardCap, "manipHardCap", 3.0f);
            Scribe_Values.Look(ref meleeDmgSoftCap, "meleeDmgSoftCap", 3.0f);
            Scribe_Values.Look(ref meleeDmgSoftSlope, "meleeDmgSoftSlope", 0.50f);
            Scribe_Values.Look(ref meleeDmgHardCap, "meleeDmgHardCap", 6.0f);
            Scribe_Values.Look(ref dmgApClampMin, "dmgApClampMin", 0.35f);
            Scribe_Values.Look(ref dmgApClampMax, "dmgApClampMax", 5.00f);
            Scribe_Values.Look(ref rangeClampMin, "rangeClampMin", 0.60f);
            Scribe_Values.Look(ref rangeClampMax, "rangeClampMax", 1.75f);
            Scribe_Values.Look(ref speedClampMin, "speedClampMin", 0.40f);
            Scribe_Values.Look(ref speedClampMax, "speedClampMax", 2.50f);

            Scribe_Values.Look(ref enableWeaponWear, "enableWeaponWear", true);
            Scribe_Values.Look(ref globalWearMultiplier, "globalWearMultiplier", 0.50f);
            Scribe_Values.Look(ref mechanicalWearScalar, "mechanicalWearScalar", 0.50f);
            Scribe_Values.Look(ref maxRawWearPerShot, "maxRawWearPerShot", 2.5f);
            Scribe_Values.Look(ref baseWearBow, "baseWearBow", 0.25f);
            Scribe_Values.Look(ref baseWearWhip, "baseWearWhip", 0.35f);
            Scribe_Values.Look(ref baseWearThrown, "baseWearThrown", 0.40f);
            Scribe_Values.Look(ref baseWearMechanical, "baseWearMechanical", 0.15f);

            Scribe_Values.Look(ref autoStoreLowHpEnabled, "autoStoreLowHpEnabled", true);
            Scribe_Values.Look(ref autoStoreScope, "autoStoreScope", AutoStoreScope.UniquePersonaRelics);
            Scribe_Values.Look(ref autoStorePlayerFactionOnly, "autoStorePlayerFactionOnly", true);
            Scribe_Values.Look(ref includePlayerAlliesGuests, "includePlayerAlliesGuests", false);
            Scribe_Values.Look(ref autoStoreThresholdPct, "autoStoreThresholdPct", 0.15f);
            Scribe_Values.Look(ref autoStoreMinHpFloor, "autoStoreMinHpFloor", 5);
            Scribe_Values.Look(ref autoStoreHysteresisPct, "autoStoreHysteresisPct", 0.10f);
            Scribe_Values.Look(ref autoStoreActionMode, "autoStoreActionMode", AutoStoreActionMode.StoreToInventory);
            Scribe_Values.Look(ref protectVEFHeavyUniqueFirearms, "protectVEFHeavyUniqueFirearms", true);
            Scribe_Values.Look(ref autoStoreCautionMessage, "autoStoreCautionMessage", true);
            Scribe_Values.Look(ref lowDurabilityWarningThresholdPct, "lowDurabilityWarningThresholdPct", 0.25f);

            Scribe_Values.Look(ref speedOwnerOverride, "speedOwnerOverride", SpeedOwnerOverride.Auto);
            Scribe_Values.Look(ref enableSpeedModule, "enableSpeedModule", true);
            Scribe_Values.Look(ref nativeSpeedPreset, "nativeSpeedPreset", NativeSpeedPreset.CWTR_Balanced);
            Scribe_Values.Look(ref globalProjectileSpeedMultiplier, "globalProjectileSpeedMultiplier", 1.00f);
            Scribe_Values.Look(ref nativeSpeedCeiling, "nativeSpeedCeiling", 260.0f);
            Scribe_Values.Look(ref customSpeedThrown, "customSpeedThrown", 1.00f);
            Scribe_Values.Look(ref customSpeedArrows, "customSpeedArrows", 1.15f);
            Scribe_Values.Look(ref customSpeedBullets, "customSpeedBullets", 2.00f);
            Scribe_Values.Look(ref customSpeedEnergy, "customSpeedEnergy", 2.50f);

            Scribe_Values.Look(ref enableMuscleProjectileSpeed, "enableMuscleProjectileSpeed", true);
            Scribe_Values.Look(ref capPhysicalSpeedBelowFirearms, "capPhysicalSpeedBelowFirearms", true);
            Scribe_Values.Look(ref bowSpeedCapMin, "bowSpeedCapMin", 0.75f);
            Scribe_Values.Look(ref bowSpeedCapMax, "bowSpeedCapMax", 1.35f);
            Scribe_Values.Look(ref thrownSpeedCapMin, "thrownSpeedCapMin", 0.70f);
            Scribe_Values.Look(ref thrownSpeedCapMax, "thrownSpeedCapMax", 1.85f);
            Scribe_Values.Look(ref whipSpeedCapMin, "whipSpeedCapMin", 0.80f);
            Scribe_Values.Look(ref whipSpeedCapMax, "whipSpeedCapMax", 1.35f);
            Scribe_Values.Look(ref thrownSpeedCeiling, "thrownSpeedCeiling", 75.0f);

            Scribe_Values.Look(ref enableProjectileDodging, "enableProjectileDodging", true);
            Scribe_Values.Look(ref baseDodgeChance, "baseDodgeChance", 0.15f);
            Scribe_Values.Look(ref maxDodgeChance, "maxDodgeChance", 0.65f);
            Scribe_Values.Look(ref undodgeableVelocityThreshold, "undodgeableVelocityThreshold", 180.0f);
            Scribe_Values.Look(ref useSightAwareness, "useSightAwareness", true);
            Scribe_Values.Look(ref sightFloor, "sightFloor", 0.15f);
            Scribe_Values.Look(ref sightCap, "sightCap", 1.25f);
            Scribe_Values.Look(ref burstFatigueDecay, "burstFatigueDecay", 0.75f);
            Scribe_Values.Look(ref friendlyFireDodgeBonus, "friendlyFireDodgeBonus", 0.25f);
            Scribe_Values.Look(ref allowShamblersToDodge, "allowShamblersToDodge", false);
            Scribe_Values.Look(ref lowImpactPatchPriority, "lowImpactPatchPriority", true);
            Scribe_Values.Look(ref shieldResolvesBeforeDodge, "shieldResolvesBeforeDodge", true);
            Scribe_Values.Look(ref showDodgedFloatingText, "showDodgedFloatingText", true);
            Scribe_Values.Look(ref playDodgeMissSound, "playDodgeMissSound", true);
            Scribe_Values.Look(ref enableExplosiveDiveDodge, "enableExplosiveDiveDodge", true);
            Scribe_Values.Look(ref protectDraftedCoverFromAutoDive, "protectDraftedCoverFromAutoDive", true);

            Scribe_Values.Look(ref ignoreFallbackModdedWeapons, "ignoreFallbackModdedWeapons", false);
            Scribe_Collections.Look(ref userWeaponOverrides, "userWeaponOverrides", LookMode.Value, LookMode.Value);
            if (userWeaponOverrides == null)
            {
                userWeaponOverrides = new Dictionary<string, WeaponClassOverride>();
            }

            Scribe_Values.Look(ref enableCEBridge, "enableCEBridge", false);
            Scribe_Values.Look(ref enableRimBodyBridge, "enableRimBodyBridge", true);
            Scribe_Values.Look(ref rimBodyHealingSpeedRecovery, "rimBodyHealingSpeedRecovery", true);
            Scribe_Values.Look(ref autoDodgeArbitration, "autoDodgeArbitration", true);
            Scribe_Values.Look(ref dodgeArbitrationOverride, "dodgeArbitrationOverride", DodgeArbitrationMode.DiminishingWithPreShotEvasion);
            Scribe_Values.Look(ref suppressManipCooldownIfExternalActive, "suppressManipCooldownIfExternalActive", true);
            Scribe_Values.Look(ref syncNonLethalWithHoldBack, "syncNonLethalWithHoldBack", false);
            Scribe_Values.Look(ref autoYieldToExternalCombatMods, "autoYieldToExternalCombatMods", true);
            Scribe_Values.Look(ref debugChannels, "debugChannels", CWTR_DebugChannel.None);
            Scribe_Values.Look(ref showTelemetryHud, "showTelemetryHud", false);

            base.ExposeData();
        }
    }
}
