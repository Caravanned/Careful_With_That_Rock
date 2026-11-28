using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using CarefulWithThatRock.Core;
using CarefulWithThatRock.Diagnostics;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace CarefulWithThatRock.UI
{
    internal enum ClassifierTabFilter
    {
        All = 0,
        Physical = 1,
        Physical_Thrown_Explosive = 2,
        Mechanical = 3,
        Firearm_Heavy = 4,
        Firearm_Light = 5,
        Ignored = 6,
        OverriddenOnly = 7,
        FallbackUncertain = 8
    }

    internal sealed class SliderTextState
    {
        public float LastSyncedValue;
        public string Buffer;
    }

    internal struct SampleWeaponSpec
    {
        public string Name;
        public CWTR_WeaponClass WeaponClass;
        public NativeSpeedCategory SpeedCat;
        public float BaseDmg;
        public float BaseAP;
        public float BaseRange;
        public float BaseWarmup;
        public float BaseProjSpeed;
        public float MassKg;
        public float BaseWear;
        public float WM;
        public float WS;
        public float WD;
        public float WB;
        public bool IsSpecialExplosiveBow;
    }

    internal struct SamplePawnSpec
    {
        public string Name;
        public float Manip;
        public int MeleeSkill;
        public int ShootSkill;
        public float MeleeDmg;
        public float BodySize;
        public float MoveSpeed;
        public float Sight;
    }

    /// <summary>
    /// Virtualized 5-Tab Mod Settings window matching RimWorld 1.7 IMGUI standards.
    /// </summary>
    public static class CWTR_SettingsWindowUI
    {
        private const float RowHeight = 28f;

        private static int activeTabIndex;
        private static readonly float[] tabContentHeights = new float[] { 780f, 680f, 940f, 500f, 760f };
        private static readonly Vector2[] tabScrollPositions = new Vector2[5];
        private static readonly Dictionary<string, SliderTextState> sliderBuffers = new Dictionary<string, SliderTextState>();

        // Tab 1 state
        private static bool showClampsFoldout;
        private static int previewWeaponIndex;
        private static int previewPawnIndex;
        private static FiringMode previewMode = FiringMode.Normal;

        // Tab 4 virtualized weapon browser state
        private static string weaponSearchQuery = string.Empty;
        private static string selectedModFilter;
        private static ClassifierTabFilter classFilter = ClassifierTabFilter.All;
        private static bool filterBrawlerHybrid;
        private static bool filterHitscanOrBeam;
        private static bool filterMultiVerb;
        private static bool filterVefHeavy;
        private static bool filterOneUse;
        private static bool filterUniqueRelic;
        private static Vector2 weaponScrollPos = Vector2.zero;

        private static int cachedRecordsGen = -1;
        private static List<WeaponClassificationRecord> cachedSortedRecords;
        private static List<string> cachedModNames;

        private static readonly SampleWeaponSpec[] SampleWeapons = new SampleWeaponSpec[]
        {
            new SampleWeaponSpec
            {
                Name = "Greatbow", WeaponClass = CWTR_WeaponClass.Physical_HeavyBow,
                SpeedCat = NativeSpeedCategory.ArrowsOrBolts, BaseDmg = 17f, BaseAP = 0.15f,
                BaseRange = 30f, BaseWarmup = 1.5f, BaseProjSpeed = 49f, MassKg = 1.8f, BaseWear = 0.50f,
                WM = 0.30f, WS = 0.20f, WD = 0.90f, WB = 0.80f, IsSpecialExplosiveBow = false
            },
            new SampleWeaponSpec
            {
                Name = "Short Bow", WeaponClass = CWTR_WeaponClass.Physical_LightBow,
                SpeedCat = NativeSpeedCategory.ArrowsOrBolts, BaseDmg = 11f, BaseAP = 0.12f,
                BaseRange = 23f, BaseWarmup = 1.2f, BaseProjSpeed = 44f, MassKg = 1.0f, BaseWear = 0.50f,
                WM = 0.70f, WS = 0.60f, WD = 0.55f, WB = 0.25f, IsSpecialExplosiveBow = false
            },
            new SampleWeaponSpec
            {
                Name = "Pilum", WeaponClass = CWTR_WeaponClass.Physical_Thrown_Reusable,
                SpeedCat = NativeSpeedCategory.ThrownOrSiege, BaseDmg = 20f, BaseAP = 0.20f,
                BaseRange = 16f, BaseWarmup = 1.0f, BaseProjSpeed = 26f, MassKg = 1.5f, BaseWear = 1.00f,
                WM = 0.35f, WS = 0.45f, WD = 0.85f, WB = 0.75f, IsSpecialExplosiveBow = false
            },
            new SampleWeaponSpec
            {
                Name = "Frag Grenade", WeaponClass = CWTR_WeaponClass.Physical_Thrown_Explosive,
                SpeedCat = NativeSpeedCategory.ThrownOrSiege, BaseDmg = 50f, BaseAP = 0.25f,
                BaseRange = 12.9f, BaseWarmup = 1.5f, BaseProjSpeed = 12f, MassKg = 0.5f, BaseWear = 0.00f,
                WM = 0.40f, WS = 0.40f, WD = 0.70f, WB = 0.75f, IsSpecialExplosiveBow = false
            },
            new SampleWeaponSpec
            {
                Name = "Crossbow", WeaponClass = CWTR_WeaponClass.Mechanical_Standard,
                SpeedCat = NativeSpeedCategory.ArrowsOrBolts, BaseDmg = 18f, BaseAP = 0.25f,
                BaseRange = 28f, BaseWarmup = 1.4f, BaseProjSpeed = 55f, MassKg = 3.2f, BaseWear = 0.25f,
                WM = 0.40f, WS = 0.00f, WD = 0.35f, WB = 0.25f, IsSpecialExplosiveBow = false
            },
            new SampleWeaponSpec
            {
                Name = "Minigun", WeaponClass = CWTR_WeaponClass.Firearm_Heavy,
                SpeedCat = NativeSpeedCategory.Bullets, BaseDmg = 10f, BaseAP = 0.15f,
                BaseRange = 31f, BaseWarmup = 2.5f, BaseProjSpeed = 70f, MassKg = 10.0f, BaseWear = 0.00f,
                WM = 0f, WS = 0f, WD = 0f, WB = 0f, IsSpecialExplosiveBow = false
            }
        };

        private static readonly SamplePawnSpec[] SamplePawns = new SamplePawnSpec[]
        {
            new SamplePawnSpec
            {
                Name = "Standard Human", Manip = 1.0f, MeleeSkill = 6, ShootSkill = 6,
                MeleeDmg = 1.0f, BodySize = 1.0f, MoveSpeed = 4.6f, Sight = 1.0f
            },
            new SamplePawnSpec
            {
                Name = "Master Archer", Manip = 1.2f, MeleeSkill = 14, ShootSkill = 20,
                MeleeDmg = 1.0f, BodySize = 1.0f, MoveSpeed = 4.8f, Sight = 1.0f
            },
            new SamplePawnSpec
            {
                Name = "Bionic Giant", Manip = 1.5f, MeleeSkill = 16, ShootSkill = 14,
                MeleeDmg = 2.0f, BodySize = 2.0f, MoveSpeed = 5.8f, Sight = 1.25f
            },
            new SamplePawnSpec
            {
                Name = "Injured Pawn", Manip = 0.6f, MeleeSkill = 4, ShootSkill = 4,
                MeleeDmg = 0.7f, BodySize = 0.85f, MoveSpeed = 3.0f, Sight = 0.50f
            }
        };

        public static void NotifyCacheRebuilt()
        {
            cachedRecordsGen = -1;
            sliderBuffers.Clear();
        }

        /// <summary>
        /// Draws the complete 5-tab settings window inside RimWorld's Dialog_ModSettings canvas.
        /// </summary>
        public static void DrawSettingsWindow(Rect inRect, CWTR_Settings settings)
        {
            if (settings == null)
            {
                return;
            }

            float curY = inRect.y;

            // 1. Top Status Box (76f height)
            Rect topBoxRect = new Rect(inRect.x, curY, inRect.width, 76f);
            Widgets.DrawBoxSolid(topBoxRect, new Color(0.15f, 0.15f, 0.15f, 0.65f));
            Widgets.DrawBox(topBoxRect);
            DrawTopStatusBar(topBoxRect.ContractedBy(8f), settings);

            curY += topBoxRect.height + 38f;
            Rect tabContentRect = new Rect(inRect.x, curY, inRect.width, inRect.height - (curY - inRect.y));

            if (CWTR_UnifiedUiBridge.IsCompanionRegistered && CWTR_UnifiedUiBridge.ActiveDomainIndex == 1)
            {
                CWTR_UnifiedUiBridge.DrawCompanionBody(tabContentRect);
                return;
            }

            // 2. 5-Tab Drawer
            List<TabRecord> tabs = new List<TabRecord>(5);
            tabs.Add(new TabRecord(SafeTranslate("CWTR_Tab_General", "General & Scaling"), delegate() { activeTabIndex = 0; }, activeTabIndex == 0));
            tabs.Add(new TabRecord(SafeTranslate("CWTR_Tab_Wear", "Wear & Auto-Store"), delegate() { activeTabIndex = 1; }, activeTabIndex == 1));
            tabs.Add(new TabRecord(SafeTranslate("CWTR_Tab_Speed", "Speed & Dodging"), delegate() { activeTabIndex = 2; }, activeTabIndex == 2));
            tabs.Add(new TabRecord(SafeTranslate("CWTR_Tab_Classifier", "Weapon Classifier"), delegate() { activeTabIndex = 3; }, activeTabIndex == 3));
            tabs.Add(new TabRecord(SafeTranslate("CWTR_Tab_Compat", "Compat & Diagnostics"), delegate() { activeTabIndex = 4; }, activeTabIndex == 4));

            Widgets.DrawMenuSection(tabContentRect);
            TabDrawer.DrawTabs(tabContentRect, tabs);

            Rect contentInner = tabContentRect.ContractedBy(10f);
            switch (activeTabIndex)
            {
                case 0:
                    DrawTabGeneralAndScaling(contentInner, settings);
                    break;
                case 1:
                    DrawTabWearAndAutoStore(contentInner, settings);
                    break;
                case 2:
                    DrawTabSpeedAndDodging(contentInner, settings);
                    break;
                case 3:
                    DrawTabWeaponClassifier(contentInner, settings);
                    break;
                case 4:
                    DrawTabCompatAndDiagnostics(contentInner, settings);
                    break;
            }
        }

        private static void DrawTopStatusBar(Rect rect, CWTR_Settings settings)
        {
            CompatLocks locks = CWTR_ModContext.Locks ?? new CompatLocks();
            ICWTR_WeaponClassifier classifier = CWTR_ModContext.Classifier;

            // Row 1: Status Badge + Live Counters
            Rect row1 = new Rect(rect.x, rect.y, rect.width, 26f);

            bool anyPending = CWTR_Mod.PendingRebuild || CWTR_UnifiedUiBridge.HasCompanionPendingRebuild();
            string badgeText;
            Color badgeColor;
            if (anyPending)
            {
                badgeText = "REBUILD PENDING";
                badgeColor = new Color(0.75f, 0.58f, 0.12f, 0.85f);
            }
            else if (locks.CEStandby)
            {
                badgeText = "CE STANDBY (Vanilla Hooks Off)";
                badgeColor = new Color(0.78f, 0.45f, 0.10f, 0.85f);
            }
            else if (locks.SpeedOwner == SpeedOwnerMode.CWTR_NativeSpeed)
            {
                badgeText = "ACTIVE (CWTR_NativeSpeed)";
                badgeColor = new Color(0.16f, 0.52f, 0.24f, 0.85f);
            }
            else if (locks.SpeedOwner == SpeedOwnerMode.ExternalPassthrough_MuscleOnly)
            {
                badgeText = "ACTIVE (External Speed Passthrough)";
                badgeColor = new Color(0.14f, 0.48f, 0.62f, 0.85f);
            }
            else
            {
                badgeText = "ACTIVE (" + locks.SpeedOwner.ToString() + ")";
                badgeColor = new Color(0.32f, 0.36f, 0.42f, 0.85f);
            }

            bool hasStick = CWTR_UnifiedUiBridge.IsCompanionRegistered;
            float badgeW = hasStick ? 200f : 280f;
            Rect badgeRect = new Rect(row1.x, row1.y, badgeW, 24f);
            Widgets.DrawBoxSolid(badgeRect, badgeColor);
            Widgets.DrawBox(badgeRect);
            Text.Anchor = TextAnchor.MiddleCenter;
            Text.Font = GameFont.Tiny;
            Widgets.Label(badgeRect, badgeText);
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;

            float countersStartX = badgeRect.xMax + 10f;
            if (hasStick)
            {
                Rect rockBtn = new Rect(badgeRect.xMax + 8f, row1.y, 122f, 24f);
                Rect stickBtn = new Rect(rockBtn.xMax + 4f, row1.y, 122f, 24f);
                Color prevC = GUI.color;
                GUI.color = CWTR_UnifiedUiBridge.ActiveDomainIndex == 0 ? new Color(0.65f, 0.92f, 1.0f) : Color.white;
                if (Widgets.ButtonText(rockBtn, "Rock (Ranged)"))
                {
                    CWTR_UnifiedUiBridge.ActiveDomainIndex = 0;
                    SoundDefOf.Click.PlayOneShotOnCamera();
                }
                GUI.color = CWTR_UnifiedUiBridge.ActiveDomainIndex == 1 ? new Color(0.65f, 0.92f, 1.0f) : Color.white;
                if (Widgets.ButtonText(stickBtn, CWTR_UnifiedUiBridge.CompanionLabel))
                {
                    CWTR_UnifiedUiBridge.ActiveDomainIndex = 1;
                    SoundDefOf.Click.PlayOneShotOnCamera();
                }
                GUI.color = prevC;
                countersStartX = stickBtn.xMax + 8f;
            }

            int classifiedCount = classifier != null ? classifier.TotalClassifiedWeapons : 0;
            int overrideCount = settings.userWeaponOverrides != null ? settings.userWeaponOverrides.Count : 0;
            int activeLockCount = CountActiveCompatLocks(locks);

            Rect countersRect = new Rect(countersStartX, row1.y, Math.Max(40f, row1.xMax - countersStartX), 24f);
            Text.Anchor = TextAnchor.MiddleRight;
            Text.Font = hasStick ? GameFont.Tiny : GameFont.Small;
            GUI.color = new Color(0.88f, 0.90f, 0.92f);
            string summaryText = (hasStick && CWTR_UnifiedUiBridge.ActiveDomainIndex == 1)
                ? CWTR_UnifiedUiBridge.GetCompanionStatusSummary()
                : string.Format("Classified: {0}   |   Overrides: {1}   |   Active CompatLocks: {2}",
                    classifiedCount, overrideCount, activeLockCount);
            Widgets.Label(countersRect, summaryText.Truncate(countersRect.width - 4f));
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;

            // Row 2: Profile Preset Dropdown + Apply & Rebuild Cache + Reset Tab
            Rect row2 = new Rect(rect.x, row1.yMax + 6f, rect.width, 28f);

            Rect presetLblRect = new Rect(row2.x, row2.y + 2f, 100f, 24f);
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(presetLblRect, SafeTranslate("CWTR_ProfilePresetLabel", "Profile Preset:"));
            Text.Anchor = TextAnchor.UpperLeft;

            Rect presetBtnRect = new Rect(presetLblRect.xMax + 4f, row2.y, 235f, 28f);
            if (Widgets.ButtonText(presetBtnRect, GetActivePresetSummary(settings)))
            {
                List<FloatMenuOption> opts = new List<FloatMenuOption>();
                opts.Add(new FloatMenuOption("CWTR Balanced (Default)", delegate()
                {
                    settings.ApplyProfilePreset(CWTR_ProfilePreset.Balanced);
                    CWTR_UnifiedUiBridge.ApplyCompanionPreset(CWTR_ProfilePreset.Balanced);
                    CWTR_Mod.MarkPendingRebuild();
                    sliderBuffers.Clear();
                    SoundDefOf.Click.PlayOneShotOnCamera();
                }));
                opts.Add(new FloatMenuOption("Prolonged Combat / Low Wear", delegate()
                {
                    settings.ApplyProfilePreset(CWTR_ProfilePreset.ProlongedCombatLowWear);
                    CWTR_UnifiedUiBridge.ApplyCompanionPreset(CWTR_ProfilePreset.ProlongedCombatLowWear);
                    CWTR_Mod.MarkPendingRebuild();
                    sliderBuffers.Clear();
                    SoundDefOf.Click.PlayOneShotOnCamera();
                }));
                opts.Add(new FloatMenuOption("Hardcore Realism", delegate()
                {
                    settings.ApplyProfilePreset(CWTR_ProfilePreset.HardcoreRealism);
                    CWTR_UnifiedUiBridge.ApplyCompanionPreset(CWTR_ProfilePreset.HardcoreRealism);
                    CWTR_Mod.MarkPendingRebuild();
                    sliderBuffers.Clear();
                    SoundDefOf.Click.PlayOneShotOnCamera();
                }));
                opts.Add(new FloatMenuOption("Super-Pawn Friendly", delegate()
                {
                    settings.ApplyProfilePreset(CWTR_ProfilePreset.SuperPawnFriendly);
                    CWTR_UnifiedUiBridge.ApplyCompanionPreset(CWTR_ProfilePreset.SuperPawnFriendly);
                    CWTR_Mod.MarkPendingRebuild();
                    sliderBuffers.Clear();
                    SoundDefOf.Click.PlayOneShotOnCamera();
                }));
                opts.Add(new FloatMenuOption("Vanilla+ Minimal (No Wear)", delegate()
                {
                    settings.ApplyProfilePreset(CWTR_ProfilePreset.VanillaPlusMinimal);
                    CWTR_UnifiedUiBridge.ApplyCompanionPreset(CWTR_ProfilePreset.VanillaPlusMinimal);
                    CWTR_Mod.MarkPendingRebuild();
                    sliderBuffers.Clear();
                    SoundDefOf.Click.PlayOneShotOnCamera();
                }));
                opts.Add(new FloatMenuOption("Reset All to Defaults...", delegate()
                {
                    Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                        "Reset ALL Careful With That Rock settings and weapon overrides back to factory defaults?",
                        delegate()
                        {
                            settings.ResetToDefaults();
                            CWTR_Mod.ApplyAndRebuildCache();
                            sliderBuffers.Clear();
                            SoundDefOf.Checkbox_TurnedOn.PlayOneShotOnCamera();
                        }, true, null, WindowLayer.Dialog));
                }));
                Find.WindowStack.Add(new FloatMenu(opts));
            }

            Rect resetTabRect = new Rect(row2.xMax - 125f, row2.y, 125f, 28f);
            if (!hasStick || CWTR_UnifiedUiBridge.ActiveDomainIndex == 0)
            {
                if (Widgets.ButtonText(resetTabRect, SafeTranslate("CWTR_ResetTab", "Reset Tab")))
                {
                    ResetCurrentTab(settings, activeTabIndex);
                    CWTR_Mod.MarkPendingRebuild();
                    sliderBuffers.Clear();
                    SoundDefOf.Click.PlayOneShotOnCamera();
                }
            }

            Rect applyRect = new Rect(resetTabRect.x - 208f, row2.y, 200f, 28f);
            Color prevColor = GUI.color;
            if (anyPending)
            {
                GUI.color = new Color(0.65f, 1.0f, 0.65f);
            }
            if (Widgets.ButtonText(applyRect, SafeTranslate("CWTR_ApplyRebuild", "Apply & Rebuild Cache")))
            {
                CWTR_Mod.ApplyAndRebuildCache();
                SoundDefOf.Checkbox_TurnedOn.PlayOneShotOnCamera();
            }
            GUI.color = prevColor;
        }

        private static void DrawTabGeneralAndScaling(Rect rect, CWTR_Settings s)
        {
            Rect viewRect = new Rect(0f, 0f, rect.width - 20f, Mathf.Max(rect.height - 4f, tabContentHeights[0]));
            Widgets.BeginScrollView(rect, ref tabScrollPositions[0], viewRect);

            Listing_Standard list = new Listing_Standard();
            list.Begin(viewRect);

            DrawSectionHeader(list, "Master System Toggles");
            list.CheckboxLabeled("Enable Physical Combat Scaling (Damage, AP, Range, Warmup, Cooldown)", ref s.enableCombatScaling,
                "Scales Physical weapons (and range/speed of Physical_Thrown_Explosive) by pawn Manipulation, Melee, BodySize.");
            if (list.ButtonTextLabeled(
                "Bow Scaling Model (Tension vs. Muscle)",
                s.bowScalingModel == BowScalingModel.MechanicalHandlingOnly
                    ? "MechanicalHandlingOnly (Tension — Recommended)"
                    : "LegacyMuscleBow (Full Muscle Scaling)"))
            {
                List<FloatMenuOption> bowOpts = new List<FloatMenuOption>();
                bowOpts.Add(new FloatMenuOption("MechanicalHandlingOnly (Tension — Recommended)", delegate()
                {
                    s.bowScalingModel = BowScalingModel.MechanicalHandlingOnly;
                    CWTR_Mod.MarkPendingRebuild();
                }));
                bowOpts.Add(new FloatMenuOption("LegacyMuscleBow (Full Muscle Scaling)", delegate()
                {
                    s.bowScalingModel = BowScalingModel.LegacyMuscleBow;
                    CWTR_Mod.MarkPendingRebuild();
                }));
                Find.WindowStack.Add(new FloatMenu(bowOpts));
            }
            list.CheckboxLabeled("Cap Light Thrown Weapon Damage (< 1.0 kg Guardrail)", ref s.capLightThrownDamage,
                "Prevents ultra-light thrown weapons (knives, shurikens, darts) from out-damaging greatbows on super-pawns.");
            if (s.capLightThrownDamage)
            {
                s.lightThrownMaxMassKg = DrawFloatSliderRow(list, "  Light Thrown Mass Threshold", s.lightThrownMaxMassKg, 0.25f, 3.0f, 0.25f, "{0:F2} kg");
                s.lightThrownDamageCap = DrawFloatSliderRow(list, "  Light Thrown Damage Mult Cap", s.lightThrownDamageCap, 1.25f, 5.00f, 0.25f, "{0:F2}x");
            }
            list.CheckboxLabeled("Enable Heavy Firearm Handling (Mass-Gated Aiming & Recoil)", ref s.enableHeavyFirearmHandling,
                "Applies mass-gated warmup & cooldown handling to heavy firearms (>= min mass or HeavyWeapon).");
            list.CheckboxLabeled("Exempt Mechanoids from Heavy Gun Penalty (Recommended)", ref s.exemptMechanoidsFromHeavyGunPenalty,
                "Prevents non-humanlike mechanoids from suffering handling penalties on factory-mounted 18-22 kg cannons.");
            list.CheckboxLabeled("Enable Heavy Weapon Recoil Body Strain (Biological Limbs)", ref s.enableHeavyRecoilStrain,
                "Firing heavy firearms strains biological arms (cover bracing -35%, moving +50%; mechanical bionics immune).");
            if (s.enableHeavyRecoilStrain)
            {
                s.recoilStrainMultiplier = DrawFloatSliderRow(list, "  Recoil Strain Multiplier", s.recoilStrainMultiplier, 0.25f, 2.50f, 0.05f, "{0:F2}x");
                s.maxRecoilStrainPerSecond = DrawFloatSliderRow(list, "  Max Recoil Strain Rate (/sec)", s.maxRecoilStrainPerSecond, 0.04f, 0.30f, 0.02f, "{0:F2}/s");
            }
            list.CheckboxLabeled("Enable Physical Weapon Firing Modes (Non-Lethal / Normal / Max Effort)", ref s.enableFiringModes,
                "Adds firing mode cycle gizmo to equipped Physical weapons.");
            list.CheckboxLabeled("Enable Optional Muscle Strain Hediff (CWTR_MuscleStrain)", ref s.enableRealismExertionHediff,
                "Optional non-bad exertion hediff applied lightly on Maximum Effort shots.");
            list.CheckboxLabeled("Enable Pulled Muscle Injury on Overexertion (>= 70% Strain)", ref s.enablePulledMuscleInjury,
                "When muscle strain exceeds 70%, biological manipulation limbs risk a non-bleeding Pulled Muscle injury.");
            if (s.enablePulledMuscleInjury)
            {
                list.CheckboxLabeled("  Show 'Pulled muscle!' Floating Text Mote", ref s.showPulledMuscleMote,
                    "Displays floating feedback above the pawn when a pulled muscle occurs.");
            }

            list.Gap(8f);
            DrawSectionHeader(list, "Global & Sub-System Tuning");
            s.globalScalingIntensity = DrawFloatSliderRow(list, "Global Scaling Intensity (G)", s.globalScalingIntensity, 0.00f, 2.00f, 0.05f, "{0:F2}x");
            list.CheckboxLabeled("Enable Compound Bow Light Scaling (25% Physical Dmg/Rng weights)", ref s.enableCompoundBowLightScaling,
                "Grants 25% of physical damage & range scaling weights to Mechanical_Compound weapons.");
            list.CheckboxLabeled("Scale Explosive Bow Blast Damage (Off = protect Anima/Screamer bows)", ref s.scaleExplosiveBowDamage,
                "When disabled, special-payload explosive bows scale range, speed, and handling without inflating blast damage.");

            s.heavyFirearmMinMassKg = DrawFloatSliderRow(list, "Heavy Firearm Min Mass (W_min)", s.heavyFirearmMinMassKg, 1.0f, 12.0f, 0.5f, "{0:F1} kg");
            if (s.heavyFirearmFullScaleMassKg < s.heavyFirearmMinMassKg + 0.5f)
            {
                s.heavyFirearmFullScaleMassKg = s.heavyFirearmMinMassKg + 0.5f;
            }
            s.heavyFirearmFullScaleMassKg = DrawFloatSliderRow(list, "Heavy Firearm Full Scale Mass (W_full)", s.heavyFirearmFullScaleMassKg, 4.0f, 25.0f, 0.5f, "{0:F1} kg");

            CompatLocks locks = CWTR_ModContext.Locks;
            string holdBackNote = (locks != null && locks.HasHoldBack) ? " [Hold Back ACTIVE]" : " [Hold Back not detected]";
            if (list.ButtonTextLabeled("Hold Back Non-Lethal Bridge" + holdBackNote, s.holdBackBridgeMode.ToString()))
            {
                List<FloatMenuOption> opts = new List<FloatMenuOption>();
                opts.Add(new FloatMenuOption("CoexistWithHoldBack (Default)", delegate() { s.holdBackBridgeMode = NonLethalBridgeMode.CoexistWithHoldBack; }));
                opts.Add(new FloatMenuOption("SyncWithHoldBack", delegate() { s.holdBackBridgeMode = NonLethalBridgeMode.SyncWithHoldBack; }));
                opts.Add(new FloatMenuOption("YieldNonLethalToHoldBack", delegate() { s.holdBackBridgeMode = NonLethalBridgeMode.YieldNonLethalToHoldBack; }));
                Find.WindowStack.Add(new FloatMenu(opts));
            }

            list.Gap(8f);
            string foldLabel = (showClampsFoldout ? "[-] " : "[+] ") + "Combat Multipliers & Safety Clamps";
            if (list.ButtonText(foldLabel))
            {
                showClampsFoldout = !showClampsFoldout;
            }
            if (showClampsFoldout)
            {
                s.manipSoftCap = DrawFloatSliderRow(list, "  Manipulation Soft Cap", s.manipSoftCap, 1.00f, 5.00f, 0.10f, "{0:F2}");
                s.manipSoftSlope = DrawFloatSliderRow(list, "  Manipulation Soft-Cap Slope", s.manipSoftSlope, 0.05f, 1.00f, 0.05f, "{0:F2}");
                if (s.manipHardCap < s.manipSoftCap) s.manipHardCap = s.manipSoftCap;
                s.manipHardCap = DrawFloatSliderRow(list, "  Manipulation Hard Cap", s.manipHardCap, 1.50f, 6.00f, 0.10f, "{0:F2}");
                s.meleeDmgSoftCap = DrawFloatSliderRow(list, "  Melee Damage Factor Soft Cap", s.meleeDmgSoftCap, 1.50f, 6.00f, 0.25f, "{0:F2}x");
                s.meleeDmgSoftSlope = DrawFloatSliderRow(list, "  Melee Damage Soft-Cap Slope", s.meleeDmgSoftSlope, 0.10f, 1.00f, 0.05f, "{0:F2}");
                if (s.meleeDmgHardCap < s.meleeDmgSoftCap) s.meleeDmgHardCap = s.meleeDmgSoftCap;
                s.meleeDmgHardCap = DrawFloatSliderRow(list, "  Melee Damage Hard Cap", s.meleeDmgHardCap, 2.00f, 12.00f, 0.25f, "{0:F2}x");
                s.dmgApClampMin = DrawFloatSliderRow(list, "  Damage/AP Min Clamp", s.dmgApClampMin, 0.10f, 1.00f, 0.05f, "{0:F2}x");
                s.dmgApClampMax = DrawFloatSliderRow(list, "  Damage/AP Max Clamp", s.dmgApClampMax, 1.00f, 10.00f, 0.05f, "{0:F2}x");
                s.rangeClampMin = DrawFloatSliderRow(list, "  Range Min Clamp", s.rangeClampMin, 0.25f, 1.00f, 0.05f, "{0:F2}x");
                s.rangeClampMax = DrawFloatSliderRow(list, "  Range Max Clamp", s.rangeClampMax, 1.00f, 3.00f, 0.05f, "{0:F2}x");
                s.speedClampMin = DrawFloatSliderRow(list, "  Warmup/Cooldown Speed Min Clamp", s.speedClampMin, 0.20f, 1.00f, 0.05f, "{0:F2}x");
                s.speedClampMax = DrawFloatSliderRow(list, "  Warmup/Cooldown Speed Max Clamp", s.speedClampMax, 1.00f, 4.00f, 0.05f, "{0:F2}x");
            }

            list.Gap(10f);
            Rect calcRect = list.GetRect(128f);
            DrawLiveCombatPreviewCalculator(calcRect, s);

            list.End();
            tabContentHeights[0] = list.CurHeight + 16f;
            Widgets.EndScrollView();
        }

        private static void DrawLiveCombatPreviewCalculator(Rect rect, CWTR_Settings s)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.11f, 0.13f, 0.16f, 0.85f));
            GUI.color = new Color(0.35f, 0.55f, 0.68f, 0.80f);
            Widgets.DrawBox(rect, 1);
            GUI.color = Color.white;

            Rect inner = rect.ContractedBy(8f);
            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 18f), "Live Combat Preview Calculator (CWTR_Math — vs Standard Human Defender)");
            Text.Font = GameFont.Small;

            float rowY = inner.y + 22f;
            float third = (inner.width - 12f) / 3f;

            SampleWeaponSpec w = SampleWeapons[Mathf.Clamp(previewWeaponIndex, 0, SampleWeapons.Length - 1)];
            SamplePawnSpec p = SamplePawns[Mathf.Clamp(previewPawnIndex, 0, SamplePawns.Length - 1)];

            if (Widgets.ButtonText(new Rect(inner.x, rowY, third, 26f), "Weapon: " + w.Name))
            {
                List<FloatMenuOption> opts = new List<FloatMenuOption>();
                for (int i = 0; i < SampleWeapons.Length; i++)
                {
                    int idx = i;
                    opts.Add(new FloatMenuOption(SampleWeapons[idx].Name + " (" + SampleWeapons[idx].WeaponClass + ")", delegate() { previewWeaponIndex = idx; }));
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }

            if (Widgets.ButtonText(new Rect(inner.x + third + 6f, rowY, third, 26f), "Pawn: " + p.Name))
            {
                List<FloatMenuOption> opts = new List<FloatMenuOption>();
                for (int i = 0; i < SamplePawns.Length; i++)
                {
                    int idx = i;
                    opts.Add(new FloatMenuOption(SamplePawns[idx].Name, delegate() { previewPawnIndex = idx; }));
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }

            bool allowsModes = s.enableFiringModes
                && w.WeaponClass != CWTR_WeaponClass.Physical_Thrown_Explosive
                && w.WeaponClass != CWTR_WeaponClass.Mechanical_Standard
                && w.WeaponClass != CWTR_WeaponClass.Mechanical_Compound
                && w.WeaponClass != CWTR_WeaponClass.Firearm_Heavy
                && w.WeaponClass != CWTR_WeaponClass.Firearm_Light
                && !(CWTR_Math.IsBowClass(w.WeaponClass) && s.bowScalingModel == BowScalingModel.MechanicalHandlingOnly);
            FiringMode effMode = allowsModes ? previewMode : FiringMode.Normal;

            if (Widgets.ButtonText(new Rect(inner.x + (third + 6f) * 2f, rowY, third, 26f),
                "Mode: " + (allowsModes ? effMode.ToString() : "Normal (Locked)")))
            {
                if (allowsModes)
                {
                    List<FloatMenuOption> opts = new List<FloatMenuOption>();
                    opts.Add(new FloatMenuOption("Non-Lethal (Blunt)", delegate() { previewMode = FiringMode.NonLethal; }));
                    opts.Add(new FloatMenuOption("Normal", delegate() { previewMode = FiringMode.Normal; }));
                    opts.Add(new FloatMenuOption("Maximum Effort", delegate() { previewMode = FiringMode.MaxEffort; }));
                    Find.WindowStack.Add(new FloatMenu(opts));
                }
            }

            // Compute real CWTR_Math outputs
            float mMult = CWTR_Math.ComputeManipulationMult(p.Manip, s.manipSoftCap, s.manipSoftSlope, s.manipHardCap);
            float sMult = CWTR_Math.ComputeMeleeSkillMult(p.MeleeSkill);
            float dMult = CWTR_Math.ComputeMeleeDamageMult(p.MeleeDmg, s.meleeDmgSoftCap, s.meleeDmgSoftSlope, s.meleeDmgHardCap);
            float bDmg = CWTR_Math.ComputeBodySizeDmg(p.BodySize);
            float bRng = CWTR_Math.ComputeBodySizeRng(p.BodySize);

            float modeDmg, modeAp, modeRng, modeDrawSpd, modeProjSpd, modeWear;
            CWTR_Math.GetModeMultipliers(effMode, out modeDmg, out modeAp, out modeRng, out modeDrawSpd, out modeProjSpd, out modeWear);

            float dmgMult = 1.0f;
            float apMult = 1.0f;
            float rngMult = 1.0f;
            float spdFactor = 1.0f;
            float wearPerShot = 0.0f;

            CompatLocks locks = CWTR_ModContext.Locks ?? new CompatLocks();
            bool suppressManip = locks.ManipCooldownOwner == ManipCooldownOwnerMode.SuppressManipWeight;

            if (w.WeaponClass == CWTR_WeaponClass.Firearm_Heavy)
            {
                if (s.enableHeavyFirearmHandling)
                {
                    float mw = CWTR_Math.ComputeHeavyFirearmMassWeight(w.MassKg, s.heavyFirearmMinMassKg, s.heavyFirearmFullScaleMassKg);
                    spdFactor = CWTR_Math.ComputeHeavyFirearmHandlingFactor(p.BodySize, p.Manip, p.MeleeDmg, mw);
                }
            }
            else if (w.WeaponClass == CWTR_WeaponClass.Mechanical_Standard
                || w.WeaponClass == CWTR_WeaponClass.Mechanical_Compound
                || (CWTR_Math.IsBowClass(w.WeaponClass) && s.bowScalingModel == BowScalingModel.MechanicalHandlingOnly))
            {
                if (s.enableCombatScaling)
                {
                    spdFactor = CWTR_Math.ComputeMechanicalSpeedFactor(mMult, dMult, bDmg, suppressManip);
                    if (w.WeaponClass == CWTR_WeaponClass.Mechanical_Compound && s.enableCompoundBowLightScaling)
                    {
                        float gLight = s.globalScalingIntensity * 0.25f;
                        dmgMult = CWTR_Math.ComputePhysicalDamageFactor(gLight, mMult, w.WM, sMult, w.WS, dMult, w.WD, bDmg, w.WB, s.dmgApClampMin, s.dmgApClampMax);
                        apMult = dmgMult;
                        rngMult = CWTR_Math.ComputePhysicalRangeFactor(gLight, mMult, w.WM, sMult, w.WS, dMult, w.WD, bRng, w.WB, s.rangeClampMin, s.rangeClampMax);
                    }
                }
                if (s.enableWeaponWear)
                {
                    float maxWearCap = s.maxRawWearPerShot > 0.0f ? s.maxRawWearPerShot : 0.0f;
                    wearPerShot = CWTR_Math.ComputeRawWearPerShot(
                        s.baseWearMechanical * s.mechanicalWearScalar,
                        p.MeleeDmg, p.BodySize, p.MeleeSkill, p.Manip, 1.0f, 1.0f, s.globalWearMultiplier, maxWearCap);
                }
            }
            else
            {
                // Physical (or Physical_Thrown_Explosive)
                if (s.enableCombatScaling)
                {
                    if (w.WeaponClass != CWTR_WeaponClass.Physical_Thrown_Explosive && !(w.IsSpecialExplosiveBow && !s.scaleExplosiveBowDamage))
                    {
                        float fDmg = CWTR_Math.ComputePhysicalDamageFactor(s.globalScalingIntensity, mMult, w.WM, sMult, w.WS, dMult, w.WD, bDmg, w.WB, s.dmgApClampMin, s.dmgApClampMax);
                        dmgMult = fDmg * modeDmg;
                        apMult = fDmg * modeAp;
                    }
                    else
                    {
                        dmgMult = modeDmg;
                        apMult = modeAp;
                    }
                    float fRng = CWTR_Math.ComputePhysicalRangeFactor(s.globalScalingIntensity, mMult, w.WM, sMult, w.WS, dMult, w.WD, bRng, w.WB, s.rangeClampMin, s.rangeClampMax);
                    rngMult = fRng * modeRng;

                    float fSpd = CWTR_Math.ComputePhysicalSpeedFactor(s.globalScalingIntensity, mMult, w.WM, sMult, w.WS, suppressManip, s.speedClampMin, s.speedClampMax);
                    spdFactor = fSpd * modeDrawSpd;
                }
                if (s.enableWeaponWear && w.WeaponClass != CWTR_WeaponClass.Physical_Thrown_Explosive)
                {
                    float bw = CWTR_Math.IsBowClass(w.WeaponClass) ? s.baseWearBow : s.baseWearThrown;
                    float maxWearCap = s.maxRawWearPerShot > 0.0f ? s.maxRawWearPerShot : 0.0f;
                    wearPerShot = CWTR_Math.ComputeRawWearPerShot(bw, p.MeleeDmg, p.BodySize, p.MeleeSkill, p.Manip, modeWear, 1.0f, s.globalWearMultiplier, maxWearCap);
                }
            }

            float catMult = CWTR_ClassifierRules.GetNativeSpeedCategoryMultiplier(
                w.SpeedCat, s.nativeSpeedPreset, s.customSpeedThrown, s.customSpeedArrows, s.customSpeedBullets, s.customSpeedEnergy);
            bool isNative = locks.SpeedOwner == SpeedOwnerMode.CWTR_NativeSpeed;
            float physSpdMult = CWTR_Math.ComputeOptionAPhysicalSpeedMult(
                w.WeaponClass, p.MeleeDmg, p.BodySize, p.ShootSkill, effMode,
                s.bowSpeedCapMin, s.bowSpeedCapMax, s.thrownSpeedCapMin, s.thrownSpeedCapMax, s.whipSpeedCapMin, s.whipSpeedCapMax);
            float slowestBullet = CWTR_ModContext.Classifier != null ? CWTR_ModContext.Classifier.SlowestDetectedBulletSpeed : 92.0f;
            float pEff = CWTR_Math.ComputeEffectiveProjectileSpeed(
                w.BaseProjSpeed, catMult, s.globalProjectileSpeedMultiplier, s.nativeSpeedCeiling,
                isNative, w.BaseProjSpeed, w.WeaponClass, physSpdMult,
                s.enableMuscleProjectileSpeed, s.capPhysicalSpeedBelowFirearms, slowestBullet, s.thrownSpeedCeiling);

            float dodgePct = 0.0f;
            if (s.enableProjectileDodging && pEff <= s.undodgeableVelocityThreshold)
            {
                dodgePct = CWTR_Math.ComputeDodgeChance(
                    4.6f, 1.0f, 1.0f, 1.0f, pEff, 0, 0.0f,
                    DodgeArbitrationMode.Full, s.baseDodgeChance, s.maxDodgeChance,
                    s.burstFatigueDecay, s.useSightAwareness, s.sightFloor, s.sightCap, false, 0.0f);
            }

            float outDmg = (float)Math.Round(w.BaseDmg * dmgMult);
            float outAp = w.BaseAP * apMult;
            float outRng = w.BaseRange * rngMult;
            float outWarmup = w.BaseWarmup / Mathf.Max(0.1f, spdFactor);

            float outY = rowY + 32f;
            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.86f, 0.94f, 0.88f);
            Widgets.Label(new Rect(inner.x, outY, inner.width, 20f),
                string.Format("Dmg: {0:F0} (base {1:F0})   |   AP: {2:P1}   |   Range: {3:F1} tiles   |   Warmup: {4:F2}s ({5:F2}x spd)",
                    outDmg, w.BaseDmg, outAp, outRng, outWarmup, spdFactor));
            GUI.color = new Color(0.84f, 0.90f, 0.98f);
            Widgets.Label(new Rect(inner.x, outY + 20f, inner.width, 20f),
                string.Format("Proj Speed: {0:F1} t/s (base {1:F0})   |   Wear/Shot: {2:F2} HP   |   1st-Shot Dodge: {3:P1}",
                    pEff, w.BaseProjSpeed, wearPerShot, dodgePct));
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
        }

        private static void DrawTabWearAndAutoStore(Rect rect, CWTR_Settings s)
        {
            Rect viewRect = new Rect(0f, 0f, rect.width - 20f, Mathf.Max(rect.height - 4f, tabContentHeights[1]));
            Widgets.BeginScrollView(rect, ref tabScrollPositions[1], viewRect);

            Listing_Standard list = new Listing_Standard();
            list.Begin(viewRect);

            DrawSectionHeader(list, "Raw-Stat Weapon Wear (SM-4B)");
            list.CheckboxLabeled("Enable Raw-Stat Weapon Wear (Physical & Mechanical)", ref s.enableWeaponWear,
                "Excludes Verb_ShootOneUse, Physical_Thrown_Explosive, Firearms, and VEF wear-tracked weapons.");
            s.globalWearMultiplier = DrawFloatSliderWithTextRow(list, "cwtr_wear_global", "Global Wear Multiplier", s.globalWearMultiplier, 0.00f, 3.00f, 0.05f, "x");
            s.mechanicalWearScalar = DrawFloatSliderWithTextRow(list, "cwtr_wear_mech_sc", "Mechanical Wear Scalar", s.mechanicalWearScalar, 0.00f, 1.00f, 0.05f, "x");
            s.maxRawWearPerShot = DrawFloatSliderWithTextRow(list, "cwtr_wear_cap", "Max Raw Wear Per Shot (0 = Unlimited)", s.maxRawWearPerShot, 0.0f, 25.0f, 0.5f, "HP");
            s.baseWearBow = DrawFloatSliderWithTextRow(list, "cwtr_wear_bow", "Base Wear: Bows & Slings", s.baseWearBow, 0.00f, 3.00f, 0.05f, "HP");
            s.baseWearWhip = DrawFloatSliderWithTextRow(list, "cwtr_wear_whip", "Base Wear: Whips", s.baseWearWhip, 0.00f, 3.00f, 0.05f, "HP");
            s.baseWearThrown = DrawFloatSliderWithTextRow(list, "cwtr_wear_thrown", "Base Wear: Reusable Thrown", s.baseWearThrown, 0.00f, 3.00f, 0.05f, "HP");
            s.baseWearMechanical = DrawFloatSliderWithTextRow(list, "cwtr_wear_mech", "Base Wear: Mechanical", s.baseWearMechanical, 0.00f, 3.00f, 0.05f, "HP");

            list.Gap(8f);
            DrawSectionHeader(list, "Auto-Store Low-HP Protection (SM-4B Anti-Break)");
            list.CheckboxLabeled("Enable Auto-Store Low-HP Protection", ref s.autoStoreLowHpEnabled,
                "Pre-clamps protected weapons at >= 1 HP and stows/locks them before breakage.");

            if (list.ButtonTextLabeled("Protection Scope", s.autoStoreScope.ToString()))
            {
                List<FloatMenuOption> opts = new List<FloatMenuOption>();
                opts.Add(new FloatMenuOption("UniquePersonaRelics (Default: Unique, Persona, Relic, Biocoded)", delegate() { s.autoStoreScope = AutoStoreScope.UniquePersonaRelics; }));
                opts.Add(new FloatMenuOption("HighQualityAndSpecial (+ Masterwork / Legendary)", delegate() { s.autoStoreScope = AutoStoreScope.HighQualityAndSpecial; }));
                opts.Add(new FloatMenuOption("AllWearEligible", delegate() { s.autoStoreScope = AutoStoreScope.AllWearEligible; }));
                opts.Add(new FloatMenuOption("PinnedOnly (Manual Gizmo Pin Only)", delegate() { s.autoStoreScope = AutoStoreScope.PinnedOnly; }));
                Find.WindowStack.Add(new FloatMenu(opts));
            }

            if (list.ButtonTextLabeled("Low-HP Action Mode", s.autoStoreActionMode.ToString()))
            {
                List<FloatMenuOption> opts = new List<FloatMenuOption>();
                opts.Add(new FloatMenuOption("StoreToInventory (Default; KeepEquippedAt1HP fallback)", delegate() { s.autoStoreActionMode = AutoStoreActionMode.StoreToInventory; }));
                opts.Add(new FloatMenuOption("KeepEquippedAt1HP (Blocks firing via Verb.Available)", delegate() { s.autoStoreActionMode = AutoStoreActionMode.KeepEquippedAt1HP; }));
                opts.Add(new FloatMenuOption("DropAtFeet (Blocked automatically on DeleteOnDrop weapons)", delegate() { s.autoStoreActionMode = AutoStoreActionMode.DropAtFeet; }));
                Find.WindowStack.Add(new FloatMenu(opts));
            }

            list.CheckboxLabeled("Protect Player Faction Only", ref s.autoStorePlayerFactionOnly,
                "Only protect weapons wielded by player faction pawns (off = protect all factions).");
            if (s.autoStorePlayerFactionOnly)
            {
                list.CheckboxLabeled("  Also Include Player Allies & Guests", ref s.includePlayerAlliesGuests,
                    "Extends low-HP protection to allied pawns and hospitality/quest guests.");
            }
            s.autoStoreThresholdPct = DrawFloatSliderRow(list, "Auto-Store HP Threshold %", s.autoStoreThresholdPct, 0.05f, 0.50f, 0.01f, "{0:P0}");
            s.autoStoreMinHpFloor = Mathf.RoundToInt(DrawFloatSliderRow(list, "Auto-Store Minimum HP Floor", s.autoStoreMinHpFloor, 1f, 25f, 1f, "{0:F0} HP"));
            s.autoStoreHysteresisPct = DrawFloatSliderRow(list,
                string.Format("Re-Equip Unlock Hysteresis (Unlocks > {0:P0})", s.autoStoreThresholdPct + s.autoStoreHysteresisPct),
                s.autoStoreHysteresisPct, 0.00f, 0.30f, 0.01f, "+{0:P0}");
            list.CheckboxLabeled("Protect Unique/Persona/Relic VEF Heavy Firearms", ref s.protectVEFHeavyUniqueFirearms,
                "Protects special firearms taking VEF.HeavyWeapon shot wear without injecting any ThingComp.");
            list.CheckboxLabeled("Show Auto-Store Caution Message", ref s.autoStoreCautionMessage,
                "Displays a CautionInput message when a weapon is stowed or locked at low durability.");
            s.lowDurabilityWarningThresholdPct = DrawFloatSliderRow(list, "Standard Weapon Low-Durability Warning %", s.lowDurabilityWarningThresholdPct, 0.05f, 0.50f, 0.01f, "{0:P0}");

            list.End();
            tabContentHeights[1] = list.CurHeight + 16f;
            Widgets.EndScrollView();
        }

        private static void DrawTabSpeedAndDodging(Rect rect, CWTR_Settings s)
        {
            Rect viewRect = new Rect(0f, 0f, rect.width - 20f, Mathf.Max(rect.height - 4f, tabContentHeights[2]));
            Widgets.BeginScrollView(rect, ref tabScrollPositions[2], viewRect);

            Listing_Standard list = new Listing_Standard();
            list.Begin(viewRect);

            CompatLocks locks = CWTR_ModContext.Locks ?? new CompatLocks();

            // Live SpeedOwner status strip
            Rect strip = list.GetRect(44f);
            Widgets.DrawBoxSolid(strip, new Color(0.12f, 0.16f, 0.20f, 0.80f));
            Widgets.DrawBox(strip);
            Rect stripInner = strip.ContractedBy(6f);
            Text.Font = GameFont.Tiny;
            string speedSources = (locks.DetectedSpeedSources != null && locks.DetectedSpeedSources.Count > 0)
                ? string.Join(", ", locks.DetectedSpeedSources.ToArray())
                : "None detected";
            Widgets.Label(new Rect(stripInner.x, stripInner.y, stripInner.width, 16f),
                string.Format("Live SpeedOwner: {0}   |   Tier-1 Mod: {1}   |   Tier-2 Harmony Probe: {2}",
                    locks.SpeedOwner, locks.Tier1SpeedModFound, locks.Tier2HarmonySpeedPatchFound));
            GUI.color = new Color(0.75f, 0.82f, 0.88f);
            Widgets.Label(new Rect(stripInner.x, stripInner.y + 16f, stripInner.width, 16f), "Detected External Sources: " + speedSources);
            GUI.color = Color.white;
            Text.Font = GameFont.Small;

            list.Gap(6f);
            DrawSectionHeader(list, "Native Projectile Speed Engine (SM-1 / SM-5)");
            list.CheckboxLabeled("Enable Projectile Speed Module", ref s.enableSpeedModule,
                "Master toggle for CWTR projectile speed scaling (Option A & native speed presets).");

            if (list.ButtonTextLabeled("SpeedOwner Mode Override", s.speedOwnerOverride.ToString()))
            {
                List<FloatMenuOption> opts = new List<FloatMenuOption>();
                opts.Add(new FloatMenuOption("Auto (Recommended: Yield to External Speed Mods)", delegate() { s.speedOwnerOverride = SpeedOwnerOverride.Auto; }));
                opts.Add(new FloatMenuOption("ForceNativeSpeed", delegate() { s.speedOwnerOverride = SpeedOwnerOverride.ForceNativeSpeed; }));
                opts.Add(new FloatMenuOption("ForceExternalPassthrough", delegate() { s.speedOwnerOverride = SpeedOwnerOverride.ForceExternalPassthrough; }));
                opts.Add(new FloatMenuOption("Vanilla1x (Disable All Speed Changes)", delegate() { s.speedOwnerOverride = SpeedOwnerOverride.Vanilla1x; }));
                Find.WindowStack.Add(new FloatMenu(opts));
            }

            if (list.ButtonTextLabeled("Native Speed Preset", s.nativeSpeedPreset.ToString()))
            {
                List<FloatMenuOption> opts = new List<FloatMenuOption>();
                opts.Add(new FloatMenuOption("CWTR_Balanced (Thrown 1.0x | Arrows 1.15x | Bullets 2.0x | Energy 2.5x)", delegate() { s.nativeSpeedPreset = NativeSpeedPreset.CWTR_Balanced; }));
                opts.Add(new FloatMenuOption("CWTR_CinematicFast (Thrown 1.1x | Arrows 1.35x | Bullets 2.5x | Energy 3.0x)", delegate() { s.nativeSpeedPreset = NativeSpeedPreset.CWTR_CinematicFast; }));
                opts.Add(new FloatMenuOption("VanillaNative (1.00x all categories)", delegate() { s.nativeSpeedPreset = NativeSpeedPreset.VanillaNative; }));
                opts.Add(new FloatMenuOption("Custom (Use sliders below)", delegate() { s.nativeSpeedPreset = NativeSpeedPreset.Custom; }));
                Find.WindowStack.Add(new FloatMenu(opts));
            }

            s.globalProjectileSpeedMultiplier = DrawFloatSliderRow(list, "Global Speed Multiplier (M_global)", s.globalProjectileSpeedMultiplier, 0.50f, 3.00f, 0.05f, "{0:F2}x");
            s.nativeSpeedCeiling = DrawFloatSliderRow(list, "Native Speed Ceiling (P_ceil)", s.nativeSpeedCeiling, 100f, 500f, 5f, "{0:F0} t/s");

            if (s.nativeSpeedPreset == NativeSpeedPreset.Custom)
            {
                s.customSpeedThrown = DrawFloatSliderRow(list, "  Custom Mult: Thrown / Siege", s.customSpeedThrown, 0.50f, 3.00f, 0.05f, "{0:F2}x");
                s.customSpeedArrows = DrawFloatSliderRow(list, "  Custom Mult: Arrows / Bolts", s.customSpeedArrows, 0.50f, 3.00f, 0.05f, "{0:F2}x");
                s.customSpeedBullets = DrawFloatSliderRow(list, "  Custom Mult: Bullets", s.customSpeedBullets, 0.50f, 4.00f, 0.05f, "{0:F2}x");
                s.customSpeedEnergy = DrawFloatSliderRow(list, "  Custom Mult: Energy / Lasers", s.customSpeedEnergy, 0.50f, 4.00f, 0.05f, "{0:F2}x");
            }
            else
            {
                float cThrown = CWTR_ClassifierRules.GetNativeSpeedCategoryMultiplier(NativeSpeedCategory.ThrownOrSiege, s.nativeSpeedPreset, s.customSpeedThrown, s.customSpeedArrows, s.customSpeedBullets, s.customSpeedEnergy);
                float cArrow = CWTR_ClassifierRules.GetNativeSpeedCategoryMultiplier(NativeSpeedCategory.ArrowsOrBolts, s.nativeSpeedPreset, s.customSpeedThrown, s.customSpeedArrows, s.customSpeedBullets, s.customSpeedEnergy);
                float cBullet = CWTR_ClassifierRules.GetNativeSpeedCategoryMultiplier(NativeSpeedCategory.Bullets, s.nativeSpeedPreset, s.customSpeedThrown, s.customSpeedArrows, s.customSpeedBullets, s.customSpeedEnergy);
                float cEnergy = CWTR_ClassifierRules.GetNativeSpeedCategoryMultiplier(NativeSpeedCategory.EnergyOrLasers, s.nativeSpeedPreset, s.customSpeedThrown, s.customSpeedArrows, s.customSpeedBullets, s.customSpeedEnergy);
                list.Label(string.Format("  Active Preset Category Multipliers: Thrown {0:F2}x | Arrows {1:F2}x | Bullets {2:F2}x | Energy {3:F2}x",
                    cThrown, cArrow, cBullet, cEnergy));
            }

            list.Gap(8f);
            DrawSectionHeader(list, "Option A Physical Muscle Velocity");
            list.CheckboxLabeled("Enable Physical Muscle Projectile Speed Scaling", ref s.enableMuscleProjectileSpeed,
                "Scales Physical & Physical_Thrown_Explosive projectile speeds by F_str * T_shoot * M_mode_spd.");
            list.CheckboxLabeled("Cap Physical Projectile Speed Below Slowest Human Firearm", ref s.capPhysicalSpeedBelowFirearms,
                "Anchors P_bow_ceil = min(85, 0.90 * SlowestDetectedBulletSpeed) while preserving authored fast shurikens/arrows.");

            float slowestBullet = CWTR_ModContext.Classifier != null ? CWTR_ModContext.Classifier.SlowestDetectedBulletSpeed : 92.0f;
            float pBowCeil = CWTR_Math.ComputePhysicalCeiling(CWTR_WeaponClass.Physical_HeavyBow, slowestBullet, 85.0f, s.thrownSpeedCeiling);
            Rect ceilBox = list.GetRect(36f);
            Widgets.DrawBoxSolid(ceilBox, new Color(0.11f, 0.14f, 0.14f, 0.75f));
            Text.Font = GameFont.Tiny;
            Widgets.Label(ceilBox.ContractedBy(6f),
                string.Format("SlowestDetectedBulletSpeed: {0:F1} t/s  ->  P_bow_ceil: {1:F1} t/s  |  P_thrown_ceil: {2:F1} t/s  |  Hitscan/Flame: 1.00x (Protected)",
                    slowestBullet, pBowCeil, s.thrownSpeedCeiling));
            Text.Font = GameFont.Small;

            s.bowSpeedCapMin = DrawFloatSliderRow(list, "  Bows Min Multiplier", s.bowSpeedCapMin, 0.40f, 1.00f, 0.05f, "{0:F2}x");
            s.bowSpeedCapMax = DrawFloatSliderRow(list, "  Bows Max Multiplier", s.bowSpeedCapMax, 1.00f, 2.50f, 0.05f, "{0:F2}x");
            s.thrownSpeedCapMin = DrawFloatSliderRow(list, "  Thrown / Slings / Grenades Min Multiplier", s.thrownSpeedCapMin, 0.40f, 1.00f, 0.05f, "{0:F2}x");
            s.thrownSpeedCapMax = DrawFloatSliderRow(list, "  Thrown / Slings / Grenades Max Multiplier", s.thrownSpeedCapMax, 1.00f, 2.50f, 0.05f, "{0:F2}x");
            s.thrownSpeedCeiling = DrawFloatSliderRow(list, "  Thrown / Grenade Speed Ceiling (P_thrown_ceil)", s.thrownSpeedCeiling, 40f, 150f, 1f, "{0:F0} t/s");
            s.whipSpeedCapMin = DrawFloatSliderRow(list, "  Whips Min Multiplier", s.whipSpeedCapMin, 0.40f, 1.00f, 0.05f, "{0:F2}x");
            s.whipSpeedCapMax = DrawFloatSliderRow(list, "  Whips Max Multiplier", s.whipSpeedCapMax, 1.00f, 2.50f, 0.05f, "{0:F2}x");

            list.Gap(8f);
            DrawSectionHeader(list, "Projectile Dodging (SM-6 7-Gate Arbitrator)");
            list.CheckboxLabeled("Enable Projectile Dodging", ref s.enableProjectileDodging,
                "Evaluates physical dodge at projectile impact after shields and parry/deflection.");
            s.baseDodgeChance = DrawFloatSliderRow(list, "Base Dodge Chance (C_base)", s.baseDodgeChance, 0.00f, 0.40f, 0.01f, "{0:P0}");
            if (s.maxDodgeChance < s.baseDodgeChance) s.maxDodgeChance = s.baseDodgeChance;
            s.maxDodgeChance = DrawFloatSliderRow(list, "Max Dodge Chance Cap (C_max)", s.maxDodgeChance, 0.10f, 0.90f, 0.01f, "{0:P0}");
            s.undodgeableVelocityThreshold = DrawFloatSliderRow(list, "Undodgeable Velocity Threshold", s.undodgeableVelocityThreshold, 80f, 400f, 5f, "{0:F0} t/s");
            list.CheckboxLabeled("Use Sight Awareness Factor (F_sight)", ref s.useSightAwareness,
                "Scales dodge chance by defender live Sight capacity (blind pawns fall to floor).");
            if (s.useSightAwareness)
            {
                s.sightFloor = DrawFloatSliderRow(list, "  Sight Floor", s.sightFloor, 0.05f, 0.50f, 0.05f, "{0:F2}x");
                s.sightCap = DrawFloatSliderRow(list, "  Sight Cap", s.sightCap, 1.00f, 2.00f, 0.05f, "{0:F2}x");
            }
            s.burstFatigueDecay = DrawFloatSliderRow(list, "Burst Fatigue Decay (0.75^n over 60 ticks)", s.burstFatigueDecay, 0.50f, 1.00f, 0.05f, "{0:F2}");
            string ffNote = locks.YieldFriendlyFireToExternal ? " [Yielded to Friendly Fire Tweaks]" : string.Empty;
            s.friendlyFireDodgeBonus = DrawFloatSliderRow(list, "Friendly-Fire Dodge Bonus" + ffNote, s.friendlyFireDodgeBonus, 0.00f, 0.50f, 0.05f, "+{0:P0}");
            list.CheckboxLabeled("Allow Shamblers to Dodge", ref s.allowShamblersToDodge);
            list.CheckboxLabeled("Low Impact Patch Priority (Let Parry/Deflection Resolve First)", ref s.lowImpactPatchPriority);
            list.CheckboxLabeled("Shield Belt Resolves Before Dodge (Gate 3)", ref s.shieldResolvesBeforeDodge);
            list.CheckboxLabeled("Show \"Dodged\" Floating Text Mote", ref s.showDodgedFloatingText);
            list.CheckboxLabeled("Play Dodge Whoosh Sound", ref s.playDodgeMissSound);
            list.CheckboxLabeled("Enable Explosive Dive & Slow-Projectile Sidestep (1-3 tiles by MoveSpeed)", ref s.enableExplosiveDiveDodge,
                "Nimble pawns can dive clear of grenades/rockets or sidestep slow projectiles <= 45 t/s (180-tick cooldown, 30-tick recovery).");
            if (s.enableExplosiveDiveDodge)
            {
                list.CheckboxLabeled("  Protect Drafted Cover / Doorway Holders from Auto-Sidestep", ref s.protectDraftedCoverFromAutoDive,
                    "Prevents drafted colonists holding cover or doorways from auto-stepping out of position.");
            }

            list.End();
            tabContentHeights[2] = list.CurHeight + 16f;
            Widgets.EndScrollView();
        }

        private static void DrawTabWeaponClassifier(Rect rect, CWTR_Settings s)
        {
            ICWTR_WeaponClassifier classifier = CWTR_ModContext.Classifier;
            if (classifier == null)
            {
                Text.Anchor = TextAnchor.MiddleCenter;
                Widgets.Label(rect, "Weapon Classifier not initialized yet. Click 'Apply & Rebuild Cache' above.");
                Text.Anchor = TextAnchor.UpperLeft;
                return;
            }

            EnsureClassifierCachePopulated(classifier);

            float curY = rect.y;

            // Toolbar Row 1: Search + X Clear + Source Mod + Class Filter
            Rect row1 = new Rect(rect.x, curY, rect.width, 28f);
            float searchAreaW = Mathf.Clamp(rect.width * 0.36f, 210f, 320f);
            Rect searchFieldRect = new Rect(row1.x, row1.y, searchAreaW - 34f, 28f);
            string newSearch = Widgets.TextField(searchFieldRect, weaponSearchQuery ?? string.Empty);
            if (newSearch != weaponSearchQuery)
            {
                weaponSearchQuery = newSearch;
                weaponScrollPos = Vector2.zero;
            }
            if (string.IsNullOrEmpty(weaponSearchQuery))
            {
                GUI.color = new Color(1f, 1f, 1f, 0.4f);
                Text.Anchor = TextAnchor.MiddleLeft;
                Widgets.Label(new Rect(searchFieldRect.x + 6f, searchFieldRect.y, searchFieldRect.width - 10f, 28f),
                    "Search label, defName, tag, proj...");
                Text.Anchor = TextAnchor.UpperLeft;
                GUI.color = Color.white;
            }

            Rect clearBtnRect = new Rect(searchFieldRect.xMax + 4f, row1.y, 28f, 28f);
            if (Widgets.ButtonText(clearBtnRect, "X"))
            {
                weaponSearchQuery = string.Empty;
                GUI.FocusControl(null);
                weaponScrollPos = Vector2.zero;
            }

            float remW = row1.xMax - (clearBtnRect.xMax + 8f);
            float modW = remW * 0.48f;
            Rect modBtnRect = new Rect(clearBtnRect.xMax + 8f, row1.y, modW, 28f);
            string modLabel = string.IsNullOrEmpty(selectedModFilter) ? "All Source Mods" : selectedModFilter;
            if (Widgets.ButtonText(modBtnRect, modLabel.Truncate(modBtnRect.width - 12f)))
            {
                List<FloatMenuOption> opts = new List<FloatMenuOption>();
                opts.Add(new FloatMenuOption("All Source Mods", delegate() { selectedModFilter = null; weaponScrollPos = Vector2.zero; }));
                for (int i = 0; i < cachedModNames.Count; i++)
                {
                    string m = cachedModNames[i];
                    opts.Add(new FloatMenuOption(m, delegate() { selectedModFilter = m; weaponScrollPos = Vector2.zero; }));
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }

            Rect clsBtnRect = new Rect(modBtnRect.xMax + 6f, row1.y, row1.xMax - (modBtnRect.xMax + 6f), 28f);
            if (Widgets.ButtonText(clsBtnRect, GetClassifierTabFilterLabel(classFilter).Truncate(clsBtnRect.width - 12f)))
            {
                List<FloatMenuOption> opts = new List<FloatMenuOption>();
                Array vals = Enum.GetValues(typeof(ClassifierTabFilter));
                for (int i = 0; i < vals.Length; i++)
                {
                    ClassifierTabFilter f = (ClassifierTabFilter)vals.GetValue(i);
                    opts.Add(new FloatMenuOption(GetClassifierTabFilterLabel(f), delegate() { classFilter = f; weaponScrollPos = Vector2.zero; }));
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }

            curY += 32f;

            // Toolbar Row 2: Quick Trait Toggles + Reset Filtered + Export XML + Showing X of Y
            Rect row2 = new Rect(rect.x, curY, rect.width, 26f);
            float x = row2.x;
            DrawQuickTogglePill(ref x, row2.y, 68f, "Brawler", ref filterBrawlerHybrid);
            DrawQuickTogglePill(ref x, row2.y, 58f, "Beam", ref filterHitscanOrBeam);
            DrawQuickTogglePill(ref x, row2.y, 62f, "MultiV", ref filterMultiVerb);
            DrawQuickTogglePill(ref x, row2.y, 68f, "VEF-Hvy", ref filterVefHeavy);
            DrawQuickTogglePill(ref x, row2.y, 60f, "OneUse", ref filterOneUse);
            DrawQuickTogglePill(ref x, row2.y, 64f, "Unique", ref filterUniqueRelic);

            bool fbActive = classFilter == ClassifierTabFilter.FallbackUncertain;
            Color prevFb = GUI.color;
            if (fbActive) GUI.color = new Color(0.95f, 0.78f, 0.35f);
            if (Widgets.ButtonText(new Rect(x, row2.y, 68f, 26f), "Fallback"))
            {
                classFilter = fbActive ? ClassifierTabFilter.All : ClassifierTabFilter.FallbackUncertain;
                weaponScrollPos = Vector2.zero;
                SoundDefOf.Click.PlayOneShotOnCamera();
            }
            GUI.color = prevFb;
            x += 72f;

            List<WeaponClassificationRecord> filtered = GetFilteredWeapons(s);

            Rect resetFiltRect = new Rect(x + 2f, row2.y, 148f, 26f);
            if (Widgets.ButtonText(resetFiltRect, "Reset Filtered to Auto"))
            {
                if (s.userWeaponOverrides != null)
                {
                    for (int i = 0; i < filtered.Count; i++)
                    {
                        WeaponClassificationRecord rec = filtered[i];
                        if (rec != null && rec.WeaponDef != null)
                        {
                            s.userWeaponOverrides.Remove(rec.WeaponDef.defName);
                        }
                    }
                    CWTR_Mod.MarkPendingRebuild();
                }
                SoundDefOf.Click.PlayOneShotOnCamera();
            }

            Rect exportRect = new Rect(resetFiltRect.xMax + 4f, row2.y, 180f, 26f);
            if (Widgets.ButtonText(exportRect, "Export Overrides as XML Patch"))
            {
                ExportOverridesAsXmlPatch(s);
            }

            Rect countRect = new Rect(exportRect.xMax + 6f, row2.y, Mathf.Max(40f, row2.xMax - (exportRect.xMax + 6f)), 26f);
            Text.Anchor = TextAnchor.MiddleRight;
            Text.Font = GameFont.Tiny;
            GUI.color = new Color(0.80f, 0.82f, 0.85f);
            Widgets.Label(countRect, string.Format("{0}/{1}", filtered.Count, cachedSortedRecords.Count));
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;

            curY += 30f;

            bool prevStrict = s.ignoreFallbackModdedWeapons;
            Widgets.CheckboxLabeled(new Rect(rect.x, curY, 340f, 24f), "Ignore Fallback Modded Weapons (Strict Mode)", ref s.ignoreFallbackModdedWeapons);
            if (s.ignoreFallbackModdedWeapons != prevStrict)
            {
                CWTR_Mod.MarkPendingRebuild();
            }

            curY += 28f;

            // Virtualized Scroll List (RowHeight = 28f)
            Rect listOutRect = new Rect(rect.x, curY, rect.width, rect.yMax - curY);
            Widgets.DrawBoxSolid(listOutRect, new Color(0.10f, 0.10f, 0.10f, 0.45f));

            float viewHeight = Mathf.Max(listOutRect.height - 4f, filtered.Count * RowHeight);
            Rect viewRect = new Rect(0f, 0f, listOutRect.width - 20f, viewHeight);

            Widgets.BeginScrollView(listOutRect, ref weaponScrollPos, viewRect);

            float minVisibleY = weaponScrollPos.y - RowHeight;
            float maxVisibleY = weaponScrollPos.y + listOutRect.height + RowHeight;

            for (int i = 0; i < filtered.Count; i++)
            {
                float rowY = i * RowHeight;
                if (rowY < minVisibleY || rowY > maxVisibleY)
                {
                    continue;
                }

                Rect rowRect = new Rect(0f, rowY, viewRect.width, RowHeight);
                DrawWeaponRecordRow(rowRect, filtered[i], i, s);
            }

            Widgets.EndScrollView();
        }

        private static void DrawWeaponRecordRow(Rect rowRect, WeaponClassificationRecord rec, int index, CWTR_Settings s)
        {
            if (rec == null || rec.WeaponDef == null)
            {
                return;
            }

            ThingDef def = rec.WeaponDef;
            WeaponClassOverride currentOverride = WeaponClassOverride.Auto;
            if (s.userWeaponOverrides != null)
            {
                s.userWeaponOverrides.TryGetValue(def.defName, out currentOverride);
            }

            if (currentOverride != WeaponClassOverride.Auto)
            {
                Widgets.DrawBoxSolid(rowRect, new Color(0.20f, 0.30f, 0.38f, 0.35f));
            }
            else if (index % 2 == 1)
            {
                Widgets.DrawAltRect(rowRect);
            }

            Widgets.DrawHighlightIfMouseover(rowRect);

            // 1. Left 4px class color bar
            Rect barRect = new Rect(rowRect.x + 2f, rowRect.y + 3f, 4f, rowRect.height - 6f);
            Widgets.DrawBoxSolid(barRect, GetClassBarColor(rec.WeaponClass));

            // 2. Icon 24x24
            Rect iconRect = new Rect(barRect.xMax + 4f, rowRect.y + 2f, 24f, 24f);
            if (Widgets.CanDrawIconFor(def))
            {
                Widgets.ThingIcon(iconRect, def);
            }

            float startX = iconRect.xMax + 6f;
            float availW = rowRect.width - (startX - rowRect.x) - 6f;

            float labelW = availW * 0.33f;
            float modW = availW * 0.17f;
            float speedW = availW * 0.20f;
            float classW = availW * 0.14f;
            float overrideW = availW - (labelW + modW + speedW + classW + 16f);

            Text.Anchor = TextAnchor.MiddleLeft;
            Text.Font = GameFont.Tiny;

            string title = (!string.IsNullOrEmpty(def.label) ? def.LabelCap.ToString() : def.defName) + " [" + def.defName + "]";
            Rect labelRect = new Rect(startX, rowRect.y, labelW, rowRect.height);
            Widgets.Label(labelRect, title.Truncate(labelRect.width - 4f));

            GUI.color = new Color(0.68f, 0.70f, 0.74f);
            Rect modRect = new Rect(labelRect.xMax + 4f, rowRect.y, modW, rowRect.height);
            Widgets.Label(modRect, (rec.SourceModName ?? "Core").Truncate(modRect.width - 4f));

            GUI.color = new Color(0.78f, 0.88f, 0.94f);
            string speedPreview;
            if (rec.HasTrait(WeaponTraitFlags.HitscanOrBeam) || rec.HasTrait(WeaponTraitFlags.FlameOrSpray))
            {
                speedPreview = string.Format("{0:F1}kg | 1.00x Prot.", def.BaseMass);
            }
            else if (rec.WeaponClass == CWTR_WeaponClass.Ignored)
            {
                speedPreview = string.Format("{0:F1}kg | Ignored", def.BaseMass);
            }
            else
            {
                speedPreview = string.Format("{0:F1}kg | {1:F0}->{2:F0} t/s", def.BaseMass, rec.PrimaryBaseSpeed, rec.PrimaryNativeSpeed);
            }
            Rect speedRect = new Rect(modRect.xMax + 4f, rowRect.y, speedW, rowRect.height);
            Widgets.Label(speedRect, speedPreview.Truncate(speedRect.width - 4f));

            GUI.color = GetClassBarColor(rec.WeaponClass);
            Rect classRect = new Rect(speedRect.xMax + 4f, rowRect.y, classW, rowRect.height);
            string clsTxt = rec.Confidence == ClassificationConfidence.Fallback
                ? (GetShortClassName(rec.WeaponClass) + " [FB]")
                : GetShortClassName(rec.WeaponClass);
            Widgets.Label(classRect, clsTxt.Truncate(classRect.width - 4f));

            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;

            Rect ovBtnRect = new Rect(classRect.xMax + 4f, rowRect.y + 2f, Mathf.Max(64f, overrideW), rowRect.height - 4f);
            if (Widgets.ButtonText(ovBtnRect, currentOverride.ToString()))
            {
                List<FloatMenuOption> opts = new List<FloatMenuOption>();
                Array ovVals = Enum.GetValues(typeof(WeaponClassOverride));
                for (int j = 0; j < ovVals.Length; j++)
                {
                    WeaponClassOverride ov = (WeaponClassOverride)ovVals.GetValue(j);
                    opts.Add(new FloatMenuOption(ov.ToString(), delegate()
                    {
                        if (s.userWeaponOverrides == null)
                        {
                            s.userWeaponOverrides = new Dictionary<string, WeaponClassOverride>();
                        }
                        if (ov == WeaponClassOverride.Auto)
                        {
                            s.userWeaponOverrides.Remove(def.defName);
                        }
                        else
                        {
                            s.userWeaponOverrides[def.defName] = ov;
                        }
                        CWTR_Mod.MarkPendingRebuild();
                        SoundDefOf.Click.PlayOneShotOnCamera();
                    }));
                }
                Find.WindowStack.Add(new FloatMenu(opts));
            }

            if (Mouse.IsOver(rowRect))
            {
                TooltipHandler.TipRegion(rowRect, BuildWeaponTooltip(rec, def));
            }
        }

        private static string BuildWeaponTooltip(WeaponClassificationRecord rec, ThingDef def)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(string.Format("{0} [{1}]", !string.IsNullOrEmpty(def.label) ? def.LabelCap.ToString() : def.defName, def.defName));
            sb.AppendLine("Mod: " + (rec.SourceModName ?? "Core"));
            sb.AppendLine(string.Format("Class: {0} ({1}, Rule: {2})", rec.WeaponClass, rec.Confidence, rec.MatchedRuleId ?? "-"));
            sb.AppendLine("Entitlements: " + rec.Entitlements.ToString());
            sb.AppendLine("Traits: " + rec.Traits.ToString());
            sb.AppendLine(string.Format("SpeedCat: {0} | Base: {1:F1} -> Native: {2:F1} t/s",
                rec.SpeedCategory, rec.PrimaryBaseSpeed, rec.PrimaryNativeSpeed));

            string dmgDefName = rec.PrimaryDamageDefName ?? "None";
            bool nonLethalSafe = CWTR_ClassifierRules.IsKineticNonLethalWhitelisted(dmgDefName);
            sb.AppendLine(string.Format("DamageDef: {0} (NonLethal Whitelist: {1})", dmgDefName, nonLethalSafe));

            if (def.Verbs != null && def.Verbs.Count > 0)
            {
                sb.Append("Verbs/Proj: ");
                int shown = 0;
                for (int i = 0; i < def.Verbs.Count; i++)
                {
                    VerbProperties vp = def.Verbs[i];
                    if (vp == null) continue;
                    if (shown > 0) sb.Append(", ");
                    if (vp.defaultProjectile != null && vp.defaultProjectile.projectile != null)
                    {
                        ProjectileProperties pp = vp.defaultProjectile.projectile;
                        sb.Append(string.Format("{0}(Dmg={1},AP={2:P0},Spd={3:F0})",
                            vp.defaultProjectile.defName,
                            pp.GetDamageAmount(def, null, null),
                            pp.GetArmorPenetration(null, null),
                            pp.speed));
                    }
                    else
                    {
                        sb.Append(vp.verbClass != null ? vp.verbClass.Name : "Verb");
                    }
                    shown++;
                }
                sb.AppendLine();
            }

            bool hasCompProp = false;
            if (def.comps != null)
            {
                for (int i = 0; i < def.comps.Count; i++)
                {
                    if (def.comps[i] is CompProperties_MuscleRanged)
                    {
                        hasCompProp = true;
                        break;
                    }
                }
            }
            sb.Append(string.Format("CompMuscleRanged Injected: {0} | YieldWearToVEF: {1} | SpecialDef: {2}",
                hasCompProp, rec.YieldWearToVEF, rec.IsSpecialUniqueOrPersonaDef));

            return sb.ToString();
        }

        private static void DrawTabCompatAndDiagnostics(Rect rect, CWTR_Settings s)
        {
            Rect viewRect = new Rect(0f, 0f, rect.width - 20f, Mathf.Max(rect.height - 4f, tabContentHeights[4]));
            Widgets.BeginScrollView(rect, ref tabScrollPositions[4], viewRect);

            Listing_Standard list = new Listing_Standard();
            list.Begin(viewRect);

            CompatLocks locks = CWTR_ModContext.Locks ?? new CompatLocks();

            DrawSectionHeader(list, "Live 7-Lock Compatibility Arbitration Matrix (SM-1)");

            // 7-Row Matrix
            string speedTriggers = (locks.DetectedSpeedSources != null && locks.DetectedSpeedSources.Count > 0)
                ? string.Join(", ", locks.DetectedSpeedSources.ToArray())
                : "None";
            DrawCompatLockRow(list, "1. SpeedOwner", speedTriggers, locks.SpeedOwner.ToString(),
                "Override: " + s.speedOwnerOverride, delegate()
                {
                    List<FloatMenuOption> opts = new List<FloatMenuOption>();
                    opts.Add(new FloatMenuOption("Auto", delegate() { s.speedOwnerOverride = SpeedOwnerOverride.Auto; }));
                    opts.Add(new FloatMenuOption("ForceNativeSpeed", delegate() { s.speedOwnerOverride = SpeedOwnerOverride.ForceNativeSpeed; }));
                    opts.Add(new FloatMenuOption("ForceExternalPassthrough", delegate() { s.speedOwnerOverride = SpeedOwnerOverride.ForceExternalPassthrough; }));
                    opts.Add(new FloatMenuOption("Vanilla1x", delegate() { s.speedOwnerOverride = SpeedOwnerOverride.Vanilla1x; }));
                    Find.WindowStack.Add(new FloatMenu(opts));
                });

            string dodgeTriggers = BuildDodgeTriggerSummary(locks);
            DrawCompatLockRow(list, "2. DodgeArbitration", dodgeTriggers, locks.DodgeArbitration.ToString(),
                s.autoDodgeArbitration ? "Auto" : ("Manual: " + s.dodgeArbitrationOverride), delegate()
                {
                    List<FloatMenuOption> opts = new List<FloatMenuOption>();
                    opts.Add(new FloatMenuOption("Auto Arbitration", delegate() { s.autoDodgeArbitration = true; }));
                    opts.Add(new FloatMenuOption("Manual: Full", delegate() { s.autoDodgeArbitration = false; s.dodgeArbitrationOverride = DodgeArbitrationMode.Full; }));
                    opts.Add(new FloatMenuOption("Manual: DiminishingWithPreShotEvasion", delegate() { s.autoDodgeArbitration = false; s.dodgeArbitrationOverride = DodgeArbitrationMode.DiminishingWithPreShotEvasion; }));
                    opts.Add(new FloatMenuOption("Manual: YieldToExternal", delegate() { s.autoDodgeArbitration = false; s.dodgeArbitrationOverride = DodgeArbitrationMode.YieldToExternal; }));
                    Find.WindowStack.Add(new FloatMenu(opts));
                });

            DrawCompatLockRow(list, "3. ManipCooldownOwner",
                locks.HasDynamicCooldown ? "Dynamic Weapon Cooldown Active" : "None",
                locks.ManipCooldownOwner.ToString(),
                s.suppressManipCooldownIfExternalActive ? "Suppress When Active" : "Force CWTR Full",
                delegate() { s.suppressManipCooldownIfExternalActive = !s.suppressManipCooldownIfExternalActive; });

            DrawCompatLockRow(list, "4. WearOwner",
                locks.HasVEF ? "VEF Heavy/Makeshift (Per-Weapon)" : "CWTR Full",
                "Auto-Yield Per Weapon", "Auto", null);

            DrawCompatLockRow(list, "5. NonLethalBridge",
                locks.HasHoldBack ? "drati.HoldBack Active" : "None",
                locks.NonLethalBridge.ToString(),
                s.holdBackBridgeMode.ToString(), delegate()
                {
                    List<FloatMenuOption> opts = new List<FloatMenuOption>();
                    opts.Add(new FloatMenuOption("CoexistWithHoldBack", delegate() { s.holdBackBridgeMode = NonLethalBridgeMode.CoexistWithHoldBack; }));
                    opts.Add(new FloatMenuOption("SyncWithHoldBack", delegate() { s.holdBackBridgeMode = NonLethalBridgeMode.SyncWithHoldBack; }));
                    opts.Add(new FloatMenuOption("YieldNonLethalToHoldBack", delegate() { s.holdBackBridgeMode = NonLethalBridgeMode.YieldNonLethalToHoldBack; }));
                    Find.WindowStack.Add(new FloatMenu(opts));
                });

            DrawCompatLockRow(list, "6. FriendlyFireOwner",
                locks.HasFriendlyFireTweaks ? "zal.friendlyfiretweaks Active" : "None",
                locks.YieldFriendlyFireToExternal ? "Yielded to External" : "CWTR Bonus Active",
                "Auto", null);

            string parallelTrigger = (locks.HasOverclock && locks.HasWowgagPerfPatch)
                ? "Overclock + WOWGAG PerfPatch"
                : (locks.HasOverclock
                    ? "soap.overclock Active"
                    : (locks.HasWowgagPerfPatch
                        ? "wowgag.guiperformancepatch Active"
                        : "Standard (Always Enforced)"));
            DrawCompatLockRow(list, "7. ParallelSafeMode",
                parallelTrigger,
                locks.ParallelSafeMode ? "Locked Thread-Safe" : "Standard",
                locks.CEActive ? (s.enableCEBridge ? "CE Bridge ON" : "CE Standby") : "Locked ON",
                locks.CEActive ? (Action)delegate() { s.enableCEBridge = !s.enableCEBridge; } : null);

            DrawCompatLockRow(list, "8. PerfPatchUiBridge",
                locks.HasWowgagPerfPatch ? "wowgag.guiperformancepatch Active" : "None",
                locks.HasWowgagPerfPatch ? "UI Sync + Allowlist ON" : "Standby",
                "Auto", null);

            DrawCompatLockRow(list, "9. RimBodyBridge",
                locks.HasRimBody ? "Maux36.Rimbody Active" : "None",
                (locks.HasRimBody && s.enableRimBodyBridge)
                    ? (s.rimBodyHealingSpeedRecovery ? "Fatigue + HealRecovery ON" : "Fatigue Sync ON")
                    : "Standby",
                s.enableRimBodyBridge ? "Bridge ON" : "Bridge OFF",
                delegate() { s.enableRimBodyBridge = !s.enableRimBodyBridge; });

            if (locks.HasRimBody && s.enableRimBodyBridge)
            {
                list.CheckboxLabeled("  Scale RimBody Muscle Fatigue Recovery by InjuryHealingFactor", ref s.rimBodyHealingSpeedRecovery,
                    "Accelerates RimBody part-fatigue restoration for fast-healing pawns (Pow(Heal, 0.75), clamped 0.5x–3.0x).");
            }

            string combatExtras = string.Empty;
            if (locks.HasFullAuto) combatExtras += "FullAuto ";
            if (locks.HasRulesOfEngagement) combatExtras += "RulesOfEngagement ";
            if (locks.HasVCO) combatExtras += "VCO ";
            DrawCompatLockRow(list, "10. CombatIntegrations",
                string.IsNullOrEmpty(combatExtras) ? "Vanilla / Standard" : combatExtras.Trim(),
                "Rate-Capped Recoil + OffHand",
                "Auto", null);

            List<string> deflectMods = new List<string>();
            if (locks.HasRebound) deflectMods.Add("Rebound");
            if (locks.HasSupremeMelee) deflectMods.Add("SupremeMelee");
            if (locks.HasSpeculumDeflect) deflectMods.Add("Speculum");
            if (locks.HasDynamicAnimeCombat) deflectMods.Add("DAC");
            if (locks.HasInkCombat) deflectMods.Add("InkCombat");
            string deflectSummary = deflectMods.Count > 0 ? string.Join(", ", deflectMods.ToArray()) : "None";
            string deflectResolved = locks.YieldDiveSidestepToExternal
                ? "Dive Yielded + 0.5x Dodge"
                : (locks.DiminishDodgeForPostImpactDeflect
                    ? "0.5x Pre-Deflect Dodge"
                    : (locks.HasExternalDeflectMod ? "Rebound-First Clean" : "Standard"));
            DrawCompatLockRow(list, "11. ExternalDeflect",
                deflectSummary,
                deflectResolved,
                s.autoYieldToExternalCombatMods ? "Auto-Yield ON" : "Auto-Yield OFF",
                delegate() { s.autoYieldToExternalCombatMods = !s.autoYieldToExternalCombatMods; });

            if (locks.HasOverclock && locks.HasWowgagPerfPatch)
            {
                Rect warnRect = list.GetRect(22f);
                GUI.color = new Color(0.95f, 0.78f, 0.35f);
                Text.Font = GameFont.Tiny;
                Widgets.Label(new Rect(warnRect.x + 4f, warnRect.y, warnRect.width - 8f, warnRect.height),
                    "Caution: Both Overclock and WOWGAG Performance Patch are active. Disable WOWGAG Caches/Tick/Experimental tabs or use one optimizer.");
                Text.Font = GameFont.Small;
                GUI.color = Color.white;
            }

            list.Gap(8f);
            DrawSectionHeader(list, "Detected Third-Party Harmony Patch Owners");
            List<string> owners = CWTR_ModContext.HarmonyController != null
                ? CWTR_ModContext.HarmonyController.GetDetectedPatchOwnersSummary()
                : locks.DetectedHarmonyOwners;
            string ownersText = (owners != null && owners.Count > 0)
                ? string.Join("\n", owners.ToArray())
                : "(No external Harmony patch owners detected on CWTR velocity/impact/equip hooks)";
            Rect ownersRect = list.GetRect(78f);
            Widgets.DrawBoxSolid(ownersRect, new Color(0.10f, 0.11f, 0.13f, 0.75f));
            Widgets.DrawBox(ownersRect);
            Text.Font = GameFont.Tiny;
            Widgets.Label(ownersRect.ContractedBy(6f), ownersText);
            Text.Font = GameFont.Small;

            list.Gap(8f);
            Rect btnRow = list.GetRect(30f);
            float halfW = (btnRow.width - 10f) * 0.5f;
            if (Widgets.ButtonText(new Rect(btnRow.x, btnRow.y, halfW, 28f), "Run Self-Test Diagnostics"))
            {
                CWTR_SelfTestSummary sum = CWTR_DebugActions.RunSelfTestSuite(true);
                StringBuilder dlg = new StringBuilder();
                dlg.AppendLine(string.Format("Self-Test Results: {0} Passed, {1} Failed", sum.PassedCount, sum.FailedCount));
                dlg.AppendLine();
                for (int i = 0; i < sum.Lines.Count; i++)
                {
                    dlg.AppendLine(sum.Lines[i]);
                }
                Find.WindowStack.Add(new Dialog_MessageBox(dlg.ToString(), "Close", null, null, null, "CWTR Self-Test Diagnostics", false, null, null, WindowLayer.Dialog));
            }
            if (Widgets.ButtonText(new Rect(btnRow.x + halfW + 10f, btnRow.y, halfW, 28f), "Copy Diagnostics Bundle"))
            {
                CopyDiagnosticsBundleToClipboard(s, locks, owners);
            }

            list.Gap(8f);
            DrawSectionHeader(list, "Debug Logging Channels & Telemetry HUD");
            DrawDebugChannelCheckbox(list, s, CWTR_DebugChannel.Startup, "Startup (Environment & Tier-1/Tier-2 Harmony probes)");
            DrawDebugChannelCheckbox(list, s, CWTR_DebugChannel.Classifier, "Classifier (Rule matches, bitmasks, NativeSpeedTable)");
            DrawDebugChannelCheckbox(list, s, CWTR_DebugChannel.Velocity, "Velocity (CWTR_NativeSpeed & Option A speed math)");
            DrawDebugChannelCheckbox(list, s, CWTR_DebugChannel.DodgeTrace, "DodgeTrace (7-gate trace & factor breakdown per shot)");
            DrawDebugChannelCheckbox(list, s, CWTR_DebugChannel.WearAndStow, "WearAndStow (Raw wear, pre-clamp, Auto-Store transfers)");
            DrawDebugChannelCheckbox(list, s, CWTR_DebugChannel.StatCache, "StatCache (PawnCombatSnapshot hits/misses/invalidations)");
            DrawDebugChannelCheckbox(list, s, CWTR_DebugChannel.SaveLoad, "SaveLoad (FlightRegistry serialization)");
            DrawDebugChannelCheckbox(list, s, CWTR_DebugChannel.CompatProbe, "CompatProbe (Hold Back / VEF / VCO / Simple Sidearms)");

            list.Gap(4f);
            list.CheckboxLabeled("Show Dev-Mode Telemetry HUD (Requires RimWorld Dev Mode ON)", ref s.showTelemetryHud,
                "Renders a lightweight top-right overlay showing Snapshot Hit%, Tracked CWT Projectiles, and avg hook us.");

            Rect telemRow = list.GetRect(28f);
            if (Widgets.ButtonText(new Rect(telemRow.x, telemRow.y, 190f, 26f), "Clear All Debug Channels"))
            {
                s.debugChannels = CWTR_DebugChannel.None;
                SoundDefOf.Click.PlayOneShotOnCamera();
            }
            if (Widgets.ButtonText(new Rect(telemRow.x + 200f, telemRow.y, 200f, 26f), "Reset Telemetry Counters"))
            {
                CWTR_Debug.ResetTelemetry();
                SoundDefOf.Click.PlayOneShotOnCamera();
            }

            list.End();
            tabContentHeights[4] = list.CurHeight + 16f;
            Widgets.EndScrollView();
        }

        private static void DrawCompatLockRow(
            Listing_Standard list,
            string lockName,
            string triggerText,
            string resolvedText,
            string buttonText,
            Action onClick)
        {
            Rect r = list.GetRect(24f);
            Widgets.DrawAltRect(r);
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;

            float w1 = r.width * 0.22f;
            float w2 = r.width * 0.34f;
            float w3 = r.width * 0.24f;
            float w4 = r.width - (w1 + w2 + w3 + 12f);

            Widgets.Label(new Rect(r.x + 4f, r.y, w1, r.height), lockName);
            GUI.color = new Color(0.75f, 0.78f, 0.82f);
            Widgets.Label(new Rect(r.x + w1 + 4f, r.y, w2, r.height), triggerText.Truncate(w2 - 6f));
            GUI.color = new Color(0.78f, 0.94f, 0.82f);
            Widgets.Label(new Rect(r.x + w1 + w2 + 8f, r.y, w3, r.height), resolvedText.Truncate(w3 - 6f));
            GUI.color = Color.white;

            Rect btnRect = new Rect(r.x + w1 + w2 + w3 + 10f, r.y + 1f, Mathf.Max(60f, w4), r.height - 2f);
            if (onClick != null)
            {
                if (Widgets.ButtonText(btnRect, buttonText.Truncate(btnRect.width - 8f)))
                {
                    onClick();
                    SoundDefOf.Click.PlayOneShotOnCamera();
                }
            }
            else
            {
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = new Color(0.65f, 0.65f, 0.65f);
                Widgets.Label(btnRect, buttonText);
                GUI.color = Color.white;
            }

            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
        }

        private static void DrawDebugChannelCheckbox(Listing_Standard list, CWTR_Settings s, CWTR_DebugChannel ch, string label)
        {
            bool cur = (s.debugChannels & ch) != 0;
            bool next = cur;
            list.CheckboxLabeled(label, ref next);
            if (next != cur)
            {
                if (next)
                {
                    s.debugChannels |= ch;
                }
                else
                {
                    s.debugChannels &= ~ch;
                }
            }
        }

        private static void CopyDiagnosticsBundleToClipboard(CWTR_Settings s, CompatLocks locks, List<string> owners)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("=== Careful With That Rock Diagnostics Bundle ===");
            sb.AppendLine("RimWorld Version: " + VersionControl.CurrentVersionStringWithRev);
            sb.AppendLine(string.Format("SettingsGen: {0} | Schema: {1}", CWTR_ModContext.SettingsGenerationId, s.settingsSchemaVersion));
            sb.AppendLine(string.Format("Classifier Total: {0} | SlowestDetectedBulletSpeed: {1:F1} t/s | User Overrides: {2}",
                CWTR_ModContext.Classifier != null ? CWTR_ModContext.Classifier.TotalClassifiedWeapons : 0,
                CWTR_ModContext.Classifier != null ? CWTR_ModContext.Classifier.SlowestDetectedBulletSpeed : 92.0f,
                s.userWeaponOverrides != null ? s.userWeaponOverrides.Count : 0));
            sb.AppendLine(string.Format("Locks: CEActive={0}, CEStandby={1}, SpeedOwner={2}, DodgeArb={3}, ManipCD={4}, HoldBack={5}, FF={6}, Parallel={7}, Wowgag={8}",
                locks.CEActive, locks.CEStandby, locks.SpeedOwner, locks.DodgeArbitration,
                locks.ManipCooldownOwner, locks.NonLethalBridge, locks.YieldFriendlyFireToExternal, locks.ParallelSafeMode, locks.HasWowgagPerfPatch));
            sb.AppendLine(string.Format("Speed Config: Preset={0}, GlobalMult={1:F2}, Ceiling={2:F0}, MuscleSpd={3}, CapBelowBullets={4}",
                s.nativeSpeedPreset, s.globalProjectileSpeedMultiplier, s.nativeSpeedCeiling,
                s.enableMuscleProjectileSpeed, s.capPhysicalSpeedBelowFirearms));
            sb.AppendLine(string.Format("Wear & AutoStore: Wear={0} ({1:F2}x), AutoStore={2}, Scope={3}, Mode={4}, Thresh={5:P0}, Floor={6} HP, Hyst=+{7:P0}",
                s.enableWeaponWear, s.globalWearMultiplier, s.autoStoreLowHpEnabled, s.autoStoreScope,
                s.autoStoreActionMode, s.autoStoreThresholdPct, s.autoStoreMinHpFloor, s.autoStoreHysteresisPct));
            sb.AppendLine("Detected Speed Sources: " + ((locks.DetectedSpeedSources != null && locks.DetectedSpeedSources.Count > 0) ? string.Join(", ", locks.DetectedSpeedSources.ToArray()) : "none"));
            sb.AppendLine("Detected Harmony Owners: " + ((owners != null && owners.Count > 0) ? string.Join("; ", owners.ToArray()) : "none"));
            if (s.userWeaponOverrides != null && s.userWeaponOverrides.Count > 0)
            {
                sb.AppendLine("User Weapon Overrides:");
                foreach (KeyValuePair<string, WeaponClassOverride> kv in s.userWeaponOverrides)
                {
                    sb.AppendLine("  " + kv.Key + " -> " + kv.Value);
                }
            }
            GUIUtility.systemCopyBuffer = sb.ToString();
            Messages.Message("[CWTR] Diagnostics bundle copied to clipboard.", MessageTypeDefOf.PositiveEvent, false);
        }

        private static void ExportOverridesAsXmlPatch(CWTR_Settings s)
        {
            if (s.userWeaponOverrides == null || s.userWeaponOverrides.Count == 0)
            {
                Messages.Message("[CWTR] No manual weapon overrides configured to export.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
            sb.AppendLine("<Patch>");

            int count = 0;
            foreach (KeyValuePair<string, WeaponClassOverride> kv in s.userWeaponOverrides)
            {
                if (string.IsNullOrEmpty(kv.Key) || kv.Value == WeaponClassOverride.Auto)
                {
                    continue;
                }
                count++;
                bool forceIgnore = kv.Value == WeaponClassOverride.Ignored;
                CWTR_WeaponClass mappedClass = MapOverrideToClassForXml(kv.Key, kv.Value);
                string escapedDef = EscapeXml(kv.Key);

                sb.AppendLine("  <Operation Class=\"PatchOperationAddModExtension\">");
                sb.AppendLine(string.Format("    <xpath>Defs/ThingDef[defName=\"{0}\"]</xpath>", escapedDef));
                sb.AppendLine("    <value>");
                sb.AppendLine("      <li Class=\"CarefulWithThatRock.Core.CWTR_MuscleRangedExtension\">");
                sb.AppendLine(string.Format("        <weaponClass>{0}</weaponClass>", mappedClass.ToString()));
                sb.AppendLine(string.Format("        <forceIgnore>{0}</forceIgnore>", forceIgnore ? "true" : "false"));
                sb.AppendLine("      </li>");
                sb.AppendLine("    </value>");
                sb.AppendLine("  </Operation>");
            }

            sb.AppendLine("</Patch>");

            if (count == 0)
            {
                Messages.Message("[CWTR] No non-Auto weapon overrides to export.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            GUIUtility.systemCopyBuffer = sb.ToString();
            Messages.Message(string.Format("[CWTR] Copied {0} weapon override XML patches to clipboard.", count), MessageTypeDefOf.PositiveEvent, false);
        }

        private static CWTR_WeaponClass MapOverrideToClassForXml(string defName, WeaponClassOverride ov)
        {
            if (ov == WeaponClassOverride.Ignored) return CWTR_WeaponClass.Ignored;
            if (ov == WeaponClassOverride.Physical_Thrown_Explosive) return CWTR_WeaponClass.Physical_Thrown_Explosive;
            if (ov == WeaponClassOverride.Mechanical)
            {
                return defName.IndexOf("compound", StringComparison.OrdinalIgnoreCase) >= 0
                    ? CWTR_WeaponClass.Mechanical_Compound
                    : CWTR_WeaponClass.Mechanical_Standard;
            }
            if (ov == WeaponClassOverride.Firearm)
            {
                ThingDef td = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
                return (td != null && td.BaseMass >= 4.0f) ? CWTR_WeaponClass.Firearm_Heavy : CWTR_WeaponClass.Firearm_Light;
            }
            if (defName.IndexOf("greatbow", StringComparison.OrdinalIgnoreCase) >= 0 || defName.IndexOf("warbow", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return CWTR_WeaponClass.Physical_HeavyBow;
            }
            if (defName.IndexOf("sling", StringComparison.OrdinalIgnoreCase) >= 0) return CWTR_WeaponClass.Physical_Sling;
            if (defName.IndexOf("whip", StringComparison.OrdinalIgnoreCase) >= 0) return CWTR_WeaponClass.Physical_Whip;
            if (defName.IndexOf("bow", StringComparison.OrdinalIgnoreCase) >= 0) return CWTR_WeaponClass.Physical_LightBow;
            return CWTR_WeaponClass.Physical_Thrown_Reusable;
        }

        private static string EscapeXml(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            return s.Replace("&", "&amp;")
                    .Replace("<", "&lt;")
                    .Replace(">", "&gt;")
                    .Replace("\"", "&quot;")
                    .Replace("'", "&apos;");
        }

        private static void EnsureClassifierCachePopulated(ICWTR_WeaponClassifier classifier)
        {
            if (cachedSortedRecords != null && cachedRecordsGen == CWTR_ModContext.SettingsGenerationId)
            {
                return;
            }

            IList<WeaponClassificationRecord> raw = classifier.AllWeaponRecords;
            List<WeaponClassificationRecord> sorted = new List<WeaponClassificationRecord>(raw != null ? raw.Count : 0);
            HashSet<string> mods = new HashSet<string>();

            if (raw != null)
            {
                for (int i = 0; i < raw.Count; i++)
                {
                    WeaponClassificationRecord rec = raw[i];
                    if (rec == null || rec.WeaponDef == null) continue;
                    sorted.Add(rec);
                    mods.Add(string.IsNullOrEmpty(rec.SourceModName) ? "Core" : rec.SourceModName);
                }
            }

            sorted.Sort(delegate(WeaponClassificationRecord a, WeaponClassificationRecord b)
            {
                string la = !string.IsNullOrEmpty(a.WeaponDef.label) ? a.WeaponDef.LabelCap.ToString() : a.WeaponDef.defName;
                string lb = !string.IsNullOrEmpty(b.WeaponDef.label) ? b.WeaponDef.LabelCap.ToString() : b.WeaponDef.defName;
                int cmp = string.Compare(la, lb, StringComparison.OrdinalIgnoreCase);
                if (cmp != 0) return cmp;
                return string.Compare(a.WeaponDef.defName, b.WeaponDef.defName, StringComparison.OrdinalIgnoreCase);
            });

            List<string> modList = mods.OrderBy(delegate(string m) { return m; }).ToList();

            cachedSortedRecords = sorted;
            cachedModNames = modList;
            cachedRecordsGen = CWTR_ModContext.SettingsGenerationId;
        }

        private static List<WeaponClassificationRecord> GetFilteredWeapons(CWTR_Settings s)
        {
            List<WeaponClassificationRecord> result = new List<WeaponClassificationRecord>(cachedSortedRecords.Count);
            bool hasSearch = !string.IsNullOrWhiteSpace(weaponSearchQuery);
            string q = hasSearch ? weaponSearchQuery.Trim() : null;

            for (int i = 0; i < cachedSortedRecords.Count; i++)
            {
                WeaponClassificationRecord rec = cachedSortedRecords[i];
                ThingDef def = rec.WeaponDef;

                if (!string.IsNullOrEmpty(selectedModFilter))
                {
                    string m = string.IsNullOrEmpty(rec.SourceModName) ? "Core" : rec.SourceModName;
                    if (m != selectedModFilter) continue;
                }

                if (!MatchesClassFilter(rec, classFilter, s)) continue;

                if (filterBrawlerHybrid && !rec.HasTrait(WeaponTraitFlags.BrawlerHybrid)) continue;
                if (filterHitscanOrBeam && !rec.HasTrait(WeaponTraitFlags.HitscanOrBeam)) continue;
                if (filterMultiVerb && !rec.HasTrait(WeaponTraitFlags.MultiVerb)) continue;
                if (filterOneUse && !rec.HasTrait(WeaponTraitFlags.OneUse)) continue;
                if (filterUniqueRelic && !rec.IsSpecialUniqueOrPersonaDef) continue;
                if (filterVefHeavy)
                {
                    if (!rec.HasVefHeavyExt && !rec.HasTrait(WeaponTraitFlags.SuperHeavyOrWarcasket)) continue;
                }

                if (hasSearch && !MatchesWeaponSearch(rec, q)) continue;

                result.Add(rec);
            }

            return result;
        }

        private static bool MatchesClassFilter(WeaponClassificationRecord rec, ClassifierTabFilter filter, CWTR_Settings s)
        {
            switch (filter)
            {
                case ClassifierTabFilter.All:
                    return true;
                case ClassifierTabFilter.Physical:
                    return rec.WeaponClass == CWTR_WeaponClass.Physical_LightBow
                        || rec.WeaponClass == CWTR_WeaponClass.Physical_HeavyBow
                        || rec.WeaponClass == CWTR_WeaponClass.Physical_Sling
                        || rec.WeaponClass == CWTR_WeaponClass.Physical_Whip
                        || rec.WeaponClass == CWTR_WeaponClass.Physical_Thrown_Reusable
                        || rec.WeaponClass == CWTR_WeaponClass.Physical_Thrown_OneUse;
                case ClassifierTabFilter.Physical_Thrown_Explosive:
                    return rec.WeaponClass == CWTR_WeaponClass.Physical_Thrown_Explosive;
                case ClassifierTabFilter.Mechanical:
                    return rec.WeaponClass == CWTR_WeaponClass.Mechanical_Standard
                        || rec.WeaponClass == CWTR_WeaponClass.Mechanical_Compound;
                case ClassifierTabFilter.Firearm_Heavy:
                    return rec.WeaponClass == CWTR_WeaponClass.Firearm_Heavy;
                case ClassifierTabFilter.Firearm_Light:
                    return rec.WeaponClass == CWTR_WeaponClass.Firearm_Light;
                case ClassifierTabFilter.Ignored:
                    return rec.WeaponClass == CWTR_WeaponClass.Ignored;
                case ClassifierTabFilter.OverriddenOnly:
                    WeaponClassOverride ov;
                    return s.userWeaponOverrides != null
                        && s.userWeaponOverrides.TryGetValue(rec.WeaponDef.defName, out ov)
                        && ov != WeaponClassOverride.Auto;
                case ClassifierTabFilter.FallbackUncertain:
                    return rec.Confidence == ClassificationConfidence.Fallback;
                default:
                    return true;
            }
        }

        private static bool MatchesWeaponSearch(WeaponClassificationRecord rec, string query)
        {
            ThingDef def = rec.WeaponDef;
            if (!string.IsNullOrEmpty(def.label) && def.LabelCap.ToString().IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (!string.IsNullOrEmpty(def.defName) && def.defName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (!string.IsNullOrEmpty(rec.SourceModName) && rec.SourceModName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            if (def.weaponTags != null)
            {
                for (int i = 0; i < def.weaponTags.Count; i++)
                {
                    if (def.weaponTags[i] != null && def.weaponTags[i].IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0) return true;
                }
            }
            if (def.Verbs != null)
            {
                for (int i = 0; i < def.Verbs.Count; i++)
                {
                    VerbProperties vp = def.Verbs[i];
                    if (vp != null && vp.defaultProjectile != null && vp.defaultProjectile.defName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static void DrawQuickTogglePill(ref float x, float y, float width, string label, ref bool state)
        {
            Rect r = new Rect(x, y, width, 26f);
            Color prev = GUI.color;
            if (state)
            {
                GUI.color = new Color(0.55f, 0.88f, 1.0f);
            }
            if (Widgets.ButtonText(r, label))
            {
                state = !state;
                weaponScrollPos = Vector2.zero;
                SoundDefOf.Click.PlayOneShotOnCamera();
            }
            GUI.color = prev;
            x = r.xMax + 4f;
        }

        private static Color GetClassBarColor(CWTR_WeaponClass cls)
        {
            switch (cls)
            {
                case CWTR_WeaponClass.Physical_LightBow:
                case CWTR_WeaponClass.Physical_HeavyBow:
                case CWTR_WeaponClass.Physical_Sling:
                case CWTR_WeaponClass.Physical_Whip:
                case CWTR_WeaponClass.Physical_Thrown_Reusable:
                case CWTR_WeaponClass.Physical_Thrown_OneUse:
                    return new Color(0.95f, 0.78f, 0.22f); // Gold
                case CWTR_WeaponClass.Physical_Thrown_Explosive:
                    return new Color(0.95f, 0.55f, 0.16f); // Amber
                case CWTR_WeaponClass.Mechanical_Standard:
                case CWTR_WeaponClass.Mechanical_Compound:
                    return new Color(0.28f, 0.82f, 0.90f); // Cyan
                case CWTR_WeaponClass.Firearm_Heavy:
                    return new Color(0.92f, 0.42f, 0.22f); // Orange
                case CWTR_WeaponClass.Firearm_Light:
                    return new Color(0.58f, 0.68f, 0.80f); // Slate
                default:
                    return new Color(0.45f, 0.45f, 0.48f); // Gray
            }
        }

        private static string GetShortClassName(CWTR_WeaponClass cls)
        {
            switch (cls)
            {
                case CWTR_WeaponClass.Physical_LightBow: return "Phys LightBow";
                case CWTR_WeaponClass.Physical_HeavyBow: return "Phys HeavyBow";
                case CWTR_WeaponClass.Physical_Sling: return "Phys Sling";
                case CWTR_WeaponClass.Physical_Whip: return "Phys Whip";
                case CWTR_WeaponClass.Physical_Thrown_Reusable: return "Phys Thrown";
                case CWTR_WeaponClass.Physical_Thrown_OneUse: return "Phys OneUse";
                case CWTR_WeaponClass.Physical_Thrown_Explosive: return "Thrown Expl.";
                case CWTR_WeaponClass.Mechanical_Standard: return "Mech Std";
                case CWTR_WeaponClass.Mechanical_Compound: return "Mech Comp";
                case CWTR_WeaponClass.Firearm_Heavy: return "Gun Heavy";
                case CWTR_WeaponClass.Firearm_Light: return "Gun Light";
                default: return "Ignored";
            }
        }

        private static string GetClassifierTabFilterLabel(ClassifierTabFilter f)
        {
            switch (f)
            {
                case ClassifierTabFilter.All: return "Class: All";
                case ClassifierTabFilter.Physical: return "Class: Physical";
                case ClassifierTabFilter.Physical_Thrown_Explosive: return "Class: Physical_Thrown_Explosive";
                case ClassifierTabFilter.Mechanical: return "Class: Mechanical";
                case ClassifierTabFilter.Firearm_Heavy: return "Class: Firearm_Heavy";
                case ClassifierTabFilter.Firearm_Light: return "Class: Firearm_Light";
                case ClassifierTabFilter.Ignored: return "Class: Ignored";
                case ClassifierTabFilter.OverriddenOnly: return "Class: Overridden Only";
                case ClassifierTabFilter.FallbackUncertain: return "Confidence: Fallback";
                default: return f.ToString();
            }
        }

        private static string BuildDodgeTriggerSummary(CompatLocks locks)
        {
            List<string> items = new List<string>();
            if (locks.HasVEF) items.Add("VEF");
            if (locks.HasVCO) items.Add("VCO");
            if (locks.HasNudistsEvasion) items.Add("Nudist");
            if (locks.HasProjectileEvasion) items.Add("ProjEvasion");
            if (locks.HasMisstallsCombatTweaks) items.Add("Misstall");
            if (locks.HasVCR) items.Add("VCR");
            return items.Count > 0 ? string.Join(", ", items.ToArray()) : "None";
        }

        private static int CountActiveCompatLocks(CompatLocks locks)
        {
            if (locks == null) return 0;
            int n = 0;
            if (locks.CEStandby || locks.CEActive) n++;
            if (locks.SpeedOwner != SpeedOwnerMode.CWTR_NativeSpeed) n++;
            if (locks.DodgeArbitration != DodgeArbitrationMode.Full) n++;
            if (locks.ManipCooldownOwner != ManipCooldownOwnerMode.CWTR_Full) n++;
            if (locks.HasVEF) n++;
            if (locks.HasHoldBack) n++;
            if (locks.YieldFriendlyFireToExternal) n++;
            if (locks.HasOverclock) n++;
            if (locks.HasWowgagPerfPatch) n++;
            if (locks.HasRimBody) n++;
            if (locks.HasFullAuto) n++;
            if (locks.HasRulesOfEngagement) n++;
            if (locks.HasExternalDeflectMod) n++;
            return n;
        }

        private static string GetActivePresetSummary(CWTR_Settings s)
        {
            if (s.nativeSpeedPreset == NativeSpeedPreset.VanillaNative && !s.enableWeaponWear)
            {
                return "Vanilla+ Minimal (No Wear)";
            }
            if (s.globalWearMultiplier <= 0.25f && !s.enablePulledMuscleInjury)
            {
                return "Prolonged Combat / Low Wear";
            }
            if (s.enableRealismExertionHediff && s.globalScalingIntensity >= 1.2f)
            {
                return "Hardcore Realism";
            }
            if (!s.capPhysicalSpeedBelowFirearms && s.autoStoreScope == AutoStoreScope.HighQualityAndSpecial)
            {
                return "Super-Pawn Friendly";
            }
            return "CWTR Balanced (Default)";
        }

        private static void ResetCurrentTab(CWTR_Settings s, int tab)
        {
            CWTR_Settings def = new CWTR_Settings();
            if (tab == 0)
            {
                s.enableCombatScaling = def.enableCombatScaling;
                s.bowScalingModel = def.bowScalingModel;
                s.capLightThrownDamage = def.capLightThrownDamage;
                s.lightThrownMaxMassKg = def.lightThrownMaxMassKg;
                s.lightThrownDamageCap = def.lightThrownDamageCap;
                s.enableHeavyFirearmHandling = def.enableHeavyFirearmHandling;
                s.exemptMechanoidsFromHeavyGunPenalty = def.exemptMechanoidsFromHeavyGunPenalty;
                s.enableHeavyRecoilStrain = def.enableHeavyRecoilStrain;
                s.recoilStrainMultiplier = def.recoilStrainMultiplier;
                s.maxRecoilStrainPerSecond = def.maxRecoilStrainPerSecond;
                s.enableFiringModes = def.enableFiringModes;
                s.enableRealismExertionHediff = def.enableRealismExertionHediff;
                s.enablePulledMuscleInjury = def.enablePulledMuscleInjury;
                s.showPulledMuscleMote = def.showPulledMuscleMote;
                s.globalScalingIntensity = def.globalScalingIntensity;
                s.enableCompoundBowLightScaling = def.enableCompoundBowLightScaling;
                s.scaleExplosiveBowDamage = def.scaleExplosiveBowDamage;
                s.heavyFirearmMinMassKg = def.heavyFirearmMinMassKg;
                s.heavyFirearmFullScaleMassKg = def.heavyFirearmFullScaleMassKg;
                s.holdBackBridgeMode = def.holdBackBridgeMode;
                s.manipSoftCap = def.manipSoftCap;
                s.manipSoftSlope = def.manipSoftSlope;
                s.manipHardCap = def.manipHardCap;
                s.meleeDmgSoftCap = def.meleeDmgSoftCap;
                s.meleeDmgSoftSlope = def.meleeDmgSoftSlope;
                s.meleeDmgHardCap = def.meleeDmgHardCap;
                s.dmgApClampMin = def.dmgApClampMin;
                s.dmgApClampMax = def.dmgApClampMax;
                s.rangeClampMin = def.rangeClampMin;
                s.rangeClampMax = def.rangeClampMax;
                s.speedClampMin = def.speedClampMin;
                s.speedClampMax = def.speedClampMax;
            }
            else if (tab == 1)
            {
                s.enableWeaponWear = def.enableWeaponWear;
                s.globalWearMultiplier = def.globalWearMultiplier;
                s.mechanicalWearScalar = def.mechanicalWearScalar;
                s.maxRawWearPerShot = def.maxRawWearPerShot;
                s.baseWearBow = def.baseWearBow;
                s.baseWearWhip = def.baseWearWhip;
                s.baseWearThrown = def.baseWearThrown;
                s.baseWearMechanical = def.baseWearMechanical;
                s.autoStoreLowHpEnabled = def.autoStoreLowHpEnabled;
                s.autoStoreScope = def.autoStoreScope;
                s.autoStorePlayerFactionOnly = def.autoStorePlayerFactionOnly;
                s.includePlayerAlliesGuests = def.includePlayerAlliesGuests;
                s.autoStoreThresholdPct = def.autoStoreThresholdPct;
                s.autoStoreMinHpFloor = def.autoStoreMinHpFloor;
                s.autoStoreHysteresisPct = def.autoStoreHysteresisPct;
                s.autoStoreActionMode = def.autoStoreActionMode;
                s.protectVEFHeavyUniqueFirearms = def.protectVEFHeavyUniqueFirearms;
                s.autoStoreCautionMessage = def.autoStoreCautionMessage;
                s.lowDurabilityWarningThresholdPct = def.lowDurabilityWarningThresholdPct;
            }
            else if (tab == 2)
            {
                s.speedOwnerOverride = def.speedOwnerOverride;
                s.enableSpeedModule = def.enableSpeedModule;
                s.nativeSpeedPreset = def.nativeSpeedPreset;
                s.globalProjectileSpeedMultiplier = def.globalProjectileSpeedMultiplier;
                s.nativeSpeedCeiling = def.nativeSpeedCeiling;
                s.customSpeedThrown = def.customSpeedThrown;
                s.customSpeedArrows = def.customSpeedArrows;
                s.customSpeedBullets = def.customSpeedBullets;
                s.customSpeedEnergy = def.customSpeedEnergy;
                s.enableMuscleProjectileSpeed = def.enableMuscleProjectileSpeed;
                s.capPhysicalSpeedBelowFirearms = def.capPhysicalSpeedBelowFirearms;
                s.bowSpeedCapMin = def.bowSpeedCapMin;
                s.bowSpeedCapMax = def.bowSpeedCapMax;
                s.thrownSpeedCapMin = def.thrownSpeedCapMin;
                s.thrownSpeedCapMax = def.thrownSpeedCapMax;
                s.whipSpeedCapMin = def.whipSpeedCapMin;
                s.whipSpeedCapMax = def.whipSpeedCapMax;
                s.thrownSpeedCeiling = def.thrownSpeedCeiling;
                s.enableProjectileDodging = def.enableProjectileDodging;
                s.baseDodgeChance = def.baseDodgeChance;
                s.maxDodgeChance = def.maxDodgeChance;
                s.undodgeableVelocityThreshold = def.undodgeableVelocityThreshold;
                s.useSightAwareness = def.useSightAwareness;
                s.sightFloor = def.sightFloor;
                s.sightCap = def.sightCap;
                s.burstFatigueDecay = def.burstFatigueDecay;
                s.friendlyFireDodgeBonus = def.friendlyFireDodgeBonus;
                s.allowShamblersToDodge = def.allowShamblersToDodge;
                s.lowImpactPatchPriority = def.lowImpactPatchPriority;
                s.shieldResolvesBeforeDodge = def.shieldResolvesBeforeDodge;
                s.showDodgedFloatingText = def.showDodgedFloatingText;
                s.playDodgeMissSound = def.playDodgeMissSound;
                s.enableExplosiveDiveDodge = def.enableExplosiveDiveDodge;
                s.protectDraftedCoverFromAutoDive = def.protectDraftedCoverFromAutoDive;
            }
            else if (tab == 3)
            {
                if (s.userWeaponOverrides != null)
                {
                    s.userWeaponOverrides.Clear();
                }
                s.ignoreFallbackModdedWeapons = false;
                weaponSearchQuery = string.Empty;
                selectedModFilter = null;
                classFilter = ClassifierTabFilter.All;
                filterBrawlerHybrid = false;
                filterHitscanOrBeam = false;
                filterMultiVerb = false;
                filterVefHeavy = false;
                filterOneUse = false;
                filterUniqueRelic = false;
                weaponScrollPos = Vector2.zero;
            }
            else if (tab == 4)
            {
                s.enableCEBridge = def.enableCEBridge;
                s.enableRimBodyBridge = def.enableRimBodyBridge;
                s.rimBodyHealingSpeedRecovery = def.rimBodyHealingSpeedRecovery;
                s.autoDodgeArbitration = def.autoDodgeArbitration;
                s.dodgeArbitrationOverride = def.dodgeArbitrationOverride;
                s.suppressManipCooldownIfExternalActive = def.suppressManipCooldownIfExternalActive;
                s.syncNonLethalWithHoldBack = def.syncNonLethalWithHoldBack;
                s.autoYieldToExternalCombatMods = def.autoYieldToExternalCombatMods;
                s.debugChannels = def.debugChannels;
                s.showTelemetryHud = def.showTelemetryHud;
            }
        }

        private static void DrawSectionHeader(Listing_Standard list, string title)
        {
            Text.Font = GameFont.Small;
            GUI.color = new Color(0.85f, 0.92f, 1.0f);
            list.Label(title);
            GUI.color = Color.white;
            list.GapLine(6f);
        }

        private static float DrawFloatSliderWithTextRow(
            Listing_Standard list,
            string key,
            string label,
            float value,
            float min,
            float max,
            float roundTo,
            string unit)
        {
            Rect r = list.GetRect(26f);
            float labelW = r.width * 0.46f;
            float unitW = 28f;
            float textW = 72f;
            float sliderW = r.width - labelW - textW - unitW - 14f;

            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(new Rect(r.x, r.y, labelW, r.height), label);
            Text.Anchor = TextAnchor.UpperLeft;

            Rect sliderRect = new Rect(r.x + labelW + 4f, r.y + 3f, sliderW, 20f);
            float slidVal = Widgets.HorizontalSlider(sliderRect, value, min, max, false, null, null, null, roundTo);

            SliderTextState st;
            if (!sliderBuffers.TryGetValue(key, out st))
            {
                st = new SliderTextState();
                st.LastSyncedValue = value;
                st.Buffer = value.ToString("0.##");
                sliderBuffers[key] = st;
            }
            if (Math.Abs(slidVal - value) > 0.0001f || Math.Abs(value - st.LastSyncedValue) > 0.0001f)
            {
                float targetVal = Math.Abs(slidVal - value) > 0.0001f ? slidVal : value;
                st.LastSyncedValue = targetVal;
                st.Buffer = targetVal.ToString("0.##");
            }

            float parsedVal = slidVal;
            Rect textRect = new Rect(sliderRect.xMax + 6f, r.y + 1f, textW, 24f);
            Widgets.TextFieldNumeric<float>(textRect, ref parsedVal, ref st.Buffer, min, max);
            if (Math.Abs(parsedVal - st.LastSyncedValue) > 0.0001f)
            {
                st.LastSyncedValue = parsedVal;
            }

            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(new Rect(textRect.xMax + 4f, r.y, unitW, r.height), unit ?? string.Empty);
            Text.Anchor = TextAnchor.UpperLeft;

            return CWTR_Math.Clamp(parsedVal, min, max);
        }

        private static float DrawFloatSliderRow(
            Listing_Standard list,
            string label,
            float value,
            float min,
            float max,
            float roundTo,
            string valueFormat)
        {
            Rect r = list.GetRect(26f);
            float labelW = r.width * 0.50f;
            float valW = 86f;
            float sliderW = r.width - labelW - valW - 10f;

            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(new Rect(r.x, r.y, labelW, r.height), label);
            Text.Anchor = TextAnchor.MiddleRight;
            Widgets.Label(new Rect(r.x + labelW + 4f, r.y, valW, r.height), string.Format(valueFormat, value));
            Text.Anchor = TextAnchor.UpperLeft;

            Rect sliderRect = new Rect(r.x + labelW + valW + 10f, r.y + 3f, sliderW, 20f);
            float next = Widgets.HorizontalSlider(sliderRect, value, min, max, false, null, null, null, roundTo);
            return Mathf.Clamp(next, min, max);
        }

        private static string SafeTranslate(string key, string fallback)
        {
            if (LanguageDatabase.activeLanguage != null && key.CanTranslate())
            {
                return key.Translate();
            }
            return fallback;
        }
    }
}
