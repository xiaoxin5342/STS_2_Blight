using System;
using HarmonyLib;
using BlightMod.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Localization;

namespace BlightMod.Enchantments.Patches
{
    [HarmonyPatch(typeof(EnchantmentModel), "get_Title")]
    public static class BlightEnchantmentTitlePatch
    {
        [HarmonyPostfix]
        public static void Postfix(EnchantmentModel __instance, ref LocString __result)
        {
            if (__instance == null)
            {
                return;
            }

            bool isBlightManaged = __instance is BlightCompositeEnchantment
                || BlightEnchantmentRegistry.TryGet(__instance, out _);
            if (!isBlightManaged)
            {
                return;
            }

            int displayAmount = __instance.DisplayAmount;
            if (displayAmount <= 0)
            {
                return;
            }

            string baseTitle;
            try
            {
                baseTitle = __result?.GetFormattedText() ?? string.Empty;
            }
            catch (LocException)
            {
                string entry = __instance.Id.Entry ?? string.Empty;
                if (string.IsNullOrWhiteSpace(entry))
                {
                    return;
                }

                baseTitle = BlightLocalization.GetText(entry + ".title");
            }

            if (string.IsNullOrWhiteSpace(baseTitle))
            {
                return;
            }

            LocString title = new LocString("relics", "BLIGHT_ENCHANTMENT_TITLE_WITH_AMOUNT");
            title.Add("BaseTitle", baseTitle);
            title.Add("Amount", displayAmount);
            __result = title;
        }
    }
}
