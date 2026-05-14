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
        SoulFysh,
        WaterfallGiant,
        LagavulinMatriarch,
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

    public override IReadOnlyList<string> Slots => new[] { "slot1" };

    public override IEnumerable<MonsterModel> AllPossibleMonsters => new MonsterModel[]
    {
        ModelDb.Monster<Vantom>(),
        ModelDb.Monster<CeremonialBeast>(),
        ModelDb.Monster<SoulFysh>(),
        ModelDb.Monster<WaterfallGiant>(),
        ModelDb.Monster<LagavulinMatriarch>(),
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
            BossSetting.SoulFysh => new[]
            {
                ((MonsterModel)ModelDb.Monster<SoulFysh>().ToMutable(), (string?)null),
            },
            BossSetting.WaterfallGiant => new[]
            {
                ((MonsterModel)ModelDb.Monster<WaterfallGiant>().ToMutable(), (string?)null),
            },
            BossSetting.LagavulinMatriarch => new[]
            {
                ((MonsterModel)ModelDb.Monster<LagavulinMatriarch>().ToMutable(), (string?)null),
            },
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

}