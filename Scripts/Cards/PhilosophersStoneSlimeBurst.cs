// blight\Scripts\Cards\PhilosophersStoneSlimeBurst.cs
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;

namespace BlightMod.Cards;

public sealed class PhilosophersStoneSlimeBurst : CardModel
{
    public override IEnumerable<CardKeyword> CanonicalKeywords =>
        new[] { CardKeyword.Retain };

    public override bool CanBeGeneratedByModifiers => false;

    public override string PortraitPath => ModelDb.Card<Slimed>().PortraitPath;

    public override string BetaPortraitPath => ModelDb.Card<Slimed>().BetaPortraitPath;

    public PhilosophersStoneSlimeBurst()
        : base(1, CardType.Skill, CardRarity.Rare, TargetType.None)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        List<CardModel> slimedInHand = PileType.Hand.GetPile(base.Owner)
            .Cards
            .Where(card => card is Slimed)
            .ToList();

        foreach (CardModel slimed in slimedInHand)
        {
            await CardCmd.AutoPlay(choiceContext, slimed, null);
        }
    }
}