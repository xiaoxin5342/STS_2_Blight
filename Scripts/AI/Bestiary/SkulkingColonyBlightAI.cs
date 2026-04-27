using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace BlightMod.AI.Bestiary;

internal static class SkulkingColonyBlightNumbers
{
    public const int OriginalHardenedShell = 20;
    public const int EliteA2PlusHardenedShell = 25;
    public const int EliteA2PlusHardToKill = 8;
    public const int MutantHardToKill = 6;
    public const string InertiaMoveName = "INERTIA_MOVE";
    public const string ZoomMoveName = "ZOOM_MOVE";
    public const string SuperCrabMoveName = "SUPER_CRAB_MOVE";
    public const string PiercingStabsMoveName = "PIERCING_STABS_MOVE";
    public const string SmashMoveName = "SMASH_MOVE";
}

public sealed class SkulkingColonyBlightAI : IBlightMonsterAI
{
    private static readonly FieldInfo? MoveStateMachineField = AccessTools.Field(typeof(MonsterModel), "_moveStateMachine");

    public string TargetMonsterId => "SkulkingColony";

    public void ApplyBlightStartBuffs(MonsterModel monster, int blightAscensionLevel)
    {
        if (monster is not SkulkingColony skulkingColony || !BlightAIContext.ShouldOverrideMonsterAi(monster))
        {
            return;
        }

        if (BlightAIContext.IsCurrentNodeMutant())
        {
            _ = BlightMod.Compat.BetaCompat.ApplyPower<HardToKillPower>(skulkingColony.Creature, SkulkingColonyBlightNumbers.MutantHardToKill, skulkingColony.Creature, null);
            return;
        }

        int extraShell = SkulkingColonyBlightNumbers.EliteA2PlusHardenedShell - SkulkingColonyBlightNumbers.OriginalHardenedShell;
        if (extraShell > 0)
        {
            _ = BlightMod.Compat.BetaCompat.ApplyPower<HardenedShellPower>(skulkingColony.Creature, extraShell, skulkingColony.Creature, null);
        }

        _ = BlightMod.Compat.BetaCompat.ApplyPower<HardToKillPower>(skulkingColony.Creature, SkulkingColonyBlightNumbers.EliteA2PlusHardToKill, skulkingColony.Creature, null);
    }

    public MonsterMoveStateMachine GenerateBlightStateMachine(MonsterModel monster, int blightAscensionLevel)
    {
        if (monster is not SkulkingColony skulkingColony)
        {
            return (MonsterMoveStateMachine)MoveStateMachineField!.GetValue(monster)!;
        }

        if (!BlightAIContext.ShouldOverrideMonsterAi(monster))
        {
            return (MonsterMoveStateMachine)MoveStateMachineField!.GetValue(monster)!;
        }

        var inertiaMove = new MoveState(
            SkulkingColonyBlightNumbers.InertiaMoveName,
            targets => InvokeOriginalMoveAsync(skulkingColony, "InertiaMove", targets),
            new DefendIntent(),
            new BuffIntent());

        var zoomMove = new MoveState(
            SkulkingColonyBlightNumbers.ZoomMoveName,
            targets => InvokeOriginalMoveAsync(skulkingColony, "ZoomMove", targets),
            new SingleAttackIntent(GetPrivateIntProperty(skulkingColony, "ZoomDamage")));

        int multiHitDamage = GetPrivateIntProperty(skulkingColony, "SuperCrabDamage", "PiercingStabsDamage");
        int multiHitRepeat = GetPrivateIntProperty(skulkingColony, "SuperCrabRepeat", "PiercingStabsRepeat");
        string multiHitMethod = ResolveFirstAvailableMethodName(skulkingColony, "SuperCrabMove", "PiercingStabsMove");
        string multiHitStateName = multiHitMethod == "PiercingStabsMove"
            ? SkulkingColonyBlightNumbers.PiercingStabsMoveName
            : SkulkingColonyBlightNumbers.SuperCrabMoveName;

        var multiHitMove = new MoveState(
            multiHitStateName,
            targets => InvokeOriginalMoveAsync(skulkingColony, multiHitMethod, targets),
            new MultiAttackIntent(multiHitDamage, multiHitRepeat));

        var smashMove = new MoveState(
            SkulkingColonyBlightNumbers.SmashMoveName,
            targets => InvokeOriginalMoveAsync(skulkingColony, "SmashMove", targets),
            new SingleAttackIntent(GetPrivateIntProperty(skulkingColony, "SmashDamage")),
            new StatusIntent(4));

        smashMove.FollowUpState = zoomMove;
        zoomMove.FollowUpState = inertiaMove;
        inertiaMove.FollowUpState = multiHitMove;
        multiHitMove.FollowUpState = smashMove;

        return new MonsterMoveStateMachine(
            new List<MonsterState> { inertiaMove, zoomMove, multiHitMove, smashMove },
            smashMove);
    }

    private static int GetPrivateIntProperty(object target, params string[] propertyNames)
    {
        for (int i = 0; i < propertyNames.Length; i++)
        {
            string propertyName = propertyNames[i];
            object? value = AccessTools.Property(target.GetType(), propertyName)?.GetValue(target);
            if (value is int intValue)
            {
                return intValue;
            }
        }

        throw new MissingMemberException(target.GetType().FullName, string.Join("/", propertyNames));
    }

    private static string ResolveFirstAvailableMethodName(object target, params string[] methodNames)
    {
        for (int i = 0; i < methodNames.Length; i++)
        {
            string methodName = methodNames[i];
            if (AccessTools.Method(target.GetType(), methodName) != null)
            {
                return methodName;
            }
        }

        throw new MissingMethodException(target.GetType().FullName, string.Join("/", methodNames));
    }

    private static Task InvokeOriginalMoveAsync(SkulkingColony skulkingColony, string methodName, IReadOnlyList<Creature> targets)
    {
        return (Task)(AccessTools.Method(typeof(SkulkingColony), methodName)?.Invoke(skulkingColony, new object[] { targets })
            ?? throw new MissingMethodException(typeof(SkulkingColony).FullName, methodName));
    }
}
