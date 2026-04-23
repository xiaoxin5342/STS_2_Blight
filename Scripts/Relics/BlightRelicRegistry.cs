using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models.RelicPools;

namespace BlightMod.Relics;

public static class BlightRelicRegistry
{
    public static void RegisterAll()
    {
        RegisterSharedRelics();
    }

    private static void RegisterSharedRelics()
    {
        ModHelper.AddModelToPool<SharedRelicPool, BlightArmorRelic>();
        ModHelper.AddModelToPool<SharedRelicPool, BlightNeowsLamentRelic>();
        ModHelper.AddModelToPool<SharedRelicPool, BlightTimeMazeRelic>();
        ModHelper.AddModelToPool<SharedRelicPool, BlightMuzzleRelic>();
        ModHelper.AddModelToPool<SharedRelicPool, BlightDreadTrophyRelic>();
        ModHelper.AddModelToPool<SharedRelicPool, BlightMindTwistRelic>();
        ModHelper.AddModelToPool<SharedRelicPool, BlightOverthinkingRelic>();
        ModHelper.AddModelToPool<SharedRelicPool, BlightPostPlagueDurianRelic>();
        ModHelper.AddModelToPool<SharedRelicPool, BlightNeowTwistedGrowthRelic>();
        ModHelper.AddModelToPool<SharedRelicPool, BlightNeowPurgeVitalityRelic>();
    }
}