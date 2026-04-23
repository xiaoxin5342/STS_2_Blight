// using MegaCrit.Sts2.Core.Models;

// namespace BlightMod.Enchantments
// {
//     public sealed class BlightEnchantmentDefinition
//     {
//         public required ModelId ModelId { get; init; }

//         public required BlightEnchantmentRarity Rarity { get; init; }

//         public required BlightEnchantmentPoolType Pools { get; init; }

//         public int DefaultAmount { get; init; } = 1;

//         public int DisplayAmount { get; init; } = 1;

//         public bool AllowDuplicateInstances { get; init; }

//         public int? MaxDuplicateInstancesPerCard { get; init; }

//         public bool DistinguishDuplicatesByAmount { get; init; }

//         public bool SupportsComposite { get; init; } = true;

//         public bool IsVanilla { get; init; }

//         public bool IsNegative => Rarity == BlightEnchantmentRarity.Negative;

//         public bool IsInPool(BlightEnchantmentPoolType pool)
//         {
//             return (Pools & pool) == pool;
//         }
//     }
// }