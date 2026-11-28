using System.Collections.Generic;
using CarefulWithThatRock.Core;

namespace CarefulWithThatRock.Tests
{
    internal static class ClassifierTests
    {
        private static WeaponClassificationInput MakeWeapon(
            string defName,
            string label = null,
            int techLevel = 4,
            float mass = 2.0f,
            string verbClass = "Verb_Shoot",
            string projDef = "Bullet_Generic",
            string projClass = "Bullet",
            string dmgDef = "Bullet",
            float projSpeed = 70.0f,
            float expRadius = 0.0f,
            string rulepack = "Combat_RangedFire_Standard")
        {
            return new WeaponClassificationInput
            {
                DefName = defName,
                Label = label ?? defName,
                ModPackageId = "Ludeon.RimWorld",
                EquipmentTypeIsPrimary = true,
                IsBuilding = false,
                UseHitPoints = true,
                TechLevelInt = techLevel,
                BaseMass = mass,
                HasTurretParent = false,
                VerbClassName = verbClass,
                DefaultProjectileDefName = projDef,
                RangedFireRulepackDefName = rulepack,
                ProjectileThingClassName = projClass,
                ProjectileDamageDefName = dmgDef,
                ProjectileBaseSpeed = projSpeed,
                ProjectileExplosionRadius = expRadius,
                ProjectileFlyOverhead = false,
                VerbCount = 1,
                WeaponTags = new List<string>(),
                WeaponClasses = new List<string>(),
                UserOverride = WeaponClassOverride.Auto
            };
        }

        private static void AssertFlag(WeaponEntitlementFlags actual, WeaponEntitlementFlags flag, bool expected, string context)
        {
            bool has = (actual & flag) == flag;
            TestHarness.AssertEqual(has, expected, $"{context} flag {flag}");
        }

        private static void AssertTrait(WeaponTraitFlags actual, WeaponTraitFlags trait, bool expected, string context)
        {
            bool has = (actual & trait) == trait;
            TestHarness.AssertEqual(has, expected, $"{context} trait {trait}");
        }

        public static void RunAll()
        {
            TestHarness.BeginSuite("ClassifierTests (T-CLS-01 .. T-CLS-22)");

            TestHarness.Run("T-CLS-01", "Core Bows (Bow_Short & Bow_Great)", () =>
            {
                var shortBow = MakeWeapon("Bow_Short", "short bow", 2, 0.8f, "Verb_Shoot", "Arrow_Short", "Projectile", "Arrow", 42.0f);
                shortBow.WeaponTags.Add("NeolithicRangedBasic");
                var resShort = CWTR_ClassifierRules.Classify(shortBow);
                TestHarness.AssertEqual(resShort.WeaponClass, CWTR_WeaponClass.Physical_LightBow);
                TestHarness.AssertEqual(resShort.SpeedCategory, NativeSpeedCategory.ArrowsOrBolts);
                TestHarness.AssertNear(resShort.BaseWear, 0.50f, 0.001f);
                AssertFlag(resShort.Entitlements, WeaponEntitlementFlags.ScaleDmgAP, false, "Bow_Short (MechanicalHandlingOnly default)");
                AssertFlag(resShort.Entitlements, WeaponEntitlementFlags.FiringModes, false, "Bow_Short (MechanicalHandlingOnly default)");
                AssertFlag(resShort.Entitlements, WeaponEntitlementFlags.ScaleHandling, true, "Bow_Short");
                AssertFlag(resShort.Entitlements, WeaponEntitlementFlags.InjectComp, true, "Bow_Short");

                var greatBow = MakeWeapon("Bow_Great", "greatbow", 2, 2.0f, "Verb_Shoot", "Arrow_Great", "Projectile", "Arrow", 49.0f);
                greatBow.WeaponTags.Add("NeolithicRangedHeavy");
                var resGreat = CWTR_ClassifierRules.Classify(greatBow);
                TestHarness.AssertEqual(resGreat.WeaponClass, CWTR_WeaponClass.Physical_HeavyBow);
                TestHarness.AssertNear(resGreat.WManipulation, 0.30f, 0.001f);
                TestHarness.AssertNear(resGreat.WMeleeSkill, 0.20f, 0.001f);
                TestHarness.AssertNear(resGreat.WMeleeDamage, 0.90f, 0.001f);
                TestHarness.AssertNear(resGreat.WBodySize, 0.80f, 0.001f);
            });

            TestHarness.Run("T-CLS-02", "Special Payload Bows (Flamebow & TSOA_AnimaBow Exp=3.9)", () =>
            {
                var flamebow = MakeWeapon("Bow_Flame", "flamebow", 2, 1.2f, "Verb_Shoot", "Arrow_Flame", "FireArrow", "Flame", 44.0f);
                var resFlame = CWTR_ClassifierRules.Classify(flamebow);
                TestHarness.AssertEqual(resFlame.WeaponClass, CWTR_WeaponClass.Physical_LightBow);
                AssertTrait(resFlame.Traits, WeaponTraitFlags.SpecialPayload, true, "Flamebow");

                var animaBow = MakeWeapon("TSOA_AnimaBow", "anima bow", 2, 1.5f, "Verb_Shoot", "TSOA_AnimaArrow", "Projectile_Explosive", "Bomb", 55.0f, 3.9f);
                animaBow.HasPsychicDamageExt = true;
                var resAnima = CWTR_ClassifierRules.Classify(animaBow);
                TestHarness.AssertEqual(resAnima.WeaponClass, CWTR_WeaponClass.Physical_LightBow);
                TestHarness.AssertEqual(resAnima.SpeedCategory, NativeSpeedCategory.ThrownOrSiege);
                AssertTrait(resAnima.Traits, WeaponTraitFlags.SpecialPayload, true, "TSOA_AnimaBow");
            });

            TestHarness.Run("T-CLS-03", "YeetBlades (1/2): 7 primitive/medieval BrawlerHybrid thrown weapons", () =>
            {
                string[] defs = { "YeetBlade_Rungu", "YeetBlade_Ula", "YeetBlade_Chakram", "YeetBlade_Trumbash", "YeetBlade_Tomahawk", "YeetBlade_Francisca", "YeetBlade_Javelin" };
                string[] dmgs = { "Blunt", "Blunt", "Cut", "Cut", "Cut", "Cut", "RangedStab" };
                float[] speeds = { 45f, 45f, 50f, 48f, 45f, 40f, 80f };

                for (int i = 0; i < defs.Length; i++)
                {
                    var w = MakeWeapon(defs[i], defs[i], i < 2 ? 2 : 3, 1.2f, "Verb_LaunchProjectile", defs[i] + "_Thrown", "Projectile", dmgs[i], speeds[i], 0.0f, "Combat_RangedFire_Thrown");
                    w.HasBrawlerFriendlyExt = true;
                    w.WeaponTags.Add("NeolithicMeleeBasic");
                    var res = CWTR_ClassifierRules.Classify(w);
                    TestHarness.AssertEqual(res.WeaponClass, CWTR_WeaponClass.Physical_Thrown_Reusable, defs[i]);
                    AssertTrait(res.Traits, WeaponTraitFlags.BrawlerHybrid, true, defs[i]);
                    AssertFlag(res.Entitlements, WeaponEntitlementFlags.ScaleDmgAP, true, defs[i]);
                    AssertFlag(res.Entitlements, WeaponEntitlementFlags.RawWear, true, defs[i]);
                }
            });

            TestHarness.Run("T-CLS-04", "YeetBlades (2/2): Burst & Industrial hybrids (Shuriken, BoShuriken, TomahawkTactical, KnifeTactical)", () =>
            {
                string[] defs = { "YeetBlade_Shuriken", "YeetBlade_BoShuriken", "YeetBlade_TomahawkTactical", "YeetBlade_KnifeTactical" };
                string[] labels = { "shuriken", "bo-shuriken", "tactical tomahawk", "tactical knife" };
                int[] tls = { 3, 3, 4, 4 };
                float[] speeds = { 80f, 80f, 50f, 80f };

                for (int i = 0; i < defs.Length; i++)
                {
                    var w = MakeWeapon(defs[i], labels[i], tls[i], 0.8f, "Verb_LaunchProjectile", defs[i] + "_Thrown", "Projectile", "Cut", speeds[i], 0.0f, "Combat_RangedFire_Thrown");
                    w.HasBrawlerFriendlyExt = true;
                    w.WeaponTags.Add("IndustrialBasic");
                    var res = CWTR_ClassifierRules.Classify(w);
                    TestHarness.AssertEqual(res.WeaponClass, CWTR_WeaponClass.Physical_Thrown_Reusable, defs[i]);
                    AssertTrait(res.Traits, WeaponTraitFlags.BrawlerHybrid, true, defs[i]);
                    TestHarness.AssertEqual(res.SpeedCategory, NativeSpeedCategory.ThrownOrSiege, defs[i]);
                }
            });

            TestHarness.Run("T-CLS-05", "Core Thrown Explosives (Frag, Molotov, EMP, Tox)", () =>
            {
                var specs = new (string def, string lbl, string dmg, float exp, string cls)[]
                {
                    ("Weapon_GrenadeFrag", "frag grenades", "Bomb", 2.9f, "Projectile_Explosive"),
                    ("Weapon_GrenadeMolotov", "molotov cocktails", "Flame", 1.9f, "Projectile_Explosive"),
                    ("Weapon_GrenadeEMP", "EMP grenades", "EMP", 4.5f, "Projectile_Explosive"),
                    ("Weapon_GrenadeTox", "tox grenades", "ToxGas", 2.9f, "Projectile_Explosive")
                };

                foreach (var s in specs)
                {
                    var w = MakeWeapon(s.def, s.lbl, 4, 1.0f, "Verb_LaunchProjectile", "Proj_" + s.def, s.cls, s.dmg, 12.0f, s.exp, "Combat_RangedFire_Thrown");
                    var res = CWTR_ClassifierRules.Classify(w);
                    TestHarness.AssertEqual(res.WeaponClass, CWTR_WeaponClass.Physical_Thrown_Explosive, s.def);
                    AssertFlag(res.Entitlements, WeaponEntitlementFlags.ScaleDmgAP, false, s.def);
                    AssertFlag(res.Entitlements, WeaponEntitlementFlags.ScaleRange, true, s.def);
                    AssertFlag(res.Entitlements, WeaponEntitlementFlags.ScaleProjSpeedMuscle, true, s.def);
                    AssertFlag(res.Entitlements, WeaponEntitlementFlags.RawWear, false, s.def);
                    AssertFlag(res.Entitlements, WeaponEntitlementFlags.InjectComp, false, s.def);
                }
            });

            TestHarness.Run("T-CLS-06", "Modded Thrown Explosives (DankPyon AcidFlask, PotFire, VWE FireBomb)", () =>
            {
                var acidFlask = MakeWeapon("DankPyon_Weapon_AcidFlask", "acid flask", 3, 1.0f, "Verb_ShootOneUse", "DankPyon_Proj_AcidFlask", "Projectile_Explosive", "DankPyon_LindwurmAcidBurn", 12.0f, 1.9f, "Combat_RangedFire_Thrown");
                var potFire = MakeWeapon("DankPyon_Weapon_PotFire", "fire pot", 3, 1.5f, "Verb_LaunchProjectile", "DankPyon_Proj_PotFire", "Projectile_Explosive", "Flame", 12.0f, 1.9f, "Combat_RangedFire_Thrown");
                var fireBomb = MakeWeapon("VWE_Weapon_FireBomb", "fire bomb", 4, 1.2f, "Verb_LaunchProjectile", "VWE_Proj_FireBomb", "Projectile_Explosive", "Flame", 14.0f, 1.9f, "Combat_RangedFire_Thrown");

                WeaponClassificationInput[] items = { acidFlask, potFire, fireBomb };
                foreach (var w in items)
                {
                    var res = CWTR_ClassifierRules.Classify(w);
                    TestHarness.AssertEqual(res.WeaponClass, CWTR_WeaponClass.Physical_Thrown_Explosive, w.DefName);
                    AssertFlag(res.Entitlements, WeaponEntitlementFlags.ScaleDmgAP, false, w.DefName);
                    AssertFlag(res.Entitlements, WeaponEntitlementFlags.ScaleRange, true, w.DefName);
                    AssertFlag(res.Entitlements, WeaponEntitlementFlags.ScaleProjSpeedMuscle, true, w.DefName);
                    AssertFlag(res.Entitlements, WeaponEntitlementFlags.FiringModes, false, w.DefName);
                    AssertFlag(res.Entitlements, WeaponEntitlementFlags.RawWear, false, w.DefName);
                    AssertFlag(res.Entitlements, WeaponEntitlementFlags.InjectComp, false, w.DefName);
                }
            });

            TestHarness.Run("T-CLS-07", "Mechanical Crossbows & Arbalests (VWE_Bow_Crossbow, VFEM2_Arbalest)", () =>
            {
                var xbow = MakeWeapon("VWE_Bow_Crossbow", "crossbow", 3, 3.0f, "Verb_Shoot", "VWE_Bolt_Crossbow", "Projectile", "ArrowHighVelocity", 62.0f);
                var arbalest = MakeWeapon("VFEM2_Arbalest", "arbalest", 3, 7.0f, "Verb_Shoot", "VFEM2_Bolt_Arbalest", "Projectile", "ArrowHighVelocity", 70.0f);

                foreach (var w in new[] { xbow, arbalest })
                {
                    var res = CWTR_ClassifierRules.Classify(w);
                    TestHarness.AssertEqual(res.WeaponClass, CWTR_WeaponClass.Mechanical_Standard, w.DefName);
                    TestHarness.AssertEqual(res.SpeedCategory, NativeSpeedCategory.ArrowsOrBolts, w.DefName);
                    TestHarness.AssertNear(res.BaseWear, 0.25f, 0.001f, w.DefName);
                    AssertFlag(res.Entitlements, WeaponEntitlementFlags.ScaleDmgAP, false, w.DefName);
                    AssertFlag(res.Entitlements, WeaponEntitlementFlags.ScaleHandling, true, w.DefName);
                    AssertFlag(res.Entitlements, WeaponEntitlementFlags.FiringModes, false, w.DefName);
                    AssertFlag(res.Entitlements, WeaponEntitlementFlags.RawWear, true, w.DefName);
                    AssertFlag(res.Entitlements, WeaponEntitlementFlags.InjectComp, true, w.DefName);
                }
            });

            TestHarness.Run("T-CLS-08", "VWE_Bow_Compound classified Mechanical_Compound despite SniperRifle tag", () =>
            {
                var compound = MakeWeapon("VWE_Bow_Compound", "compound bow", 4, 2.2f, "Verb_Shoot", "Arrow_Compound", "Projectile", "ArrowHighVelocity", 72.0f);
                compound.WeaponTags.Add("SniperRifle");
                compound.WeaponClasses.Add("RangedLight");

                var res = CWTR_ClassifierRules.Classify(compound);
                TestHarness.AssertEqual(res.WeaponClass, CWTR_WeaponClass.Mechanical_Compound);
                TestHarness.AssertEqual(res.MatchedRuleId, "Step3_MechanicalKeyword");
                TestHarness.AssertEqual(res.SpeedCategory, NativeSpeedCategory.ArrowsOrBolts);
            });

            TestHarness.Run("T-CLS-09", "Mechanical Spikers & Dart Guns (NerveSpiker TL=Medieval, VWE_Gun_DartGun TL=Industrial)", () =>
            {
                var nerveSpiker = MakeWeapon("NerveSpiker", "nerve spiker", 3, 1.3f, "Verb_Shoot", "Bullet_NerveSpike", "Projectile", "Nerve", 55.0f);
                var dartGun = MakeWeapon("VWE_Gun_DartGun", "dart gun", 4, 2.0f, "Verb_Shoot", "VWE_Proj_Dart", "Projectile", "VWE_AnestheticDart", 58.0f);

                var rSpiker = CWTR_ClassifierRules.Classify(nerveSpiker);
                var rDart = CWTR_ClassifierRules.Classify(dartGun);

                TestHarness.AssertEqual(rSpiker.WeaponClass, CWTR_WeaponClass.Mechanical_Standard, "NerveSpiker");
                TestHarness.AssertEqual(rDart.WeaponClass, CWTR_WeaponClass.Mechanical_Standard, "VWE_Gun_DartGun");
                AssertFlag(rSpiker.Entitlements, WeaponEntitlementFlags.FiringModes, false, "NerveSpiker");
                AssertFlag(rDart.Entitlements, WeaponEntitlementFlags.InjectComp, true, "VWE_Gun_DartGun");
            });

            TestHarness.Run("T-CLS-10", "Medieval Black Powder Firearms (DankPyon_Handgonne, VFEM2_Gun_Musket, TSF_Tanegashima_Matchlock)", () =>
            {
                var handgonne = MakeWeapon("DankPyon_Handgonne", "handgonne", 3, 3.8f, "Verb_Shoot", "DankPyon_Bullet_Handgonne", "Bullet", "Bullet", 55.0f);
                var musket = MakeWeapon("VFEM2_Gun_Musket", "musket", 3, 4.2f, "VFEMedieval.Verb_ShootWithSmoke", "VFEM2_Bullet_Musket", "VFEMedieval.MatchlockProjectile", "Bullet", 60.0f);
                var tanegashima = MakeWeapon("TSF_Tanegashima_Matchlock", "tanegashima matchlock", 3, 3.6f, "Verb_Shoot", "TSF_Bullet_Matchlock", "Bullet", "Bullet", 60.0f);

                var rHand = CWTR_ClassifierRules.Classify(handgonne);
                var rMusk = CWTR_ClassifierRules.Classify(musket);
                var rTane = CWTR_ClassifierRules.Classify(tanegashima);

                TestHarness.AssertEqual(rHand.WeaponClass, CWTR_WeaponClass.Firearm_Light, "Handgonne");
                TestHarness.AssertEqual(rMusk.WeaponClass, CWTR_WeaponClass.Firearm_Heavy, "Musket (4.2 kg)");
                TestHarness.AssertEqual(rTane.WeaponClass, CWTR_WeaponClass.Firearm_Light, "Tanegashima");

                AssertTrait(rHand.Traits, WeaponTraitFlags.BlackPowder, true, "Handgonne");
                AssertTrait(rMusk.Traits, WeaponTraitFlags.BlackPowder, true, "Musket");
                AssertTrait(rTane.Traits, WeaponTraitFlags.BlackPowder, true, "Tanegashima");
                AssertFlag(rHand.Entitlements, WeaponEntitlementFlags.InjectComp, false, "Handgonne");
                AssertFlag(rMusk.Entitlements, WeaponEntitlementFlags.ScaleDmgAP, false, "Musket");
            });

            TestHarness.Run("T-CLS-11", "Launcher Guard: APM_Gun_JavelinRocketLauncher is Firearm_Heavy (NOT Physical!)", () =>
            {
                var javelinLauncher = MakeWeapon("APM_Gun_JavelinRocketLauncher", "javelin rocket launcher", 5, 8.0f, "Verb_Shoot", "APM_Proj_JavelinRocket", "Projectile_Explosive", "Bomb", 60.0f, 0.9f);
                javelinLauncher.WeaponClasses.Add("RangedHeavy");

                var res = CWTR_ClassifierRules.Classify(javelinLauncher);
                TestHarness.AssertEqual(res.WeaponClass, CWTR_WeaponClass.Firearm_Heavy);
                TestHarness.AssertEqual(res.SpeedCategory, NativeSpeedCategory.ThrownOrSiege);
                AssertFlag(res.Entitlements, WeaponEntitlementFlags.ScaleDmgAP, false, "JavelinRocketLauncher");
                AssertFlag(res.Entitlements, WeaponEntitlementFlags.ScaleHandling, true, "JavelinRocketLauncher");
            });

            TestHarness.Run("T-CLS-12", "HitscanOrBeam (VWEL_Gun_LaserRifle & VWEL_Gun_LaserMinigun -> Excluded speed)", () =>
            {
                var laserRifle = MakeWeapon("VWEL_Gun_LaserRifle", "laser rifle", 5, 3.2f, "Verb_Shoot", "VWEL_LaserBeam", "VEF.Weapons.LaserBeam", "Burn", 10000.0f);
                var rRifle = CWTR_ClassifierRules.Classify(laserRifle);
                TestHarness.AssertEqual(rRifle.WeaponClass, CWTR_WeaponClass.Firearm_Light);
                TestHarness.AssertEqual(rRifle.SpeedCategory, NativeSpeedCategory.Excluded);
                AssertTrait(rRifle.Traits, WeaponTraitFlags.HitscanOrBeam, true, "LaserRifle");

                var laserMinigun = MakeWeapon("VWEL_Gun_LaserMinigun", "laser minigun", 5, 11.0f, "Verb_Shoot", "VWEL_LaserBeamHeavy", "VEF.Weapons.LaserBeam", "Burn", 10000.0f);
                laserMinigun.HasHeavyWeaponExt = true;
                laserMinigun.HeavyWeaponIsHeavy = true;
                laserMinigun.WeaponClasses.Add("RangedHeavy");
                var rMini = CWTR_ClassifierRules.Classify(laserMinigun);
                TestHarness.AssertEqual(rMini.WeaponClass, CWTR_WeaponClass.Firearm_Heavy);
                TestHarness.AssertEqual(rMini.SpeedCategory, NativeSpeedCategory.Excluded);
                AssertTrait(rMini.Traits, WeaponTraitFlags.HitscanOrBeam, true, "LaserMinigun");
                AssertTrait(rMini.Traits, WeaponTraitFlags.SuperHeavyOrWarcasket, true, "LaserMinigun");
                AssertFlag(rMini.Entitlements, WeaponEntitlementFlags.ScaleHandling, true, "LaserMinigun handling kept");
            });

            TestHarness.Run("T-CLS-13", "FlameOrSpray (VWE_Gun_Flamethrower -> Excluded speed, Firearm_Heavy)", () =>
            {
                var flamer = MakeWeapon("VWE_Gun_Flamethrower", "flamethrower", 4, 8.5f, "Verb_Shoot", "VWE_Proj_Flamethrower", "VWE.Projectile_FlameThrower", "Flame", 32.0f, 1.5f);
                flamer.WeaponTags.Add("Flamethrower");
                flamer.WeaponClasses.Add("RangedHeavy");

                var res = CWTR_ClassifierRules.Classify(flamer);
                TestHarness.AssertEqual(res.WeaponClass, CWTR_WeaponClass.Firearm_Heavy);
                TestHarness.AssertEqual(res.SpeedCategory, NativeSpeedCategory.Excluded);
                AssertTrait(res.Traits, WeaponTraitFlags.FlameOrSpray, true, "Flamethrower");
                AssertFlag(res.Entitlements, WeaponEntitlementFlags.ScaleHandling, true, "Flamethrower handling");
            });

            TestHarness.Run("T-CLS-14", "MultiVerb (VWE_Gun_GaussRifle) & SuperHeavyOrWarcasket flags", () =>
            {
                var gauss = MakeWeapon("VWE_Gun_GaussRifle", "gauss rifle", 5, 7.5f, "Verb_Shoot", "VWE_Bullet_Gauss", "Bullet", "Bullet", 220.0f);
                gauss.VerbCount = 2;
                gauss.WeaponClasses.Add("RangedHeavy");

                var rGauss = CWTR_ClassifierRules.Classify(gauss);
                TestHarness.AssertEqual(rGauss.WeaponClass, CWTR_WeaponClass.Firearm_Heavy);
                AssertTrait(rGauss.Traits, WeaponTraitFlags.MultiVerb, true, "Gauss MultiVerb");

                var warcasket = MakeWeapon("VFEP_WarcasketGun_Minigun", "warcasket minigun", 4, 42.0f, "Verb_Shoot", "Bullet_Warcasket", "Bullet", "Bullet", 46.0f);
                warcasket.WeaponTags.Add("WarcasketAll");
                var rWar = CWTR_ClassifierRules.Classify(warcasket);
                TestHarness.AssertEqual(rWar.WeaponClass, CWTR_WeaponClass.Firearm_Heavy);
                AssertTrait(rWar.Traits, WeaponTraitFlags.SuperHeavyOrWarcasket, true, "Warcasket");
            });

            TestHarness.Run("T-CLS-15", "Step 1 Ignore: Artillery_Mortar & DankPyon_Artillery_Trebuchet (EquipmentTypeIsPrimary=true)", () =>
            {
                var mortar = MakeWeapon("Artillery_Mortar", "mortar", 4, 25.0f, "Verb_Shoot", "Shell_HighExplosive", "Projectile_Explosive", "Bomb", 25.0f, 2.9f);
                mortar.WeaponTags.Add("Artillery");

                var trebuchet = MakeWeapon("DankPyon_Artillery_Trebuchet", "trebuchet", 3, 50.0f, "Verb_Shoot", "DankPyon_Boulder", "Projectile_Explosive", "Blunt", 22.0f, 1.9f);
                trebuchet.WeaponTags.Add("Artillery");
                trebuchet.WeaponTags.Add("TurretGun");

                TestHarness.AssertEqual(CWTR_ClassifierRules.Classify(mortar).WeaponClass, CWTR_WeaponClass.Ignored, "Mortar");
                TestHarness.AssertEqual(CWTR_ClassifierRules.Classify(trebuchet).WeaponClass, CWTR_WeaponClass.Ignored, "Trebuchet");
            });

            TestHarness.Run("T-CLS-16", "Step 1 Ignore: Gun_Incinerator, Gun_MiniFlameblaster, APM_Weapon_MechWhip, Gun_BeamGraser", () =>
            {
                var incinNull = MakeWeapon("Gun_Incinerator", "incinerator", 4, 6.0f, "Verb_ArcSprayIncinerator", null, null, null, 0f);
                var incinNonNull = MakeWeapon("Gun_Incinerator_DummyProj", "incinerator", 4, 6.0f, "Verb_ArcSprayIncinerator", "DummyProj", "Projectile", "Flame", 25f);
                var flameblaster = MakeWeapon("Gun_MiniFlameblaster", "mini-flameblaster", 5, 5.0f, "Verb_SpewFire", null, null, null, 0f);
                var mechWhip = MakeWeapon("APM_Weapon_MechWhip", "mech whip", 5, 3.0f, "APM.Verb_Whip", null, null, null, 0f);
                var beamGraser = MakeWeapon("Gun_BeamGraser", "beam graser", 5, 8.0f, "Verb_ShootBeam", "DummyBeam", "Beam", "BeamBypassShields", 10000f);

                TestHarness.AssertEqual(CWTR_ClassifierRules.Classify(incinNull).WeaponClass, CWTR_WeaponClass.Ignored, "Incinerator null proj");
                TestHarness.AssertEqual(CWTR_ClassifierRules.Classify(incinNonNull).WeaponClass, CWTR_WeaponClass.Ignored, "Incinerator ArcSpray verb");
                TestHarness.AssertEqual(CWTR_ClassifierRules.Classify(flameblaster).WeaponClass, CWTR_WeaponClass.Ignored, "MiniFlameblaster");
                TestHarness.AssertEqual(CWTR_ClassifierRules.Classify(mechWhip).WeaponClass, CWTR_WeaponClass.Ignored, "APM MechWhip null proj");
                TestHarness.AssertEqual(CWTR_ClassifierRules.Classify(beamGraser).WeaponClass, CWTR_WeaponClass.Ignored, "BeamGraser ShootBeam");
            });

            TestHarness.Run("T-CLS-17", "Step 1 Ignore: Sling Framework airlift, non-primary equipment, buildings, turret parents", () =>
            {
                var airliftExt = MakeWeapon("SF_CargoHook", "sling cargo hook", 4, 2.0f);
                airliftExt.HasSlingPayloadExt = true;

                var airliftToken = MakeWeapon("SF_AirliftSling", "airlift sling", 4, 2.0f, "Verb_Shoot", "SF_Dummy", "Projectile", "Blunt", 30.0f);

                var nonPrimary = MakeWeapon("Apparel_ShieldPack", "shield pack");
                nonPrimary.EquipmentTypeIsPrimary = false;

                var buildingTurret = MakeWeapon("Turret_MiniTurret_Gun", "mini-turret");
                buildingTurret.IsBuilding = true;

                var turretParent = MakeWeapon("Gun_TurretMounted", "mounted gun");
                turretParent.HasTurretParent = true;

                TestHarness.AssertEqual(CWTR_ClassifierRules.Classify(airliftExt).WeaponClass, CWTR_WeaponClass.Ignored, "HasSlingPayloadExt");
                TestHarness.AssertEqual(CWTR_ClassifierRules.Classify(airliftToken).WeaponClass, CWTR_WeaponClass.Ignored, "airlift token");
                TestHarness.AssertEqual(CWTR_ClassifierRules.Classify(nonPrimary).WeaponClass, CWTR_WeaponClass.Ignored, "Non-primary");
                TestHarness.AssertEqual(CWTR_ClassifierRules.Classify(buildingTurret).WeaponClass, CWTR_WeaponClass.Ignored, "Building");
                TestHarness.AssertEqual(CWTR_ClassifierRules.Classify(turretParent).WeaponClass, CWTR_WeaponClass.Ignored, "Turret parent");
            });

            TestHarness.Run("T-CLS-18", "VWE_Sling -> Physical_Sling, Whip -> Physical_Whip, OneUse Kinetic -> Physical_Thrown_OneUse", () =>
            {
                var vweSling = MakeWeapon("VWE_Sling", "sling", 2, 0.5f, "Verb_Shoot", "VWE_SlingStone", "Projectile", "Blunt", 38.0f);
                var rSling = CWTR_ClassifierRules.Classify(vweSling);
                TestHarness.AssertEqual(rSling.WeaponClass, CWTR_WeaponClass.Physical_Sling);
                TestHarness.AssertEqual(rSling.SpeedCategory, NativeSpeedCategory.ArrowsOrBolts);
                AssertFlag(rSling.Entitlements, WeaponEntitlementFlags.ScaleDmgAP, true, "VWE_Sling");

                var whip = MakeWeapon("VWE_Bullwhip", "bullwhip", 2, 0.8f, "Verb_Shoot", "VWE_WhipCrack", "Projectile", "Cut", 45.0f);
                var rWhip = CWTR_ClassifierRules.Classify(whip);
                TestHarness.AssertEqual(rWhip.WeaponClass, CWTR_WeaponClass.Physical_Whip);
                TestHarness.AssertNear(rWhip.BaseWear, 0.75f, 0.001f);

                var oneUseRocks = MakeWeapon("VWE_Throwing_Rocks", "throwing rocks", 2, 0.5f, "Verb_ShootOneUse", "VWE_Rock_Thrown", "Projectile", "Blunt", 35.0f, 0f, "Combat_RangedFire_Thrown");
                var rOneUse = CWTR_ClassifierRules.Classify(oneUseRocks);
                TestHarness.AssertEqual(rOneUse.WeaponClass, CWTR_WeaponClass.Physical_Thrown_OneUse);
                AssertFlag(rOneUse.Entitlements, WeaponEntitlementFlags.RawWear, false, "OneUse no wear");
                AssertFlag(rOneUse.Entitlements, WeaponEntitlementFlags.FiringModes, true, "OneUse modes enabled");
                AssertTrait(rOneUse.Traits, WeaponTraitFlags.OneUse, true, "OneUse trait");
            });

            TestHarness.Run("T-CLS-19", "Firearm Light/Heavy mass boundary (4.0 kg) & DeleteOnDrop trait", () =>
            {
                var lightPistol = MakeWeapon("Gun_Autopistol", "autopistol", 4, 1.2f, "Verb_Shoot", "Bullet_Autopistol", "Bullet", "Bullet", 55.0f);
                var heavyEdge = MakeWeapon("Gun_AssaultRifle", "assault rifle", 4, 4.0f, "Verb_Shoot", "Bullet_AssaultRifle", "Bullet", "Bullet", 70.0f);
                heavyEdge.HasDeleteOnDropComp = true;

                var rLight = CWTR_ClassifierRules.Classify(lightPistol);
                var rHeavy = CWTR_ClassifierRules.Classify(heavyEdge);

                TestHarness.AssertEqual(rLight.WeaponClass, CWTR_WeaponClass.Firearm_Light);
                TestHarness.AssertEqual(rHeavy.WeaponClass, CWTR_WeaponClass.Firearm_Heavy);
                AssertFlag(rLight.Entitlements, WeaponEntitlementFlags.ScaleHandling, false, "Light firearm no handling");
                AssertFlag(rHeavy.Entitlements, WeaponEntitlementFlags.ScaleHandling, true, "4.0 kg Firearm_Heavy handling");
                AssertTrait(rHeavy.Traits, WeaponTraitFlags.DeleteOnDrop, true, "DeleteOnDrop trait");
            });

            TestHarness.Run("T-CLS-20", "UserOverride & ExplicitXmlExtension precedence over heuristics", () =>
            {
                var gun = MakeWeapon("Custom_HeavyBowGun", "heavy gun", 4, 3.5f);
                gun.HasExplicitExtension = true;
                gun.ExplicitExtensionClass = CWTR_WeaponClass.Physical_HeavyBow;

                var rExt = CWTR_ClassifierRules.Classify(gun);
                TestHarness.AssertEqual(rExt.WeaponClass, CWTR_WeaponClass.Physical_HeavyBow);
                TestHarness.AssertEqual(rExt.MatchedRuleId, "ExplicitXmlExtension");

                gun.UserOverride = WeaponClassOverride.Ignored;
                var rUserIgn = CWTR_ClassifierRules.Classify(gun);
                TestHarness.AssertEqual(rUserIgn.WeaponClass, CWTR_WeaponClass.Ignored);
                TestHarness.AssertEqual(rUserIgn.MatchedRuleId, "UserOverride");

                gun.UserOverride = WeaponClassOverride.Mechanical;
                var rUserMech = CWTR_ClassifierRules.Classify(gun);
                TestHarness.AssertEqual(rUserMech.WeaponClass, CWTR_WeaponClass.Mechanical_Standard);
            });

            TestHarness.Run("T-CLS-21", "IsEligibleForSlowestBulletFloor inclusions (LMG 46, HandCannon 45) & exclusions", () =>
            {
                var lmg = MakeWeapon("Gun_LMG", "LMG", 4, 8.5f, "Verb_Shoot", "Bullet_LMG", "Bullet", "Bullet", 46.0f);
                var handCannon = MakeWeapon("VWE_Gun_HandCannon", "hand cannon", 4, 2.0f, "Verb_Shoot", "VWE_Bullet_HandCannon", "Bullet", "Bullet", 45.0f);
                var rubberShotgun = MakeWeapon("Gun_RubberShotgun", "rubber shotgun", 4, 3.4f, "Verb_Shoot", "Bullet_Rubber", "Bullet", "Blunt", 40.0f);
                var mechPulseShotgun = MakeWeapon("APM_Gun_Pulse_Shotgun", "pulse shotgun", 5, 4.5f, "Verb_Shoot", "APM_Bullet_Pulse", "Bullet", "Bullet", 35.0f);
                mechPulseShotgun.WeaponTags.Add("MechanoidGunMedium");
                var mechFastBullet = MakeWeapon("Gun_ChargeBlasterHeavy", "heavy charge blaster", 5, 20.0f, "Verb_Shoot", "Bullet_Charge", "Bullet", "Bullet", 60.0f);
                mechFastBullet.WeaponTags.Add("MechanoidGunHeavy");
                var laserRifle = MakeWeapon("VWEL_Gun_LaserRifle", "laser rifle", 5, 3.2f, "Verb_Shoot", "VWEL_LaserBeam", "VEF.Weapons.LaserBeam", "Burn", 10000.0f);
                var frag = MakeWeapon("Weapon_GrenadeFrag", "frag grenades", 4, 1.0f, "Verb_LaunchProjectile", "Proj_GrenadeFrag", "Projectile_Explosive", "Bomb", 12.0f, 2.9f);

                TestHarness.AssertTrue(CWTR_ClassifierRules.IsEligibleForSlowestBulletFloor(lmg, CWTR_WeaponClass.Firearm_Heavy), "Gun_LMG 46 included");
                TestHarness.AssertTrue(CWTR_ClassifierRules.IsEligibleForSlowestBulletFloor(handCannon, CWTR_WeaponClass.Firearm_Light), "HandCannon 45 included");
                TestHarness.AssertFalse(CWTR_ClassifierRules.IsEligibleForSlowestBulletFloor(rubberShotgun, CWTR_WeaponClass.Firearm_Light), "RubberShotgun excluded");
                TestHarness.AssertFalse(CWTR_ClassifierRules.IsEligibleForSlowestBulletFloor(mechPulseShotgun, CWTR_WeaponClass.Firearm_Heavy), "APM Pulse Shotgun excluded");
                TestHarness.AssertFalse(CWTR_ClassifierRules.IsEligibleForSlowestBulletFloor(mechFastBullet, CWTR_WeaponClass.Firearm_Heavy), "MechanoidGun* tag excluded");
                TestHarness.AssertFalse(CWTR_ClassifierRules.IsEligibleForSlowestBulletFloor(laserRifle, CWTR_WeaponClass.Firearm_Light), "LaserRifle 10000 excluded");
                TestHarness.AssertFalse(CWTR_ClassifierRules.IsEligibleForSlowestBulletFloor(frag, CWTR_WeaponClass.Physical_Thrown_Explosive), "GrenadeFrag excluded");
            });

            TestHarness.Run("T-CLS-22", "Kinetic NonLethal whitelist & NativeSpeedCategory multipliers across presets", () =>
            {
                TestHarness.AssertTrue(CWTR_ClassifierRules.IsKineticNonLethalWhitelisted("Arrow"));
                TestHarness.AssertTrue(CWTR_ClassifierRules.IsKineticNonLethalWhitelisted("ArrowHighVelocity"));
                TestHarness.AssertTrue(CWTR_ClassifierRules.IsKineticNonLethalWhitelisted("RangedStab"));
                TestHarness.AssertTrue(CWTR_ClassifierRules.IsKineticNonLethalWhitelisted("Cut"));
                TestHarness.AssertTrue(CWTR_ClassifierRules.IsKineticNonLethalWhitelisted("Blunt"));
                TestHarness.AssertFalse(CWTR_ClassifierRules.IsKineticNonLethalWhitelisted("Flame"));
                TestHarness.AssertFalse(CWTR_ClassifierRules.IsKineticNonLethalWhitelisted("VWE_AnestheticDart"));
                TestHarness.AssertFalse(CWTR_ClassifierRules.IsKineticNonLethalWhitelisted("EMP"));
                TestHarness.AssertFalse(CWTR_ClassifierRules.IsKineticNonLethalWhitelisted(null));

                // Presets
                TestHarness.AssertNear(CWTR_ClassifierRules.GetNativeSpeedCategoryMultiplier(NativeSpeedCategory.ArrowsOrBolts, NativeSpeedPreset.CWTR_Balanced, 1f, 1f, 1f, 1f), 1.15f, 0.001f);
                TestHarness.AssertNear(CWTR_ClassifierRules.GetNativeSpeedCategoryMultiplier(NativeSpeedCategory.Bullets, NativeSpeedPreset.CWTR_Balanced, 1f, 1f, 1f, 1f), 2.00f, 0.001f);
                TestHarness.AssertNear(CWTR_ClassifierRules.GetNativeSpeedCategoryMultiplier(NativeSpeedCategory.EnergyOrLasers, NativeSpeedPreset.CWTR_Balanced, 1f, 1f, 1f, 1f), 2.50f, 0.001f);
                TestHarness.AssertNear(CWTR_ClassifierRules.GetNativeSpeedCategoryMultiplier(NativeSpeedCategory.ArrowsOrBolts, NativeSpeedPreset.CWTR_CinematicFast, 1f, 1f, 1f, 1f), 1.35f, 0.001f);
                TestHarness.AssertNear(CWTR_ClassifierRules.GetNativeSpeedCategoryMultiplier(NativeSpeedCategory.Bullets, NativeSpeedPreset.VanillaNative, 1f, 1f, 1f, 1f), 1.00f, 0.001f);
                TestHarness.AssertNear(CWTR_ClassifierRules.GetNativeSpeedCategoryMultiplier(NativeSpeedCategory.Excluded, NativeSpeedPreset.CWTR_CinematicFast, 2f, 2f, 2f, 2f), 1.00f, 0.001f);
                TestHarness.AssertNear(CWTR_ClassifierRules.GetNativeSpeedCategoryMultiplier(NativeSpeedCategory.ThrownOrSiege, NativeSpeedPreset.Custom, 1.42f, 1f, 1f, 1f), 1.42f, 0.001f);
            });

            TestHarness.EndSuite();
        }
    }
}
