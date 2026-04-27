using HarmonyLib;
using BlightMod.AI.Buffs;
using BlightMod.Core;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace BlightMod.AI.Bestiary;

public sealed class RocketBlightAI : IBlightMonsterAI
{
    private const int EnragedDamage = 40;

    public string TargetMonsterId => "Rocket";

    public void ApplyBlightStartBuffs(MonsterModel monster, int blightAscensionLevel)
    {
        if (!BlightAIContext.ShouldOverrideMonsterAi(monster) || monster is not Rocket rocket)
        {
            return;
        }

        _ = BlightMod.Compat.BetaCompat.ApplyPower<CrabHeartPower>(rocket.Creature, 1m, rocket.Creature, null);
    }

    public MonsterMoveStateMachine GenerateBlightStateMachine(MonsterModel monster, int blightAscensionLevel)
    {
        if (monster is not Rocket rocket || !BlightAIContext.ShouldOverrideMonsterAi(monster))
        {
            return (MonsterMoveStateMachine)AccessTools.Field(typeof(MonsterModel), "_moveStateMachine").GetValue(monster)!;
        }

        int targetingReticleDamage = (int)AccessTools.Property(typeof(Rocket), "TargetingReticleDamage")!.GetValue(rocket)!;
        int precisionBeamDamage = (int)AccessTools.Property(typeof(Rocket), "PrecisionBeamDamage")!.GetValue(rocket)!;
        int laserDamage = (int)AccessTools.Property(typeof(Rocket), "LaserDamage")!.GetValue(rocket)!;

        var targetingReticleMove = new MoveState("TARGETING_RETICLE_MOVE", targets => InvokeOriginalMove(rocket, "TargetingReticleMove", targets), new SingleAttackIntent(targetingReticleDamage));
        var precisionBeamMove = new MoveState("PRECISION_BEAM_MOVE", targets => InvokeOriginalMove(rocket, "PrecisionBeamMove", targets), new SingleAttackIntent(precisionBeamDamage));
        var chargeUpMove = new MoveState("CHARGE_UP_MOVE", targets => InvokeOriginalMove(rocket, "ChargeUpMove", targets), new BuffIntent());
        var laserMove = new MoveState("LASER_MOVE", targets => InvokeOriginalMove(rocket, "LaserMove", targets), new SingleAttackIntent(laserDamage));
        var rechargeMove = new MoveState("RECHARGE_MOVE", targets => InvokeOriginalMove(rocket, "RechargeMove", targets), new SleepIntent());
        var twinRageMove = new MoveState(CrabHeartPower.RageMoveId, targets => TwinRageMove(rocket, targets), new BuffIntent(), new DebuffIntent());
        var enragedStrikeMove = new MoveState("ENRAGED_STRIKE_MOVE", targets => EnragedStrikeMove(rocket, targets), new SingleAttackIntent(EnragedDamage));

        targetingReticleMove.FollowUpState = precisionBeamMove;
        precisionBeamMove.FollowUpState = chargeUpMove;
        chargeUpMove.FollowUpState = laserMove;
        laserMove.FollowUpState = rechargeMove;
        rechargeMove.FollowUpState = targetingReticleMove;
        twinRageMove.FollowUpState = enragedStrikeMove;
        enragedStrikeMove.FollowUpState = enragedStrikeMove;

        return new MonsterMoveStateMachine(
            new System.Collections.Generic.List<MonsterState>
            {
                targetingReticleMove,
                precisionBeamMove,
                chargeUpMove,
                laserMove,
                rechargeMove,
                twinRageMove,
                enragedStrikeMove
            },
            targetingReticleMove);
    }

    private static async System.Threading.Tasks.Task TwinRageMove(Rocket rocket, System.Collections.Generic.IReadOnlyList<Creature> targets)
    {
        await BlightMod.Compat.BetaCompat.ApplyPower<BloodragePower>(targets, 1m, rocket.Creature, null);
        await BlightMod.Compat.BetaCompat.ApplyPower<FrailPower>(targets, 99m, rocket.Creature, null);
        await BlightMod.Compat.BetaCompat.ApplyPower<HardenedShellPower>(rocket.Creature, 60m, rocket.Creature, null);
    }

    private static async System.Threading.Tasks.Task EnragedStrikeMove(Rocket rocket, System.Collections.Generic.IReadOnlyList<Creature> targets)
    {
        string? attackSfx = (string?)AccessTools.Property(typeof(MonsterModel), "AttackSfx")?.GetValue(rocket);
        await DamageCmd.Attack(EnragedDamage).FromMonster(rocket).WithAttackerFx(null, attackSfx)
            .WithHitFx("vfx/vfx_attack_blunt")
            .Execute(null);
    }

    private static System.Threading.Tasks.Task InvokeOriginalMove(Rocket rocket, string methodName, System.Collections.Generic.IReadOnlyList<Creature> targets)
    {
        return (System.Threading.Tasks.Task)AccessTools.Method(typeof(Rocket), methodName)!.Invoke(rocket, new object[] { targets })!;
    }
}

internal static class RocketBlightHpNumbers
{
    public const int A0HpAdd = 0;
    public const int A1To2HpAdd = 0;
    public const int A3To4HpAdd = 0;
    public const int A5PlusHpAdd = 0;
    public const int MutantHpAdd = 0;

    public static int GetHpAdd()
    {
        bool mutant = BlightBestiaryHpTemplate.IsCurrentNodeMutant();
        return BlightBestiaryHpTemplate.GetHpAdd(BlightModeManager.BlightAscensionLevel, mutant, A0HpAdd, A1To2HpAdd, A3To4HpAdd, A5PlusHpAdd, MutantHpAdd);
    }
}

[HarmonyPatch(typeof(Rocket), "get_MinInitialHp")]
public static class RocketMinHpPatch
{
    public static void Postfix(ref int __result)
    {
        if (!BlightModeManager.IsBlightModeActive)
        {
            return;
        }

        __result += RocketBlightHpNumbers.GetHpAdd();
    }
}

[HarmonyPatch(typeof(Rocket), "get_MaxInitialHp")]
public static class RocketMaxHpPatch
{
    public static void Postfix(ref int __result)
    {
        if (!BlightModeManager.IsBlightModeActive)
        {
            return;
        }

        __result += RocketBlightHpNumbers.GetHpAdd();
    }
}
