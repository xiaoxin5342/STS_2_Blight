using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using BlightMod.Core;
using BlightMod.Enchantments;
using BlightMod.Rewards;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace BlightMod.Events.Models;

public sealed class BlightPrimitiveTribe : CustomEventModel
{
    private const string EventsTable = "events";
    private const string ErrorLocalizationKey = "ERROR";

    private const string PageInitial = "INITIAL";
    private const string PageTribe = "TRIBE";
    private const string PageDoneWisdom = "DONE_WISDOM";
    private const string PageDoneCourage = "DONE_COURAGE";

    public override string? CustomInitialPortraitPath => "res://images/events/battleworn_dummy.png";

    public override LocString InitialDescription => BuildPageDescription(PageInitial);

    public override bool IsAllowed(IRunState runState)
    {
        if (!BlightModeManager.IsBlightModeActive)
        {
            return false;
        }

        if (BlightModeManager.BlightAscensionLevel < 0)
        {
            return false;
        }

        // Different builds may report Act 1 as index 0 or 1.
        if (runState.CurrentActIndex > 1)
        {
            return false;
        }

        // For multiplayer safety, only inject when every player can satisfy the required branch.
        return runState.Players.All(HasAtLeastThreeBasicStrikes);
    }

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        return new[]
        {
            new EventOption(this, Approach, BuildOptionKey(PageInitial, "APPROACH")),
        };
    }

    private Task Approach()
    {
        SetEventState(
            BuildPageDescription(PageTribe),
            new[]
            {
                new EventOption(this, Wisdom, BuildOptionKey(PageTribe, "WISDOM"), HoverTipFactory.FromCardWithCardHoverTips<GiantRock>()),
                new EventOption(this, Courage, BuildOptionKey(PageTribe, "COURAGE")),
            });

        return Task.CompletedTask;
    }

    private async Task Wisdom()
    {
        if (Owner?.RunState == null)
        {
            SetEventFinished(BuildPageDescription(PageDoneWisdom));
            return;
        }

        IReadOnlyList<CardModel> selected = (await CardSelectCmd.FromDeckForRemoval(
            Owner,
            new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt, 3)
            {
                Cancelable = false,
                RequireManualConfirmation = true,
            },
            IsBasicStrikeCard)).ToList();

        foreach (CardModel card in selected)
        {
            CardPileAddResult? transformed = await CardCmd.TransformTo<GiantRock>(card, CardPreviewStyle.EventLayout);
            if (transformed.HasValue
                && transformed.Value.success
                && transformed.Value.cardAdded != null)
            {
                ApplyRandomRareCurseEnchantment(transformed.Value.cardAdded, Owner.RunState.Rng.Niche);
            }
        }

        SetEventFinished(BuildPageDescription(PageDoneWisdom));
    }

    private async Task Courage()
    {
        if (Owner?.Creature == null)
        {
            SetEventFinished(BuildPageDescription(PageDoneCourage));
            return;
        }

        await CreatureCmd.Damage(
            new BlockingPlayerChoiceContext(),
            Owner.Creature,
            15m,
            ValueProp.Unblockable | ValueProp.Unpowered,
            null,
            null);

        await RewardsCmd.OfferCustom(Owner, new List<Reward>
        {
            new ForgeRewardItem(BlightEnchantmentRarity.Rare, Owner),
        });

        SetEventFinished(BuildPageDescription(PageDoneCourage));
    }

    private static bool HasAtLeastThreeBasicStrikes(MegaCrit.Sts2.Core.Entities.Players.Player player)
    {
        if (player?.Deck == null)
        {
            return false;
        }

        return player.Deck.Cards.Count(IsBasicStrikeCard) >= 3;
    }

    private static bool IsBasicStrikeCard(CardModel card)
    {
        return card != null
            && card.IsRemovable
            && card.Type == CardType.Attack
            && card.IsBasicStrikeOrDefend;
    }

    private static void ApplyRandomRareCurseEnchantment(CardModel card, Rng rng)
    {
        IReadOnlyList<BlightEnchantmentEntry> existing = BlightEnchantmentManager.GetEntries(card);
        if (!BlightEnchantmentPool.TryCreateCurseFromRarity(card, BlightEnchantmentRarity.Rare, existing, rng, out EnchantmentModel? curse)
            || curse == null)
        {
            return;
        }

        int amount = Math.Max(1, decimal.ToInt32(decimal.Round(curse.Amount)));
        BlightEnchantmentManager.TryApply(card, curse, amount, BlightEnchantmentRarity.Rare, isNegative: true, source: "BlightPrimitiveTribe.Wisdom");
    }

    private string BuildOptionKey(string pageName, string optionName)
    {
        string key = $"{BuildLocalizationIdPrefix()}.pages.{pageName}.options.{optionName}";
        string titleKey = $"{key}.title";
        return LocString.Exists(EventsTable, titleKey) ? key : ErrorLocalizationKey;
    }

    private LocString BuildPageDescription(string pageName)
    {
        string key = $"{BuildLocalizationIdPrefix()}.pages.{pageName}.description";
        return LocString.Exists(EventsTable, key)
            ? new LocString(EventsTable, key)
            : new LocString(EventsTable, ErrorLocalizationKey);
    }

    private string BuildLocalizationIdPrefix()
    {
        // BaseLib custom events typically use mod-prefixed ids (for example BLIGHTMOD-...)
        // while localization entries in this project are normalized without the prefix.
        const string prefix = "BLIGHTMOD-";
        if (Id.Entry.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return Id.Entry.Substring(prefix.Length);
        }

        return Id.Entry;
    }
}
