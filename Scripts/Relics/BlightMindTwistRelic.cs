using System.Linq;
using System.Threading.Tasks;
using BlightMod.Core;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace BlightMod.Relics;

public sealed class BlightMindTwistRelic : RelicModel
{
    private const int TriggerEveryTurns = 2;
    private int _ownerTurnCounter;

    public override RelicRarity Rarity => RelicRarity.Event;

    public override string PackedIconPath => ModelDb.Power<CorruptionPower>().IconPath;

    protected override string BigIconPath => ModelDb.Power<CorruptionPower>().ResolvedBigIconPath;

    public override bool IsAllowed(IRunState runState)
    {
        return BlightModeManager.IsBlightModeActive && base.IsAllowed(runState);
    }

    public override async Task AfterTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
    {
        if (side != base.Owner.Creature.Side)
        {
            return;
        }

        _ownerTurnCounter++;
        if (_ownerTurnCounter < TriggerEveryTurns)
        {
            return;
        }

        _ownerTurnCounter = 0;

        var statusPool = ModelDb.CardPool<StatusCardPool>()
            .GetUnlockedCards(base.Owner.UnlockState, base.Owner.RunState.CardMultiplayerConstraint)
            .Where(card => card.Type == CardType.Status)
            .ToList();

        CardModel? picked = base.Owner.RunState.Rng.Niche.NextItem(statusPool);
        if (picked == null)
        {
            return;
        }

        CardModel generated = base.Owner.Creature.CombatState.CreateCard(picked, base.Owner);
        Flash();
        await BlightMod.Compat.BetaCompat.AddGeneratedCardToCombatCompat(generated, PileType.Draw, addedByPlayer: true, CardPilePosition.Top);
    }

    public override Task AfterRoomEntered(AbstractRoom room)
    {
        if (room is CombatRoom)
        {
            _ownerTurnCounter = 0;
        }

        return Task.CompletedTask;
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        _ownerTurnCounter = 0;
        return Task.CompletedTask;
    }
}
