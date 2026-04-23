// using HarmonyLib;
// using MegaCrit.Sts2.Core.Combat;
// using MegaCrit.Sts2.Core.Entities.Creatures;
// using MegaCrit.Sts2.Core.Models;
// using MegaCrit.Sts2.Core.Logging;

// [HarmonyPatch(typeof(CombatState), nameof(CombatState.AddCreature))]
// public static class CombatStateAddCreatureLogPatch
// {
//     public static void Prefix(Creature creature, MonsterModel? monster, string slot, bool isMinion)
//     {
//         Log.Info($"[Blight][CombatState.AddCreature] creature={{creature?.GetType().Name}}, monster={{monster?.GetType().Name}}, slot={{slot}}, isMinion={{isMinion}}");
//     }
// }
