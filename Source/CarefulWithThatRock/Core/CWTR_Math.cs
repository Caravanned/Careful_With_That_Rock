using System;

namespace CarefulWithThatRock.Core
{
    public static class CWTR_Math
    {
        public static float Clamp(float value, float min, float max)
        {
            if (float.IsNaN(value))
            {
                return min;
            }
            if (value < min)
            {
                return min;
            }
            if (value > max)
            {
                return max;
            }
            return value;
        }

        public static float ComputeManipulationMult(float manip, float softCap, float softSlope, float hardCap)
        {
            float m = Math.Max(0.01f, manip);
            if (m <= softCap)
            {
                return Math.Max(0.25f, m);
            }
            return Math.Min(hardCap, softCap + (m - softCap) * softSlope);
        }

        public static float ComputeMeleeSkillMult(int meleeLevel)
        {
            int s = meleeLevel;
            if (s < 0) s = 0;
            if (s > 20) s = 20;
            return 1.0f + (s - 6) * 0.025f;
        }

        public static float ComputeMeleeDamageMult(float meleeDamageFactor)
        {
            return ComputeMeleeDamageMult(meleeDamageFactor, 3.0f, 0.50f, 6.0f);
        }

        public static float ComputeMeleeDamageMult(float meleeDamageFactor, float softCap, float softSlope, float hardCap)
        {
            float d = Math.Max(0.01f, meleeDamageFactor);
            float safeSoft = Math.Max(1.0f, softCap);
            float safeHard = Math.Max(safeSoft, hardCap);
            float safeSlope = Clamp(softSlope, 0.0f, 2.0f);
            if (d <= safeSoft)
            {
                return Math.Max(0.25f, d);
            }
            return Math.Min(safeHard, safeSoft + (d - safeSoft) * safeSlope);
        }

        public static float ComputeBodySizeDmg(float bodySize)
        {
            float b = Math.Max(0.05f, bodySize);
            if (Math.Abs(b - 1.0f) < 0.001f)
            {
                return 1.0f;
            }
            return Clamp((float)Math.Pow(b, 0.75), 0.5f, 2.0f);
        }

        public static float ComputeBodySizeRng(float bodySize)
        {
            float b = Math.Max(0.05f, bodySize);
            if (Math.Abs(b - 1.0f) < 0.001f)
            {
                return 1.0f;
            }
            return Clamp((float)Math.Pow(b, 0.5), 0.6f, 1.8f);
        }

        public static float ComputePhysicalDamageFactor(
            float globalIntensity,
            float mMult, float wM,
            float sMult, float wS,
            float dMult, float wD,
            float bDmg, float wB,
            float minClamp, float maxClamp)
        {
            float baseDelta = (mMult - 1.0f) * wM
                            + (sMult - 1.0f) * wS
                            + (bDmg - 1.0f) * wB;
            float baseFactor = Math.Max(0.10f, 1.0f + globalIntensity * baseDelta);
            float powerFactor = Math.Max(0.10f, 1.0f + globalIntensity * (dMult - 1.0f) * wD);
            return Clamp(baseFactor * powerFactor, minClamp, maxClamp);
        }

        public static float ComputePhysicalRangeFactor(
            float globalIntensity,
            float mMult, float wM,
            float sMult, float wS,
            float dMult, float wD,
            float bRng, float wB,
            float minClamp, float maxClamp)
        {
            float delta = (mMult - 1.0f) * wM
                        + (sMult - 1.0f) * wS
                        + (dMult - 1.0f) * wD
                        + (bRng - 1.0f) * wB;
            return Clamp(1.0f + globalIntensity * delta, minClamp, maxClamp);
        }

        public static float ComputePhysicalSpeedFactor(
            float globalIntensity,
            float mMult, float wM,
            float sMult, float wS,
            bool suppressManipWeight,
            float minClamp, float maxClamp)
        {
            float effectiveWM = suppressManipWeight ? 0.0f : wM;
            float delta = (mMult - 1.0f) * effectiveWM + (sMult - 1.0f) * wS;
            return Clamp(1.0f + globalIntensity * delta, minClamp, maxClamp);
        }

        public static void GetModeMultipliers(
            FiringMode mode,
            out float dmgMult,
            out float apMult,
            out float rngMult,
            out float drawSpdMult,
            out float projSpdMult,
            out float wearMult)
        {
            if (mode == FiringMode.NonLethal)
            {
                dmgMult = 0.50f;
                apMult = 0.25f;
                rngMult = 0.85f;
                drawSpdMult = 1.00f;
                projSpdMult = 0.85f;
                wearMult = 0.50f;
            }
            else if (mode == FiringMode.MaxEffort)
            {
                dmgMult = 1.35f;
                apMult = 1.25f;
                rngMult = 1.20f;
                drawSpdMult = 0.80f;
                projSpdMult = 1.15f;
                wearMult = 3.00f;
            }
            else
            {
                dmgMult = 1.00f;
                apMult = 1.00f;
                rngMult = 1.00f;
                drawSpdMult = 1.00f;
                projSpdMult = 1.00f;
                wearMult = 1.00f;
            }
        }

        public static float ComputeMechanicalSpeedFactor(float mMult, float dMult, float bDmg, bool suppressManipWeight)
        {
            float wM = suppressManipWeight ? 0.0f : 0.40f;
            float val = 1.0f + wM * (mMult - 1.0f) + 0.35f * (dMult - 1.0f) + 0.25f * (bDmg - 1.0f);
            return Clamp(val, 0.50f, 1.85f);
        }

        public static float ComputeHeavyFirearmMassWeight(float effectiveMassKg, float minMassKg, float fullMassKg)
        {
            float span = Math.Max(0.1f, fullMassKg - minMassKg);
            return Clamp((effectiveMassKg - minMassKg) / span, 0.0f, 1.0f);
        }

        public static float ComputePawnHandlingCapacity(float rawBodySize, float rawManip, float rawMeleeDamage)
        {
            double b = Math.Max(0.05, rawBodySize);
            double m = Math.Max(0.01, rawManip);
            double d = Math.Max(0.01, rawMeleeDamage);
            return (float)(Math.Pow(b, 0.5) * Math.Pow(m, 0.5) * Math.Pow(d, 0.25));
        }

        public static float ComputeHeavyFirearmHandlingFactor(float rawBodySize, float rawManip, float rawMeleeDamage, float massWeight)
        {
            float hPawn = ComputePawnHandlingCapacity(rawBodySize, rawManip, rawMeleeDamage);
            return Clamp(1.0f + (hPawn - 1.0f) * 0.50f * massWeight, 0.55f, 1.40f);
        }

        public static float GetQualityWearFactor(int qualityCategoryInt)
        {
            switch (qualityCategoryInt)
            {
                case 0: return 1.50f; // Awful
                case 1: return 1.25f; // Poor
                case 2: return 1.00f; // Normal
                case 3: return 0.85f; // Good
                case 4: return 0.70f; // Excellent
                case 5: return 0.55f; // Masterwork
                case 6: return 0.40f; // Legendary
                default: return 1.00f;
            }
        }

        public static float ComputeRawWearPerShot(
            float baseWear,
            float dRaw,
            float bRaw,
            int sRaw,
            float mRaw,
            float modeWearMult,
            float qualityWearMult,
            float globalWearMult,
            float maxWearCap)
        {
            if (baseWear <= 0.0f || globalWearMult <= 0.0f)
            {
                return 0.0f;
            }
            float fStress = Math.Max(0.25f, dRaw * bRaw);
            int sClamped = sRaw < 0 ? 0 : (sRaw > 20 ? 20 : sRaw);
            float hSkill = Clamp(1.0f - (sClamped - 6) * 0.025f, 0.65f, 1.15f);
            float mSafe = Math.Max(0.01f, mRaw);
            float hManip = Clamp(1.0f / mSafe, 0.70f, 1.50f);
            float raw = baseWear * fStress * hSkill * hManip * modeWearMult * qualityWearMult * globalWearMult;
            if (maxWearCap > 0.0f && raw > maxWearCap)
            {
                return maxWearCap;
            }
            return Math.Max(0.0f, raw);
        }

        public static bool IsBowClass(CWTR_WeaponClass cls)
        {
            return cls == CWTR_WeaponClass.Physical_LightBow || cls == CWTR_WeaponClass.Physical_HeavyBow;
        }

        public static bool IsThrownOrSlingClass(CWTR_WeaponClass cls)
        {
            return cls == CWTR_WeaponClass.Physical_Sling
                || cls == CWTR_WeaponClass.Physical_Thrown_Reusable
                || cls == CWTR_WeaponClass.Physical_Thrown_OneUse
                || cls == CWTR_WeaponClass.Physical_Thrown_Explosive;
        }

        public static float ComputeOptionAPhysicalSpeedMult(
            CWTR_WeaponClass cls,
            float meleeDamageFactor,
            float bodySize,
            int shootingLevel,
            FiringMode mode,
            float bowMin, float bowMax,
            float thrownMin, float thrownMax,
            float whipMin, float whipMax)
        {
            float d = Math.Max(0.05f, meleeDamageFactor);
            float b = Math.Max(0.05f, bodySize);
            float fStr = 1.0f + ((d * (float)Math.Pow(b, 0.5)) - 1.0f) * 0.25f;
            int sh = shootingLevel < 0 ? 0 : (shootingLevel > 20 ? 20 : shootingLevel);
            float tShoot = 1.0f + (sh - 6) * 0.02f;

            float dTmp, apTmp, rTmp, spdTmp, mModeSpd, wTmp;
            FiringMode effMode = cls == CWTR_WeaponClass.Physical_Thrown_Explosive ? FiringMode.Normal : mode;
            GetModeMultipliers(effMode, out dTmp, out apTmp, out rTmp, out spdTmp, out mModeSpd, out wTmp);

            float raw = fStr * tShoot * mModeSpd;
            if (IsBowClass(cls))
            {
                return Clamp(raw, bowMin, bowMax);
            }
            if (cls == CWTR_WeaponClass.Physical_Whip)
            {
                return Clamp(raw, whipMin, whipMax);
            }
            if (IsThrownOrSlingClass(cls))
            {
                return Clamp(raw, thrownMin, thrownMax);
            }
            return 1.0f;
        }

        public static float ComputePhysicalCeiling(
            CWTR_WeaponClass cls,
            float slowestDetectedBulletSpeed,
            float bowCapHardMax,
            float thrownCeiling)
        {
            if (IsBowClass(cls) || cls == CWTR_WeaponClass.Physical_Whip)
            {
                float safeBullet = slowestDetectedBulletSpeed > 1.0f ? slowestDetectedBulletSpeed : 92.0f;
                return Math.Min(bowCapHardMax, 0.90f * safeBullet);
            }
            return thrownCeiling;
        }

        public static float ComputeEffectiveProjectileSpeed(
            float baseSpeed,
            float catMult,
            float globalMult,
            float nativeCeil,
            bool isNativeOwner,
            float externalSpeed,
            CWTR_WeaponClass cls,
            float physSpeedMult,
            bool enableMuscleSpeed,
            bool capBelowFirearms,
            float slowestHumanBulletSpeed,
            float thrownCeil)
        {
            float pNative = isNativeOwner
                ? Math.Min(nativeCeil, baseSpeed * catMult * globalMult)
                : Math.Max(1.0f, externalSpeed);

            if (!enableMuscleSpeed)
            {
                return Math.Max(1.0f, pNative);
            }

            if (!IsBowClass(cls) && !IsThrownOrSlingClass(cls) && cls != CWTR_WeaponClass.Physical_Whip)
            {
                return Math.Max(1.0f, pNative);
            }

            float raw = pNative * physSpeedMult;
            if (!capBelowFirearms)
            {
                return Math.Max(1.0f, raw);
            }

            float pCeil = ComputePhysicalCeiling(cls, slowestHumanBulletSpeed, 85.0f, thrownCeil);
            float effectiveCeil = Math.Max(pNative, pCeil);
            return Math.Max(1.0f, Math.Min(raw, effectiveCeil));
        }

        public static int ComputeOverrideStartingTicks(float distance, float effectiveSpeed)
        {
            float pSafe = Math.Max(1.0f, effectiveSpeed);
            double ticks = Math.Ceiling(Math.Max(0.0f, distance) / (pSafe / 100.0));
            return Math.Max(1, (int)ticks);
        }

        public static float ComputeDodgeChance(
            float moveSpeed,
            float manip,
            float sight,
            float bodySize,
            float effectiveProjSpeed,
            int recentDodgeCount,
            float preShotEvasion,
            DodgeArbitrationMode arbMode,
            float baseDodge,
            float maxDodge,
            float fatigueDecay,
            bool useSight,
            float sightFloor,
            float sightCap,
            bool isFriendlyFire,
            float friendlyFireBonus)
        {
            if (arbMode == DodgeArbitrationMode.YieldToExternal && preShotEvasion > 0.0f)
            {
                return 0.0f;
            }

            float fMove = Clamp(Math.Max(0.01f, moveSpeed) / 4.6f, 0.25f, 2.50f);
            float fManip = Clamp(Math.Max(0.01f, manip), 0.25f, 2.00f);
            float fSight = useSight ? Clamp(Math.Max(0.0f, sight), sightFloor, sightCap) : 1.0f;
            double bSafe = Math.Max(0.05, bodySize);
            float fSize = Clamp((float)(1.0 / Math.Pow(bSafe, 0.75)), 0.35f, 2.00f);
            float pSafe = Math.Max(1.0f, effectiveProjSpeed);
            float fProj = Clamp(45.0f / pSafe, 0.10f, 2.00f);
            int nDodges = recentDodgeCount < 0 ? 0 : recentDodgeCount;
            float fFatigue = (float)Math.Pow(Clamp(fatigueDecay, 0.10f, 1.0f), nDodges);

            float fArb = 1.0f;
            if (arbMode == DodgeArbitrationMode.DiminishingWithPreShotEvasion && preShotEvasion > 0.0f)
            {
                fArb = Clamp(1.0f - preShotEvasion, 0.25f, 1.0f);
            }

            float ffMult = isFriendlyFire ? (1.0f + Math.Max(0.0f, friendlyFireBonus)) : 1.0f;
            float chance = baseDodge * fMove * fManip * fSight * fSize * fProj * fFatigue * fArb * ffMult;
            return Clamp(chance, 0.0f, maxDodge);
        }

        public static int ComputeEffectiveAutoStoreThreshold(int maxHp, float thresholdPct, int minHpFloor)
        {
            double scaled = Math.Round((double)Math.Max(1, maxHp) * Clamp(thresholdPct, 0.01f, 0.90f), 4);
            int pctHp = (int)Math.Ceiling(scaled);
            return Math.Max(minHpFloor, pctHp);
        }

        public static int ComputeHysteresisUnlockHp(int maxHp, float thresholdPct, float hysteresisPct)
        {
            double scaled = Math.Round((double)Math.Max(1, maxHp) * Clamp(thresholdPct + hysteresisPct, 0.01f, 0.99f), 4);
            return (int)Math.Ceiling(scaled);
        }

        public static int ClampProtectedHpBeforeDeduction(int currentHp, int hpLoss)
        {
            int safeLoss = Math.Max(0, hpLoss);
            return Math.Max(1, currentHp - safeLoss);
        }

        public static float ApplyLightThrownDamageGuardrail(
            CWTR_WeaponClass cls,
            float weaponMassKg,
            bool capEnabled,
            float maxMassKg,
            float capMax,
            float computedDamageFactor)
        {
            if (!capEnabled)
            {
                return computedDamageFactor;
            }
            if (cls != CWTR_WeaponClass.Physical_Thrown_Reusable && cls != CWTR_WeaponClass.Physical_Thrown_OneUse)
            {
                return computedDamageFactor;
            }
            if (weaponMassKg > 0.0f && weaponMassKg < maxMassKg)
            {
                float safeCap = Math.Max(1.0f, capMax);
                return Math.Min(computedDamageFactor, safeCap);
            }
            return computedDamageFactor;
        }

        public static float ComputeInjuryHealingRecoveryMult(float injuryHealingFactor)
        {
            double safeHeal = Math.Max(0.05, injuryHealingFactor);
            return Clamp((float)Math.Pow(safeHeal, 0.75), 0.50f, 3.00f);
        }

        public static float ComputeHeavyRecoilStrainPerShot(
            float effectiveMassKg,
            float minMassKg,
            float fullMassKg,
            float rawBodySize,
            float rawManip,
            float rawMeleeDamage,
            int effectiveBurstCount,
            bool bracedInCover,
            bool isMoving,
            float fleshyLimbRatio,
            float globalRecoilMult)
        {
            if (globalRecoilMult <= 0.0f || fleshyLimbRatio <= 0.001f)
            {
                return 0.0f;
            }
            float massWeight = ComputeHeavyFirearmMassWeight(effectiveMassKg, minMassKg, fullMassKg);
            if (massWeight <= 0.0f)
            {
                return 0.0f;
            }
            float hPawn = Math.Max(0.25f, ComputePawnHandlingCapacity(rawBodySize, rawManip, rawMeleeDamage));
            // Strong/large pawns absorb recoil much better; weak/small pawns strain faster.
            float weaknessFactor = Clamp(1.10f / hPawn, 0.20f, 2.25f);
            int clampedBurst = effectiveBurstCount < 1 ? 1 : (effectiveBurstCount > 12 ? 12 : effectiveBurstCount);
            float burstNorm = (float)Math.Pow(clampedBurst, 0.75);
            float stanceMult = 1.0f;
            if (bracedInCover)
            {
                stanceMult *= 0.65f;
            }
            if (isMoving)
            {
                stanceMult *= 1.50f;
            }
            float basePerBurst = 0.035f * massWeight * weaknessFactor * stanceMult * fleshyLimbRatio * globalRecoilMult;
            return Clamp(basePerBurst / burstNorm, 0.0f, 0.12f);
        }

        public static float ComputePulledMuscleRiskChance(float currentStrainSeverity, float fleshyLimbRatio)
        {
            if (currentStrainSeverity < 0.70f || fleshyLimbRatio <= 0.001f)
            {
                return 0.0f;
            }
            // Linearly ramps from 4% at 0.70 strain to 20% at 1.00 strain, scaled by fleshy limb ratio.
            float t = Clamp((currentStrainSeverity - 0.70f) / 0.30f, 0.0f, 1.0f);
            return Clamp((0.04f + 0.16f * t) * fleshyLimbRatio, 0.0f, 0.35f);
        }

        public static int ComputeExplosiveDiveMaxSteps(float moveSpeed)
        {
            if (float.IsNaN(moveSpeed) || moveSpeed <= 0.0f)
            {
                return 0;
            }
            if (moveSpeed < 5.5f)
            {
                return 1;
            }
            if (moveSpeed < 8.0f)
            {
                return 2;
            }
            return 3;
        }
    }
}
