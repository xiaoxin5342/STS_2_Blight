using BaseLib.Config;
using MegaCrit.Sts2.Core.Logging;

namespace BlightMod.Config;

internal sealed class BlightModConfig : SimpleModConfig
{
    // Global debug switch for Blight-only logs.
    public static bool EnableDebugLogs { get; set; } = false;

    [ConfigHideInUI]
    public static int ConfigSchemaVersion { get; set; } = 1;
}

internal static class BlightConfigBootstrap
{
    private const string ModId = "blight";
    private static bool _registered;

    public static void EnsureRegistered()
    {
        if (_registered)
        {
            return;
        }

        ModConfigRegistry.Register(ModId, new BlightModConfig());
        _registered = true;
        Log.Info("[Blight][Config] BaseLib config registered.");
    }
}