using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.ValueProps;

namespace BlightMod.AI.Buffs;

public sealed class BlightExplosionPower : PowerModel
{
    private sealed class Data
    {
        public bool IsResolving;
    }

    private const int TriggerThreshold = 10;
    private const int MinDamage = 10;
    private const int MaxDamageInclusive = 30;

    public override PowerType Type => PowerType.Buff;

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
        return AfterPowerAmountChangedCore(power, amount, applier, cardSource);
    }

    private async Task AfterPowerAmountChangedCore(PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (power != this || amount <= 0m)
        {
            return;
        }

        Data data = GetInternalData<Data>();
        if (data.IsResolving)
        {
            return;
        }

        int triggerCount = Amount / TriggerThreshold;
        if (triggerCount <= 0)
        {
            return;
        }

        data.IsResolving = true;
        try
        {
            int remainingAmount = Amount - triggerCount * TriggerThreshold;
            SetAmount(remainingAmount);

            Rng rng = ResolveSeededRng();
            for (int i = 0; i < triggerCount; i++)
            {
                int damage = rng.NextInt(MinDamage, MaxDamageInclusive + 1);

                Flash();
                await CreatureCmd.Damage(new BlockingPlayerChoiceContext(), CombatState.HittableEnemies, damage, ValueProp.Unpowered, Owner, null);
            }

            if (Amount <= 0)
            {
                await PowerCmd.Remove(this);
            }
        }
        finally
        {
            data.IsResolving = false;
        }
    }

    private Rng ResolveSeededRng()
    {
        var runState = Owner.Player?.RunState;
        if (runState == null && CombatState.Players.Count > 0)
        {
            runState = CombatState.Players[0].RunState;
        }

        return runState?.Rng.Niche ?? Rng.Chaotic;
    }
}