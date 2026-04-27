using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;

namespace BlightMod.AI.Buffs;

public sealed class StickyPower : PowerModel
{
    private const decimal StrengthLossPerSlimed = 1m;

    public override PowerType Type => PowerType.Buff;

    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
        new[]
        {
            HoverTipFactory.FromCard<Slimed>(),
            HoverTipFactory.FromPower<StrengthPower>(),
        };

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
    {
        if (cardPlay.Card is not Slimed)
        {
            return;
        }

        if (cardPlay.Card.Owner?.Creature == null || !cardPlay.Card.Owner.Creature.IsPlayer)
        {
            return;
        }

        Flash();
        await BlightMod.Compat.BetaCompat.ApplyPower<StrengthPower>(Owner, -StrengthLossPerSlimed, Owner, null);
    }
}
