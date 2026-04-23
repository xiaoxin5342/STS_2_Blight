// using HarmonyLib;
// using BlightMod.Core;
// using MegaCrit.Sts2.Core.Logging;
// using MegaCrit.Sts2.Core.Runs;
// using MegaCrit.Sts2.Core.Saves;
// using MegaCrit.Sts2.Core.Saves.Managers;

// using System;

// namespace BlightMod.Patches
// {
//     [HarmonyPatch(typeof(SaveManager), "get_HasRunSave")]
//     public static class SaveManagerHasRunSavePatch
//     {
//         public static bool Prefix(SaveManager __instance, ref bool __result)
//         {
//             try
//             {
//                 __result = BlightSaveSlotRouter.HasAnyRunSave(__instance.CurrentProfileId);
//                 return false;
//             }
//             catch (Exception e)
//             {
//                 Log.Warn($"Blight HasRunSave check failed, fallback to vanilla: {e.Message}");
//                 return true;
//             }
//         }
//     }

//     [HarmonyPatch(typeof(RunSaveManager), "get_CurrentRunSavePath")]
//     public static class RunSaveManagerCurrentRunSavePathPatch
//     {
//         public static bool Prefix(ref string __result)
//         {
//             try
//             {
//                 int profileId = SaveManager.Instance.CurrentProfileId;
//                 __result = BlightSaveSlotRouter.ResolveCurrentRunSavePath(profileId);
//                 return false;
//             }
//             catch (Exception e)
//             {
//                 Log.Error($"Blight save path routing failed, fallback to vanilla path: {e}");
//                 return true;
//             }
//         }
//     }

//     [HarmonyPatch(typeof(RunSaveManager), "LoadRunSave")]
//     public static class RunSaveManagerLoadRunSavePatch
//     {
//         public static void Prefix()
//         {
//             try
//             {
//                 int profileId = SaveManager.Instance.CurrentProfileId;
//                 var slotKind = BlightSaveSlotRouter.ResolvePreferredSlotKind(profileId);
//                 BlightSaveSlotRouter.SetPendingLoadSlotKind(slotKind);
//             }
//             catch (Exception e)
//             {
//                 Log.Warn($"Blight load slot pre-resolution failed: {e.Message}");
//             }
//         }
//     }

//     [HarmonyPatch(typeof(RunState), "FromSerializable")]
//     public static class RunStateFromSerializablePatch
//     {
//         public static void Postfix(SerializableRun save)
//         {
//             if (!BlightSaveSlotRouter.TryConsumePendingLoadSlotKind(out BlightRunSlotKind slotKind))
//             {
//                 return;
//             }

//             bool isBlight = slotKind == BlightRunSlotKind.Blight;
//             BlightModeManager.IsBlightModeActive = isBlight;
//             BlightModeManager.BlightAscensionLevel = isBlight ? Math.Max(1, save.Ascension) : 0;
//         }
//     }
// }
