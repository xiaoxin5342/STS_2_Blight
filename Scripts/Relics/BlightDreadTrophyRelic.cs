using System.Threading.Tasks;
using BlightMod.Cards;
using BlightMod.Core;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Runs;

namespace BlightMod.Relics;

public sealed class BlightDreadTrophyRelic : RelicModel
{
    public override RelicRarity Rarity => RelicRarity.Event;

    public override string PackedIconPath => ModelDb.Power<BeaconOfHopePower>().IconPath;

    protected override string BigIconPath => ModelDb.Power<BeaconOfHopePower>().ResolvedBigIconPath;

    public override bool IsAllowed(IRunState runState)
    {
        return BlightModeManager.IsBlightModeActive && base.IsAllowed(runState);
    }

    public override async Task AfterObtained()
    {
        await CardPileCmd.AddCurseToDeck<BlightPrideCurse>(base.Owner);
    }
}