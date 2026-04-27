// using MegaCrit.Sts2.Core.Factories;
// using MegaCrit.Sts2.Core.Models;
// using MegaCrit.Sts2.Core.Random;

// namespace BlightMod.Rewards.ForgeRelics
// {
//     public static class BlightForgeRelicFactory
//     {
//         public static RelicModel PullNextRelic(MegaCrit.Sts2.Core.Entities.Players.Player player, BlightForgeRelicTier tier, Rng rng)
//         {
//             RelicModel? forgeRelic = BlightForgeRelicRegistry.RollMutable(tier, rng);
//             if (forgeRelic != null)
//             {
//                 return forgeRelic;
//             }

//             return RelicFactory.PullNextRelicFromFront(player).ToMutable();
//         }
//     }
// }
