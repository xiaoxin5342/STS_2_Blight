using HarmonyLib;
using BlightMod.AI.Buffs;
using BlightMod.Core;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace BlightMod.AI.Bestiary;

public sealed class SpectralKnightBlightAI : IBlightMonsterAI
{
    private const decimal MutantStartSlippery = 2m;
    private const decimal MutantStartSoulLink = 1m;

    public string TargetMonsterId => "SpectralKnight";

    public void ApplyBlightStartBuffs(MonsterModel monster, int blightAscensionLevel)
    {
        if (monster is not SpectralKnight spectralKnight || !BlightAIContext.ShouldOverrideMonsterAi(monster))
        {
            return;
        }

        if (!BlightAIContext.IsCurrentNodeMutant())
        {
            return;
        }

        _ = BlightMod.Compat.BetaCompat.ApplyPower<SlipperyPower>(spectralKnight.Creature, MutantStartSlippery, spectralKnight.Creature, null);
        _ = BlightMod.Compat.BetaCompat.ApplyPower<SoulLinkPower>(spectralKnight.Creature, MutantStartSoulLink, spectralKnight.Creature, null);
    }

    public MonsterMoveStateMachine GenerateBlightStateMachine(MonsterModel monster, int blightAscensionLevel)
    {
        return (MonsterMoveStateMachine)AccessTools.Field(typeof(MonsterModel), "_moveStateMachine").GetValue(monster)!;
    }
}

internal static class SpectralKnightBlightHpNumbers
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

[HarmonyPatch(typeof(SpectralKnight), "get_MinInitialHp")]
public static class SpectralKnightMinHpPatch
{
    public static void Postfix(ref int __result)
    {
        if (!BlightModeManager.IsBlightModeActive)
        {
            return;
        }

        __result += SpectralKnightBlightHpNumbers.GetHpAdd();
    }
}

[HarmonyPatch(typeof(SpectralKnight), "get_MaxInitialHp")]
public static class SpectralKnightMaxHpPatch
{
    public static void Postfix(ref int __result)
    {
        if (!BlightModeManager.IsBlightModeActive)
        {
            return;
        }

        __result += SpectralKnightBlightHpNumbers.GetHpAdd();
    }
}
