using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BlightMod.AI.Buffs;

public sealed class FlawPower : PowerModel
{
    private sealed class Data
    {
        public bool IsInternalUpdate;
        public bool IsResolvingPenalty;
        public int MaxHits;
    }

    private const decimal HpLossPercent = 0.05m;

    public override PowerType Type => PowerType.Debuff;

    public override PowerStackType StackType => PowerStackType.Counter;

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
        if (!data.IsInternalUpdate)
        {
            data.MaxHits = System.Math.Max(1, Amount);
        }

        return Task.CompletedTask;
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || !props.HasFlag(ValueProp.Move) || props.HasFlag(ValueProp.Unpowered) || result.TotalDamage <= 0)
        {
            return;
        }

        Data data = GetInternalData<Data>();
        if (data.IsResolvingPenalty)
        {
            return;
        }

        int maxHits = System.Math.Max(1, data.MaxHits == 0 ? Amount : data.MaxHits);
        int nextHits = System.Math.Max(0, Amount - 1);

        await SetDisplayedHits(nextHits);
        if (nextHits > 0)
        {
            return;
        }

        Flash();
        decimal hpLoss = System.Math.Max(1m, System.Math.Ceiling(Owner.MaxHp * HpLossPercent));
        data.IsResolvingPenalty = true;
        try
        {
            Owner.LoseHpInternal(hpLoss, ValueProp.Unblockable | ValueProp.Unpowered);
            await SetDisplayedHits(maxHits);
        }
        finally
        {
            data.IsResolvingPenalty = false;
        }
    }

    public override async Task AfterTurnEnd(PlayerChoiceContext choiceContext, CombatSide side)
    {
        if (side != Owner.Side)
        {
            return;
        }

        Data data = GetInternalData<Data>();
        int maxHits = System.Math.Max(1, data.MaxHits == 0 ? Amount : data.MaxHits);
        if (Amount != maxHits)
        {
            await SetDisplayedHits(maxHits);
        }
    }

    private Task SetDisplayedHits(int hits)
    {
        Data data = GetInternalData<Data>();
        data.IsInternalUpdate = true;
        try
        {
            SetAmount(hits);
            return Task.CompletedTask;
        }
        finally
        {
            data.IsInternalUpdate = false;
        }
    }
}