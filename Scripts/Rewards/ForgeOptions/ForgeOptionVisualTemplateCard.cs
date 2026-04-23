// using System;
// using System.Collections.Generic;
// using Godot;
// using MegaCrit.Sts2.Core.Entities.Cards;
// using MegaCrit.Sts2.Core.Helpers;
// using MegaCrit.Sts2.Core.Models;

// namespace BlightMod.Rewards.ForgeOptions
// {
//     internal sealed class ForgeOptionVisualTemplateCard : CardModel
//     {
//         private static readonly Dictionary<string, ForgeOptionVisualTemplateCard> Cache = new Dictionary<string, ForgeOptionVisualTemplateCard>(StringComparer.OrdinalIgnoreCase);

//         private string _portraitPath = MissingPortraitPath;

//         private ForgeOptionVisualTemplateCard()
//             : base(0, CardType.Skill, CardRarity.Rare, TargetType.None, shouldShowInCardLibrary: false)
//         {
//         }

//         public override CardType Type => CardType.Skill;

//         public override CardRarity Rarity => CardRarity.Rare;

//         public override string PortraitPath => _portraitPath;

//         public static CardModel? Create(string entry)
//         {
//             if (string.IsNullOrWhiteSpace(entry))
//             {
//                 return null;
//             }

//             if (Cache.TryGetValue(entry, out ForgeOptionVisualTemplateCard? cached))
//             {
//                 return cached;
//             }

//             ForgeOptionVisualTemplateCard card = new ForgeOptionVisualTemplateCard();
//             card.InitId(new ModelId("cards", StringHelper.Slugify($"blight_forge_visual_{entry}")));
//             card._portraitPath = ResolvePortraitPath(entry);
//             Cache[entry] = card;
//             return card;
//         }

//         private static string ResolvePortraitPath(string entry)
//         {
//             string lowered = entry.ToLowerInvariant();

//             string relicPath = ImageHelper.GetImagePath($"relics/{lowered}.png");
//             if (ResourceLoader.Exists(relicPath))
//             {
//                 return relicPath;
//             }

//             string betaRelicPath = ImageHelper.GetImagePath($"relics/beta/{lowered}.png");
//             if (ResourceLoader.Exists(betaRelicPath))
//             {
//                 return betaRelicPath;
//             }

//             string powerPath = ImageHelper.GetImagePath($"powers/{lowered}.png");
//             if (ResourceLoader.Exists(powerPath))
//             {
//                 return powerPath;
//             }

//             string enchantPath = ImageHelper.GetImagePath($"enchantments/{lowered}.png");
//             if (ResourceLoader.Exists(enchantPath))
//             {
//                 return enchantPath;
//             }

//             return MissingPortraitPath;
//         }
//     }
// }
