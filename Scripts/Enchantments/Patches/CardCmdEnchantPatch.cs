using System;
using BlightMod.Core;
using MegaCrit.Sts2.Core.Logging;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models;

namespace BlightMod.Enchantments.Patches
{
    [HarmonyPatch(typeof(CardCmd), nameof(CardCmd.Enchant), new[] { typeof(EnchantmentModel), typeof(CardModel), typeof(decimal) })]
    public static class CardCmdEnchantPatch
    {
        [HarmonyPrefix]
        public static bool Prefix(EnchantmentModel enchantment, CardModel card, decimal amount, ref EnchantmentModel? __result)
        {
            if (!BlightModeManager.IsBlightModeActive)
            {
                return true;
            }

            if (enchantment == null || card == null || amount <= 0m)
            {
                return true;
            }

            int requestedAmount = Math.Max(1, decimal.ToInt32(decimal.Round(amount)));
            bool hasDefinition = BlightEnchantmentRegistry.TryGet(enchantment.Id, requestedAmount, out BlightEnchantmentDefinition definition);
            bool requiresCompositeCompatibility = card.Enchantment is BlightCompositeEnchantment
                || (card.Enchantment != null && BlightEnchantmentRegistry.TryGet(card.Enchantment, out _));

            if (!requiresCompositeCompatibility && !hasDefinition && enchantment is not IBlightEnchantment)
            {
                return true;
            }

            if (!requiresCompositeCompatibility && hasDefinition && !definition.SupportsComposite)
            {
                return true;
            }

            var rarity = hasDefinition
                ? definition.Rarity
                : BlightEnchantmentRarity.Common;
            bool isNegative = rarity == BlightEnchantmentRarity.Negative;

            bool applied = BlightEnchantmentManager.TryApply(
                card,
                enchantment,
                requestedAmount,
                rarity,
                isNegative);

            if (!applied)
            {
                Log.Info($"[Blight][EnchantTrace] CardCmd.Enchant short-circuit: composite-compatible apply rejected, card={card.Id}, enchant={enchantment.Id}, amount={requestedAmount}");
                __result = card.Enchantment;
                return false;
            }

            __result = card.Enchantment;
            return false;
        }
    }
}
