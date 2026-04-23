// using HarmonyLib;
// using BlightMod.Core;
// using MegaCrit.Sts2.Core.Models.Monsters;
// using MegaCrit.Sts2.Core.Runs;

// namespace BlightMod.Patches
// {
//     internal static class ToadpoleStatScaling
//     {
//         public static int GetHpAdd()
//         {
//             int hpAdd = BlightModeManager.BlightAscensionLevel switch
//             {
//                 <= 0 => 2,
//                 <= 2 => 4,
//                 <= 4 => 6,
//                 _ => 9
//             };

//             if (IsCurrentNodeMutant())
//             {
//                 hpAdd += 5;
//             }

//             return hpAdd;
//         }

//         public static int GetDamageAdd()
//         {
//             int damageAdd = BlightModeManager.BlightAscensionLevel switch
//             {
//                 <= 0 => 1,
//                 <= 2 => 2,
//                 <= 4 => 3,
//                 _ => 4
//             };

//             if (IsCurrentNodeMutant())
//             {
//                 damageAdd += 2;
//             }

//             return damageAdd;
//         }

//         private static bool IsCurrentNodeMutant()
//         {
//             if (!BlightModeManager.IsAtLeastAscension(1))
//             {
//                 return false;
//             }

//             var state = RunManager.Instance?.DebugOnlyGetState();
//             var point = state?.CurrentMapPoint;
//             string seed = state?.Rng.StringSeed ?? string.Empty;
//             if (point == null || string.IsNullOrEmpty(seed))
//             {
//                 return false;
//             }

//             return BlightModeManager.IsNodeMutant(point, seed);
//         }
//     }

//     [HarmonyPatch(typeof(Toadpole), "get_MinInitialHp")]
//     public static class ToadpoleMinHpPatch
//     {
//         public static void Postfix(ref int __result)
//         {
//             if (!BlightModeManager.IsBlightModeActive) return;
//             __result += ToadpoleStatScaling.GetHpAdd();
//         }
//     }

//     [HarmonyPatch(typeof(Toadpole), "get_MaxInitialHp")]
//     public static class ToadpoleMaxHpPatch
//     {
//         public static void Postfix(ref int __result)
//         {
//             if (!BlightModeManager.IsBlightModeActive) return;
//             __result += ToadpoleStatScaling.GetHpAdd();
//         }
//     }

//     [HarmonyPatch(typeof(Toadpole), "get_WhirlDamage")]
//     public static class ToadpoleWhirlDamagePatch
//     {
//         public static void Postfix(ref int __result)
//         {
//             if (!BlightModeManager.IsBlightModeActive) return;
//             __result += ToadpoleStatScaling.GetDamageAdd();
//         }
//     }

//     [HarmonyPatch(typeof(Toadpole), "get_SpikeSpitDamage")]
//     public static class ToadpoleSpikeSpitDamagePatch
//     {
//         public static void Postfix(ref int __result)
//         {
//             if (!BlightModeManager.IsBlightModeActive) return;
//             __result += ToadpoleStatScaling.GetDamageAdd();
//         }
//     }
// }
