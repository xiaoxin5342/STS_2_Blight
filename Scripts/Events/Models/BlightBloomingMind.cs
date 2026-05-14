using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using BlightMod.Core;
using BlightMod.Events.Models.Encounters;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace BlightMod.Events.Models;

public sealed class BlightBloomingMind : CustomEventModel
{
    private const string EventsTable = "events";
    private const string ErrorLocalizationKey = "ERROR";

    private const string PageInitial = "INITIAL";
    private const string PageDone = "DONE";

    private const decimal GainGoldAmount = 999m;
    private const decimal LoseMaxHpRatio = 0.50m;

    public override bool IsShared => true;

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
            new EventOption(this, Triumph, BuildOptionKey(PageInitial, "TRIUMPH")),
            new EventOption(this, Awakened, BuildOptionKey(PageInitial, "AWAKENED")),
            new EventOption(this, Wealthy, BuildOptionKey(PageInitial, "WEALTHY")),
            new EventOption(this, Painless, BuildOptionKey(PageInitial, "PAINLESS")),
        };
    }

    private Task Triumph()
    {
        if (Owner?.RunState is not RunState state)
        {
            SetEventFinished(BuildPageDescription(PageDone));
            return Task.CompletedTask;
        }

        BlightBloomingMindEventEncounter encounter = (BlightBloomingMindEventEncounter)ModelDb.Encounter<BlightBloomingMindEventEncounter>().ToMutable();
        encounter.Setting = RollActOneBossSetting(state);
        EnterCombatWithoutExitingEvent(encounter, Array.Empty<Reward>(), shouldResumeAfterCombat: true);
        return Task.CompletedTask;
    }

    public override async Task Resume(AbstractRoom room)
    {
        if (Owner == null)
        {
            SetEventFinished(BuildPageDescription(PageDone));
            return;
        }

        RelicModel relic = RelicFactory.PullNextRelicFromFront(Owner, RelicRarity.Rare).ToMutable();
        await RelicCmd.Obtain(relic, Owner);
        SetEventFinished(BuildPageDescription(PageDone));
    }

    private async Task Awakened()
    {
        if (Owner?.Creature == null)
        {
            SetEventFinished(BuildPageDescription(PageDone));
            return;
        }

        decimal maxHpLoss = CalculatePercentRoundUp(Owner.Creature.MaxHp, LoseMaxHpRatio);
        await CreatureCmd.LoseMaxHp(new MegaCrit.Sts2.Core.GameActions.Multiplayer.BlockingPlayerChoiceContext(), Owner.Creature, maxHpLoss, isFromCard: false);

        if (Owner.Deck != null)
        {
            foreach (CardModel card in Owner.Deck.Cards.Where(static c => c.IsUpgradable).ToList())
            {
                CardCmd.Upgrade(card);
            }
        }

        SetEventFinished(BuildPageDescription(PageDone));
    }

    private async Task Wealthy()
    {
        if (Owner == null)
        {
            SetEventFinished(BuildPageDescription(PageDone));
            return;
        }

        await PlayerCmd.GainGold(GainGoldAmount, Owner);
        await CardPileCmd.AddCurseToDeck<Normality>(Owner);
        await CardPileCmd.AddCurseToDeck<Normality>(Owner);

        SetEventFinished(BuildPageDescription(PageDone));
    }

    private async Task Painless()
    {
        if (Owner?.Creature == null)
        {
            SetEventFinished(BuildPageDescription(PageDone));
            return;
        }

        await CreatureCmd.Heal(Owner.Creature, Owner.Creature.MaxHp);
        await CardPileCmd.AddCurseToDeck<Doubt>(Owner);

        SetEventFinished(BuildPageDescription(PageDone));
    }

    private static BlightBloomingMindEventEncounter.BossSetting RollActOneBossSetting(RunState state)
    {
        BlightBloomingMindEventEncounter.BossSetting[] pool =
        {
            BlightBloomingMindEventEncounter.BossSetting.Vantom,
            BlightBloomingMindEventEncounter.BossSetting.CeremonialBeast,
            BlightBloomingMindEventEncounter.BossSetting.SoulFysh,
            BlightBloomingMindEventEncounter.BossSetting.WaterfallGiant,
            BlightBloomingMindEventEncounter.BossSetting.LagavulinMatriarch,
        };

        int index = state.Rng.Niche.NextInt(pool.Length);
        return pool[index];
    }

    private static bool IsThirdAct(int currentActIndex)
    {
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