using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;
using CarefulWithThatRock.Core;

namespace CarefulWithThatRock.Runtime
{
    /// <summary>
    /// Reflection-friendly combat hook bridge so Careful With That Stick can intercept
    /// projectiles (Unarmed Catch / Superhuman Forearm Glance) and contribute Guarded dodge bonuses
    /// directly inside CWTR's Projectile.Impact Prefix without duplicate Harmony patches.
    /// </summary>
    public static class CWTR_CompanionCombatBridge
    {
        private static Func<Projectile, Pawn, float, bool, int> _interceptor;
        private static Func<Pawn, float, float> _dodgeBonusProvider;

        public static bool IsInterceptorRegistered
        {
            get { return _interceptor != null; }
        }

        public static void RegisterProjectileInterceptor(
            Func<Projectile, Pawn, float, bool, int> interceptor,
            Func<Pawn, float, float> dodgeBonusProvider)
        {
            _interceptor = interceptor;
            _dodgeBonusProvider = dodgeBonusProvider;
        }

        public static int TryIntercept(Projectile proj, Pawn defender, float effectiveSpeed, bool isExplosive)
        {
            if (_interceptor == null || proj == null || defender == null)
            {
                return 0;
            }
            try
            {
                return _interceptor(proj, defender, effectiveSpeed, isExplosive);
            }
            catch
            {
                return 0;
            }
        }

        public static float GetExtraDodgeBonus(Pawn defender, float effectiveSpeed)
        {
            if (_dodgeBonusProvider == null || defender == null)
            {
                return 0.0f;
            }
            try
            {
                float bonus = _dodgeBonusProvider(defender, effectiveSpeed);
                if (float.IsNaN(bonus) || float.IsInfinity(bonus) || bonus <= 0.0f)
                {
                    return 0.0f;
                }
                return bonus;
            }
            catch
            {
                return 0.0f;
            }
        }
    }

    /// <summary>
    /// Performs O(3) clear-line explosive dive dodges (1-3 tiles scaled by MoveSpeed)
    /// and 1-tile slow-projectile sidesteps with doorway/cover protection and 180-tick cooldown.
    /// </summary>
    public static class CWTR_DiveDodgeUtility
    {
        private const int DiveCooldownTicks = 180;
        private const int PostDiveStaggerTicks = 30;

        public static bool TryExecuteSidestepOrDive(
            Pawn pawn,
            IntVec3 threatCell,
            bool isExplosive,
            CWTR_Settings settings,
            ICWTR_PawnSnapshotCache snapshots,
            SnapshotPayload snap,
            int currentTick)
        {
            if (settings == null || !settings.enableExplosiveDiveDodge || pawn == null || snap == null)
            {
                return false;
            }
            CompatLocks locks = CWTR_ModContext.Locks;
            if (locks != null && locks.YieldDiveSidestepToExternal)
            {
                return false;
            }
            if (!pawn.Spawned || pawn.Map == null || pawn.Dead || pawn.Downed || !snap.CanAttemptDodge)
            {
                return false;
            }
            if (snapshots != null)
            {
                int lastDive = snapshots.GetLastDiveTick(pawn);
                if (currentTick >= lastDive && (currentTick - lastDive) < DiveCooldownTicks)
                {
                    return false;
                }
            }

            Map map = pawn.Map;
            IntVec3 origin = pawn.Position;

            if (settings.protectDraftedCoverFromAutoDive && pawn.Drafted)
            {
                if (origin.GetDoor(map) != null)
                {
                    return false;
                }
                if (!isExplosive && snapshots != null && snapshots.GetCachedBracedInCover(pawn, currentTick))
                {
                    return false;
                }
            }

            int maxSteps = CWTR_Math.ComputeExplosiveDiveMaxSteps(snap.RawMoveSpeed);
            if (!isExplosive && maxSteps > 1)
            {
                maxSteps = 1;
            }
            if (maxSteps <= 0)
            {
                return false;
            }

            int currentDistSq = (origin - threatCell).LengthHorizontalSquared;
            IntVec3[] dirs = GenAdj.AdjacentCells;
            IntVec3 bestCell = IntVec3.Invalid;
            int bestScore = int.MinValue;

            for (int d = 0; d < dirs.Length; d++)
            {
                IntVec3 stepDir = dirs[d];
                IntVec3 furthestValid = IntVec3.Invalid;

                for (int step = 1; step <= maxSteps; step++)
                {
                    IntVec3 c = origin + new IntVec3(stepDir.x * step, 0, stepDir.z * step);
                    if (!c.InBounds(map) || !c.Standable(map) || c.Impassable(map))
                    {
                        break;
                    }
                    Building_Door door = c.GetDoor(map);
                    if (door != null && !door.Open)
                    {
                        break;
                    }
                    if (c.GetFirstPawn(map) != null || FireUtility.ContainsStaticFire(c, map))
                    {
                        continue;
                    }
                    furthestValid = c;
                }

                if (!furthestValid.IsValid)
                {
                    continue;
                }

                int newDistSq = (furthestValid - threatCell).LengthHorizontalSquared;
                if (isExplosive && newDistSq <= currentDistSq)
                {
                    continue;
                }

                int stepsTaken = Math.Max(Math.Abs(furthestValid.x - origin.x), Math.Abs(furthestValid.z - origin.z));
                int score = (newDistSq * 10) + stepsTaken;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestCell = furthestValid;
                }
            }

            if (!bestCell.IsValid)
            {
                return false;
            }

            pawn.Position = bestCell;
            if (pawn.pather != null)
            {
                pawn.pather.StopDead();
            }
            if (pawn.stances != null && pawn.stances.stagger != null)
            {
                pawn.stances.stagger.StaggerFor(PostDiveStaggerTicks);
            }
            if (snapshots != null)
            {
                snapshots.SetLastDiveTick(pawn, currentTick);
            }

            if (settings.enableRealismExertionHediff && snap.FleshyManipulationLimbRatio > 0.001f)
            {
                CWTR_MuscleStrainUtility.ApplyBatchedStrainAndMaybePullMuscle(
                    pawn,
                    0.03f * snap.FleshyManipulationLimbRatio,
                    currentTick,
                    settings,
                    snap);
            }

            if (settings.showDodgedFloatingText)
            {
                string mote = SafeTranslate("CWTR_DivedMote", "Dived!");
                MoteMaker.ThrowText(pawn.DrawPos, map, mote, 1.9f);
            }
            if (settings.playDodgeMissSound && SoundDefOf.Pawn_Melee_Punch_Miss != null)
            {
                SoundDefOf.Pawn_Melee_Punch_Miss.PlayOneShot(new TargetInfo(bestCell, map, false));
            }

            return true;
        }

        private static string SafeTranslate(string key, string fallback)
        {
            try
            {
                if (!string.IsNullOrEmpty(key) && LanguageDatabase.activeLanguage != null && Translator.CanTranslate(key))
                {
                    return (string)key.Translate();
                }
            }
            catch
            {
            }
            return fallback;
        }
    }
}
