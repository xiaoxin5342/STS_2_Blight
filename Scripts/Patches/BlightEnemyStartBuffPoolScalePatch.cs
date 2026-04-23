using BlightMod.Modifiers;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Singleton;

namespace BlightMod.Patches;

/// <summary>
/// Only while BlightEnemyStartBuffPoolModifier applies its opening buffs,
/// bypass vanilla multiplayer power inflation so custom per-player math is applied exactly once.
/// </summary>
[HarmonyPatch(typeof(MultiplayerScalingModel), nameof(MultiplayerScalingModel.ModifyPowerAmountGiven))]
internal static class BlightEnemyStartBuffPoolScalePatch
{
    private static bool Prefix(decimal amount, ref decimal __result)
    {
        if (BlightEnemyStartBuffPoolModifier.EnemyStartBuffPoolMultiplayerScalingScope.IsSuppressingVanillaScaling)
        {
            __result = amount;
            return false;
        }

        return true;
    }
}
