# Mechanics & Math

## 1. Biomechanical Weapon Scaling
CWTR evaluates a 20-tick lock-free `PawnCombatSnapshot` (`ConditionalWeakTable`) to scale ranged weapons by the wielder's live stats:
- **Manipulation:** Linear up to `manipSoftCap` (`2.0`), soft-capped (`0.25` slope) up to `manipHardCap` (`3.0`).
- **Melee Damage Factor:** Linear up to `3.0x`, soft-capped (`0.50` slope) up to `6.0x`.
- **BodySize:** `Pow(BodySize, 0.75)` for damage (`[0.5x, 2.0x]`) and `Pow(BodySize, 0.5)` for range (`[0.6x, 1.8x]`).

### Bow Scaling Models
- **`MechanicalHandlingOnly` (Default):** Bows are treated as tension-limited limbs — pawn strength/dexterity accelerates draw and recovery speed (`ScaleHandling`) and wears the bowstring, without inflating arrow damage to sniper-rifle levels.
- **`LegacyMuscleBow`:** Restores full muscle damage, AP, range, projectile speed, and Firing Modes (`Non-Lethal / Normal / Maximum Effort`) for bows.

### Light Thrown Weapon Guardrail
- Prevents ultra-light thrown weapons (`< 1.0 kg`, e.g., throwing knives, shurikens) from out-damaging heavy javelins or greatbows on super-pawns by capping their damage multiplier at `2.75x` (configurable). Heavy thrown weapons (`≥ 1.0 kg`) remain uncapped up to `dmgApClampMax`.
- Unique/Persona weapons (`CompUniqueWeapon` / `CompBladelinkWeapon`) read live `StatDefOf.Mass` rather than static `ThingDef.BaseMass`.

### Heavy Firearm Handling & Recoil Strain
- Firearms `≥ 4.0 kg` (or carrying VEF `HeavyWeapon`) scale warmup & cooldown handling by `Pow(B, 0.5) * Pow(M, 0.5) * Pow(D, 0.25)`, clamped `[0.55x, 1.40x]`. Mechanoids are exempt by default.
- Firing heavy firearms applies rate-capped (`0.12/s` default) biological limb strain (`CWTR_MuscleStrain`), reduced `-35%` when braced in adjacent cover and increased `+50%` while moving. Mechanical bionics are immune (`fleshyLimbRatio = 0`).
- At `≥ 70%` strain, biological manipulation limbs risk a non-bleeding `CWTR_PulledMuscle` injury (`4%` at 70% ramping to `20%` at 100%).

## 2. Prolonged-Combat Wear & Auto-Store
- Default wear is tuned for extended fights: `globalWearMultiplier = 0.50`, `maxRawWearPerShot = 2.5 HP`, `baseWearBow = 0.25`, `baseWearWhip = 0.35`, `baseWearThrown = 0.40`, `baseWearMechanical = 0.15`.
- Higher quality reduces wear (`Normal = 1.00x`, `Excellent = 0.70x`, `Masterwork = 0.55x`, `Legendary = 0.40x`).
- **Auto-Store Anti-Break:** Protected weapons (Unique/Persona/Relic/Biocoded, Masterwork+ if scoped, or manually pinned via gizmo) are pre-clamped to `≥ 1 HP` and automatically stowed to inventory (or locked equipped at 1 HP for quest lodgers / `DeleteOnDrop` weapons) once durability hits `15%` or `5 HP`.

## 3. Native Projectile Velocity & 7-Gate Dodging
- **Native Speed Presets (`CWTR_Balanced` default):** Thrown/Siege `1.00x`, Arrows/Bolts `1.15x`, Bullets `2.00x`, Energy/Lasers `2.50x`, hard-capped at `260 t/s`. Hitscan/Beam and Flame/Spray projectiles are always excluded (`1.00x`).
- **Option A Muscle Velocity:** Physical projectiles scale velocity with pawn strength & Shooting skill while anchoring below the slowest detected human firearm bullet (`min(85, 0.90 * SlowestBullet)`).
- **7-Gate Impact Arbitrator:** Checks (1) valid live target, (2) not excluded hitscan/flame, (3) Shield Belt resolves first, (4) external parry/deflect resolves first (`Priority.Low`), (5) projectile speed `≤ 180 t/s`, (6) defender awake/mobile/non-stasis, (7) dodge roll factoring MoveSpeed, Manipulation, Sight, BodySize, projectile speed, and burst fatigue (`0.75^n` over 60 ticks).

### Explosive Dive Dodge & Slow-Projectile Sidestep
- Ground-targeted explosives (`hitThing == null`, e.g. grenades, molotovs, rockets) scan pawns within blast proximity (`≤ 3.5` tiles) prior to detonation.
- On a successful dodge roll, pawns dive clear along a validated `O(3)` clear-line ray (`MoveSpeed < 5.5` → `1` tile, `5.5–8.0` → up to `2` tiles, `≥ 8.0` → up to `3` tiles), incurring a `180`-tick dive cooldown and `30`-tick post-dive recovery stagger.
- Drafted colonists holding cover or doorways are protected from auto-stepping out of position when `protectDraftedCoverFromAutoDive` is ON.
