using System;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;

namespace BlightMod.Enchantments.Patches
{
    [HarmonyPatch(typeof(CardModel), nameof(CardModel.EnchantInternal), new[] { typeof(EnchantmentModel), typeof(decimal) })]
    public static class CardModelEnchantInternalTracePatch
    {
        [HarmonyPrefix]
        public static void Prefix(CardModel __instance, EnchantmentModel enchantment, decimal amount)
        {
            if (__instance == null || enchantment == null)
            {
                return;
            }

            bool suspiciousTarget = __instance.Type == CardType.Curse
                || __instance.Type == CardType.Status
                || __instance.Type == CardType.None
                || __instance.IsBasicStrikeOrDefend
                || __instance.Keywords.Contains(CardKeyword.Unplayable);

            bool isBlightEnchant = enchantment is IBlightEnchantment;
            if (!suspiciousTarget && !isBlightEnchant)
            {
                return;
            }

            string[] stack = Environment.StackTrace
                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => s.StartsWith("at ", StringComparison.Ordinal))
                .Take(8)
                .ToArray();

            Log.Warn($"[Blight][EnchantTrace] CardModel.EnchantInternal called: card={__instance.Id}, type={__instance.Type}, basicStrikeOrDefend={__instance.IsBasicStrikeOrDefend}, unplayable={__instance.Keywords.Contains(CardKeyword.Unplayable)}, enchant={enchantment.Id}, enchantType={enchantment.GetType().Name}, isBlightEnchant={isBlightEnchant}, amount={amount}, stack={string.Join(" | ", stack)}");
        }
    }
}
