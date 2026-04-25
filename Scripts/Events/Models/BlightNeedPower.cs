using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using BlightMod.Core;
using BlightMod.Enchantments;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using BlightMod.Rewards;

namespace BlightMod.Events.Models;

public sealed class BlightNeedPower : CustomEventModel
{
    private const string EventsTable = "events";
    private const string ErrorLocalizationKey = "ERROR";

    private const string PageInitial = "INITIAL";
    private const string PageDone = "DONE";

    private const decimal LoseMaxHpRatio = 0.10m;

    public override string? CustomInitialPortraitPath => "res://images/events/battleworn_dummy.png";

    public override LocString InitialDescription => BuildPageDescription(PageInitial);

    public override bool IsAllowed(IRunState runState)
    {
        if (!BlightModeManager.IsBlightModeActive)
        {
            return false;
        }

        return IsThirdAct(runState.CurrentActIndex);
    }

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        return new[]
        {
            new EventOption(this, GainPower, BuildOptionKey(PageInitial, "GAIN")),
            new EventOption(this, GiveUpPower, BuildOptionKey(PageInitial, "GIVE_UP")),
        };
    }

    private Task GainPower()
    {
        if (Owner?.RunState is not RunState state || Owner.Deck == null)
        {
            SetEventFinished(BuildPageDescription(PageDone));
            return Task.CompletedTask;
        }

        foreach (CardModel card in Owner.Deck.Cards.ToList())
        {
            ApplyPowerEnchantments(card, state);
        }

        SetEventFinished(BuildPageDescription(PageDone));
        return Task.CompletedTask;
    }

   private async Task GiveUpPower()
{
    if (Owner?.Creature == null)
    {
        SetEventFinished(BuildPageDescription(PageDone));
        return;
    }

    decimal maxHpLoss = CalculatePercentRoundUp(Owner.Creature.MaxHp, LoseMaxHpRatio);
    await CreatureCmd.LoseMaxHp(new BlockingPlayerChoiceContext(), Owner.Creature, maxHpLoss, isFromCard: false);

    int removableCount = Owner.Deck?.Cards.Count(static c => c.IsRemovable) ?? 0;
    int removeAmount = Math.Min(2, removableCount);
    if (removeAmount > 0)
    {
        IReadOnlyList<CardModel> cardsToRemove = await ForgeLocalSelection.SelectDeckGenericMany(
            Owner,
            new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt, removeAmount),
            filter: static c => c.IsRemovable,
            sortingOrder: null);

        if (cardsToRemove != null && cardsToRemove.Count > 0)
        {
            await CardPileCmd.RemoveFromDeck(cardsToRemove);
        }
    }

    SetEventFinished(BuildPageDescription(PageDone));
}

//
        // int removableCount = Owner.Deck?.Cards.Count(static c => c.IsRemovable) ?? 0;
        // int removeAmount = Math.Min(2, removableCount);
        // if (removeAmount > 0)
        // {
        //     await CardSelectCmd.FromDeckForRemoval(
        //         Owner,
        //         new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt, removeAmount)
        //         {
        //             Cancelable = false,
        //             RequireManualConfirmation = true,
        //         },
        //         static c => c.IsRemovable);
        // }

    //     SetEventFinished(BuildPageDescription(PageDone));
    // }

    private static void ApplyPowerEnchantments(CardModel card, RunState state)
    {
        if (card == null)
        {
            return;
        }

        IReadOnlyList<BlightEnchantmentEntry> existing = BlightEnchantmentManager.GetEntries(card);
        if (existing.Count < BlightCompositeEnchantment.MaxEntries
            && BlightEnchantmentPool.TryCreateCurseFromRarity(card, BlightEnchantmentRarity.Uncommon, existing, state.Rng.Niche, out EnchantmentModel? curse)
            && curse != null)
        {
            int curseAmount = Math.Max(1, decimal.ToInt32(decimal.Round(curse.Amount)));
            BlightEnchantmentManager.TryApply(card, curse, curseAmount, BlightEnchantmentRarity.Uncommon, isNegative: true, source: "BlightNeedPower.GainPower.Curse");
        }

        while (BlightEnchantmentManager.GetEntries(card).Count < BlightCompositeEnchantment.MaxEntries)
        {
            if (!TryApplyPositiveFill(card, state))
            {
                break;
            }
        }
    }

    private static bool TryApplyPositiveFill(CardModel card, RunState state)
    {
        BlightEnchantmentRarity rolledTier = BlightEnchantmentPool.RollCardRewardRarity(
            state.Rng.CombatCardGeneration,
            isElite: true,
            isMutant: false,
            state.CurrentActIndex);

        foreach (BlightEnchantmentRarity tier in BuildEliteRewardFallbackChain(rolledTier))
        {
            IReadOnlyList<BlightEnchantmentEntry> existing = BlightEnchantmentManager.GetEntries(card);
            if (!BlightEnchantmentPool.TryCreateFromCardRewardRarity(card, tier, existing, state.Rng.CombatCardGeneration, out EnchantmentModel? enchantment)
                || enchantment == null)
            {
                continue;
            }

            BlightEnchantmentRarity finalRarity = BlightEnchantmentRegistry.TryGet(enchantment.Id, tier, out BlightEnchantmentDefinition definition)
                ? definition.Rarity
                : tier;

            if (finalRarity == BlightEnchantmentRarity.Negative)
            {
                continue;
            }

            int amount = Math.Max(1, decimal.ToInt32(decimal.Round(enchantment.Amount)));
            return BlightEnchantmentManager.TryApply(card, enchantment, amount, finalRarity, isNegative: false, source: "BlightNeedPower.GainPower.Fill");
        }

        return false;
    }

    private static IEnumerable<BlightEnchantmentRarity> BuildEliteRewardFallbackChain(BlightEnchantmentRarity rolledTier)
    {
        yield return rolledTier;

        BlightEnchantmentRarity[] fallback = rolledTier switch
        {
            BlightEnchantmentRarity.UltraRare => new[] { BlightEnchantmentRarity.Rare, BlightEnchantmentRarity.Uncommon, BlightEnchantmentRarity.Common },
            BlightEnchantmentRarity.Rare => new[] { BlightEnchantmentRarity.Uncommon, BlightEnchantmentRarity.Common, BlightEnchantmentRarity.UltraRare },
            BlightEnchantmentRarity.Uncommon => new[] { BlightEnchantmentRarity.Common, BlightEnchantmentRarity.Rare, BlightEnchantmentRarity.UltraRare },
            _ => new[] { BlightEnchantmentRarity.Uncommon, BlightEnchantmentRarity.Rare, BlightEnchantmentRarity.UltraRare },
        };

        foreach (BlightEnchantmentRarity tier in fallback)
        {
            if (tier != rolledTier)
            {
                yield return tier;
            }
        }
    }

    private static bool IsThirdAct(int currentActIndex)
    {
        // Different builds may report Act 3 as index 2 or 3.
        return currentActIndex == 2 || currentActIndex == 3;
    }

    private static decimal CalculatePercentRoundUp(decimal value, decimal ratio)
    {
        return Math.Max(1m, Math.Ceiling(value * ratio));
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
        const string prefix = "BLIGHTMOD-";
        if (Id.Entry.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return Id.Entry.Substring(prefix.Length);
        }

        return Id.Entry;
    }
}