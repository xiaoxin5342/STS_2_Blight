// using System.Threading.Tasks;
// using BlightMod.Enchantments.Patches;
// using MegaCrit.Sts2.Core.Entities.Cards;
// using MegaCrit.Sts2.Core.GameActions.Multiplayer;
// using MegaCrit.Sts2.Core.Models;

// namespace BlightMod.Enchantments.CustomEnchantments.Series
// {
//     public abstract class BlightParameterizedMomentumEnchantment : EnchantmentModel, IBlightEnchantment
//     {
//         protected abstract int GrowthAmount { get; }

//         public override bool ShowAmount => true;

//         public override int DisplayAmount => GrowthAmount;

//         public override bool CanEnchantCardType(CardType cardType)
//         {
//             return cardType == CardType.Attack;
//         }

//         public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
//         {
//             if (cardPlay.Card != Card)
//             {
//                 return Task.CompletedTask;
//             }

//             BlightMomentumTracker.AddPendingGrowth(Card, Id, GrowthAmount);
//             return Task.CompletedTask;
//         }

//         public bool CanApplyTo(CardModel card)
//         {
//             return card != null
//                 && CanEnchantCardType(card.Type)
//                 && (card.Pile == null || card.Pile.Type != PileType.Deck || !card.Keywords.Contains(CardKeyword.Unplayable));
//         }

//         public bool AllowDuplicateInstances => false;

//         public int? MaxDuplicateInstancesPerCard => 1;
//     }
// }