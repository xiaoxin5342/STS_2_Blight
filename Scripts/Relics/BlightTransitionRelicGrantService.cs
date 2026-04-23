// using System;
// using System.Collections.Generic;
// using System.Linq;
// using System.Threading.Tasks;
// using BlightMod.Rewards.Patches;
// using MegaCrit.Sts2.Core.Commands;
// using MegaCrit.Sts2.Core.Context;
// using MegaCrit.Sts2.Core.Entities.Players;
// using MegaCrit.Sts2.Core.Entities.Relics;
// using MegaCrit.Sts2.Core.Logging;
// using MegaCrit.Sts2.Core.Models;
// using MegaCrit.Sts2.Core.Multiplayer.Game;
// using MegaCrit.Sts2.Core.Runs;

// namespace BlightMod.Relics;

// internal static class BlightTransitionRelicGrantService
// {
//     private static readonly Func<RelicModel>[] TransitionRelicPool =
//     {
//         static () => ModelDb.Relic<BlightTimeMazeRelic>(),
//         static () => ModelDb.Relic<BlightMuzzleRelic>(),
//         static () => ModelDb.Relic<BlightDreadTrophyRelic>(),
//         static () => ModelDb.Relic<BlightMindTwistRelic>(),
//         static () => ModelDb.Relic<BlightOverthinkingRelic>(),
//         static () => ModelDb.Relic<BlightPostPlagueDurianRelic>()
//     };

//     public static async Task GrantOnceForActTransition(RunState? runState, int transitionIndex)
//     {
//         if (runState == null || !BlightMod.Core.BlightModeManager.IsBlightModeActive)
//         {
//             return;
//         }

//         bool isMultiplayer = RunManager.Instance?.NetService?.Type != NetGameType.Singleplayer;
//         ulong? localNetId = LocalContext.NetId;

//         foreach (Player player in runState.Players)
//         {
//             if (isMultiplayer)
//             {
//                 if (!localNetId.HasValue || player.NetId != localNetId.Value)
//                 {
//                     continue;
//                 }
//             }

//             await TryGrantSinglePlayerRelic(player, runState, transitionIndex);
//         }
//     }

//     private static async Task TryGrantSinglePlayerRelic(Player player, RunState runState, int transitionIndex)
//     {
//         List<RelicModel> candidates = TransitionRelicPool
//             .Select(factory => factory())
//             .Where(relic => player.GetRelic(relic.Id) == null)
//             .ToList();

//         if (candidates.Count == 0)
//         {
//             Log.Info($"[Blight][ActRelic] No remaining transition relic for player={player.NetId} at transition={transitionIndex}.");
//             return;
//         }

//         int pickIndex = GetDeterministicPickIndex(runState, player, transitionIndex, candidates.Count);
//         RelicModel pickedCanonical = candidates[pickIndex];

//         RelicModel relic = pickedCanonical.ToMutable();
//         relic.Owner = player;
//         await RelicCmd.Obtain(relic, player);

//         ForgeRewardSyncPatch.TryBroadcastPlayerState(player);
//         Log.Info($"[Blight][ActRelic] Granted {pickedCanonical.Id.Entry} to player={player.NetId} at transition={transitionIndex}.");
//     }

//     private static int GetDeterministicPickIndex(RunState runState, Player player, int transitionIndex, int candidateCount)
//     {
//         string key = $"{runState.Rng.StringSeed}_BLIGHT_ACT_RELIC_{player.NetId}_{transitionIndex}";
//         int hash = MegaCrit.Sts2.Core.Helpers.StringHelper.GetDeterministicHashCode(key);
//         return Math.Abs(hash) % candidateCount;
//     }
// }