using MegaCrit.Sts2.Core.Models;

namespace BlightMod.Enchantments
{
    public sealed class BlightEnchantmentDefinition
    {
        // 必须与反编译名称完全一致
        public required ModelId ModelId { get; set; }          // 原 EnchantmentId → ModelId
        public required BlightEnchantmentRarity Rarity { get; set; }
        public required BlightEnchantmentPoolType Pools { get; set; }  // 原 PoolSources → Pools

        public int DefaultAmount { get; set; } = 1;
        public int DisplayAmount { get; set; } = 1;           // 补充缺失属性

        public bool AllowDuplicateInstances { get; set; }
        public int? MaxDuplicateInstancesPerCard { get; set; }
        public bool DistinguishDuplicatesByAmount { get; set; } // 补充缺失属性

        public bool SupportsComposite { get; set; } = true;
        public bool IsVanilla { get; set; }

        // 补充 IsInPool 方法，与反编译逻辑一致
        public bool IsInPool(BlightEnchantmentPoolType pool)
        {
            return (Pools & pool) == pool;
        }

        // 可选：是否保留 Negative 属性（反编译中为只读属性）
        public bool IsNegative => Rarity == BlightEnchantmentRarity.Negative;
    }
}