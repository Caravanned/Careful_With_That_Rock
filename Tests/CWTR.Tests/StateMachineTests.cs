using CarefulWithThatRock.Core;

namespace CarefulWithThatRock.Tests
{
    internal static class StateMachineTests
    {
        private static ImpactGateInput MakeDefaultImpactInput()
        {
            return new ImpactGateInput
            {
                IsDestroyedOrLanded = false,
                TargetIsLivePawn = true,
                IsSpecialProjExcluded = false,
                IsBlockedByShield = false,
                AlreadyDeflectedOrParried = false,
                EffectiveProjSpeed = 50.0f,
                UndodgeableSpeedCeiling = 180.0f,
                DefenderIncapacitatedOrImmobile = false,
                DefenderHasStasisHediff = false,
                IsShambler = false,
                AllowShamblersToDodge = false,
                DodgeEnabled = true,
                ComputedDodgeChance = 0.25f,
                RandomRoll01 = 0.10f,
                IsExplosive = false
            };
        }

        public static void RunAll()
        {
            TestHarness.BeginSuite("StateMachineTests (T-SM-01 .. T-SM-14)");

            TestHarness.Run("T-SM-01", "SM-1 ResolveSpeedOwner Auto Tier-1 / Tier-2 detection", () =>
            {
                TestHarness.AssertEqual(
                    CWTR_StateMachineLogic.ResolveSpeedOwner(SpeedOwnerOverride.Auto, true, false, false),
                    SpeedOwnerMode.CWTR_NativeSpeed, "Clean env -> CWTR_NativeSpeed");

                TestHarness.AssertEqual(
                    CWTR_StateMachineLogic.ResolveSpeedOwner(SpeedOwnerOverride.Auto, true, true, false),
                    SpeedOwnerMode.ExternalPassthrough_MuscleOnly, "Tier-1 detected -> ExternalPassthrough");

                TestHarness.AssertEqual(
                    CWTR_StateMachineLogic.ResolveSpeedOwner(SpeedOwnerOverride.Auto, true, false, true),
                    SpeedOwnerMode.ExternalPassthrough_MuscleOnly, "Tier-2 Harmony detected -> ExternalPassthrough");

                TestHarness.AssertEqual(
                    CWTR_StateMachineLogic.ResolveSpeedOwner(SpeedOwnerOverride.Auto, true, true, true),
                    SpeedOwnerMode.ExternalPassthrough_MuscleOnly, "Tier-1 + Tier-2 -> ExternalPassthrough");
            });

            TestHarness.Run("T-SM-02", "SM-1 ResolveSpeedOwner manual overrides & disabled module", () =>
            {
                TestHarness.AssertEqual(
                    CWTR_StateMachineLogic.ResolveSpeedOwner(SpeedOwnerOverride.ForceNativeSpeed, true, true, true),
                    SpeedOwnerMode.CWTR_NativeSpeed, "ForceNativeSpeed overrides external mods");

                TestHarness.AssertEqual(
                    CWTR_StateMachineLogic.ResolveSpeedOwner(SpeedOwnerOverride.ForceExternalPassthrough, true, false, false),
                    SpeedOwnerMode.ExternalPassthrough_MuscleOnly, "ForceExternalPassthrough overrides clean env");

                TestHarness.AssertEqual(
                    CWTR_StateMachineLogic.ResolveSpeedOwner(SpeedOwnerOverride.Vanilla1x, true, false, false),
                    SpeedOwnerMode.Disabled, "Vanilla1x -> Disabled");

                TestHarness.AssertEqual(
                    CWTR_StateMachineLogic.ResolveSpeedOwner(SpeedOwnerOverride.ForceNativeSpeed, false, false, false),
                    SpeedOwnerMode.Disabled, "speedModuleEnabled=false -> Disabled");
            });

            TestHarness.Run("T-SM-03", "SM-4B Protected Persona/Unique 500 HP spike at 20 HP -> clamps 1 HP & StoreToInventory", () =>
            {
                AutoStoreDecision dec = CWTR_StateMachineLogic.EvaluateAutoStoreDecision(
                    autoStoreEnabled: true,
                    isProtected: true,
                    currentHp: 20,
                    maxHp: 100,
                    hpLoss: 500,
                    thresholdPct: 0.15f,
                    minHpFloor: 5,
                    preferredMode: AutoStoreActionMode.StoreToInventory,
                    questLodgerCanUnequip: true,
                    hasInventory: true,
                    hasDeleteOnDropComp: false);

                TestHarness.AssertEqual(dec.HpAfterClamp, 1, "Clamped at 1 HP");
                TestHarness.AssertFalse(dec.ShouldShatter, "Protected weapon must not shatter");
                TestHarness.AssertTrue(dec.ShouldTriggerProtection, "Auto-Store triggered");
                TestHarness.AssertEqual(dec.ResolvedAction, AutoStoreActionMode.StoreToInventory, "Stowed to inventory");
            });

            TestHarness.Run("T-SM-04", "SM-4B Protected weapon above vs exactly at threshold boundary", () =>
            {
                AutoStoreDecision above = CWTR_StateMachineLogic.EvaluateAutoStoreDecision(
                    true, true, 80, 100, 5, 0.15f, 5, AutoStoreActionMode.StoreToInventory, true, true, false);
                TestHarness.AssertEqual(above.HpAfterClamp, 75);
                TestHarness.AssertFalse(above.ShouldTriggerProtection, "75 > 15 -> stays equipped");
                TestHarness.AssertFalse(above.ShouldShatter);

                AutoStoreDecision atThreshold = CWTR_StateMachineLogic.EvaluateAutoStoreDecision(
                    true, true, 18, 100, 3, 0.15f, 5, AutoStoreActionMode.StoreToInventory, true, true, false);
                TestHarness.AssertEqual(atThreshold.HpAfterClamp, 15);
                TestHarness.AssertTrue(atThreshold.ShouldTriggerProtection, "15 <= 15 -> triggers Auto-Store");
                TestHarness.AssertEqual(atThreshold.ResolvedAction, AutoStoreActionMode.StoreToInventory);
            });

            TestHarness.Run("T-SM-05", "SM-4B Quest lodger (!questLodgerCanUnequip) & missing inventory -> KeepEquippedAt1HP", () =>
            {
                AutoStoreDecision questLodger = CWTR_StateMachineLogic.EvaluateAutoStoreDecision(
                    true, true, 10, 100, 50, 0.15f, 5, AutoStoreActionMode.StoreToInventory,
                    questLodgerCanUnequip: false, hasInventory: true, hasDeleteOnDropComp: false);

                TestHarness.AssertEqual(questLodger.HpAfterClamp, 1);
                TestHarness.AssertTrue(questLodger.ShouldTriggerProtection);
                TestHarness.AssertFalse(questLodger.ShouldShatter);
                TestHarness.AssertEqual(questLodger.ResolvedAction, AutoStoreActionMode.KeepEquippedAt1HP, "Quest lodger keeps equipped at 1 HP");

                AutoStoreDecision noInventory = CWTR_StateMachineLogic.EvaluateAutoStoreDecision(
                    true, true, 10, 100, 50, 0.15f, 5, AutoStoreActionMode.StoreToInventory,
                    questLodgerCanUnequip: true, hasInventory: false, hasDeleteOnDropComp: false);
                TestHarness.AssertEqual(noInventory.ResolvedAction, AutoStoreActionMode.KeepEquippedAt1HP, "No inventory -> KeepEquippedAt1HP");
            });

            TestHarness.Run("T-SM-06", "SM-4B Alpha Armoury CompDeleteOnDrop blocks DropAtFeet & falls back safely", () =>
            {
                AutoStoreDecision deleteOnDropWithInv = CWTR_StateMachineLogic.EvaluateAutoStoreDecision(
                    true, true, 12, 100, 5, 0.15f, 5, AutoStoreActionMode.DropAtFeet,
                    questLodgerCanUnequip: true, hasInventory: true, hasDeleteOnDropComp: true);

                TestHarness.AssertEqual(deleteOnDropWithInv.HpAfterClamp, 7);
                TestHarness.AssertTrue(deleteOnDropWithInv.ShouldTriggerProtection);
                TestHarness.AssertEqual(deleteOnDropWithInv.ResolvedAction, AutoStoreActionMode.StoreToInventory, "DeleteOnDrop redirects DropAtFeet -> StoreToInventory");

                AutoStoreDecision deleteOnDropNoInv = CWTR_StateMachineLogic.EvaluateAutoStoreDecision(
                    true, true, 12, 100, 50, 0.15f, 5, AutoStoreActionMode.DropAtFeet,
                    questLodgerCanUnequip: true, hasInventory: false, hasDeleteOnDropComp: true);
                TestHarness.AssertEqual(deleteOnDropNoInv.ResolvedAction, AutoStoreActionMode.KeepEquippedAt1HP, "DeleteOnDrop w/o inventory -> KeepEquippedAt1HP");

                AutoStoreDecision normalDrop = CWTR_StateMachineLogic.EvaluateAutoStoreDecision(
                    true, true, 12, 100, 5, 0.15f, 5, AutoStoreActionMode.DropAtFeet,
                    questLodgerCanUnequip: true, hasInventory: true, hasDeleteOnDropComp: false);
                TestHarness.AssertEqual(normalDrop.ResolvedAction, AutoStoreActionMode.DropAtFeet, "Normal weapon allows DropAtFeet");
            });

            TestHarness.Run("T-SM-07", "SM-4B Unprotected standard bow shatters at <= 0 HP & zero-loss no-op", () =>
            {
                AutoStoreDecision shatter = CWTR_StateMachineLogic.EvaluateAutoStoreDecision(
                    true, isProtected: false, currentHp: 3, maxHp: 100, hpLoss: 5,
                    0.15f, 5, AutoStoreActionMode.StoreToInventory, true, true, false);
                TestHarness.AssertEqual(shatter.HpAfterClamp, 0);
                TestHarness.AssertTrue(shatter.ShouldShatter, "Unprotected weapon shatters");
                TestHarness.AssertFalse(shatter.ShouldTriggerProtection);

                AutoStoreDecision partial = CWTR_StateMachineLogic.EvaluateAutoStoreDecision(
                    true, isProtected: false, currentHp: 10, maxHp: 100, hpLoss: 3,
                    0.15f, 5, AutoStoreActionMode.StoreToInventory, true, true, false);
                TestHarness.AssertEqual(partial.HpAfterClamp, 7);
                TestHarness.AssertFalse(partial.ShouldShatter);

                AutoStoreDecision autoStoreDisabled = CWTR_StateMachineLogic.EvaluateAutoStoreDecision(
                    autoStoreEnabled: false, isProtected: true, currentHp: 2, maxHp: 100, hpLoss: 5,
                    0.15f, 5, AutoStoreActionMode.StoreToInventory, true, true, false);
                TestHarness.AssertTrue(autoStoreDisabled.ShouldShatter, "AutoStore disabled allows shatter");

                AutoStoreDecision zeroLoss = CWTR_StateMachineLogic.EvaluateAutoStoreDecision(
                    true, true, 10, 100, 0, 0.15f, 5, AutoStoreActionMode.StoreToInventory, true, true, false);
                TestHarness.AssertEqual(zeroLoss.HpAfterClamp, 10);
                TestHarness.AssertFalse(zeroLoss.ShouldTriggerProtection);
                TestHarness.AssertFalse(zeroLoss.ShouldShatter);
            });

            TestHarness.Run("T-SM-08", "SM-6 Gate 1: Null / Destroyed / Landed / Non-Pawn -> VanillaImpact", () =>
            {
                TestHarness.AssertEqual(CWTR_StateMachineLogic.EvaluateImpactGates(null), ImpactGateOutcome.VanillaImpact);

                var destroyed = MakeDefaultImpactInput();
                destroyed.IsDestroyedOrLanded = true;
                TestHarness.AssertEqual(CWTR_StateMachineLogic.EvaluateImpactGates(destroyed), ImpactGateOutcome.VanillaImpact);

                var nonPawn = MakeDefaultImpactInput();
                nonPawn.TargetIsLivePawn = false;
                TestHarness.AssertEqual(CWTR_StateMachineLogic.EvaluateImpactGates(nonPawn), ImpactGateOutcome.VanillaImpact);
            });

            TestHarness.Run("T-SM-09", "SM-6 Gate 2: Special Projectile Exclusion (HitscanOrBeam/Expandable) -> VanillaImpact", () =>
            {
                var input = MakeDefaultImpactInput();
                input.IsSpecialProjExcluded = true;
                input.ComputedDodgeChance = 0.65f;
                input.RandomRoll01 = 0.0f;
                TestHarness.AssertEqual(CWTR_StateMachineLogic.EvaluateImpactGates(input), ImpactGateOutcome.VanillaImpact);
            });

            TestHarness.Run("T-SM-10", "SM-6 Gate 3: Shield Priority -> AbsorbedByShield before Parry & Dodge", () =>
            {
                var input = MakeDefaultImpactInput();
                input.IsBlockedByShield = true;
                input.AlreadyDeflectedOrParried = true;
                TestHarness.AssertEqual(CWTR_StateMachineLogic.EvaluateImpactGates(input), ImpactGateOutcome.AbsorbedByShield);
            });

            TestHarness.Run("T-SM-11", "SM-6 Gate 4: External Deflection / Parry -> DeflectedOrParried before Dodge", () =>
            {
                var input = MakeDefaultImpactInput();
                input.AlreadyDeflectedOrParried = true;
                TestHarness.AssertEqual(CWTR_StateMachineLogic.EvaluateImpactGates(input), ImpactGateOutcome.DeflectedOrParried);
            });

            TestHarness.Run("T-SM-12", "SM-6 Gate 5: Un-dodgeable velocity ceiling & disabled dodge -> UnavoidableHit", () =>
            {
                var tooFast = MakeDefaultImpactInput();
                tooFast.EffectiveProjSpeed = 180.5f;
                tooFast.UndodgeableSpeedCeiling = 180.0f;
                TestHarness.AssertEqual(CWTR_StateMachineLogic.EvaluateImpactGates(tooFast), ImpactGateOutcome.UnavoidableHit);

                var disabled = MakeDefaultImpactInput();
                disabled.DodgeEnabled = false;
                TestHarness.AssertEqual(CWTR_StateMachineLogic.EvaluateImpactGates(disabled), ImpactGateOutcome.UnavoidableHit);

                // Boundary: exactly at ceiling is still dodgeable
                var boundary = MakeDefaultImpactInput();
                boundary.EffectiveProjSpeed = 180.0f;
                boundary.UndodgeableSpeedCeiling = 180.0f;
                TestHarness.AssertEqual(CWTR_StateMachineLogic.EvaluateImpactGates(boundary), ImpactGateOutcome.DodgedClean);
            });

            TestHarness.Run("T-SM-13", "SM-6 Gate 6: Incapacitated / Stasis Hediff / Shambler -> UnavoidableHit", () =>
            {
                var incap = MakeDefaultImpactInput();
                incap.DefenderIncapacitatedOrImmobile = true;
                TestHarness.AssertEqual(CWTR_StateMachineLogic.EvaluateImpactGates(incap), ImpactGateOutcome.UnavoidableHit);

                var stasis = MakeDefaultImpactInput();
                stasis.DefenderHasStasisHediff = true;
                TestHarness.AssertEqual(CWTR_StateMachineLogic.EvaluateImpactGates(stasis), ImpactGateOutcome.UnavoidableHit);

                var shamblerBlocked = MakeDefaultImpactInput();
                shamblerBlocked.IsShambler = true;
                shamblerBlocked.AllowShamblersToDodge = false;
                TestHarness.AssertEqual(CWTR_StateMachineLogic.EvaluateImpactGates(shamblerBlocked), ImpactGateOutcome.UnavoidableHit);

                var shamblerAllowed = MakeDefaultImpactInput();
                shamblerAllowed.IsShambler = true;
                shamblerAllowed.AllowShamblersToDodge = true;
                TestHarness.AssertEqual(CWTR_StateMachineLogic.EvaluateImpactGates(shamblerAllowed), ImpactGateOutcome.DodgedClean);
            });

            TestHarness.Run("T-SM-14", "SM-6 Gate 7: DodgedClean vs DodgedDirect_ExplosiveDetonates vs HitProceeding", () =>
            {
                var cleanDodge = MakeDefaultImpactInput();
                cleanDodge.ComputedDodgeChance = 0.25f;
                cleanDodge.RandomRoll01 = 0.249f;
                cleanDodge.IsExplosive = false;
                TestHarness.AssertEqual(CWTR_StateMachineLogic.EvaluateImpactGates(cleanDodge), ImpactGateOutcome.DodgedClean);

                var explosiveDodge = MakeDefaultImpactInput();
                explosiveDodge.ComputedDodgeChance = 0.25f;
                explosiveDodge.RandomRoll01 = 0.249f;
                explosiveDodge.IsExplosive = true;
                TestHarness.AssertEqual(CWTR_StateMachineLogic.EvaluateImpactGates(explosiveDodge), ImpactGateOutcome.DodgedDirect_ExplosiveDetonates);

                var hitBoundary = MakeDefaultImpactInput();
                hitBoundary.ComputedDodgeChance = 0.25f;
                hitBoundary.RandomRoll01 = 0.25f;
                TestHarness.AssertEqual(CWTR_StateMachineLogic.EvaluateImpactGates(hitBoundary), ImpactGateOutcome.HitProceeding);

                var zeroChance = MakeDefaultImpactInput();
                zeroChance.ComputedDodgeChance = 0.0f;
                zeroChance.RandomRoll01 = 0.0f;
                TestHarness.AssertEqual(CWTR_StateMachineLogic.EvaluateImpactGates(zeroChance), ImpactGateOutcome.HitProceeding);
            });

            TestHarness.EndSuite();
        }
    }
}
