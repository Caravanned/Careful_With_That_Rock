# Careful With That Rock — Wiki Home

Welcome to the **Careful With That Rock** (`CWTR`) wiki for **RimWorld 1.7**.

CWTR brings grounded biomechanical physics, velocity-aware dodging, explosive dive-dodges, and safe durability management to RimWorld's ranged combat while staying lightweight and compatible with heavily modded load orders.

## Pages
1. [Mechanics & Math](Mechanics-and-Math.md) — Scaling curves, Bow Tension model, Recoil Strain, Wear & Auto-Store, Velocity & 7-Gate Dodging.
2. [Compatibility & 11-Lock Arbitration](Compatibility-and-Arbitration.md) — How CWTR auto-yields to speed, dodge, deflection, and combat overhaul mods.
3. [Weapon Classifier & XML Overrides](Weapon-Classifier-and-Overrides.md) — Automatic classification rules, `Fallback` strict mode, and XML patch export.

## Profile Presets
You can switch between 5 curated presets from the top bar of **Mod Settings → Careful With That Rock** (or **Careful With That Suite (Rock & Stick)** when paired with CWTS). Switching presets preserves your manual weapon overrides.

| Preset | Wear Pacing | Pulled Muscle | Auto-Store Scope | Best For |
|---|---|---|---|---|
| **CWTR Balanced (Default)** | `0.50x` (`2.5` HP cap) | ON | Unique / Persona / Relic | Standard RimWorld 1.7 campaigns |
| **Prolonged Combat / Low Wear** | `0.20x` (`1.0` HP cap) | OFF | High Quality + Special | Massive late-game raids & long sieges |
| **Hardcore Realism** | `1.25x` (`5.0` HP cap) | ON (+ MaxEffort Strain) | Unique / Persona / Relic | Gritty survival & logistics management |
| **Super-Pawn Friendly** | `0.35x` (`1.5` HP cap) | ON | High Quality + Special | High-bionic / modded superhuman colonies (`8x` caps) |
| **Vanilla+ Minimal (No Wear)** | OFF (`0.00x`) | OFF | Pinned Only | Vanilla speeds + physical scaling & dodging only |

## Companion Suite: Careful With That Stick
When **Careful With That Stick** (`null.carefulwiththatstick`) is also active:
- Both mods automatically share a single settings window (**Careful With That Suite (Rock & Stick)**) with `[Rock (Ranged)]` and `[Stick (Melee)]` domain tabs.
- Shared muscle strain hediffs (`CWTR_MuscleStrain` / `CWTR_PulledMuscle`) and RimBody fatigue recovery are unified automatically.
- CWTS's Guarded Projectile Deflect, Unarmed Catch, and Forearm Glance run directly inside CWTR's `Projectile.Impact` prefix with zero duplicate Harmony patches.
