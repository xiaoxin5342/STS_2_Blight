using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;

namespace BlightMod.AI.Buffs;

public sealed class KaiserCrabTwinEnragePower : PowerModel
{
    private const decimal HealPercent = 0.3m;
    private const decimal BloodrageAmount = 1m;
    private const decimal FrailAmount = 99m;
    private const decimal HardenedShellAmount = 60m;

    public const string CrusherMonsterId = "Crusher";
    public const string RocketMonsterId = "Rocket";
    public const string RageMoveId = "TWIN_RAGE_MOVE";

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    protected override bool IsVisibleInternal => false;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => Enumerable.Empty<IHoverTip>();

    public override LocString Title => new("powers", "KAISER_CRAB_TWIN_ENRAGE_POWER.title");

    public override LocString Description => new("powers", "KAISER_CRAB_TWIN_ENRAGE_POWER.description");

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

        string ownerId = Owner.Monster.Id.Entry;
        string partnerId = ownerId == CrusherMonsterId ? RocketMonsterId : ownerId == RocketMonsterId ? CrusherMonsterId : string.Empty;
        if (string.IsNullOrEmpty(partnerId) || creature.Monster?.Id.Entry != partnerId)
        {
            return;
        }

        Flash();
        await CreatureCmd.Heal(Owner, Owner.MaxHp * HealPercent);

        IReadOnlyList<Creature> targets = Owner.CombatState.GetOpponentsOf(Owner);
        await BlightMod.Compat.BetaCompat.ApplyPower<BloodragePower>(targets, BloodrageAmount, Owner, null);
        await BlightMod.Compat.BetaCompat.ApplyPower<FrailPower>(targets, FrailAmount, Owner, null);
        await BlightMod.Compat.BetaCompat.ApplyPower<HardenedShellPower>(Owner, HardenedShellAmount, Owner, null);

        if (!Owner.Monster.MoveStateMachine!.States.TryGetValue(RageMoveId, out MonsterState? rageState) || rageState is not MoveState moveState)
        {
            return;
        }

        Owner.Monster.SetMoveImmediate(moveState, forceTransition: true);
        await PowerCmd.Remove(this);
    }
}
