using BlightMod.Core;
using NeowEvent = MegaCrit.Sts2.Core.Models.Events.Neow;

namespace BlightMod.Neow;

internal static class BlightNeowOptionRegistry
{
    public static IReadOnlyList<BlightNeowOptionDefinition> All { get; } =
        new List<BlightNeowOptionDefinition>
        {
            new()
            {
                Id = "rare_forge_reward",
                Weight = 5,
                Resolve = BlightNeowEffects.CreateRareForgeReward
            },
            new()
            {
                Id = "forge_body",
                Weight = 5,
                Resolve = BlightNeowEffects.CreateForgeBody
            },
            new()
            {
                Id = "neows_lament",
                Weight = 4,
                Resolve = BlightNeowEffects.CreateNeowsLament
            },
            new()
            {
                Id = "rare_relic_blood",
                Weight = 5,
                Resolve = BlightNeowEffects.CreateRareRelicForBlood
            },
            new()
            {
                Id = "golden_rot",
                Weight = 6,
                Resolve = BlightNeowEffects.CreateGoldenRot
            },
            new()
            {
                Id = "twisted_growth",
                Weight = 5,
                Resolve = BlightNeowEffects.CreateTwistedGrowth,
                IsAvailable = static neow => neow.Owner?.Deck?.Cards?.Count >= 2
            },
            new()
            {
                Id = "purge_vitality",
                Weight = 5,
                Resolve = BlightNeowEffects.CreatePurgeForVitality,
                IsAvailable = static neow => neow.Owner?.Deck?.Cards?.Any(card => card.IsRemovable) == true
            },
            new()
            {
                Id = "cursed_relic_cache",
                Weight = 4,
                Resolve = BlightNeowEffects.CreateCursedRelicCache,
                MinBlightAscension = 1
            }
        };

    public static IEnumerable<BlightNeowOptionDefinition> GetAvailable(NeowEvent neow)
    {
        int ascension = BlightModeManager.BlightAscensionLevel;
        bool isMultiplayer = neow.Owner?.RunState?.Players?.Count > 1;

        return All.Where(definition =>
            ascension >= definition.MinBlightAscension
            && ascension <= definition.MaxBlightAscension
            && (definition.AllowMultiplayer || !isMultiplayer)
            && (definition.IsAvailable?.Invoke(neow) ?? true));
    }
}