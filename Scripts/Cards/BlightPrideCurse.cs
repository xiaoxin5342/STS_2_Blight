using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;

namespace BlightMod.Cards;

public sealed class BlightPrideCurse : CardModel
{
    public override int MaxUpgradeLevel => 0;

    public override IEnumerable<CardKeyword> CanonicalKeywords =>
        new CardKeyword[] { CardKeyword.Innate, CardKeyword.Exhaust };

    public override bool HasTurnEndInHandEffect => true;

    public override string PortraitPath => ModelDb.Card<Normality>().PortraitPath;

    public override string BetaPortraitPath => ModelDb.Card<Normality>().BetaPortraitPath;

    public BlightPrideCurse()
        : base(1, CardType.Curse, CardRarity.Curse, TargetType.None)
    {
    }

#if STS2_BETA105
    protected override async Task OnTurnEndInHand(PlayerChoiceContext choiceContext)
#else
    public override async Task OnTurnEndInHand(PlayerChoiceContext choiceContext)
#endif
    {
        CardModel copy = base.CombatState.CreateCard<BlightPrideCurse>(base.Owner);
        await BlightMod.Compat.BetaCompat.AddGeneratedCardToCombatCompat(copy, PileType.Draw, addedByPlayer: true, CardPilePosition.Top);
    }
}
