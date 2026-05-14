using System;
using System.Collections.Generic;
using BlightMod.Core;
using MegaCrit.Sts2.Core.Logging;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models;
using BlightMod.Enchantments.CustomEnchantments;

namespace BlightMod.Enchantments.Patches
{
    [HarmonyPatch(typeof(CardCmd), nameof(CardCmd.Enchant), new[] { typeof(EnchantmentModel), typeof(CardModel), typeof(decimal) })]
    public static class CardCmdEnchantPatch
    {
        // Vanilla enchantments whose internal state tracking breaks inside BlightCompositeEnchantment
        // because runtime sub-enchantment instances are periodically recreated.
        // Map them to blight equivalents that derive state from stable sources.
        private static readonly Dictionary<string, Func<EnchantmentModel>> VanillaRedirects = new()
        {
            ["MOMENTUM"] = static () => ModelDb.Enchantment<BlightMomentumEnchantment>().ToMutable(),
        };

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

            enchantment = RedirectVanillaEnchantment(enchantment);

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

        private static EnchantmentModel RedirectVanillaEnchantment(EnchantmentModel enchantment)
        {
            string? entry = enchantment?.Id?.Entry;
            if (string.IsNullOrEmpty(entry) || !VanillaRedirects.TryGetValue(entry, out Func<EnchantmentModel>? factory))
            {
                return enchantment;
            }

            EnchantmentModel blightEquivalent = factory();
            blightEquivalent.Amount = enchantment.Amount;
            return blightEquivalent;
        }
    }
}
