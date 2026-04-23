using System;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Rooms;

namespace BlightMod.Events.Models.Encounters;

public sealed class BlightBloomingMindEventEncounter : EncounterModel
{
    public enum BossSetting
    {
        None,
        Vantom,
        CeremonialBeast,
        TheKin,
    }

    private BossSetting _setting;

    public override RoomType RoomType => RoomType.Monster;

    public override bool ShouldGiveRewards => false;

    public BossSetting Setting
    {
        get => _setting;
        set
        {
            AssertMutable();
            _setting = value;
        }
    }

    public override IReadOnlyList<string> Slots => new[] { "slot1", "slot2", "leaderSlot" };

    public override IEnumerable<MonsterModel> AllPossibleMonsters => new MonsterModel[]
    {
        ModelDb.Monster<Vantom>(),
        ModelDb.Monster<CeremonialBeast>(),
        ModelDb.Monster<KinFollower>(),
        ModelDb.Monster<KinPriest>(),
    };

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters()
    {
        return Setting switch
        {
            BossSetting.Vantom => new[]
            {
                ((MonsterModel)ModelDb.Monster<Vantom>().ToMutable(), (string?)null),
            },
            BossSetting.CeremonialBeast => new[]
            {
                ((MonsterModel)ModelDb.Monster<CeremonialBeast>().ToMutable(), (string?)null),
            },
            BossSetting.TheKin => BuildTheKinSetup(),
            _ => throw new InvalidOperationException("Boss setting must be configured before combat."),
        };
    }

    public override Dictionary<string, string> SaveCustomState()
    {
        return new Dictionary<string, string>
        {
            ["Setting"] = Setting.ToString(),
        };
    }

    public override void LoadCustomState(Dictionary<string, string> state)
    {
        if (state.TryGetValue("Setting", out string? value) && Enum.TryParse(value, out BossSetting parsed))
        {
            Setting = parsed;
        }
    }

    private static IReadOnlyList<(MonsterModel, string?)> BuildTheKinSetup()
    {
        KinFollower left = (KinFollower)ModelDb.Monster<KinFollower>().ToMutable();
        left.StartsWithDance = true;

        return new (MonsterModel, string?)[]
        {
            ((MonsterModel)left, "slot1"),
            ((MonsterModel)ModelDb.Monster<KinFollower>().ToMutable(), "slot2"),
            ((MonsterModel)ModelDb.Monster<KinPriest>().ToMutable(), "leaderSlot"),
        };
    }
}