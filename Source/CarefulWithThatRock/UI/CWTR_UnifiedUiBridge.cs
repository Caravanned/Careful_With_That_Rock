using System;
using CarefulWithThatRock.Core;
using UnityEngine;

namespace CarefulWithThatRock.UI
{
    /// <summary>
    /// Reflection-friendly unified UI host so Careful With That Stick (Melee) can register
    /// as a second domain inside CWTR's settings window without a hard assembly reference.
    /// </summary>
    public static class CWTR_UnifiedUiBridge
    {
        private static string _companionModuleId;
        private static string _companionLabel = "Stick (Melee)";
        private static Action<Rect> _drawContents;
        private static Func<bool> _hasPendingRebuild;
        private static Func<string> _getStatusSummary;
        private static Action<int> _applySharedPreset;
        private static Action _applyAndWriteSettings;
        private static Action _flushWriteSettings;

        public static bool IsCompanionRegistered { get; private set; }
        public static int ActiveDomainIndex { get; set; }

        public static string CompanionModuleId
        {
            get { return _companionModuleId ?? string.Empty; }
        }

        public static string CompanionLabel
        {
            get { return string.IsNullOrEmpty(_companionLabel) ? "Stick (Melee)" : _companionLabel; }
        }

        public static void RegisterCompanionModule(
            string moduleId,
            string tabSwitchLabel,
            Action<Rect> drawContents,
            Func<bool> hasPendingRebuild,
            Func<string> getStatusSummary,
            Action<int> applySharedPreset,
            Action applyAndWriteSettings,
            Action flushWriteSettings)
        {
            _companionModuleId = moduleId;
            if (!string.IsNullOrEmpty(tabSwitchLabel))
            {
                _companionLabel = tabSwitchLabel;
            }
            _drawContents = drawContents;
            _hasPendingRebuild = hasPendingRebuild;
            _getStatusSummary = getStatusSummary;
            _applySharedPreset = applySharedPreset;
            _applyAndWriteSettings = applyAndWriteSettings;
            _flushWriteSettings = flushWriteSettings;
            IsCompanionRegistered = _drawContents != null;
        }

        public static void DrawCompanionBody(Rect rect)
        {
            if (_drawContents != null)
            {
                _drawContents(rect);
            }
        }

        public static bool HasCompanionPendingRebuild()
        {
            if (!IsCompanionRegistered || _hasPendingRebuild == null)
            {
                return false;
            }
            try
            {
                return _hasPendingRebuild();
            }
            catch
            {
                return false;
            }
        }

        public static string GetCompanionStatusSummary()
        {
            if (!IsCompanionRegistered || _getStatusSummary == null)
            {
                return string.Empty;
            }
            try
            {
                return _getStatusSummary() ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        public static void ApplyCompanionPreset(CWTR_ProfilePreset preset)
        {
            if (!IsCompanionRegistered || _applySharedPreset == null)
            {
                return;
            }
            int cwtsPresetIdx;
            switch (preset)
            {
                case CWTR_ProfilePreset.ProlongedCombatLowWear:
                    cwtsPresetIdx = 1;
                    break;
                case CWTR_ProfilePreset.HardcoreRealism:
                    cwtsPresetIdx = 2;
                    break;
                case CWTR_ProfilePreset.SuperPawnFriendly:
                    cwtsPresetIdx = 3;
                    break;
                case CWTR_ProfilePreset.VanillaPlusMinimal:
                    cwtsPresetIdx = 4;
                    break;
                default:
                    cwtsPresetIdx = 0;
                    break;
            }
            try
            {
                _applySharedPreset(cwtsPresetIdx);
            }
            catch
            {
            }
        }

        public static void ApplyCompanionRebuild()
        {
            if (!IsCompanionRegistered || _applyAndWriteSettings == null)
            {
                return;
            }
            try
            {
                _applyAndWriteSettings();
            }
            catch
            {
            }
        }

        public static void FlushCompanionWriteSettings()
        {
            if (!IsCompanionRegistered || _flushWriteSettings == null)
            {
                return;
            }
            try
            {
                _flushWriteSettings();
            }
            catch
            {
            }
        }
    }
}
