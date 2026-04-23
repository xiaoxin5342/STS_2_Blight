using System.Collections.Generic;
using BlightMod.Core;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

namespace BlightMod.Patches
{
    [HarmonyPatch(typeof(CardModel), nameof(CardModel.AddKeyword), new[] { typeof(CardKeyword) })]
    internal static class CardModelAddKeywordOrderPatch
    {
        [HarmonyPostfix]
        private static void Postfix(CardModel __instance)
        {
            NormalizeKeywordOrder(__instance);
        }

        private static void NormalizeKeywordOrder(CardModel? card)
        {
            CardKeywordOrderPatchHelper.Normalize(card);
        }
    }

    [HarmonyPatch(typeof(CardModel), nameof(CardModel.RemoveKeyword), new[] { typeof(CardKeyword) })]
    internal static class CardModelRemoveKeywordOrderPatch
    {
        [HarmonyPostfix]
        private static void Postfix(CardModel __instance)
        {
            NormalizeKeywordOrder(__instance);
        }

        private static void NormalizeKeywordOrder(CardModel? card)
        {
            CardKeywordOrderPatchHelper.Normalize(card);
        }
    }

    internal static class CardKeywordOrderPatchHelper
    {
        private static readonly System.Reflection.FieldInfo? KeywordsField = AccessTools.Field(typeof(CardModel), "_keywords");

        public static void Normalize(CardModel? card)
        {
            if (!BlightModeManager.IsBlightModeActive || card == null || KeywordsField == null)
            {
                return;
            }

            if (KeywordsField.GetValue(card) is not List<CardKeyword> keywords || keywords.Count <= 1)
            {
                return;
            }

            keywords.Sort();
        }
    }
}