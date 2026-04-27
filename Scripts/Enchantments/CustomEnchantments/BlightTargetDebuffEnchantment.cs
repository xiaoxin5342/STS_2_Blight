using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace BlightMod.Enchantments.CustomEnchantments
{
    public sealed class BlightTargetDebuffEnchantment : EnchantmentModel, IBlightEnchantment
    {
        public override bool ShowAmount => true;

        public override int DisplayAmount => 1;

        public override bool CanEnchantCardType(CardType cardType)
        {
            return cardType == CardType.Attack;
        }

        public override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay? cardPlay)
        {
            if (cardPlay?.Target == null || Card?.Owner?.Creature == null)
            {
                return;
            }

            switch ((int)Amount)
            {
                case 1:
                    await BlightMod.Compat.BetaCompat.ApplyPower<VulnerablePower>(cardPlay.Target, 1m, Card.Owner.Creature, null);
                    break;
                case 2:
                    await BlightMod.Compat.BetaCompat.ApplyPower<WeakPower>(cardPlay.Target, 1m, Card.Owner.Creature, null);
                    break;
                case 3:
                    await BlightMod.Compat.BetaCompat.ApplyPower<FrailPower>(cardPlay.Target, 1m, Card.Owner.Creature, null);
                    break;
            }
        }

        public bool CanApplyTo(CardModel card)
        {
            return card != null
                && CanEnchantCardType(card.Type)
                && card.TargetType == TargetType.AnyEnemy
                && !card.Keywords.Contains(CardKeyword.Unplayable);
        }
    }
}
