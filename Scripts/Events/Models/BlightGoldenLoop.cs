using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using BlightMod.Core;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Runs;

namespace BlightMod.Events.Models;

public sealed class BlightGoldenLoop : CustomEventModel
{
    private const string EventsTable = "events";
    private const string ErrorLocalizationKey = "ERROR";

    private const string PageTrade = "TRADE";
    private const string PageDone = "DONE";

    private const decimal MinHpRequirement = 10m;
    private const decimal SellBloodMaxHpLoss = 4m;
    private const decimal SellBloodGoldGain = 99m;
    private const decimal BuyBloodGoldCost = 99m;
    private const decimal BuyBloodHealRatio = 0.20m;

    public override string? CustomInitialPortraitPath => "res://images/events/battleworn_dummy.png";

    public override LocString InitialDescription => BuildPageDescription(PageTrade);

    public override bool IsAllowed(IRunState runState)
    {
        if (!BlightModeManager.IsBlightModeActive)
        {
            return false;
        }

        if (BlightModeManager.BlightAscensionLevel <= 0)
        {
            return false;
        }

        return runState.Players.All(HasEnoughHealth);
    }

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        return BuildTradeOptions();
    }

    private async Task SellBlood()
    {
        if (Owner?.Creature == null)
        {
            SetEventFinished(BuildPageDescription(PageDone));
            return;
        }

        await CreatureCmd.LoseMaxHp(new BlockingPlayerChoiceContext(), Owner.Creature, SellBloodMaxHpLoss, isFromCard: false);
        await PlayerCmd.GainGold(SellBloodGoldGain, Owner);

        SetEventState(BuildPageDescription(PageTrade), BuildTradeOptions());
    }

    private async Task BuyBloodAndLeave()
    {
        if (Owner?.Creature == null)
        {
            SetEventFinished(BuildPageDescription(PageDone));
            return;
        }

        await PlayerCmd.LoseGold(BuyBloodGoldCost, Owner);

        decimal healAmount = Math.Max(1m, Math.Ceiling(Owner.Creature.MaxHp * BuyBloodHealRatio));
        await CreatureCmd.Heal(Owner.Creature, healAmount);

        SetEventFinished(BuildPageDescription(PageDone));
    }

    private IReadOnlyList<EventOption> BuildTradeOptions()
    {
        List<EventOption> options = new List<EventOption>
        {
            new EventOption(this, SellBlood, BuildOptionKey(PageTrade, "SELL_BLOOD")),
        };

        bool canBuyBlood = Owner != null && (decimal)Owner.Gold >= BuyBloodGoldCost;
        options.Add(canBuyBlood
            ? new EventOption(this, BuyBloodAndLeave, BuildOptionKey(PageTrade, "BUY_BLOOD"))
            : new EventOption(this, null, BuildOptionKey(PageTrade, "BUY_BLOOD_LOCKED")));

        return options;
    }

    private static bool HasEnoughHealth(MegaCrit.Sts2.Core.Entities.Players.Player player)
    {
        return player?.Creature != null && player.Creature.CurrentHp >= MinHpRequirement;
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