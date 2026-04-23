using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BlightMod.Enchantments.CustomEnchantments.Series
{
    public abstract class BlightAdroitSeriesEnchantment : EnchantmentModel, IBlightEnchantment
    {
        protected abstract decimal BlockAmount { get; }

        protected abstract int DisplayBlockAmount { get; }

        protected abstract BlightEnchantmentRarity TierRarity { get; }

        public override int DisplayAmount => DisplayBlockAmount;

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

        public BlightEnchantmentRarity Rarity => TierRarity;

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