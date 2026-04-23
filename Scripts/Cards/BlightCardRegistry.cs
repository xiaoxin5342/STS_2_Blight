using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models.CardPools;

namespace BlightMod.Cards;

public static class BlightCardRegistry
{
    public static void RegisterAll()
    {
        RegisterStatusCards();
    }

    private static void RegisterStatusCards()
    {
        ModHelper.AddModelToPool<StatusCardPool, BlightSandSpear>();
        ModHelper.AddModelToPool<StatusCardPool, FireExtinguisher>();
        ModHelper.AddModelToPool<StatusCardPool, PhilosophersStoneSlimeBurst>();
        ModHelper.AddModelToPool<CurseCardPool, BlightPrideCurse>();

    }
}