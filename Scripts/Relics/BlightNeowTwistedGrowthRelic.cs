using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BlightMod.Core;
using BlightMod.Enchantments;
using BlightMod.Rewards;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;

namespace BlightMod.Relics;

public sealed class BlightNeowTwistedGrowthRelic : RelicModel
{
    public override RelicRarity Rarity => RelicRarity.Event;

    public override string PackedIconPath => ModelDb.Relic<NewLeaf>().PackedIconPath;

    protected override string BigIconPath => ModelDb.Relic<NewLeaf>().IconPath;

    public override bool IsAllowed(IRunState runState)
    {
        return BlightModeManager.IsBlightModeActive && base.IsAllowed(runState);
    }

    public override async Task AfterObtained()
    {
        if (base.Owner?.RunState == null)
        {
            return;
        }

        IReadOnlyList<CardModel> selectedCards = await ForgeLocalSelection.SelectDeckGenericMany(
            base.Owner,
            new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, 2),
            filter: static card => card.IsRemovable,
            sortingOrder: null);

        foreach (CardModel selected in selectedCards)
        {
            CardPileAddResult transformed = await CardCmd.TransformToRandom(selected, base.Owner.RunState.Rng.Niche);
            if (transformed.success && transformed.cardAdded != null)
            {
                ApplyRandomCurseEnchantment(transformed.cardAdded, base.Owner.RunState.Rng.Niche);
            }
        }
    }

    private static void ApplyRandomCurseEnchantment(CardModel card, Rng rng)
    {
        IReadOnlyList<BlightEnchantmentEntry> existing = BlightEnchantmentManager.GetEntries(card);
        if (BlightEnchantmentPool.TryCreateCurseFromRarity(card, BlightEnchantmentRarity.Common, existing, rng, out EnchantmentModel? curse)
            && curse != null)
        {
            int amount = Math.Max(1, decimal.ToInt32(decimal.Round(curse.Amount)));
            BlightEnchantmentManager.TryApply(card, curse, amount, BlightEnchantmentRarity.Common, isNegative: true, source: "BlightNeow.TwistedGrowthRelic");
        }
    }
}
