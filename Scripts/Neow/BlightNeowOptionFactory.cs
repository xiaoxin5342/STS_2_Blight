using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Logging;
using NeowEvent = MegaCrit.Sts2.Core.Models.Events.Neow;

namespace BlightMod.Neow;

internal static class BlightNeowOptionFactory
{
    private const int TargetOptionCount = 3;

    public static IReadOnlyList<EventOption> CreateOptions(NeowEvent neow)
    {
        List<BlightNeowOptionDefinition> candidates = BlightNeowOptionRegistry.GetAvailable(neow).ToList();
        if (candidates.Count == 0)
        {
            Log.Warn("[Blight][Neow] No custom options available. Returning fallback error option.");
            return new List<EventOption> { CreateErrorOption(neow) };
        }

        List<BlightNeowOptionDefinition> selected = PickDefinitions(neow, candidates, Math.Min(TargetOptionCount, candidates.Count));
        List<EventOption> results = new(selected.Count);
        foreach (BlightNeowOptionDefinition definition in selected)
        {
            BlightNeowResolvedOption resolved = definition.Resolve(neow);
            EventOption option = new(
                neow,
                resolved.ExecuteAsync,
                BlightNeowLocalization.GetOptionTitle(definition.Id),
                BlightNeowLocalization.GetOptionDescription(definition.Id),
                definition.Id,
                resolved.HoverTips);

            if (resolved.PreviewRelic != null)
            {
                option.WithRelic(resolved.PreviewRelic);
            }

            results.Add(option);
        }

        return results;
    }

    private static List<BlightNeowOptionDefinition> PickDefinitions(NeowEvent neow, List<BlightNeowOptionDefinition> candidates, int count)
    {
        List<BlightNeowOptionDefinition> pool = new(candidates);
        List<BlightNeowOptionDefinition> selected = new(count);

        while (selected.Count < count && pool.Count > 0)
        {
            int totalWeight = pool.Sum(definition => Math.Max(1, definition.Weight));
            int roll = neow.Rng.NextInt(totalWeight);
            int running = 0;

            for (int index = 0; index < pool.Count; index++)
            {
                BlightNeowOptionDefinition definition = pool[index];
                running += Math.Max(1, definition.Weight);
                if (roll >= running)
                {
                    continue;
                }

                selected.Add(definition);
                pool.RemoveAt(index);
                break;
            }
        }

        return selected;
    }

    private static EventOption CreateErrorOption(NeowEvent neow)
    {
        return new EventOption(
            neow,
            () => Task.CompletedTask,
            BlightNeowLocalization.GetOptionTitle("error"),
            BlightNeowLocalization.GetOptionDescription("error"),
            "blight_neow_error",
            Array.Empty<MegaCrit.Sts2.Core.HoverTips.IHoverTip>());
    }
}