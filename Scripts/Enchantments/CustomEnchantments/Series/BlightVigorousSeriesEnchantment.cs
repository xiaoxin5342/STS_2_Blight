// using System.Linq;
// using System.Threading.Tasks;
// using MegaCrit.Sts2.Core.Entities.Cards;
// using MegaCrit.Sts2.Core.Entities.Enchantments;
// using MegaCrit.Sts2.Core.GameActions.Multiplayer;
// using MegaCrit.Sts2.Core.Models;
// using MegaCrit.Sts2.Core.ValueProps;

// namespace BlightMod.Enchantments.CustomEnchantments.Series
// {
//     public abstract class BlightVigorousSeriesEnchantment : EnchantmentModel, IBlightEnchantment
//     {
//         protected abstract int DamageBonus { get; }

//         protected abstract BlightEnchantmentRarity TierRarity { get; }

//         public override bool ShowAmount => true;

//         public override int DisplayAmount => DamageBonus;

//         public override bool CanEnchantCardType(CardType cardType)
//         {
//             return cardType == CardType.Attack;
//         }

//         public override decimal EnchantDamageAdditive(decimal originalDamage, ValueProp props)
//         {
//             if (Status != EnchantmentStatus.Normal)
//             {
//                 return 0m;
//             }

//             if (!props.HasFlag(ValueProp.Move) || props.HasFlag(ValueProp.Unpowered))
//             {
//                 return 0m;
//             }

//             return DamageBonus;
//         }

//         public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
//         {
//             if (cardPlay?.Card != null && cardPlay.Card != Card)
//             {
//                 return Task.CompletedTask;
//             }

//             Status = EnchantmentStatus.Disabled;
//             return Task.CompletedTask;
//         }

//         public BlightEnchantmentRarity Rarity => TierRarity;

//         public bool CanApplyTo(CardModel card)
//         {
//             if (card == null || !CanEnchantCardType(card.Type))
//             {
//                 return false;
//             }

//             bool hasAnyVigorous = BlightEnchantmentManager
//                 .GetEntries(card)
//                 .Any(e => BlightVigorousSeriesIds.Contains(e.EnchantmentId));
//             if (hasAnyVigorous)
//             {
//                 return false;
//             }

//             return card.Pile == null
//                 || card.Pile.Type != PileType.Deck
//                 || !card.Keywords.Contains(CardKeyword.Unplayable);
//         }

//         public bool AllowDuplicateInstances => true;

//         public int? MaxDuplicateInstancesPerCard => null;

//         private static readonly ModelId[] BlightVigorousSeriesIds =
//         {
//             ModelDb.Enchantment<BlightVigorous3Enchantment>().Id,
//             ModelDb.Enchantment<BlightVigorous6Enchantment>().Id,
//             ModelDb.Enchantment<BlightVigorous9Enchantment>().Id,
//         };
//     }
// }