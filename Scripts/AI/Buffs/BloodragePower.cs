using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BlightMod.AI.Buffs;

public sealed class BloodragePower : PowerModel
{
    private const decimal HealRatio = 0.75m;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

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
        bool isPoweredAttack = command.DamageProps.HasFlag(ValueProp.Move) && !command.DamageProps.HasFlag(ValueProp.Unpowered);
        if (command.Attacker != Owner || command.TargetSide == Owner.Side || !isPoweredAttack)
        {
            return;
        }

#if STS2_BETA105
        decimal healAmount = command.Results
            .SelectMany(r => r)
            .Where(result => result.UnblockedDamage > 0)
            .Sum(result => result.UnblockedDamage * HealRatio);
#else
        decimal healAmount = command.Results
            .Where(result => result.UnblockedDamage > 0)
            .Sum(result => result.UnblockedDamage * HealRatio);
#endif

        if (healAmount <= 0)
        {
            return;
        }

        Flash();
        await CreatureCmd.Heal(Owner, healAmount);
    }
}