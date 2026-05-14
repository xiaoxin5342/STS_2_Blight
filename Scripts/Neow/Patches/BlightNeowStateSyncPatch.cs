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
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace BlightMod.Neow.Patches;

internal sealed class BlightNeowPlayerStateSyncMessage : INetMessage, IPacketSerializable, IRunLocationTargetedMessage
{
    public bool ShouldBroadcast => true;

#if STS2_BETA105
    public bool ShouldBuffer => true;
#endif

    public NetTransferMode Mode => NetTransferMode.Reliable;

    public LogLevel LogLevel => LogLevel.Debug;

    public RunLocation Location { get; set; }

    public ulong TargetPlayerId { get; set; }

    public SerializablePlayer PlayerState { get; set; } = new();

    public SerializableRunRngSet RunRng { get; set; } = new();

    public SerializableRelicGrabBag SharedRelicGrabBag { get; set; } = new();

    public List<uint> ChoiceIds { get; set; } = new();

    public void Serialize(PacketWriter writer)
    {
        writer.Write(Location);
        writer.WriteULong(TargetPlayerId);
        writer.Write(PlayerState);
        writer.Write(RunRng);
        writer.Write(SharedRelicGrabBag);
        writer.WriteInt(ChoiceIds.Count);
        foreach (uint choiceId in ChoiceIds)
        {
            writer.WriteUInt(choiceId);
        }
    }

    public void Deserialize(PacketReader reader)
    {
        Location = reader.Read<RunLocation>();
        TargetPlayerId = reader.ReadULong();
        PlayerState = reader.Read<SerializablePlayer>();
        RunRng = reader.Read<SerializableRunRngSet>();
        SharedRelicGrabBag = reader.Read<SerializableRelicGrabBag>();
        int choiceCount = reader.ReadInt();
        ChoiceIds = new List<uint>(choiceCount);
        for (int index = 0; index < choiceCount; index++)
        {
            ChoiceIds.Add(reader.ReadUInt());
        }
    }
}

internal static class BlightNeowStateSync
{
    public static void TryBroadcastPlayerState(Player? player)
    {
        if (player?.RunState == null || RunManager.Instance?.NetService == null)
        {
            return;
        }

        if (RunManager.Instance.NetService.Type == NetGameType.Singleplayer)
        {
            return;
        }

        RunLocationTargetedMessageBuffer? buffer = RunManager.Instance.RunLocationTargetedBuffer;
        if (buffer == null)
        {
            return;
        }

        BlightNeowPlayerStateSyncMessage message = new()
        {
            Location = (RunLocation)BetaCompat.GetBufferCurrentLocation(buffer),
            TargetPlayerId = player.NetId,
            PlayerState = player.ToSerializable(),
            RunRng = player.RunState.Rng.ToSerializable(),
            SharedRelicGrabBag = player.RunState.SharedRelicGrabBag.ToSerializable(),
            ChoiceIds = RunManager.Instance.PlayerChoiceSynchronizer?.ChoiceIds.ToList() ?? new List<uint>()
        };

        RunManager.Instance.NetService.SendMessage(message);
    }
}

[HarmonyPatch(typeof(OneOffSynchronizer), MethodType.Constructor, typeof(RunLocationTargetedMessageBuffer), typeof(INetGameService), typeof(IPlayerCollection), typeof(ulong))]
internal static class OneOffSynchronizerBlightNeowStateRegisterPatch
{
    public static void Postfix()
    {
        try
        {
            RunManager.Instance?.RunLocationTargetedBuffer?.RegisterMessageHandler<BlightNeowPlayerStateSyncMessage>(HandleBlightNeowPlayerStateSyncMessage);
        }
        catch (Exception e)
        {
            Log.Error($"[Blight][Neow] Failed to register player state sync handler: {e}");
        }
    }

    private static void HandleBlightNeowPlayerStateSyncMessage(BlightNeowPlayerStateSyncMessage message, ulong senderId)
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
            targetPlayer.RunState.Rng.LoadFromSerializable(message.RunRng);
            targetPlayer.RunState.SharedRelicGrabBag.LoadFromSerializable(message.SharedRelicGrabBag);
            RunManager.Instance.PlayerChoiceSynchronizer?.FastForwardChoiceIds(message.ChoiceIds);
        }
        catch (Exception e)
        {
            Log.Error($"[Blight][Neow] Player state sync handler failed: {e}");
        }
    }
}