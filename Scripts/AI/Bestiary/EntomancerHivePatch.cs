// using System.Threading.Tasks;
// using BlightMod.AI.Buffs;
// using BlightMod.Core;
// using HarmonyLib;
// using MegaCrit.Sts2.Core.Commands;
// using MegaCrit.Sts2.Core.Models.Monsters;

// namespace BlightMod.AI.Bestiary;

// [HarmonyPatch(typeof(Entomancer), nameof(Entomancer.AfterAddedToRoom))]
// public static class EntomancerHivePatch
// {
//     [HarmonyPostfix]
//     public static async Task Postfix(Entomancer __instance)
//     {
//         if (!BlightModeManager.IsBlightModeActive)
//         {
//             return;
//         }

//         if (!BlightAIContext.ShouldOverrideMonsterAi(__instance) || !BlightAIContext.IsCurrentNodeMutant())
//         {
//             return;
//         }

//         if (__instance.Creature == null || !__instance.Creature.IsAlive)
//         {
//             return;
//         }

//         if (__instance.Creature.HasPower<HivePower>())
//         {
//             return;
//         }

//         await BlightMod.Compat.BetaCompat.ApplyPower<HivePower>(__instance.Creature, 1m, __instance.Creature, null);
//     }
// }
