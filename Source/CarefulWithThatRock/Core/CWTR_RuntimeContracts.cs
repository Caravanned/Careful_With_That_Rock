using System.Collections.Generic;
using RimWorld;
using Verse;

namespace CarefulWithThatRock.Core
{
    public sealed class WeaponClassificationRecord
    {
        public ThingDef WeaponDef;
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
        public bool YieldWearToVEF;
        public float PrimaryBaseSpeed;
        public float PrimaryNativeSpeed;
        public string PrimaryDamageDefName;
        public string PrimaryVerbClassName;
        public string SourceModName;
        public bool IsSpecialUniqueOrPersonaDef;
        public int EffectiveTechLevelInt;
        public bool TechLevelInferred;
        public float BaseMass;
        public bool HasVefHeavyExt;
        public bool VefIsHeavy;
        public int VefHpDeduction;
        public bool HasVefMakeshiftExt;

        public bool HasEntitlement(WeaponEntitlementFlags flag)
        {
            return (Entitlements & flag) == flag;
        }

        public bool HasTrait(WeaponTraitFlags flag)
        {
            return (Traits & flag) == flag;
        }
    }

    public sealed class SnapshotPayload
    {
        public int CachedTick;
        public long CachedWallClockMs;
        public int CacheGeneration;
        public int SettingsGen;
        public int WeaponDefHash;
        public bool IsScalingEligiblePawn;
        public bool IsMechanoidOrVehicle;

        public float ManipMult;
        public float MeleeSkillMult;
        public float MeleeDamageMult;
        public float BodySizeDmg;
        public float BodySizeRng;

        public float RawBodySize;
        public float RawManip;
        public float RawMeleeDamage;
        public int RawMeleeSkill;
        public int RawShootingSkill;
        public float RawMoveSpeed;
        public float RawSight;
        public float RawMovingCapacity;
        public float RawConsciousness;

        public bool CanAttemptDodge;
        public float PreShotEvasion;
        public bool HoldBackNonLethalActive;
        public float FleshyManipulationLimbRatio;
        public BodyPartRecord[] EligibleFleshyManipulationParts;
        public float InjuryHealingRecoveryMult;
        public ThingComp CachedRimBodyComp;
    }

    public sealed class ProjectileInstanceData : IExposable
    {
        public float EffectiveSpeed;
        public int OverrideStartingTicks;
        public float DamageMultiplier = 1.0f;
        public float ArmorPenMultiplier = 1.0f;
        public bool IsNonLethal;
        public int LauncherThingId;
        public string EquipmentDefName;
        public int EquipmentThingId;
        public bool IsExplosive;
        public bool LauncherWasAlliedOrPlayer;

        public void ExposeData()
        {
            Scribe_Values.Look(ref EffectiveSpeed, "effSpeed", 45.0f);
            Scribe_Values.Look(ref OverrideStartingTicks, "overrideTicks", 1);
            Scribe_Values.Look(ref DamageMultiplier, "dmgMult", 1.0f);
            Scribe_Values.Look(ref ArmorPenMultiplier, "apMult", 1.0f);
            Scribe_Values.Look(ref IsNonLethal, "nonLethal", false);
            Scribe_Values.Look(ref LauncherThingId, "launcherId", -1);
            Scribe_Values.Look(ref EquipmentDefName, "eqDef", null);
            Scribe_Values.Look(ref EquipmentThingId, "eqId", -1);
            Scribe_Values.Look(ref IsExplosive, "isExplosive", false);
            Scribe_Values.Look(ref LauncherWasAlliedOrPlayer, "allied", false);
        }
    }

    public interface ICWTR_WeaponClassifier
    {
        void RebuildAll(CWTR_Settings settings, CompatLocks locks);
        WeaponClassificationRecord GetRecord(ThingDef weaponDef);
        IList<WeaponClassificationRecord> AllWeaponRecords { get; }
        bool TryGetNativeSpeed(ProjectileProperties props, out float nativeSpeed);
        float SlowestDetectedBulletSpeed { get; }
        int TotalClassifiedWeapons { get; }
        int FallbackCount { get; }
    }

    public interface ICWTR_PawnSnapshotCache
    {
        SnapshotPayload GetSnapshot(Pawn pawn);
        SnapshotPayload GetSnapshot(Pawn pawn, bool forceRefresh);
        void InvalidatePawn(Pawn pawn);
        void InvalidateAll();
        int GetRecentDodgeCount(Pawn pawn, int currentTick, out int lastDodgeTick);
        void RecordDodge(Pawn pawn, int currentTick);
        bool AccumulateAndTryFlushStrain(Pawn pawn, float strainDelta, int currentTick, out float flushedDelta);
        bool CheckAndReserveRecoilBudget(Pawn pawn, float requestedDelta, float maxPerSecond, int currentTick, out float grantedDelta);
        bool GetCachedBracedInCover(Pawn pawn, int currentTick);
        int GetLastDiveTick(Pawn pawn);
        void SetLastDiveTick(Pawn pawn, int tick);
    }

    public interface ICWTR_AutoStoreService
    {
        bool IsProtectedRangedWeapon(Thing weapon, Pawn wielder, CWTR_Settings settings);
        bool IsLowDurabilityLocked(Thing weapon);
        void SetLowDurabilityLock(Thing weapon, bool locked);
        void RefreshLowDurabilityLock(Thing weapon, CWTR_Settings settings);
        FiringMode GetActiveFiringMode(Thing weapon, Pawn wielder);
        IEnumerable<Gizmo> GetEquippedWeaponGizmos(Thing weapon, Pawn wielder);
        float ComputeWearPerShotForWeapon(Thing weapon, Pawn wielder, WeaponClassificationRecord rec, FiringMode mode, CWTR_Settings settings);
        void HandlePostShotWearAndAutoStore(Pawn shooter, Thing weapon, Verb_LaunchProjectile verb, bool shotSucceeded);
    }

    public interface ICWTR_FlightRegistry
    {
        void RegisterProjectile(Projectile proj, ProjectileInstanceData data);
        bool TryGetProjectileData(Projectile proj, out ProjectileInstanceData data);
        void UnregisterProjectile(Projectile proj);
        void ReconcileActiveCount();
    }

    public interface ICWTR_HarmonyController
    {
        void ApplyOrRefreshDynamicPatches(CompatLocks locks);
        List<string> GetDetectedPatchOwnersSummary();
    }

    public static class CWTR_ModContext
    {
        public static volatile CWTR_Settings Settings;
        public static volatile CompatLocks Locks = new CompatLocks();
        public static int SettingsGenerationId = 1;

        public static ICWTR_WeaponClassifier Classifier;
        public static ICWTR_PawnSnapshotCache Snapshots;
        public static ICWTR_AutoStoreService AutoStore;
        public static ICWTR_FlightRegistry FlightRegistry;
        public static ICWTR_HarmonyController HarmonyController;

        public static WeaponClassificationRecord GetRecord(ThingDef def)
        {
            if (Classifier == null || def == null) return null;
            return Classifier.GetRecord(def);
        }
    }
}
