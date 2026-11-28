using System.Collections.Generic;
using Verse;

namespace CarefulWithThatRock.Core
{
    public class CWTR_MuscleRangedExtension : DefModExtension
    {
        public CWTR_WeaponClass weaponClass = CWTR_WeaponClass.Physical_LightBow;
        public bool forceIgnore = false;
        public bool overrideScaleDmgAP = true;
        public bool overrideScaleRange = true;
        public bool overrideScaleHandling = true;
        public bool overrideFiringModes = true;
        public bool overrideRawWear = true;

        public float manipulationWeight = -1.0f;
        public float meleeSkillWeight = -1.0f;
        public float meleeDamageWeight = -1.0f;
        public float bodySizeWeight = -1.0f;
        public float baseWearPerShot = -1.0f;
    }

    public class CWTR_ExternalSpeedCompatDef : Def
    {
        public List<string> externalSpeedPackageIds = new List<string>();
        public List<string> nonSpeedHarmonyOwnerAllowlist = new List<string>();
    }

    public class CompProperties_MuscleRanged : CompProperties
    {
        public CWTR_WeaponClass weaponClass;

        public CompProperties_MuscleRanged()
        {
            this.compClass = null;
        }
    }
}
