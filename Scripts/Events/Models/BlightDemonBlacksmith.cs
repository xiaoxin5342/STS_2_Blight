using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using BlightMod.Core;
using BlightMod.Enchantments;
using BlightMod.Rewards;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace BlightMod.Events.Models;

public sealed class BlightDemonBlacksmith : CustomEventModel
{
    private const string EventsTable = "events";
    private const string ErrorLocalizationKey = "ERROR";

    private const string PageInitial = "INITIAL";
    private const string PageForge = "FORGE";
    private const string PageDone = "DONE";

    private const decimal TriggerHpThreshold = 30m;
    private const decimal ForgeMaxHpLoss = 30m;
    private const decimal StitchHpLoss = 20m;
    private const decimal PaymentGoldCost = 100m;

    public override string? CustomInitialPortraitPath => "res://images/events/battleworn_dummy.png";

    public override LocString InitialDescription => BuildPageDescription(PageInitial);

    public override bool IsAllowed(IRunState runState)
    {
        if (!BlightModeManager.IsBlightModeActive)
        {
            return false;
        }

        return runState.Players.All(HasTriggerHealth);
    }

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        return new[]
        {
            new EventOption(this, EnterForge, BuildOptionKey(PageInitial, "APPROACH")),
        };
    }

    private Task EnterForge()
    {
        SetEventState(
            BuildPageDescription(PageForge),
            BuildForgeOptions());  // 改用动态构建的选项列表

        return Task.CompletedTask;
    }

    // 新增：动态构建 Forge 页面的选项（参考 GoldenLoop 的 BuildTradeOptions）
    private IReadOnlyList<EventOption> BuildForgeOptions()
    {
        List<EventOption> options = new List<EventOption>
        {
            new EventOption(this, Forge, BuildOptionKey(PageForge, "FORGE")),
            new EventOption(this, Stitch, BuildOptionKey(PageForge, "STITCH")),
        };

        bool canPay = Owner != null && Owner.Gold >= (int)PaymentGoldCost;
        options.Add(canPay
            ? new EventOption(this, Payment, BuildOptionKey(PageForge, "PAYMENT"))
            : new EventOption(this, null, BuildOptionKey(PageForge, "PAYMENT_LOCKED"))); // 锁定选项

        return options;
    }

    private async Task Forge()
    {
        if (Owner?.Creature == null)
        {
            SetEventFinished(BuildPageDescription(PageDone));
            return;
        }

        await CreatureCmd.LoseMaxHp(new BlockingPlayerChoiceContext(), Owner.Creature, ForgeMaxHpLoss, isFromCard: false);
        await RewardsCmd.OfferCustom(Owner, new List<Reward>
        {
            new ForgeRewardItem(BlightEnchantmentRarity.UltraRare, Owner),
        });

        SetEventFinished(BuildPageDescription(PageDone));
    }

    private async Task Stitch()
    {
        if (Owner?.Creature == null)
        {
            SetEventFinished(BuildPageDescription(PageDone));
            return;
        }

        await CreatureCmd.Damage(
            new BlockingPlayerChoiceContext(),
            Owner.Creature,
            StitchHpLoss,
            ValueProp.Unblockable | ValueProp.Unpowered,
            null,
            null);

        RelicModel relic = RelicFactory.PullNextRelicFromFront(Owner, RelicRarity.Rare).ToMutable();
        await RelicCmd.Obtain(relic, Owner);

        SetEventFinished(BuildPageDescription(PageDone));
    }

    private async Task Payment()
    {
        if (Owner?.RunState is not RunState state)
        {
            SetEventFinished(BuildPageDescription(PageDone));
            return;
        }

        await PlayerCmd.LoseGold(PaymentGoldCost, Owner);

        CardModel? rareCard = RollRandomRareCard(Owner, state);
        if (rareCard != null)
        {
            await CardPileCmd.Add(rareCard, PileType.Deck);
        }

        SetEventFinished(BuildPageDescription(PageDone));
    }

    private static bool HasTriggerHealth(MegaCrit.Sts2.Core.Entities.Players.Player player)
    {
        return player?.Creature != null && player.Creature.CurrentHp > TriggerHpThreshold;
    }

    private static CardModel? RollRandomRareCard(MegaCrit.Sts2.Core.Entities.Players.Player owner, RunState runState)
    {
        List<CardModel> classRares = owner.Character.CardPool
            .GetUnlockedCards(owner.UnlockState, owner.RunState.CardMultiplayerConstraint)
            .Where(static c => c.Rarity == CardRarity.Rare && c.CanBeGeneratedInCombat)
            .ToList();

        List<CardModel> colorlessRares = ModelDb.CardPool<ColorlessCardPool>()
            .GetUnlockedCards(owner.UnlockState, owner.RunState.CardMultiplayerConstraint)
            .Where(static c => c.Rarity == CardRarity.Rare && c.CanBeGeneratedInCombat)
            .ToList();

        List<CardModel> candidates = classRares
            .Concat(colorlessRares)
            .GroupBy(c => c.Id)
            .Select(static g => g.First())
            .ToList();

        if (candidates.Count <= 0)
        {
            return null;
        }

        int pickedIndex = runState.Rng.Niche.NextInt(candidates.Count);
        CardModel picked = candidates[pickedIndex];
        return runState.CreateCard(picked, owner);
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