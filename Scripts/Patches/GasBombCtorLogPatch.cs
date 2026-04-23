using HarmonyLib;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Logging;

[HarmonyPatch(typeof(GasBomb), MethodType.Constructor)]
public static class GasBombCtorLogPatch
{
    public static void Postfix(GasBomb __instance)
    {
        Log.Info($"[Blight][GasBomb] Constructed: {{__instance}} type={{__instance.GetType().Name}}");
    }
}
