using System;
using System.Text.Json;
using Godot;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Managers;

namespace BlightMod.Core
{
    internal enum BlightRunSlotKind
    {
        Standard,
        Blight
    }

    internal static class BlightSaveSlotRouter
    {
        private const string StandardRunFileName = "current_run.save";
        private const string BlightRunFileName = "current_run_blight.save";

        private static bool _hasPendingLoadSlotKind;
        private static BlightRunSlotKind _pendingLoadSlotKind = BlightRunSlotKind.Standard;

        public static string ResolveCurrentRunSavePath(int profileId)
        {
            // During an active run we route saves by mode, so blight and standard do not overwrite each other.
            if (RunManager.Instance.IsInProgress)
            {
                return GetRunSavePath(profileId, BlightModeManager.IsBlightModeActive ? BlightRunSlotKind.Blight : BlightRunSlotKind.Standard);
            }

            BlightRunSlotKind preferred = ResolvePreferredSlotKind(profileId);
            SetPendingLoadSlotKind(preferred);
            return GetRunSavePath(profileId, preferred);
        }

        public static BlightRunSlotKind ResolvePreferredSlotKind(int profileId)
        {
            string standardPath = GetRunSavePath(profileId, BlightRunSlotKind.Standard);
            string blightPath = GetRunSavePath(profileId, BlightRunSlotKind.Blight);

            bool hasStandard = SaveFileExists(standardPath);
            bool hasBlight = SaveFileExists(blightPath);

            if (!hasStandard && !hasBlight)
            {
                return BlightRunSlotKind.Standard;
            }

            if (hasStandard && !hasBlight)
            {
                return BlightRunSlotKind.Standard;
            }

            if (!hasStandard && hasBlight)
            {
                return BlightRunSlotKind.Blight;
            }

            long standardSaveTime = TryReadSaveTime(standardPath);
            long blightSaveTime = TryReadSaveTime(blightPath);

            return blightSaveTime >= standardSaveTime ? BlightRunSlotKind.Blight : BlightRunSlotKind.Standard;
        }

        public static bool HasAnyRunSave(int profileId)
        {
            return HasRunSave(profileId, BlightRunSlotKind.Standard) || HasRunSave(profileId, BlightRunSlotKind.Blight);
        }

        public static bool HasRunSave(int profileId, BlightRunSlotKind slotKind)
        {
            return SaveFileExists(GetRunSavePath(profileId, slotKind));
        }

        public static void SetPendingLoadSlotKind(BlightRunSlotKind slotKind)
        {
            _pendingLoadSlotKind = slotKind;
            _hasPendingLoadSlotKind = true;
        }

        public static bool TryConsumePendingLoadSlotKind(out BlightRunSlotKind slotKind)
        {
            slotKind = _pendingLoadSlotKind;
            if (!_hasPendingLoadSlotKind)
            {
                return false;
            }

            _hasPendingLoadSlotKind = false;
            return true;
        }

        private static string GetRunSavePath(int profileId, BlightRunSlotKind slotKind)
        {
            string fileName = slotKind == BlightRunSlotKind.Blight ? BlightRunFileName : StandardRunFileName;
            return RunSaveManager.GetRunSavePath(profileId, fileName);
        }

        private static long TryReadSaveTime(string savePath)
        {
            try
            {
                string json = ReadSaveFileAsText(savePath);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return long.MinValue;
                }

                using JsonDocument document = JsonDocument.Parse(json);
                if (document.RootElement.TryGetProperty("save_time", out JsonElement saveTimeElement))
                {
                    return saveTimeElement.GetInt64();
                }
            }
            catch (Exception ex)
            {
                Log.Warn($"Blight save routing could not read save_time from '{savePath}': {ex.Message}");
            }

            return long.MinValue;
        }

        private static bool SaveFileExists(string savePath)
        {
            if (string.IsNullOrEmpty(savePath))
            {
                return false;
            }

            return Godot.FileAccess.FileExists(savePath);
        }

        private static string ReadSaveFileAsText(string savePath)
        {
            using Godot.FileAccess file = Godot.FileAccess.Open(savePath, Godot.FileAccess.ModeFlags.Read);
            return file?.GetAsText() ?? string.Empty;
        }
    }
}