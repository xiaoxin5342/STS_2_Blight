// using HarmonyLib;
// using BlightMod.Core;
// using MegaCrit.Sts2.Core.Runs;
// using System;

// namespace BlightMod.Patches
// {
//     public static class DynamicMonsterHpPatch
//     {
//         public static void MinInitialHpPostfix(ref int __result, object __instance)
//         {
//             try
//             {
//                 if (!BlightModeManager.IsBlightModeActive) return;
//                 decimal multiplier = DifficultyStatScaling.GetHpMultiplier(
//                     BlightModeManager.BlightAscensionLevel,
//                     DifficultyStatScaling.IsCurrentNodeMutant());
//                 int orig = __result;
//                 int scaled = (int)Math.Ceiling(orig * multiplier);
//                 if (scaled > orig)
//                 {
//                     __result = scaled;
//                     MegaCrit.Sts2.Core.Logging.Log.Info($"[BLIGHT HP][MIN] {__instance.GetType().Name} 原始={orig} 倍率={multiplier} 缩放后={scaled}");
//                 }
//             }
//             catch (Exception ex)
//             {
//                 MegaCrit.Sts2.Core.Logging.Log.Error($"[BLIGHT HP][MIN] {__instance?.GetType().Name} patch异常：{ex}");
//             }
//         }

//         public static void MaxInitialHpPostfix(ref int __result, object __instance)
//         {
//             try
//             {
//                 if (!BlightModeManager.IsBlightModeActive) return;
//                 decimal multiplier = DifficultyStatScaling.GetHpMultiplier(
//                     BlightModeManager.BlightAscensionLevel,
//                     DifficultyStatScaling.IsCurrentNodeMutant());
//                 int orig = __result;
//                 int scaled = (int)Math.Ceiling(orig * multiplier);
//                 if (scaled > orig)
//                 {
//                     __result = scaled;
//                     MegaCrit.Sts2.Core.Logging.Log.Info($"[BLIGHT HP][MAX] {__instance.GetType().Name} 原始={orig} 倍率={multiplier} 缩放后={scaled}");
//                 }
//             }
//             catch (Exception ex)
//             {
//                 MegaCrit.Sts2.Core.Logging.Log.Error($"[BLIGHT HP][MAX] {__instance?.GetType().Name} patch异常：{ex}");
//             }
//         }
//     }
// }