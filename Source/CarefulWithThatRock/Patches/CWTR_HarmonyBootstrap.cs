using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using HarmonyLib;
using RimWorld;
using Verse;
using CarefulWithThatRock.Core;
using CarefulWithThatRock.Runtime;

namespace CarefulWithThatRock.Patches
{
    public sealed class CWTR_HarmonyController : ICWTR_HarmonyController
    {
        private readonly object _patchSync = new object();
        private bool _speedTilesPatched;

        public CWTR_HarmonyController()
        {
        }

        public void ApplyOrRefreshDynamicPatches(CompatLocks locks)
        {
            Harmony harmony = CWTR_HarmonyBootstrap.HarmonyInstance;
            if (harmony == null)
            {
                return;
            }

            CompatLocks safeLocks = locks ?? CWTR_ModContext.Locks;
            bool wantNativeSpeed = safeLocks != null
                && !safeLocks.CEStandby
                && safeLocks.SpeedOwner == SpeedOwnerMode.CWTR_NativeSpeed;

            MethodInfo targetGetter = AccessTools.PropertyGetter(typeof(ProjectileProperties), "SpeedTilesPerTick");
            MethodInfo postfixMethod = AccessTools.Method(typeof(Patch_ProjectileVelocity), "SpeedTilesPerTick_Postfix");

            lock (_patchSync)
            {
                if (targetGetter != null && postfixMethod != null)
                {
                    bool currentlyPatched = HasOwnerPatch(targetGetter, CWTR_HarmonyBootstrap.HarmonyId);
                    if (wantNativeSpeed)
                    {
                        if (!currentlyPatched)
                        {
                            harmony.Patch(targetGetter, null, new HarmonyMethod(postfixMethod));
                        }
                        _speedTilesPatched = true;
                    }
                    else
                    {
                        if (currentlyPatched || _speedTilesPatched)
                        {
                            harmony.Unpatch(targetGetter, HarmonyPatchType.Postfix, CWTR_HarmonyBootstrap.HarmonyId);
                        }
                        _speedTilesPatched = false;
                    }
                }

                CWTR_Settings settings = CWTR_ModContext.Settings;
                if (safeLocks != null && !safeLocks.CEStandby && settings != null)
                {
                    Patch_ProjectileImpactDodge.RefreshImpactPriority(harmony, settings);
                }
            }
        }

        public List<string> GetDetectedPatchOwnersSummary()
        {
            List<string> summary = new List<string>();

            MethodInfo mSpeedProp = AccessTools.PropertyGetter(typeof(ProjectileProperties), "SpeedTilesPerTick");
            MethodInfo mStartTicks = AccessTools.PropertyGetter(typeof(Projectile), "StartingTicksToImpact");
            MethodInfo mProjImpact = AccessTools.Method(typeof(Projectile), "Impact", new Type[] { typeof(Thing), typeof(bool) });
            MethodInfo mBulletImpact = AccessTools.Method(typeof(Bullet), "Impact", new Type[] { typeof(Thing), typeof(bool) });
            MethodInfo mCanEquip = AccessTools.Method(
                typeof(EquipmentUtility),
                "CanEquip",
                new Type[] { typeof(Thing), typeof(Pawn), typeof(string).MakeByRefType(), typeof(bool) });

            summary.Add(FormatMethodOwners("ProjectileProperties.SpeedTilesPerTick", mSpeedProp));
            summary.Add(FormatMethodOwners("Projectile.StartingTicksToImpact", mStartTicks));
            summary.Add(FormatMethodOwners("Projectile.Impact", mProjImpact));
            summary.Add(FormatMethodOwners("Bullet.Impact", mBulletImpact));
            summary.Add(FormatMethodOwners("EquipmentUtility.CanEquip", mCanEquip));

            return summary;
        }

        private static string FormatMethodOwners(string displayName, MethodBase method)
        {
            if (method == null)
            {
                return displayName + ": <method not found>";
            }

            HarmonyLib.Patches info = Harmony.GetPatchInfo(method);
            if (info == null)
            {
                return displayName + ": None";
            }

            List<string> externalEntries = new List<string>();
            bool cwtrPresent = false;

            CollectPatchOwners("Prefix", info.Prefixes, externalEntries, ref cwtrPresent);
            CollectPatchOwners("Postfix", info.Postfixes, externalEntries, ref cwtrPresent);
            CollectPatchOwners("Transpiler", info.Transpilers, externalEntries, ref cwtrPresent);
            CollectPatchOwners("Finalizer", info.Finalizers, externalEntries, ref cwtrPresent);

            if (externalEntries.Count == 0)
            {
                return cwtrPresent
                    ? displayName + ": None external (CWTR active)"
                    : displayName + ": None";
            }

            StringBuilder sb = new StringBuilder();
            sb.Append(displayName);
            sb.Append(": ");
            for (int i = 0; i < externalEntries.Count; i++)
            {
                if (i > 0)
                {
                    sb.Append(", ");
                }
                sb.Append(externalEntries[i]);
            }
            if (cwtrPresent)
            {
                sb.Append(" (+ CWTR)");
            }
            return sb.ToString();
        }

        private static void CollectPatchOwners(
            string kind,
            IEnumerable<Patch> patches,
            List<string> externalEntries,
            ref bool cwtrPresent)
        {
            if (patches == null)
            {
                return;
            }
            foreach (Patch p in patches)
            {
                if (p == null || string.IsNullOrEmpty(p.owner))
                {
                    continue;
                }
                if (string.Equals(p.owner, CWTR_HarmonyBootstrap.HarmonyId, StringComparison.OrdinalIgnoreCase))
                {
                    cwtrPresent = true;
                }
                else
                {
                    string entry = string.Format("[{0}] {1}", kind, p.owner);
                    if (!externalEntries.Contains(entry))
                    {
                        externalEntries.Add(entry);
                    }
                }
            }
        }

        private static bool HasOwnerPatch(MethodBase method, string ownerId)
        {
            if (method == null)
            {
                return false;
            }
            HarmonyLib.Patches info = Harmony.GetPatchInfo(method);
            if (info == null || info.Postfixes == null)
            {
                return false;
            }
            foreach (Patch p in info.Postfixes)
            {
                if (p != null && string.Equals(p.owner, ownerId, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }
    }

    [StaticConstructorOnStartup]
    public static class CWTR_HarmonyBootstrap
    {
        public const string HarmonyId = "null.carefulwiththatrock";

        private static readonly Harmony _harmony;

        public static Harmony HarmonyInstance
        {
            get { return _harmony; }
        }

        static CWTR_HarmonyBootstrap()
        {
            try
            {
                CWTR_Settings settings = CWTR_ModContext.Settings;
                if (settings == null)
                {
                    settings = new CWTR_Settings();
                    CWTR_ModContext.Settings = settings;
                }

                if (CWTR_ModContext.Classifier == null)
                {
                    CWTR_ModContext.Classifier = new CWTR_WeaponClassifier();
                }
                if (CWTR_ModContext.Snapshots == null)
                {
                    CWTR_ModContext.Snapshots = new CWTR_PawnSnapshotCache();
                }
                if (CWTR_ModContext.AutoStore == null)
                {
                    CWTR_ModContext.AutoStore = new CWTR_AutoStoreUtility();
                }
                if (CWTR_ModContext.FlightRegistry == null)
                {
                    CWTR_ModContext.FlightRegistry = new CWTR_FlightRegistry();
                }

                CWTR_HarmonyController controller = new CWTR_HarmonyController();
                CWTR_ModContext.HarmonyController = controller;

                CompatLocks locks = CWTR_CompatEnvironment.ProbeTier1(settings);
                CWTR_ModContext.Locks = locks;

                if (locks.CEStandby)
                {
                    Verse.Log.Message("[CWTR] Combat Extended detected and CE Bridge disabled; staying in CE_Standby (vanilla ballistic/stat patches skipped).");
                    return;
                }

                _harmony = new Harmony(HarmonyId);

                Patch_ProjectileVelocity.ApplyPatches(_harmony);
                Patch_ProjectileImpactDodge.ApplyPatches(_harmony, settings);
                Patch_VerbAndEquipment.ApplyPatches(_harmony);

                CWTR_ModContext.Classifier.RebuildAll(settings, locks);
                controller.ApplyOrRefreshDynamicPatches(locks);

                if (CWTR_Debug.Enabled(CWTR_DebugChannel.Startup))
                {
                    CWTR_Debug.Log(
                        CWTR_DebugChannel.Startup,
                        string.Format(
                            "Startup Tier-1 complete: SpeedOwner={0}, Classified={1}",
                            locks.SpeedOwner,
                            CWTR_ModContext.Classifier.TotalClassifiedWeapons));
                }

                LongEventHandler.ExecuteWhenFinished(delegate
                {
                    try
                    {
                        CWTR_Settings curSettings = CWTR_ModContext.Settings ?? new CWTR_Settings();
                        CompatLocks curLocks = CWTR_ModContext.Locks ?? CWTR_CompatEnvironment.ProbeTier1(curSettings);
                        CWTR_ModContext.Locks = curLocks;

                        if (curLocks.CEStandby)
                        {
                            return;
                        }

                        SpeedOwnerMode prevSpeedOwner = curLocks.SpeedOwner;
                        CWTR_CompatEnvironment.ProbeTier2HarmonyPatches(curLocks, curSettings);

                        if (curLocks.SpeedOwner != prevSpeedOwner && CWTR_ModContext.Classifier != null)
                        {
                            CWTR_ModContext.Classifier.RebuildAll(curSettings, curLocks);
                        }

                        if (CWTR_ModContext.HarmonyController != null)
                        {
                            CWTR_ModContext.HarmonyController.ApplyOrRefreshDynamicPatches(curLocks);
                        }

                        if (curLocks.HasRimBody)
                        {
                            CWTR_RimBodyBridge.ApplyHarmonyPatch(_harmony);
                        }

                        if (CWTR_Debug.Enabled(CWTR_DebugChannel.Startup))
                        {
                            string owners = (curLocks.DetectedHarmonyOwners != null && curLocks.DetectedHarmonyOwners.Count > 0)
                                ? string.Join(", ", curLocks.DetectedHarmonyOwners.ToArray())
                                : "None";
                            CWTR_Debug.Log(
                                CWTR_DebugChannel.Startup,
                                string.Format(
                                    "Tier-2 ExecuteWhenFinished complete: SpeedOwner={0}, Tier2Patch={1}, DodgeArb={2}, ManipOwner={3}, Classified={4}, Owners=[{5}]",
                                    curLocks.SpeedOwner,
                                    curLocks.Tier2HarmonySpeedPatchFound,
                                    curLocks.DodgeArbitration,
                                    curLocks.ManipCooldownOwner,
                                    CWTR_ModContext.Classifier != null ? CWTR_ModContext.Classifier.TotalClassifiedWeapons : 0,
                                    owners));
                        }

                        if (curLocks.HasWowgagPerfPatch && CWTR_Debug.Enabled(CWTR_DebugChannel.CompatProbe))
                        {
                            CWTR_Debug.Log(
                                CWTR_DebugChannel.CompatProbe,
                                "WOWGAG Performance Patch detected (wowgag.guiperformancepatch): ParallelSafeMode=ON, sub-Harmony allowlist active, main-thread inspect/gizmo UI cache sync enabled.");
                        }
                    }
                    catch (Exception ex)
                    {
                        CWTR_Debug.LogErrorOnce("CWTR Tier-2 ExecuteWhenFinished error: " + ex.Message, 8920002);
                    }
                });
            }
            catch (Exception ex)
            {
                CWTR_Debug.LogErrorOnce("CWTR HarmonyBootstrap fatal init error: " + ex.Message, 8920001);
            }
        }
    }
}
