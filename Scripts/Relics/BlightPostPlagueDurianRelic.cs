using System;
using System.Threading.Tasks;
using BlightMod.Core;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Runs;

namespace BlightMod.Relics;

public sealed class BlightPostPlagueDurianRelic : RelicModel
{
    public override RelicRarity Rarity => RelicRarity.Event;

    public override string PackedIconPath => ModelDb.Power<NoxiousFumesPower>().IconPath;

    protected override string BigIconPath => ModelDb.Power<NoxiousFumesPower>().ResolvedBigIconPath;

    public override bool IsAllowed(IRunState runState)
    {
        return BlightModeManager.IsBlightModeActive && base.IsAllowed(runState);
    }

    public override async Task AfterObtained()
    {
        // decimal loseAmount = Math.Max(1m, Math.Ceiling(base.Owner.Creature.MaxHp * 0.30m));
        // await CreatureCmd.LoseMaxHp(new BlockingPlayerChoiceContext(), base.Owner.Creature, loseAmount, isFromCard: false);
    }
}