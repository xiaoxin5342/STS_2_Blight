using System.Threading.Tasks;
using BlightMod.Enchantments;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Random;

namespace BlightMod.Rewards.ForgeOptions
{
    public interface IForgeChoiceCard
    {
        string ChoiceTitle { get; }

        string ChoiceDescription { get; }

        Task<bool> ExecuteChoiceAsync(
            Player player,
            Rng rng,
            BlightEnchantmentRarity primaryTier,
            BlightEnchantmentRarity secondaryTier);
    }
}
