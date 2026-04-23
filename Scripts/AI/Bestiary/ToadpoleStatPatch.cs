// // 引入 Harmony 特性与补丁能力。
// using HarmonyLib;
// // 引入荒疫模式核心管理器（判断是否荒疫、荒疫进阶、变异判定）。
// using BlightMod.Core;
// // 引入原版 Toadpole 类型（用于指定补丁目标）。
// using MegaCrit.Sts2.Core.Models.Monsters;
// // 引入 RunManager（读取当前节点与种子）。
// using MegaCrit.Sts2.Core.Runs;

// // 命名空间放在 Bestiary 下，和对应怪物 AI 放在一起。
// namespace BlightMod.AI.Bestiary
// {
//     // Patch 目标：Toadpole.get_MinInitialHp
//     [HarmonyPatch(typeof(Toadpole), "get_MinInitialHp")]
//     // 这个类只负责给最小血量加值。
//     public static class ToadpoleMinHpPatch
//     {
//         // Postfix：原版先算 __result，我们再在结果上做加法。
//         public static void Postfix(ref int __result)
//         {
//             // 如果不是荒疫模式，不做任何修改。
//             if (!BlightModeManager.IsBlightModeActive)
//             {
//                 // 直接返回。
//                 return;
//             }

//             // 根据荒疫进阶决定基础 HP 加值。
//             int hpAdd = BlightModeManager.BlightAscensionLevel switch
//             {
//                 // A0：+2
//                 <= 0 => 2,
//                 // A1-A2：+4
//                 <= 2 => 4,
//                 // A3-A4：+6
//                 <= 4 => 6,
//                 // A5：+9
//                 _ => 100
//             };

//             // 读取当前 run 状态。
//             var state = RunManager.Instance?.DebugOnlyGetState();
//             // 读取当前地图节点。
//             var point = state?.CurrentMapPoint;
//             // 读取当前 run 种子。
//             string seed = state?.Rng.StringSeed ?? string.Empty;
//             // 用节点 + 种子判定是否变异。
//             bool isMutant = point != null && !string.IsNullOrEmpty(seed) && BlightModeManager.IsNodeMutant(point, seed);
//             // 若是变异节点，HP 再额外 +5。
//             if (isMutant)
//             {
//                 // 叠加变异加值。
//                 hpAdd += 5;
//             }

//             // 把最终加值叠到原版最小血量结果上。
//             __result += hpAdd;
//         }
//     }

//     // Patch 目标：Toadpole.get_MaxInitialHp
//     [HarmonyPatch(typeof(Toadpole), "get_MaxInitialHp")]
//     // 这个类只负责给最大血量加值。
//     public static class ToadpoleMaxHpPatch
//     {
//         // Postfix：原版先算 __result，我们再在结果上做加法。
//         public static void Postfix(ref int __result)
//         {
//             // 如果不是荒疫模式，不做任何修改。
//             if (!BlightModeManager.IsBlightModeActive)
//             {
//                 // 直接返回。
//                 return;
//             }

//             // 根据荒疫进阶决定基础 HP 加值。
//             int hpAdd = BlightModeManager.BlightAscensionLevel switch
//             {
//                 // A0：+2
//                 <= 0 => 2,
//                 // A1-A2：+4
//                 <= 2 => 4,
//                 // A3-A4：+6
//                 <= 4 => 6,
//                 // A5：+9
//                 _ => 100
//             };

//             // 读取当前 run 状态。
//             var state = RunManager.Instance?.DebugOnlyGetState();
//             // 读取当前地图节点。
//             var point = state?.CurrentMapPoint;
//             // 读取当前 run 种子。
//             string seed = state?.Rng.StringSeed ?? string.Empty;
//             // 用节点 + 种子判定是否变异。
//             bool isMutant = point != null && !string.IsNullOrEmpty(seed) && BlightModeManager.IsNodeMutant(point, seed);
//             // 若是变异节点，HP 再额外 +5。
//             if (isMutant)
//             {
//                 // 叠加变异加值。
//                 hpAdd += 5;
//             }

//             // 把最终加值叠到原版最大血量结果上。
//             __result += hpAdd;
//         }
//     }

//     // Patch 目标：Toadpole.get_WhirlDamage
//     [HarmonyPatch(typeof(Toadpole), "get_WhirlDamage")]
//     // 这个类只负责给 Whirl 伤害加值。
//     public static class ToadpoleWhirlDamagePatch
//     {
//         // Postfix：原版先算 __result，我们再在结果上做加法。
//         public static void Postfix(ref int __result)
//         {
//             // 如果不是荒疫模式，不做任何修改。
//             if (!BlightModeManager.IsBlightModeActive)
//             {
//                 // 直接返回。
//                 return;
//             }

//             // 根据荒疫进阶决定基础伤害加值。
//             int damageAdd = BlightModeManager.BlightAscensionLevel switch
//             {
//                 // A0：+1
//                 <= 0 => 1,
//                 // A1-A2：+2
//                 <= 2 => 2,
//                 // A3-A4：+3
//                 <= 4 => 3,
//                 // A5：+4
//                 _ => 4
//             };

//             // 读取当前 run 状态。
//             var state = RunManager.Instance?.DebugOnlyGetState();
//             // 读取当前地图节点。
//             var point = state?.CurrentMapPoint;
//             // 读取当前 run 种子。
//             string seed = state?.Rng.StringSeed ?? string.Empty;
//             // 用节点 + 种子判定是否变异。
//             bool isMutant = point != null && !string.IsNullOrEmpty(seed) && BlightModeManager.IsNodeMutant(point, seed);
//             // 若是变异节点，伤害再额外 +2。
//             if (isMutant)
//             {
//                 // 叠加变异加值。
//                 damageAdd += 2;
//             }

//             // 把最终加值叠到原版 Whirl 伤害上。
//             __result += damageAdd;
//         }
//     }

//     // Patch 目标：Toadpole.get_SpikeSpitDamage
//     [HarmonyPatch(typeof(Toadpole), "get_SpikeSpitDamage")]
//     // 这个类只负责给 SpikeSpit 的每段伤害加值。
//     public static class ToadpoleSpikeSpitDamagePatch
//     {
//         // Postfix：原版先算 __result，我们再在结果上做加法。
//         public static void Postfix(ref int __result)
//         {
//             // 如果不是荒疫模式，不做任何修改。
//             if (!BlightModeManager.IsBlightModeActive)
//             {
//                 // 直接返回。
//                 return;
//             }

//             // 根据荒疫进阶决定基础伤害加值。
//             int damageAdd = BlightModeManager.BlightAscensionLevel switch
//             {
//                 // A0：+1
//                 <= 0 => 1,
//                 // A1-A2：+2
//                 <= 2 => 2,
//                 // A3-A4：+3
//                 <= 4 => 3,
//                 // A5：+4
//                 _ => 4
//             };

//             // 读取当前 run 状态。
//             var state = RunManager.Instance?.DebugOnlyGetState();
//             // 读取当前地图节点。
//             var point = state?.CurrentMapPoint;
//             // 读取当前 run 种子。
//             string seed = state?.Rng.StringSeed ?? string.Empty;
//             // 用节点 + 种子判定是否变异。
//             bool isMutant = point != null && !string.IsNullOrEmpty(seed) && BlightModeManager.IsNodeMutant(point, seed);
//             // 若是变异节点，伤害再额外 +2。
//             if (isMutant)
//             {
//                 // 叠加变异加值。
//                 damageAdd += 2;
//             }

//             // 把最终加值叠到原版 SpikeSpit 每段伤害上。
//             __result += damageAdd;
//         }
//     }
// }
