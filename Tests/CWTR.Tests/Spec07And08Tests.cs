using System;
using System.Collections.Generic;
using CarefulWithThatRock.Core;

namespace CarefulWithThatRock.Tests
{
    internal static class Spec07And08Tests
    {
        public static void RunAll()
        {
            TestHarness.BeginSuite("Spec 07 & 08 — Bow Tension, TechLevel, Guardrail, Recoil & Strain");

            TestHarness.Run("S7-01", "MechanicalHandlingOnly bow strips ScaleDmgAP/Range/MuscleSpeed/FiringModes, keeps ScaleHandling & RawWear", () =>
            {
                WeaponClassificationInput input = new WeaponClassificationInput
                {
                    DefName = "Bow_Great",
                    Label = "greatbow",
                    EquipmentTypeIsPrimary = true,
                    UseHitPoints = true,
                    TechLevelInt = 2,
                    BaseMass = 1.8f,
                    VerbClassName = "Verb_Shoot",
                    DefaultProjectileDefName = "Arrow_Great",
                    ProjectileDamageDefName = "Arrow",
                    ProjectileBaseSpeed = 49f,
                    BowScalingModel = BowScalingModel.MechanicalHandlingOnly
                };
                WeaponClassificationResult res = CWTR_ClassifierRules.Classify(input);
                TestHarness.AssertEqual(res.WeaponClass, CWTR_WeaponClass.Physical_HeavyBow);
                TestHarness.AssertFalse((res.Entitlements & WeaponEntitlementFlags.ScaleDmgAP) != 0, "Should not scale Dmg/AP");
                TestHarness.AssertFalse((res.Entitlements & WeaponEntitlementFlags.ScaleRange) != 0, "Should not scale Range");
                TestHarness.AssertFalse((res.Entitlements & WeaponEntitlementFlags.ScaleProjSpeedMuscle) != 0, "Should not scale muscle proj speed");
                TestHarness.AssertFalse((res.Entitlements & WeaponEntitlementFlags.FiringModes) != 0, "Should hide firing modes");
                TestHarness.AssertTrue((res.Entitlements & WeaponEntitlementFlags.ScaleHandling) != 0, "Should keep ScaleHandling");
                TestHarness.AssertTrue((res.Entitlements & WeaponEntitlementFlags.RawWear) != 0, "Should keep RawWear");
            });

            TestHarness.Run("S7-02", "LegacyMuscleBow restores full physical bow entitlements", () =>
            {
                WeaponClassificationInput input = new WeaponClassificationInput
                {
                    DefName = "Bow_Great",
                    Label = "greatbow",
                    EquipmentTypeIsPrimary = true,
                    UseHitPoints = true,
                    TechLevelInt = 2,
                    BaseMass = 1.8f,
                    VerbClassName = "Verb_Shoot",
                    DefaultProjectileDefName = "Arrow_Great",
                    ProjectileDamageDefName = "Arrow",
                    ProjectileBaseSpeed = 49f,
                    BowScalingModel = BowScalingModel.LegacyMuscleBow
                };
                WeaponClassificationResult res = CWTR_ClassifierRules.Classify(input);
                TestHarness.AssertTrue((res.Entitlements & WeaponEntitlementFlags.ScaleDmgAP) != 0, "Legacy should scale Dmg/AP");
                TestHarness.AssertTrue((res.Entitlements & WeaponEntitlementFlags.FiringModes) != 0, "Legacy should enable FiringModes");
            });

            TestHarness.Run("S7-03", "ResolveEffectiveTechLevel preserves explicit TechLevel and infers Undefined", () =>
            {
                bool inf1;
                int tl1 = CWTR_ClassifierRules.ResolveEffectiveTechLevel(4, CWTR_WeaponClass.Firearm_Light, WeaponTraitFlags.None, "Bullet", "", out inf1);
                TestHarness.AssertEqual(tl1, 4);
                TestHarness.AssertFalse(inf1);

                bool inf2;
                int tl2 = CWTR_ClassifierRules.ResolveEffectiveTechLevel(0, CWTR_WeaponClass.Mechanical_Standard, WeaponTraitFlags.None, "Arrow", "", out inf2);
                TestHarness.AssertEqual(tl2, 3);
                TestHarness.AssertTrue(inf2);

                bool inf3;
                int tl3 = CWTR_ClassifierRules.ResolveEffectiveTechLevel(0, CWTR_WeaponClass.Firearm_Light, WeaponTraitFlags.HitscanOrBeam, "Burn", "", out inf3);
                TestHarness.AssertEqual(tl3, 5);
                TestHarness.AssertTrue(inf3);
            });

            TestHarness.Run("S7-04", "Light thrown weapon guardrail caps < 1.0 kg thrown weapons, spares heavy javelins & toggle-off", () =>
            {
                float capped = CWTR_Math.ApplyLightThrownDamageGuardrail(CWTR_WeaponClass.Physical_Thrown_Reusable, 0.5f, true, 1.0f, 2.75f, 4.2f);
                TestHarness.AssertNear(capped, 2.75f, 0.001f);

                float heavyJavelin = CWTR_Math.ApplyLightThrownDamageGuardrail(CWTR_WeaponClass.Physical_Thrown_Reusable, 1.5f, true, 1.0f, 2.75f, 4.2f);
                TestHarness.AssertNear(heavyJavelin, 4.2f, 0.001f);

                float toggleOff = CWTR_Math.ApplyLightThrownDamageGuardrail(CWTR_WeaponClass.Physical_Thrown_Reusable, 0.5f, false, 1.0f, 2.75f, 4.2f);
                TestHarness.AssertNear(toggleOff, 4.2f, 0.001f);
            });

            TestHarness.Run("S8-01", "ComputeInjuryHealingRecoveryMult scales smoothly and clamps [0.50, 3.00]", () =>
            {
                TestHarness.AssertNear(CWTR_Math.ComputeInjuryHealingRecoveryMult(1.0f), 1.00f, 0.001f);
                TestHarness.AssertNear(CWTR_Math.ComputeInjuryHealingRecoveryMult(2.0f), 1.6818f, 0.01f);
                TestHarness.AssertNear(CWTR_Math.ComputeInjuryHealingRecoveryMult(10.0f), 3.00f, 0.001f);
                TestHarness.AssertNear(CWTR_Math.ComputeInjuryHealingRecoveryMult(0.1f), 0.50f, 0.001f);
            });

            TestHarness.Run("S8-02", "Heavy weapon recoil strain respects cover bracing (-35%), moving (+50%), and mechanical limbs (0)", () =>
            {
                float normal = CWTR_Math.ComputeHeavyRecoilStrainPerShot(10.0f, 4.0f, 10.0f, 1.0f, 1.0f, 1.0f, 1, false, false, 1.0f, 1.0f);
                float braced = CWTR_Math.ComputeHeavyRecoilStrainPerShot(10.0f, 4.0f, 10.0f, 1.0f, 1.0f, 1.0f, 1, true, false, 1.0f, 1.0f);
                float moving = CWTR_Math.ComputeHeavyRecoilStrainPerShot(10.0f, 4.0f, 10.0f, 1.0f, 1.0f, 1.0f, 1, false, true, 1.0f, 1.0f);
                float bionic = CWTR_Math.ComputeHeavyRecoilStrainPerShot(10.0f, 4.0f, 10.0f, 1.0f, 1.0f, 1.0f, 1, false, false, 0.0f, 1.0f);

                TestHarness.AssertTrue(normal > 0.01f, "Normal heavy recoil should be positive");
                TestHarness.AssertNear(braced, normal * 0.65f, 0.0005f, "Braced should be -35%");
                TestHarness.AssertNear(moving, normal * 1.50f, 0.0005f, "Moving should be +50%");
                TestHarness.AssertNear(bionic, 0.0f, 0.0001f, "Fully mechanical limbs should take 0 recoil strain");
            });

            TestHarness.Run("S8-03", "Pulled muscle risk only triggers at >= 0.70 strain and scales with fleshy limb ratio", () =>
            {
                TestHarness.AssertNear(CWTR_Math.ComputePulledMuscleRiskChance(0.69f, 1.0f), 0.0f, 0.0001f);
                TestHarness.AssertNear(CWTR_Math.ComputePulledMuscleRiskChance(0.70f, 1.0f), 0.04f, 0.001f);
                TestHarness.AssertNear(CWTR_Math.ComputePulledMuscleRiskChance(1.00f, 1.0f), 0.20f, 0.001f);
                TestHarness.AssertNear(CWTR_Math.ComputePulledMuscleRiskChance(1.00f, 0.5f), 0.10f, 0.001f);
                TestHarness.AssertNear(CWTR_Math.ComputePulledMuscleRiskChance(1.00f, 0.0f), 0.0f, 0.0001f);
            });

            TestHarness.Run("S8-04", "ComputeExplosiveDiveMaxSteps scales 1/2/3 tiles by MoveSpeed", () =>
            {
                TestHarness.AssertEqual(CWTR_Math.ComputeExplosiveDiveMaxSteps(0.0f), 0);
                TestHarness.AssertEqual(CWTR_Math.ComputeExplosiveDiveMaxSteps(4.6f), 1);
                TestHarness.AssertEqual(CWTR_Math.ComputeExplosiveDiveMaxSteps(6.2f), 2);
                TestHarness.AssertEqual(CWTR_Math.ComputeExplosiveDiveMaxSteps(8.5f), 3);
            });

            TestHarness.Run("S8-05", "Ambiguous modded weapon gets Fallback confidence and respects IgnoreFallbackModdedWeapons", () =>
            {
                WeaponClassificationInput modInput = new WeaponClassificationInput
                {
                    DefName = "Mystery_Orb",
                    Label = "mystery orb",
                    ModPackageId = "author.mysterymod",
                    IsCoreOrOfficialDlc = false,
                    EquipmentTypeIsPrimary = true,
                    UseHitPoints = true,
                    TechLevelInt = 4,
                    BaseMass = 1.5f,
                    VerbClassName = "Verb_Shoot",
                    DefaultProjectileDefName = "Proj_Orb",
                    ProjectileDamageDefName = "Frostbite",
                    ProjectileBaseSpeed = 32f,
                    IgnoreFallbackModdedWeapons = false
                };
                WeaponClassificationResult resAuto = CWTR_ClassifierRules.Classify(modInput);
                TestHarness.AssertEqual(resAuto.Confidence, ClassificationConfidence.Fallback);
                TestHarness.AssertEqual(resAuto.WeaponClass, CWTR_WeaponClass.Firearm_Light);

                modInput.IgnoreFallbackModdedWeapons = true;
                WeaponClassificationResult resStrict = CWTR_ClassifierRules.Classify(modInput);
                TestHarness.AssertEqual(resStrict.Confidence, ClassificationConfidence.Fallback);
                TestHarness.AssertEqual(resStrict.WeaponClass, CWTR_WeaponClass.Ignored);

                modInput.IsCoreOrOfficialDlc = true;
                WeaponClassificationResult resCore = CWTR_ClassifierRules.Classify(modInput);
                TestHarness.AssertEqual(resCore.WeaponClass, CWTR_WeaponClass.Firearm_Light);
            });

            TestHarness.Run("S8-06", "Scaled-back prolonged-combat wear pacing supports ~800 to 2000 shots per 100 HP", () =>
            {
                float defaultBowWear = CWTR_Math.ComputeRawWearPerShot(0.25f, 1.0f, 1.0f, 6, 1.0f, 1.0f, 1.0f, 0.50f, 2.5f);
                TestHarness.AssertNear(defaultBowWear, 0.125f, 0.001f);

                float prolongedBowWear = CWTR_Math.ComputeRawWearPerShot(0.25f, 1.0f, 1.0f, 6, 1.0f, 1.0f, 1.0f, 0.20f, 1.0f);
                TestHarness.AssertNear(prolongedBowWear, 0.05f, 0.001f);
            });

            TestHarness.EndSuite();
        }
    }
}
