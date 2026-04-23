using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Enchantments;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace BlightMod.Enchantments.CustomEnchantments.Series
{
    public abstract class BlightParameterizedSwiftEnchantment : EnchantmentModel, IBlightEnchantment
    {
        protected abstract decimal DrawAmount { get; }

        public override bool ShowAmount => true;

        public override int DisplayAmount => (int)DrawAmount;

        public override bool CanEnchantCardType(CardType cardType)
        {
            return cardType == CardType.Attack || cardType == CardType.Skill || cardType == CardType.Power;
        }

        public override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay? cardPlay)
        {
            if (cardPlay?.Card != Card || Card?.Owner == null)
            {
                return;
            }

            if (Status != EnchantmentStatus.Normal)
            {
                return;
            }

            await CardPileCmd.Draw(choiceContext, DrawAmount, Card.Owner);
            Status = EnchantmentStatus.Disabled;
        }

        public bool CanApplyTo(CardModel card)
        {
            return card != null
                && CanEnchantCardType(card.Type)
                && (card.Pile == null || card.Pile.Type != PileType.Deck || !card.Keywords.Contains(CardKeyword.Unplayable));
        }

        public bool AllowDuplicateInstances => true;

        public int? MaxDuplicateInstancesPerCard => null;
    }
}