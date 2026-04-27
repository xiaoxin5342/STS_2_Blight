// blight\Scripts\AI\Bestiary\SlimedBerserkerBlightAI.cs
using System.Collections.Generic;
using System.Threading.Tasks;
using HarmonyLib;
using BlightMod.AI.Buffs;
using BlightMod.Cards;
using BlightMod.Core;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace BlightMod.AI.Bestiary;

public sealed class SlimedBerserkerBlightAI : IBlightMonsterAI
{
    private const int VomitIchorStatusCount = 10;
    private const int VomitIchorDrawPileCount = 5;
    private const int VomitIchorDiscardPileCount = 5;

    private const int BerserkDemonFormPerPlayer = 2;
    private const decimal BerserkStickyAmount = 1m;

    private const int FinalFlurryDamage = 1;
    private const int FinalFlurryHits = 10;
    private const int FinalFlurrySlimedCount = 1;

    public string TargetMonsterId => "SlimedBerserker";

    public void ApplyBlightStartBuffs(MonsterModel monster, int blightAscensionLevel)
    {
    }

    public MonsterMoveStateMachine GenerateBlightStateMachine(MonsterModel monster, int blightAscensionLevel)
    {
        if (monster is not SlimedBerserker slimedBerserker)
        {
            return GetOriginalStateMachine(monster);
        }

        if (!BlightAIContext.ShouldOverrideMonsterAi(monster) || !BlightAIContext.IsCurrentNodeMutant())
        {
            return GetOriginalStateMachine(monster);
        }

        var vomitIchorOne = new MoveState(
            "VOMIT_ICHOR_MOVE_1",
            targets => VomitIchorMove(slimedBerserker, targets, addStoneToDrawPile: false),
            new StatusIntent(VomitIchorStatusCount));

        var furiousPummeling = new MoveState(
            "FURIOUS_PUMMELING_MOVE",
            targets => InvokeOriginalMove(slimedBerserker, "FuriousPummelingMove", targets),
            new MultiAttackIntent(GetPummelingDamage(slimedBerserker), 4));

        var leechingHug = new MoveState(
            "LEECHING_HUG_MOVE",
            targets => InvokeOriginalMove(slimedBerserker, "LeechingHugMove", targets),
            new DebuffIntent(),
            new BuffIntent());

        var smother = new MoveState(
            "SMOTHER_MOVE",
            targets => InvokeOriginalMove(slimedBerserker, "SmotherMove", targets),
            new SingleAttackIntent(GetSmotherDamage(slimedBerserker)));

        var vomitIchorTwo = new MoveState(
            "VOMIT_ICHOR_MOVE_2",
            targets => VomitIchorMove(slimedBerserker, targets, addStoneToDrawPile: true),
            new StatusIntent(VomitIchorStatusCount + 1));

        var berserkBuff = new MoveState(
            "BERSERK_BUFF_MOVE",
            targets => BerserkBuffMove(slimedBerserker),
            new BuffIntent());

        var finalFlurry = new MoveState(
            "FINAL_FLURRY_MOVE",
            targets => FinalFlurryMove(slimedBerserker, targets),
            new MultiAttackIntent(FinalFlurryDamage, FinalFlurryHits),
            new StatusIntent(FinalFlurrySlimedCount));

        vomitIchorOne.FollowUpState = furiousPummeling;
        furiousPummeling.FollowUpState = leechingHug;
        leechingHug.FollowUpState = smother;
        smother.FollowUpState = vomitIchorTwo;
        vomitIchorTwo.FollowUpState = berserkBuff;
        berserkBuff.FollowUpState = finalFlurry;
        finalFlurry.FollowUpState = finalFlurry;

        return new MonsterMoveStateMachine(
            new List<MonsterState>
            {
                vomitIchorOne,
                furiousPummeling,
                leechingHug,
                smother,
                vomitIchorTwo,
                berserkBuff,
                finalFlurry
            },
            vomitIchorOne);
    }

    private static MonsterMoveStateMachine GetOriginalStateMachine(MonsterModel monster)
    {
        return (MonsterMoveStateMachine)AccessTools.Field(typeof(MonsterModel), "_moveStateMachine").GetValue(monster)!;
    }

    private static int GetPummelingDamage(SlimedBerserker slimedBerserker)
    {
        return (int)AccessTools.Property(typeof(SlimedBerserker), "PummelingDamage")!.GetValue(slimedBerserker)!;
    }

    private static int GetSmotherDamage(SlimedBerserker slimedBerserker)
    {
        return (int)AccessTools.Property(typeof(SlimedBerserker), "SmotherDamage")!.GetValue(slimedBerserker)!;
    }

    private static async Task VomitIchorMove(SlimedBerserker slimedBerserker, IReadOnlyList<Creature> targets, bool addStoneToDrawPile)
    {
        string slimeSfx = (string)AccessTools.Property(typeof(SlimedBerserker), "SlimeSfx")!.GetValue(slimedBerserker)!;
        SfxCmd.Play(slimeSfx);
        await CreatureCmd.TriggerAnim(slimedBerserker.Creature, "Vomit", 0.7f);
        await BlightMod.Compat.BetaCompat.AddToCombatAndPreviewCompat<Slimed>(targets, PileType.Draw, VomitIchorDrawPileCount, addedByPlayer: false);
        await BlightMod.Compat.BetaCompat.AddToCombatAndPreviewCompat<Slimed>(targets, PileType.Discard, VomitIchorDiscardPileCount, addedByPlayer: false);

        if (!addStoneToDrawPile)
        {
            return;
        }

        foreach (var player in slimedBerserker.CombatState.Players)
        {
            CardModel stone = slimedBerserker.CombatState.CreateCard<PhilosophersStoneSlimeBurst>(player);
            await BlightMod.Compat.BetaCompat.AddGeneratedCardToCombatCompat(stone, PileType.Draw, addedByPlayer: false, CardPilePosition.Random);
        }
    }

    private static async Task BerserkBuffMove(SlimedBerserker slimedBerserker)
    {
        decimal demonFormAmount = BerserkDemonFormPerPlayer * slimedBerserker.Creature.CombatState.Players.Count;
        await BlightMod.Compat.BetaCompat.ApplyPower<DemonFormPower>(slimedBerserker.Creature, demonFormAmount, slimedBerserker.Creature, null);
        await BlightMod.Compat.BetaCompat.ApplyPower<StickyPower>(slimedBerserker.Creature, BerserkStickyAmount, slimedBerserker.Creature, null);
    }

    private static async Task FinalFlurryMove(SlimedBerserker slimedBerserker, IReadOnlyList<Creature> targets)
    {
        string attackSfx = (string)AccessTools.Property(typeof(MonsterModel), "AttackSfx")!.GetValue(slimedBerserker)!;
        await DamageCmd.Attack(FinalFlurryDamage)
            .WithHitCount(FinalFlurryHits)
            .OnlyPlayAnimOnce()
            .FromMonster(slimedBerserker)
            .WithAttackerAnim("Attack", 0.2f)
            .WithAttackerFx(null, attackSfx)
            .Execute(null);

        await BlightMod.Compat.BetaCompat.AddToCombatAndPreviewCompat<Slimed>(targets, PileType.Discard, FinalFlurrySlimedCount, addedByPlayer: false);
    }

    private static Task InvokeOriginalMove(SlimedBerserker slimedBerserker, string methodName, IReadOnlyList<Creature> targets)
    {
        return (Task)AccessTools.Method(typeof(SlimedBerserker), methodName)!.Invoke(slimedBerserker, new object[] { targets })!;
    }
}
