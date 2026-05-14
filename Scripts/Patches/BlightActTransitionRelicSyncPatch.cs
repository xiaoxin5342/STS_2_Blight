using System;
using BlightMod.Compat;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Game;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Multiplayer.Transport;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace BlightMod.Patches;

public sealed class BlightActRelicStateSyncMessage : INetMessage, IPacketSerializable, IRunLocationTargetedMessage
{
    public bool ShouldBroadcast => true;

#if STS2_BETA105
    public bool ShouldBuffer => true;
#endif

    public NetTransferMode Mode => NetTransferMode.Reliable;

    public LogLevel LogLevel => LogLevel.Debug;

    public RunLocation Location { get; set; }

    public ulong TargetPlayerId { get; set; }

    public SerializablePlayer PlayerState { get; set; } = new SerializablePlayer();

    public void Serialize(PacketWriter writer)
    {
        writer.Write(Location);
        writer.WriteULong(TargetPlayerId);
        writer.Write(PlayerState);
    }

    public void Deserialize(PacketReader reader)
    {
        Location = reader.Read<RunLocation>();
        TargetPlayerId = reader.ReadULong();
        PlayerState = reader.Read<SerializablePlayer>();
    }
}

public static class BlightActTransitionRelicSyncPatch
{
    public static void TryBroadcastPlayerState(Player player)
    {
        if (player?.RunState == null || RunManager.Instance?.NetService == null)
        {
            return;
        }

        if (RunManager.Instance.NetService.Type == NetGameType.Singleplayer)
        {
            return;
        }

        var buffer = RunManager.Instance.RunLocationTargetedBuffer;
        if (buffer == null)
        {
            return;
        }

        BlightActRelicStateSyncMessage message = new BlightActRelicStateSyncMessage
        {
            Location = (RunLocation)BetaCompat.GetBufferCurrentLocation(buffer),
            TargetPlayerId = player.NetId,
            PlayerState = player.ToSerializable(),
        };

        RunManager.Instance.NetService.SendMessage(message);
    }
}

[HarmonyPatch(typeof(OneOffSynchronizer), MethodType.Constructor, typeof(RunLocationTargetedMessageBuffer), typeof(MegaCrit.Sts2.Core.Multiplayer.Game.INetGameService), typeof(IPlayerCollection), typeof(ulong))]
public static class OneOffSynchronizerActRelicStateRegisterPatch
{
    public static void Postfix(OneOffSynchronizer __instance)
    {
        try
        {
            RunManager.Instance?.RunLocationTargetedBuffer?.RegisterMessageHandler<BlightActRelicStateSyncMessage>(HandleActRelicStateSyncMessage);
        }
        catch (Exception e)
        {
            Log.Error($"[Blight] Failed to register act relic state sync handler: {e}");
        }
    }

    private static void HandleActRelicStateSyncMessage(BlightActRelicStateSyncMessage message, ulong senderId)
    {
        try
        {
            if (message?.PlayerState == null || RunManager.Instance?.DebugOnlyGetState() == null)
            {
                return;
            }

            if (message.TargetPlayerId != senderId)
            {
                return;
            }

            Player targetPlayer = RunManager.Instance.DebugOnlyGetState().GetPlayer(senderId);
            if (targetPlayer == null)
            {
                return;
            }

            if (targetPlayer.NetId != message.PlayerState.NetId)
            {
                return;
            }

            targetPlayer.SyncWithSerializedPlayer(message.PlayerState);
        }
        catch (Exception e)
        {
            Log.Error($"[Blight] Act relic state sync handler failed: {e}");
        }
    }
}