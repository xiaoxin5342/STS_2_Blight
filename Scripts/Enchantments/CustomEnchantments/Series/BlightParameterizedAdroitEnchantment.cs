using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BlightMod.Enchantments.CustomEnchantments.Series
{
    public abstract class BlightParameterizedAdroitEnchantment : EnchantmentModel, IBlightEnchantment
    {
        protected abstract decimal BlockAmount { get; }

        public override int DisplayAmount => (int)BlockAmount;

        public override bool ShowAmount => true;

        public override bool CanEnchantCardType(CardType cardType)
        {
            return cardType != CardType.None
                && cardType != CardType.Status
                && cardType != CardType.Curse;
        }

        public override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay? cardPlay)
        {
            if (Card?.Owner?.Creature == null)
            {
                return;
            }

            await CreatureCmd.GainBlock(Card.Owner.Creature, BlockAmount, ValueProp.Move, cardPlay);
        }

        public override void RecalculateValues()
        {
        }

        public bool CanApplyTo(CardModel card)
        {
            return card != null
                && CanEnchantCardType(card.Type)
                && !card.Keywords.Contains(CardKeyword.Unplayable);
        }

        public bool AllowDuplicateInstances => true;

        public int? MaxDuplicateInstancesPerCard => null;
    }
}