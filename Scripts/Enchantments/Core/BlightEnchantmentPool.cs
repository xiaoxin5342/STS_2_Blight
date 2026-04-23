using System;
using System.Collections.Generic;
using System.Linq;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Saves;

namespace BlightMod.Enchantments
{
    public static class BlightEnchantmentPool
    {
        private static readonly Dictionary<BlightEnchantmentRarity, List<ModelId>> CardRewardPoolByRarity = CreatePool(BlightEnchantmentPoolType.CardReward);

        private static readonly Dictionary<BlightEnchantmentRarity, List<ModelId>> ForgePoolByRarity = CreatePool(BlightEnchantmentPoolType.Forge);

        private static readonly Dictionary<BlightEnchantmentRarity, List<ModelId>> CursePoolByRarity = CreatePool(BlightEnchantmentPoolType.Curse);

        public static BlightEnchantmentRarity RollCardRewardRarity(Rng rng, bool isElite, bool isMutant, int actIndex)
        {
            float roll = rng.NextFloat();
            float rareBoost = GetRareBoostByAct(actIndex);
            float ultraBoost = GetUltraRareBoostByAct(actIndex);

            // 变异精英：小概率普通，主要在罕见/稀有之间分布。
            if (isElite && isMutant)
            {
                float commonThreshold = Math.Max(0.02f, 0.20f - rareBoost - ultraBoost);
                float ultraThreshold = Math.Max(commonThreshold, 0.70f + ultraBoost);
                float uncommonThreshold = Math.Max(ultraThreshold, 0.96f - rareBoost);

                if (roll < commonThreshold)
                {
                    return BlightEnchantmentRarity.Common;
                }

                if (roll < ultraThreshold)
                {
                    return BlightEnchantmentRarity.Uncommon;
                }

                return roll < uncommonThreshold ? BlightEnchantmentRarity.Rare : BlightEnchantmentRarity.UltraRare;
            }

            // 精英：主要普通，小概率罕见与稀有。
            if (isElite)
            {
                float commonThreshold = Math.Max(0.45f, 0.65f - rareBoost - ultraBoost);
                float ultraThreshold = Math.Max(commonThreshold, 0.90f + ultraBoost);
                float uncommonThreshold = Math.Max(ultraThreshold, 0.99f - rareBoost);

                if (roll < commonThreshold)
                {
                    return BlightEnchantmentRarity.Common;
                }

                if (roll < ultraThreshold)
                {
                    return BlightEnchantmentRarity.Uncommon;
                }

                return roll < uncommonThreshold ? BlightEnchantmentRarity.Rare : BlightEnchantmentRarity.UltraRare;
            }

            // 变异普通：小概率普通，主要罕见，小概率稀有。
            if (isMutant)
            {
                float commonThreshold = Math.Max(0.05f, 0.60f - rareBoost - ultraBoost);
                float ultraThreshold = Math.Max(commonThreshold, 0.80f + ultraBoost);
                float uncommonThreshold = Math.Max(ultraThreshold, 0.995f - rareBoost);

                if (roll < commonThreshold)
                {
                    return BlightEnchantmentRarity.Common;
                }

                if (roll < ultraThreshold)
                {
                    return BlightEnchantmentRarity.Uncommon;
                }

                return roll < uncommonThreshold ? BlightEnchantmentRarity.Rare : BlightEnchantmentRarity.UltraRare;
            }

            float normalCommonThreshold = Math.Max(0.55f, 0.7f - rareBoost - ultraBoost);
            float normalUncommonThreshold = Math.Max(normalCommonThreshold, 0.92f - rareBoost);

            if (roll < normalCommonThreshold)
            {
                return BlightEnchantmentRarity.Common;
            }

            if (roll < normalUncommonThreshold)
            {
                return BlightEnchantmentRarity.Uncommon;
            }

            return BlightEnchantmentRarity.Rare;
        }

        private static float GetRareBoostByAct(int actIndex)
        {
            return actIndex switch
            {
                >= 3 => 0.06f,
                2 => 0.03f,
                _ => 0f,
            };
        }

        private static float GetUltraRareBoostByAct(int actIndex)
        {
            return actIndex switch
            {
                >= 3 => 0.1f,
                2 => 0.05f,
                _ => 0f,
            };
        }

        public static bool TryCreateFromCardRewardRarity(
            CardModel card,
            BlightEnchantmentRarity rarity,
            IReadOnlyList<BlightEnchantmentEntry> existingEntries,
            Rng rng,
            out EnchantmentModel? enchantment)
        {
            return TryCreateFromPool(CardRewardPoolByRarity, card, rarity, existingEntries, rng, out enchantment);
        }

        public static bool TryCreateFromForgeRarity(
            CardModel card,
            BlightEnchantmentRarity rarity,
            IReadOnlyList<BlightEnchantmentEntry> existingEntries,
            Rng rng,
            out EnchantmentModel? enchantment)
        {
            return TryCreateFromPool(ForgePoolByRarity, card, rarity, existingEntries, rng, out enchantment);
        }

        public static bool CanApplyAnyFromCardRewardRarity(
            CardModel card,
            BlightEnchantmentRarity rarity,
            IReadOnlyList<BlightEnchantmentEntry> existingEntries)
        {
            return CanApplyAnyFromPool(CardRewardPoolByRarity, card, rarity, existingEntries);
        }

        public static bool CanApplyAnyFromForgeRarity(
            CardModel card,
            BlightEnchantmentRarity rarity,
            IReadOnlyList<BlightEnchantmentEntry> existingEntries)
        {
            return CanApplyAnyFromPool(ForgePoolByRarity, card, rarity, existingEntries);
        }

        public static bool CanApplySpecificForCardReward(
            CardModel card,
            ModelId enchantmentId,
            BlightEnchantmentRarity rarity,
            IReadOnlyList<BlightEnchantmentEntry> existingEntries)
        {
            return IsCandidateValid(card, enchantmentId, rarity, existingEntries);
        }

        public static bool CanApplySpecificForForge(
            CardModel card,
            ModelId enchantmentId,
            BlightEnchantmentRarity rarity,
            IReadOnlyList<BlightEnchantmentEntry> existingEntries)
        {
            return IsCandidateValid(card, enchantmentId, rarity, existingEntries);
        }

        public static bool TryCreateCurseFromRarity(
            CardModel card,
            BlightEnchantmentRarity rarity,
            IReadOnlyList<BlightEnchantmentEntry> existingEntries,
            Rng rng,
            out EnchantmentModel? curse)
        {
            return TryCreateFromPool(CursePoolByRarity, card, rarity, existingEntries, rng, out curse);
        }

        public static IReadOnlyList<ModelId> GetCardRewardIdsByRarity(BlightEnchantmentRarity rarity)
        {
            if (!CardRewardPoolByRarity.TryGetValue(rarity, out List<ModelId>? ids))
            {
                return Array.Empty<ModelId>();
            }

            return ids;
        }

        public static IReadOnlyList<ModelId> GetForgeIdsByRarity(BlightEnchantmentRarity rarity)
        {
            if (!ForgePoolByRarity.TryGetValue(rarity, out List<ModelId>? ids))
            {
                return Array.Empty<ModelId>();
            }

            return ids;
        }

        private static bool IsCandidateValid(CardModel card, ModelId id, BlightEnchantmentRarity rarity, IReadOnlyList<BlightEnchantmentEntry> existingEntries)
        {
            if (card == null)
            {
                return false;
            }

            EnchantmentModel canonical = SaveUtil.EnchantmentOrDeprecated(id);
            if (canonical is BlightCompositeEnchantment)
            {
                return false;
            }

            if (BlightEnchantmentRegistry.TryGet(id, rarity, out BlightEnchantmentDefinition definition))
            {
                if (!CanApplyByBehavior(card, canonical))
                {
                    return false;
                }

                int duplicateCount = existingEntries.Count(e => e.EnchantmentId.Equals(id)
                    && (!definition.DistinguishDuplicatesByAmount || e.Amount == definition.DefaultAmount));
                if (!definition.AllowDuplicateInstances && duplicateCount > 0)
                {
                    return false;
                }

                if (definition.MaxDuplicateInstancesPerCard.HasValue && duplicateCount >= definition.MaxDuplicateInstancesPerCard.Value)
                {
                    return false;
                }

                return true;
            }

            if (canonical is IBlightEnchantment blightMeta)
            {
                if (!blightMeta.CanApplyTo(card))
                {
                    return false;
                }

                return true;
            }

            return canonical.CanEnchantCardType(card.Type);
        }

        private static Dictionary<BlightEnchantmentRarity, List<ModelId>> CreateEmptyPool()
        {
            return new Dictionary<BlightEnchantmentRarity, List<ModelId>>
            {
                [BlightEnchantmentRarity.Common] = new List<ModelId>(),
                [BlightEnchantmentRarity.Uncommon] = new List<ModelId>(),
                [BlightEnchantmentRarity.Rare] = new List<ModelId>(),
                [BlightEnchantmentRarity.Negative] = new List<ModelId>(),
                [BlightEnchantmentRarity.UltraRare] = new List<ModelId>(),
            };
        }

        private static Dictionary<BlightEnchantmentRarity, List<ModelId>> CreatePool(BlightEnchantmentPoolType poolType)
        {
            Dictionary<BlightEnchantmentRarity, List<ModelId>> pool = CreateEmptyPool();
            foreach (BlightEnchantmentRarity rarity in Enum.GetValues(typeof(BlightEnchantmentRarity)))
            {
                if (pool.ContainsKey(rarity))
                {
                    pool[rarity].AddRange(BlightEnchantmentRegistry.GetIdsByPool(poolType, rarity));
                }
            }

            return pool;
        }

        private static bool CanApplyByBehavior(CardModel card, EnchantmentModel enchantment)
        {
            if (enchantment is IBlightEnchantment blightMeta)
            {
                return blightMeta.CanApplyTo(card);
            }

            return enchantment.CanEnchantCardType(card.Type);
        }

        private static bool TryCreateFromPool(
            Dictionary<BlightEnchantmentRarity, List<ModelId>> pool,
            CardModel card,
            BlightEnchantmentRarity rarity,
            IReadOnlyList<BlightEnchantmentEntry> existingEntries,
            Rng rng,
            out EnchantmentModel? enchantment)
        {
            enchantment = null;
            if (!pool.TryGetValue(rarity, out List<ModelId>? ids) || ids.Count == 0)
            {
                return false;
            }

            List<ModelId> candidates = ids
                .Where(id => IsCandidateValid(card, id, rarity, existingEntries))
                .ToList();

            if (candidates.Count == 0)
            {
                return false;
            }

            ModelId picked = candidates[rng.NextInt(candidates.Count)];
            enchantment = SaveUtil.EnchantmentOrDeprecated(picked).ToMutable();
            if (BlightEnchantmentRegistry.TryGet(picked, rarity, out BlightEnchantmentDefinition definition))
            {
                enchantment.Amount = definition.DefaultAmount;
            }

            return true;
        }

        private static bool CanApplyAnyFromPool(
            Dictionary<BlightEnchantmentRarity, List<ModelId>> pool,
            CardModel card,
            BlightEnchantmentRarity rarity,
            IReadOnlyList<BlightEnchantmentEntry> existingEntries)
        {
            if (!pool.TryGetValue(rarity, out List<ModelId>? ids) || ids.Count == 0)
            {
                return false;
            }

            return ids.Any(id => IsCandidateValid(card, id, rarity, existingEntries));
        }
    }
}
