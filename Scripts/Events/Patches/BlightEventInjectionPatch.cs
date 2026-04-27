using BlightMod.Core;
using BlightMod.Events.Models;
using HarmonyLib;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace BlightMod.Events.Patches;

[HarmonyPatch(typeof(Hook), nameof(Hook.ModifyNextEvent))]
public static class BlightEventInjectionPatch
{
    private const float RareInjectChance = 0.60f;
    private const float InjectChance = 0.60f;

    [HarmonyPostfix]
    public static void Postfix(IRunState runState, EventModel currentEvent, ref EventModel __result)
    {
        if (!BlightModeManager.IsBlightModeActive)
        {
            return;
        }

        if (BlightModeManager.BlightAscensionLevel < 0)
        {
            return;
        }

        if (runState is not RunState state)
        {
            return;
        }

        if (state.Rng.Niche.NextFloat() < RareInjectChance)
        {
            List<EventModel> rareCandidates = new List<EventModel>
            {
                ModelDb.Event<BlightBloomingMind>(),
                ModelDb.Event<BlightNeedPower>(),
                ModelDb.Event<BlightGoldenLoop>(),
                ModelDb.Event<BlightDemonBlacksmith>(),
            };

            List<EventModel> allowedRareCandidates = rareCandidates.FindAll(c => c.IsAllowed(state) && !state.VisitedEventIds.Contains(c.Id));
            if (allowedRareCandidates.Count > 0)
            {
                int pick = state.Rng.Niche.NextInt(allowedRareCandidates.Count);
                __result = allowedRareCandidates[pick];
                return;
            }
        }

        if (!IsFirstAct(state.CurrentActIndex))
        {
            return;
        }

        if (state.Rng.Niche.NextFloat() >= InjectChance)
        {
            return;
        }

        EventModel candidate = ModelDb.Event<BlightPrimitiveTribe>();
        if (!candidate.IsAllowed(state) || state.VisitedEventIds.Contains(candidate.Id))
        {
            return;
        }

        __result = candidate;
    }

    private static bool IsFirstAct(int currentActIndex)
    {
        // Different builds may report Act 1 as index 0 or 1.
        return currentActIndex <= 1;
    }
}
