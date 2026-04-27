using BlightMod.Relics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;

namespace BlightMod.Patches;

[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.GainMaxHp))]
public static class PostPlagueDurianRelicMaxHpGainPatch
{
    public static void Prefix(Creature creature, ref decimal amount)
    {
        if (amount <= 0m || creature.Player == null)
        {
            return;
        }

        if (creature.Player.GetRelic<BlightPostPlagueDurianRelic>() == null)
        {
            return;
        }

        amount *= 0.5m;
    }
}