using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace BlightMod.Enchantments.CustomEnchantments
{
    public sealed class BlightSelfDebuffEnchantment : EnchantmentModel, IBlightEnchantment
    {
        public override bool ShowAmount => true;

        public override int DisplayAmount => 1;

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

            switch ((int)Amount)
            {
                case 1:
                    await BlightMod.Compat.BetaCompat.ApplyPower<WeakPower>(Card.Owner.Creature, 1m, Card.Owner.Creature, null);
                    break;
                case 2:
                    await BlightMod.Compat.BetaCompat.ApplyPower<VulnerablePower>(Card.Owner.Creature, 1m, Card.Owner.Creature, null);
                    break;
                case 3:
                    await BlightMod.Compat.BetaCompat.ApplyPower<FrailPower>(Card.Owner.Creature, 1m, Card.Owner.Creature, null);
                    break;
            }
        }

        public bool CanApplyTo(CardModel card)
        {
            return card != null
                && CanEnchantCardType(card.Type)
                && !card.Keywords.Contains(CardKeyword.Unplayable);
        }
    }
}
