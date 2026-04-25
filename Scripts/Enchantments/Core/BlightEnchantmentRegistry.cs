using System;
using System.Collections.Generic;
using System.Reflection;
using BlightMod.Enchantments.CustomEnchantments;
using MegaCrit.Sts2.Core.Models;

namespace BlightMod.Enchantments
{
    public static class BlightEnchantmentRegistry
    {
        private static readonly List<BlightEnchantmentDefinition> Definitions = BuildDefinitions();
        private static readonly Dictionary<ModelId, List<BlightEnchantmentDefinition>> DefinitionsById = BuildDefinitionsById();

        public static bool TryGet(ModelId modelId, out BlightEnchantmentDefinition definition)
        {
            definition = null!;
            return DefinitionsById.TryGetValue(modelId, out List<BlightEnchantmentDefinition>? definitions)
                && definitions.Count > 0
                && (definition = definitions[0]) != null;
        }

        public static bool TryGet(ModelId modelId, BlightEnchantmentRarity rarity, out BlightEnchantmentDefinition definition)
        {
            definition = null!;
            return DefinitionsById.TryGetValue(modelId, out List<BlightEnchantmentDefinition>? definitions)
                && (definition = definitions.Find(d => d.Rarity == rarity)!) != null;
        }

        public static bool TryGet(ModelId modelId, int amount, out BlightEnchantmentDefinition definition)
        {
            definition = null!;
            return DefinitionsById.TryGetValue(modelId, out List<BlightEnchantmentDefinition>? definitions)
                && (definition = definitions.Find(d => d.DefaultAmount == amount)!) != null;
        }

        public static bool TryGet(EnchantmentModel enchantment, out BlightEnchantmentDefinition definition)
        {
            definition = null!;
            return enchantment != null && TryGet(enchantment.Id, DecimalToInt(enchantment.Amount), out definition);
        }

        public static IReadOnlyList<ModelId> GetIdsByPool(BlightEnchantmentPoolType pool, BlightEnchantmentRarity rarity)
        {
            List<ModelId> result = new List<ModelId>();
            HashSet<ModelId> seen = new HashSet<ModelId>();
            foreach (BlightEnchantmentDefinition definition in Definitions)
            {
                if (definition.Rarity == rarity && definition.IsInPool(pool) && seen.Add(definition.ModelId))
                {
                    result.Add(definition.ModelId);
                }
            }

            return result;
        }

        public static IReadOnlyList<BlightEnchantmentDefinition> GetDefinitionsByPool(BlightEnchantmentPoolType pool, BlightEnchantmentRarity rarity)
        {
            List<BlightEnchantmentDefinition> result = new List<BlightEnchantmentDefinition>();
            foreach (BlightEnchantmentDefinition definition in Definitions)
            {
                if (definition.Rarity == rarity && definition.IsInPool(pool))
                {
                    result.Add(definition);
                }
            }

            return result;
        }

        private static List<BlightEnchantmentDefinition> BuildDefinitions()
        {
            List<BlightEnchantmentDefinition> definitions = new List<BlightEnchantmentDefinition>();

            // 剑舞：打出后按数值生成对应数量的飞刀。
            Register<BlightSwordDanceEnchantment>(definitions, BlightEnchantmentRarity.Common, BlightEnchantmentPoolType.Shared, defaultAmount: 2, displayAmount: 2);
            Register<BlightSwordDanceEnchantment>(definitions, BlightEnchantmentRarity.Uncommon, BlightEnchantmentPoolType.Shared, defaultAmount: 4, displayAmount: 4);
            Register<BlightSwordDanceEnchantment>(definitions, BlightEnchantmentRarity.Rare, BlightEnchantmentPoolType.Shared, defaultAmount: 6, displayAmount: 6);

            // 电流：打出后额外导入一次闪电球。
            Register<BlightCurrentEnchantment>(definitions, BlightEnchantmentRarity.Uncommon, BlightEnchantmentPoolType.Shared);

            // 格挡：直接提高卡牌的格挡数值。
            Register<BlightBlockEnchantment>(definitions, BlightEnchantmentRarity.Common, BlightEnchantmentPoolType.Shared, defaultAmount: 1, displayAmount: 1);
            Register<BlightBlockEnchantment>(definitions, BlightEnchantmentRarity.Uncommon, BlightEnchantmentPoolType.Shared, defaultAmount: 2, displayAmount: 2);
            Register<BlightBlockEnchantment>(definitions, BlightEnchantmentRarity.Rare, BlightEnchantmentPoolType.Shared, defaultAmount: 4, displayAmount: 4);

            // 锋锐：直接提高卡牌的伤害数值。
            Register<BlightSharpEnchantment>(definitions, BlightEnchantmentRarity.Common, BlightEnchantmentPoolType.Shared, defaultAmount: 1, displayAmount: 1);
            Register<BlightSharpEnchantment>(definitions, BlightEnchantmentRarity.Uncommon, BlightEnchantmentPoolType.Shared, defaultAmount: 2, displayAmount: 2);
            Register<BlightSharpEnchantment>(definitions, BlightEnchantmentRarity.Rare, BlightEnchantmentPoolType.Shared, defaultAmount: 4, displayAmount: 4);

            // 淬毒：打出后施加中毒。
            Register<BlightEnvenomEnchantment>(definitions, BlightEnchantmentRarity.Common, BlightEnchantmentPoolType.Shared, defaultAmount: 2, displayAmount: 2);
            Register<BlightEnvenomEnchantment>(definitions, BlightEnchantmentRarity.Uncommon, BlightEnchantmentPoolType.Shared, defaultAmount: 3, displayAmount: 3);
            Register<BlightEnvenomEnchantment>(definitions, BlightEnchantmentRarity.Rare, BlightEnchantmentPoolType.Shared, defaultAmount: 4, displayAmount: 4);

            // 灵巧：降低费用或改善出牌节奏的正面词条。
            Register<BlightAdroitEnchantment>(definitions, BlightEnchantmentRarity.Common, BlightEnchantmentPoolType.Shared, defaultAmount: 1, displayAmount: 1);
            Register<BlightAdroitEnchantment>(definitions, BlightEnchantmentRarity.Uncommon, BlightEnchantmentPoolType.Shared, defaultAmount: 2, displayAmount: 2);
            Register<BlightAdroitEnchantment>(definitions, BlightEnchantmentRarity.Rare, BlightEnchantmentPoolType.Shared, defaultAmount: 4, displayAmount: 4);

            // 直觉：让可打出的高费牌更容易循环。
            Register<BlightInstinctEnchantment>(definitions, BlightEnchantmentRarity.Rare, BlightEnchantmentPoolType.Shared);

            // 动量：围绕连续出牌收益构建，单卡限制 1 层。
            Register<BlightMomentumEnchantment>(definitions, BlightEnchantmentRarity.Uncommon, BlightEnchantmentPoolType.Shared, defaultAmount: 1, displayAmount: 1, allowDuplicateInstances: false, maxDuplicateInstancesPerCard: 1);
            Register<BlightMomentumEnchantment>(definitions, BlightEnchantmentRarity.Rare, BlightEnchantmentPoolType.Shared, defaultAmount: 2, displayAmount: 2, allowDuplicateInstances: false, maxDuplicateInstancesPerCard: 1);

            // 魅惑：高稀有度的单次功能型附魔，不允许重复。
            Register<BlightGlamEnchantment>(definitions, BlightEnchantmentRarity.Rare, BlightEnchantmentPoolType.Shared, allowDuplicateInstances: false);

            // 双放：超稀有，令卡牌获得额外一次释放效果。
            Register<BlightDoublePlayEnchantment>(definitions, BlightEnchantmentRarity.UltraRare, BlightEnchantmentPoolType.Shared);

            // 完美：强化零瑕疵收益，不允许重复。
            Register<BlightPerfectEnchantment>(definitions, BlightEnchantmentRarity.Uncommon, BlightEnchantmentPoolType.Shared, allowDuplicateInstances: false);

            // 沉稳：偏防守向功能附魔，不允许重复。
            Register<BlightSteadyEnchantment>(definitions, BlightEnchantmentRarity.Uncommon, BlightEnchantmentPoolType.Shared, allowDuplicateInstances: false);

            // 迅捷：提升出牌速度，单卡限制 1 层。
            Register<BlightSwiftEnchantment>(definitions, BlightEnchantmentRarity.Uncommon, BlightEnchantmentPoolType.Shared, defaultAmount: 1, displayAmount: 1, allowDuplicateInstances: false, maxDuplicateInstancesPerCard: 1);
            Register<BlightSwiftEnchantment>(definitions, BlightEnchantmentRarity.Rare, BlightEnchantmentPoolType.Shared, defaultAmount: 2, displayAmount: 2, allowDuplicateInstances: false, maxDuplicateInstancesPerCard: 1);

            // 特斯卡塔拉余烬：超稀有爆发型附魔，不允许重复。
            Register<BlightTezcatarasEmberEnchantment>(definitions, BlightEnchantmentRarity.UltraRare, BlightEnchantmentPoolType.Shared, allowDuplicateInstances: false);

            // 强健：提高攻击牌伤害；同数值不可重复，不同数值可共存。
            Register<BlightVigorousEnchantment>(definitions, BlightEnchantmentRarity.Common, BlightEnchantmentPoolType.Shared, defaultAmount: 3, displayAmount: 3, allowDuplicateInstances: false, distinguishDuplicatesByAmount: true);
            Register<BlightVigorousEnchantment>(definitions, BlightEnchantmentRarity.Uncommon, BlightEnchantmentPoolType.Shared, defaultAmount: 6, displayAmount: 6, allowDuplicateInstances: false, distinguishDuplicatesByAmount: true);
            Register<BlightVigorousEnchantment>(definitions, BlightEnchantmentRarity.Rare, BlightEnchantmentPoolType.Shared, defaultAmount: 9, displayAmount: 9, allowDuplicateInstances: false, distinguishDuplicatesByAmount: true);

            // 爆炸：打出后施加爆炸力量；同数值与不同数值都允许叠加。
            Register<BlightExplosionEnchantment>(definitions, BlightEnchantmentRarity.Common, BlightEnchantmentPoolType.Shared, defaultAmount: 2, displayAmount: 2);
            Register<BlightExplosionEnchantment>(definitions, BlightEnchantmentRarity.Uncommon, BlightEnchantmentPoolType.Shared, defaultAmount: 4, displayAmount: 4);
            Register<BlightExplosionEnchantment>(definitions, BlightEnchantmentRarity.Rare, BlightEnchantmentPoolType.Shared, defaultAmount: 7, displayAmount: 7);
            ///////////////////////////////////////////////
            // 灌注：奖励池中的高质量功能附魔，不允许重复。
            Register<BlightImbuedEnchantment>(definitions, BlightEnchantmentRarity.Rare, BlightEnchantmentPoolType.CardReward, allowDuplicateInstances: false);

            // 腐化：奖励池中的强力风险收益型附魔。
            Register<BlightCorruptedEnchantment>(definitions, BlightEnchantmentRarity.Rare, BlightEnchantmentPoolType.CardReward);

            // 复制：奖励池中的额外复制收益。
            Register<BlightDuplicationEnchantment>(definitions, BlightEnchantmentRarity.Rare, BlightEnchantmentPoolType.CardReward);

            // 临时力量：打出后获得临时力量。
            Register<BlightTemporaryStrengthEnchantment>(definitions, BlightEnchantmentRarity.Uncommon, BlightEnchantmentPoolType.CardReward, defaultAmount: 2, displayAmount: 2);
            Register<BlightTemporaryStrengthEnchantment>(definitions, BlightEnchantmentRarity.Rare, BlightEnchantmentPoolType.CardReward, defaultAmount: 4, displayAmount: 4);

            // 创伤：奖励池中的负面代价型附魔。
            Register<BlightWoundEnchantment>(definitions, BlightEnchantmentRarity.Uncommon, BlightEnchantmentPoolType.CardReward, defaultAmount: 1, displayAmount: 1);

            // 断刃：带有明显代价的奖励池附魔。
            Register<BlightBrokenBladeEnchantment>(definitions, BlightEnchantmentRarity.Uncommon, BlightEnchantmentPoolType.CardReward, defaultAmount: 1, displayAmount: 1);

            // 蹂躏：奖励池中的进攻型功能附魔。
            Register<BlightRavageEnchantment>(definitions, BlightEnchantmentRarity.Uncommon, BlightEnchantmentPoolType.CardReward, defaultAmount: 1, displayAmount: 1);
            /////////////////////////////////////////////////////////////////////////////////
            // 黏液：锻炉专属，偏防御交互，不允许重复。
            Register<BlightGoopyEnchantment>(definitions, BlightEnchantmentRarity.Uncommon, BlightEnchantmentPoolType.Forge, allowDuplicateInstances: false);

            // 御准：锻炉专属，不允许重复。
            Register<BlightRoyallyApprovedEnchantment>(definitions, BlightEnchantmentRarity.Rare, BlightEnchantmentPoolType.Forge, allowDuplicateInstances: false);

            // 播种：锻炉专属成长型附魔。
            Register<BlightSownEnchantment>(definitions, BlightEnchantmentRarity.Rare, BlightEnchantmentPoolType.Forge);

            // 蛇行：锻炉专属费用/流畅度附魔，不允许重复。
            Register<BlightSlitherEnchantment>(definitions, BlightEnchantmentRarity.Rare, BlightEnchantmentPoolType.Forge, allowDuplicateInstances: false);

            // 沉眠精华：锻炉专属蓄力型附魔，不允许重复。
            Register<BlightSlumberingEssenceEnchantment>(definitions, BlightEnchantmentRarity.Uncommon, BlightEnchantmentPoolType.Forge, allowDuplicateInstances: false);

            // 偏爱：锻炉超稀有附魔。
            Register<BlightFavoredEnchantment>(definitions, BlightEnchantmentRarity.UltraRare, BlightEnchantmentPoolType.Forge);

            // 灵魂之力：锻炉专属，对消耗牌有额外收益，不允许重复。
            Register<BlightSoulsPowerEnchantment>(definitions, BlightEnchantmentRarity.Rare, BlightEnchantmentPoolType.Forge, allowDuplicateInstances: false);
            ////////////////////////////////////////////////////
            // 末日：诅咒池负面附魔，不允许重复。
            Register<BlightDoomEnchantment>(definitions, BlightEnchantmentRarity.Common, BlightEnchantmentPoolType.Curse, defaultAmount: 3, displayAmount: 3, allowDuplicateInstances: false);
            Register<BlightDoomEnchantment>(definitions, BlightEnchantmentRarity.Uncommon, BlightEnchantmentPoolType.Curse, defaultAmount: 6, displayAmount: 6, allowDuplicateInstances: false);
            Register<BlightDoomEnchantment>(definitions, BlightEnchantmentRarity.Rare, BlightEnchantmentPoolType.Curse, defaultAmount: 10, displayAmount: 10, allowDuplicateInstances: false);

            // 痛楚：诅咒池自伤型附魔，不允许重复。
            Register<BlightPainEnchantment>(definitions, BlightEnchantmentRarity.Common, BlightEnchantmentPoolType.Curse, defaultAmount: 1, displayAmount: 1, allowDuplicateInstances: false);
            Register<BlightPainEnchantment>(definitions, BlightEnchantmentRarity.Uncommon, BlightEnchantmentPoolType.Curse, defaultAmount: 2, displayAmount: 2, allowDuplicateInstances: false);
            Register<BlightPainEnchantment>(definitions, BlightEnchantmentRarity.Rare, BlightEnchantmentPoolType.Curse, defaultAmount: 3, displayAmount: 3, allowDuplicateInstances: false);

            // 眩晕：诅咒池塞入眩晕，不允许重复。
            Register<BlightDazedEnchantment>(definitions, BlightEnchantmentRarity.Uncommon, BlightEnchantmentPoolType.Curse, defaultAmount: 1, displayAmount: 1, allowDuplicateInstances: false);
            Register<BlightDazedEnchantment>(definitions, BlightEnchantmentRarity.Rare, BlightEnchantmentPoolType.Curse, defaultAmount: 2, displayAmount: 2, allowDuplicateInstances: false);

            // 自我虚弱：诅咒池自 debuff，不允许重复。
            Register<BlightWeakSelfEnchantment>(definitions, BlightEnchantmentRarity.Uncommon, BlightEnchantmentPoolType.Curse, defaultAmount: 1, displayAmount: 1, allowDuplicateInstances: false);

            // 自我易伤：诅咒池自 debuff，不允许重复。
            Register<BlightVulnerableSelfEnchantment>(definitions, BlightEnchantmentRarity.Uncommon, BlightEnchantmentPoolType.Curse, defaultAmount: 1, displayAmount: 1, allowDuplicateInstances: false);

            // 自我虚弱化：诅咒池自 debuff，不允许重复。
            Register<BlightFrailSelfEnchantment>(definitions, BlightEnchantmentRarity.Uncommon, BlightEnchantmentPoolType.Curse, defaultAmount: 1, displayAmount: 1, allowDuplicateInstances: false);

            return definitions;
        }

        private static Dictionary<ModelId, List<BlightEnchantmentDefinition>> BuildDefinitionsById()
        {
            Dictionary<ModelId, List<BlightEnchantmentDefinition>> result = new Dictionary<ModelId, List<BlightEnchantmentDefinition>>();
            foreach (BlightEnchantmentDefinition definition in Definitions)
            {
                if (!result.TryGetValue(definition.ModelId, out List<BlightEnchantmentDefinition>? list))
                {
                    list = new List<BlightEnchantmentDefinition>();
                    result[definition.ModelId] = list;
                }

                list.Add(definition);
            }

            return result;
        }

        private static void Register<T>(
            ICollection<BlightEnchantmentDefinition> definitions,
            BlightEnchantmentRarity rarity,
            BlightEnchantmentPoolType pools,
            int defaultAmount = 1,
            int displayAmount = 1,
            bool allowDuplicateInstances = true,
            int? maxDuplicateInstancesPerCard = null,
            bool distinguishDuplicatesByAmount = false,
            bool supportsComposite = true,
            bool isVanilla = false)
            where T : EnchantmentModel
        {
            T canonical = ModelDb.Enchantment<T>();
            bool effectiveAllowDuplicateInstances = allowDuplicateInstances;
            int? effectiveMaxDuplicateInstancesPerCard = maxDuplicateInstancesPerCard;

            if (TryGetDuplicateRulesFromCanonical(canonical, out bool classAllowDuplicateInstances, out int? classMaxDuplicateInstancesPerCard))
            {
                effectiveAllowDuplicateInstances = classAllowDuplicateInstances;
                effectiveMaxDuplicateInstancesPerCard = classMaxDuplicateInstancesPerCard;
            }

            definitions.Add(new BlightEnchantmentDefinition
            {
                ModelId = canonical.Id,
                Rarity = rarity,
                Pools = pools,
                DefaultAmount = defaultAmount,
                DisplayAmount = displayAmount,
                AllowDuplicateInstances = effectiveAllowDuplicateInstances,
                MaxDuplicateInstancesPerCard = effectiveMaxDuplicateInstancesPerCard,
                DistinguishDuplicatesByAmount = distinguishDuplicatesByAmount,
                SupportsComposite = supportsComposite,
                IsVanilla = isVanilla,
            });
        }

        private static bool TryGetDuplicateRulesFromCanonical(EnchantmentModel canonical, out bool allowDuplicateInstances, out int? maxDuplicateInstancesPerCard)
        {
            allowDuplicateInstances = default;
            maxDuplicateInstancesPerCard = default;

            PropertyInfo? allowProperty = canonical.GetType().GetProperty("AllowDuplicateInstances", BindingFlags.Public | BindingFlags.Instance);
            if (allowProperty?.PropertyType != typeof(bool))
            {
                return false;
            }

            allowDuplicateInstances = (bool)allowProperty.GetValue(canonical)!;

            PropertyInfo? maxProperty = canonical.GetType().GetProperty("MaxDuplicateInstancesPerCard", BindingFlags.Public | BindingFlags.Instance);
            if (maxProperty == null)
            {
                maxDuplicateInstancesPerCard = null;
                return true;
            }

            object? maxValue = maxProperty.GetValue(canonical);
            if (maxValue is int intValue)
            {
                maxDuplicateInstancesPerCard = intValue;
            }
            else
            {
                maxDuplicateInstancesPerCard = null;
            }

            return true;
        }

        private static int DecimalToInt(decimal value)
        {
            return Math.Max(1, decimal.ToInt32(decimal.Round(value)));
        }
    }
}
