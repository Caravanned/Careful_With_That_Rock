# Careful With That Rock (`null.carefulwiththatrock`)

A RimWorld **1.7** biomechanical ranged-combat framework unifying physical/handling weapon scaling, firing modes, anti-break low-durability Auto-Store protection, native projectile velocity tiers, 7-gate projectile dodging with explosive dive-dodges, and an 11-lock cross-mod compatibility arbitrator.

Works **100% standalone**, and automatically merges into a single **"Careful With That Suite (Rock & Stick)"** settings menu when paired with its melee companion, **Careful With That Stick** (`null.carefulwiththatstick`).

## Key Features
- **Biomechanical Ranged Scaling:** Scales physical thrown weapons, slings, whips, bows (`MechanicalHandlingOnly` tension model or `LegacyMuscleBow`), mechanical crossbows/compound bows, and mass-gated heavy firearms (`≥ 4 kg`) by Manipulation, Melee, BodySize, and Mass.
- **Prolonged-Combat Weapon Wear & Auto-Store:** Gentle raw-stat durability wear with pre-clamp `≥ 1 HP` Auto-Store / Lock protection so Unique, Persona, Relic, Masterwork/Legendary, or manually pinned weapons never shatter mid-fight.
- **Heavy Recoil Strain & RimBody Bridge:** Biological limbs accumulate rate-capped muscle strain when firing heavy weapons (`-35%` braced in cover, `+50%` moving; mechanical bionics immune), with optional `Rimbody` fatigue & healing-speed sync.
- **Native Projectile Velocity & 7-Gate Dodge:** Category-tiered projectile speeds (`CWTR_Balanced` / `CWTR_CinematicFast` / `VanillaNative` / `Custom`), automatic yield to external speed mods, 7-gate impact dodging, and `MoveSpeed`-scaled `1`–`3` tile **Explosive Dive Dodges**.
- **Confidence-Tracked Weapon Classifier:** Zero-config 5-step classifier with `Explicit / Structural / Heuristic / Fallback` confidence pills, strict-mode ignore for ambiguous modded weapons, per-weapon overrides, and 1-click XML patch export.
- **11-Lock Compatibility Arbitrator:** Automatic soft-interop with VEF, VCO, Hold Back, Rimbody, Rules of Engagement, FullAuto, Overclock, WOWGAG Performance Patch, Gunplay / Yayo's Combat / Faster Projectiles, Rebound / Speculum / DAC / Ink Combat, and Combat Extended (`CE_Standby`).

## Requirements
- **RimWorld:** `1.7`
- **Hard Dependency:** [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077) (`brrainz.harmony`)

## Documentation (Wiki)
- [Home & Quick Start](wiki/Home.md)
- [Mechanics & Math](wiki/Mechanics-and-Math.md)
- [Compatibility & 11-Lock Arbitration](wiki/Compatibility-and-Arbitration.md)
- [Weapon Classifier & XML Overrides](wiki/Weapon-Classifier-and-Overrides.md)
- [Changelog](CHANGELOG.md) | [Credits & Disclosures](CREDITS.md) | [License (MIT)](LICENSE)

## Building & Testing
```powershell
powershell -ExecutionPolicy Bypass -File ".\Source\verify_package.ps1"
```
Verifies dual builds (`.NET 10 SDK` + `csc.exe` C# 5 fallback), runs the offline `CWTR.Tests` suite (`61/61` tests), checks `1.7/Assemblies/` DLL hygiene, and validates all XML & `CWTR_` prefix rules.
