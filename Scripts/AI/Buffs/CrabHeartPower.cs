using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace BlightMod.AI.Buffs;

public sealed class CrabHeartPower : PowerModel
{
    private const decimal HealPercent = 0.3m;

    public const string RageMoveId = "TWIN_RAGE_MOVE";

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => new[] { HoverTipFactory.FromPower<MegaCrit.Sts2.Core.Models.Powers.CrabRagePower>() };

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, bool wasRemovalPrevented, float deathAnimLength)
    {
        if (wasRemovalPrevented || Owner == null || Owner.IsDead || creature == Owner)
        {
            return;
        }

        if (Owner.Monster == null || Owner.CombatState == null)
        {
            return;
        }

        if (creature == Owner || creature.Side != Owner.Side)
        {
            return;
        }

        Flash();
        await CreatureCmd.Heal(Owner, Owner.MaxHp * HealPercent);

        if (!Owner.Monster.MoveStateMachine!.States.TryGetValue(RageMoveId, out MonsterState? rageState) || rageState is not MoveState moveState)
        {
            return;
        }

        Owner.Monster.SetMoveImmediate(moveState, forceTransition: true);
        await PowerCmd.Remove(this);
    }
}