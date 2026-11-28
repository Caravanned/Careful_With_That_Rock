using System;
using CarefulWithThatRock.Core;

namespace CarefulWithThatRock.Tests
{
    internal static class MathTests
    {
        public static void RunAll()
        {
            TestHarness.BeginSuite("MathTests (T-MATH-01 .. T-MATH-15)");

            TestHarness.Run("T-MATH-01", "Section 6A Greatbow scaling across Normal / NonLethal / MaxEffort", () =>
            {
                // Base: Dmg=17, Rng=30, Warmup=1.5, Weights: wM=0.3, wS=0.2, wD=0.8, wB=0.8
                // Launcher: M=1.2, S=14, D=1.5, B=1.5, G=1.0
                float mMult = CWTR_Math.ComputeManipulationMult(1.2f, 2.0f, 0.25f, 3.0f);
                float sMult = CWTR_Math.ComputeMeleeSkillMult(14);
                float dMult = CWTR_Math.ComputeMeleeDamageMult(1.5f);
                float bDmg = CWTR_Math.ComputeBodySizeDmg(1.5f);
                float bRng = CWTR_Math.ComputeBodySizeRng(1.5f);

                float fDmg = CWTR_Math.ComputePhysicalDamageFactor(1.0f, mMult, 0.30f, sMult, 0.20f, dMult, 0.80f, bDmg, 0.80f, 0.35f, 5.00f);
                float fRng = CWTR_Math.ComputePhysicalRangeFactor(1.0f, mMult, 0.30f, sMult, 0.20f, dMult, 0.80f, bRng, 0.80f, 0.60f, 1.75f);
                float fSpd = CWTR_Math.ComputePhysicalSpeedFactor(1.0f, mMult, 0.30f, sMult, 0.20f, false, 0.40f, 2.50f);

                // Normal (baseFactor=1.3843 * powerFactor=1.40 = 1.9380x -> 33)
                CWTR_Math.GetModeMultipliers(FiringMode.Normal, out float dN, out _, out float rN, out float sN, out _, out _);
                TestHarness.AssertEqual((int)Math.Round(17.0f * fDmg * dN), 33, "Normal damage");
                TestHarness.AssertNear(30.0f * fRng * rN, 50.4f, 0.05f, "Normal range");
                TestHarness.AssertNear(1.5f / (fSpd * sN), 1.36f, 0.01f, "Normal warmup");

                // Non-Lethal
                CWTR_Math.GetModeMultipliers(FiringMode.NonLethal, out float dNL, out _, out float rNL, out float sNL, out _, out _);
                TestHarness.AssertEqual((int)Math.Round(17.0f * fDmg * dNL), 16, "Non-Lethal damage");
                TestHarness.AssertNear(30.0f * fRng * rNL, 42.8f, 0.05f, "Non-Lethal range");
                TestHarness.AssertNear(1.5f / (fSpd * sNL), 1.36f, 0.01f, "Non-Lethal warmup");

                // Maximum Effort
                CWTR_Math.GetModeMultipliers(FiringMode.MaxEffort, out float dME, out _, out float rME, out float sME, out _, out _);
                TestHarness.AssertEqual((int)Math.Round(17.0f * fDmg * dME), 44, "Max Effort damage");
                TestHarness.AssertNear(30.0f * fRng * rME, 60.5f, 0.05f, "Max Effort range");
                TestHarness.AssertNear(1.5f / (fSpd * sME), 1.70f, 0.01f, "Max Effort warmup");
            });

            TestHarness.Run("T-MATH-02", "Section 6A Greatbow raw wear across modes, quality tiers, and W_ceil", () =>
            {
                CWTR_Math.GetModeMultipliers(FiringMode.Normal, out _, out _, out _, out _, out _, out float wN);
                CWTR_Math.GetModeMultipliers(FiringMode.NonLethal, out _, out _, out _, out _, out _, out float wNL);
                CWTR_Math.GetModeMultipliers(FiringMode.MaxEffort, out _, out _, out _, out _, out _, out float wME);

                float wearNormal = CWTR_Math.ComputeRawWearPerShot(0.5f, 1.5f, 1.5f, 14, 1.2f, wN, CWTR_Math.GetQualityWearFactor(2), 1.0f, 5.0f);
                float wearNL = CWTR_Math.ComputeRawWearPerShot(0.5f, 1.5f, 1.5f, 14, 1.2f, wNL, CWTR_Math.GetQualityWearFactor(2), 1.0f, 5.0f);
                float wearME = CWTR_Math.ComputeRawWearPerShot(0.5f, 1.5f, 1.5f, 14, 1.2f, wME, CWTR_Math.GetQualityWearFactor(2), 1.0f, 5.0f);

                TestHarness.AssertNear(wearNormal, 0.75f, 0.005f, "Normal wear/shot");
                TestHarness.AssertNear(wearNL, 0.375f, 0.005f, "Non-Lethal wear/shot");
                TestHarness.AssertNear(wearME, 2.25f, 0.005f, "Max Effort wear/shot");

                // Quality tiers
                TestHarness.AssertNear(CWTR_Math.GetQualityWearFactor(0), 1.50f, 0.001f, "Awful");
                TestHarness.AssertNear(CWTR_Math.GetQualityWearFactor(1), 1.25f, 0.001f, "Poor");
                TestHarness.AssertNear(CWTR_Math.GetQualityWearFactor(3), 0.85f, 0.001f, "Good");
                TestHarness.AssertNear(CWTR_Math.GetQualityWearFactor(4), 0.70f, 0.001f, "Excellent");
                TestHarness.AssertNear(CWTR_Math.GetQualityWearFactor(5), 0.55f, 0.001f, "Masterwork");
                TestHarness.AssertNear(CWTR_Math.GetQualityWearFactor(6), 0.40f, 0.001f, "Legendary");

                // Max wear cap & zero guards
                float spikeWear = CWTR_Math.ComputeRawWearPerShot(1.0f, 5.0f, 4.0f, 0, 0.5f, 3.0f, 1.5f, 1.0f, 5.0f);
                TestHarness.AssertNear(spikeWear, 5.0f, 0.001f, "W_ceil clamp");
                TestHarness.AssertEqual(CWTR_Math.ComputeRawWearPerShot(0.0f, 1.5f, 1.5f, 10, 1.0f, 1.0f, 1.0f, 1.0f, 5.0f), 0.0f);
                TestHarness.AssertEqual(CWTR_Math.ComputeRawWearPerShot(0.5f, 1.5f, 1.5f, 10, 1.0f, 1.0f, 1.0f, 0.0f, 5.0f), 0.0f);
            });

            TestHarness.Run("T-MATH-03", "Section 6B Option A Greatbow speed & 1st-shot dodge worked examples", () =>
            {
                const float baseSpeed = 49.0f;
                const float catMult = 1.15f; // CWTR_Balanced ArrowsOrBolts
                const float slowestBullet = 92.0f; // Bullet_LMG 46 * 2.0

                // 1. Novice Human (D=1.0, B=1.0, S_shoot=0)
                float mNov = CWTR_Math.ComputeOptionAPhysicalSpeedMult(CWTR_WeaponClass.Physical_HeavyBow, 1.0f, 1.0f, 0, FiringMode.Normal, 0.75f, 1.35f, 0.70f, 1.85f, 0.80f, 1.35f);
                float pNov = CWTR_Math.ComputeEffectiveProjectileSpeed(baseSpeed, catMult, 1.0f, 260.0f, true, 0f, CWTR_WeaponClass.Physical_HeavyBow, mNov, true, true, slowestBullet, 75.0f);
                float dNov = CWTR_Math.ComputeDodgeChance(4.6f, 1.0f, 1.0f, 1.0f, pNov, 0, 0f, DodgeArbitrationMode.Full, 0.15f, 0.65f, 0.75f, true, 0.15f, 1.25f, false, 0.25f);
                TestHarness.AssertNear(mNov, 0.88f, 0.005f, "Novice M_phys_spd");
                TestHarness.AssertNear(pNov, 49.6f, 0.05f, "Novice P_eff");
                TestHarness.AssertNear(dNov, 0.136f, 0.001f, "Novice Dodge");

                // 2. Master Archer (D=1.0, B=1.0, S_shoot=20)
                float mArc = CWTR_Math.ComputeOptionAPhysicalSpeedMult(CWTR_WeaponClass.Physical_HeavyBow, 1.0f, 1.0f, 20, FiringMode.Normal, 0.75f, 1.35f, 0.70f, 1.85f, 0.80f, 1.35f);
                float pArc = CWTR_Math.ComputeEffectiveProjectileSpeed(baseSpeed, catMult, 1.0f, 260.0f, true, 0f, CWTR_WeaponClass.Physical_HeavyBow, mArc, true, true, slowestBullet, 75.0f);
                float dArc = CWTR_Math.ComputeDodgeChance(4.6f, 1.0f, 1.0f, 1.0f, pArc, 0, 0f, DodgeArbitrationMode.Full, 0.15f, 0.65f, 0.75f, true, 0.15f, 1.25f, false, 0.25f);
                TestHarness.AssertNear(mArc, 1.28f, 0.005f, "Master Archer M_phys_spd");
                TestHarness.AssertNear(pArc, 72.1f, 0.05f, "Master Archer P_eff");
                TestHarness.AssertNear(dArc, 0.094f, 0.001f, "Master Archer Dodge");

                // 3. Clumsy Giant (D=2.0, B=2.0, S_shoot=1)
                float mClu = CWTR_Math.ComputeOptionAPhysicalSpeedMult(CWTR_WeaponClass.Physical_HeavyBow, 2.0f, 2.0f, 1, FiringMode.Normal, 0.75f, 1.35f, 0.70f, 1.85f, 0.80f, 1.35f);
                float pClu = CWTR_Math.ComputeEffectiveProjectileSpeed(baseSpeed, catMult, 1.0f, 260.0f, true, 0f, CWTR_WeaponClass.Physical_HeavyBow, mClu, true, true, slowestBullet, 75.0f);
                float dClu = CWTR_Math.ComputeDodgeChance(4.6f, 1.0f, 1.0f, 1.0f, pClu, 0, 0f, DodgeArbitrationMode.Full, 0.15f, 0.65f, 0.75f, true, 0.15f, 1.25f, false, 0.25f);
                TestHarness.AssertNear(mClu, 1.31f, 0.005f, "Clumsy Giant M_phys_spd");
                TestHarness.AssertNear(pClu, 73.9f, 0.05f, "Clumsy Giant P_eff");
                TestHarness.AssertNear(dClu, 0.091f, 0.001f, "Clumsy Giant Dodge");

                // 4. Master Giant (D=2.0, B=2.0, S_shoot=20 -> 1.35x bow cap)
                float mGia = CWTR_Math.ComputeOptionAPhysicalSpeedMult(CWTR_WeaponClass.Physical_HeavyBow, 2.0f, 2.0f, 20, FiringMode.Normal, 0.75f, 1.35f, 0.70f, 1.85f, 0.80f, 1.35f);
                float pGia = CWTR_Math.ComputeEffectiveProjectileSpeed(baseSpeed, catMult, 1.0f, 260.0f, true, 0f, CWTR_WeaponClass.Physical_HeavyBow, mGia, true, true, slowestBullet, 75.0f);
                float dGia = CWTR_Math.ComputeDodgeChance(4.6f, 1.0f, 1.0f, 1.0f, pGia, 0, 0f, DodgeArbitrationMode.Full, 0.15f, 0.65f, 0.75f, true, 0.15f, 1.25f, false, 0.25f);
                TestHarness.AssertNear(mGia, 1.35f, 0.001f, "Master Giant M_phys_spd bow cap");
                TestHarness.AssertNear(pGia, 76.1f, 0.05f, "Master Giant P_eff");
                TestHarness.AssertNear(dGia, 0.089f, 0.001f, "Master Giant Dodge");
            });

            TestHarness.Run("T-MATH-04", "Section 6B Master Giant Pilum_Thrown (1.85x cap, 48.1, 14.0%) & Explosive Mode Lock", () =>
            {
                const float pilumBase = 26.0f;
                float mPilum = CWTR_Math.ComputeOptionAPhysicalSpeedMult(CWTR_WeaponClass.Physical_Thrown_Reusable, 2.0f, 2.0f, 20, FiringMode.Normal, 0.75f, 1.35f, 0.70f, 1.85f, 0.80f, 1.35f);
                float pPilum = CWTR_Math.ComputeEffectiveProjectileSpeed(pilumBase, 1.00f, 1.0f, 260.0f, true, 0f, CWTR_WeaponClass.Physical_Thrown_Reusable, mPilum, true, true, 92.0f, 75.0f);
                float dPilum = CWTR_Math.ComputeDodgeChance(4.6f, 1.0f, 1.0f, 1.0f, pPilum, 0, 0f, DodgeArbitrationMode.Full, 0.15f, 0.65f, 0.75f, true, 0.15f, 1.25f, false, 0.25f);
                float dBaseline = CWTR_Math.ComputeDodgeChance(4.6f, 1.0f, 1.0f, 1.0f, pilumBase, 0, 0f, DodgeArbitrationMode.Full, 0.15f, 0.65f, 0.75f, true, 0.15f, 1.25f, false, 0.25f);

                TestHarness.AssertNear(mPilum, 1.85f, 0.001f, "Pilum thrown cap");
                TestHarness.AssertNear(pPilum, 48.1f, 0.05f, "Pilum P_eff");
                TestHarness.AssertNear(dPilum, 0.140f, 0.001f, "Pilum Master Giant Dodge");
                TestHarness.AssertNear(dBaseline, 0.260f, 0.001f, "Pilum baseline Dodge");

                // Explosive thrown ignores FiringMode speed coupling (locked to Normal 1.00x)
                float mGrenadeMax = CWTR_Math.ComputeOptionAPhysicalSpeedMult(CWTR_WeaponClass.Physical_Thrown_Explosive, 1.0f, 1.0f, 6, FiringMode.MaxEffort, 0.75f, 1.35f, 0.70f, 1.85f, 0.80f, 1.35f);
                float mGrenadeGiant = CWTR_Math.ComputeOptionAPhysicalSpeedMult(CWTR_WeaponClass.Physical_Thrown_Explosive, 2.0f, 2.0f, 20, FiringMode.NonLethal, 0.75f, 1.35f, 0.70f, 1.85f, 0.80f, 1.35f);
                TestHarness.AssertNear(mGrenadeMax, 1.00f, 0.001f, "Thrown explosive ignores MaxEffort coupling");
                TestHarness.AssertNear(mGrenadeGiant, 1.85f, 0.001f, "Thrown explosive scales giant arm up to 1.85x");
            });

            TestHarness.Run("T-MATH-05", "F_sight = 0.15 blind cap & F_fatigue = 0.75^n consecutive dodge decay", () =>
            {
                // Baseline 15% at P_eff = 45.0
                float blindZero = CWTR_Math.ComputeDodgeChance(4.6f, 1.0f, 0.0f, 1.0f, 45.0f, 0, 0f, DodgeArbitrationMode.Full, 0.15f, 0.65f, 0.75f, true, 0.15f, 1.25f, false, 0.25f);
                float blindLow = CWTR_Math.ComputeDodgeChance(4.6f, 1.0f, 0.05f, 1.0f, 45.0f, 0, 0f, DodgeArbitrationMode.Full, 0.15f, 0.65f, 0.75f, true, 0.15f, 1.25f, false, 0.25f);
                float bionicSight = CWTR_Math.ComputeDodgeChance(4.6f, 1.0f, 2.0f, 1.0f, 45.0f, 0, 0f, DodgeArbitrationMode.Full, 0.15f, 0.65f, 0.75f, true, 0.15f, 1.25f, false, 0.25f);
                float sightDisabled = CWTR_Math.ComputeDodgeChance(4.6f, 1.0f, 0.0f, 1.0f, 45.0f, 0, 0f, DodgeArbitrationMode.Full, 0.15f, 0.65f, 0.75f, false, 0.15f, 1.25f, false, 0.25f);

                TestHarness.AssertNear(blindZero, 0.15f * 0.15f, 0.0001f, "Blind sight=0 floor 0.15x");
                TestHarness.AssertNear(blindLow, 0.15f * 0.15f, 0.0001f, "Blind sight=0.05 floor 0.15x");
                TestHarness.AssertNear(bionicSight, 0.15f * 1.25f, 0.0001f, "Enhanced sight cap 1.25x");
                TestHarness.AssertNear(sightDisabled, 0.15f, 0.0001f, "useSight=false ignores sight=0");

                // Burst dodge fatigue decay 0.75^n
                float d0 = CWTR_Math.ComputeDodgeChance(4.6f, 1.0f, 1.0f, 1.0f, 45.0f, 0, 0f, DodgeArbitrationMode.Full, 0.15f, 0.65f, 0.75f, true, 0.15f, 1.25f, false, 0.25f);
                float d1 = CWTR_Math.ComputeDodgeChance(4.6f, 1.0f, 1.0f, 1.0f, 45.0f, 1, 0f, DodgeArbitrationMode.Full, 0.15f, 0.65f, 0.75f, true, 0.15f, 1.25f, false, 0.25f);
                float d2 = CWTR_Math.ComputeDodgeChance(4.6f, 1.0f, 1.0f, 1.0f, 45.0f, 2, 0f, DodgeArbitrationMode.Full, 0.15f, 0.65f, 0.75f, true, 0.15f, 1.25f, false, 0.25f);
                float dNeg = CWTR_Math.ComputeDodgeChance(4.6f, 1.0f, 1.0f, 1.0f, 45.0f, -3, 0f, DodgeArbitrationMode.Full, 0.15f, 0.65f, 0.75f, true, 0.15f, 1.25f, false, 0.25f);

                TestHarness.AssertNear(d0, 0.15f, 0.0001f, "0 dodges");
                TestHarness.AssertNear(d1, 0.15f * 0.75f, 0.0001f, "1 dodge (0.75^1)");
                TestHarness.AssertNear(d2, 0.15f * 0.5625f, 0.0001f, "2 dodges (0.75^2)");
                TestHarness.AssertNear(dNeg, 0.15f, 0.0001f, "Negative dodge count clamped to 0");
            });

            TestHarness.Run("T-MATH-06", "Section 6C Minigun (10 kg) heavy firearm handling worked examples", () =>
            {
                float wAtMin = CWTR_Math.ComputeHeavyFirearmMassWeight(4.0f, 4.0f, 10.0f);
                float wMid = CWTR_Math.ComputeHeavyFirearmMassWeight(7.0f, 4.0f, 10.0f);
                float wFull = CWTR_Math.ComputeHeavyFirearmMassWeight(10.0f, 4.0f, 10.0f);
                float wWarcasket = CWTR_Math.ComputeHeavyFirearmMassWeight(55.0f, 4.0f, 10.0f);

                TestHarness.AssertNear(wAtMin, 0.0f, 0.0001f, "4.0 kg weight");
                TestHarness.AssertNear(wMid, 0.5f, 0.0001f, "7.0 kg weight");
                TestHarness.AssertNear(wFull, 1.0f, 0.0001f, "10.0 kg Minigun weight");
                TestHarness.AssertNear(wWarcasket, 1.0f, 0.0001f, "55.0 kg saturated weight");

                float hStd = CWTR_Math.ComputePawnHandlingCapacity(1.0f, 1.0f, 1.0f);
                float fStd = CWTR_Math.ComputeHeavyFirearmHandlingFactor(1.0f, 1.0f, 1.0f, wFull);
                TestHarness.AssertNear(hStd, 1.00f, 0.001f, "Std human H_pawn");
                TestHarness.AssertNear(fStd, 1.00f, 0.001f, "Std human Factor_handle");

                float hSmall = CWTR_Math.ComputePawnHandlingCapacity(0.5f, 0.8f, 0.7f);
                float fSmall = CWTR_Math.ComputeHeavyFirearmHandlingFactor(0.5f, 0.8f, 0.7f, wFull);
                TestHarness.AssertNear(hSmall, 0.58f, 0.01f, "Small/injured H_pawn");
                TestHarness.AssertNear(fSmall, 0.79f, 0.005f, "Small/injured Factor_handle");

                float hGiant = CWTR_Math.ComputePawnHandlingCapacity(2.0f, 1.2f, 1.5f);
                float fGiant = CWTR_Math.ComputeHeavyFirearmHandlingFactor(2.0f, 1.2f, 1.5f, wFull);
                TestHarness.AssertNear(hGiant, 1.71f, 0.01f, "Bionic giant H_pawn");
                TestHarness.AssertNear(fGiant, 1.36f, 0.005f, "Bionic giant Factor_handle");

                // Safety clamps [0.55x, 1.40x]
                TestHarness.AssertNear(CWTR_Math.ComputeHeavyFirearmHandlingFactor(0.05f, 0.01f, 0.01f, 1.0f), 0.55f, 0.001f, "Min clamp");
                TestHarness.AssertNear(CWTR_Math.ComputeHeavyFirearmHandlingFactor(5.0f, 4.0f, 4.0f, 1.0f), 1.40f, 0.001f, "Max clamp");
            });

            TestHarness.Run("T-MATH-07", "Option A firearm-floor ceiling (CWTR_Balanced 82.8 < 92.0 & VanillaNative never slows 80 t/s)", () =>
            {
                float bowCeil = CWTR_Math.ComputePhysicalCeiling(CWTR_WeaponClass.Physical_HeavyBow, 92.0f, 85.0f, 75.0f);
                TestHarness.AssertNear(bowCeil, 82.8f, 0.01f, "P_bow_ceil = 0.90 * 92.0");
                TestHarness.AssertTrue(bowCeil < 92.0f, "Bow ceiling strictly below Bullet_LMG 92.0");

                // High-base bow pushed by Master Giant capped at 82.8 under CWTR_Balanced
                float fastBowSpeed = CWTR_Math.ComputeEffectiveProjectileSpeed(70.0f, 1.15f, 1.0f, 260.0f, true, 0f, CWTR_WeaponClass.Physical_HeavyBow, 1.35f, true, true, 92.0f, 75.0f);
                TestHarness.AssertNear(fastBowSpeed, 82.8f, 0.01f, "Fast bow clamped at 82.8");

                // Cap >= 85 hard max even when slowestBullet = 120
                float hardMaxBowCeil = CWTR_Math.ComputePhysicalCeiling(CWTR_WeaponClass.Physical_LightBow, 120.0f, 85.0f, 75.0f);
                TestHarness.AssertNear(hardMaxBowCeil, 85.0f, 0.01f, "Hard bow ceiling 85.0");

                // VanillaNative (catMult=1.0) with 80 t/s YeetBlades shuriken (P_thrown_ceil = 75.0):
                // Max(P_native=80, P_thrown_ceil=75) = 80.0 -> never throttles 80 t/s shuriken down to 75!
                float shurikenMaster = CWTR_Math.ComputeEffectiveProjectileSpeed(80.0f, 1.00f, 1.0f, 260.0f, true, 0f, CWTR_WeaponClass.Physical_Thrown_Reusable, 1.85f, true, true, 92.0f, 75.0f);
                TestHarness.AssertNear(shurikenMaster, 80.0f, 0.001f, "80 t/s shuriken never slowed below native 80");

                float shurikenNovice = CWTR_Math.ComputeEffectiveProjectileSpeed(80.0f, 1.00f, 1.0f, 260.0f, true, 0f, CWTR_WeaponClass.Physical_Thrown_Reusable, 0.88f, true, true, 92.0f, 75.0f);
                TestHarness.AssertNear(shurikenNovice, 70.4f, 0.05f, "Novice still throws slower than native");

                // VanillaNative fast modded arrow (90 t/s > 82.8 ceil): Max(90, 82.8) preserves 90
                float fastModArrow = CWTR_Math.ComputeEffectiveProjectileSpeed(90.0f, 1.00f, 1.0f, 260.0f, true, 0f, CWTR_WeaponClass.Physical_LightBow, 1.35f, true, true, 92.0f, 75.0f);
                TestHarness.AssertNear(fastModArrow, 90.0f, 0.001f, "VanillaNative fast arrow not slowed below 90");

                // Uncapped (capBelowFirearms = false)
                float uncappedBow = CWTR_Math.ComputeEffectiveProjectileSpeed(70.0f, 1.15f, 1.0f, 260.0f, true, 0f, CWTR_WeaponClass.Physical_HeavyBow, 1.35f, true, false, 92.0f, 75.0f);
                TestHarness.AssertNear(uncappedBow, 70.0f * 1.15f * 1.35f, 0.01f, "Uncapped bow speed");
            });

            TestHarness.Run("T-MATH-08", "Zero/NaN safety guards & SuppressManipWeight", () =>
            {
                TestHarness.AssertNear(CWTR_Math.Clamp(float.NaN, 0.35f, 3.0f), 0.35f, 0.0001f, "NaN clamp returns min");
                TestHarness.AssertNear(CWTR_Math.ComputeManipulationMult(0.0f, 2.0f, 0.25f, 3.0f), 0.25f, 0.0001f, "manip=0 floor");
                TestHarness.AssertNear(CWTR_Math.ComputeBodySizeDmg(0.0f), 0.50f, 0.0001f, "bodySize=0 dmg floor");
                TestHarness.AssertNear(CWTR_Math.ComputeBodySizeRng(0.0f), 0.60f, 0.0001f, "bodySize=0 rng floor");

                float hZero = CWTR_Math.ComputePawnHandlingCapacity(0.0f, 0.0f, 0.0f);
                TestHarness.AssertTrue(!float.IsNaN(hZero) && !float.IsInfinity(hZero) && hZero > 0.0f, "Handling zero guard");

                float dZero = CWTR_Math.ComputeDodgeChance(0.0f, 0.0f, 0.0f, 0.0f, 0.0f, 0, 0f, DodgeArbitrationMode.Full, 0.15f, 0.65f, 0.75f, true, 0.15f, 1.25f, false, 0.25f);
                TestHarness.AssertTrue(!float.IsNaN(dZero) && !float.IsInfinity(dZero) && dZero > 0.0f, "Dodge zero guard");

                TestHarness.AssertEqual(CWTR_Math.ComputeOverrideStartingTicks(0.0f, 0.0f), 1, "Zero distance/speed ticks >= 1");
                TestHarness.AssertEqual(CWTR_Math.ComputeOverrideStartingTicks(50.0f, 0.0f), 5000, "Zero speed clamped to 1.0 XML speed (/100) -> 5000 ticks");

                float spdSuppressed = CWTR_Math.ComputePhysicalSpeedFactor(1.0f, 2.5f, 0.70f, 1.20f, 0.60f, true, 0.40f, 2.50f);
                TestHarness.AssertNear(spdSuppressed, 1.12f, 0.0001f, "SuppressManipWeight zeroes wM");
            });

            TestHarness.Run("T-MATH-09", "ClampProtectedHpBeforeDeduction & +10% hysteresis unlock math", () =>
            {
                TestHarness.AssertEqual(CWTR_Math.ClampProtectedHpBeforeDeduction(100, 500), 1, "100 HP - 500 spike -> 1 HP");
                TestHarness.AssertEqual(CWTR_Math.ClampProtectedHpBeforeDeduction(20, 500), 1, "20 HP - 500 spike -> 1 HP");
                TestHarness.AssertEqual(CWTR_Math.ClampProtectedHpBeforeDeduction(100, 30), 70, "Non-lethal loss");
                TestHarness.AssertEqual(CWTR_Math.ClampProtectedHpBeforeDeduction(1, 50), 1, "Already 1 HP stays 1 HP");
                TestHarness.AssertEqual(CWTR_Math.ClampProtectedHpBeforeDeduction(40, -5), 40, "Negative loss clamped to 0");

                TestHarness.AssertEqual(CWTR_Math.ComputeEffectiveAutoStoreThreshold(100, 0.15f, 5), 15, "15% of 100 HP");
                TestHarness.AssertEqual(CWTR_Math.ComputeEffectiveAutoStoreThreshold(200, 0.15f, 5), 30, "15% of 200 HP");
                TestHarness.AssertEqual(CWTR_Math.ComputeEffectiveAutoStoreThreshold(20, 0.15f, 5), 5, "Min HP floor 5 > 3");
                TestHarness.AssertEqual(CWTR_Math.ComputeHysteresisUnlockHp(100, 0.15f, 0.10f), 25, "15% + 10% = 25 HP unlock");
                TestHarness.AssertEqual(CWTR_Math.ComputeHysteresisUnlockHp(100, 0.20f, 0.10f), 30, "20% + 10% = 30 HP unlock");
                TestHarness.AssertEqual(CWTR_Math.ComputeHysteresisUnlockHp(150, 0.15f, 0.10f), 38, "ceil(37.5) = 38");
            });

            TestHarness.Run("T-MATH-10", "Manipulation soft/hard cap, Melee skill curve, and BodySize bounds", () =>
            {
                TestHarness.AssertNear(CWTR_Math.ComputeManipulationMult(0.10f, 2.0f, 0.25f, 3.0f), 0.25f, 0.0001f);
                TestHarness.AssertNear(CWTR_Math.ComputeManipulationMult(1.00f, 2.0f, 0.25f, 3.0f), 1.00f, 0.0001f);
                TestHarness.AssertNear(CWTR_Math.ComputeManipulationMult(2.00f, 2.0f, 0.25f, 3.0f), 2.00f, 0.0001f);
                TestHarness.AssertNear(CWTR_Math.ComputeManipulationMult(4.00f, 2.0f, 0.25f, 3.0f), 2.50f, 0.0001f);
                TestHarness.AssertNear(CWTR_Math.ComputeManipulationMult(10.0f, 2.0f, 0.25f, 3.0f), 3.00f, 0.0001f);

                TestHarness.AssertNear(CWTR_Math.ComputeMeleeSkillMult(-2), 0.85f, 0.0001f);
                TestHarness.AssertNear(CWTR_Math.ComputeMeleeSkillMult(0), 0.85f, 0.0001f);
                TestHarness.AssertNear(CWTR_Math.ComputeMeleeSkillMult(6), 1.00f, 0.0001f);
                TestHarness.AssertNear(CWTR_Math.ComputeMeleeSkillMult(20), 1.35f, 0.0001f);
                TestHarness.AssertNear(CWTR_Math.ComputeMeleeSkillMult(25), 1.35f, 0.0001f);

                TestHarness.AssertNear(CWTR_Math.ComputeBodySizeDmg(1.0f), 1.0f, 0.0001f);
                TestHarness.AssertNear(CWTR_Math.ComputeBodySizeRng(1.0f), 1.0f, 0.0001f);
                TestHarness.AssertNear(CWTR_Math.ComputeBodySizeDmg(4.0f), 2.0f, 0.0001f);
                TestHarness.AssertNear(CWTR_Math.ComputeBodySizeRng(4.0f), 1.8f, 0.0001f);
            });

            TestHarness.Run("T-MATH-11", "Mechanical handling speed factor & SuppressManipWeight", () =>
            {
                TestHarness.AssertNear(CWTR_Math.ComputeMechanicalSpeedFactor(1.0f, 1.0f, 1.0f, false), 1.00f, 0.0001f);
                float bDmg = CWTR_Math.ComputeBodySizeDmg(1.5f);
                float expected = 1.0f + 0.40f * 0.20f + 0.35f * 0.50f + 0.25f * (bDmg - 1.0f);
                TestHarness.AssertNear(CWTR_Math.ComputeMechanicalSpeedFactor(1.2f, 1.5f, bDmg, false), expected, 0.0001f);

                float suppressed = 1.0f + 0.35f * 0.50f + 0.25f * (bDmg - 1.0f);
                TestHarness.AssertNear(CWTR_Math.ComputeMechanicalSpeedFactor(1.2f, 1.5f, bDmg, true), suppressed, 0.0001f);

                TestHarness.AssertNear(CWTR_Math.ComputeMechanicalSpeedFactor(0.25f, 0.5f, 0.5f, false), 0.50f, 0.0001f, "Min clamp 0.50");
                TestHarness.AssertNear(CWTR_Math.ComputeMechanicalSpeedFactor(3.0f, 2.5f, 2.0f, false), 1.85f, 0.0001f, "Max clamp 1.85");
            });

            TestHarness.Run("T-MATH-12", "Dodge arbitration modes, friendly-fire bonus, and maxDodge cap", () =>
            {
                float full = CWTR_Math.ComputeDodgeChance(4.6f, 1.0f, 1.0f, 1.0f, 45.0f, 0, 0.40f, DodgeArbitrationMode.Full, 0.15f, 0.65f, 0.75f, true, 0.15f, 1.25f, false, 0.25f);
                float dim40 = CWTR_Math.ComputeDodgeChance(4.6f, 1.0f, 1.0f, 1.0f, 45.0f, 0, 0.40f, DodgeArbitrationMode.DiminishingWithPreShotEvasion, 0.15f, 0.65f, 0.75f, true, 0.15f, 1.25f, false, 0.25f);
                float dim90 = CWTR_Math.ComputeDodgeChance(4.6f, 1.0f, 1.0f, 1.0f, 45.0f, 0, 0.90f, DodgeArbitrationMode.DiminishingWithPreShotEvasion, 0.15f, 0.65f, 0.75f, true, 0.15f, 1.25f, false, 0.25f);
                float yieldExt = CWTR_Math.ComputeDodgeChance(4.6f, 1.0f, 1.0f, 1.0f, 45.0f, 0, 0.20f, DodgeArbitrationMode.YieldToExternal, 0.15f, 0.65f, 0.75f, true, 0.15f, 1.25f, false, 0.25f);
                float yieldZero = CWTR_Math.ComputeDodgeChance(4.6f, 1.0f, 1.0f, 1.0f, 45.0f, 0, 0.00f, DodgeArbitrationMode.YieldToExternal, 0.15f, 0.65f, 0.75f, true, 0.15f, 1.25f, false, 0.25f);
                float ffBonus = CWTR_Math.ComputeDodgeChance(4.6f, 1.0f, 1.0f, 1.0f, 45.0f, 0, 0.00f, DodgeArbitrationMode.Full, 0.15f, 0.65f, 0.75f, true, 0.15f, 1.25f, true, 0.25f);
                float capped = CWTR_Math.ComputeDodgeChance(20.0f, 3.0f, 2.0f, 0.2f, 15.0f, 0, 0.00f, DodgeArbitrationMode.Full, 0.15f, 0.65f, 0.75f, true, 0.15f, 1.25f, true, 0.50f);

                TestHarness.AssertNear(full, 0.15f, 0.0001f, "Full ignores pre-shot evasion");
                TestHarness.AssertNear(dim40, 0.09f, 0.0001f, "Diminishing 1 - 0.4 = 0.6x");
                TestHarness.AssertNear(dim90, 0.0375f, 0.0001f, "Diminishing floor 0.25x");
                TestHarness.AssertNear(yieldExt, 0.0f, 0.0001f, "YieldToExternal when preShot > 0");
                TestHarness.AssertNear(yieldZero, 0.15f, 0.0001f, "YieldToExternal when preShot == 0");
                TestHarness.AssertNear(ffBonus, 0.1875f, 0.0001f, "Friendly fire +25%");
                TestHarness.AssertNear(capped, 0.65f, 0.0001f, "Max dodge cap 65%");
            });

            TestHarness.Run("T-MATH-13", "FiringMode multiplier table & ExternalPassthrough effective speed", () =>
            {
                CWTR_Math.GetModeMultipliers(FiringMode.NonLethal, out float d1, out float ap1, out float r1, out float ds1, out float ps1, out float w1);
                TestHarness.AssertNear(d1, 0.50f, 0.0001f);
                TestHarness.AssertNear(ap1, 0.25f, 0.0001f);
                TestHarness.AssertNear(r1, 0.85f, 0.0001f);
                TestHarness.AssertNear(ds1, 1.00f, 0.0001f);
                TestHarness.AssertNear(ps1, 0.85f, 0.0001f);
                TestHarness.AssertNear(w1, 0.50f, 0.0001f);

                CWTR_Math.GetModeMultipliers(FiringMode.MaxEffort, out float d2, out float ap2, out float r2, out float ds2, out float ps2, out float w2);
                TestHarness.AssertNear(d2, 1.35f, 0.0001f);
                TestHarness.AssertNear(ap2, 1.25f, 0.0001f);
                TestHarness.AssertNear(r2, 1.20f, 0.0001f);
                TestHarness.AssertNear(ds2, 0.80f, 0.0001f);
                TestHarness.AssertNear(ps2, 1.15f, 0.0001f);
                TestHarness.AssertNear(w2, 3.00f, 0.0001f);

                // ExternalPassthrough + Option A ceiling
                float extBow = CWTR_Math.ComputeEffectiveProjectileSpeed(49.0f, 1.15f, 1.0f, 260.0f, false, 70.0f, CWTR_WeaponClass.Physical_HeavyBow, 1.20f, true, true, 92.0f, 75.0f);
                TestHarness.AssertNear(extBow, 82.8f, 0.01f, "External 70 * 1.2 = 84 capped at 82.8");

                // Muscle speed disabled returns pNative
                float noMuscle = CWTR_Math.ComputeEffectiveProjectileSpeed(49.0f, 1.15f, 1.0f, 260.0f, true, 0f, CWTR_WeaponClass.Physical_HeavyBow, 1.35f, false, true, 92.0f, 75.0f);
                TestHarness.AssertNear(noMuscle, 56.35f, 0.01f, "Disabled muscle speed preserves P_native");

                // Firearms ignore muscle speed multiplier
                float firearm = CWTR_Math.ComputeEffectiveProjectileSpeed(70.0f, 2.0f, 1.0f, 260.0f, true, 0f, CWTR_WeaponClass.Firearm_Heavy, 1.50f, true, true, 92.0f, 75.0f);
                TestHarness.AssertNear(firearm, 140.0f, 0.01f, "Firearm ignores physSpeedMult");
            });

            TestHarness.Run("T-MATH-14", "StartingTicksToImpact (speed / 100) & NativeSpeedCeiling (260) clamping", () =>
            {
                TestHarness.AssertEqual(CWTR_Math.ComputeOverrideStartingTicks(30.0f, 100.0f), 30, "30 tiles at 100 XML speed (1.0 tile/tick) = 30 ticks");
                TestHarness.AssertEqual(CWTR_Math.ComputeOverrideStartingTicks(30.0f, 49.588f), 61, "30 tiles at 49.588 XML speed = ceil(60.498) = 61 ticks");

                // Gauss Rifle (220 t/s * 2.00x = 440 -> clamped to 260 t/s ceiling)
                float gaussSpeed = CWTR_Math.ComputeEffectiveProjectileSpeed(220.0f, 2.00f, 1.0f, 260.0f, true, 0f, CWTR_WeaponClass.Firearm_Heavy, 1.0f, true, true, 92.0f, 75.0f);
                TestHarness.AssertNear(gaussSpeed, 260.0f, 0.01f, "Gauss clamped to 260 t/s ceiling");
            });

            TestHarness.Run("T-MATH-15", "Multiplicative MeleeDamageFactor, soft-cap curve, and LightBow weight", () =>
            {
                // Soft-cap curve (soft=3.0, slope=0.50, hard=6.0)
                TestHarness.AssertNear(CWTR_Math.ComputeMeleeDamageMult(0.10f), 0.25f, 0.001f, "Floor 0.25x");
                TestHarness.AssertNear(CWTR_Math.ComputeMeleeDamageMult(1.00f), 1.00f, 0.001f, "Neutral 1.00x");
                TestHarness.AssertNear(CWTR_Math.ComputeMeleeDamageMult(3.00f), 3.00f, 0.001f, "At soft cap 3.00x");
                TestHarness.AssertNear(CWTR_Math.ComputeMeleeDamageMult(5.00f), 4.00f, 0.001f, "Above soft cap 5->4.0x");
                TestHarness.AssertNear(CWTR_Math.ComputeMeleeDamageMult(10.0f), 6.00f, 0.001f, "At hard cap 6.00x");

                // Non-dilution on BodySize=3.0 giant wielding throwing knife (wD=0.85, wB=0.75)
                float bGiantDmg = CWTR_Math.ComputeBodySizeDmg(3.0f); // 2.00x
                float d132 = CWTR_Math.ComputeMeleeDamageMult(1.32f);
                float d223 = CWTR_Math.ComputeMeleeDamageMult(2.23f);
                float mult132 = CWTR_Math.ComputePhysicalDamageFactor(1.0f, 1.0f, 0.35f, 1.0f, 0.45f, d132, 0.85f, bGiantDmg, 0.75f, 0.35f, 5.00f);
                float mult223 = CWTR_Math.ComputePhysicalDamageFactor(1.0f, 1.0f, 0.35f, 1.0f, 0.45f, d223, 0.85f, bGiantDmg, 0.75f, 0.35f, 5.00f);
                float ratio = mult223 / mult132;
                TestHarness.AssertTrue(ratio > 1.55f, "Raising MeleeDmg 1.32->2.23 on Giant raises dmg by >55% (not diluted by BodySize)");
                TestHarness.AssertNear(mult223, 3.58f, 0.02f, "Giant D=2.23 mult ~3.58x");

                // Physical_LightBow (wD=0.55) with D=2.0
                float lightBow = CWTR_Math.ComputePhysicalDamageFactor(1.0f, 1.0f, 0.70f, 1.0f, 0.60f, 2.00f, 0.55f, 1.0f, 0.25f, 0.35f, 5.00f);
                TestHarness.AssertNear(lightBow, 1.55f, 0.001f, "LightBow D=2.0 gives 1.55x");
            });

            TestHarness.EndSuite();
        }
    }
}
