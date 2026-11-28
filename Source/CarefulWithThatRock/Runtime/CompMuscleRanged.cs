using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using CarefulWithThatRock.Core;

namespace CarefulWithThatRock.Runtime
{
    public class CompMuscleRanged : ThingComp
    {
        public FiringMode currentMode = FiringMode.Normal;
        public float wearAccumulator = 0.0f;
        public bool lockedLowDurability = false;
        public bool manualProtectPinned = false;

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref currentMode, "cwtr_currentMode", FiringMode.Normal);
            Scribe_Values.Look(ref wearAccumulator, "cwtr_wearAccumulator", 0.0f);
            Scribe_Values.Look(ref lockedLowDurability, "cwtr_lockedLowDurability", false);
            Scribe_Values.Look(ref manualProtectPinned, "cwtr_manualProtectPinned", false);
        }

        public override IEnumerable<StatDrawEntry> SpecialDisplayStats()
        {
            foreach (StatDrawEntry baseEntry in base.SpecialDisplayStats())
            {
                yield return baseEntry;
            }
            foreach (StatDrawEntry cwtrEntry in CWTR_WeaponInfoUtility.BuildSpecialDisplayStats(parent))
            {
                yield return cwtrEntry;
            }
        }

        public override string CompInspectStringExtra()
        {
            string baseStr = base.CompInspectStringExtra();
            string cwtrStr = CWTR_WeaponInfoUtility.BuildCompactInspectLine(parent);
            if (string.IsNullOrEmpty(cwtrStr))
            {
                return baseStr;
            }
            if (string.IsNullOrEmpty(baseStr))
            {
                return cwtrStr;
            }
            return baseStr + "\n" + cwtrStr;
        }

        public IEnumerable<Gizmo> GetEquippedGizmos(Pawn pawn)
        {
            if (parent == null || parent.def == null)
            {
                yield break;
            }
            if (pawn != null && pawn.Faction != Faction.OfPlayer && !pawn.IsColonistPlayerControlled)
            {
                yield break;
            }

            CompatLocks locks = CWTR_ModContext.Locks;
            if (locks != null && locks.CEStandby)
            {
                yield break;
            }

            CWTR_Settings settings = CWTR_ModContext.Settings;
            WeaponClassificationRecord rec = CWTR_ModContext.GetRecord(parent.def);
            if (settings == null || rec == null)
            {
                yield break;
            }

            if (settings.enableFiringModes && rec.HasEntitlement(WeaponEntitlementFlags.FiringModes))
            {
                bool yieldNonLethal = locks != null
                    && locks.HasHoldBack
                    && locks.NonLethalBridge == NonLethalBridgeMode.YieldNonLethalToHoldBack;

                FiringMode displayMode = CWTR_ModContext.AutoStore != null
                    ? CWTR_ModContext.AutoStore.GetActiveFiringMode(parent, pawn)
                    : currentMode;
                if (yieldNonLethal && displayMode == FiringMode.NonLethal)
                {
                    displayMode = FiringMode.Normal;
                }

                string modeLabel = CWTR_AutoStoreUtility.GetFiringModeLabel(displayMode);
                Command_Action modeCmd = new Command_Action();
                modeCmd.defaultLabel = CWTR_AutoStoreUtility.SafeTranslateArgs("CWTR_FiringModeGizmo", "Mode: {0}", modeLabel);
                modeCmd.defaultDesc = CWTR_AutoStoreUtility.SafeTranslate("CWTR_FiringModeGizmoDesc", "Cycle firing effort for physical ranged weapons (Non-Lethal / Normal / Maximum Effort).");
                modeCmd.icon = TexCommand.FireAtWill;

                CompMuscleRanged selfComp = this;
                Pawn ownerPawn = pawn;
                bool skipNonLethal = yieldNonLethal;
                modeCmd.action = delegate
                {
                    selfComp.CycleFiringMode(skipNonLethal, ownerPawn);
                };
                yield return modeCmd;
            }

            if (settings.autoStoreLowHpEnabled && rec.WeaponClass != CWTR_WeaponClass.Ignored && (rec.HasEntitlement(WeaponEntitlementFlags.RawWear) || rec.IsSpecialUniqueOrPersonaDef))
            {
                yield return CreatePinProtectToggle(this);
            }

            if (lockedLowDurability)
            {
                yield return CreateUnlockLowHpCommand(parent);
            }
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo g in base.CompGetGizmosExtra())
            {
                yield return g;
            }

            if (parent == null || parent.def == null || !parent.Spawned)
            {
                yield break;
            }

            CompatLocks locks = CWTR_ModContext.Locks;
            if (locks != null && locks.CEStandby)
            {
                yield break;
            }

            CWTR_Settings settings = CWTR_ModContext.Settings;
            WeaponClassificationRecord rec = CWTR_ModContext.GetRecord(parent.def);
            if (settings != null && settings.autoStoreLowHpEnabled && rec != null && rec.WeaponClass != CWTR_WeaponClass.Ignored && (rec.HasEntitlement(WeaponEntitlementFlags.RawWear) || rec.IsSpecialUniqueOrPersonaDef))
            {
                yield return CreatePinProtectToggle(this);
            }

            if (lockedLowDurability)
            {
                yield return CreateUnlockLowHpCommand(parent);
            }
        }

        private void CycleFiringMode(bool yieldNonLethalToHoldBack, Pawn pawn)
        {
            if (yieldNonLethalToHoldBack)
            {
                currentMode = currentMode == FiringMode.MaxEffort ? FiringMode.Normal : FiringMode.MaxEffort;
            }
            else
            {
                if (currentMode == FiringMode.Normal)
                {
                    currentMode = FiringMode.NonLethal;
                }
                else if (currentMode == FiringMode.NonLethal)
                {
                    currentMode = FiringMode.MaxEffort;
                }
                else
                {
                    currentMode = FiringMode.Normal;
                }
            }

            if (pawn != null && CWTR_ModContext.Snapshots != null)
            {
                CWTR_ModContext.Snapshots.InvalidatePawn(pawn);
            }
            else if (parent != null)
            {
                Pawn resolved = CWTR_WeaponStatHelper.TryResolveEquippedWielder(parent);
                if (resolved != null && CWTR_ModContext.Snapshots != null)
                {
                    CWTR_ModContext.Snapshots.InvalidatePawn(resolved);
                }
            }
            CWTR_InfoCardRefreshUtility.RequestRefresh();
        }

        private static Command_Toggle CreatePinProtectToggle(CompMuscleRanged comp)
        {
            Command_Toggle pinToggle = new Command_Toggle();
            pinToggle.defaultLabel = CWTR_AutoStoreUtility.SafeTranslate("CWTR_PinProtectGizmo", "Protect Weapon");
            pinToggle.defaultDesc = CWTR_AutoStoreUtility.SafeTranslate("CWTR_PinProtectGizmoDesc", "Pin this weapon for low-durability Auto-Store / 1-HP protection so raw wear cannot shatter it.");
            pinToggle.icon = TexCommand.ForbidOff;
            pinToggle.isActive = delegate
            {
                return comp.manualProtectPinned;
            };
            pinToggle.toggleAction = delegate
            {
                comp.manualProtectPinned = !comp.manualProtectPinned;
                CWTR_InfoCardRefreshUtility.RequestRefresh();
            };
            return pinToggle;
        }

        private static Command_Action CreateUnlockLowHpCommand(Thing weapon)
        {
            Command_Action unlockCmd = new Command_Action();
            unlockCmd.defaultLabel = CWTR_AutoStoreUtility.SafeTranslate("CWTR_UnlockLowHpGizmo", "Unlock Low-HP Lock");
            unlockCmd.defaultDesc = CWTR_AutoStoreUtility.SafeTranslate("CWTR_UnlockLowHpGizmoDesc", "Clear the low-durability re-equip lock on this weapon so pawns may equip it again.");
            unlockCmd.icon = TexCommand.CannotShoot;
            unlockCmd.action = delegate
            {
                if (CWTR_ModContext.AutoStore != null)
                {
                    CWTR_ModContext.AutoStore.SetLowDurabilityLock(weapon, false);
                }
                CWTR_InfoCardRefreshUtility.RequestRefresh();
            };
            return unlockCmd;
        }
    }
}
