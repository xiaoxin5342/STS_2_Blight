using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BlightMod.Enchantments.CustomEnchantments.Series
{
    public abstract class BlightSharpSeriesEnchantment : EnchantmentModel, IBlightEnchantment
    {
        protected abstract int DamageBonus { get; }

        protected abstract int DisplayBonus { get; }

        protected abstract BlightEnchantmentRarity TierRarity { get; }

        public override bool ShowAmount => true;

        public override int DisplayAmount => DisplayBonus;

        public override bool CanEnchantCardType(CardType cardType)
        {
            return cardType == CardType.Attack;
        }

        public override decimal EnchantDamageAdditive(decimal originalDamage, ValueProp props)
        {
            if (!props.HasFlag(ValueProp.Move) || props.HasFlag(ValueProp.Unpowered))
            {
                return 0m;
            }

            return DamageBonus;
        }

        public BlightEnchantmentRarity Rarity => TierRarity;

        public bool CanApplyTo(CardModel card)
        {
            return card != null && CanEnchantCardType(card.Type);
        }

        public bool AllowDuplicateInstances => true;

        public int? MaxDuplicateInstancesPerCard => null;
    }
}