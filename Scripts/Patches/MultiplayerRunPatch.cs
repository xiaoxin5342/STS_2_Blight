using System;
using System.Collections.Generic;
using System.Reflection;
using BlightMod.Core;
using BlightMod.Modifiers;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Nodes.Screens.CharacterSelect;
using MegaCrit.Sts2.Core.Runs;

namespace BlightMod.Patches
{
    [HarmonyPatch(typeof(NCharacterSelectScreen), "BeginRun")]
    public static class CharacterSelectScreenBeginRunPatch
    {
        public static void Prefix(IReadOnlyList<ModifierModel> modifiers)
        {
            bool isBlight = BlightModeManager.SyncModeSelectionFromModifiers(modifiers);
            if (!isBlight)
            {
                BlightRunSaveSlotManager.SetCurrentRunSlotByMode(isBlight: false);
                return;
            }

            BlightModeManager.ResetRuntimeState();
            BlightRunSaveSlotManager.SetCurrentRunSlotByMode(isBlight: true);
        }
    }

    [HarmonyPatch(typeof(RunManager), "SetUpNewMultiPlayer")]
    public static class RunManagerSetUpNewMultiPlayerPatch
    {
        public static void Prefix(RunState __0)
        {
            try
            {
                bool isBlight = BlightModeManager.SyncModeSelectionFromModifiers(__0?.Modifiers, __0?.AscensionLevel ?? 0);
                int ascension = BlightModeManager.BlightAscensionLevel;

                if (isBlight && ascension == 0)
                {
                    ascension = Math.Clamp(__0.AscensionLevel, 0, 5);
                }

                if (!isBlight)
                {
                    BlightRunSaveSlotManager.SetCurrentRunSlotByMode(isBlight: false);
                }

                if (isBlight)
                {
                    BlightModeManager.ResetRuntimeState();
                    BlightRunSaveSlotManager.SetCurrentRunSlotByMode(isBlight: true);
                }
            }
            catch (Exception e)
            {
                MegaCrit.Sts2.Core.Logging.Log.Error($"[Blight] SetUpNewMultiPlayer prefix failed: {e}");
            }
        }
    }

    [HarmonyPatch(typeof(StartRunLobby), nameof(StartRunLobby.InitializeFromMessage))]
    public static class StartRunLobbyInitializeFromMessagePatch
    {
        public static void Postfix(MegaCrit.Sts2.Core.Multiplayer.Messages.Lobby.ClientLobbyJoinResponseMessage message)
        {
            List<ModifierModel>? deserializedModifiers = message.modifiers?.Select(ModifierModel.FromSerializable).ToList();
            bool isBlight = BlightModeManager.SyncModeSelectionFromModifiers(deserializedModifiers, message.ascension);

            if (!isBlight)
            {
                BlightRunSaveSlotManager.SetCurrentRunSlotByMode(isBlight: false);
                return;
            }

            BlightModeManager.BlightAscensionLevel = Math.Clamp(message.ascension, 0, 5);
        }
    }

    [HarmonyPatch]
    public static class StartRunLobbyBeginRunPatch
    {
        public static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(StartRunLobby), "BeginRunForAllPlayers", null, null)?? AccessTools.Method(typeof(StartRunLobby), "BeginRun", null, null);
        }

        public static void Prefix(ref List<ModifierModel> modifiers)
        {
            try
            {
                if (!BlightModeManager.IsBlightModeActive)
                {
                    return;
                }

                modifiers ??= new List<ModifierModel>();

                BlightRunTagModifier? runTag = null;
                foreach (ModifierModel modifier in modifiers)
                {
                    if (modifier is BlightRunTagModifier existingTag)
                    {
                        runTag = existingTag;
                        break;
                    }
                }

                if (runTag == null)
                {
                    runTag = (BlightRunTagModifier)ModelDb.Modifier<BlightRunTagModifier>().ToMutable();
                    modifiers.Add(runTag);
                }

                runTag.BlightAscensionLevel = Math.Clamp(BlightModeManager.BlightAscensionLevel, 0, 5);
                runTag.TriggeredDoubleWaveNodeKeys = string.Empty;
            }
            catch (Exception e)
            {
                MegaCrit.Sts2.Core.Logging.Log.Error($"[Blight] StartRunLobby.BeginRunForAllPlayers prefix failed: {e}");
            }
        }
    }

    [HarmonyPatch(typeof(NCharacterSelectScreen), nameof(NCharacterSelectScreen.BeginRun))]
    public static class CharacterSelectScreenBeginRunModifiersCompatPatch
    {
        public static bool Prefix(ref IReadOnlyList<ModifierModel> modifiers)
        {
            if (!BlightModeManager.IsBlightModeActive)
            {
                return true;
            }

            if (modifiers == null || modifiers.Count == 0)
            {
                return true;
            }

            bool allBlightModifiers = true;
            foreach (ModifierModel modifier in modifiers)
            {
                string? entry = modifier?.Id?.Entry;
                if (string.IsNullOrEmpty(entry) || !entry.StartsWith("BLIGHT_", StringComparison.OrdinalIgnoreCase))
                {
                    allBlightModifiers = false;
                    break;
                }
            }

            if (allBlightModifiers)
            {
                modifiers = Array.Empty<ModifierModel>();
            }

            return true;
        }
    }
}
