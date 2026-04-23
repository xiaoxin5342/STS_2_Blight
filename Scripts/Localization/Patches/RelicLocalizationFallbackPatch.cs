using System;
using System.Collections.Generic;
using BlightMod.Localization;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;

namespace BlightMod.Localization.Patches;

[HarmonyPatch(typeof(RelicModel), "get_HoverTip")]
public static class RelicLocalizationFallbackPatch
{
    private const string FallbackTitleKey = "BLIGHT_FALLBACK.RELIC_RUNTIME_TITLE";

    public static bool Prefix(RelicModel __instance, ref HoverTip __result)
    {
        if (__instance?.Id.Entry == null)
        {
            return true;
        }

        // Only intercept Blight relics; let vanilla relics use vanilla flow.
        if (!__instance.Id.Entry.StartsWith("BLIGHT_", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        string entry = __instance.Id.Entry;
        string titleKey = entry + ".title";
        string descriptionKey = entry + ".description";
        bool missingLocalization = !LocString.Exists("relics", titleKey) || !LocString.Exists("relics", descriptionKey);

        if (missingLocalization)
        {
            string titleFallback = BlightLocalization.GetText(titleKey);
            string descriptionFallback = ApplyDynamicFallback(entry, BlightLocalization.GetText(descriptionKey), __instance);
            __result = new HoverTip(CreateRuntimeLocString(FallbackTitleKey, titleFallback), descriptionFallback, __instance.Icon);
            return false;
        }

        try
        {
            // Accessing DynamicDescription can throw when Pool resolution fails.
            _ = __instance.DynamicDescription;
            return true;
        }
        catch (Exception ex)
        {
            try
            {
                string titleFallback = BlightLocalization.GetText(titleKey);
                string descriptionFallback = ApplyDynamicFallback(entry, BlightLocalization.GetText(descriptionKey), __instance);
                __result = new HoverTip(CreateRuntimeLocString(FallbackTitleKey, titleFallback), descriptionFallback, __instance.Icon);
                return false;
            }
            catch (Exception nested)
            {
                Log.Warn($"[Blight][Loc] Relic fallback failed for {__instance.Id.Entry}: {nested.Message}. Root={ex.Message}");
                __result = new HoverTip(CreateRuntimeLocString(FallbackTitleKey, "error"), "error本地化错误");
                return false;
            }
        }
    }

    private static string ApplyDynamicFallback(string entry, string description, RelicModel relic)
    {
        return description
            .Replace("{Amount}", relic.DisplayAmount.ToString(), StringComparison.Ordinal)
            .Replace("{Combats}", relic.DisplayAmount.ToString(), StringComparison.Ordinal)
            .Replace("{PlatingPower}", relic.DisplayAmount.ToString(), StringComparison.Ordinal)
            .Replace("{Name}", entry, StringComparison.Ordinal);
    }

    private static LocString CreateRuntimeLocString(string key, string value)
    {
        LocManager? locManager = LocManager.Instance;
        if (locManager != null)
        {
            try
            {
                locManager.GetTable("relics").MergeWith(new Dictionary<string, string>
                {
                    [key] = value,
                });
            }
            catch (Exception ex)
            {
                Log.Warn($"[Blight][Loc] Failed to write runtime fallback key={key}: {ex.Message}");
            }
        }

        return new LocString("relics", key);
    }
}