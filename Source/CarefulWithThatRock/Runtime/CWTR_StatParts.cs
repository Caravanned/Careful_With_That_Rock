using System;
using RimWorld;
using Verse;
using CarefulWithThatRock.Core;

namespace CarefulWithThatRock.Runtime
{
    public static class CWTR_StatPartHelper
    {
        [ThreadStatic]
        private static int _recursionDepth;

        public static float ComputeSpeedFactor(StatRequest req, bool isCooldown, out ThingWithComps primaryWeapon)
        {
            primaryWeapon = null;
            if (_recursionDepth > 0)
            {
                return 1.0f;
            }

            CompatLocks locks = CWTR_ModContext.Locks;
            if (locks != null && locks.CEStandby)
            {
                return 1.0f;
            }

            CWTR_Settings settings = CWTR_ModContext.Settings;
            if (settings == null)
            {
                return 1.0f;
            }

            Pawn pawn = req.Thing as Pawn;
            if (pawn == null)
            {
                pawn = req.Pawn;
            }
            if (pawn == null || pawn.equipment == null)
            {
                return 1.0f;
            }

            ThingWithComps primary = pawn.equipment.Primary;
            if (primary == null || primary.def == null)
            {
                return 1.0f;
            }

            WeaponClassificationRecord rec = CWTR_ModContext.GetRecord(primary.def);
            if (rec == null || !rec.HasEntitlement(WeaponEntitlementFlags.ScaleHandling))
            {
                return 1.0f;
            }

            _recursionDepth++;
            try
            {
                ICWTR_PawnSnapshotCache snapshots = CWTR_ModContext.Snapshots;
                if (snapshots == null)
                {
                    return 1.0f;
                }

                SnapshotPayload snap = snapshots.GetSnapshot(pawn);
                if (snap == null)
                {
                    return 1.0f;
                }

                primaryWeapon = primary;

                if (rec.WeaponClass == CWTR_WeaponClass.Firearm_Heavy)
                {
                    if (!settings.enableHeavyFirearmHandling)
                    {
                        return 1.0f;
                    }
                    if (pawn.RaceProps == null)
                    {
                        return 1.0f;
                    }
                    if (pawn.RaceProps.IsMechanoid && settings.exemptMechanoidsFromHeavyGunPenalty)
                    {
                        return 1.0f;
                    }
                    if (!pawn.RaceProps.Humanlike && !pawn.RaceProps.IsMechanoid)
                    {
                        return 1.0f;
                    }
                    if (snap.IsMechanoidOrVehicle && !pawn.RaceProps.IsMechanoid)
                    {
                        return 1.0f;
                    }

                    float mass = (rec.IsSpecialUniqueOrPersonaDef || rec.BaseMass <= 0.0f)
                        ? SafeGetWeaponMass(primary)
                        : rec.BaseMass;
                    float effectiveMass = (rec.HasVefHeavyExt && rec.VefIsHeavy) ? Math.Max(mass, 7.0f) : mass;
                    float massWeight = CWTR_Math.ComputeHeavyFirearmMassWeight(
                        effectiveMass,
                        settings.heavyFirearmMinMassKg,
                        settings.heavyFirearmFullScaleMassKg);
                    if (massWeight <= 0.0f)
                    {
                        return 1.0f;
                    }

                    return CWTR_Math.ComputeHeavyFirearmHandlingFactor(
                        snap.RawBodySize,
                        snap.RawManip,
                        snap.RawMeleeDamage,
                        massWeight);
                }

                if (!settings.enableCombatScaling || !snap.IsScalingEligiblePawn)
                {
                    return 1.0f;
                }

                bool suppressManip = isCooldown && locks != null && locks.ManipCooldownOwner == ManipCooldownOwnerMode.SuppressManipWeight;

                bool useMechanicalHandling = rec.WeaponClass == CWTR_WeaponClass.Mechanical_Standard
                    || rec.WeaponClass == CWTR_WeaponClass.Mechanical_Compound
                    || (CWTR_Math.IsBowClass(rec.WeaponClass) && settings.bowScalingModel == BowScalingModel.MechanicalHandlingOnly);
                if (useMechanicalHandling)
                {
                    return CWTR_Math.ComputeMechanicalSpeedFactor(
                        snap.ManipMult,
                        snap.MeleeDamageMult,
                        snap.BodySizeDmg,
                        suppressManip);
                }

                float basePhysicalSpeed = CWTR_Math.ComputePhysicalSpeedFactor(
                    settings.globalScalingIntensity,
                    snap.ManipMult,
                    rec.WManipulation,
                    snap.MeleeSkillMult,
                    rec.WMeleeSkill,
                    suppressManip,
                    settings.speedClampMin,
                    settings.speedClampMax);

                float modeSpeedMult = 1.0f;
                if (settings.enableFiringModes && rec.HasEntitlement(WeaponEntitlementFlags.FiringModes) && CWTR_ModContext.AutoStore != null)
                {
                    FiringMode mode = CWTR_ModContext.AutoStore.GetActiveFiringMode(primary, pawn);
                    float dmgTmp;
                    float apTmp;
                    float rngTmp;
                    float projTmp;
                    float wearTmp;
                    CWTR_Math.GetModeMultipliers(mode, out dmgTmp, out apTmp, out rngTmp, out modeSpeedMult, out projTmp, out wearTmp);
                }

                return basePhysicalSpeed * modeSpeedMult;
            }
            finally
            {
                _recursionDepth--;
            }
        }

        public static float SafeGetWeaponMass(Thing weapon)
        {
            if (weapon == null)
            {
                return 0.0f;
            }
            try
            {
                if (StatDefOf.Mass != null)
                {
                    return weapon.GetStatValue(StatDefOf.Mass, true, -1);
                }
            }
            catch
            {
            }
            return weapon.def != null ? weapon.def.BaseMass : 0.0f;
        }

        public static void ApplyTransform(StatRequest req, ref float val, bool isCooldown)
        {
            ThingWithComps weapon;
            float factor = ComputeSpeedFactor(req, isCooldown, out weapon);
            if (float.IsNaN(factor) || float.IsInfinity(factor) || factor <= 0.01f)
            {
                return;
            }
            if (Math.Abs(factor - 1.0f) < 0.0005f)
            {
                return;
            }
            val /= factor;
        }

        public static string BuildExplanation(StatRequest req, bool isCooldown)
        {
            ThingWithComps weapon;
            float factor = ComputeSpeedFactor(req, isCooldown, out weapon);
            if (weapon == null || float.IsNaN(factor) || float.IsInfinity(factor) || factor <= 0.01f)
            {
                return null;
            }
            if (Math.Abs(factor - 1.0f) < 0.001f)
            {
                return null;
            }

            float statMult = 1.0f / factor;
            Pawn pawn = req.Thing as Pawn;
            if (pawn == null)
            {
                pawn = req.Pawn;
            }
            string modeNote = string.Empty;
            if (pawn != null && CWTR_ModContext.AutoStore != null)
            {
                FiringMode mode = CWTR_ModContext.AutoStore.GetActiveFiringMode(weapon, pawn);
                if (mode != FiringMode.Normal)
                {
                    modeNote = ", " + CWTR_AutoStoreUtility.GetFiringModeLabel(mode);
                }
            }
            return string.Format(
                "CWTR ({0}{1}): x{2:F2} ({3} speed {4:F2}x)",
                weapon.LabelCap,
                modeNote,
                statMult,
                isCooldown ? "recovery" : "draw",
                factor);
        }
    }

    public static class CWTR_WeaponStatHelper
    {
        [ThreadStatic]
        public static int SuppressWeaponDamageApStatPartsDepth;

        [ThreadStatic]
        private static int _multiplierDepth;

        public static Pawn TryResolveEquippedWielder(Thing weapon)
        {
            if (weapon == null)
            {
                return null;
            }
            IThingHolder holder = weapon.ParentHolder;
            for (int depth = 0; depth < 2 && holder != null; depth++)
            {
                Pawn_EquipmentTracker tracker = holder as Pawn_EquipmentTracker;
                if (tracker != null && tracker.pawn != null && !tracker.pawn.Destroyed)
                {
                    return tracker.pawn;
                }
                ThingComp comp = holder as ThingComp;
                if (comp != null)
                {
                    Pawn compPawn = comp.parent as Pawn;
                    if (compPawn != null && !compPawn.Destroyed)
                    {
                        return compPawn;
                    }
                }
                Pawn directPawn = holder as Pawn;
                if (directPawn != null && !directPawn.Destroyed)
                {
                    return directPawn;
                }
                holder = holder.ParentHolder;
            }
            return null;
        }

        public static bool TryComputeWeaponMultipliers(
            Thing weapon,
            bool needDamageAp,
            bool needRange,
            out Pawn wielder,
            out WeaponClassificationRecord rec,
            out SnapshotPayload snap,
            out FiringMode mode,
            out float dmgMult,
            out float apMult,
            out float rngMult,
            out float factorDmg,
            out float factorRng)
        {
            wielder = null;
            rec = null;
            snap = null;
            mode = FiringMode.Normal;
            dmgMult = 1.0f;
            apMult = 1.0f;
            rngMult = 1.0f;
            factorDmg = 1.0f;
            factorRng = 1.0f;

            if (_multiplierDepth > 0 || weapon == null || weapon.def == null)
            {
                return false;
            }

            CompatLocks locks = CWTR_ModContext.Locks;
            if (locks != null && locks.CEStandby)
            {
                return false;
            }

            CWTR_Settings settings = CWTR_ModContext.Settings;
            if (settings == null)
            {
                return false;
            }

            rec = CWTR_ModContext.GetRecord(weapon.def);
            if (rec == null || rec.WeaponClass == CWTR_WeaponClass.Ignored)
            {
                return false;
            }

            if (rec.HasTrait(WeaponTraitFlags.HitscanOrBeam) || rec.HasTrait(WeaponTraitFlags.FlameOrSpray))
            {
                return false;
            }

            wielder = TryResolveEquippedWielder(weapon);
            if (wielder == null)
            {
                return false;
            }

            bool isCompoundLight = rec.WeaponClass == CWTR_WeaponClass.Mechanical_Compound
                && settings.enableCombatScaling
                && settings.enableCompoundBowLightScaling;

            bool canScaleDmgAp = rec.HasEntitlement(WeaponEntitlementFlags.ScaleDmgAP) || isCompoundLight;
            bool canScaleRange = rec.HasEntitlement(WeaponEntitlementFlags.ScaleRange) || isCompoundLight;
            bool canFiringModes = rec.HasEntitlement(WeaponEntitlementFlags.FiringModes) && settings.enableFiringModes;

            if (needDamageAp && !needRange && !canScaleDmgAp && !canFiringModes)
            {
                return false;
            }
            if (needRange && !needDamageAp && !canScaleRange && !canFiringModes)
            {
                return false;
            }
            if (!canScaleDmgAp && !canScaleRange && !canFiringModes)
            {
                return false;
            }

            _multiplierDepth++;
            try
            {
                ICWTR_PawnSnapshotCache snapshots = CWTR_ModContext.Snapshots;
                if (snapshots != null)
                {
                    snap = snapshots.GetSnapshot(wielder, false);
                }
                bool eligibleShooter = snap != null && snap.IsScalingEligiblePawn;

                if (canFiringModes && CWTR_ModContext.AutoStore != null)
                {
                    mode = CWTR_ModContext.AutoStore.GetActiveFiringMode(weapon, wielder);
                }

                float modeDmgMult = 1.0f;
                float modeApMult = 1.0f;
                float modeRngMult = 1.0f;
                if (canFiringModes)
                {
                    float sTmp, psTmp, wTmp;
                    CWTR_Math.GetModeMultipliers(mode, out modeDmgMult, out modeApMult, out modeRngMult, out sTmp, out psTmp, out wTmp);
                }

                float intensity = isCompoundLight
                    ? (settings.globalScalingIntensity * 0.25f)
                    : settings.globalScalingIntensity;

                if (needDamageAp && canScaleDmgAp)
                {
                    ProjectileProperties primaryProj = FindPrimaryProjectileProps(weapon.def);
                    bool lockDmgForExplosive = rec.WeaponClass == CWTR_WeaponClass.Physical_Thrown_Explosive
                        || (!settings.scaleExplosiveBowDamage
                            && rec.HasTrait(WeaponTraitFlags.SpecialPayload)
                            && primaryProj != null
                            && primaryProj.explosionRadius > 0.0f);

                    if (!lockDmgForExplosive)
                    {
                        if (settings.enableCombatScaling && eligibleShooter)
                        {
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
                            float liveMass = rec.IsSpecialUniqueOrPersonaDef
                                ? CWTR_StatPartHelper.SafeGetWeaponMass(weapon)
                                : rec.BaseMass;
                            factorDmg = CWTR_Math.ApplyLightThrownDamageGuardrail(
                                rec.WeaponClass,
                                liveMass,
                                settings.capLightThrownDamage,
                                settings.lightThrownMaxMassKg,
                                settings.lightThrownDamageCap,
                                factorDmg);
                        }
                        dmgMult = factorDmg * modeDmgMult;
                        apMult = factorDmg * modeApMult;
                    }
                }

                if (needRange && canScaleRange)
                {
                    if (settings.enableCombatScaling && eligibleShooter)
                    {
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
                    rngMult = factorRng * modeRngMult;
                }
                else if (needRange && canFiringModes)
                {
                    rngMult = modeRngMult;
                }

                return true;
            }
            finally
            {
                _multiplierDepth--;
            }
        }

        private static ProjectileProperties FindPrimaryProjectileProps(ThingDef def)
        {
            if (def == null || def.Verbs == null)
            {
                return null;
            }
            for (int i = 0; i < def.Verbs.Count; i++)
            {
                VerbProperties vp = def.Verbs[i];
                if (vp != null && vp.defaultProjectile != null && vp.defaultProjectile.projectile != null)
                {
                    return vp.defaultProjectile.projectile;
                }
            }
            return null;
        }

        public static string BuildExplanation(Pawn wielder, SnapshotPayload snap, FiringMode mode, float totalMult, bool isRange)
        {
            if (wielder == null || Math.Abs(totalMult - 1.0f) < 0.0005f)
            {
                return null;
            }
            string modeLabel = CWTR_AutoStoreUtility.GetFiringModeLabel(mode);
            if (snap != null && snap.IsScalingEligiblePawn)
            {
                return string.Format(
                    "CWTR ({0}, {1}): x{2:F2} (Manip {3:F2}x, Melee {4:F2}x, MeleeDmg {5:F2}x, Size {6:F2}x)",
                    wielder.LabelShortCap,
                    modeLabel,
                    totalMult,
                    snap.ManipMult,
                    snap.MeleeSkillMult,
                    snap.MeleeDamageMult,
                    isRange ? snap.BodySizeRng : snap.BodySizeDmg);
            }
            return string.Format("CWTR ({0}, {1}): x{2:F2}", wielder.LabelShortCap, modeLabel, totalMult);
        }
    }

    public class StatPart_CWTR_Warmup : StatPart
    {
        public override void TransformValue(StatRequest req, ref float val)
        {
            CWTR_StatPartHelper.ApplyTransform(req, ref val, false);
        }

        public override string ExplanationPart(StatRequest req)
        {
            return CWTR_StatPartHelper.BuildExplanation(req, false);
        }
    }

    public class StatPart_CWTR_Cooldown : StatPart
    {
        public override void TransformValue(StatRequest req, ref float val)
        {
            CWTR_StatPartHelper.ApplyTransform(req, ref val, true);
        }

        public override string ExplanationPart(StatRequest req)
        {
            return CWTR_StatPartHelper.BuildExplanation(req, true);
        }
    }

    public class StatPart_CWTR_WeaponDamage : StatPart
    {
        public override void TransformValue(StatRequest req, ref float val)
        {
            if (CWTR_WeaponStatHelper.SuppressWeaponDamageApStatPartsDepth > 0 || !req.HasThing)
            {
                return;
            }
            Pawn wielder;
            WeaponClassificationRecord rec;
            SnapshotPayload snap;
            FiringMode mode;
            float dmgMult, apMult, rngMult, fDmg, fRng;
            if (!CWTR_WeaponStatHelper.TryComputeWeaponMultipliers(
                req.Thing, true, false,
                out wielder, out rec, out snap, out mode,
                out dmgMult, out apMult, out rngMult, out fDmg, out fRng))
            {
                return;
            }
            if (Math.Abs(dmgMult - 1.0f) >= 0.0005f)
            {
                val *= dmgMult;
            }
        }

        public override string ExplanationPart(StatRequest req)
        {
            if (CWTR_WeaponStatHelper.SuppressWeaponDamageApStatPartsDepth > 0 || !req.HasThing)
            {
                return null;
            }
            Pawn wielder;
            WeaponClassificationRecord rec;
            SnapshotPayload snap;
            FiringMode mode;
            float dmgMult, apMult, rngMult, fDmg, fRng;
            if (!CWTR_WeaponStatHelper.TryComputeWeaponMultipliers(
                req.Thing, true, false,
                out wielder, out rec, out snap, out mode,
                out dmgMult, out apMult, out rngMult, out fDmg, out fRng))
            {
                return null;
            }
            return CWTR_WeaponStatHelper.BuildExplanation(wielder, snap, mode, dmgMult, false);
        }
    }

    public class StatPart_CWTR_WeaponArmorPen : StatPart
    {
        public override void TransformValue(StatRequest req, ref float val)
        {
            if (CWTR_WeaponStatHelper.SuppressWeaponDamageApStatPartsDepth > 0 || !req.HasThing)
            {
                return;
            }
            Pawn wielder;
            WeaponClassificationRecord rec;
            SnapshotPayload snap;
            FiringMode mode;
            float dmgMult, apMult, rngMult, fDmg, fRng;
            if (!CWTR_WeaponStatHelper.TryComputeWeaponMultipliers(
                req.Thing, true, false,
                out wielder, out rec, out snap, out mode,
                out dmgMult, out apMult, out rngMult, out fDmg, out fRng))
            {
                return;
            }
            if (Math.Abs(apMult - 1.0f) >= 0.0005f)
            {
                val *= apMult;
            }
        }

        public override string ExplanationPart(StatRequest req)
        {
            if (CWTR_WeaponStatHelper.SuppressWeaponDamageApStatPartsDepth > 0 || !req.HasThing)
            {
                return null;
            }
            Pawn wielder;
            WeaponClassificationRecord rec;
            SnapshotPayload snap;
            FiringMode mode;
            float dmgMult, apMult, rngMult, fDmg, fRng;
            if (!CWTR_WeaponStatHelper.TryComputeWeaponMultipliers(
                req.Thing, true, false,
                out wielder, out rec, out snap, out mode,
                out dmgMult, out apMult, out rngMult, out fDmg, out fRng))
            {
                return null;
            }
            return CWTR_WeaponStatHelper.BuildExplanation(wielder, snap, mode, apMult, false);
        }
    }

    public class StatPart_CWTR_WeaponRange : StatPart
    {
        public override void TransformValue(StatRequest req, ref float val)
        {
            if (!req.HasThing)
            {
                return;
            }
            Pawn wielder;
            WeaponClassificationRecord rec;
            SnapshotPayload snap;
            FiringMode mode;
            float dmgMult, apMult, rngMult, fDmg, fRng;
            if (!CWTR_WeaponStatHelper.TryComputeWeaponMultipliers(
                req.Thing, false, true,
                out wielder, out rec, out snap, out mode,
                out dmgMult, out apMult, out rngMult, out fDmg, out fRng))
            {
                return;
            }
            if (Math.Abs(rngMult - 1.0f) >= 0.0005f)
            {
                val *= rngMult;
            }
        }

        public override string ExplanationPart(StatRequest req)
        {
            if (!req.HasThing)
            {
                return null;
            }
            Pawn wielder;
            WeaponClassificationRecord rec;
            SnapshotPayload snap;
            FiringMode mode;
            float dmgMult, apMult, rngMult, fDmg, fRng;
            if (!CWTR_WeaponStatHelper.TryComputeWeaponMultipliers(
                req.Thing, false, true,
                out wielder, out rec, out snap, out mode,
                out dmgMult, out apMult, out rngMult, out fDmg, out fRng))
            {
                return null;
            }
            return CWTR_WeaponStatHelper.BuildExplanation(wielder, snap, mode, rngMult, true);
        }
    }
}
