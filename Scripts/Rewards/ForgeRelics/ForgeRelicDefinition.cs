using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;

namespace BlightMod.Rewards.ForgeRelics
{
    public sealed class ForgeRelicDefinition
    {
        public ForgeRelicDefinition(ModelId relicId, RelicRarity rarity, int weight = 1)
        {
            RelicId = relicId;
            Rarity = rarity;
            Weight = weight < 1 ? 1 : weight;
        }

        public ModelId RelicId { get; }

        public RelicRarity Rarity { get; }

        public int Weight { get; }
    }
}