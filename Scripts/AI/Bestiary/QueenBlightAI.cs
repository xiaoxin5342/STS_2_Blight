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

public sealed class QueenBlightAI : IBlightMonsterAI
{
    private const decimal StartPlatingAmount = 10m;
    private const decimal EnrageNemesisAmount = 1m;
    private const decimal EnrageFlawAmount = 10m;

    public string TargetMonsterId => "Queen";

    public void ApplyBlightStartBuffs(MonsterModel monster, int blightAscensionLevel)
    {
        if (monster is not Queen queen)
        {
            return;
        }

        if (!BlightAIContext.ShouldOverrideMonsterAi(monster))
        {
            return;
        }

        if (queen.Creature == null || !queen.Creature.IsAlive)
        {
            return;
        }

        _ = BlightMod.Compat.BetaCompat.ApplyPower<PlatingPower>(queen.Creature, StartPlatingAmount, queen.Creature, null);
    }

    public MonsterMoveStateMachine GenerateBlightStateMachine(MonsterModel monster, int blightAscensionLevel)
    {
        if (monster is not Queen queen)
        {
            return (MonsterMoveStateMachine)AccessTools.Field(typeof(MonsterModel), "_moveStateMachine").GetValue(monster)!;
        }

        if (!BlightAIContext.ShouldOverrideMonsterAi(monster))
        {
            return (MonsterMoveStateMachine)AccessTools.Field(typeof(MonsterModel), "_moveStateMachine").GetValue(monster)!;
        }

        if (blightAscensionLevel < 5)
        {
            return (MonsterMoveStateMachine)AccessTools.Field(typeof(MonsterModel), "_moveStateMachine").GetValue(monster)!;
        }

        return ReplaceEnrageMove(queen);
    }

    private sealed class QueenEnrageState
    {
        public bool ExtraBuffApplied;
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Queen, QueenEnrageState> EnrageStates = new();

    private static MonsterMoveStateMachine ReplaceEnrageMove(Queen queen)
    {
        int offWithYourHeadDamage = (int)AccessTools.Property(typeof(Queen), "OffWithYourHeadDamage")!.GetValue(queen)!;
        int executionDamage = (int)AccessTools.Property(typeof(Queen), "ExecutionDamage")!.GetValue(queen)!;
        bool hasAmalgamDied = (bool)AccessTools.Property(typeof(Queen), "HasAmalgamDied")!.GetValue(queen)!;

        var puppetStringsMove = new MoveState("PUPPET_STRINGS_MOVE", targets => InvokeOriginalMove(queen, "PuppetStringsMove", targets), new CardDebuffIntent());
        var youreMineMove = new MoveState("YOUR_MINE_MOVE", targets => InvokeOriginalMove(queen, "YoureMineMove", targets), new DebuffIntent());
        var youreMineNowBranch = new ConditionalBranchState("YOURE_MINE_NOW_BRANCH");
        var burnBrightForMeMove = new MoveState("BURN_BRIGHT_FOR_ME_MOVE", targets => InvokeOriginalMove(queen, "BurnBrightForMeMove", targets), new BuffIntent(), new DefendIntent());
        var burnBrightForMeBranch = new ConditionalBranchState("BURN_BRIGHT_FOR_ME_BRANCH");
        var offWithYourHeadMove = new MoveState("OFF_WITH_YOUR_HEAD_MOVE", targets => InvokeOriginalMove(queen, "OffWithYourHeadMove", targets), new MultiAttackIntent(offWithYourHeadDamage, 5));
        var executionMove = new MoveState("EXECUTION_MOVE", targets => InvokeOriginalMove(queen, "ExecutionMove", targets), new SingleAttackIntent(executionDamage));
        var enrageMove = new MoveState("ENRAGE_MOVE", targets => EnrageMove(queen, targets), new BuffIntent(), new DebuffIntent());

        puppetStringsMove.FollowUpState = youreMineMove;
        youreMineMove.FollowUpState = youreMineNowBranch;
        youreMineNowBranch.AddState(burnBrightForMeMove, () => !(bool)AccessTools.Property(typeof(Queen), "HasAmalgamDied")!.GetValue(queen)!);
        youreMineNowBranch.AddState(offWithYourHeadMove, () => (bool)AccessTools.Property(typeof(Queen), "HasAmalgamDied")!.GetValue(queen)!);
        burnBrightForMeMove.FollowUpState = burnBrightForMeBranch;
        burnBrightForMeBranch.AddState(burnBrightForMeMove, () => !(bool)AccessTools.Property(typeof(Queen), "HasAmalgamDied")!.GetValue(queen)!);
        burnBrightForMeBranch.AddState(offWithYourHeadMove, () => (bool)AccessTools.Property(typeof(Queen), "HasAmalgamDied")!.GetValue(queen)!);
        offWithYourHeadMove.FollowUpState = executionMove;
        executionMove.FollowUpState = enrageMove;
        enrageMove.FollowUpState = offWithYourHeadMove;

        AccessTools.Property(typeof(Queen), "BurnBrightForMeState")!.SetValue(queen, burnBrightForMeMove);
        AccessTools.Property(typeof(Queen), "EnragedState")!.SetValue(queen, enrageMove);

        var states = new System.Collections.Generic.List<MonsterState>
        {
            puppetStringsMove,
            youreMineMove,
            burnBrightForMeMove,
            burnBrightForMeBranch,
            youreMineNowBranch,
            offWithYourHeadMove,
            executionMove,
            enrageMove
        };

        MonsterState initialState = hasAmalgamDied ? offWithYourHeadMove : puppetStringsMove;
        return new MonsterMoveStateMachine(states, initialState);
    }

    private static async System.Threading.Tasks.Task EnrageMove(Queen queen, System.Collections.Generic.IReadOnlyList<Creature> targets)
    {
        await InvokeOriginalMove(queen, "EnrageMove", targets);

        QueenEnrageState state = EnrageStates.GetOrCreateValue(queen);
        if (state.ExtraBuffApplied)
        {
            return;
        }

        state.ExtraBuffApplied = true;
        int alivePlayerCount = queen.Creature.CombatState?.PlayerCreatures.Count(player => player.IsAlive) ?? 0;
        decimal flawAmount = EnrageFlawAmount * System.Math.Max(1, alivePlayerCount);
        await BlightMod.Compat.BetaCompat.ApplyPower<SoulLinkPower>(queen.Creature, EnrageNemesisAmount, queen.Creature, null);
        await BlightMod.Compat.BetaCompat.ApplyPower<FlawPower>(queen.Creature, flawAmount, queen.Creature, null);
    }

    private static System.Threading.Tasks.Task InvokeOriginalMove(Queen queen, string methodName, System.Collections.Generic.IReadOnlyList<Creature> targets)
    {
        return (System.Threading.Tasks.Task)AccessTools.Method(typeof(Queen), methodName)!.Invoke(queen, new object[] { targets })!;
    }
}

internal static class QueenBlightHpNumbers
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

[HarmonyPatch(typeof(Queen), "get_MinInitialHp")]
public static class QueenMinHpPatch
{
    public static void Postfix(ref int __result)
    {
        if (!BlightModeManager.IsBlightModeActive)
        {
            return;
        }

        __result += QueenBlightHpNumbers.GetHpAdd();
    }
}

[HarmonyPatch(typeof(Queen), "get_MaxInitialHp")]
public static class QueenMaxHpPatch
{
    public static void Postfix(ref int __result)
    {
        if (!BlightModeManager.IsBlightModeActive)
        {
            return;
        }

        __result += QueenBlightHpNumbers.GetHpAdd();
    }
}
