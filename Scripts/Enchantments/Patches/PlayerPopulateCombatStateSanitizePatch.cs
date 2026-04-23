// using BlightMod.Core;
// using HarmonyLib;
// using MegaCrit.Sts2.Core.Entities.Players;
// using MegaCrit.Sts2.Core.Random;
// using MegaCrit.Sts2.Core.Combat;

// namespace BlightMod.Enchantments.Patches
// {
//     [HarmonyPatch(typeof(Player), nameof(Player.PopulateCombatState), new[] { typeof(Rng), typeof(CombatState) })]
//     public static class PlayerPopulateCombatStateSanitizePatch
//     {
//         [HarmonyPrefix]
//         public static void Prefix(Player __instance)
//         {
//             if (!BlightModeManager.IsBlightModeActive)
//             {
//                 return;
//             }

//             BlightDeckSanitizer.SanitizePlayerDeck(__instance, "BeforePopulateCombatState");
//         }
//     }
// }
