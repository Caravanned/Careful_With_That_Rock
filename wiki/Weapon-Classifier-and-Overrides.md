# Weapon Classifier & XML Overrides

CWTR classifies every equippable primary ranged weapon automatically at startup without requiring manual XML patches.

## 5-Step Classification Pipeline
1. **Strict Ignore Filter:** Excludes non-primary items, buildings, turret/artillery weapons, utility wands/staffs, Sling Framework payloads, and special non-damage/beam/ability verbs. (Intentionally avoids `IsRangedWeapon` checks so YeetBlades `BrawlerFriendly` hybrid weapons are classified accurately.)
2. **Physical Thrown Explosives:** Grenades, molotovs, acid flasks, firepots (excluding mechanical launchers/cannons).
3. **Mechanical:** Crossbows, arbalests, compound bows, ballistas, harpoons, pneumatic/dart guns, nerve spikers.
4. **Physical:** Bows (`LightBow` / `HeavyBow`), whips, slings, and kinetic thrown weapons (`Reusable` / `OneUse`).
5. **Firearm:** Black-powder firearms, light firearms (`< 4.0 kg`), and heavy firearms (`≥ 4.0 kg` or `HeavyWeapon` / `Warcasket` / `BS_GiantWeapon`).

## Confidence Tiers & Strict Mode
Every classified weapon receives a `ClassificationConfidence` badge in **Tab 4: Weapon Classifier**:
- **`Explicit`:** User manual override or authored `<li Class="CarefulWithThatRock.Core.CWTR_MuscleRangedExtension">`.
- **`Structural`:** Matched via hard XML signals (projectile class, explosion radius, `Arrow`/`Bullet` damageDef, `BrawlerFriendly`, firearm tags, velocity).
- **`Heuristic`:** Matched via weapon naming/keyword rules.
- **`Fallback`:** Ambiguous modded ranged weapon with no clear structural or keyword signals. Use the **`Fallback`** filter pill in Tab 4 to review them, or enable **`Ignore Fallback Modded Weapons (Strict Mode)`** to leave unknown modded weapons untouched (`Ignored`).

## Authoring Custom XML Patches
In **Tab 4: Weapon Classifier**, set any weapon's override dropdown and click **Export Overrides as XML Patch** to copy ready-to-use `PatchOperationAddModExtension` XML to your clipboard:

```xml
<Operation Class="PatchOperationAddModExtension">
  <xpath>Defs/ThingDef[defName="MyMod_CustomBow"]</xpath>
  <value>
    <li Class="CarefulWithThatRock.Core.CWTR_MuscleRangedExtension">
      <weaponClass>Physical_HeavyBow</weaponClass>
      <forceIgnore>false</forceIgnore>
    </li>
  </value>
</Operation>
```
