# Changelog

All notable changes to **Careful With That Rock** (`null.carefulwiththatrock`) are documented in this file.

## [0.2.0] - 2026-11-28

### Added
- **Unified Suite UI & Combat Bridge (Careful With That Stick Companion):**
  - Added reflection-based `CWTR_UnifiedUiBridge` so **Careful With That Stick** registers seamlessly as a `[Stick (Melee)]` domain tab inside a single *"Careful With That Suite (Rock & Stick)"* settings window with synchronized presets, rebuilds, and settings persistence.
  - Added `CWTR_CompanionCombatBridge` so CWTS's Guarded Projectile Deflect, Unarmed Catch, and Superhuman Forearm Glance run directly inside CWTR's `Projectile.Impact` prefix without duplicate Harmony patches.
- **Explosive Dive Dodge & Slow-Projectile Sidestep:**
  - Added ground-targeted explosive radial scan (`hitThing == null`) and direct-hit explosive dive dodges (`1`–`3` tiles scaled by `MoveSpeed`, `180`-tick cooldown, `30`-tick post-dive recovery stagger, clear-line path validation, and drafted cover/doorway protection).
  - Added optional 1-tile sidestep when dodging slow projectiles (`≤ 45 t/s`).
- **Bow Tension Model & Light Thrown Guardrail:**
  - Added configurable **Bow Scaling Model** (`MechanicalHandlingOnly` default vs. `LegacyMuscleBow`) and **Light Thrown Weapon Damage Guardrail** (`< 1.0 kg` mass cap).
- **Heavy Firearm Recoil Strain, Pulled Muscle & RimBody Bridge:**
  - Added rate-capped biological limb strain on heavy firearm recoil (`-35%` braced in cover, `+50%` moving, mechanical bionics immune), non-bleeding `CWTR_PulledMuscle` injury risk at `≥ 70%` strain, and `CWTR_RimBodyBridge` (`CompPhysique` fatigue sync + `InjuryHealingFactor`-scaled recovery).
- **Classifier Confidence & Strict Mode:**
  - Added `ClassificationConfidence` (`Explicit`, `Structural`, `Heuristic`, `Fallback`), Tab 4 `Fallback` filter pill, and `Ignore Fallback Modded Weapons (Strict Mode)` toggle.
- **Live Unique Weapon Mass & Dual-Wield Support:**
  - Added live `StatDefOf.Mass` reads for `CompUniqueWeapon` / `CompBladelinkWeapon` instances and open delegates for **Rules of Engagement** (`ArmouryTactics.DualWieldExtensions`).
- **External Deflection & Anime Combat Arbitration:**
  - Added automatic detection and `Auto-Yield` arbitration (Lock Row 11) for **Rebound (Continued)**, **Supreme Melee**, **Speculum - Melee Deflect**, **Dynamic Anime Combat**, and **Ink Combat**.
- **Prolonged Combat / Low Wear Preset & Focus-Safe Slider Inputs:**
  - Added the **Prolonged Combat / Low Wear** profile preset, preserved manual weapon overrides across preset switches, and added numeric text-entry fields alongside key wear sliders.

### Changed
- **Scaled-Back Default Wear Pacing:** Reduced default wear (`globalWearMultiplier = 0.50`, `maxRawWearPerShot = 2.5`, `baseWearBow = 0.25`, `baseWearWhip = 0.35`, `baseWearThrown = 0.40`, `baseWearMechanical = 0.15`) so weapons endure prolonged firefights without mid-raid shattering.

## [0.1.0] - 2026-11-24

### Added
- **Ranged Scaling & Projectile Mechanics:** Added RimWorld 1.7 ranged scaling, projectile velocity and dodge mechanics, weapon classification, and `StatPart` integrations.
- **UI & Telemetry:** Added Mod Settings UI, telemetry HUD, and English keyed translations.
