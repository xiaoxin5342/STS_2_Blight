using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BlightMod.Enchantments.CustomEnchantments
{
    public sealed class BlightBlockEnchantment : EnchantmentModel, IBlightEnchantment
    {
        public override bool ShowAmount => true;

        public override int DisplayAmount => (int)Amount;

        public override bool CanEnchantCardType(CardType cardType)
        {
            return cardType == CardType.Skill || cardType == CardType.Attack;
        }

        public override bool CanEnchant(CardModel card)
        {
            return base.CanEnchant(card) && card.GainsBlock;
        }

        public override decimal EnchantBlockAdditive(decimal originalBlock, ValueProp props)
        {
            if (!props.HasFlag(ValueProp.Move) || props.HasFlag(ValueProp.Unpowered))
            {
                return 0m;
            }

            return Amount;
        }

        public bool CanApplyTo(CardModel card)
        {
            if (card == null || !CanEnchantCardType(card.Type) || !card.GainsBlock)
            {
                return false;
            }

            return card.Pile == null
                || card.Pile.Type != PileType.Deck
                || !card.Keywords.Contains(CardKeyword.Unplayable);
        }
    }
}
