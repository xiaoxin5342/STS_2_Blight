using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BlightMod.Enchantments.CustomEnchantments.Series
{
    public abstract class BlightBlockSeriesEnchantment : EnchantmentModel, IBlightEnchantment
    {
        protected abstract int BlockBonus { get; }

        protected abstract int DisplayBonus { get; }

        protected abstract BlightEnchantmentRarity TierRarity { get; }

        public override bool ShowAmount => true;

        public override int DisplayAmount => DisplayBonus;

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

            return BlockBonus;
        }

        public BlightEnchantmentRarity Rarity => TierRarity;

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

        public bool AllowDuplicateInstances => true;

        public int? MaxDuplicateInstancesPerCard => null;
    }
}