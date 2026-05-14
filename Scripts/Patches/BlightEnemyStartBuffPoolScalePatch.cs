using BlightMod.Modifiers;
using HarmonyLib;
using System.Reflection;
using MegaCrit.Sts2.Core.Models;
#if STS2_BETA105
using MegaCrit.Sts2.Core.Models.Powers;
#endif
using MegaCrit.Sts2.Core.Models.Singleton;

namespace BlightMod.Patches;

/// <summary>
/// Only while BlightEnemyStartBuffPoolModifier applies its opening buffs,
/// bypass vanilla multiplayer power inflation so custom per-player math is applied exactly once.
/// </summary>
[HarmonyPatch]
internal static class BlightEnemyStartBuffPoolScalePatch
{
    private static MethodInfo? ResolveTargetMethod()
    {
        return AccessTools.Method(typeof(MultiplayerScalingModel), "ModifyPowerAmountGiven");
    }

    private static bool Prepare()
    {
        // beta104 removed this hook; skip patch gracefully on versions without it.
        return ResolveTargetMethod() != null;
    }

    private static MethodBase? TargetMethod()
    {
        return ResolveTargetMethod();
    }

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

/// <summary>
/// beta104 moved multiplayer power scaling into PowerCmd.Apply -> PowerModel.GetScaledAmountForMultiplayer.
/// During our custom enemy-start buff application, return raw amount so scaling is applied exactly once by our modifier.
/// </summary>
#if STS2_BETA105
[HarmonyPatch(typeof(PowerModel), nameof(PowerModel.GetScaledAmountForMultiplayer))]
internal static class BlightEnemyStartBuffPoolPowerScalePatch
{
    private static bool Prefix(decimal amount, ref decimal __result)
    {
        if (!BlightEnemyStartBuffPoolModifier.EnemyStartBuffPoolMultiplayerScalingScope.IsSuppressingVanillaScaling)
        {
            return true;
        }

        __result = amount;
        return false;
    }
}

[HarmonyPatch(typeof(ArtifactPower), nameof(ArtifactPower.GetScaledAmountForMultiplayer))]
internal static class BlightEnemyStartBuffPoolArtifactScalePatch
{
    private static bool Prefix(decimal amount, ref decimal __result)
    {
        if (!BlightEnemyStartBuffPoolModifier.EnemyStartBuffPoolMultiplayerScalingScope.IsSuppressingVanillaScaling)
        {
            return true;
        }

        __result = amount;
        return false;
    }
}

[HarmonyPatch(typeof(SlipperyPower), nameof(SlipperyPower.GetScaledAmountForMultiplayer))]
internal static class BlightEnemyStartBuffPoolSlipperyScalePatch
{
    private static bool Prefix(decimal amount, ref decimal __result)
    {
        if (!BlightEnemyStartBuffPoolModifier.EnemyStartBuffPoolMultiplayerScalingScope.IsSuppressingVanillaScaling)
        {
            return true;
        }

        __result = amount;
        return false;
    }
}

[HarmonyPatch(typeof(PlatingPower), nameof(PlatingPower.GetScaledAmountForMultiplayer))]
internal static class BlightEnemyStartBuffPoolPlatingScalePatch
{
    private static bool Prefix(decimal amount, ref decimal __result)
    {
        if (!BlightEnemyStartBuffPoolModifier.EnemyStartBuffPoolMultiplayerScalingScope.IsSuppressingVanillaScaling)
        {
            return true;
        }

        __result = amount;
        return false;
    }
}
#endif
