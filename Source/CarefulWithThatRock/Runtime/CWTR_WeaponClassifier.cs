using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using RimWorld;
using Verse;
using CarefulWithThatRock.Core;

namespace CarefulWithThatRock.Runtime
{
    public sealed class CWTR_WeaponClassifier : ICWTR_WeaponClassifier
    {
        private sealed class ClassifierState
        {
            public static readonly ClassifierState Empty = new ClassifierState(
                new Dictionary<ThingDef, WeaponClassificationRecord>(),
                new List<WeaponClassificationRecord>().AsReadOnly(),
                new Dictionary<ProjectileProperties, float>(),
                92.0f,
                0,
                0);

            public readonly Dictionary<ThingDef, WeaponClassificationRecord> RecordsByDef;
            public readonly IList<WeaponClassificationRecord> AllRecordsReadOnly;
            public readonly Dictionary<ProjectileProperties, float> NativeSpeedTable;
            public readonly float SlowestBulletSpeed;
            public readonly int TotalClassified;
            public readonly int FallbackCount;

            public ClassifierState(
                Dictionary<ThingDef, WeaponClassificationRecord> recordsByDef,
                IList<WeaponClassificationRecord> allRecordsReadOnly,
                Dictionary<ProjectileProperties, float> nativeSpeedTable,
                float slowestBulletSpeed,
                int totalClassified,
                int fallbackCount)
            {
                RecordsByDef = recordsByDef;
                AllRecordsReadOnly = allRecordsReadOnly;
                NativeSpeedTable = nativeSpeedTable;
                SlowestBulletSpeed = slowestBulletSpeed;
                TotalClassified = totalClassified;
                FallbackCount = fallbackCount;
            }
        }

        private readonly object _rebuildLock = new object();
        private readonly HashSet<CompProperties_MuscleRanged> _autoInjectedComps = new HashSet<CompProperties_MuscleRanged>();
        private readonly HashSet<CWTR_MuscleRangedExtension> _autoInjectedExtensions = new HashSet<CWTR_MuscleRangedExtension>();
        private ClassifierState _state = ClassifierState.Empty;

        public CWTR_WeaponClassifier()
        {
        }

        public IList<WeaponClassificationRecord> AllWeaponRecords
        {
            get
            {
                ClassifierState state = Volatile.Read(ref _state);
                return state.AllRecordsReadOnly;
            }
        }

        public float SlowestDetectedBulletSpeed
        {
            get
            {
                ClassifierState state = Volatile.Read(ref _state);
                return state.SlowestBulletSpeed;
            }
        }

        public int TotalClassifiedWeapons
        {
            get
            {
                ClassifierState state = Volatile.Read(ref _state);
                return state.TotalClassified;
            }
        }

        public int FallbackCount
        {
            get
            {
                ClassifierState state = Volatile.Read(ref _state);
                return state.FallbackCount;
            }
        }

        public WeaponClassificationRecord GetRecord(ThingDef weaponDef)
        {
            if (weaponDef == null)
            {
                return null;
            }
            ClassifierState state = Volatile.Read(ref _state);
            WeaponClassificationRecord rec;
            if (state.RecordsByDef.TryGetValue(weaponDef, out rec))
            {
                return rec;
            }
            return null;
        }

        public bool TryGetNativeSpeed(ProjectileProperties props, out float nativeSpeed)
        {
            if (props == null)
            {
                nativeSpeed = 0.0f;
                return false;
            }
            ClassifierState state = Volatile.Read(ref _state);
            return state.NativeSpeedTable.TryGetValue(props, out nativeSpeed);
        }

        public void RebuildAll(CWTR_Settings settings, CompatLocks locks)
        {
            CWTR_Settings safeSettings = settings ?? CWTR_ModContext.Settings ?? new CWTR_Settings();
            CompatLocks safeLocks = locks ?? CWTR_ModContext.Locks ?? new CompatLocks();

            lock (_rebuildLock)
            {
                List<ThingDef> allDefs = DefDatabase<ThingDef>.AllDefsListForReading;
                Dictionary<ThingDef, WeaponClassificationRecord> newRecords = new Dictionary<ThingDef, WeaponClassificationRecord>();
                List<WeaponClassificationRecord> newList = new List<WeaponClassificationRecord>();
                Dictionary<ProjectileProperties, float> newSpeedTable = new Dictionary<ProjectileProperties, float>();

                bool isNativeOwner = safeLocks.SpeedOwner == SpeedOwnerMode.CWTR_NativeSpeed;
                float bulletCatMult = CWTR_ClassifierRules.GetNativeSpeedCategoryMultiplier(
                    NativeSpeedCategory.Bullets,
                    safeSettings.nativeSpeedPreset,
                    safeSettings.customSpeedThrown,
                    safeSettings.customSpeedArrows,
                    safeSettings.customSpeedBullets,
                    safeSettings.customSpeedEnergy);
                float globalSpeedMult = Math.Max(0.01f, safeSettings.globalProjectileSpeedMultiplier);
                float speedCeiling = Math.Max(1.0f, safeSettings.nativeSpeedCeiling);

                float minEligibleBullet = float.MaxValue;
                bool foundEligibleBullet = false;
                int fallbackCount = 0;

                if (allDefs != null)
                {
                    for (int i = 0; i < allDefs.Count; i++)
                    {
                        ThingDef def = allDefs[i];
                        if (def == null)
                        {
                            continue;
                        }

                        // YeetBlades BrawlerFriendly compat: gate on EquipmentType.Primary and Verbs rather than ranged-weapon flag.
                        if (def.equipmentType != EquipmentType.Primary || def.building != null)
                        {
                            continue;
                        }

                        List<VerbProperties> verbs = def.Verbs;
                        if (verbs == null || verbs.Count == 0)
                        {
                            continue;
                        }

                        VerbProperties primaryVerb = SelectPrimaryVerb(verbs);
                        int projVerbCount = CountProjectileVerbs(verbs);

                        CWTR_MuscleRangedExtension authoredExt = FindAuthoredExtension(def);
                        WeaponClassificationInput input = BuildInput(def, primaryVerb, projVerbCount > 0 ? projVerbCount : verbs.Count, authoredExt, safeSettings);
                        WeaponClassificationResult res = CWTR_ClassifierRules.Classify(input);

                        WeaponClassificationRecord rec = BuildRecord(def, input, res, authoredExt, safeSettings, isNativeOwner, globalSpeedMult, speedCeiling);

                        bool shouldInjectComp = rec.HasEntitlement(WeaponEntitlementFlags.InjectComp) && !rec.YieldWearToVEF;
                        SyncWeaponCompAndExtension(def, rec, authoredExt, shouldInjectComp);

                        if (rec.WeaponClass != CWTR_WeaponClass.Ignored && rec.SpeedCategory != NativeSpeedCategory.Excluded)
                        {
                            RegisterVerbProjectiles(verbs, rec, safeSettings, isNativeOwner, globalSpeedMult, speedCeiling, newSpeedTable);
                        }

                        if (CWTR_ClassifierRules.IsEligibleForSlowestBulletFloor(input, rec.WeaponClass))
                        {
                            float bSpeed = input.ProjectileBaseSpeed;
                            if (isNativeOwner)
                            {
                                bSpeed = Math.Min(speedCeiling, bSpeed * bulletCatMult * globalSpeedMult);
                            }
                            if (!float.IsNaN(bSpeed) && !float.IsInfinity(bSpeed) && bSpeed > 0.0f && bSpeed < minEligibleBullet)
                            {
                                minEligibleBullet = bSpeed;
                                foundEligibleBullet = true;
                            }
                        }

                        newRecords[def] = rec;
                        newList.Add(rec);
                        if (rec.Confidence == ClassificationConfidence.Fallback)
                        {
                            fallbackCount++;
                        }
                    }
                }

                float slowestBullet = foundEligibleBullet ? minEligibleBullet : 92.0f;
                ReadOnlyCollection<WeaponClassificationRecord> readOnlyList = new ReadOnlyCollection<WeaponClassificationRecord>(newList);
                ClassifierState nextState = new ClassifierState(newRecords, readOnlyList, newSpeedTable, slowestBullet, newList.Count, fallbackCount);
                Volatile.Write(ref _state, nextState);

                if (CWTR_Debug.Enabled(CWTR_DebugChannel.Classifier))
                {
                    CWTR_Debug.Log(
                        CWTR_DebugChannel.Classifier,
                        string.Format(
                            "RebuildAll complete: {0} weapons classified, {1} projectile speeds indexed, SlowestDetectedBulletSpeed={2:F1}.",
                            newList.Count,
                            newSpeedTable.Count,
                            slowestBullet));
                }
            }
        }

        private static VerbProperties SelectPrimaryVerb(List<VerbProperties> verbs)
        {
            VerbProperties fallback = null;
            for (int i = 0; i < verbs.Count; i++)
            {
                VerbProperties vp = verbs[i];
                if (vp == null)
                {
                    continue;
                }
                if (fallback == null)
                {
                    fallback = vp;
                }
                if (vp.defaultProjectile != null && vp.defaultProjectile.projectile != null)
                {
                    return vp;
                }
            }
            return fallback;
        }

        private static int CountProjectileVerbs(List<VerbProperties> verbs)
        {
            int count = 0;
            for (int i = 0; i < verbs.Count; i++)
            {
                VerbProperties vp = verbs[i];
                if (vp != null && vp.defaultProjectile != null && vp.defaultProjectile.projectile != null)
                {
                    count++;
                }
            }
            return count;
        }

        private CWTR_MuscleRangedExtension FindAuthoredExtension(ThingDef def)
        {
            if (def == null || def.modExtensions == null)
            {
                return null;
            }
            for (int i = 0; i < def.modExtensions.Count; i++)
            {
                CWTR_MuscleRangedExtension ext = def.modExtensions[i] as CWTR_MuscleRangedExtension;
                if (ext != null && !_autoInjectedExtensions.Contains(ext))
                {
                    return ext;
                }
            }
            return null;
        }

        private static WeaponClassificationInput BuildInput(
            ThingDef def,
            VerbProperties primaryVerb,
            int verbCount,
            CWTR_MuscleRangedExtension authoredExt,
            CWTR_Settings settings)
        {
            WeaponClassificationInput input = new WeaponClassificationInput();
            input.DefName = def.defName ?? string.Empty;
            input.Label = !string.IsNullOrEmpty(def.label) ? def.label : (def.defName ?? string.Empty);
            input.ModPackageId = def.modContentPack != null ? (def.modContentPack.PackageId ?? string.Empty) : string.Empty;
            input.EquipmentTypeIsPrimary = def.equipmentType == EquipmentType.Primary;
            input.IsBuilding = def.building != null;
            input.UseHitPoints = def.useHitPoints;
            input.TechLevelInt = (int)def.techLevel;
            input.BaseMass = def.BaseMass;
            input.HasTurretParent = IsTurretOrArtilleryDef(def);
            input.VerbCount = verbCount;

            if (primaryVerb != null)
            {
                input.VerbClassName = primaryVerb.verbClass != null ? primaryVerb.verbClass.Name : string.Empty;
                input.RangedFireRulepackDefName = primaryVerb.rangedFireRulepack != null ? primaryVerb.rangedFireRulepack.defName : string.Empty;

                ThingDef projDef = primaryVerb.defaultProjectile;
                if (projDef != null)
                {
                    input.DefaultProjectileDefName = projDef.defName ?? string.Empty;
                    input.ProjectileThingClassName = projDef.thingClass != null ? (projDef.thingClass.FullName ?? projDef.thingClass.Name) : string.Empty;
                    ProjectileProperties props = projDef.projectile;
                    if (props != null)
                    {
                        input.ProjectileDamageDefName = props.damageDef != null ? props.damageDef.defName : string.Empty;
                        input.ProjectileBaseSpeed = props.speed;
                        input.ProjectileExplosionRadius = props.explosionRadius;
                        input.ProjectileFlyOverhead = props.flyOverhead;
                    }
                }
            }

            bool hasHeavyExt;
            bool isHeavy;
            int hpDeduct;
            bool hasMakeshift;
            CWTR_CompatEnvironment.GetVefWeaponInfo(def, out hasHeavyExt, out isHeavy, out hpDeduct, out hasMakeshift);
            input.HasHeavyWeaponExt = hasHeavyExt;
            input.HeavyWeaponIsHeavy = isHeavy;
            input.HeavyWeaponHpDeduction = hpDeduct;
            input.HasMakeshiftExt = hasMakeshift;

            input.HasBrawlerFriendlyExt = CWTR_CompatEnvironment.HasModExtensionTypeName(def, "BrawlerFriendly");
            input.HasPsychicDamageExt = CWTR_CompatEnvironment.HasModExtensionTypeName(def, "PsychicDamage");
            input.HasSlingPayloadExt = CWTR_CompatEnvironment.HasModExtensionTypeName(def, "SlingPayload");
            input.HasDeleteOnDropComp = CWTR_CompatEnvironment.HasDeleteOnDropCompDef(def);
            input.HasUniqueComp = HasCompAssignableTo(def, typeof(CompProperties_UniqueWeapon), typeof(CompUniqueWeapon));
            input.HasBladelinkComp = HasCompAssignableTo(def, typeof(CompProperties_BladelinkWeapon), typeof(CompBladelinkWeapon));

            if (def.weaponTags != null && def.weaponTags.Count > 0)
            {
                input.WeaponTags = new List<string>(def.weaponTags);
            }

            if (def.weaponClasses != null && def.weaponClasses.Count > 0)
            {
                List<string> clsNames = new List<string>(def.weaponClasses.Count);
                for (int i = 0; i < def.weaponClasses.Count; i++)
                {
                    WeaponClassDef wc = def.weaponClasses[i];
                    if (wc != null && !string.IsNullOrEmpty(wc.defName))
                    {
                        clsNames.Add(wc.defName);
                    }
                }
                input.WeaponClasses = clsNames;
            }

            WeaponClassOverride userOverride = WeaponClassOverride.Auto;
            if (settings != null && settings.userWeaponOverrides != null && !string.IsNullOrEmpty(def.defName))
            {
                WeaponClassOverride found;
                if (settings.userWeaponOverrides.TryGetValue(def.defName, out found))
                {
                    userOverride = found;
                }
            }
            input.UserOverride = userOverride;
            input.BowScalingModel = settings != null ? settings.bowScalingModel : BowScalingModel.MechanicalHandlingOnly;
            input.IgnoreFallbackModdedWeapons = settings != null && settings.ignoreFallbackModdedWeapons;
            input.IsCoreOrOfficialDlc = string.IsNullOrEmpty(input.ModPackageId)
                || input.ModPackageId.StartsWith("ludeon.rimworld", StringComparison.OrdinalIgnoreCase);

            if (authoredExt != null)
            {
                input.HasExplicitExtension = true;
                input.ExplicitExtensionClass = authoredExt.forceIgnore ? CWTR_WeaponClass.Ignored : authoredExt.weaponClass;
            }

            return input;
        }

        private static bool IsTurretOrArtilleryDef(ThingDef def)
        {
            if (def.virtualDefParent != null && def.virtualDefParent.building != null)
            {
                return true;
            }
            if (!string.IsNullOrEmpty(def.defName))
            {
                if (def.defName.StartsWith("Gun_Turret", StringComparison.OrdinalIgnoreCase)
                    || def.defName.StartsWith("Artillery_", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool HasCompAssignableTo(ThingDef def, Type propsType, Type compType)
        {
            if (def == null || def.comps == null)
            {
                return false;
            }
            for (int i = 0; i < def.comps.Count; i++)
            {
                CompProperties cp = def.comps[i];
                if (cp == null)
                {
                    continue;
                }
                if (propsType != null && propsType.IsInstanceOfType(cp))
                {
                    return true;
                }
                if (compType != null && cp.compClass != null && compType.IsAssignableFrom(cp.compClass))
                {
                    return true;
                }
            }
            return false;
        }

        private static WeaponClassificationRecord BuildRecord(
            ThingDef def,
            WeaponClassificationInput input,
            WeaponClassificationResult res,
            CWTR_MuscleRangedExtension authoredExt,
            CWTR_Settings settings,
            bool isNativeOwner,
            float globalSpeedMult,
            float speedCeiling)
        {
            WeaponClassificationRecord rec = new WeaponClassificationRecord();
            rec.WeaponDef = def;
            rec.WeaponClass = res.WeaponClass;
            rec.Entitlements = res.Entitlements;
            rec.Traits = res.Traits;
            rec.MatchedRuleId = res.MatchedRuleId;
            rec.Confidence = res.Confidence;
            rec.SpeedCategory = res.SpeedCategory;
            rec.BaseWear = res.BaseWear;
            rec.WManipulation = res.WManipulation;
            rec.WMeleeSkill = res.WMeleeSkill;
            rec.WMeleeDamage = res.WMeleeDamage;
            rec.WBodySize = res.WBodySize;

            if (rec.WeaponClass == CWTR_WeaponClass.Mechanical_Compound && settings.enableCompoundBowLightScaling)
            {
                rec.Entitlements |= WeaponEntitlementFlags.ScaleDmgAP | WeaponEntitlementFlags.ScaleRange;
            }

            if (rec.HasEntitlement(WeaponEntitlementFlags.RawWear))
            {
                if (rec.WeaponClass == CWTR_WeaponClass.Physical_LightBow
                    || rec.WeaponClass == CWTR_WeaponClass.Physical_HeavyBow
                    || rec.WeaponClass == CWTR_WeaponClass.Physical_Sling)
                {
                    rec.BaseWear = Math.Max(0.0f, settings.baseWearBow);
                }
                else if (rec.WeaponClass == CWTR_WeaponClass.Physical_Whip)
                {
                    rec.BaseWear = Math.Max(0.0f, settings.baseWearWhip);
                }
                else if (rec.WeaponClass == CWTR_WeaponClass.Physical_Thrown_Reusable)
                {
                    rec.BaseWear = Math.Max(0.0f, settings.baseWearThrown);
                }
                else if (rec.WeaponClass == CWTR_WeaponClass.Mechanical_Standard
                    || rec.WeaponClass == CWTR_WeaponClass.Mechanical_Compound)
                {
                    rec.BaseWear = Math.Max(0.0f, settings.baseWearMechanical);
                }
            }

            if (authoredExt != null)
            {
                if (!authoredExt.overrideScaleDmgAP)
                {
                    rec.Entitlements &= ~WeaponEntitlementFlags.ScaleDmgAP;
                }
                if (!authoredExt.overrideScaleRange)
                {
                    rec.Entitlements &= ~WeaponEntitlementFlags.ScaleRange;
                }
                if (!authoredExt.overrideScaleHandling)
                {
                    rec.Entitlements &= ~WeaponEntitlementFlags.ScaleHandling;
                }
                if (!authoredExt.overrideFiringModes)
                {
                    rec.Entitlements &= ~WeaponEntitlementFlags.FiringModes;
                }
                if (!authoredExt.overrideRawWear)
                {
                    rec.Entitlements &= ~WeaponEntitlementFlags.RawWear;
                }
                if (authoredExt.manipulationWeight >= 0.0f)
                {
                    rec.WManipulation = authoredExt.manipulationWeight;
                }
                if (authoredExt.meleeSkillWeight >= 0.0f)
                {
                    rec.WMeleeSkill = authoredExt.meleeSkillWeight;
                }
                if (authoredExt.meleeDamageWeight >= 0.0f)
                {
                    rec.WMeleeDamage = authoredExt.meleeDamageWeight;
                }
                if (authoredExt.bodySizeWeight >= 0.0f)
                {
                    rec.WBodySize = authoredExt.bodySizeWeight;
                }
                if (authoredExt.baseWearPerShot >= 0.0f)
                {
                    rec.BaseWear = authoredExt.baseWearPerShot;
                }
            }

            rec.YieldWearToVEF = (input.HasHeavyWeaponExt && input.HeavyWeaponHpDeduction > 0) || input.HasMakeshiftExt;
            rec.PrimaryBaseSpeed = input.ProjectileBaseSpeed;
            if (rec.PrimaryBaseSpeed > 0.0f && isNativeOwner && rec.SpeedCategory != NativeSpeedCategory.Excluded)
            {
                float catMult = CWTR_ClassifierRules.GetNativeSpeedCategoryMultiplier(
                    rec.SpeedCategory,
                    settings.nativeSpeedPreset,
                    settings.customSpeedThrown,
                    settings.customSpeedArrows,
                    settings.customSpeedBullets,
                    settings.customSpeedEnergy);
                rec.PrimaryNativeSpeed = Math.Min(speedCeiling, rec.PrimaryBaseSpeed * catMult * globalSpeedMult);
            }
            else
            {
                rec.PrimaryNativeSpeed = rec.PrimaryBaseSpeed;
            }

            rec.PrimaryDamageDefName = input.ProjectileDamageDefName ?? string.Empty;
            rec.PrimaryVerbClassName = input.VerbClassName ?? string.Empty;
            rec.SourceModName = def.modContentPack != null
                ? (!string.IsNullOrEmpty(def.modContentPack.Name) ? def.modContentPack.Name : (def.modContentPack.PackageId ?? "Core"))
                : "Core";
            rec.IsSpecialUniqueOrPersonaDef = input.HasUniqueComp || input.HasBladelinkComp;
            rec.EffectiveTechLevelInt = res.EffectiveTechLevelInt;
            rec.TechLevelInferred = res.TechLevelInferred;
            rec.BaseMass = input.BaseMass;
            rec.HasVefHeavyExt = input.HasHeavyWeaponExt;
            rec.VefIsHeavy = input.HeavyWeaponIsHeavy;
            rec.VefHpDeduction = input.HeavyWeaponHpDeduction;
            rec.HasVefMakeshiftExt = input.HasMakeshiftExt;

            return rec;
        }

        private void SyncWeaponCompAndExtension(
            ThingDef def,
            WeaponClassificationRecord rec,
            CWTR_MuscleRangedExtension authoredExt,
            bool shouldInjectComp)
        {
            if (shouldInjectComp)
            {
                if (def.comps == null)
                {
                    def.comps = new List<CompProperties>();
                }
                CompProperties_MuscleRanged existingComp = null;
                for (int i = 0; i < def.comps.Count; i++)
                {
                    CompProperties_MuscleRanged cp = def.comps[i] as CompProperties_MuscleRanged;
                    if (cp != null)
                    {
                        existingComp = cp;
                        break;
                    }
                }
                if (existingComp == null)
                {
                    CompProperties_MuscleRanged addedComp = new CompProperties_MuscleRanged();
                    addedComp.compClass = typeof(CompMuscleRanged);
                    addedComp.weaponClass = rec.WeaponClass;
                    def.comps.Add(addedComp);
                    _autoInjectedComps.Add(addedComp);
                }
                else
                {
                    existingComp.compClass = typeof(CompMuscleRanged);
                    existingComp.weaponClass = rec.WeaponClass;
                }

                if (def.modExtensions == null)
                {
                    def.modExtensions = new List<DefModExtension>();
                }
                if (authoredExt == null)
                {
                    CWTR_MuscleRangedExtension existingExt = null;
                    for (int i = 0; i < def.modExtensions.Count; i++)
                    {
                        CWTR_MuscleRangedExtension ext = def.modExtensions[i] as CWTR_MuscleRangedExtension;
                        if (ext != null && _autoInjectedExtensions.Contains(ext))
                        {
                            existingExt = ext;
                            break;
                        }
                    }
                    if (existingExt == null)
                    {
                        CWTR_MuscleRangedExtension addedExt = new CWTR_MuscleRangedExtension();
                        addedExt.weaponClass = rec.WeaponClass;
                        def.modExtensions.Add(addedExt);
                        _autoInjectedExtensions.Add(addedExt);
                    }
                    else
                    {
                        existingExt.weaponClass = rec.WeaponClass;
                    }
                }
            }
            else
            {
                if (def.comps != null)
                {
                    for (int i = def.comps.Count - 1; i >= 0; i--)
                    {
                        CompProperties_MuscleRanged cp = def.comps[i] as CompProperties_MuscleRanged;
                        if (cp != null && _autoInjectedComps.Contains(cp))
                        {
                            def.comps.RemoveAt(i);
                            _autoInjectedComps.Remove(cp);
                        }
                    }
                }
                if (def.modExtensions != null)
                {
                    for (int i = def.modExtensions.Count - 1; i >= 0; i--)
                    {
                        CWTR_MuscleRangedExtension ext = def.modExtensions[i] as CWTR_MuscleRangedExtension;
                        if (ext != null && _autoInjectedExtensions.Contains(ext))
                        {
                            def.modExtensions.RemoveAt(i);
                            _autoInjectedExtensions.Remove(ext);
                        }
                    }
                }
            }
        }

        private static void RegisterVerbProjectiles(
            List<VerbProperties> verbs,
            WeaponClassificationRecord rec,
            CWTR_Settings settings,
            bool isNativeOwner,
            float globalSpeedMult,
            float speedCeiling,
            Dictionary<ProjectileProperties, float> speedTable)
        {
            for (int i = 0; i < verbs.Count; i++)
            {
                VerbProperties vp = verbs[i];
                if (vp == null || vp.defaultProjectile == null)
                {
                    continue;
                }
                ThingDef projDef = vp.defaultProjectile;
                ProjectileProperties props = projDef.projectile;
                if (props == null)
                {
                    continue;
                }

                float baseSpeed = props.speed;
                if (float.IsNaN(baseSpeed) || float.IsInfinity(baseSpeed) || baseSpeed <= 0.0f)
                {
                    continue;
                }

                if (IsExcludedProjectileVerb(projDef, props, rec, settings))
                {
                    continue;
                }

                NativeSpeedCategory cat = ResolveVerbSpeedCategory(rec, props);
                if (cat == NativeSpeedCategory.Excluded)
                {
                    continue;
                }

                float resolvedSpeed = baseSpeed;
                if (isNativeOwner)
                {
                    float catMult = CWTR_ClassifierRules.GetNativeSpeedCategoryMultiplier(
                        cat,
                        settings.nativeSpeedPreset,
                        settings.customSpeedThrown,
                        settings.customSpeedArrows,
                        settings.customSpeedBullets,
                        settings.customSpeedEnergy);
                    resolvedSpeed = Math.Min(speedCeiling, baseSpeed * catMult * globalSpeedMult);
                }

                if (!float.IsNaN(resolvedSpeed) && !float.IsInfinity(resolvedSpeed) && resolvedSpeed > 0.0f)
                {
                    if (!speedTable.ContainsKey(props))
                    {
                        speedTable[props] = resolvedSpeed;
                    }
                }
            }
        }

        private static bool IsExcludedProjectileVerb(
            ThingDef projDef,
            ProjectileProperties props,
            WeaponClassificationRecord rec,
            CWTR_Settings settings)
        {
            bool customPreset = settings.nativeSpeedPreset == NativeSpeedPreset.Custom;
            if (!customPreset && (rec.HasTrait(WeaponTraitFlags.HitscanOrBeam) || rec.HasTrait(WeaponTraitFlags.FlameOrSpray)))
            {
                return true;
            }

            if (props.speed >= 250.0f)
            {
                return true;
            }

            string projClass = projDef.thingClass != null ? (projDef.thingClass.FullName ?? projDef.thingClass.Name) : string.Empty;
            if (projClass.IndexOf("LaserBeam", StringComparison.OrdinalIgnoreCase) >= 0
                || string.Equals(projDef.thingClass != null ? projDef.thingClass.Name : string.Empty, "Beam", StringComparison.OrdinalIgnoreCase)
                || projClass.IndexOf("BeamProjectile", StringComparison.OrdinalIgnoreCase) >= 0
                || projClass.IndexOf("Expandable", StringComparison.OrdinalIgnoreCase) >= 0
                || projClass.IndexOf("FlameThrower", StringComparison.OrdinalIgnoreCase) >= 0
                || projClass.IndexOf("Projectile_Healing", StringComparison.OrdinalIgnoreCase) >= 0
                || projClass.IndexOf("AbilityProjectile", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            return false;
        }

        private static NativeSpeedCategory ResolveVerbSpeedCategory(WeaponClassificationRecord rec, ProjectileProperties props)
        {
            if (props.explosionRadius > 0.0f || props.flyOverhead || props.speed < 30.0f)
            {
                if (rec.SpeedCategory == NativeSpeedCategory.Bullets || rec.SpeedCategory == NativeSpeedCategory.EnergyOrLasers)
                {
                    return NativeSpeedCategory.ThrownOrSiege;
                }
            }
            return rec.SpeedCategory;
        }
    }
}
