using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace CarefulWithThatRock.Core
{
    public sealed class CompatLocks
    {
        public bool CEActive;
        public bool CEStandby;
        public SpeedOwnerMode SpeedOwner;
        public bool Tier1SpeedModFound;
        public bool Tier2HarmonySpeedPatchFound;
        public List<string> DetectedSpeedSources = new List<string>();
        public List<string> DetectedHarmonyOwners = new List<string>();

        public DodgeArbitrationMode DodgeArbitration;
        public ManipCooldownOwnerMode ManipCooldownOwner;
        public NonLethalBridgeMode NonLethalBridge;
        public bool YieldFriendlyFireToExternal;
        public bool ParallelSafeMode;

        public bool HasVEF;
        public bool HasVCO;
        public bool HasHoldBack;
        public bool HasOverclock;
        public bool HasNudistsEvasion;
        public bool HasProjectileEvasion;
        public bool HasMisstallsCombatTweaks;
        public bool HasVCR;
        public bool HasDynamicCooldown;
        public bool HasFriendlyFireTweaks;
        public bool HasSimpleSidearms;
        public bool HasAlphaArmoury;
        public bool HasYeetBlades;
        public bool HasWowgagPerfPatch;
        public bool HasFullAuto;
        public bool HasRulesOfEngagement;
        public bool HasRimBody;
        public bool HasRebound;
        public bool HasSupremeMelee;
        public bool HasSpeculumDeflect;
        public bool HasDynamicAnimeCombat;
        public bool HasInkCombat;

        public bool HasExternalDeflectMod;
        public bool YieldDiveSidestepToExternal;
        public bool DiminishDodgeForPostImpactDeflect;
    }

    public static class CWTR_CompatEnvironment
    {
        public delegate bool TryGetOffHanderDel(Pawn pawn, out ThingWithComps thing);

        private static bool _reflectionProbed;
        private static bool _uiCacheReflectionProbed;
        private static object _holdBackInstance;
        private static MethodInfo _holdBackIsActiveMethod;
        private static TryGetOffHanderDel _roeGetOffHander;
        private static Func<Thing, bool> _roeIsOffHanded;

        private static Type _vefHeavyExtType;
        private static FieldInfo _vefIsHeavyField;
        private static FieldInfo _vefHpDeductField;
        private static Type _vefMakeshiftExtType;
        private static StatDef _vefDodgeStat;
        private static StatDef _vcoEvasionStat;
        private static HashSet<HediffDef> _stasisHediffs;

        private static FieldInfo _gizmoCacheFrameField;
        private static FieldInfo _gppInspectLastSelField;
        private static FieldInfo _gppInspectLastTickField;
        private static FieldInfo _gppInspectLastStrField;
        private static FieldInfo _gppInspectLastLowThingField;
        private static FieldInfo _gppInspectLastLowTickField;
        private static FieldInfo _gppInspectLastLowField;
        private static FieldInfo _gppGizmoLastInputFrameField;

        public static CompatLocks ProbeTier1(CWTR_Settings settings)
        {
            CompatLocks locks = new CompatLocks();

            locks.CEActive = IsModActive("CETeam.CombatExtended");
            locks.CEStandby = locks.CEActive && (settings == null || !settings.enableCEBridge);

            locks.HasVEF = IsModActive("OskarPotocki.VanillaFactionsExpanded.Core");
            locks.HasVCO = IsModActive("cruesoe.vanillacombatoverhaul");
            locks.HasHoldBack = IsModActive("drati.HoldBack");
            locks.HasOverclock = IsModActive("soap.overclock");
            locks.HasNudistsEvasion = IsModActive("Fuu.NudistsEvasion");
            locks.HasProjectileEvasion = IsModActive("projectile.evasion");
            locks.HasMisstallsCombatTweaks = IsModActive("misstall.combattweaks");
            locks.HasVCR = IsModActive("Donald.VCR");
            locks.HasDynamicCooldown = IsModActive("DanZinagri.ConfigurableDynamicCooldown");
            locks.HasFriendlyFireTweaks = IsModActive("zal.friendlyfiretweaks");
            locks.HasSimpleSidearms = IsModActive("PeteTimesSix.SimpleSidearms");
            locks.HasAlphaArmoury = IsModActive("sarg.alphaarmoury");
            locks.HasYeetBlades = IsModActive("zal.yeetblades");
            locks.HasWowgagPerfPatch = IsModActive("wowgag.guiperformancepatch");
            locks.HasFullAuto = IsModActive("blankmods.fullauto");
            locks.HasRulesOfEngagement = IsModActive("asunib.rulesofengagement");
            locks.HasRimBody = IsModActive("Maux36.Rimbody");
            locks.HasRebound = IsModActive("Mlie.Rebound");
            locks.HasSupremeMelee = IsModActive("Mlie.SupremeMelee");
            locks.HasSpeculumDeflect = IsModActive("speculum.enhancedmotionvision.meleedeflect.en");
            locks.HasDynamicAnimeCombat = IsModActive("Tiuchnir.DAC");
            locks.HasInkCombat = IsModActive("sorakame.animecombat");

            locks.HasExternalDeflectMod = locks.HasRebound || locks.HasSupremeMelee || locks.HasSpeculumDeflect || locks.HasDynamicAnimeCombat || locks.HasInkCombat;
            bool autoYieldExt = settings == null || settings.autoYieldToExternalCombatMods;
            locks.YieldDiveSidestepToExternal = autoYieldExt && (locks.HasDynamicAnimeCombat || locks.HasInkCombat);
            locks.DiminishDodgeForPostImpactDeflect = autoYieldExt && (locks.HasSpeculumDeflect || locks.HasDynamicAnimeCombat || locks.HasInkCombat);

            locks.ParallelSafeMode = true; // Always lock thread-safe structures (Overclock-safe)
            locks.YieldFriendlyFireToExternal = locks.HasFriendlyFireTweaks;

            // Tier-1 External Projectile Speed Mods
            List<string> tier1Ids = GatherTier1SpeedPackageIds();
            for (int i = 0; i < tier1Ids.Count; i++)
            {
                string pkgId = tier1Ids[i];
                if (!string.Equals(pkgId, "CETeam.CombatExtended", StringComparison.OrdinalIgnoreCase) && IsModActive(pkgId))
                {
                    locks.Tier1SpeedModFound = true;
                    if (!locks.DetectedSpeedSources.Contains(pkgId))
                    {
                        locks.DetectedSpeedSources.Add(pkgId);
                    }
                }
            }
            if (locks.HasVCR)
            {
                // VCR scales projectile speed optionally; mark Tier-1 if enabled or via Tier-2
                if (!locks.DetectedSpeedSources.Contains("Donald.VCR (checked by Tier-2)"))
                {
                    locks.DetectedSpeedSources.Add("Donald.VCR (checked by Tier-2)");
                }
            }

            // ManipCooldown arbitration
            bool suppressManip = settings == null || settings.suppressManipCooldownIfExternalActive;
            locks.ManipCooldownOwner = (locks.HasDynamicCooldown && suppressManip)
                ? ManipCooldownOwnerMode.SuppressManipWeight
                : ManipCooldownOwnerMode.CWTR_Full;

            // Dodge arbitration
            bool anyPreShotDodge = locks.HasVEF || locks.HasVCO || locks.HasNudistsEvasion
                || locks.HasProjectileEvasion || locks.HasMisstallsCombatTweaks || locks.HasVCR;
            if (settings != null && !settings.autoDodgeArbitration)
            {
                locks.DodgeArbitration = settings.dodgeArbitrationOverride;
            }
            else
            {
                locks.DodgeArbitration = anyPreShotDodge
                    ? DodgeArbitrationMode.DiminishingWithPreShotEvasion
                    : DodgeArbitrationMode.Full;
            }

            // Non-lethal bridge
            if (locks.HasHoldBack && settings != null)
            {
                locks.NonLethalBridge = settings.holdBackBridgeMode;
            }
            else
            {
                locks.NonLethalBridge = NonLethalBridgeMode.CoexistWithHoldBack;
            }

            // Initial SpeedOwner (refined again in Tier-2 ExecuteWhenFinished)
            SpeedOwnerOverride ov = settings != null ? settings.speedOwnerOverride : SpeedOwnerOverride.Auto;
            bool speedEnabled = settings == null || settings.enableSpeedModule;
            locks.SpeedOwner = CWTR_StateMachineLogic.ResolveSpeedOwner(ov, speedEnabled, locks.Tier1SpeedModFound, false);

            EnsureReflectionTypesInitialized();
            return locks;
        }

        public static void ProbeTier2HarmonyPatches(CompatLocks locks, CWTR_Settings settings)
        {
            if (locks == null)
            {
                return;
            }

            HashSet<string> allowlist = GatherNonSpeedHarmonyAllowlist();
            MethodInfo mSpeedProp = AccessTools.PropertyGetter(typeof(ProjectileProperties), "SpeedTilesPerTick");
            MethodInfo mStartTicks = AccessTools.PropertyGetter(typeof(Projectile), "StartingTicksToImpact");

            bool foundExternal = false;
            InspectMethodOwners(mSpeedProp, allowlist, locks.DetectedHarmonyOwners, ref foundExternal);
            InspectMethodOwners(mStartTicks, allowlist, locks.DetectedHarmonyOwners, ref foundExternal);

            locks.Tier2HarmonySpeedPatchFound = foundExternal;
            if (foundExternal && !locks.DetectedSpeedSources.Contains("Tier2_HarmonyVelocityPatch"))
            {
                locks.DetectedSpeedSources.Add("Tier2_HarmonyVelocityPatch");
            }

            SpeedOwnerOverride ov = settings != null ? settings.speedOwnerOverride : SpeedOwnerOverride.Auto;
            bool speedEnabled = settings == null || settings.enableSpeedModule;
            locks.SpeedOwner = CWTR_StateMachineLogic.ResolveSpeedOwner(ov, speedEnabled, locks.Tier1SpeedModFound, locks.Tier2HarmonySpeedPatchFound);
        }

        private static void InspectMethodOwners(MethodBase method, HashSet<string> allowlist, List<string> detectedOwners, ref bool foundExternal)
        {
            if (method == null) return;
            HarmonyLib.Patches info = Harmony.GetPatchInfo(method);
            if (info == null) return;

            CheckPatchList(info.Prefixes, allowlist, detectedOwners, ref foundExternal);
            CheckPatchList(info.Postfixes, allowlist, detectedOwners, ref foundExternal);
            CheckPatchList(info.Transpilers, allowlist, detectedOwners, ref foundExternal);
        }

        private static void CheckPatchList(IEnumerable<Patch> patches, HashSet<string> allowlist, List<string> detectedOwners, ref bool foundExternal)
        {
            if (patches == null) return;
            foreach (Patch p in patches)
            {
                if (p == null || string.IsNullOrEmpty(p.owner)) continue;
                if (!detectedOwners.Contains(p.owner))
                {
                    detectedOwners.Add(p.owner);
                }
                if (!IsAllowlistedNonSpeedOwner(p.owner, allowlist))
                {
                    foundExternal = true;
                }
            }
        }

        public static bool IsAllowlistedNonSpeedOwner(string owner, HashSet<string> allowlist)
        {
            if (string.IsNullOrEmpty(owner) || allowlist == null)
            {
                return false;
            }
            if (allowlist.Contains(owner))
            {
                return true;
            }
            foreach (string allowed in allowlist)
            {
                if (!string.IsNullOrEmpty(allowed)
                    && owner.Length > allowed.Length
                    && owner[allowed.Length] == '.'
                    && owner.StartsWith(allowed, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool IsModActive(string packageId)
        {
            if (string.IsNullOrEmpty(packageId)) return false;
            return ModLister.GetActiveModWithIdentifier(packageId, true) != null;
        }

        public static List<string> GatherTier1SpeedPackageIds()
        {
            List<string> ids = new List<string>
            {
                "automatic.gunplay",
                "fasterprojectiles",
                "faster.projectiles",
                "projectile.speed",
                "com.yayo.combat3",
                "Mlie.YayosCombat3",
                "com.yayo.yayoCom"
            };
            List<CWTR_ExternalSpeedCompatDef> defs = DefDatabase<CWTR_ExternalSpeedCompatDef>.AllDefsListForReading;
            if (defs != null)
            {
                for (int i = 0; i < defs.Count; i++)
                {
                    CWTR_ExternalSpeedCompatDef d = defs[i];
                    if (d != null && d.externalSpeedPackageIds != null)
                    {
                        for (int j = 0; j < d.externalSpeedPackageIds.Count; j++)
                        {
                            string id = d.externalSpeedPackageIds[j];
                            if (!string.IsNullOrEmpty(id) && !ids.Contains(id)) ids.Add(id);
                        }
                    }
                }
            }
            return ids;
        }

        public static HashSet<string> GatherNonSpeedHarmonyAllowlist()
        {
            HashSet<string> allow = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "null.carefulwiththatrock",
                "OskarPotocki.VanillaFactionsExpanded.Core",
                "OskarPotocki.VEF",
                "OskarPotocki.VFECore",
                "cruesoe.vanillacombatoverhaul",
                "wowgag.guiperformancepatch",
                "soap.overclock"
            };
            List<CWTR_ExternalSpeedCompatDef> defs = DefDatabase<CWTR_ExternalSpeedCompatDef>.AllDefsListForReading;
            if (defs != null)
            {
                for (int i = 0; i < defs.Count; i++)
                {
                    CWTR_ExternalSpeedCompatDef d = defs[i];
                    if (d != null && d.nonSpeedHarmonyOwnerAllowlist != null)
                    {
                        for (int j = 0; j < d.nonSpeedHarmonyOwnerAllowlist.Count; j++)
                        {
                            string id = d.nonSpeedHarmonyOwnerAllowlist[j];
                            if (!string.IsNullOrEmpty(id)) allow.Add(id);
                        }
                    }
                }
            }
            return allow;
        }

        public static void EnsureReflectionTypesInitialized()
        {
            EnsureUiCacheReflectionInitialized();
            if (_reflectionProbed) return;
            _reflectionProbed = true;

            try
            {
                _vefHeavyExtType = GenTypes.GetTypeInAnyAssembly("VEF.Weapons.HeavyWeapon");
                if (_vefHeavyExtType != null)
                {
                    _vefIsHeavyField = _vefHeavyExtType.GetField("isHeavy", BindingFlags.Public | BindingFlags.Instance);
                    _vefHpDeductField = _vefHeavyExtType.GetField("weaponHitPointsDeductionOnShot", BindingFlags.Public | BindingFlags.Instance);
                }
                _vefMakeshiftExtType = GenTypes.GetTypeInAnyAssembly("VEF.Weapons.MakeshiftProperties");
                _vefDodgeStat = DefDatabase<StatDef>.GetNamedSilentFail("VEF_RangedDodgeChance");
                _vcoEvasionStat = DefDatabase<StatDef>.GetNamedSilentFail("VCO_Evasion");

                Type holdBackType = GenTypes.GetTypeInAnyAssembly("HoldBack.GameComponent_HoldBack");
                if (holdBackType != null)
                {
                    PropertyInfo instProp = holdBackType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
                    if (instProp != null)
                    {
                        _holdBackInstance = instProp.GetValue(null, null);
                    }
                    _holdBackIsActiveMethod = holdBackType.GetMethod("IsActive", BindingFlags.Public | BindingFlags.Instance);
                }

                Type dwExtType = GenTypes.GetTypeInAnyAssembly("ArmouryTactics.DualWieldExtensions");
                if (dwExtType != null)
                {
                    MethodInfo mGetOff = dwExtType.GetMethod("GetOffHander", BindingFlags.Public | BindingFlags.Static);
                    if (mGetOff != null)
                    {
                        _roeGetOffHander = (TryGetOffHanderDel)Delegate.CreateDelegate(typeof(TryGetOffHanderDel), mGetOff, false);
                    }
                    MethodInfo mIsOff = dwExtType.GetMethod("IsOffHandedWeapon", BindingFlags.Public | BindingFlags.Static);
                    if (mIsOff != null)
                    {
                        _roeIsOffHanded = (Func<Thing, bool>)Delegate.CreateDelegate(typeof(Func<Thing, bool>), mIsOff, false);
                    }
                }

                _stasisHediffs = new HashSet<HediffDef>();
                AddSilentHediff(_stasisHediffs, "AArmoury_NetHediff");
                AddSilentHediff(_stasisHediffs, "AArmoury_Paralysis");
                AddSilentHediff(_stasisHediffs, "Abasia");
                AddSilentHediff(_stasisHediffs, "Anesthetic");
                AddSilentHediff(_stasisHediffs, "VWE_Anesthetic");
            }
            catch (Exception ex)
            {
                CWTR_Debug.LogErrorOnce("Reflection probe warning: " + ex.Message, 8912341);
            }
        }

        private static Type FindTypeAnyAssemblySafe(string fullName)
        {
            if (string.IsNullOrEmpty(fullName))
            {
                return null;
            }
            try
            {
                Type t = AccessTools.TypeByName(fullName);
                if (t != null)
                {
                    return t;
                }
            }
            catch
            {
            }
            try
            {
                return GenTypes.GetTypeInAnyAssembly(fullName);
            }
            catch
            {
                return null;
            }
        }

        private static void EnsureUiCacheReflectionInitialized()
        {
            if (_uiCacheReflectionProbed)
            {
                return;
            }
            _uiCacheReflectionProbed = true;

            try
            {
                _gizmoCacheFrameField = AccessTools.Field(typeof(GizmoGridDrawer), "cacheFrame");
            }
            catch
            {
            }

            try
            {
                Type gppInspect = FindTypeAnyAssemblySafe("GUIPerformancePatch.GppInspectPane");
                if (gppInspect != null)
                {
                    _gppInspectLastSelField = AccessTools.Field(gppInspect, "lastSel");
                    _gppInspectLastTickField = AccessTools.Field(gppInspect, "lastTick");
                    _gppInspectLastStrField = AccessTools.Field(gppInspect, "lastStr");
                    _gppInspectLastLowThingField = AccessTools.Field(gppInspect, "lastLowThing");
                    _gppInspectLastLowTickField = AccessTools.Field(gppInspect, "lastLowTick");
                    _gppInspectLastLowField = AccessTools.Field(gppInspect, "lastLow");
                }

                Type gppGizmoReuse = FindTypeAnyAssemblySafe("GUIPerformancePatch.GppGizmoReuse");
                if (gppGizmoReuse != null)
                {
                    _gppGizmoLastInputFrameField = AccessTools.Field(gppGizmoReuse, "lastInputFrame");
                }
            }
            catch
            {
            }
        }

        public static void InvalidateExternalUiCaches()
        {
            EnsureUiCacheReflectionInitialized();

            try
            {
                if (!UnityData.IsInMainThread)
                {
                    return;
                }
            }
            catch
            {
                return;
            }

            try
            {
                if (_gppInspectLastSelField != null)
                {
                    _gppInspectLastSelField.SetValue(null, null);
                }
                if (_gppInspectLastTickField != null)
                {
                    _gppInspectLastTickField.SetValue(null, -1);
                }
                if (_gppInspectLastStrField != null)
                {
                    _gppInspectLastStrField.SetValue(null, null);
                }
                if (_gppInspectLastLowThingField != null)
                {
                    _gppInspectLastLowThingField.SetValue(null, null);
                }
                if (_gppInspectLastLowTickField != null)
                {
                    _gppInspectLastLowTickField.SetValue(null, -1);
                }
                if (_gppInspectLastLowField != null)
                {
                    _gppInspectLastLowField.SetValue(null, null);
                }
                if (_gizmoCacheFrameField != null)
                {
                    _gizmoCacheFrameField.SetValue(null, -1);
                }
                if (_gppGizmoLastInputFrameField != null)
                {
                    try
                    {
                        _gppGizmoLastInputFrameField.SetValue(null, Time.frameCount);
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }
        }

        private static void AddSilentHediff(HashSet<HediffDef> set, string defName)
        {
            HediffDef h = DefDatabase<HediffDef>.GetNamedSilentFail(defName);
            if (h != null) set.Add(h);
        }

        public static void GetVefWeaponInfo(ThingDef def, out bool hasHeavyExt, out bool isHeavy, out int hpDeductionOnShot, out bool hasMakeshiftExt)
        {
            hasHeavyExt = false;
            isHeavy = false;
            hpDeductionOnShot = 0;
            hasMakeshiftExt = false;

            if (def == null || def.modExtensions == null) return;
            EnsureReflectionTypesInitialized();

            for (int i = 0; i < def.modExtensions.Count; i++)
            {
                DefModExtension ext = def.modExtensions[i];
                if (ext == null) continue;
                if (_vefHeavyExtType != null && _vefHeavyExtType.IsInstanceOfType(ext))
                {
                    hasHeavyExt = true;
                    try
                    {
                        if (_vefIsHeavyField != null)
                        {
                            object v = _vefIsHeavyField.GetValue(ext);
                            if (v is bool) isHeavy = (bool)v;
                        }
                        if (_vefHpDeductField != null)
                        {
                            object d = _vefHpDeductField.GetValue(ext);
                            if (d is int) hpDeductionOnShot = (int)d;
                        }
                    }
                    catch { }
                }
                if (_vefMakeshiftExtType != null && _vefMakeshiftExtType.IsInstanceOfType(ext))
                {
                    hasMakeshiftExt = true;
                }
            }
        }

        public static bool HasModExtensionTypeName(ThingDef def, string typeNameSuffix)
        {
            if (def == null || def.modExtensions == null) return false;
            for (int i = 0; i < def.modExtensions.Count; i++)
            {
                DefModExtension ext = def.modExtensions[i];
                if (ext == null) continue;
                string full = ext.GetType().FullName ?? ext.GetType().Name;
                if (full.IndexOf(typeNameSuffix, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            return false;
        }

        public static bool HasDeleteOnDropCompDef(ThingDef def)
        {
            if (def == null || def.comps == null) return false;
            for (int i = 0; i < def.comps.Count; i++)
            {
                CompProperties cp = def.comps[i];
                if (cp == null || cp.compClass == null) continue;
                string name = cp.compClass.Name;
                if (name.IndexOf("DeleteOnDrop", StringComparison.OrdinalIgnoreCase) >= 0
                    || name.IndexOf("DestroyOnDrop", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool HasStasisHediff(Pawn pawn)
        {
            if (pawn == null || pawn.health == null || pawn.health.hediffSet == null) return false;
            EnsureReflectionTypesInitialized();
            if (_stasisHediffs == null || _stasisHediffs.Count == 0) return false;

            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff h = hediffs[i];
                if (h != null && h.def != null && _stasisHediffs.Contains(h.def))
                {
                    return true;
                }
            }
            return false;
        }

        public static float GetPreShotEvasion(Pawn pawn)
        {
            if (pawn == null) return 0.0f;
            EnsureReflectionTypesInitialized();
            float ev = 0.0f;
            try
            {
                if (_vefDodgeStat != null)
                {
                    ev = Math.Max(ev, pawn.GetStatValue(_vefDodgeStat, true, -1));
                }
                if (_vcoEvasionStat != null)
                {
                    ev = Math.Max(ev, pawn.GetStatValue(_vcoEvasionStat, true, -1));
                }
            }
            catch { }
            return CWTR_Math.Clamp(ev, 0.0f, 0.95f);
        }

        public static bool IsHoldBackActive(Pawn pawn)
        {
            if (pawn == null) return false;
            EnsureReflectionTypesInitialized();
            if (_holdBackIsActiveMethod == null) return false;
            try
            {
                object inst = _holdBackInstance;
                if (inst == null && Current.Game != null)
                {
                    Type t = _holdBackIsActiveMethod.DeclaringType;
                    if (t != null) inst = Current.Game.GetComponent(t);
                    _holdBackInstance = inst;
                }
                if (inst == null) return false;
                object res = _holdBackIsActiveMethod.Invoke(inst, new object[] { pawn });
                return (res is bool) && (bool)res;
            }
            catch (Exception ex)
            {
                CWTR_Debug.LogErrorOnce("HoldBack bridge error: " + ex.Message, 8912342);
                return false;
            }
        }

        public static bool IsRoeOffHandWeapon(Thing weapon)
        {
            if (weapon == null) return false;
            EnsureReflectionTypesInitialized();
            if (_roeIsOffHanded == null) return false;
            try
            {
                return _roeIsOffHanded(weapon);
            }
            catch
            {
                return false;
            }
        }

        public static bool TryGetRoeOffHandWeapon(Pawn pawn, out ThingWithComps offHand)
        {
            offHand = null;
            if (pawn == null) return false;
            EnsureReflectionTypesInitialized();
            if (_roeGetOffHander == null) return false;
            try
            {
                return _roeGetOffHander(pawn, out offHand) && offHand != null;
            }
            catch
            {
                return false;
            }
        }
    }
}
