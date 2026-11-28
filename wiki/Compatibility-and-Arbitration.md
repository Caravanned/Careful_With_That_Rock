# Compatibility & 11-Lock Arbitration

CWTR automatically inspects your active mod list (Tier-1 `ModLister`) and live Harmony patches (Tier-2 `Harmony.GetPatchInfo`) to prevent double-stacking or patch collisions. Inspect live lock status anytime in **Tab 5: Compat & Diagnostics**.

| # | Arbitrator Lock | Detected Mods | Automatic Behavior |
|---|---|---|---|
| 1 | **SpeedOwner** | Gunplay, Faster Projectiles, Yayo's Combat 3, VCR, or any Harmony patch on `SpeedTilesPerTick` / `StartingTicksToImpact` | Yields native speed multipliers (`ExternalPassthrough_MuscleOnly`) while keeping Option A muscle velocity intact. |
| 2 | **DodgeArbitration** | VEF, VCO, Nudist's Evasion, Projectile Evasion, Misstall's Combat Tweaks, VCR | Applies diminishing scaling (`1 - PreShotEvasion`, floor `0.25x`) so dodge chances never stack to 100%. |
| 3 | **ManipCooldownOwner** | Configurable Dynamic Weapon Cooldown | Suppresses CWTR's Manipulation cooldown weight (`SuppressManipWeight`) to avoid double-scaling. |
| 4 | **WearOwner** | VEF `HeavyWeapon` / `MakeshiftProperties` | Yields per-shot HP deduction to VEF while retaining CWTR's Unique/Relic Auto-Store threshold protection. |
| 5 | **NonLethalBridge** | Hold Back (`drati.HoldBack`) | Configurable: `CoexistWithHoldBack` (default), `SyncWithHoldBack`, or `YieldNonLethalToHoldBack`. |
| 6 | **FriendlyFireOwner** | Friendly Fire Tweaks | Yields CWTR's friendly-fire dodge bonus automatically. |
| 7 | **ParallelSafeMode** | Overclock, WOWGAG Performance Patch, Combat Extended | Lock-free `ConditionalWeakTable` snapshots; enters `CE_Standby` automatically when Combat Extended is active (unless CE Bridge is manually enabled). |
| 8 | **PerfPatchUiBridge** | WOWGAG GUI Performance Patch | Invalidates cached inspect pane / gizmo frames on mode/lock toggles. |
| 9 | **RimBodyBridge** | Rimbody (`Maux36.Rimbody`) | Feeds batched recoil/exertion fatigue into `CompPhysique` and scales `RestorePartFatigue` by `Pow(InjuryHealingFactor, 0.75)`. |
| 10 | **CombatIntegrations** | FullAuto, Rules of Engagement, VCO | Rate-capped recoil strain for FullAuto; open delegates for RoE `DualWieldExtensions` off-hand weapons. |
| 11 | **ExternalDeflect** | Rebound, Supreme Melee, Speculum Melee Deflect, Dynamic Anime Combat, Ink Combat | Yields auto-dive/sidestep to DAC/Ink Combat and halves CWTR's pre-`PreApplyDamage` dodge chance (`0.50x`) when Speculum/DAC/Ink Combat is active so their deflection animations still trigger cleanly. |
