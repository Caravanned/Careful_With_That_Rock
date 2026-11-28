using System;

namespace CarefulWithThatRock.Core
{
    public enum CWTR_WeaponClass
    {
        Ignored = 0,
        Firearm_Light = 1,
        Firearm_Heavy = 2,
        Mechanical_Standard = 3,
        Mechanical_Compound = 4,
        Physical_LightBow = 5,
        Physical_HeavyBow = 6,
        Physical_Sling = 7,
        Physical_Whip = 8,
        Physical_Thrown_Reusable = 9,
        Physical_Thrown_OneUse = 10,
        Physical_Thrown_Explosive = 11
    }

    [Flags]
    public enum WeaponEntitlementFlags
    {
        None = 0,
        ScaleDmgAP = 1 << 0,
        ScaleRange = 1 << 1,
        ScaleHandling = 1 << 2,
        ScaleProjSpeedCat = 1 << 3,
        ScaleProjSpeedMuscle = 1 << 4,
        FiringModes = 1 << 5,
        RawWear = 1 << 6,
        InjectComp = 1 << 7
    }

    [Flags]
    public enum WeaponTraitFlags
    {
        None = 0,
        HitscanOrBeam = 1 << 0,
        FlameOrSpray = 1 << 1,
        SpecialPayload = 1 << 2,
        BrawlerHybrid = 1 << 3,
        SuperHeavyOrWarcasket = 1 << 4,
        BlackPowder = 1 << 5,
        MultiVerb = 1 << 6,
        OneUse = 1 << 7,
        DeleteOnDrop = 1 << 8
    }

    public enum FiringMode
    {
        Normal = 0,
        NonLethal = 1,
        MaxEffort = 2
    }

    public enum AutoStoreScope
    {
        UniquePersonaRelics = 0,
        HighQualityAndSpecial = 1,
        AllWearEligible = 2,
        PinnedOnly = 3
    }

    public enum AutoStoreActionMode
    {
        StoreToInventory = 0,
        KeepEquippedAt1HP = 1,
        DropAtFeet = 2
    }

    public enum SpeedOwnerMode
    {
        CWTR_NativeSpeed = 0,
        ExternalPassthrough_MuscleOnly = 1,
        ExternalPassthrough_ReadOnly = 2,
        Disabled = 3
    }

    public enum SpeedOwnerOverride
    {
        Auto = 0,
        ForceNativeSpeed = 1,
        ForceExternalPassthrough = 2,
        Vanilla1x = 3
    }

    public enum NativeSpeedPreset
    {
        CWTR_Balanced = 0,
        CWTR_CinematicFast = 1,
        VanillaNative = 2,
        Custom = 3
    }

    public enum NativeSpeedCategory
    {
        Excluded = 0,
        ThrownOrSiege = 1,
        ArrowsOrBolts = 2,
        Bullets = 3,
        EnergyOrLasers = 4
    }

    public enum DodgeArbitrationMode
    {
        Full = 0,
        DiminishingWithPreShotEvasion = 1,
        YieldToExternal = 2
    }

    public enum ManipCooldownOwnerMode
    {
        CWTR_Full = 0,
        SuppressManipWeight = 1
    }

    public enum NonLethalBridgeMode
    {
        CoexistWithHoldBack = 0,
        SyncWithHoldBack = 1,
        YieldNonLethalToHoldBack = 2
    }

    public enum WeaponClassOverride
    {
        Auto = 0,
        Physical = 1,
        Physical_Thrown_Explosive = 2,
        Mechanical = 3,
        Firearm = 4,
        Ignored = 5
    }

    [Flags]
    public enum CWTR_DebugChannel
    {
        None = 0,
        Startup = 1 << 0,
        Classifier = 1 << 1,
        Velocity = 1 << 2,
        DodgeTrace = 1 << 3,
        WearAndStow = 1 << 4,
        StatCache = 1 << 5,
        SaveLoad = 1 << 6,
        CompatProbe = 1 << 7
    }

    public enum CWTR_ProfilePreset
    {
        Balanced = 0,
        HardcoreRealism = 1,
        SuperPawnFriendly = 2,
        VanillaPlusMinimal = 3,
        ProlongedCombatLowWear = 4
    }

    public enum ClassificationConfidence
    {
        Explicit = 0,
        Structural = 1,
        Heuristic = 2,
        Fallback = 3
    }

    public enum BowScalingModel
    {
        MechanicalHandlingOnly = 0,
        LegacyMuscleBow = 1
    }

    public enum ImpactGateOutcome
    {
        VanillaImpact = 0,
        AbsorbedByShield = 1,
        DeflectedOrParried = 2,
        UnavoidableHit = 3,
        DodgedClean = 4,
        DodgedDirect_ExplosiveDetonates = 5,
        HitProceeding = 6
    }
}
