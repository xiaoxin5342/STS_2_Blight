using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.ValueProps;

namespace BlightMod.Cards;

public sealed class FireExtinguisher : CardModel
{
    private const decimal BlockPerBurn = 7m;

    public override IEnumerable<CardKeyword> CanonicalKeywords =>
        new[] { CardKeyword.Retain };

    public override bool CanBeGeneratedByModifiers => false;

    public override string PortraitPath => ModelDb.Card<Burn>().PortraitPath;

    public override string BetaPortraitPath => ModelDb.Card<Burn>().BetaPortraitPath;

    public FireExtinguisher()
        : base(1, CardType.Skill, CardRarity.Rare, TargetType.None)
    {
    }

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        List<CardModel> burnsInHand = PileType.Hand.GetPile(base.Owner)
            .Cards
            .Where(card => card is Burn)
            .ToList();

        foreach (CardModel burn in burnsInHand)
        {
            await CardCmd.Exhaust(choiceContext, burn);
        }

        if (burnsInHand.Count > 0)
        {
            await CreatureCmd.GainBlock(base.Owner.Creature, burnsInHand.Count * BlockPerBurn, ValueProp.Move, cardPlay);
        }
    }
}