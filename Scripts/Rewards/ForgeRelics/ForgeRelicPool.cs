using System;
using System.Collections.Generic;
using System.Linq;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;

namespace BlightMod.Rewards.ForgeRelics
{
    public static class ForgeRelicPool
    {
        private static readonly List<ForgeRelicDefinition> Definitions = new List<ForgeRelicDefinition>();
        private static bool _initialized;

        public static void EnsureInitialized()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            Register<Models.Relics.ForgeBulwarkRelic>(RelicRarity.Uncommon, weight: 3);
        }

        public static void Register<T>(RelicRarity rarity, int weight = 1) where T : RelicModel
        {
            ModelId id = ModelDb.GetId<T>();
            if (Definitions.Any(d => d.RelicId.Equals(id)))
            {
                Log.Warn($"[Blight][ForgeRelic] Duplicate registration skipped for {id}.");
                return;
            }

            Definitions.Add(new ForgeRelicDefinition(id, rarity, weight));
            Log.Info($"[Blight][ForgeRelic] Registered forge relic {id} rarity={rarity} weight={weight}.");
        }

        public static bool HasAny(Player player, RelicRarity? rarity = null)
        {
            return GetAvailableDefinitions(player, rarity).Count > 0;
        }

        public static RelicModel Pull(Player player, Rng rng, RelicRarity? rarity = null)
        {
            List<ForgeRelicDefinition> available = GetAvailableDefinitions(player, rarity);
            if (available.Count == 0)
            {
                throw new InvalidOperationException("No forge relics available for the current player and rarity filter.");
            }

            int totalWeight = available.Sum(d => d.Weight);
            int roll = rng.NextInt(totalWeight);
            int cursor = 0;
            foreach (ForgeRelicDefinition definition in available)
            {
                cursor += definition.Weight;
                if (roll >= cursor)
                {
                    continue;
                }

                RelicModel canonical = ModelDb.GetById<RelicModel>(definition.RelicId);
                RelicModel mutable = canonical.ToMutable();
                Log.Info($"[Blight][ForgeRelic] Pulled forge relic {mutable.Id} rarity={definition.Rarity}.");
                return mutable;
            }

            ForgeRelicDefinition fallback = available[available.Count - 1];
            return ModelDb.GetById<RelicModel>(fallback.RelicId).ToMutable();
        }

        private static List<ForgeRelicDefinition> GetAvailableDefinitions(Player player, RelicRarity? rarity)
        {
            EnsureInitialized();

            HashSet<ModelId> owned = player.Relics
                .Where(r => !r.HasBeenRemovedFromState)
                .Select(r => r.Id)
                .ToHashSet();

            return Definitions
                .Where(d => (!rarity.HasValue || d.Rarity == rarity.Value)
                    && !owned.Contains(d.RelicId)
                    && ModelDb.GetById<RelicModel>(d.RelicId).IsAllowed(player.RunState))
                .ToList();
        }
    }
}