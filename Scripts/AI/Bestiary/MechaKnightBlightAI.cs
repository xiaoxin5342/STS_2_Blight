using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using HarmonyLib;
using BlightMod.Core;
using BlightMod.Cards;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.MonsterMoves;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace BlightMod.AI.Bestiary;

public sealed class MechaKnightBlightAI : IBlightMonsterAI
{
    private const int FlamethrowerHandCardCount = 5;
    private const int FlamethrowerExtraDrawCardCount = 1;
    private const int FlamethrowerExtraDiscardCardCount = 1;
    private const int FlamethrowerIntentCount = FlamethrowerHandCardCount + FlamethrowerExtraDrawCardCount + FlamethrowerExtraDiscardCardCount;

    public string TargetMonsterId => "MechaKnight";

    public void ApplyBlightStartBuffs(MonsterModel monster, int blightAscensionLevel)
    {
        if (monster is not MechaKnight mechaKnight)
        {
            Log.Info($"[Blight][MechaKnightDebug] ApplyStartBuffs skipped: monster type={monster?.GetType().Name}");
            return;
        }

        bool shouldOverride = BlightAIContext.ShouldOverrideMonsterAi(monster);
        bool isMutant = BlightAIContext.IsCurrentNodeMutant();
        Log.Info($"[Blight][MechaKnightDebug] ApplyStartBuffs enter: shouldOverride={shouldOverride}, isMutant={isMutant}, players={mechaKnight.CombatState?.Players.Count ?? -1}, combatStateNull={mechaKnight.CombatState == null}");

        if (!shouldOverride || !isMutant)
        {
            Log.Info("[Blight][MechaKnightDebug] ApplyStartBuffs aborted by gating condition.");
            return;
        }

        TaskHelper.RunSafely(AddStartingFireExtinguishersWhenCombatBeginsAsync(mechaKnight));
    }

    public MonsterMoveStateMachine GenerateBlightStateMachine(MonsterModel monster, int blightAscensionLevel)
    {
        if (monster is not MechaKnight mechaKnight)
        {
            return (MonsterMoveStateMachine)AccessTools.Field(typeof(MonsterModel), "_moveStateMachine").GetValue(monster)!;
        }

        if (!BlightAIContext.ShouldOverrideMonsterAi(monster) || !BlightAIContext.IsCurrentNodeMutant())
        {
            return (MonsterMoveStateMachine)AccessTools.Field(typeof(MonsterModel), "_moveStateMachine").GetValue(monster)!;
        }

        int chargeDamage = (int)AccessTools.Property(typeof(MechaKnight), "ChargeDamage")!.GetValue(null)!;
        int heavyCleaveDamage = (int)AccessTools.Property(typeof(MechaKnight), "HeavyCleaveDamage")!.GetValue(null)!;

        var chargeMove = new MoveState(
            "CHARGE_MOVE",
            targets => InvokeOriginalMove(mechaKnight, "ChargeMove", targets),
            new SingleAttackIntent(chargeDamage));
        var heavyCleaveMove = new MoveState(
            "HEAVY_CLEAVE_MOVE",
            targets => InvokeOriginalMove(mechaKnight, "HeavyCleaveMove", targets),
            new SingleAttackIntent(heavyCleaveDamage));
        var flamethrowerMove = new MoveState(
            "FLAMETHROWER_MOVE",
            targets => FlamethrowerMove(mechaKnight, targets),
            new StatusIntent(FlamethrowerIntentCount));
        var windupMove = new MoveState(
            "WINDUP_MOVE",
            targets => InvokeOriginalMove(mechaKnight, "WindupMove", targets),
            new DefendIntent(),
            new BuffIntent());

        chargeMove.FollowUpState = heavyCleaveMove;
        heavyCleaveMove.FollowUpState = windupMove;
        windupMove.FollowUpState = flamethrowerMove;
        flamethrowerMove.FollowUpState = heavyCleaveMove;

        return new MonsterMoveStateMachine(new List<MonsterState> { chargeMove, heavyCleaveMove, windupMove, flamethrowerMove }, chargeMove);
    }

    private static async Task FlamethrowerMove(MechaKnight mechaKnight, IReadOnlyList<Creature> targets)
    {
        string flameSfx = "event:/sfx/enemy/enemy_attacks/mechaknight/mechaknight_flamethrower";
        SfxCmd.Play(flameSfx);
        await CreatureCmd.TriggerAnim(mechaKnight.Creature, "flamethrower", 1.5f);

        foreach (Creature target in targets)
        {
            for (int index = 0; index < FlamethrowerHandCardCount; index++)
            {
                CardModel burn = mechaKnight.CombatState.CreateCard<Burn>(target.Player!);
                CardCmd.Upgrade(burn);
                await BlightMod.Compat.BetaCompat.AddGeneratedCardToCombatCompat(burn, PileType.Hand, addedByPlayer: false);
            }

            CardModel drawBurn = mechaKnight.CombatState.CreateCard<Burn>(target.Player!);
            CardCmd.Upgrade(drawBurn);
            await BlightMod.Compat.BetaCompat.AddGeneratedCardToCombatCompat(drawBurn, PileType.Draw, addedByPlayer: false, CardPilePosition.Random);

            CardModel discardBurn = mechaKnight.CombatState.CreateCard<Burn>(target.Player!);
            CardCmd.Upgrade(discardBurn);
            await BlightMod.Compat.BetaCompat.AddGeneratedCardToCombatCompat(discardBurn, PileType.Discard, addedByPlayer: false, CardPilePosition.Random);
        }
    }

    private static Task InvokeOriginalMove(MechaKnight mechaKnight, string methodName, IReadOnlyList<Creature> targets)
    {
        return (Task)AccessTools.Method(typeof(MechaKnight), methodName)!.Invoke(mechaKnight, new object[] { targets })!;
    }

    private static async Task AddStartingFireExtinguishersWhenCombatBeginsAsync(MechaKnight mechaKnight)
    {
        try
        {
            const int maxChecks = 120;
            int checks = 0;

            while ((CombatManager.Instance == null || !CombatManager.Instance.IsInProgress) && checks < maxChecks)
            {
                checks++;
                await Cmd.Wait(0.05f);
            }

            bool combatReady = CombatManager.Instance != null && CombatManager.Instance.IsInProgress;
            Log.Info($"[Blight][MechaKnightDebug] DelayedAdd start: combatReady={combatReady}, checks={checks}, players={mechaKnight.CombatState?.Players.Count ?? -1}");

            if (!combatReady || mechaKnight.CombatState == null)
            {
                Log.Info("[Blight][MechaKnightDebug] DelayedAdd aborted: combat not ready or combat state missing.");
                return;
            }

            foreach (var player in mechaKnight.CombatState.Players)
            {
                CardModel fireExtinguisher = mechaKnight.CombatState.CreateCard<FireExtinguisher>(player);
                int discardBefore = PileType.Discard.GetPile(player).Cards.Count;
                Log.Info($"[Blight][MechaKnightDebug] BeforeAdd playerHash={RuntimeHelpers.GetHashCode(player)} discardBefore={discardBefore} card={fireExtinguisher.Id.Entry} pileNull={fireExtinguisher.Pile == null}");

                CardPileAddResult result = await BlightMod.Compat.BetaCompat.AddGeneratedCardToCombatCompat(fireExtinguisher, PileType.Discard, addedByPlayer: false, CardPilePosition.Random);
                if (result.success)
                {
                    fireExtinguisher.Pile?.InvokeCardAddFinished();
                }

                int discardAfter = PileType.Discard.GetPile(player).Cards.Count;
                string oldPile = result.oldPile?.Type.ToString() ?? "null";
                string newPile = fireExtinguisher.Pile?.Type.ToString() ?? "null";
                Log.Info($"[Blight][MechaKnightDebug] AfterAdd playerHash={RuntimeHelpers.GetHashCode(player)} success={result.success} oldPile={oldPile} newPile={newPile} discardAfter={discardAfter}");
            }
        }
        catch (System.Exception ex)
        {
            Log.Error($"[Blight][MechaKnightDebug] Delayed add fire extinguisher failed: {ex}");
        }
    }
}

internal static class MechaKnightBlightHpNumbers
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

[HarmonyPatch(typeof(MechaKnight), "get_MinInitialHp")]
public static class MechaKnightMinHpPatch
{
    public static void Postfix(ref int __result)
    {
        if (!BlightModeManager.IsBlightModeActive)
        {
            return;
        }

        __result += MechaKnightBlightHpNumbers.GetHpAdd();
    }
}

[HarmonyPatch(typeof(MechaKnight), "get_MaxInitialHp")]
public static class MechaKnightMaxHpPatch
{
    public static void Postfix(ref int __result)
    {
        if (!BlightModeManager.IsBlightModeActive)
        {
            return;
        }

        __result += MechaKnightBlightHpNumbers.GetHpAdd();
    }
}
