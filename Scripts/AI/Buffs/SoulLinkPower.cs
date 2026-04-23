using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.ValueProps;

namespace BlightMod.AI.Buffs;

public sealed class SoulLinkPower : PowerModel
{
    private sealed class Data
    {
        public decimal PendingOriginalDamage;
    }

    private static readonly AsyncLocal<int> TransferDepth = new();

    private const decimal OwnerDamageMultiplier = 0.5m;
    private const decimal SharedDamageMultiplier = 0.2m;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    protected override object InitInternalData()
    {
        return new Data();
    }

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || amount <= 0 || TransferDepth.Value > 0)
        {
            return 1m;
        }

        return OwnerDamageMultiplier;
    }

    public override Task BeforeDamageReceived(PlayerChoiceContext choiceContext, Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner)
        {
            return Task.CompletedTask;
        }

        Data data = GetInternalData<Data>();
        data.PendingOriginalDamage = TransferDepth.Value > 0 || amount <= 0
            ? 0m
            : amount / OwnerDamageMultiplier;

        return Task.CompletedTask;
    }

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner)
        {
            return;
        }

        Data data = GetInternalData<Data>();
        decimal originalDamage = data.PendingOriginalDamage;
        data.PendingOriginalDamage = 0m;

        if (TransferDepth.Value > 0 || originalDamage <= 0 || result.TotalDamage <= 0 || CombatState == null)
        {
            return;
        }

        List<Creature> linkedCreatures = CombatState.Creatures
            .Where(creature => creature != Owner && creature.IsAlive && creature.GetPower<SoulLinkPower>() != null)
            .ToList();

        if (linkedCreatures.Count == 0)
        {
            return;
        }

        decimal sharedDamage = originalDamage * SharedDamageMultiplier;
        if (sharedDamage <= 0)
        {
            return;
        }

        Flash();
        TransferDepth.Value++;
        try
        {
            foreach (Creature linkedCreature in linkedCreatures)
            {
                await CreatureCmd.Damage(choiceContext, linkedCreature, sharedDamage, ValueProp.Unpowered, dealer, null);
            }
        }
        finally
        {
            TransferDepth.Value--;
        }
    }
}