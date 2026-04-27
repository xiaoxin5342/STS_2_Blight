using System;
using System.Threading.Tasks;
using BlightMod.Core;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace BlightMod.Relics
{
    public sealed class BlightTimeMazeRelic : RelicModel
    {
        private const int PlayLimitPerTurn = 15;

        private int _cardsPlayedThisTurn;

        public override RelicRarity Rarity => RelicRarity.Event;

        public override string PackedIconPath => ModelDb.Power<MayhemPower>().IconPath;

        protected override string BigIconPath => ModelDb.Power<MayhemPower>().ResolvedBigIconPath;

        public override bool ShowCounter => CombatManager.Instance.IsInProgress;

        public override int DisplayAmount
        {
            get
            {
                if (base.IsCanonical)
                {
                    return 0;
                }

                return Math.Max(0, PlayLimitPerTurn - _cardsPlayedThisTurn);
            }
        }

        public override bool IsAllowed(IRunState runState)
        {
            return BlightModeManager.IsBlightModeActive && base.IsAllowed(runState);
        }

        public override bool ShouldPlay(CardModel card, AutoPlayType _)
        {
            if (card.Owner != base.Owner)
            {
                return true;
            }

            return _cardsPlayedThisTurn < PlayLimitPerTurn;
        }

        public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
        {
            if (cardPlay.Card.Owner != base.Owner)
            {
                return Task.CompletedTask;
            }

            _cardsPlayedThisTurn++;
            UpdateCounterAndStatus();
            return Task.CompletedTask;
        }

        public override Task AfterRoomEntered(AbstractRoom room)
        {
            if (room is not CombatRoom)
            {
                return Task.CompletedTask;
            }

            ResetTurnCounter();
            return Task.CompletedTask;
        }

        #if STS2_BETA104
        public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, ICombatState combatState)
        #else
        public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, CombatState combatState)
        #endif
        {
            if (side != base.Owner.Creature.Side)
            {
                return Task.CompletedTask;
            }

            ResetTurnCounter();
            return Task.CompletedTask;
        }

        public override Task AfterCombatEnd(CombatRoom room)
        {
            ResetTurnCounter();
            return Task.CompletedTask;
        }

        private void ResetTurnCounter()
        {
            _cardsPlayedThisTurn = 0;
            UpdateCounterAndStatus();
        }

        private void UpdateCounterAndStatus()
        {
            Status = DisplayAmount > 0 ? RelicStatus.Active : RelicStatus.Disabled;
            InvokeDisplayAmountChanged();
        }
    }
}