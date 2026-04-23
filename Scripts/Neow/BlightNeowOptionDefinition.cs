using NeowEvent = MegaCrit.Sts2.Core.Models.Events.Neow;

namespace BlightMod.Neow;

internal sealed class BlightNeowOptionDefinition
{
    public required string Id { get; init; }

    public required int Weight { get; init; }

    public int MinBlightAscension { get; init; }

    public int MaxBlightAscension { get; init; } = int.MaxValue;

    public bool AllowMultiplayer { get; init; } = true;

    public Func<NeowEvent, bool>? IsAvailable { get; init; }

    public required Func<NeowEvent, BlightNeowResolvedOption> Resolve { get; init; }
}

internal sealed class BlightNeowResolvedOption
{
    public required Func<Task> ExecuteAsync { get; init; }

    public IEnumerable<MegaCrit.Sts2.Core.HoverTips.IHoverTip> HoverTips { get; init; } = Array.Empty<MegaCrit.Sts2.Core.HoverTips.IHoverTip>();

    public MegaCrit.Sts2.Core.Models.RelicModel? PreviewRelic { get; init; }
}