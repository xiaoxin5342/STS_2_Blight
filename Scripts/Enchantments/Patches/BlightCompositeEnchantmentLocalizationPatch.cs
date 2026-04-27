// using System.Collections.Generic;
// using HarmonyLib;
// using MegaCrit.Sts2.Core.Localization;
// using MegaCrit.Sts2.Core.Logging;

// namespace BlightMod.Enchantments.Patches
// {
//     [HarmonyPatch(typeof(LocManager), nameof(LocManager.SetLanguage))]
//     public static class BlightCompositeEnchantmentLocalizationPatch
//     {
//         [HarmonyPostfix]
//         public static void Postfix(LocManager __instance)
//         {
//             try
//             {
//                 LocTable enchantments = __instance.GetTable("enchantments");
//                 enchantments.MergeWith(new Dictionary<string, string>
//                 {
//                     ["BLIGHT_COMPOSITE_ENCHANTMENT.title"] = "复合附魔",
//                     ["BLIGHT_COMPOSITE_ENCHANTMENT.description"] = "该牌同时拥有多个附魔效果。",
//                 });
//             }
//             catch (System.Exception ex)
//             {
//                 Log.Warn($"[Blight][ForgeDebug] Failed to merge composite enchantment localization: {ex.Message}");
//             }
//         }
//     }
// }
