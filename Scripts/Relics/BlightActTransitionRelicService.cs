using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BlightMod.Core;
using BlightMod.Patches;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;

namespace BlightMod.Relics;

internal static class BlightActTransitionRelicService
{
    private static readonly IReadOnlyList<ModelId> TransitionRelicIds =
    [
        ModelDb.Relic<BlightTimeMazeRelic>().Id,
        ModelDb.Relic<BlightMuzzleRelic>().Id,
        ModelDb.Relic<BlightDreadTrophyRelic>().Id,
        ModelDb.Relic<BlightMindTwistRelic>().Id,
        ModelDb.Relic<BlightOverthinkingRelic>().Id,
        ModelDb.Relic<BlightPostPlagueDurianRelic>().Id,
    ];

    public static async Task GrantForActTransitionAsync(RunState? runState, int grantRound)
    {
        if (runState == null || !BlightModeManager.IsBlightModeActive)
        {
            return;
        }

        bool isMultiplayer = RunManager.Instance?.NetService != null
            && RunManager.Instance.NetService.Type != NetGameType.Singleplayer;
        ulong? localNetId = LocalContext.NetId;

        foreach (Player player in runState.Players)
        {
            if (isMultiplayer && localNetId != player.NetId)
            {
                continue;
            }

            if (!TryPickRelicIdForPlayer(player, runState, grantRound, out ModelId pickedRelicId))
            {
                continue;
            }

            RelicModel relic = ModelDb.GetById<RelicModel>(pickedRelicId).ToMutable();
            relic.Owner = player;
            await RelicCmd.Obtain(relic, player);

            BlightActTransitionRelicSyncPatch.TryBroadcastPlayerState(player);
            Log.Info($"[Blight][ActRelic] Granted {pickedRelicId.Entry} to player {player.NetId} (round={grantRound}).");
        }
    }

    private static bool TryPickRelicIdForPlayer(Player player, RunState runState, int grantRound, out ModelId pickedRelicId)
    {
        List<ModelId> candidates = TransitionRelicIds
            .Where(id => !player.Relics.Any(relic => relic.Id == id))
            .OrderBy(id => id.Entry, StringComparer.Ordinal)
            .ToList();

        if (candidates.Count == 0)
        {
            pickedRelicId = default;
            return false;
        }

        int hash = MegaCrit.Sts2.Core.Helpers.StringHelper.GetDeterministicHashCode(
            $"{runState.Rng.StringSeed}:BLIGHT_ACT_RELIC:{player.NetId}:{grantRound}");
        Random random = new Random(hash);
        pickedRelicId = candidates[random.Next(candidates.Count)];
        return true;
    }
}