using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BlightMod.Core;
using BlightMod.Enchantments;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace BlightMod.Campfire.Patches
{
    [HarmonyPatch(typeof(CloneRestSiteOption), nameof(CloneRestSiteOption.OnSelect))]
    public static class CloneRestSiteOptionPatch
    {
        [HarmonyPrefix]
        public static bool Prefix(CloneRestSiteOption __instance, ref Task<bool> __result)
        {
            if (!BlightModeManager.IsBlightModeActive || __instance == null)
            {
                return true;
            }

            Player owner = Traverse.Create(__instance).Property("Owner").GetValue<Player>();
            if (owner?.Deck?.Cards == null)
            {
                return true;
            }

            List<CardModel> cloneTargets = owner.Deck.Cards
                .Where(HasCloneEnchantment)
                .ToList();

            if (cloneTargets.Count == 0)
            {
                return true;
            }

            __result = ExecuteCloneAsync(owner, cloneTargets);
            return false;
        }

        private static bool HasCloneEnchantment(CardModel? card)
        {
            return card != null && BlightEnchantmentRuntimeHelper.HasEnchantment<Clone>(card);
        }

        private static async Task<bool> ExecuteCloneAsync(Player owner, IReadOnlyList<CardModel> cloneTargets)
        {
            List<CardPileAddResult> results = new List<CardPileAddResult>(cloneTargets.Count);
            foreach (CardModel target in cloneTargets)
            {
                CardModel clone = owner.RunState.CloneCard(target);
                results.Add(await CardPileCmd.Add(clone, PileType.Deck));
            }

            CardCmd.PreviewCardPileAdd(results, 1.2f, CardPreviewStyle.MessyLayout);
            return true;
        }
    }
}
