// using HarmonyLib;
// using MegaCrit.Sts2.Core.Commands;
// using MegaCrit.Sts2.Core.Combat;
// using MegaCrit.Sts2.Core.Models.Monsters;
// using MegaCrit.Sts2.Core.Logging;

// [HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.Add), typeof(CombatState), typeof(string))]
// public static class CreatureCmdAddLogPatch
// {
//     public static void Prefix(CombatState state, string slot)
//     {
//         Log.Info($"[Blight][CreatureCmd.Add] state={{state}}, slot={{slot}}");
//     }
// }

// [HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.Add), typeof(CombatState), typeof(string), typeof(bool))]
// public static class CreatureCmdAddBoolLogPatch
// {
//     public static void Prefix(CombatState state, string slot, bool isMinion)
//     {
//         Log.Info($"[Blight][CreatureCmd.Add] state={{state}}, slot={{slot}}, isMinion={{isMinion}}");
//     }
// }
