using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace CarefulWithThatRock.Core
{
    public sealed class WeaponClassificationInput
    {
        public string DefName;
        public string Label;
        public string ModPackageId;
        public bool EquipmentTypeIsPrimary;
        public bool IsBuilding;
        public bool UseHitPoints;
        public int TechLevelInt; // 0=Undefined, 1=Animal, 2=Neolithic, 3=Medieval, 4=Industrial, 5=Spacer, 6=Ultra, 7=Archotech
        public float BaseMass;
        public bool HasTurretParent;
        public string VerbClassName;
        public string DefaultProjectileDefName;
        public string RangedFireRulepackDefName;
        public string ProjectileThingClassName;
        public string ProjectileDamageDefName;
        public float ProjectileBaseSpeed;
        public float ProjectileExplosionRadius;
        public bool ProjectileFlyOverhead;
        public bool HasHeavyWeaponExt;
        public bool HeavyWeaponIsHeavy;
        public int HeavyWeaponHpDeduction;
        public bool HasMakeshiftExt;
        public bool HasBrawlerFriendlyExt;
        public bool HasPsychicDamageExt;
        public bool HasDeleteOnDropComp;
        public bool HasSlingPayloadExt;
        public bool HasUniqueComp;
        public bool HasBladelinkComp;
        public int VerbCount;
        public List<string> WeaponTags;
        public List<string> WeaponClasses;
        public WeaponClassOverride UserOverride;
        public BowScalingModel BowScalingModel;
        public bool HasExplicitExtension;
        public CWTR_WeaponClass ExplicitExtensionClass;
        public bool IgnoreFallbackModdedWeapons;
        public bool IsCoreOrOfficialDlc;
    }

    public sealed class WeaponClassificationResult
    {
        public CWTR_WeaponClass WeaponClass;
        public WeaponEntitlementFlags Entitlements;
        public WeaponTraitFlags Traits;
        public string MatchedRuleId;
        public ClassificationConfidence Confidence;
        public NativeSpeedCategory SpeedCategory;
        public float BaseWear;
        public float WManipulation;
        public float WMeleeSkill;
        public float WMeleeDamage;
        public float WBodySize;
        public int EffectiveTechLevelInt;
        public bool TechLevelInferred;
    }

    public static class CWTR_ClassifierRules
    {
        private static readonly HashSet<string> KineticNonLethalWhitelist = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Arrow",
            "ArrowHighVelocity",
            "RangedStab",
            "Cut",
            "Stab",
            "Bullet",
            "Blunt",
            "Crush",
            "Scratch",
            "Poke"
        };

        private static readonly HashSet<string> ExplosiveDamageDefs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Bomb",
            "Flame",
            "EMP",
            "Smoke",
            "ToxGas",
            "Vaporize",
            "Thump",
            "Stun",
            "Daze",
            "DankPyon_LindwurmAcidBurn",
            "DankPyon_Daze",
            "DV_PlasmaVaporize",
            "VWENL_TearGas"
        };

        private static readonly HashSet<string> EnergyDamageDefs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Burn",
            "EMP",
            "Vaporize",
            "BeamBypassShields",
            "FusionBolt",
            "IW_IonBullet",
            "DV_PhotonDamage",
            "DV_PlasmaDamage",
            "DV_NeutronDamage",
            "DV_PhaseCut"
        };

        private static readonly string[] IgnoreVerbTokens = new string[]
        {
            "ShootBeam",
            "Bombardment",
            "PowerBeam",
            "Verb_Spawn",
            "MechCluster",
            "CastTargetEffect",
            "ArcSpray",
            "SpewFire",
            "Verb_Whip",
            "Deploy",
            "Smokepop",
            "FirefoamPop",
            "Verb_Jump",
            "CastAbility"
        };

        private static readonly string[] LauncherTokens = new string[]
        {
            "launcher", "cannon", "mortar", "artillery", "gun", "rifle",
            "pistol", "blaster", "emitter", "caster", "turret", "slugger",
            "slinger", "rocket", "missile", "impact"
        };

        private static readonly string[] MechanicalTokens = new string[]
        {
            "crossbow", "arbalest", "compound", "ballista", "harpoon",
            "pneumatic", "airgun", "blowgun", "dartgun", "dart_gun",
            "dart gun", "tranquilizer", "spiker", "nervespiker",
            "nailgun", "rivet"
        };

        private static readonly string[] ThrownTokens = new string[]
        {
            "pila", "pilum", "throwing", "throwspikes", "shuriken",
            "chakram", "boomerang", "tomahawk", "francisca", "rungu",
            "ula", "trumbash", "kunai", "atlatl", "bolas", "javelin"
        };

        private static readonly string[] BlackPowderTokens = new string[]
        {
            "handgonne", "arquebus", "musket", "flintlock", "matchlock",
            "blunderbuss", "tanegashima"
        };

        public static bool IsKineticNonLethalWhitelisted(string damageDefName)
        {
            if (string.IsNullOrEmpty(damageDefName))
            {
                return false;
            }
            return KineticNonLethalWhitelist.Contains(damageDefName);
        }

        public static float GetNativeSpeedCategoryMultiplier(
            NativeSpeedCategory cat,
            NativeSpeedPreset preset,
            float customThrown,
            float customArrow,
            float customBullet,
            float customEnergy)
        {
            if (cat == NativeSpeedCategory.Excluded)
            {
                return 1.0f;
            }
            if (preset == NativeSpeedPreset.VanillaNative)
            {
                return 1.0f;
            }
            if (preset == NativeSpeedPreset.CWTR_CinematicFast)
            {
                switch (cat)
                {
                    case NativeSpeedCategory.ThrownOrSiege: return 1.10f;
                    case NativeSpeedCategory.ArrowsOrBolts: return 1.35f;
                    case NativeSpeedCategory.Bullets: return 2.50f;
                    case NativeSpeedCategory.EnergyOrLasers: return 3.00f;
                    default: return 1.0f;
                }
            }
            if (preset == NativeSpeedPreset.Custom)
            {
                switch (cat)
                {
                    case NativeSpeedCategory.ThrownOrSiege: return customThrown;
                    case NativeSpeedCategory.ArrowsOrBolts: return customArrow;
                    case NativeSpeedCategory.Bullets: return customBullet;
                    case NativeSpeedCategory.EnergyOrLasers: return customEnergy;
                    default: return 1.0f;
                }
            }
            // CWTR_Balanced (Default)
            switch (cat)
            {
                case NativeSpeedCategory.ThrownOrSiege: return 1.00f;
                case NativeSpeedCategory.ArrowsOrBolts: return 1.15f;
                case NativeSpeedCategory.Bullets: return 2.00f;
                case NativeSpeedCategory.EnergyOrLasers: return 2.50f;
                default: return 1.0f;
            }
        }

        public static bool IsEligibleForSlowestBulletFloor(WeaponClassificationInput input, CWTR_WeaponClass weaponClass)
        {
            if (input == null)
            {
                return false;
            }
            if (weaponClass != CWTR_WeaponClass.Firearm_Light && weaponClass != CWTR_WeaponClass.Firearm_Heavy)
            {
                return false;
            }
            if (!string.Equals(input.ProjectileDamageDefName, "Bullet", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            if (input.ProjectileExplosionRadius > 0.0f)
            {
                return false;
            }
            if (input.ProjectileBaseSpeed < 45.0f || input.ProjectileBaseSpeed >= 250.0f)
            {
                return false;
            }
            if (ContainsTagPrefix(input.WeaponTags, "MechanoidGun") || ContainsTagPrefix(input.WeaponTags, "SentryDroneGun"))
            {
                return false;
            }
            return true;
        }

        public static WeaponClassificationResult Classify(WeaponClassificationInput input)
        {
            WeaponClassificationResult res = new WeaponClassificationResult();
            if (input == null)
            {
                res.WeaponClass = CWTR_WeaponClass.Ignored;
                res.MatchedRuleId = "NullInput";
                return res;
            }

            string defLower = (input.DefName ?? string.Empty).ToLowerInvariant();
            string lblLower = (input.Label ?? string.Empty).ToLowerInvariant();
            string nameBlob = defLower + " " + lblLower;
            string tagsJoined = JoinLower(input.WeaponTags);
            string clsJoined = JoinLower(input.WeaponClasses);
            string verbClass = input.VerbClassName ?? string.Empty;
            string projDef = input.DefaultProjectileDefName ?? string.Empty;
            string projClass = input.ProjectileThingClassName ?? string.Empty;
            string dmgDef = input.ProjectileDamageDefName ?? string.Empty;

            WeaponTraitFlags traits = DetectTraits(input, nameBlob, tagsJoined, clsJoined, projClass, dmgDef);
            res.Traits = traits;

            // User manual override
            if (input.UserOverride != WeaponClassOverride.Auto)
            {
                res.MatchedRuleId = "UserOverride";
                res.Confidence = ClassificationConfidence.Explicit;
                if (input.UserOverride == WeaponClassOverride.Ignored)
                {
                    return FinalizeResult(res, CWTR_WeaponClass.Ignored, dmgDef, traits, input);
                }
                if (input.UserOverride == WeaponClassOverride.Physical_Thrown_Explosive)
                {
                    return FinalizeResult(res, CWTR_WeaponClass.Physical_Thrown_Explosive, dmgDef, traits, input);
                }
                if (input.UserOverride == WeaponClassOverride.Mechanical)
                {
                    CWTR_WeaponClass mechCls = ContainsAnyToken(nameBlob, "compound")
                        ? CWTR_WeaponClass.Mechanical_Compound
                        : CWTR_WeaponClass.Mechanical_Standard;
                    return FinalizeResult(res, mechCls, dmgDef, traits, input);
                }
                if (input.UserOverride == WeaponClassOverride.Firearm)
                {
                    CWTR_WeaponClass fCls = IsHeavyFirearm(input, tagsJoined, clsJoined)
                        ? CWTR_WeaponClass.Firearm_Heavy
                        : CWTR_WeaponClass.Firearm_Light;
                    return FinalizeResult(res, fCls, dmgDef, traits, input);
                }
                CWTR_WeaponClass pOverride = SelectPhysicalSubClass(input, nameBlob, verbClass);
                return FinalizeResult(res, pOverride, dmgDef, traits, input);
            }

            // Explicit XML Extension
            if (input.HasExplicitExtension)
            {
                res.MatchedRuleId = "ExplicitXmlExtension";
                res.Confidence = ClassificationConfidence.Explicit;
                return FinalizeResult(res, input.ExplicitExtensionClass, dmgDef, traits, input);
            }

            // Step 1: Strict Ignore Filter (NOTE: NEVER checks ThingDef.IsRangedWeapon!)
            if (!input.EquipmentTypeIsPrimary || input.IsBuilding || input.HasTurretParent || input.HasSlingPayloadExt)
            {
                res.MatchedRuleId = "Step1_NonPrimaryOrTurret";
                res.Confidence = ClassificationConfidence.Structural;
                return FinalizeResult(res, CWTR_WeaponClass.Ignored, dmgDef, traits, input);
            }
            if (ContainsTagExact(input.WeaponTags, "TurretGun") || ContainsTagExact(input.WeaponTags, "Artillery"))
            {
                res.MatchedRuleId = "Step1_ArtilleryOrTurretTag";
                res.Confidence = ClassificationConfidence.Structural;
                return FinalizeResult(res, CWTR_WeaponClass.Ignored, dmgDef, traits, input);
            }
            if (ContainsAnyToken(nameBlob, "airlift", "cargo", "vehicle_sling", "staff_utility", "wand"))
            {
                res.MatchedRuleId = "Step1_NegativeUtilityToken";
                res.Confidence = ClassificationConfidence.Heuristic;
                return FinalizeResult(res, CWTR_WeaponClass.Ignored, dmgDef, traits, input);
            }
            if (string.IsNullOrEmpty(projDef))
            {
                res.MatchedRuleId = "Step1_NullProjectile";
                res.Confidence = ClassificationConfidence.Structural;
                return FinalizeResult(res, CWTR_WeaponClass.Ignored, dmgDef, traits, input);
            }
            for (int i = 0; i < IgnoreVerbTokens.Length; i++)
            {
                if (verbClass.IndexOf(IgnoreVerbTokens[i], StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    res.MatchedRuleId = "Step1_SpecialVerb";
                    res.Confidence = ClassificationConfidence.Structural;
                    return FinalizeResult(res, CWTR_WeaponClass.Ignored, dmgDef, traits, input);
                }
            }
            if (projClass.IndexOf("Projectile_Healing", StringComparison.OrdinalIgnoreCase) >= 0
                || projClass.IndexOf("AbilityProjectile", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                res.MatchedRuleId = "Step1_NonDamageSpecialProj";
                res.Confidence = ClassificationConfidence.Structural;
                return FinalizeResult(res, CWTR_WeaponClass.Ignored, dmgDef, traits, input);
            }

            bool isLauncherGun = ContainsAnyWordOrSub(nameBlob, LauncherTokens);
            bool isThrownVerb = verbClass == "Verb_LaunchProjectile"
                || string.Equals(input.RangedFireRulepackDefName, "Combat_RangedFire_Thrown", StringComparison.OrdinalIgnoreCase)
                || input.HasBrawlerFriendlyExt;
            bool isExplosive = input.ProjectileExplosionRadius > 0.0f
                || projClass.IndexOf("Projectile_Explosive", StringComparison.OrdinalIgnoreCase) >= 0
                || projClass.IndexOf("Projectile_SmokeGrenade", StringComparison.OrdinalIgnoreCase) >= 0
                || projClass.IndexOf("Projectile_Doomsday", StringComparison.OrdinalIgnoreCase) >= 0
                || projClass.IndexOf("Projectile_TopAttack", StringComparison.OrdinalIgnoreCase) >= 0
                || projClass.IndexOf("Projectile_Hellsphere", StringComparison.OrdinalIgnoreCase) >= 0
                || projClass.IndexOf("Projectile_Bombardment", StringComparison.OrdinalIgnoreCase) >= 0
                || ExplosiveDamageDefs.Contains(dmgDef)
                || ContainsAnyWordOrSub(nameBlob, "grenade", "molotov", "firebomb");

            // Step 2: Physical_Thrown_Explosive (Must NOT be a mechanical launcher/cannon/artillery)
            bool isThrownFlaskOrPot = ContainsAnyToken(nameBlob, "flask", "firebomb") || ContainsWholeWord(defLower, "pot") || defLower.IndexOf("_pot", StringComparison.Ordinal) >= 0;
            if (!isLauncherGun && (isThrownVerb || isThrownFlaskOrPot) && isExplosive)
            {
                res.MatchedRuleId = "Step2_PhysicalThrownExplosive";
                res.Confidence = (input.ProjectileExplosionRadius > 0.0f
                    || projClass.IndexOf("Projectile_Explosive", StringComparison.OrdinalIgnoreCase) >= 0
                    || ExplosiveDamageDefs.Contains(dmgDef))
                    ? ClassificationConfidence.Structural
                    : ClassificationConfidence.Heuristic;
                return FinalizeResult(res, CWTR_WeaponClass.Physical_Thrown_Explosive, dmgDef, traits, input);
            }

            // Step 3: Mechanical (Evaluated BEFORE Physical & Firearm weaponTags!)
            if (ContainsAnyWordOrSub(nameBlob, MechanicalTokens))
            {
                CWTR_WeaponClass mechCls = ContainsAnyToken(nameBlob, "compound")
                    ? CWTR_WeaponClass.Mechanical_Compound
                    : CWTR_WeaponClass.Mechanical_Standard;
                res.MatchedRuleId = "Step3_MechanicalKeyword";
                res.Confidence = ClassificationConfidence.Heuristic;
                return FinalizeResult(res, mechCls, dmgDef, traits, input);
            }

            // Step 4: Physical (Bows, Slings, Whips, Kinetic Thrown — evaluated BEFORE Firearm tags!)
            bool isArrow = string.Equals(dmgDef, "Arrow", StringComparison.OrdinalIgnoreCase)
                || string.Equals(dmgDef, "ArrowHighVelocity", StringComparison.OrdinalIgnoreCase)
                || projDef.IndexOf("arrow", StringComparison.OrdinalIgnoreCase) >= 0
                || projClass.IndexOf("WarbowArrow", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isBowWord = ContainsWholeWord(nameBlob, "bow")
                || ContainsAnyToken(nameBlob, "shortbow", "longbow", "greatbow", "warbow", "recurve", "yumi", "flamebow");
            if ((isArrow || isBowWord) && !isLauncherGun)
            {
                CWTR_WeaponClass bowCls = ContainsAnyToken(nameBlob, "greatbow", "warbow", "longbow")
                    ? CWTR_WeaponClass.Physical_HeavyBow
                    : CWTR_WeaponClass.Physical_LightBow;
                res.MatchedRuleId = isArrow ? "Step4_PhysicalBowArrow" : "Step4_PhysicalBowKeyword";
                res.Confidence = isArrow ? ClassificationConfidence.Structural : ClassificationConfidence.Heuristic;
                return FinalizeResult(res, bowCls, dmgDef, traits, input);
            }

            bool isWhip = (ContainsWholeWord(nameBlob, "whip") || ContainsAnyToken(nameBlob, "bullwhip", "chainwhip")) && !isLauncherGun;
            if (isWhip)
            {
                res.MatchedRuleId = "Step4_PhysicalWhip";
                res.Confidence = ClassificationConfidence.Heuristic;
                return FinalizeResult(res, CWTR_WeaponClass.Physical_Whip, dmgDef, traits, input);
            }

            bool isSling = ContainsWholeWord(nameBlob, "sling") && !isLauncherGun && !ContainsAnyToken(nameBlob, "airlift", "cargo", "vehicle", "rifle");
            if (isSling)
            {
                res.MatchedRuleId = "Step4_PhysicalSling";
                res.Confidence = ClassificationConfidence.Heuristic;
                return FinalizeResult(res, CWTR_WeaponClass.Physical_Sling, dmgDef, traits, input);
            }

            bool isKineticDamage = string.Equals(dmgDef, "RangedStab", StringComparison.OrdinalIgnoreCase)
                || string.Equals(dmgDef, "Cut", StringComparison.OrdinalIgnoreCase)
                || string.Equals(dmgDef, "Blunt", StringComparison.OrdinalIgnoreCase);
            bool isKineticThrown = !isLauncherGun && !isExplosive && (
                isThrownVerb
                || isKineticDamage
                || ContainsAnyWordOrSub(nameBlob, ThrownTokens)
            );
            if (isKineticThrown)
            {
                CWTR_WeaponClass thrownCls = verbClass == "Verb_ShootOneUse"
                    ? CWTR_WeaponClass.Physical_Thrown_OneUse
                    : CWTR_WeaponClass.Physical_Thrown_Reusable;
                res.MatchedRuleId = input.HasBrawlerFriendlyExt ? "Step4_BrawlerHybridThrown" : "Step4_PhysicalThrownKinetic";
                res.Confidence = (input.HasBrawlerFriendlyExt || isThrownVerb || isKineticDamage)
                    ? ClassificationConfidence.Structural
                    : ClassificationConfidence.Heuristic;
                return FinalizeResult(res, thrownCls, dmgDef, traits, input);
            }

            // Step 5: Firearm (Catches Medieval black-powder, Industrial/Spacer/Ultra/Psi guns, launchers)
            CWTR_WeaponClass gunCls = IsHeavyFirearm(input, tagsJoined, clsJoined)
                ? CWTR_WeaponClass.Firearm_Heavy
                : CWTR_WeaponClass.Firearm_Light;

            bool hasFirearmSignal = isLauncherGun
                || (traits & (WeaponTraitFlags.BlackPowder | WeaponTraitFlags.HitscanOrBeam | WeaponTraitFlags.FlameOrSpray)) != 0
                || string.Equals(dmgDef, "Bullet", StringComparison.OrdinalIgnoreCase)
                || EnergyDamageDefs.Contains(dmgDef)
                || tagsJoined.IndexOf("gun", StringComparison.Ordinal) >= 0
                || tagsJoined.IndexOf("spacer", StringComparison.Ordinal) >= 0
                || clsJoined.IndexOf("ranged", StringComparison.Ordinal) >= 0
                || input.ProjectileBaseSpeed >= 55.0f;

            if (!hasFirearmSignal)
            {
                res.Confidence = ClassificationConfidence.Fallback;
                if (input.IgnoreFallbackModdedWeapons && !input.IsCoreOrOfficialDlc)
                {
                    res.MatchedRuleId = "Step5_FallbackIgnoredStrict";
                    return FinalizeResult(res, CWTR_WeaponClass.Ignored, dmgDef, traits, input);
                }
                res.MatchedRuleId = "Step5_FallbackUncertain";
                return FinalizeResult(res, gunCls, dmgDef, traits, input);
            }

            res.Confidence = isLauncherGun ? ClassificationConfidence.Heuristic : ClassificationConfidence.Structural;
            res.MatchedRuleId = (traits & WeaponTraitFlags.BlackPowder) != 0 ? "Step5_FirearmBlackPowder" : "Step5_Firearm";
            return FinalizeResult(res, gunCls, dmgDef, traits, input);
        }

        private static WeaponTraitFlags DetectTraits(
            WeaponClassificationInput input,
            string nameBlob,
            string tagsJoined,
            string clsJoined,
            string projClass,
            string dmgDef)
        {
            WeaponTraitFlags traits = WeaponTraitFlags.None;

            if (projClass.IndexOf("LaserBeam", StringComparison.OrdinalIgnoreCase) >= 0
                || string.Equals(projClass, "Beam", StringComparison.OrdinalIgnoreCase)
                || projClass.IndexOf("BeamProjectile", StringComparison.OrdinalIgnoreCase) >= 0
                || projClass.IndexOf("Expandable", StringComparison.OrdinalIgnoreCase) >= 0
                || input.ProjectileBaseSpeed >= 250.0f)
            {
                traits |= WeaponTraitFlags.HitscanOrBeam;
            }

            if (projClass.IndexOf("FlameThrower", StringComparison.OrdinalIgnoreCase) >= 0
                || tagsJoined.IndexOf("flamethrower", StringComparison.Ordinal) >= 0
                || ContainsAnyToken(nameBlob, "flamethrower", "heavyflamer"))
            {
                traits |= WeaponTraitFlags.FlameOrSpray;
            }

            if (projClass.IndexOf("FireArrow", StringComparison.OrdinalIgnoreCase) >= 0
                || input.HasPsychicDamageExt
                || (!string.IsNullOrEmpty(dmgDef) && !IsKineticNonLethalWhitelisted(dmgDef))
                || input.ProjectileExplosionRadius > 0.0f)
            {
                traits |= WeaponTraitFlags.SpecialPayload;
            }

            if (input.HasBrawlerFriendlyExt)
            {
                traits |= WeaponTraitFlags.BrawlerHybrid;
            }

            if (input.BaseMass > 12.0f
                || input.HasHeavyWeaponExt
                || tagsJoined.IndexOf("warcasket", StringComparison.Ordinal) >= 0
                || clsJoined.IndexOf("bs_giantweapon", StringComparison.Ordinal) >= 0)
            {
                traits |= WeaponTraitFlags.SuperHeavyOrWarcasket;
            }

            if ((input.VerbClassName ?? string.Empty).IndexOf("ShootWithSmoke", StringComparison.OrdinalIgnoreCase) >= 0
                || projClass.IndexOf("MatchlockProjectile", StringComparison.OrdinalIgnoreCase) >= 0
                || ContainsAnyWordOrSub(nameBlob, BlackPowderTokens))
            {
                traits |= WeaponTraitFlags.BlackPowder;
            }

            if (input.VerbCount > 1)
            {
                traits |= WeaponTraitFlags.MultiVerb;
            }

            if ((input.VerbClassName ?? string.Empty) == "Verb_ShootOneUse")
            {
                traits |= WeaponTraitFlags.OneUse;
            }

            if (input.HasDeleteOnDropComp)
            {
                traits |= WeaponTraitFlags.DeleteOnDrop;
            }

            return traits;
        }

        private static bool IsHeavyFirearm(WeaponClassificationInput input, string tagsJoined, string clsJoined)
        {
            if (input.BaseMass >= 4.0f) return true;
            if (input.HasHeavyWeaponExt && input.HeavyWeaponIsHeavy) return true;
            if (clsJoined.IndexOf("rangedheavy", StringComparison.Ordinal) >= 0) return true;
            if (clsJoined.IndexOf("bs_giantweapon", StringComparison.Ordinal) >= 0) return true;
            if (tagsJoined.IndexOf("gunheavy", StringComparison.Ordinal) >= 0) return true;
            if (tagsJoined.IndexOf("warcasket", StringComparison.Ordinal) >= 0) return true;
            return false;
        }

        private static CWTR_WeaponClass SelectPhysicalSubClass(WeaponClassificationInput input, string nameBlob, string verbClass)
        {
            if (ContainsAnyToken(nameBlob, "greatbow", "warbow", "longbow")) return CWTR_WeaponClass.Physical_HeavyBow;
            if (ContainsWholeWord(nameBlob, "bow") || ContainsAnyToken(nameBlob, "shortbow", "recurve", "yumi")) return CWTR_WeaponClass.Physical_LightBow;
            if (ContainsWholeWord(nameBlob, "whip")) return CWTR_WeaponClass.Physical_Whip;
            if (ContainsWholeWord(nameBlob, "sling")) return CWTR_WeaponClass.Physical_Sling;
            if (verbClass == "Verb_ShootOneUse") return CWTR_WeaponClass.Physical_Thrown_OneUse;
            return CWTR_WeaponClass.Physical_Thrown_Reusable;
        }

        private static WeaponClassificationResult FinalizeResult(
            WeaponClassificationResult res,
            CWTR_WeaponClass cls,
            string dmgDef,
            WeaponTraitFlags traits,
            WeaponClassificationInput input)
        {
            res.WeaponClass = cls;

            // Default entitlements
            WeaponEntitlementFlags ent = WeaponEntitlementFlags.None;
            switch (cls)
            {
                case CWTR_WeaponClass.Ignored:
                    ent = WeaponEntitlementFlags.None;
                    break;
                case CWTR_WeaponClass.Firearm_Light:
                    ent = WeaponEntitlementFlags.ScaleProjSpeedCat;
                    break;
                case CWTR_WeaponClass.Firearm_Heavy:
                    ent = WeaponEntitlementFlags.ScaleHandling | WeaponEntitlementFlags.ScaleProjSpeedCat;
                    break;
                case CWTR_WeaponClass.Mechanical_Standard:
                case CWTR_WeaponClass.Mechanical_Compound:
                    ent = WeaponEntitlementFlags.ScaleHandling
                        | WeaponEntitlementFlags.ScaleProjSpeedCat
                        | WeaponEntitlementFlags.RawWear
                        | WeaponEntitlementFlags.InjectComp;
                    break;
                case CWTR_WeaponClass.Physical_Thrown_OneUse:
                    ent = WeaponEntitlementFlags.ScaleDmgAP
                        | WeaponEntitlementFlags.ScaleRange
                        | WeaponEntitlementFlags.ScaleHandling
                        | WeaponEntitlementFlags.ScaleProjSpeedCat
                        | WeaponEntitlementFlags.ScaleProjSpeedMuscle
                        | WeaponEntitlementFlags.FiringModes
                        | WeaponEntitlementFlags.InjectComp;
                    break;
                case CWTR_WeaponClass.Physical_Thrown_Explosive:
                    ent = WeaponEntitlementFlags.ScaleRange
                        | WeaponEntitlementFlags.ScaleHandling
                        | WeaponEntitlementFlags.ScaleProjSpeedCat
                        | WeaponEntitlementFlags.ScaleProjSpeedMuscle;
                    break;
                case CWTR_WeaponClass.Physical_LightBow:
                case CWTR_WeaponClass.Physical_HeavyBow:
                    if (input.BowScalingModel == BowScalingModel.MechanicalHandlingOnly)
                    {
                        ent = WeaponEntitlementFlags.ScaleHandling
                            | WeaponEntitlementFlags.ScaleProjSpeedCat
                            | WeaponEntitlementFlags.RawWear
                            | WeaponEntitlementFlags.InjectComp;
                    }
                    else
                    {
                        ent = WeaponEntitlementFlags.ScaleDmgAP
                            | WeaponEntitlementFlags.ScaleRange
                            | WeaponEntitlementFlags.ScaleHandling
                            | WeaponEntitlementFlags.ScaleProjSpeedCat
                            | WeaponEntitlementFlags.ScaleProjSpeedMuscle
                            | WeaponEntitlementFlags.FiringModes
                            | WeaponEntitlementFlags.RawWear
                            | WeaponEntitlementFlags.InjectComp;
                    }
                    break;
                default:
                    ent = WeaponEntitlementFlags.ScaleDmgAP
                        | WeaponEntitlementFlags.ScaleRange
                        | WeaponEntitlementFlags.ScaleHandling
                        | WeaponEntitlementFlags.ScaleProjSpeedCat
                        | WeaponEntitlementFlags.ScaleProjSpeedMuscle
                        | WeaponEntitlementFlags.FiringModes
                        | WeaponEntitlementFlags.RawWear
                        | WeaponEntitlementFlags.InjectComp;
                    break;
            }
            res.Entitlements = ent;

            bool techInferred;
            res.EffectiveTechLevelInt = ResolveEffectiveTechLevel(
                input.TechLevelInt,
                cls,
                traits,
                dmgDef,
                JoinLower(input.WeaponTags),
                out techInferred);
            res.TechLevelInferred = techInferred;

            // Assign Speed Category
            if (cls == CWTR_WeaponClass.Ignored
                || (traits & WeaponTraitFlags.HitscanOrBeam) != 0
                || (traits & WeaponTraitFlags.FlameOrSpray) != 0)
            {
                res.SpeedCategory = NativeSpeedCategory.Excluded;
            }
            else if (cls == CWTR_WeaponClass.Physical_Thrown_Explosive
                || cls == CWTR_WeaponClass.Physical_Thrown_Reusable
                || cls == CWTR_WeaponClass.Physical_Thrown_OneUse
                || cls == CWTR_WeaponClass.Physical_Whip
                || input.ProjectileExplosionRadius > 0.0f
                || input.ProjectileFlyOverhead
                || input.ProjectileBaseSpeed < 30.0f)
            {
                res.SpeedCategory = NativeSpeedCategory.ThrownOrSiege;
            }
            else if (CWTR_Math.IsBowClass(cls)
                || cls == CWTR_WeaponClass.Physical_Sling
                || cls == CWTR_WeaponClass.Mechanical_Standard
                || cls == CWTR_WeaponClass.Mechanical_Compound)
            {
                res.SpeedCategory = NativeSpeedCategory.ArrowsOrBolts;
            }
            else if (EnergyDamageDefs.Contains(dmgDef) || (res.EffectiveTechLevelInt >= 5 && !string.Equals(dmgDef, "Bullet", StringComparison.OrdinalIgnoreCase)))
            {
                res.SpeedCategory = NativeSpeedCategory.EnergyOrLasers;
            }
            else
            {
                res.SpeedCategory = NativeSpeedCategory.Bullets;
            }

            // Assign Profile Weights & Base Wear
            switch (cls)
            {
                case CWTR_WeaponClass.Physical_LightBow:
                    res.WManipulation = 0.70f; res.WMeleeSkill = 0.60f; res.WMeleeDamage = 0.55f; res.WBodySize = 0.25f;
                    res.BaseWear = 0.50f;
                    break;
                case CWTR_WeaponClass.Physical_HeavyBow:
                    res.WManipulation = 0.30f; res.WMeleeSkill = 0.20f; res.WMeleeDamage = 0.90f; res.WBodySize = 0.80f;
                    res.BaseWear = 0.50f;
                    break;
                case CWTR_WeaponClass.Physical_Sling:
                    res.WManipulation = 0.65f; res.WMeleeSkill = 0.65f; res.WMeleeDamage = 0.60f; res.WBodySize = 0.35f;
                    res.BaseWear = 0.50f;
                    break;
                case CWTR_WeaponClass.Physical_Whip:
                    res.WManipulation = 0.65f; res.WMeleeSkill = 0.75f; res.WMeleeDamage = 0.70f; res.WBodySize = 0.30f;
                    res.BaseWear = 0.75f;
                    break;
                case CWTR_WeaponClass.Physical_Thrown_Reusable:
                    res.WManipulation = 0.35f; res.WMeleeSkill = 0.45f; res.WMeleeDamage = 0.85f; res.WBodySize = 0.75f;
                    res.BaseWear = 1.00f;
                    break;
                case CWTR_WeaponClass.Physical_Thrown_OneUse:
                    res.WManipulation = 0.35f; res.WMeleeSkill = 0.45f; res.WMeleeDamage = 0.85f; res.WBodySize = 0.75f;
                    res.BaseWear = 0.00f;
                    break;
                case CWTR_WeaponClass.Physical_Thrown_Explosive:
                    res.WManipulation = 0.40f; res.WMeleeSkill = 0.40f; res.WMeleeDamage = 0.70f; res.WBodySize = 0.75f;
                    res.BaseWear = 0.00f;
                    break;
                case CWTR_WeaponClass.Mechanical_Standard:
                case CWTR_WeaponClass.Mechanical_Compound:
                    res.WManipulation = 0.40f; res.WMeleeSkill = 0.00f; res.WMeleeDamage = 0.35f; res.WBodySize = 0.25f;
                    res.BaseWear = 0.25f;
                    break;
                default:
                    res.WManipulation = 0.00f; res.WMeleeSkill = 0.00f; res.WMeleeDamage = 0.00f; res.WBodySize = 0.00f;
                    res.BaseWear = 0.00f;
                    break;
            }

            return res;
        }

        public static int ResolveEffectiveTechLevel(
            int rawTechLevelInt,
            CWTR_WeaponClass weaponClass,
            WeaponTraitFlags traits,
            string damageDefName,
            string tagsLower,
            out bool inferred)
        {
            if (rawTechLevelInt > 0)
            {
                inferred = false;
                return rawTechLevelInt;
            }

            inferred = true;
            string tags = tagsLower ?? string.Empty;
            if (tags.IndexOf("archotech", StringComparison.Ordinal) >= 0)
            {
                return 7; // Archotech
            }
            if (tags.IndexOf("ultratech", StringComparison.Ordinal) >= 0)
            {
                return 6; // Ultra
            }
            if (tags.IndexOf("spacer", StringComparison.Ordinal) >= 0
                || EnergyDamageDefs.Contains(damageDefName ?? string.Empty)
                || (traits & WeaponTraitFlags.HitscanOrBeam) != 0)
            {
                return 5; // Spacer
            }
            if (tags.IndexOf("medieval", StringComparison.Ordinal) >= 0
                || (traits & WeaponTraitFlags.BlackPowder) != 0
                || weaponClass == CWTR_WeaponClass.Mechanical_Standard)
            {
                return 3; // Medieval
            }
            if (tags.IndexOf("neolithic", StringComparison.Ordinal) >= 0
                || CWTR_Math.IsBowClass(weaponClass)
                || weaponClass == CWTR_WeaponClass.Physical_Sling
                || weaponClass == CWTR_WeaponClass.Physical_Whip
                || weaponClass == CWTR_WeaponClass.Physical_Thrown_Reusable
                || weaponClass == CWTR_WeaponClass.Physical_Thrown_OneUse)
            {
                return 2; // Neolithic
            }
            if (weaponClass == CWTR_WeaponClass.Firearm_Light
                || weaponClass == CWTR_WeaponClass.Firearm_Heavy
                || weaponClass == CWTR_WeaponClass.Mechanical_Compound
                || weaponClass == CWTR_WeaponClass.Physical_Thrown_Explosive)
            {
                return 4; // Industrial
            }
            return 0; // Undefined (e.g., Ignored / utility)
        }

        private static string JoinLower(List<string> items)
        {
            if (items == null || items.Count == 0) return string.Empty;
            return string.Join(" ", items.ToArray()).ToLowerInvariant();
        }

        private static bool ContainsTagExact(List<string> tags, string tag)
        {
            if (tags == null) return false;
            for (int i = 0; i < tags.Count; i++)
            {
                if (string.Equals(tags[i], tag, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private static bool ContainsTagPrefix(List<string> tags, string prefix)
        {
            if (tags == null) return false;
            for (int i = 0; i < tags.Count; i++)
            {
                if (tags[i] != null && tags[i].StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        private static bool ContainsAnyToken(string blob, params string[] tokens)
        {
            for (int i = 0; i < tokens.Length; i++)
            {
                if (blob.IndexOf(tokens[i], StringComparison.Ordinal) >= 0) return true;
            }
            return false;
        }

        private static bool ContainsWholeWord(string blob, string word)
        {
            return Regex.IsMatch(blob, "\\b" + Regex.Escape(word) + "\\b", RegexOptions.CultureInvariant);
        }

        private static bool ContainsAnyWordOrSub(string blob, params string[] tokens)
        {
            for (int i = 0; i < tokens.Length; i++)
            {
                string t = tokens[i];
                if (blob.IndexOf(t, StringComparison.Ordinal) < 0) continue;
                if (t == "ula" || t == "gun" || t == "bow" || t == "sling" || t == "pila")
                {
                    if (ContainsWholeWord(blob, t) || blob.IndexOf("_" + t, StringComparison.Ordinal) >= 0 || blob.IndexOf(t + "_", StringComparison.Ordinal) >= 0)
                    {
                        return true;
                    }
                }
                else
                {
                    return true;
                }
            }
            return false;
        }
    }
}
