using BlightMod.Localization;
using HarmonyLib;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace BlightMod.Enchantments.Patches
{
    [HarmonyPatch(typeof(EnchantmentModel), "get_HoverTip")]
    public static class BlightEnchantmentDescriptionPatch
    {
        [HarmonyPostfix]
        public static void Postfix(EnchantmentModel __instance, ref HoverTip __result)
        {
            if (__instance == null)
            {
                return;
            }

            try
            {
                _ = __instance.DynamicDescription.GetFormattedText();
            }
            catch (LocException)
            {
                string entry = __instance.Id.Entry ?? string.Empty;
                if (string.IsNullOrWhiteSpace(entry))
                {
                    return;
                }

                string fallback = BlightLocalization.GetText(entry + ".description");
                if (string.IsNullOrWhiteSpace(fallback))
                {
                    return;
                }

                __result = new HoverTip(__instance.Title, fallback.Replace("{Amount}", __instance.DisplayAmount.ToString()), __instance.Icon);
            }
        }
    }
}