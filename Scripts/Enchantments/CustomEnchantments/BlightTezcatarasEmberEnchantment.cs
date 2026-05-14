using System.Collections.Generic;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Logging;

namespace BlightMod.Enchantments.CustomEnchantments
{
    public sealed class BlightTezcatarasEmberEnchantment : EnchantmentModel, IBlightEnchantment
    {
        public override bool ShowAmount => false;

        protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
        {
            HoverTipFactory.FromKeyword(CardKeyword.Eternal)
        };

        public override bool CanEnchantCardType(CardType cardType)
        {
            return cardType == CardType.Attack || cardType == CardType.Skill || cardType == CardType.Power;
        }

        protected override void OnEnchant()
        {
            Card.EnergyCost.SetThisCombat(0);
            Card.AddKeyword(CardKeyword.Eternal);
        }

        public BlightEnchantmentRarity Rarity => BlightEnchantmentRarity.UltraRare;

        public bool CanApplyTo(CardModel card)
        {
            if (card == null || !CanEnchantCardType(card.Type))
            {
                return false;
            }

            if (card.Keywords.Contains(CardKeyword.Unplayable) || card.EnergyCost.CostsX)
            {
                return false;
            }

            if (BlightEnchantmentRuntimeHelper.HasEnchantment<BlightTezcatarasEmberEnchantment>(card))
            {
                return false;
            }

            // Allow applying to 0-cost cards (e.g., Clash). Do not reject cards for already having Eternal.
            Log.Info($"[Blight][TezApply] CanApplyTo check passed for card={card?.Id}, cost={card?.EnergyCost?.ToString()}");
            return true;
        }

        public bool AllowDuplicateInstances => false;

        public int? MaxDuplicateInstancesPerCard => 1;
    }
}