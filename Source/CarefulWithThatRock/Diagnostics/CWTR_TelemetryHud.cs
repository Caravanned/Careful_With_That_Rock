using System.Diagnostics;
using System.Threading;
using CarefulWithThatRock.Core;
using UnityEngine;
using Verse;

namespace CarefulWithThatRock.Diagnostics
{
    /// <summary>
    /// Zero-tick GameComponent rendering a minimal top-right Dev-Mode Telemetry HUD
    /// when Prefs.DevMode and settings.showTelemetryHud are both enabled.
    /// </summary>
    public sealed class CWTR_TelemetryHud : GameComponent
    {
        public CWTR_TelemetryHud()
        {
        }

        public CWTR_TelemetryHud(Game game)
        {
        }

        public override void GameComponentOnGUI()
        {
            if (!Prefs.DevMode)
            {
                return;
            }

            CWTR_Settings settings = CWTR_ModContext.Settings;
            if (settings == null || !settings.showTelemetryHud)
            {
                return;
            }

            long hits = Interlocked.Read(ref CWTR_Debug.SnapshotHits);
            long misses = Interlocked.Read(ref CWTR_Debug.SnapshotMisses);
            long total = hits + misses;
            float hitPct = total > 0 ? ((float)hits * 100.0f / (float)total) : 100.0f;

            int trackedProj = Volatile.Read(ref CWTR_Debug.ActiveTrackedProjectiles);
            long nativeOnly = Interlocked.Read(ref CWTR_Debug.NativeOnlyShotCount);
            long swTicks = Interlocked.Read(ref CWTR_Debug.TotalHookStopwatchTicks);
            long hookCalls = Interlocked.Read(ref CWTR_Debug.TotalHookCalls);
            double avgUs = hookCalls > 0
                ? ((double)swTicks * 1000000.0 / (double)Stopwatch.Frequency) / (double)hookCalls
                : 0.0;

            CompatLocks locks = CWTR_ModContext.Locks;
            string ownerText = locks != null ? locks.SpeedOwner.ToString() : "Uninitialized";
            if (locks != null && locks.CEStandby)
            {
                ownerText = "CE_Standby";
            }

            float width = 350.0f;
            float height = 56.0f;
            float x = Verse.UI.screenWidth - width - 14.0f;
            float y = 8.0f;
            Rect pillRect = new Rect(x, y, width, height);

            GameFont prevFont = Text.Font;
            TextAnchor prevAnchor = Text.Anchor;
            Color prevColor = GUI.color;

            Widgets.DrawBoxSolid(pillRect, new Color(0.08f, 0.10f, 0.12f, 0.82f));
            GUI.color = new Color(0.35f, 0.65f, 0.78f, 0.85f);
            Widgets.DrawBox(pillRect, 1);
            GUI.color = Color.white;

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.UpperLeft;

            Rect inner = pillRect.ContractedBy(6.0f);
            string line1 = string.Format("CWTR HUD | {0} | CWT Proj: {1}", ownerText, trackedProj);
            string line2 = string.Format("Snapshot Hit: {0:F1}% ({1}/{2}) | Native: {3} | Avg: {4:F2} us",
                hitPct, hits, total, nativeOnly, avgUs);

            Widgets.Label(new Rect(inner.x, inner.y, inner.width, 20.0f), line1);
            GUI.color = new Color(0.82f, 0.90f, 0.95f, 1.0f);
            Widgets.Label(new Rect(inner.x, inner.y + 20.0f, inner.width, 20.0f), line2);

            Text.Font = prevFont;
            Text.Anchor = prevAnchor;
            GUI.color = prevColor;
        }
    }
}
