using System.Threading;
using Verse;

namespace CarefulWithThatRock.Core
{
    public static class CWTR_Debug
    {
        public static long SnapshotHits;
        public static long SnapshotMisses;
        public static int ActiveTrackedProjectiles;
        public static long NativeOnlyShotCount;
        public static long TotalHookStopwatchTicks;
        public static long TotalHookCalls;

        public static bool Enabled(CWTR_DebugChannel channel)
        {
            CWTR_Settings settings = CWTR_ModContext.Settings;
            if (settings == null)
            {
                return false;
            }
            return (settings.debugChannels & channel) != 0;
        }

        public static void Log(CWTR_DebugChannel channel, string message)
        {
            if (!Enabled(channel))
            {
                return;
            }
            Verse.Log.Message(string.Format("[CWTR:{0}] {1}", channel.ToString(), message));
        }

        public static void LogWarning(CWTR_DebugChannel channel, string message)
        {
            if (!Enabled(channel))
            {
                return;
            }
            Verse.Log.Warning(string.Format("[CWTR:{0}] {1}", channel.ToString(), message));
        }

        public static void LogErrorOnce(string message, int key)
        {
            Verse.Log.ErrorOnce("[CWTR] " + message, key);
        }

        public static void RecordSnapshotHit()
        {
            Interlocked.Increment(ref SnapshotHits);
        }

        public static void RecordSnapshotMiss()
        {
            Interlocked.Increment(ref SnapshotMisses);
        }

        public static void IncrementTrackedProjectiles()
        {
            Interlocked.Increment(ref ActiveTrackedProjectiles);
        }

        public static void DecrementTrackedProjectiles()
        {
            int cur = Interlocked.Decrement(ref ActiveTrackedProjectiles);
            if (cur < 0)
            {
                Interlocked.Exchange(ref ActiveTrackedProjectiles, 0);
            }
        }

        public static void SetTrackedProjectiles(int count)
        {
            Interlocked.Exchange(ref ActiveTrackedProjectiles, count < 0 ? 0 : count);
        }

        public static void RecordNativeOnlyShot()
        {
            Interlocked.Increment(ref NativeOnlyShotCount);
        }

        public static void RecordHookTiming(long elapsedTicks)
        {
            Interlocked.Add(ref TotalHookStopwatchTicks, elapsedTicks);
            Interlocked.Increment(ref TotalHookCalls);
        }

        public static void ResetTelemetry()
        {
            Interlocked.Exchange(ref SnapshotHits, 0);
            Interlocked.Exchange(ref SnapshotMisses, 0);
            Interlocked.Exchange(ref NativeOnlyShotCount, 0);
            Interlocked.Exchange(ref TotalHookStopwatchTicks, 0);
            Interlocked.Exchange(ref TotalHookCalls, 0);
        }
    }
}
