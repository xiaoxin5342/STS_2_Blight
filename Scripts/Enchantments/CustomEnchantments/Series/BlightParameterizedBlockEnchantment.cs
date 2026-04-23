using System.Reflection;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BlightMod.Enchantments.CustomEnchantments.Series
{
    public abstract class BlightParameterizedBlockEnchantment : EnchantmentModel, IBlightEnchantment
    {
        private static readonly MethodInfo? IsPoweredBlockMethod = typeof(ValueProp).Assembly
            .GetType("MegaCrit.Sts2.Core.ValueProps.ValuePropExtensions")?
            .GetMethod("IsPoweredCardOrMonsterMoveBlock", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

        protected abstract int BlockBonus { get; }

        public override bool ShowAmount => true;

        public override int DisplayAmount => BlockBonus;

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
            bool isPowered = false;
            if (IsPoweredBlockMethod != null)
            {
                isPowered = (bool)IsPoweredBlockMethod.Invoke(null, new object[] { props });
            }

            return isPowered ? BlockBonus : 0m;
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

        public bool AllowDuplicateInstances => true;

        public int? MaxDuplicateInstancesPerCard => null;
    }
}