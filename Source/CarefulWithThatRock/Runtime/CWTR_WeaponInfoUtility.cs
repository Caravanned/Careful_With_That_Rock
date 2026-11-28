using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Threading;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using CarefulWithThatRock.Core;

namespace CarefulWithThatRock.Runtime
{
    public static class CWTR_WeaponInfoUtility
    {
        public static IEnumerable<StatDrawEntry> BuildSpecialDisplayStats(Thing weapon)
        {
            if (weapon == null || weapon.def == null)
            {
                yield break;
            }

            CompatLocks locks = CWTR_ModContext.Locks;
            if (locks != null && locks.CEStandby)
            {
                yield break;
            }

            CWTR_Settings settings = CWTR_ModContext.Settings ?? new CWTR_Settings();
            WeaponClassificationRecord rec = CWTR_ModContext.GetRecord(weapon.def);
            if (rec == null || rec.WeaponClass == CWTR_WeaponClass.Ignored)
            {
                yield break;
            }

            Pawn wielder = CWTR_WeaponStatHelper.TryResolveEquippedWielder(weapon);
            SnapshotPayload snap = (wielder != null && CWTR_ModContext.Snapshots != null)
                ? CWTR_ModContext.Snapshots.GetSnapshot(wielder, false)
                : null;
            bool eligibleWielder = snap != null && snap.IsScalingEligiblePawn;

            FiringMode activeMode = FiringMode.Normal;
            if (settings.enableFiringModes
                && rec.HasEntitlement(WeaponEntitlementFlags.FiringModes)
                && CWTR_ModContext.AutoStore != null)
            {
                activeMode = CWTR_ModContext.AutoStore.GetActiveFiringMode(weapon, wielder);
            }

            StatCategoryDef cat = StatCategoryDefOf.Weapon_Ranged ?? StatCategoryDefOf.Weapon;

            // 1. Propulsion Class & CWTR Scaling Profile
            string classLabel = FormatWeaponClassName(rec.WeaponClass);
            string classReport = BuildClassReport(weapon, rec, wielder, settings);
            yield return new StatDrawEntry(
                cat,
                "CWTR Propulsion Class",
                classLabel,
                classReport,
                5600,
                null,
                null,
                false,
                false);

            // 2. Firing Mode
            if (settings.enableFiringModes && rec.HasEntitlement(WeaponEntitlementFlags.FiringModes))
            {
                string modeLabel = CWTR_AutoStoreUtility.GetFiringModeLabel(activeMode);
                float md, map, mr, mds, mps, mw;
                CWTR_Math.GetModeMultipliers(activeMode, out md, out map, out mr, out mds, out mps, out mw);
                StringBuilder modeSb = new StringBuilder();
                modeSb.AppendLine("Current CWTR firing mode for this physical ranged weapon.");
                modeSb.AppendLine();
                modeSb.AppendLine(string.Format(
                    "Active Mode: {0}\n  Damage: x{1:F2}\n  Armor Pen: x{2:F2}\n  Range: x{3:F2}\n  Warmup/Cooldown Speed: x{4:F2}\n  Projectile Speed: x{5:F2}\n  Durability Wear: x{6:F2}",
                    modeLabel, md, map, mr, mds, mps, mw));
                yield return new StatDrawEntry(
                    cat,
                    "CWTR Firing Mode",
                    modeLabel,
                    modeSb.ToString().TrimEnd(),
                    5590,
                    null,
                    null,
                    false,
                    false);
            }

            // 3. Effective Projectile Speed
            if (rec.PrimaryBaseSpeed > 0.0f
                && !rec.HasTrait(WeaponTraitFlags.HitscanOrBeam)
                && !rec.HasTrait(WeaponTraitFlags.FlameOrSpray))
            {
                float catMult = 1.0f;
                float globalMult = 1.0f;
                bool isNativeOwner = locks == null || locks.SpeedOwner == SpeedOwnerMode.CWTR_NativeSpeed;
                if (isNativeOwner && rec.SpeedCategory != NativeSpeedCategory.Excluded)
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

                float physSpdMult = 1.0f;
                bool applyMuscleSpeed = settings.enableMuscleProjectileSpeed
                    && rec.HasEntitlement(WeaponEntitlementFlags.ScaleProjSpeedMuscle)
                    && eligibleWielder
                    && (isNativeOwner || (locks != null && locks.SpeedOwner == SpeedOwnerMode.ExternalPassthrough_MuscleOnly));

                if (applyMuscleSpeed)
                {
                    physSpdMult = CWTR_Math.ComputeOptionAPhysicalSpeedMult(
                        rec.WeaponClass,
                        snap.RawMeleeDamage,
                        snap.RawBodySize,
                        snap.RawShootingSkill,
                        activeMode,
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
                    rec.PrimaryBaseSpeed,
                    catMult,
                    globalMult,
                    settings.nativeSpeedCeiling,
                    isNativeOwner,
                    rec.PrimaryBaseSpeed,
                    rec.WeaponClass,
                    physSpdMult,
                    applyMuscleSpeed,
                    settings.capPhysicalSpeedBelowFirearms,
                    slowestBullet,
                    settings.thrownSpeedCeiling);

                StringBuilder spdSb = new StringBuilder();
                spdSb.AppendLine("Effective projectile travel speed after CWTR native ballistics and wielder muscle speed scaling.");
                spdSb.AppendLine();
                spdSb.AppendLine(string.Format("Base XML Speed: {0:F1} t/s", rec.PrimaryBaseSpeed));
                spdSb.AppendLine(string.Format("Speed Owner: {0} ({1})", locks != null ? locks.SpeedOwner.ToString() : "CWTR_NativeSpeed", rec.SpeedCategory));
                if (isNativeOwner)
                {
                    spdSb.AppendLine(string.Format("Native Category Mult: x{0:F2} (Global x{1:F2})", catMult, globalMult));
                }
                if (applyMuscleSpeed)
                {
                    spdSb.AppendLine(string.Format("Wielder ({0}) Muscle/Skill Speed Mult: x{1:F2} (Shoot {2}, MeleeDmg {3:F2}x, BodySize {4:F2})",
                        wielder.LabelShortCap, physSpdMult, snap.RawShootingSkill, snap.RawMeleeDamage, snap.RawBodySize));
                }
                else if (rec.HasEntitlement(WeaponEntitlementFlags.ScaleProjSpeedMuscle))
                {
                    spdSb.AppendLine("Equip on an eligible pawn to apply Option A muscle/shooting speed scaling.");
                }
                spdSb.AppendLine(string.Format("Effective Flight Speed: {0:F1} t/s ({1:F2} tiles/tick)", pEff, pEff / 100.0f));

                yield return new StatDrawEntry(
                    cat,
                    "CWTR Projectile Speed",
                    string.Format("{0:F1} t/s", pEff),
                    spdSb.ToString().TrimEnd(),
                    5375,
                    null,
                    null,
                    false,
                    false);
            }

            // 4. Handling Factor (when equipped)
            if (wielder != null && snap != null && rec.HasEntitlement(WeaponEntitlementFlags.ScaleHandling))
            {
                ThingWithComps dummy;
                float speedFactor = CWTR_StatPartHelper.ComputeSpeedFactor(StatRequest.For(wielder), false, out dummy);
                if (speedFactor > 0.01f && Math.Abs(speedFactor - 1.0f) > 0.0005f)
                {
                    float timeMult = 1.0f / speedFactor;
                    string hReport = string.Format(
                        "Live CWTR draw, aiming, and recovery speed factor while wielded by {0}.\n\nSpeed Factor: x{1:F2}\nWarmup & Cooldown Time Multiplier: x{2:F2}",
                        wielder.LabelShortCap,
                        speedFactor,
                        timeMult);
                    yield return new StatDrawEntry(
                        cat,
                        "CWTR Handling Speed",
                        string.Format("x{0:F2} ({1:P0} time)", speedFactor, timeMult),
                        hReport,
                        5370,
                        null,
                        null,
                        false,
                        false);
                }
            }

            // 5. Wear & Auto-Store Protection Status
            if (weapon.def.useHitPoints)
            {
                ICWTR_AutoStoreService autoStore = CWTR_ModContext.AutoStore;
                bool isProtected = autoStore != null && autoStore.IsProtectedRangedWeapon(weapon, wielder, settings);
                bool isLocked = autoStore != null && autoStore.IsLowDurabilityLocked(weapon);
                float wearPerShot = (autoStore != null && wielder != null)
                    ? autoStore.ComputeWearPerShotForWeapon(weapon, wielder, rec, activeMode, settings)
                    : 0.0f;

                if (rec.HasEntitlement(WeaponEntitlementFlags.RawWear) || isProtected || isLocked)
                {
                    int maxHp = Math.Max(1, weapon.MaxHitPoints);
                    int thresholdHp = CWTR_Math.ComputeEffectiveAutoStoreThreshold(maxHp, settings.autoStoreThresholdPct, settings.autoStoreMinHpFloor);
                    int unlockHp = Math.Max(thresholdHp, CWTR_Math.ComputeHysteresisUnlockHp(maxHp, settings.autoStoreThresholdPct, settings.autoStoreHysteresisPct));

                    string statusShort;
                    if (isLocked)
                    {
                        statusShort = "Low-HP Locked";
                    }
                    else if (isProtected)
                    {
                        statusShort = wearPerShot > 0.0001f
                            ? string.Format("{0:F2} HP/shot (Protected)", wearPerShot)
                            : "Protected";
                    }
                    else if (wearPerShot > 0.0001f)
                    {
                        statusShort = string.Format("{0:F2} HP/shot", wearPerShot);
                    }
                    else if (rec.YieldWearToVEF)
                    {
                        statusShort = "VEF Wear-Managed";
                    }
                    else
                    {
                        statusShort = string.Format("Base {0:F2} HP/shot", rec.BaseWear);
                    }

                    StringBuilder wearSb = new StringBuilder();
                    wearSb.AppendLine("CWTR physical strain durability wear and Auto-Store anti-break protection status.");
                    wearSb.AppendLine();
                    if (rec.YieldWearToVEF)
                    {
                        wearSb.AppendLine("Wear Source: Yielded to Vanilla Expanded Framework (HeavyWeapon / Makeshift).");
                    }
                    else
                    {
                        wearSb.AppendLine(string.Format("Base Class Wear: {0:F2} HP/shot", rec.BaseWear));
                        if (wielder != null)
                        {
                            wearSb.AppendLine(string.Format("Live Wielder Wear ({0}): {1:F3} HP/shot", wielder.LabelShortCap, wearPerShot));
                        }
                    }
                    wearSb.AppendLine(string.Format("Protection Scope ({0}): {1}", settings.autoStoreScope, isProtected ? "PROTECTED" : "Unprotected"));
                    if (isProtected)
                    {
                        wearSb.AppendLine(string.Format("Auto-Store Threshold: <= {0}/{1} HP | Repair Unlock: > {2} HP", thresholdHp, maxHp, unlockHp));
                    }
                    if (isLocked)
                    {
                        wearSb.AppendLine("STATE: LOCKED AT LOW DURABILITY (repair above unlock HP or use Unlock Low-HP Lock gizmo).");
                    }

                    yield return new StatDrawEntry(
                        cat,
                        "CWTR Wear & Protection",
                        statusShort,
                        wearSb.ToString().TrimEnd(),
                        5365,
                        null,
                        null,
                        false,
                        false);
                }
            }
        }

        public static string BuildCompactInspectLine(Thing weapon)
        {
            if (weapon == null || weapon.def == null)
            {
                return null;
            }
            CompatLocks locks = CWTR_ModContext.Locks;
            if (locks != null && locks.CEStandby)
            {
                return null;
            }
            CWTR_Settings settings = CWTR_ModContext.Settings;
            WeaponClassificationRecord rec = CWTR_ModContext.GetRecord(weapon.def);
            if (settings == null || rec == null || rec.WeaponClass == CWTR_WeaponClass.Ignored)
            {
                return null;
            }

            Pawn wielder = CWTR_WeaponStatHelper.TryResolveEquippedWielder(weapon);
            StringBuilder sb = new StringBuilder();
            sb.Append("CWTR: ");
            sb.Append(FormatWeaponClassShort(rec.WeaponClass));

            if (settings.enableFiringModes && rec.HasEntitlement(WeaponEntitlementFlags.FiringModes) && CWTR_ModContext.AutoStore != null)
            {
                FiringMode mode = CWTR_ModContext.AutoStore.GetActiveFiringMode(weapon, wielder);
                sb.Append(" | Mode: ");
                sb.Append(CWTR_AutoStoreUtility.GetFiringModeLabel(mode));
            }

            if (CWTR_ModContext.AutoStore != null)
            {
                if (CWTR_ModContext.AutoStore.IsLowDurabilityLocked(weapon))
                {
                    sb.Append(" | Low-HP Locked");
                }
                else if (CWTR_ModContext.AutoStore.IsProtectedRangedWeapon(weapon, wielder, settings))
                {
                    sb.Append(" | Protected");
                }
            }

            return sb.ToString();
        }

        private static string BuildClassReport(Thing weapon, WeaponClassificationRecord rec, Pawn wielder, CWTR_Settings settings)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Format("Classification: {0} (Rule: {1})", rec.WeaponClass, rec.MatchedRuleId ?? "Auto"));
            sb.AppendLine(string.Format("Traits: {0}", rec.Traits));
            sb.AppendLine();
            sb.AppendLine(string.Format("Scaling Weights (Total G={0:F2}x):", settings.globalScalingIntensity));
            sb.AppendLine(string.Format("  Manipulation: {0:P0}", rec.WManipulation));
            sb.AppendLine(string.Format("  Melee Skill: {0:P0}", rec.WMeleeSkill));
            sb.AppendLine(string.Format("  Melee Damage Factor: {0:P0} (multiplicative power)", rec.WMeleeDamage));
            sb.AppendLine(string.Format("  Body Size: {0:P0}", rec.WBodySize));

            if (wielder != null)
            {
                Pawn unused;
                WeaponClassificationRecord unusedRec;
                SnapshotPayload snap;
                FiringMode mode;
                float dmgMult, apMult, rngMult, factorDmg, factorRng;
                if (CWTR_WeaponStatHelper.TryComputeWeaponMultipliers(
                    weapon, true, true,
                    out unused, out unusedRec, out snap, out mode,
                    out dmgMult, out apMult, out rngMult, out factorDmg, out factorRng)
                    && snap != null)
                {
                    sb.AppendLine();
                    sb.AppendLine(string.Format("Live Wielder ({0}):", wielder.LabelShortCap));
                    sb.AppendLine(string.Format("  Manip={0:F2} (-> {1:F2}x), Melee={2} (-> {3:F2}x)",
                        snap.RawManip, snap.ManipMult, snap.RawMeleeSkill, snap.MeleeSkillMult));
                    sb.AppendLine(string.Format("  MeleeDmg={0:F2} (-> {1:F2}x), BodySize={2:F2} (-> dmg {3:F2}x, rng {4:F2}x)",
                        snap.RawMeleeDamage, snap.MeleeDamageMult, snap.RawBodySize, snap.BodySizeDmg, snap.BodySizeRng));
                    sb.AppendLine(string.Format("  Effective Multipliers: Dmg x{0:F2}, AP x{1:F2}, Range x{2:F2}",
                        dmgMult, apMult, rngMult));
                }
            }
            else
            {
                sb.AppendLine();
                sb.AppendLine("Currently unequipped: Damage, Armor Penetration, and Range update dynamically while wielded by a pawn.");
            }

            return sb.ToString().TrimEnd();
        }

        private static string FormatWeaponClassName(CWTR_WeaponClass cls)
        {
            switch (cls)
            {
                case CWTR_WeaponClass.Physical_LightBow: return "Physical (Light Bow)";
                case CWTR_WeaponClass.Physical_HeavyBow: return "Physical (Heavy Bow)";
                case CWTR_WeaponClass.Physical_Sling: return "Physical (Sling)";
                case CWTR_WeaponClass.Physical_Whip: return "Physical (Whip)";
                case CWTR_WeaponClass.Physical_Thrown_Reusable: return "Physical (Thrown - Reusable)";
                case CWTR_WeaponClass.Physical_Thrown_OneUse: return "Physical (Thrown - One Use)";
                case CWTR_WeaponClass.Physical_Thrown_Explosive: return "Physical (Thrown Explosive)";
                case CWTR_WeaponClass.Mechanical_Standard: return "Mechanical (Standard)";
                case CWTR_WeaponClass.Mechanical_Compound: return "Mechanical (Compound)";
                case CWTR_WeaponClass.Firearm_Heavy: return "Firearm (Heavy)";
                case CWTR_WeaponClass.Firearm_Light: return "Firearm (Light)";
                default: return "Ignored";
            }
        }

        private static string FormatWeaponClassShort(CWTR_WeaponClass cls)
        {
            switch (cls)
            {
                case CWTR_WeaponClass.Physical_LightBow: return "Light Bow";
                case CWTR_WeaponClass.Physical_HeavyBow: return "Heavy Bow";
                case CWTR_WeaponClass.Physical_Sling: return "Sling";
                case CWTR_WeaponClass.Physical_Whip: return "Whip";
                case CWTR_WeaponClass.Physical_Thrown_Reusable: return "Thrown";
                case CWTR_WeaponClass.Physical_Thrown_OneUse: return "Thrown (1-Use)";
                case CWTR_WeaponClass.Physical_Thrown_Explosive: return "Thrown Explosive";
                case CWTR_WeaponClass.Mechanical_Standard: return "Mechanical";
                case CWTR_WeaponClass.Mechanical_Compound: return "Compound";
                case CWTR_WeaponClass.Firearm_Heavy: return "Heavy Firearm";
                case CWTR_WeaponClass.Firearm_Light: return "Light Firearm";
                default: return "Ignored";
            }
        }
    }

    public static class CWTR_InfoCardRefreshUtility
    {
        private const long CheckIntervalMs = 150L;

        private static readonly FieldInfo _cachedDrawEntriesField = AccessTools.Field(typeof(StatsReportUtility), "cachedDrawEntries");
        private static readonly FieldInfo _cachedEntryValuesField = AccessTools.Field(typeof(StatsReportUtility), "cachedEntryValues");
        private static readonly FieldInfo _selectedEntryField = AccessTools.Field(typeof(StatsReportUtility), "selectedEntry");

        private static int _lastThingId;
        private static int _lastFingerprint;
        private static long _lastCheckMs;
        private static int _forceNextRefreshFlag;
        private static int _pendingExternalUiFlushFlag;

        public static void RequestRefreshIfRelevant(Pawn pawn)
        {
            if (pawn == null)
            {
                return;
            }
            if (IsPawnRelevantToUi(pawn))
            {
                RequestRefresh();
            }
        }

        private static bool IsPawnRelevantToUi(Pawn pawn)
        {
            if (pawn == null)
            {
                return false;
            }
            int lastId = Volatile.Read(ref _lastThingId);
            if (lastId > 0)
            {
                if (pawn.thingIDNumber == lastId)
                {
                    return true;
                }
                if (pawn.equipment != null && pawn.equipment.Primary != null && pawn.equipment.Primary.thingIDNumber == lastId)
                {
                    return true;
                }
            }
            try
            {
                if (Find.Selector != null && Find.Selector.IsSelected(pawn))
                {
                    return true;
                }
            }
            catch
            {
            }
            return false;
        }

        public static void RequestRefresh()
        {
            Interlocked.Exchange(ref _forceNextRefreshFlag, 1);
            if (SafeIsInMainThread())
            {
                FlushMainThreadUiCaches();
            }
            else
            {
                Interlocked.Exchange(ref _pendingExternalUiFlushFlag, 1);
            }
        }

        public static void FlushPendingMainThreadRefreshIfNeeded()
        {
            if (Volatile.Read(ref _pendingExternalUiFlushFlag) == 0 || !SafeIsInMainThread())
            {
                return;
            }
            if (Interlocked.Exchange(ref _pendingExternalUiFlushFlag, 0) != 0)
            {
                FlushMainThreadUiCaches();
            }
        }

        private static void FlushMainThreadUiCaches()
        {
            try
            {
                ClearCachedStatsFields();
            }
            catch
            {
            }
            CWTR_CompatEnvironment.InvalidateExternalUiCaches();
        }

        private static bool SafeIsInMainThread()
        {
            try
            {
                return UnityData.IsInMainThread;
            }
            catch
            {
                return false;
            }
        }

        public static void OnBeforeDrawStatsReport(Thing thing, out string prevSelectedLabel)
        {
            prevSelectedLabel = null;
            FlushPendingMainThreadRefreshIfNeeded();
            if (thing == null || _cachedDrawEntriesField == null)
            {
                return;
            }

            Pawn inspectedPawn = thing as Pawn;
            bool isRelevantWeapon = inspectedPawn == null && CWTR_ModContext.GetRecord(thing.def) != null;
            if (inspectedPawn == null && !isRelevantWeapon)
            {
                return;
            }

            long nowMs = (Stopwatch.GetTimestamp() * 1000L) / Math.Max(1L, Stopwatch.Frequency);
            int thingId = thing.thingIDNumber;
            bool forceRefresh = Volatile.Read(ref _forceNextRefreshFlag) != 0;

            if (!forceRefresh && thingId == _lastThingId && nowMs >= _lastCheckMs && (nowMs - _lastCheckMs) < CheckIntervalMs)
            {
                return;
            }

            _lastCheckMs = nowMs;
            int fingerprint = ComputeLiveFingerprint(thing, inspectedPawn);

            if (thingId != _lastThingId)
            {
                _lastThingId = thingId;
                _lastFingerprint = fingerprint;
                if (!forceRefresh)
                {
                    return;
                }
            }

            if (forceRefresh || fingerprint != _lastFingerprint)
            {
                Interlocked.Exchange(ref _forceNextRefreshFlag, 0);
                _lastFingerprint = fingerprint;

                List<StatDrawEntry> entries = _cachedDrawEntriesField.GetValue(null) as List<StatDrawEntry>;
                if (entries != null && entries.Count > 0)
                {
                    if (_selectedEntryField != null)
                    {
                        StatDrawEntry sel = _selectedEntryField.GetValue(null) as StatDrawEntry;
                        if (sel != null)
                        {
                            prevSelectedLabel = sel.LabelCap;
                        }
                    }
                    ClearCachedStatsFields();
                }
                CWTR_CompatEnvironment.InvalidateExternalUiCaches();
            }
        }

        public static void OnAfterDrawStatsReport(string prevSelectedLabel)
        {
            if (string.IsNullOrEmpty(prevSelectedLabel) || _cachedDrawEntriesField == null || _selectedEntryField == null)
            {
                return;
            }

            try
            {
                List<StatDrawEntry> entries = _cachedDrawEntriesField.GetValue(null) as List<StatDrawEntry>;
                if (entries == null)
                {
                    return;
                }
                for (int i = 0; i < entries.Count; i++)
                {
                    StatDrawEntry e = entries[i];
                    if (e != null && string.Equals(e.LabelCap, prevSelectedLabel, StringComparison.Ordinal))
                    {
                        _selectedEntryField.SetValue(null, e);
                        return;
                    }
                }
            }
            catch
            {
            }
        }

        private static void ClearCachedStatsFields()
        {
            if (_cachedDrawEntriesField != null)
            {
                List<StatDrawEntry> entries = _cachedDrawEntriesField.GetValue(null) as List<StatDrawEntry>;
                if (entries != null)
                {
                    entries.Clear();
                }
            }
            if (_cachedEntryValuesField != null)
            {
                List<string> vals = _cachedEntryValuesField.GetValue(null) as List<string>;
                if (vals != null)
                {
                    vals.Clear();
                }
            }
        }

        private static int ComputeLiveFingerprint(Thing thing, Pawn inspectedPawn)
        {
            unchecked
            {
                int h = 17;
                h = h * 31 + CWTR_ModContext.SettingsGenerationId;
                h = h * 31 + thing.HitPoints;
                h = h * 31 + thing.MaxHitPoints;

                ThingWithComps twc = thing as ThingWithComps;
                CompMuscleRanged comp = twc != null ? twc.GetComp<CompMuscleRanged>() : null;
                if (comp != null)
                {
                    h = h * 31 + (int)comp.currentMode;
                    h = h * 31 + (comp.lockedLowDurability ? 1 : 0);
                    h = h * 31 + (comp.manualProtectPinned ? 1 : 0);
                }

                Pawn wielder = inspectedPawn ?? CWTR_WeaponStatHelper.TryResolveEquippedWielder(thing);
                h = h * 31 + (wielder != null ? wielder.thingIDNumber : 0);

                if (wielder != null)
                {
                    ThingWithComps primary = wielder.equipment != null ? wielder.equipment.Primary : null;
                    h = h * 31 + (primary != null ? primary.thingIDNumber : 0);
                    if (primary != null)
                    {
                        CompMuscleRanged pComp = primary.GetComp<CompMuscleRanged>();
                        if (pComp != null)
                        {
                            h = h * 31 + (int)pComp.currentMode;
                            h = h * 31 + (pComp.lockedLowDurability ? 1 : 0);
                        }
                    }

                    if (CWTR_ModContext.Snapshots != null)
                    {
                        SnapshotPayload snap = CWTR_ModContext.Snapshots.GetSnapshot(wielder, false);
                        if (snap != null)
                        {
                            h = h * 31 + Mathf.RoundToInt(snap.RawManip * 100.0f);
                            h = h * 31 + Mathf.RoundToInt(snap.RawMeleeDamage * 100.0f);
                            h = h * 31 + Mathf.RoundToInt(snap.RawBodySize * 100.0f);
                            h = h * 31 + snap.RawMeleeSkill;
                            h = h * 31 + snap.RawShootingSkill;
                            h = h * 31 + Mathf.RoundToInt(snap.RawMoveSpeed * 100.0f);
                            h = h * 31 + Mathf.RoundToInt(snap.RawSight * 100.0f);
                            h = h * 31 + (snap.HoldBackNonLethalActive ? 1 : 0);
                        }
                    }
                }

                return h;
            }
        }
    }
}
