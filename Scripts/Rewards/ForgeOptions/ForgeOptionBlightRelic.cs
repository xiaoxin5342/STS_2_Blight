// using System;
// using System.Collections.Generic;
// using System.Threading.Tasks;
// using BlightMod.Enchantments;
// using BlightMod.Rewards.ForgeRelics;
// using MegaCrit.Sts2.Core.Commands;
// using MegaCrit.Sts2.Core.Entities.Cards;
// using MegaCrit.Sts2.Core.Entities.Players;
// using MegaCrit.Sts2.Core.HoverTips;
// using MegaCrit.Sts2.Core.Logging;
// using MegaCrit.Sts2.Core.Models;
// using MegaCrit.Sts2.Core.Random;
// using MegaCrit.Sts2.Core.Runs;

// namespace BlightMod.Rewards.ForgeOptions
// {
//     /// <summary>
//     /// 锻造专属遗物选项。
//     /// 与普通 `RelicFactory` 掉落池隔离，只从 `BlightForgeRelicRegistry` 抽取。
//     /// </summary>
//     public sealed class ForgeOptionBlightRelic : IForgeOption
//     {
//         private readonly BlightEnchantmentRarity _rarity;
//         private readonly BlightForgeRelicTier _relicTier;

//         public ForgeOptionBlightRelic(BlightEnchantmentRarity rarity, BlightForgeRelicTier relicTier)
//         {
//             _rarity = rarity;
//             _relicTier = relicTier;
//         }

//         public string Title => "荒疫遗物";

//         public string Description => $"获得一件锻造专属遗物（{GetTierLabel(_relicTier)}）。";

//         public BlightEnchantmentRarity Rarity => _rarity;

//         public CardRarity DisplayCardRarity => _rarity switch
//         {
//             BlightEnchantmentRarity.Uncommon => CardRarity.Uncommon,
//             BlightEnchantmentRarity.Rare => CardRarity.Rare,
//             BlightEnchantmentRarity.UltraRare => CardRarity.Rare,
//             _ => CardRarity.Common,
//         };

//         public IEnumerable<IHoverTip> HoverTips => Array.Empty<IHoverTip>();

//         public bool CanExecute(Player player)
//         {
//             return player?.RunState != null && BlightForgeRelicRegistry.HasAny(_relicTier);
//         }

//         public async Task<bool> ExecuteAsync(Player player, Rng rng)
//         {
//             if (player?.RunState == null)
//             {
//                 return false;
//             }

//             RelicModel relic = BlightForgeRelicFactory.PullNextRelic(player, _relicTier, rng);
//             Log.Info($"[Blight][ForgeRelic] Grant forge-only relic={relic.Id} tier={_relicTier}");
//             await RelicCmd.Obtain(relic, player);

//             RunManager.Instance?.RewardSynchronizer.SyncLocalObtainedRelic(relic);
//             return true;
//         }

//         private static string GetTierLabel(BlightForgeRelicTier tier)
//         {
//             return tier switch
//             {
//                 BlightForgeRelicTier.Uncommon => "非凡",
//                 BlightForgeRelicTier.Rare => "稀有",
//                 BlightForgeRelicTier.UltraRare => "超稀有",
//                 _ => "普通",
//             };
//         }
//     }
// }