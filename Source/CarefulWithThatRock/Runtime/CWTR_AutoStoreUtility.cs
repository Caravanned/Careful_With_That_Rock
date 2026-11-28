using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using RimWorld;
using Verse;
using CarefulWithThatRock.Core;

namespace CarefulWithThatRock.Runtime
{
    public sealed class CWTR_AutoStoreUtility : ICWTR_AutoStoreService
    {
        private sealed class LockState
        {
            public readonly object SyncRoot = new object();
            public bool LockedLowDurability;
            public bool ManualProtectPinned;
        }

        private readonly ConditionalWeakTable<Thing, LockState> _fallbackStates = new ConditionalWeakTable<Thing, LockState>();

        public CWTR_AutoStoreUtility()
        {
        }

        public bool IsProtectedRangedWeapon(Thing weapon, Pawn wielder, CWTR_Settings settings)
        {
            if (weapon == null || weapon.def == null || !weapon.def.useHitPoints)
            {
                return false;
            }

            CWTR_Settings s = settings ?? CWTR_ModContext.Settings;
            if (s == null || !s.autoStoreLowHpEnabled)
            {
                return false;
            }

            if (wielder != null && s.autoStorePlayerFactionOnly)
            {
                if (!IsWielderFactionEligible(wielder, s.includePlayerAlliesGuests))
                {
                    return false;
                }
            }

            bool isPinned = IsWeaponPinned(weapon);
            if (isPinned)
            {
                return true;
            }

            if (s.autoStoreScope == AutoStoreScope.PinnedOnly)
            {
                return false;
            }

            bool isSpecial = HasSpecialUniquePersonaRelicOrBiocoded(weapon);
            if (isSpecial)
            {
                return true;
            }

            if (s.autoStoreScope == AutoStoreScope.UniquePersonaRelics)
            {
                return false;
            }

            if (s.autoStoreScope == AutoStoreScope.HighQualityAndSpecial)
            {
                QualityCategory qc;
                if (weapon.TryGetQuality(out qc) && qc >= QualityCategory.Masterwork)
                {
                    return true;
                }
                return false;
            }

            if (s.autoStoreScope == AutoStoreScope.AllWearEligible)
            {
                WeaponClassificationRecord rec = CWTR_ModContext.GetRecord(weapon.def);
                if (rec == null || rec.WeaponClass == CWTR_WeaponClass.Ignored)
                {
                    return false;
                }
                return rec.HasEntitlement(WeaponEntitlementFlags.RawWear) || rec.IsSpecialUniqueOrPersonaDef;
            }

            return false;
        }

        public bool IsLowDurabilityLocked(Thing weapon)
        {
            if (weapon == null || weapon.Destroyed || weapon.def == null || !weapon.def.useHitPoints)
            {
                return false;
            }

            CWTR_Settings s = CWTR_ModContext.Settings;
            if (s == null || !s.autoStoreLowHpEnabled)
            {
                return false;
            }

            RefreshLowDurabilityLock(weapon, s);

            CompMuscleRanged comp = TryGetCompMuscle(weapon);
            if (comp != null && comp.lockedLowDurability)
            {
                return true;
            }

            LockState state;
            if (_fallbackStates.TryGetValue(weapon, out state))
            {
                lock (state.SyncRoot)
                {
                    return state.LockedLowDurability;
                }
            }

            return false;
        }

        public void SetLowDurabilityLock(Thing weapon, bool locked)
        {
            if (weapon == null)
            {
                return;
            }

            bool changed = false;
            CompMuscleRanged comp = TryGetCompMuscle(weapon);
            if (comp != null)
            {
                if (comp.lockedLowDurability != locked)
                {
                    comp.lockedLowDurability = locked;
                    changed = true;
                }
            }
            else
            {
                LockState state = _fallbackStates.GetOrCreateValue(weapon);
                lock (state.SyncRoot)
                {
                    if (state.LockedLowDurability != locked)
                    {
                        state.LockedLowDurability = locked;
                        changed = true;
                    }
                }
            }

            if (changed)
            {
                CWTR_InfoCardRefreshUtility.RequestRefresh();
            }
        }

        public void RefreshLowDurabilityLock(Thing weapon, CWTR_Settings settings)
        {
            if (weapon == null || weapon.def == null)
            {
                return;
            }

            CWTR_Settings s = settings ?? CWTR_ModContext.Settings;
            if (s == null || !s.autoStoreLowHpEnabled || !weapon.def.useHitPoints)
            {
                SetLowDurabilityLock(weapon, false);
                return;
            }

            bool currentlyLocked = false;
            CompMuscleRanged comp = TryGetCompMuscle(weapon);
            if (comp != null)
            {
                currentlyLocked = comp.lockedLowDurability;
            }
            else
            {
                LockState state;
                if (_fallbackStates.TryGetValue(weapon, out state))
                {
                    lock (state.SyncRoot)
                    {
                        currentlyLocked = state.LockedLowDurability;
                    }
                }
            }

            if (!currentlyLocked)
            {
                return;
            }

            int maxHp = Math.Max(1, weapon.MaxHitPoints);
            int thresholdHp = CWTR_Math.ComputeEffectiveAutoStoreThreshold(maxHp, s.autoStoreThresholdPct, s.autoStoreMinHpFloor);
            int unlockHp = Math.Max(thresholdHp, CWTR_Math.ComputeHysteresisUnlockHp(maxHp, s.autoStoreThresholdPct, s.autoStoreHysteresisPct));
            if (weapon.HitPoints > unlockHp)
            {
                SetLowDurabilityLock(weapon, false);
            }
        }

        public FiringMode GetActiveFiringMode(Thing weapon, Pawn wielder)
        {
            CWTR_Settings s = CWTR_ModContext.Settings;
            if (s == null || !s.enableFiringModes || weapon == null || weapon.def == null)
            {
                return FiringMode.Normal;
            }

            WeaponClassificationRecord rec = CWTR_ModContext.GetRecord(weapon.def);
            if (rec == null || !rec.HasEntitlement(WeaponEntitlementFlags.FiringModes))
            {
                return FiringMode.Normal;
            }

            CompMuscleRanged comp = TryGetCompMuscle(weapon);
            FiringMode mode = comp != null ? comp.currentMode : FiringMode.Normal;

            CompatLocks locks = CWTR_ModContext.Locks;
            if (locks != null && locks.HasHoldBack)
            {
                if (locks.NonLethalBridge == NonLethalBridgeMode.YieldNonLethalToHoldBack)
                {
                    if (mode == FiringMode.NonLethal)
                    {
                        return FiringMode.Normal;
                    }
                }
                else if ((locks.NonLethalBridge == NonLethalBridgeMode.SyncWithHoldBack || s.syncNonLethalWithHoldBack) && wielder != null)
                {
                    bool holdBackActive = IsHoldBackActiveCached(wielder);
                    if (holdBackActive && mode == FiringMode.Normal)
                    {
                        return FiringMode.NonLethal;
                    }
                }
            }

            return mode;
        }

        public IEnumerable<Gizmo> GetEquippedWeaponGizmos(Thing weapon, Pawn wielder)
        {
            if (weapon == null || weapon.def == null || wielder == null)
            {
                yield break;
            }

            if (wielder.Faction != Faction.OfPlayer && !wielder.IsColonistPlayerControlled)
            {
                yield break;
            }

            CompatLocks locks = CWTR_ModContext.Locks;
            if (locks != null && locks.CEStandby)
            {
                yield break;
            }

            CompMuscleRanged comp = TryGetCompMuscle(weapon);
            if (comp != null)
            {
                foreach (Gizmo g in comp.GetEquippedGizmos(wielder))
                {
                    yield return g;
                }
                yield break;
            }

            CWTR_Settings s = CWTR_ModContext.Settings;
            WeaponClassificationRecord rec = CWTR_ModContext.GetRecord(weapon.def);
            bool eligibleFallbackPin = s != null
                && s.autoStoreLowHpEnabled
                && rec != null
                && rec.WeaponClass != CWTR_WeaponClass.Ignored
                && (rec.YieldWearToVEF || rec.IsSpecialUniqueOrPersonaDef || HasSpecialUniquePersonaRelicOrBiocoded(weapon));

            if (eligibleFallbackPin)
            {
                Thing capturedWeapon = weapon;
                CWTR_AutoStoreUtility self = this;
                Command_Toggle pinToggle = new Command_Toggle();
                pinToggle.defaultLabel = SafeTranslate("CWTR_PinProtectGizmo", "Protect Weapon");
                pinToggle.defaultDesc = SafeTranslate("CWTR_PinProtectGizmoDesc", "Pin this weapon for low-durability Auto-Store / 1-HP protection so raw wear cannot shatter it.");
                pinToggle.icon = TexCommand.ForbidOff;
                pinToggle.isActive = delegate
                {
                    return self.IsWeaponPinned(capturedWeapon);
                };
                pinToggle.toggleAction = delegate
                {
                    self.SetWeaponPinned(capturedWeapon, !self.IsWeaponPinned(capturedWeapon));
                };
                yield return pinToggle;
            }

            if (IsLowDurabilityLocked(weapon))
            {
                Thing capturedUnlock = weapon;
                CWTR_AutoStoreUtility selfUnlock = this;
                Command_Action unlockCmd = new Command_Action();
                unlockCmd.defaultLabel = SafeTranslate("CWTR_UnlockLowHpGizmo", "Unlock Low-HP Lock");
                unlockCmd.defaultDesc = SafeTranslate("CWTR_UnlockLowHpGizmoDesc", "Clear the low-durability re-equip lock on this weapon so pawns may equip it again.");
                unlockCmd.icon = TexCommand.CannotShoot;
                unlockCmd.action = delegate
                {
                    selfUnlock.SetLowDurabilityLock(capturedUnlock, false);
                };
                yield return unlockCmd;
            }
        }

        public float ComputeWearPerShotForWeapon(
            Thing weapon,
            Pawn wielder,
            WeaponClassificationRecord rec,
            FiringMode mode,
            CWTR_Settings settings)
        {
            CWTR_Settings s = settings ?? CWTR_ModContext.Settings;
            if (weapon == null || weapon.def == null || wielder == null || rec == null || s == null)
            {
                return 0.0f;
            }
            if (!s.enableWeaponWear || s.globalWearMultiplier <= 0.0f || !weapon.def.useHitPoints)
            {
                return 0.0f;
            }
            if (!rec.HasEntitlement(WeaponEntitlementFlags.RawWear) || rec.YieldWearToVEF || rec.BaseWear <= 0.0f)
            {
                return 0.0f;
            }

            ICWTR_PawnSnapshotCache snapshots = CWTR_ModContext.Snapshots;
            if (snapshots == null)
            {
                return 0.0f;
            }

            SnapshotPayload snap = snapshots.GetSnapshot(wielder);
            if (snap == null || !snap.IsScalingEligiblePawn)
            {
                return 0.0f;
            }

            float dTmp;
            float apTmp;
            float rTmp;
            float spdTmp;
            float projTmp;
            float modeWearMult;
            CWTR_Math.GetModeMultipliers(mode, out dTmp, out apTmp, out rTmp, out spdTmp, out projTmp, out modeWearMult);

            float qualityWearMult = 1.0f;
            QualityCategory qc;
            if (weapon.TryGetQuality(out qc))
            {
                qualityWearMult = CWTR_Math.GetQualityWearFactor((int)qc);
            }

            bool isMech = rec.WeaponClass == CWTR_WeaponClass.Mechanical_Standard
                || rec.WeaponClass == CWTR_WeaponClass.Mechanical_Compound;
            float effectiveGlobalMult = isMech
                ? (s.globalWearMultiplier * Math.Max(0.0f, s.mechanicalWearScalar))
                : s.globalWearMultiplier;

            return CWTR_Math.ComputeRawWearPerShot(
                rec.BaseWear,
                snap.RawMeleeDamage,
                snap.RawBodySize,
                snap.RawMeleeSkill,
                snap.RawManip,
                modeWearMult,
                qualityWearMult,
                effectiveGlobalMult,
                s.maxRawWearPerShot);
        }

        public void HandlePostShotWearAndAutoStore(Pawn shooter, Thing weapon, Verb_LaunchProjectile verb, bool shotSucceeded)
        {
            if (!shotSucceeded || shooter == null || weapon == null || weapon.def == null || weapon.Destroyed)
            {
                return;
            }

            CompatLocks locks = CWTR_ModContext.Locks;
            if (locks != null && locks.CEStandby)
            {
                return;
            }

            CWTR_Settings s = CWTR_ModContext.Settings;
            if (s == null)
            {
                return;
            }

            WeaponClassificationRecord rec = CWTR_ModContext.GetRecord(weapon.def);
            if (rec == null || rec.WeaponClass == CWTR_WeaponClass.Ignored)
            {
                return;
            }

            FiringMode activeMode = GetActiveFiringMode(weapon, shooter);
            int currentTick = Find.TickManager != null ? Find.TickManager.TicksGame : 0;

            if (shooter.health != null && !shooter.Dead && shooter.RaceProps != null && shooter.RaceProps.Humanlike)
            {
                SnapshotPayload snap = CWTR_ModContext.Snapshots != null ? CWTR_ModContext.Snapshots.GetSnapshot(shooter) : null;
                if (snap != null && snap.FleshyManipulationLimbRatio > 0.001f)
                {
                    if (s.enableRealismExertionHediff
                        && activeMode == FiringMode.MaxEffort
                        && rec.HasEntitlement(WeaponEntitlementFlags.FiringModes))
                    {
                        CWTR_MuscleStrainUtility.ApplyBatchedStrainAndMaybePullMuscle(
                            shooter,
                            0.04f * snap.FleshyManipulationLimbRatio,
                            currentTick,
                            s,
                            snap);
                    }

                    if (s.enableHeavyRecoilStrain && rec.WeaponClass == CWTR_WeaponClass.Firearm_Heavy)
                    {
                        float rawMass = rec.IsSpecialUniqueOrPersonaDef
                            ? CWTR_StatPartHelper.SafeGetWeaponMass(weapon)
                            : rec.BaseMass;
                        float effMass = (rec.HasVefHeavyExt && rec.VefIsHeavy) ? Math.Max(rawMass, 7.0f) : rawMass;
                        int burstCount = 1;
                        if (verb != null)
                        {
                            try
                            {
                                burstCount = verb.BurstShotCount;
                            }
                            catch
                            {
                                burstCount = verb.verbProps != null ? verb.verbProps.burstShotCount : 1;
                            }
                        }
                        bool braced = CWTR_ModContext.Snapshots != null && CWTR_ModContext.Snapshots.GetCachedBracedInCover(shooter, currentTick);
                        bool isMoving = shooter.pather != null && shooter.pather.MovingNow;
                        float rawRecoil = CWTR_Math.ComputeHeavyRecoilStrainPerShot(
                            effMass,
                            s.heavyFirearmMinMassKg,
                            s.heavyFirearmFullScaleMassKg,
                            snap.RawBodySize,
                            snap.RawManip,
                            snap.RawMeleeDamage,
                            burstCount,
                            braced,
                            isMoving,
                            snap.FleshyManipulationLimbRatio,
                            s.recoilStrainMultiplier);
                        float grantedRecoil;
                        if (rawRecoil > 0.0001f
                            && CWTR_ModContext.Snapshots != null
                            && CWTR_ModContext.Snapshots.CheckAndReserveRecoilBudget(shooter, rawRecoil, s.maxRecoilStrainPerSecond, currentTick, out grantedRecoil))
                        {
                            CWTR_MuscleStrainUtility.ApplyBatchedStrainAndMaybePullMuscle(
                                shooter,
                                grantedRecoil,
                                currentTick,
                                s,
                                snap);
                        }
                    }
                }
            }

            if (!weapon.def.useHitPoints)
            {
                return;
            }

            // VEF HeavyWeapon / Makeshift weapons yield HP deduction to VEF,
            // while still checking protected Unique/Persona/Relic Auto-Store threshold!
            if (rec.YieldWearToVEF)
            {
                if (s.autoStoreLowHpEnabled
                    && s.protectVEFHeavyUniqueFirearms
                    && IsProtectedRangedWeapon(weapon, shooter, s))
                {
                    int maxHpVef = Math.Max(1, weapon.MaxHitPoints);
                    int thresholdVef = CWTR_Math.ComputeEffectiveAutoStoreThreshold(maxHpVef, s.autoStoreThresholdPct, s.autoStoreMinHpFloor);
                    if (weapon.HitPoints <= thresholdVef)
                    {
                        bool questCanUnequipVef = EquipmentUtility.QuestLodgerCanUnequip(weapon, shooter);
                        bool hasInvVef = shooter.inventory != null && shooter.inventory.innerContainer != null;
                        bool hasDelDropVef = CWTR_CompatEnvironment.HasDeleteOnDropCompDef(weapon.def);
                        AutoStoreActionMode resolvedVef = ResolveActionMode(s.autoStoreActionMode, questCanUnequipVef, hasInvVef, hasDelDropVef);
                        ExecuteProtectionAction(shooter, weapon, resolvedVef, hasInvVef, questCanUnequipVef, hasDelDropVef, s);
                    }
                }
                return;
            }

            float wearPerShot = ComputeWearPerShotForWeapon(weapon, shooter, rec, activeMode, s);
            if (wearPerShot <= 0.0f)
            {
                return;
            }

            int hpLoss = 0;
            CompMuscleRanged comp = TryGetCompMuscle(weapon);
            if (comp != null)
            {
                comp.wearAccumulator += wearPerShot;
                if (comp.wearAccumulator >= 1.0f)
                {
                    hpLoss = (int)Math.Floor(comp.wearAccumulator);
                    comp.wearAccumulator -= hpLoss;
                }
            }
            else
            {
                hpLoss = (int)Math.Floor(wearPerShot);
            }

            if (hpLoss <= 0)
            {
                return;
            }

            int prevHp = weapon.HitPoints;
            int maxHp = Math.Max(1, weapon.MaxHitPoints);
            bool isProtected = IsProtectedRangedWeapon(weapon, shooter, s);
            bool questCanUnequip = EquipmentUtility.QuestLodgerCanUnequip(weapon, shooter);
            bool hasInventory = shooter.inventory != null && shooter.inventory.innerContainer != null;
            bool hasDeleteOnDrop = CWTR_CompatEnvironment.HasDeleteOnDropCompDef(weapon.def);

            AutoStoreDecision decision = CWTR_StateMachineLogic.EvaluateAutoStoreDecision(
                s.autoStoreLowHpEnabled,
                isProtected,
                prevHp,
                maxHp,
                hpLoss,
                s.autoStoreThresholdPct,
                s.autoStoreMinHpFloor,
                s.autoStoreActionMode,
                questCanUnequip,
                hasInventory,
                hasDeleteOnDrop);

            if (CWTR_Debug.Enabled(CWTR_DebugChannel.WearAndStow))
            {
                CWTR_Debug.Log(
                    CWTR_DebugChannel.WearAndStow,
                    string.Format(
                        "Weapon={0}({1}/{2}) Wear={3:F2} Loss={4} PreClamp={5} Protected={6} Trigger={7} Action={8} Shatter={9}",
                        weapon.def.defName,
                        prevHp,
                        maxHp,
                        wearPerShot,
                        hpLoss,
                        decision.HpAfterClamp,
                        isProtected,
                        decision.ShouldTriggerProtection,
                        decision.ResolvedAction,
                        decision.ShouldShatter));
            }

            if (decision.ShouldTriggerProtection)
            {
                weapon.HitPoints = Math.Max(1, decision.HpAfterClamp);
                ExecuteProtectionAction(shooter, weapon, decision.ResolvedAction, hasInventory, questCanUnequip, hasDeleteOnDrop, s);
                return;
            }

            if (decision.ShouldShatter)
            {
                if (shooter.Faction == Faction.OfPlayer)
                {
                    string snappedMsg = SafeTranslateArgs(
                        "CWTR_WeaponSnappedMsg",
                        "{0}'s {1} snapped from physical strain!",
                        shooter.LabelShortCap,
                        weapon.LabelShort);
                    Messages.Message(snappedMsg, new LookTargets(shooter), MessageTypeDefOf.NegativeEvent, false);
                }
                if (!weapon.Destroyed)
                {
                    weapon.Destroy(DestroyMode.Vanish);
                }
                if (CWTR_ModContext.Snapshots != null)
                {
                    CWTR_ModContext.Snapshots.InvalidatePawn(shooter);
                }
                return;
            }

            weapon.HitPoints = Math.Max(1, decision.HpAfterClamp);

            if (s.autoStoreCautionMessage && !isProtected && shooter.Faction == Faction.OfPlayer)
            {
                int warnHp = (int)Math.Ceiling(maxHp * CWTR_Math.Clamp(s.lowDurabilityWarningThresholdPct, 0.01f, 0.90f));
                if (prevHp > warnHp && weapon.HitPoints <= warnHp)
                {
                    int hpPct = (int)Math.Round(100.0 * weapon.HitPoints / maxHp);
                    string warnMsg = string.Format(
                        "{0}'s {1} is wearing thin ({2}% HP remaining).",
                        shooter.LabelShortCap,
                        weapon.LabelShort,
                        hpPct);
                    Messages.Message(warnMsg, new LookTargets(shooter), MessageTypeDefOf.CautionInput, false);
                }
            }
        }

        private void ExecuteProtectionAction(
            Pawn shooter,
            Thing weapon,
            AutoStoreActionMode resolvedAction,
            bool hasInventory,
            bool questCanUnequip,
            bool hasDeleteOnDrop,
            CWTR_Settings settings)
        {
            SetLowDurabilityLock(weapon, true);

            if (shooter.stances != null)
            {
                shooter.stances.CancelBusyStanceSoft();
            }

            ThingWithComps twc = weapon as ThingWithComps;
            bool stowedOrDropped = false;

            if (resolvedAction == AutoStoreActionMode.StoreToInventory)
            {
                if (twc != null && shooter.equipment != null && hasInventory && questCanUnequip)
                {
                    stowedOrDropped = shooter.equipment.TryTransferEquipmentToContainer(twc, shooter.inventory.innerContainer);
                }
            }
            else if (resolvedAction == AutoStoreActionMode.DropAtFeet)
            {
                if (!hasDeleteOnDrop && twc != null && shooter.equipment != null && shooter.Spawned && shooter.Map != null && questCanUnequip)
                {
                    ThingWithComps dropped;
                    stowedOrDropped = shooter.equipment.TryDropEquipment(twc, out dropped, shooter.Position, true);
                    if (stowedOrDropped && dropped != null)
                    {
                        SetLowDurabilityLock(dropped, true);
                    }
                }
                if (!stowedOrDropped && twc != null && shooter.equipment != null && hasInventory && questCanUnequip)
                {
                    stowedOrDropped = shooter.equipment.TryTransferEquipmentToContainer(twc, shooter.inventory.innerContainer);
                }
            }

            if (settings.autoStoreCautionMessage && shooter.Faction == Faction.OfPlayer)
            {
                int maxHp = Math.Max(1, weapon.MaxHitPoints);
                int hpPct = (int)Math.Round(100.0 * weapon.HitPoints / maxHp);
                string msg = stowedOrDropped
                    ? SafeTranslateArgs("CWTR_WeaponStowedMsg", "{0} stowed {1} ({2}% HP) to prevent it from breaking.", shooter.LabelShortCap, weapon.LabelShort, hpPct)
                    : string.Format("{0} halted firing {1} ({2}% HP) to prevent it from breaking.", shooter.LabelShortCap, weapon.LabelShort, hpPct);
                Messages.Message(msg, new LookTargets(shooter), MessageTypeDefOf.CautionInput, false);
            }

            if (CWTR_ModContext.Snapshots != null)
            {
                CWTR_ModContext.Snapshots.InvalidatePawn(shooter);
            }
        }

        private static AutoStoreActionMode ResolveActionMode(
            AutoStoreActionMode preferred,
            bool questLodgerCanUnequip,
            bool hasInventory,
            bool hasDeleteOnDrop)
        {
            if (preferred == AutoStoreActionMode.DropAtFeet)
            {
                if (hasDeleteOnDrop || !questLodgerCanUnequip)
                {
                    return (hasInventory && questLodgerCanUnequip)
                        ? AutoStoreActionMode.StoreToInventory
                        : AutoStoreActionMode.KeepEquippedAt1HP;
                }
                return AutoStoreActionMode.DropAtFeet;
            }
            if (preferred == AutoStoreActionMode.StoreToInventory)
            {
                return (hasInventory && questLodgerCanUnequip)
                    ? AutoStoreActionMode.StoreToInventory
                    : AutoStoreActionMode.KeepEquippedAt1HP;
            }
            return AutoStoreActionMode.KeepEquippedAt1HP;
        }

        private static bool IsWielderFactionEligible(Pawn wielder, bool includeAlliesGuests)
        {
            Faction playerFaction = Faction.OfPlayerSilentFail;
            if (playerFaction == null)
            {
                return true;
            }
            if (wielder.Faction == playerFaction)
            {
                return true;
            }
            if (!includeAlliesGuests)
            {
                return false;
            }
            if (wielder.HostFaction == playerFaction)
            {
                return true;
            }
            if (wielder.Faction != null && wielder.Faction.RelationKindWith(playerFaction) == FactionRelationKind.Ally)
            {
                return true;
            }
            return false;
        }

        private bool IsWeaponPinned(Thing weapon)
        {
            CompMuscleRanged comp = TryGetCompMuscle(weapon);
            if (comp != null && comp.manualProtectPinned)
            {
                return true;
            }
            LockState state;
            if (_fallbackStates.TryGetValue(weapon, out state))
            {
                lock (state.SyncRoot)
                {
                    return state.ManualProtectPinned;
                }
            }
            return false;
        }

        private void SetWeaponPinned(Thing weapon, bool pinned)
        {
            if (weapon == null)
            {
                return;
            }
            bool changed = false;
            CompMuscleRanged comp = TryGetCompMuscle(weapon);
            if (comp != null)
            {
                if (comp.manualProtectPinned != pinned)
                {
                    comp.manualProtectPinned = pinned;
                    changed = true;
                }
            }
            else
            {
                LockState state = _fallbackStates.GetOrCreateValue(weapon);
                lock (state.SyncRoot)
                {
                    if (state.ManualProtectPinned != pinned)
                    {
                        state.ManualProtectPinned = pinned;
                        changed = true;
                    }
                }
            }

            if (changed)
            {
                CWTR_InfoCardRefreshUtility.RequestRefresh();
            }
        }

        private static bool HasSpecialUniquePersonaRelicOrBiocoded(Thing weapon)
        {
            if (weapon.StyleSourcePrecept is Precept_Relic)
            {
                return true;
            }

            ThingWithComps twc = weapon as ThingWithComps;
            if (twc == null)
            {
                return false;
            }

            if (twc.GetComp<CompUniqueWeapon>() != null)
            {
                return true;
            }
            if (twc.GetComp<CompBladelinkWeapon>() != null)
            {
                return true;
            }

            CompBiocodable bio = twc.GetComp<CompBiocodable>();
            if (bio != null && bio.Biocoded)
            {
                return true;
            }

            return false;
        }

        private static bool IsHoldBackActiveCached(Pawn wielder)
        {
            if (wielder == null)
            {
                return false;
            }
            if (CWTR_ModContext.Snapshots != null)
            {
                SnapshotPayload snap = CWTR_ModContext.Snapshots.GetSnapshot(wielder);
                if (snap != null)
                {
                    return snap.HoldBackNonLethalActive;
                }
            }
            return CWTR_CompatEnvironment.IsHoldBackActive(wielder);
        }

        private static CompMuscleRanged TryGetCompMuscle(Thing weapon)
        {
            ThingWithComps twc = weapon as ThingWithComps;
            if (twc == null)
            {
                return null;
            }
            return twc.GetComp<CompMuscleRanged>();
        }

        internal static string GetFiringModeLabel(FiringMode mode)
        {
            if (mode == FiringMode.NonLethal)
            {
                return SafeTranslate("CWTR_ModeNonLethal", "Non-Lethal");
            }
            if (mode == FiringMode.MaxEffort)
            {
                return SafeTranslate("CWTR_ModeMaxEffort", "Maximum Effort");
            }
            return SafeTranslate("CWTR_ModeNormal", "Normal");
        }

        internal static string SafeTranslate(string key, string fallback)
        {
            try
            {
                if (!string.IsNullOrEmpty(key) && LanguageDatabase.activeLanguage != null && Translator.CanTranslate(key))
                {
                    return key.Translate();
                }
            }
            catch
            {
            }
            return fallback;
        }

        internal static string SafeTranslateArgs(string key, string fallbackFormat, params object[] args)
        {
            try
            {
                if (!string.IsNullOrEmpty(key) && LanguageDatabase.activeLanguage != null && Translator.CanTranslate(key))
                {
                    NamedArgument[] namedArgs = new NamedArgument[args.Length];
                    for (int i = 0; i < args.Length; i++)
                    {
                        namedArgs[i] = new NamedArgument(args[i], string.Empty);
                    }
                    return TranslatorFormattedStringExtensions.Translate(key, namedArgs);
                }
            }
            catch
            {
            }
            return string.Format(fallbackFormat, args);
        }
    }
}
