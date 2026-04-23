using System.Linq;
using System.Threading.Tasks;
using BlightMod.Enchantments;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Random;

namespace BlightMod.Rewards.ForgeOptions
{
    public sealed class ForgeChoiceEnchantPrimaryCard : CardModel, IForgeChoiceCard
    {
        public ForgeChoiceEnchantPrimaryCard()
            : base(-1, CardType.Skill, CardRarity.Status, TargetType.None)
        {
        }

        public override int MaxUpgradeLevel => 0;

        public override bool CanBeGeneratedInCombat => false;

        public string ChoiceTitle => "锻造选项A";

        public string ChoiceDescription => "选择一张牌，附加 1 个高品质附魔。";

        public async Task<bool> ExecuteChoiceAsync(Player player, Rng rng, BlightEnchantmentRarity primaryTier, BlightEnchantmentRarity secondaryTier)
        {
            CardSelectorPrefs prefs = new CardSelectorPrefs(CardSelectorPrefs.EnchantSelectionPrompt, 1)
            {
                Cancelable = true,
                RequireManualConfirmation = true,
            };

            var selected = await CardSelectCmd.FromDeckGeneric(player, prefs, c => c.IsRemovable);
            CardModel? target = selected.FirstOrDefault();
            if (target == null)
            {
                return false;
            }

            return BlightEnchantmentManager.TryApplySpecific(target, primaryTier);
        }
    }

    public sealed class ForgeChoiceEnchantSecondaryCard : CardModel, IForgeChoiceCard
    {
        public ForgeChoiceEnchantSecondaryCard()
            : base(-1, CardType.Skill, CardRarity.Status, TargetType.None)
        {
        }

        public override int MaxUpgradeLevel => 0;

        public override bool CanBeGeneratedInCombat => false;

        public string ChoiceTitle => "锻造选项B";

        public string ChoiceDescription => "选择一张牌，附加 1 个稳定附魔。";

        public async Task<bool> ExecuteChoiceAsync(Player player, Rng rng, BlightEnchantmentRarity primaryTier, BlightEnchantmentRarity secondaryTier)
        {
            CardSelectorPrefs prefs = new CardSelectorPrefs(CardSelectorPrefs.EnchantSelectionPrompt, 1)
            {
                Cancelable = true,
                RequireManualConfirmation = true,
            };

            var selected = await CardSelectCmd.FromDeckGeneric(player, prefs, c => c.IsRemovable);
            CardModel? target = selected.FirstOrDefault();
            if (target == null)
            {
                return false;
            }

            return BlightEnchantmentManager.TryApplySpecific(target, secondaryTier);
        }
    }

    public sealed class ForgeChoiceUtilityRelicCard : CardModel, IForgeChoiceCard
    {
        public ForgeChoiceUtilityRelicCard()
            : base(-1, CardType.Skill, CardRarity.Status, TargetType.None)
        {
        }

        public override int MaxUpgradeLevel => 0;

        public override bool CanBeGeneratedInCombat => false;

        public string ChoiceTitle => "锻造选项C";

        public string ChoiceDescription => "获得一件随机遗物。";

        public async Task<bool> ExecuteChoiceAsync(Player player, Rng rng, BlightEnchantmentRarity primaryTier, BlightEnchantmentRarity secondaryTier)
        {
            await RelicCmd.Obtain(RelicFactory.PullNextRelicFromFront(player).ToMutable(), player);
            return true;
        }
    }

    public sealed class ForgeChoiceUtilitySmithCard : CardModel, IForgeChoiceCard
    {
        public ForgeChoiceUtilitySmithCard()
            : base(-1, CardType.Skill, CardRarity.Status, TargetType.None)
        {
        }

        public override int MaxUpgradeLevel => 0;

        public override bool CanBeGeneratedInCombat => false;

        public string ChoiceTitle => "锻造选项C";

        public string ChoiceDescription => "选择一张牌进行升级。";

        public async Task<bool> ExecuteChoiceAsync(Player player, Rng rng, BlightEnchantmentRarity primaryTier, BlightEnchantmentRarity secondaryTier)
        {
            var selected = await CardSelectCmd.FromDeckForUpgrade(
                player,
                new CardSelectorPrefs(CardSelectorPrefs.UpgradeSelectionPrompt, 1)
                {
                    Cancelable = true,
                    RequireManualConfirmation = true,
                });

            CardModel? card = selected.FirstOrDefault();
            if (card == null)
            {
                return false;
            }

            CardCmd.Upgrade(card, CardPreviewStyle.HorizontalLayout);
            return true;
        }
    }

    public sealed class ForgeChoiceUtilityRemoveCard : CardModel, IForgeChoiceCard
    {
        public ForgeChoiceUtilityRemoveCard()
            : base(-1, CardType.Skill, CardRarity.Status, TargetType.None)
        {
        }

        public override int MaxUpgradeLevel => 0;

        public override bool CanBeGeneratedInCombat => false;

        public string ChoiceTitle => "锻造选项C";

        public string ChoiceDescription => "从牌组中移除一张牌。";

        public async Task<bool> ExecuteChoiceAsync(Player player, Rng rng, BlightEnchantmentRarity primaryTier, BlightEnchantmentRarity secondaryTier)
        {
            var selected = await CardSelectCmd.FromDeckForRemoval(
                player,
                new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt, 1)
                {
                    Cancelable = true,
                    RequireManualConfirmation = true,
                });

            CardModel? card = selected.FirstOrDefault();
            if (card == null)
            {
                return false;
            }

            await CardPileCmd.RemoveFromDeck(card);
            return true;
        }
    }
}
