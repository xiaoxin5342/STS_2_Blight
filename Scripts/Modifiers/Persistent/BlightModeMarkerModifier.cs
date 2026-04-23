using MegaCrit.Sts2.Core.Localization;
using BlightMod.Modifiers;

namespace BlightMod.Modifiers.Persistent
{
    /// <summary>
    /// Lightweight persistent marker used to identify Blight runs on continue/load.
    /// It has no gameplay effect by itself.
    /// </summary>
    public class BlightModeMarkerModifier : BlightBaseModifier
    {
        public override LocString Title => new LocString("modifiers", "BLIGHT_MODE.title");

        public override LocString Description => new LocString("modifiers", "BLIGHT_MODE.description");
    }
}
