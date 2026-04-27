using BlightMod.Relics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace BlightMod.Patches;

// [HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.GainMaxHp))]
// public static class MuzzleRelicMaxHpPatch
// {
//     // public static void Prefix(Creature creature, ref decimal amount)
//     // {
//     //     if (amount <= 0m)
//     //     {
//     //         return;
//     //     }

//     //     if (creature.Player == null)
//     //     {
//     //         return;
//     //     }

//     //     if (creature.Player.GetRelic<BlightMuzzleRelic>() == null)
//     //     {
//     //         return;
//     //     }

//     //     amount = 0m;
//     // }
// }

[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.Heal))]
public static class MuzzleRelicHealPatch
{
    public static void Prefix(Creature creature, ref decimal amount)
    {
        if (amount <= 0m)
        {
            return;
        }

        if (creature.Player == null)
        {
            return;
        }

        if (creature.Player.GetRelic<BlightMuzzleRelic>() == null)
        {
            return;
        }

        // Do not reduce revival healing. Some revive flows rely on a minimum HP restore from 0.
        if (creature.IsDead || creature.CurrentHp <= 0m)
        {
            return;
        }

        amount *= 0.5m;
    }
}