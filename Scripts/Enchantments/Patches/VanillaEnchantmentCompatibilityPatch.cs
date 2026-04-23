using System;
using System.Linq;
using BlightMod.Core;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

namespace BlightMod.Enchantments.Patches
{
    [HarmonyPatch(typeof(EnchantmentModel), nameof(EnchantmentModel.CanEnchant), new[] { typeof(CardModel) })]
    public static class VanillaEnchantmentCompatibilityPatch
    {
        [HarmonyPostfix]
        public static void Postfix(EnchantmentModel __instance, CardModel card, ref bool __result)
        {
            if (__result
                || !BlightModeManager.IsBlightModeActive
                || __instance == null
                || card == null
                || card.Enchantment == null)
            {
                return;
            }

            if (!IsBlightManagedEnchantment(card.Enchantment))
            {
                return;
            }

            if (!PassesBaseCompatibility(__instance, card))
            {
                return;
            }

            if (!PassesVanillaSpecificRestrictions(__instance, card))
            {
                return;
            }

            if (!PassesDuplicateRules(__instance, card))
            {
                return;
            }

            __result = true;
        }

        private static bool IsBlightManagedEnchantment(EnchantmentModel enchantment)
        {
            return enchantment is BlightCompositeEnchantment
                || BlightEnchantmentRegistry.TryGet(enchantment, out _);
        }

        private static bool PassesBaseCompatibility(EnchantmentModel enchantment, CardModel card)
        {
            CardType type = card.Type;
            if (type == CardType.None || type == CardType.Status || type == CardType.Curse)
            {
                return false;
            }

            if (!enchantment.CanEnchantCardType(type))
            {
                return false;
            }

            if (card.Pile?.Type == PileType.Deck && card.Keywords.Contains(CardKeyword.Unplayable))
            {
                return false;
            }

            return true;
        }

        private static bool PassesVanillaSpecificRestrictions(EnchantmentModel enchantment, CardModel card)
        {
            string typeName = enchantment.GetType().Name;
            return typeName switch
            {
                "Goopy" => card.Tags.Contains(CardTag.Defend),
                "Nimble" => card.GainsBlock,
                "Instinct" => !card.Keywords.Contains(CardKeyword.Unplayable)
                    && !card.EnergyCost.CostsX
                    && card.EnergyCost.GetWithModifiers(CostModifiers.None) > 0,
                "Slither" => !card.Keywords.Contains(CardKeyword.Unplayable)
                    && !card.EnergyCost.CostsX,
                "SoulsPower" => card.Keywords.Contains(CardKeyword.Exhaust),
                _ => true,
            };
        }

        private static bool PassesDuplicateRules(EnchantmentModel enchantment, CardModel card)
        {
            if (enchantment.IsStackable)
            {
                return true;
            }

            if (card.Enchantment is BlightCompositeEnchantment composite)
            {
                if (composite.Entries.Count >= BlightCompositeEnchantment.MaxEntries)
                {
                    return false;
                }

                if (!BlightEnchantmentRegistry.TryGet(enchantment.Id, Math.Max(1, decimal.ToInt32(decimal.Round(enchantment.Amount))), out BlightEnchantmentDefinition definition))
                {
                    return !composite.Entries.Any(entry => entry.EnchantmentId.Equals(enchantment.Id));
                }

                int requestedAmount = Math.Max(1, decimal.ToInt32(decimal.Round(enchantment.Amount)));
                return !composite.Entries.Any(entry => entry.EnchantmentId.Equals(enchantment.Id)
                    && (!definition.DistinguishDuplicatesByAmount || entry.Amount == requestedAmount));
            }

            EnchantmentModel? existingEnchantment = card.Enchantment;
            return existingEnchantment == null || existingEnchantment.GetType() != enchantment.GetType();
        }
    }
}