using BlightMod.Rewards.ForgeRelics.Models.Relics;

namespace BlightMod.Rewards.ForgeRelics
{
    public static class ForgeRelicBootstrap
    {
        private static bool _initialized;

        public static void Initialize()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            ForgeBulwarkRelic.RegisterContent();
            ForgeRelicPool.EnsureInitialized();
        }
    }
}