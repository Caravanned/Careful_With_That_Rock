# Credits, Clean-Room Compliance & Disclosures

## License
`Careful-With-That-Rock` is licensed under the **MIT License** (see `LICENSE`).

## Dependencies & Third-Party Attribution
- **Harmony (`brrainz.harmony`)** — Created by Andreas Pardeike (Brrainz), MIT License. Referenced at compile time with `<Private>false</Private>` and never redistributed in `1.7/Assemblies/`.

## Soft-Interop & Compatibility Arbitrators (Zero Copied Code/Assets)
All optional cross-mod compatibility (Careful With That Stick, Vanilla Expanded Framework, Vanilla Combat Overhaul, Hold Back, Overclock, WOWGAG Performance Patch, YeetBlades, Alpha Armoury, Gunplay, Faster Projectiles, Yayo's Combat 3, Vanilla Combat Reloaded, Configurable Dynamic Weapon Cooldown, Projectile Evasion, Misstall's Combat Tweaks, Nudist's Evasion, Friendly Fire Tweaks, Rules of Engagement, FullAuto, Simple Sidearms, Combat Extended, Sling Framework, Big and Small Framework, Rimbody, Rebound, Supreme Melee, Speculum Melee Deflect, Dynamic Anime Combat, Ink Combat) is implemented strictly in original clean-room C# via vanilla RimWorld APIs, `ModLister` checks, `DefDatabase` lookups, reflection delegates, and `Harmony.GetPatchInfo` introspection.

Zero third-party source code, XML definitions, or image/audio assets are copied or bundled.

## Asset & AI Disclosure
- **Bundled Media:** `0` third-party or custom binary textures/sounds are bundled; all UI icons, floating motes, and sounds use vanilla RimWorld assets (`TexButton`, `SoundDefOf`, `MoteMaker`).
- **AI Assistance:** AI-assisted tools were used during specification drafting, C# implementation, and testing under the author's direction, review, and verification.
