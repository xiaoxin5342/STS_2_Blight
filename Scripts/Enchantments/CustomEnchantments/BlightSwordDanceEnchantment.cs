using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BlightMod.Enchantments.CustomEnchantments
{
    public sealed class BlightSwordDanceEnchantment : EnchantmentModel, IBlightEnchantment
    {
        public override bool ShowAmount => true;

        public override int DisplayAmount => (int)Amount;

        public override bool CanEnchantCardType(CardType cardType)
        {
            return cardType != CardType.None
                && cardType != CardType.Status
                && cardType != CardType.Curse;
        }

        public override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay? cardPlay)
        {
            if (Card?.Owner?.Creature?.CombatState == null)
            {
                return;
            }

            await CreatureCmd.Damage(
                choiceContext,
                Card.Owner.Creature.CombatState.HittableEnemies,
                Amount,
                ValueProp.Unpowered,
                Card.Owner.Creature);
        }

        public bool CanApplyTo(CardModel card)
        {
            return card != null
                && CanEnchantCardType(card.Type)
                && !card.Keywords.Contains(CardKeyword.Unplayable);
        }
    }
}
