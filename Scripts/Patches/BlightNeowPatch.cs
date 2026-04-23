using BlightMod.Core;
using BlightMod.Neow;
using HarmonyLib;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using NeowEvent = MegaCrit.Sts2.Core.Models.Events.Neow;

namespace BlightMod.Patches;

[HarmonyPatch(typeof(NeowEvent), "GenerateInitialOptions")]
public static class BlightNeowPatch
{
    public static bool Prefix(NeowEvent __instance, ref IReadOnlyList<EventOption> __result)
    {
        if (!ShouldOverride(__instance))
        {
            return true;
        }

        try
        {
            __result = BlightNeowOptionFactory.CreateOptions(__instance);
            return false;
        }
        catch (Exception ex)
        {
            Log.Error($"[Blight][Neow] Failed to generate custom Neow options: {ex}");
            return true;
        }
    }

    private static bool ShouldOverride(NeowEvent? neow)
    {
        if (neow?.Owner?.RunState == null)
        {
            return false;
        }

        if (!BlightModeManager.HasBlightModifiers(neow.Owner.RunState.Modifiers))
        {
            return false;
        }

        if (!neow.Owner.RunState.ExtraFields.StartedWithNeow)
        {
            return false;
        }

        if (HasVanillaCustomNeowOptions(neow))
        {
            return false;
        }

        return true;
    }

    private static bool HasVanillaCustomNeowOptions(NeowEvent neow)
    {
        foreach (ModifierModel modifier in neow.Owner.RunState.Modifiers)
        {
            try
            {
                if (modifier.GenerateNeowOption(neow) != null)
                {
                    return true;
                }
            }
            catch (Exception ex)
            {
                Log.Warn($"[Blight][Neow] Failed to probe modifier '{modifier?.Id?.Entry}' for custom start options: {ex}");
            }
        }

        return false;
    }
}