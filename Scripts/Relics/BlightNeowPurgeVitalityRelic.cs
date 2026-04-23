using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BlightMod.Core;
using BlightMod.Rewards;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace BlightMod.Relics;

public sealed class BlightNeowPurgeVitalityRelic : RelicModel
{
    public override RelicRarity Rarity => RelicRarity.Event;

    public override string PackedIconPath => ModelDb.Relic<PreciseScissors>().PackedIconPath;

    protected override string BigIconPath => ModelDb.Relic<PreciseScissors>().IconPath;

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

        CardModel? removeCard = await ForgeLocalSelection.SelectDeckForRemoval(
            base.Owner,
            new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt, 1));
        if (removeCard != null)
        {
            await CardPileCmd.RemoveFromDeck(new List<CardModel> { removeCard });
        }

        decimal hpLoss = Math.Max(1m, Math.Ceiling(base.Owner.Creature.MaxHp * 0.15m));
        await CreatureCmd.Damage(new BlockingPlayerChoiceContext(), base.Owner.Creature, hpLoss, ValueProp.Unblockable | ValueProp.Unpowered, null, null);

        CardModel? transformCard = await ForgeLocalSelection.SelectDeckGeneric(
            base.Owner,
            new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, 1),
            filter: static card => card.IsRemovable,
            sortingOrder: null);
        if (transformCard != null)
        {
            await CardCmd.TransformToRandom(transformCard, base.Owner.RunState.Rng.Niche);
        }
    }
}
