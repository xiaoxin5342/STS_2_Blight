using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Enchantments;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BlightMod.Enchantments.CustomEnchantments.Series
{
    public abstract class BlightParameterizedVigorousEnchantment : EnchantmentModel, IBlightEnchantment
    {
        protected abstract int DamageBonus { get; }

        public override bool ShowAmount => true;

        public override int DisplayAmount => DamageBonus;

        public override bool CanEnchantCardType(CardType cardType)
        {
            return cardType == CardType.Attack;
        }

        public override decimal EnchantDamageAdditive(decimal originalDamage, ValueProp props)
        {
            if (Status != EnchantmentStatus.Normal)
            {
                return 0m;
            }

            if (!props.HasFlag(ValueProp.Move) || props.HasFlag(ValueProp.Unpowered))
            {
                return 0m;
            }

            return DamageBonus;
        }

        public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
        {
            if (cardPlay.Card != Card)
            {
                return Task.CompletedTask;
            }

            Status = EnchantmentStatus.Disabled;
            return Task.CompletedTask;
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