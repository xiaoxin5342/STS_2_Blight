using System;
using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace BlightMod.AI.Buffs.Patches;

[HarmonyPatch(typeof(PowerModel), "get_Icon")]
public static class BlightPowerIconPatch
{
    private delegate Texture2D IconResolver();

    private static readonly Dictionary<string, IconResolver> IconRules = BuildIconRules();

    [HarmonyPrefix]
    public static bool Prefix(PowerModel __instance, ref Texture2D __result)
    {
        ModelId id = __instance.Id;
        if (id.Category != "POWER" || string.IsNullOrEmpty(id.Entry))
        {
            return true;
        }

        string entry = id.Entry;
        bool isCustomBlightPower = entry.StartsWith("BLIGHT_", StringComparison.Ordinal) || IconRules.ContainsKey(entry);

        if (!isCustomBlightPower)
        {
            return true;
        }

        if (IconRules.TryGetValue(entry, out IconResolver? resolver))
        {
            __result = resolver();
            return false;
        }

        return true;
    }

    private static Dictionary<string, IconResolver> BuildIconRules()
    {
        return new Dictionary<string, IconResolver>(StringComparer.Ordinal)
        {
            ["BLIGHT_EFFIGY_WARD"] = () => ModelDb.Power<PlatingPower>().Icon,
            ["BLOODRAGE_POWER"] = () => ModelDb.Power<DebilitatePower>().Icon,
            ["CEREMONIAL_BEAST_CONSTRICT_POWER"] = () => ModelDb.Power<ConstrictPower>().Icon,
            ["HARD_POWER"] = () => ModelDb.Power<RollingBoulderPower>().Icon,
            ["FLAW_POWER"] = () => ModelDb.Power<PillarOfCreationPower>().Icon,
            ["HIVE_POWER"] = () => ModelDb.Power<FreeAttackPower>().Icon,
            ["IGNORE_POWER"] = () => ModelDb.Power<ParryPower>().Icon,
            ["LIMIT_POWER"] = () => ModelDb.Power<OrbitPower>().Icon,
            ["METEOR_POWER"] = () => ModelDb.Power<FreeSkillPower>().Icon,
            ["SOUL_LINK_POWER"] = () => ModelDb.Power<ChainsOfBindingPower>().Icon,
            ["STICKY_POWER"] = () => ModelDb.Power<SleightOfFleshPower>().Icon,
            ["SAND_SHIELD_POWER"] = () => ModelDb.Power<BlackHolePower>().Icon,
            ["COIN_SCATTER_POWER"] = () => ModelDb.Power<HeistPower>().Icon,
            ["THE_INSATIABLE_SHRIEK_POWER"] = () => ModelDb.Power<ShriekPower>().Icon,
            ["BLIGHT_EXPLOSION_POWER"] = () => ModelDb.Power<InfernoPower>().Icon,
            ["CRAB_HEART_POWER"] = () => ModelDb.Power<CrabRagePower>().Icon,
        };
    }
}

[HarmonyPatch(typeof(PowerModel), "get_ResolvedBigIconPath")]
public static class BlightPowerBigIconPatch
{
    private delegate string BigIconPathResolver();

    private static readonly Dictionary<string, BigIconPathResolver> BigIconPathRules = BuildBigIconPathRules();

    [HarmonyPrefix]
    public static bool Prefix(PowerModel __instance, ref string __result)
    {
        ModelId id = __instance.Id;
        if (id.Category != "POWER" || string.IsNullOrEmpty(id.Entry))
        {
            return true;
        }

        if (BigIconPathRules.TryGetValue(id.Entry, out BigIconPathResolver? resolver))
        {
            __result = resolver();
            return false;
        }

        return true;
    }

    private static Dictionary<string, BigIconPathResolver> BuildBigIconPathRules()
    {
        return new Dictionary<string, BigIconPathResolver>(StringComparer.Ordinal)
        {
            ["BLOODRAGE_POWER"] = () => ModelDb.Power<DebilitatePower>().ResolvedBigIconPath,
            ["CEREMONIAL_BEAST_CONSTRICT_POWER"] = () => ModelDb.Power<ConstrictPower>().ResolvedBigIconPath,
            ["HARD_POWER"] = () => ModelDb.Power<RollingBoulderPower>().ResolvedBigIconPath,
            ["FLAW_POWER"] = () => ModelDb.Power<PillarOfCreationPower>().ResolvedBigIconPath,
            ["IGNORE_POWER"] = () => ModelDb.Power<ParryPower>().ResolvedBigIconPath,
            ["LIMIT_POWER"] = () => ModelDb.Power<OrbitPower>().ResolvedBigIconPath,
            ["SAND_SHIELD_POWER"] = () => ModelDb.Power<BlackHolePower>().ResolvedBigIconPath,
            ["SOUL_LINK_POWER"] = () => ModelDb.Power<ChainsOfBindingPower>().ResolvedBigIconPath,
            ["STICKY_POWER"] = () => ModelDb.Power<SleightOfFleshPower>().ResolvedBigIconPath,
            ["THE_INSATIABLE_SHRIEK_POWER"] = () => ModelDb.Power<ShriekPower>().ResolvedBigIconPath,
            ["BLIGHT_EXPLOSION_POWER"] = () => ModelDb.Power<InfernoPower>().ResolvedBigIconPath,
            ["CRAB_HEART_POWER"] = () => ModelDb.Power<CrabRagePower>().ResolvedBigIconPath,
        };
    }
}