using System;
using System.Collections.Generic;
using System.Linq;
using BlightMod.Neow.Patches;
using BlightMod.Rewards.Patches;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;

namespace BlightMod.Patches;

[HarmonyPatch(typeof(ReflectionHelper), nameof(ReflectionHelper.GetSubtypesInMods), typeof(Type))]
internal static class MultiplayerMessageTypeOrderPatch
{
    public static void Postfix(Type parentType, ref IEnumerable<Type> __result)
    {
        if (parentType != typeof(INetMessage) || __result == null)
        {
            return;
        }

        __result = __result
            .OrderBy(static type => type.Assembly.GetName().Name, StringComparer.Ordinal)
            .ThenBy(static type => type.FullName, StringComparer.Ordinal)
            .ToArray();
    }

    public static void InitializeDeterministicMessageTypes()
    {
        try
        {
            int neowId = MessageTypes.TypeToId<BlightNeowPlayerStateSyncMessage>();
            int forgeId = MessageTypes.TypeToId<ForgeRewardStateSyncMessage>();
            Log.Info($"[Blight][Net] Deterministic message ids initialized. Neow={neowId}, Forge={forgeId}");
        }
        catch (Exception e)
        {
            Log.Error($"[Blight][Net] Failed to initialize deterministic message ids: {e}");
        }
    }
}