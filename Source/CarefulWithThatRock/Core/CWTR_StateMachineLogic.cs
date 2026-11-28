namespace CarefulWithThatRock.Core
{
    public struct AutoStoreDecision
    {
        public int HpAfterClamp;
        public bool ShouldTriggerProtection;
        public AutoStoreActionMode ResolvedAction;
        public bool ShouldShatter;
    }

    public sealed class ImpactGateInput
    {
        public bool IsDestroyedOrLanded;
        public bool TargetIsLivePawn;
        public bool IsSpecialProjExcluded;
        public bool IsBlockedByShield;
        public bool AlreadyDeflectedOrParried;
        public float EffectiveProjSpeed;
        public float UndodgeableSpeedCeiling;
        public bool DefenderIncapacitatedOrImmobile;
        public bool DefenderHasStasisHediff;
        public bool IsShambler;
        public bool AllowShamblersToDodge;
        public bool DodgeEnabled;
        public float ComputedDodgeChance;
        public float RandomRoll01;
        public bool IsExplosive;
    }

    public static class CWTR_StateMachineLogic
    {
        public static SpeedOwnerMode ResolveSpeedOwner(
            SpeedOwnerOverride userOverride,
            bool speedModuleEnabled,
            bool tier1ExternalFound,
            bool tier2HarmonyFound)
        {
            if (!speedModuleEnabled || userOverride == SpeedOwnerOverride.Vanilla1x)
            {
                return SpeedOwnerMode.Disabled;
            }
            if (userOverride == SpeedOwnerOverride.ForceNativeSpeed)
            {
                return SpeedOwnerMode.CWTR_NativeSpeed;
            }
            if (userOverride == SpeedOwnerOverride.ForceExternalPassthrough)
            {
                return SpeedOwnerMode.ExternalPassthrough_MuscleOnly;
            }
            if (tier1ExternalFound || tier2HarmonyFound)
            {
                return SpeedOwnerMode.ExternalPassthrough_MuscleOnly;
            }
            return SpeedOwnerMode.CWTR_NativeSpeed;
        }

        public static AutoStoreDecision EvaluateAutoStoreDecision(
            bool autoStoreEnabled,
            bool isProtected,
            int currentHp,
            int maxHp,
            int hpLoss,
            float thresholdPct,
            int minHpFloor,
            AutoStoreActionMode preferredMode,
            bool questLodgerCanUnequip,
            bool hasInventory,
            bool hasDeleteOnDropComp)
        {
            AutoStoreDecision decision = new AutoStoreDecision();
            if (hpLoss <= 0)
            {
                decision.HpAfterClamp = currentHp;
                decision.ShouldTriggerProtection = false;
                decision.ShouldShatter = false;
                return decision;
            }

            if (autoStoreEnabled && isProtected)
            {
                int afterClamp = CWTR_Math.ClampProtectedHpBeforeDeduction(currentHp, hpLoss);
                decision.HpAfterClamp = afterClamp;
                decision.ShouldShatter = false;

                int thresholdHp = CWTR_Math.ComputeEffectiveAutoStoreThreshold(maxHp, thresholdPct, minHpFloor);
                if (afterClamp <= thresholdHp || afterClamp <= 1)
                {
                    decision.ShouldTriggerProtection = true;
                    if (preferredMode == AutoStoreActionMode.DropAtFeet)
                    {
                        if (hasDeleteOnDropComp || !questLodgerCanUnequip)
                        {
                            decision.ResolvedAction = (hasInventory && questLodgerCanUnequip)
                                ? AutoStoreActionMode.StoreToInventory
                                : AutoStoreActionMode.KeepEquippedAt1HP;
                        }
                        else
                        {
                            decision.ResolvedAction = AutoStoreActionMode.DropAtFeet;
                        }
                    }
                    else if (preferredMode == AutoStoreActionMode.StoreToInventory)
                    {
                        decision.ResolvedAction = (hasInventory && questLodgerCanUnequip)
                            ? AutoStoreActionMode.StoreToInventory
                            : AutoStoreActionMode.KeepEquippedAt1HP;
                    }
                    else
                    {
                        decision.ResolvedAction = AutoStoreActionMode.KeepEquippedAt1HP;
                    }
                }
                else
                {
                    decision.ShouldTriggerProtection = false;
                    decision.ResolvedAction = AutoStoreActionMode.KeepEquippedAt1HP;
                }
                return decision;
            }

            int rawAfter = currentHp - hpLoss;
            decision.HpAfterClamp = rawAfter < 0 ? 0 : rawAfter;
            decision.ShouldTriggerProtection = false;
            decision.ShouldShatter = rawAfter <= 0;
            decision.ResolvedAction = AutoStoreActionMode.KeepEquippedAt1HP;
            return decision;
        }

        public static ImpactGateOutcome EvaluateImpactGates(ImpactGateInput input)
        {
            if (input == null)
            {
                return ImpactGateOutcome.VanillaImpact;
            }

            // Gate 1: Terminal / Non-Pawn Guard
            if (input.IsDestroyedOrLanded || !input.TargetIsLivePawn)
            {
                return ImpactGateOutcome.VanillaImpact;
            }

            // Gate 2: Special Projectile Exclusion (HitscanOrBeam / Expandable / Healing)
            if (input.IsSpecialProjExcluded)
            {
                return ImpactGateOutcome.VanillaImpact;
            }

            // Gate 3: Shield Priority Gate
            if (input.IsBlockedByShield)
            {
                return ImpactGateOutcome.AbsorbedByShield;
            }

            // Gate 4: External Deflection / Parry Gate (Priority.Low)
            if (input.AlreadyDeflectedOrParried)
            {
                return ImpactGateOutcome.DeflectedOrParried;
            }

            // Gate 5: Un-dodgeable Velocity Ceiling
            if (!input.DodgeEnabled || input.EffectiveProjSpeed > input.UndodgeableSpeedCeiling)
            {
                return ImpactGateOutcome.UnavoidableHit;
            }

            // Gate 6: Defender Eligibility (Incapacitation / Immobilization / Stasis / Shambler)
            if (input.DefenderIncapacitatedOrImmobile || input.DefenderHasStasisHediff || (input.IsShambler && !input.AllowShamblersToDodge))
            {
                return ImpactGateOutcome.UnavoidableHit;
            }

            // Gate 7: Computed Dodge Roll & Explosive Direct-Hit Separation
            if (input.ComputedDodgeChance > 0.0f && input.RandomRoll01 < input.ComputedDodgeChance)
            {
                return input.IsExplosive
                    ? ImpactGateOutcome.DodgedDirect_ExplosiveDetonates
                    : ImpactGateOutcome.DodgedClean;
            }

            return ImpactGateOutcome.HitProceeding;
        }
    }
}
