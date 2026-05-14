using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BlightMod.AI.Buffs;

public sealed class HardPower : PowerModel
{
    private const string CurrentBlockKey = "CurrentBlock";
    private const string ResetBlockKey = "ResetBlock";

    private sealed class Data
    {
        public int CurrentBlockGain;
    }

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Counter;

    public override int DisplayAmount => GetDisplayBlockGain();

    protected override IEnumerable<DynamicVar> CanonicalVars =>
        new[] { new DynamicVar(CurrentBlockKey, 1m), new DynamicVar(ResetBlockKey, 1m) };

    protected override object InitInternalData()
    {
        return new Data();
    }

    #if STS2_BETA105
    public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
    #else
    public override Task AfterPowerAmountChanged(PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
    #endif
    {
        if (power != this)
        {
            return Task.CompletedTask;
        }

        Data data = GetInternalData<Data>();
        if (data.CurrentBlockGain <= 0)
        {
            data.CurrentBlockGain = System.Math.Max(1, Amount);
        }

        UpdateDescriptionVars(data);
        InvokeDisplayAmountChanged();

        return Task.CompletedTask;
    }

    #if STS2_BETA105
    public override Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    #else
    public override Task AfterAttack(AttackCommand command)
    #endif
    {
        return AfterAttackCore(command);
    }

    private async Task AfterAttackCore(AttackCommand command)
    {
        if (!command.DamageProps.HasFlag(ValueProp.Move) || command.DamageProps.HasFlag(ValueProp.Unpowered))
        {
            return;
        }

#if STS2_BETA105
        int hitCountOnOwner = command.Results.SelectMany(r => r).Count(result => result.Receiver == Owner && result.TotalDamage > 0);
#else
        int hitCountOnOwner = command.Results.Count(result => result.Receiver == Owner && result.TotalDamage > 0);
#endif
        if (hitCountOnOwner <= 0)
        {
            return;
        }

        Data data = GetInternalData<Data>();
        if (data.CurrentBlockGain <= 0)
        {
            data.CurrentBlockGain = System.Math.Max(1, Amount);
            InvokeDisplayAmountChanged();
        }

        decimal totalBlockGain = 0m;
        for (int i = 0; i < hitCountOnOwner; i++)
        {
            totalBlockGain += data.CurrentBlockGain;
            data.CurrentBlockGain++;
        }

        UpdateDescriptionVars(data);
        InvokeDisplayAmountChanged();

        Flash();
        await CreatureCmd.GainBlock(Owner, totalBlockGain, ValueProp.Unpowered, null);
    }

    #if STS2_BETA105
    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, ICombatState combatState)
    #else
    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, CombatState combatState)
    #endif
    {
        if (side == Owner.Side)
        {
            Data data = GetInternalData<Data>();
            data.CurrentBlockGain = System.Math.Max(1, Amount);
            UpdateDescriptionVars(data);
            InvokeDisplayAmountChanged();
        }

        return Task.CompletedTask;
    }

    private int GetDisplayBlockGain()
    {
        Data data = GetInternalData<Data>();
        return data.CurrentBlockGain > 0 ? data.CurrentBlockGain : System.Math.Max(1, Amount);
    }

    private void UpdateDescriptionVars(Data data)
    {
        DynamicVars[CurrentBlockKey].BaseValue = data.CurrentBlockGain > 0 ? data.CurrentBlockGain : System.Math.Max(1, Amount);
        DynamicVars[ResetBlockKey].BaseValue = System.Math.Max(1, Amount);
    }
}