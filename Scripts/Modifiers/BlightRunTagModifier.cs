using BlightMod.Modifiers;
using BlightMod.Relics;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;
using System.Threading.Tasks;

namespace BlightMod.Modifiers
{
    /// <summary>
    /// Marker modifier to identify Blight runs in serialized save data.
    /// It has no gameplay effect.
    /// </summary>
    public class BlightRunTagModifier : BlightBaseModifier
    {
        public override LocString Title => new LocString("modifiers", "BLIGHT_RUN_TAG.title");

        public override LocString Description => new LocString("modifiers", "BLIGHT_RUN_TAG.description");

        protected override string IconPath => ModelDb.Power<ArtifactPower>().ResolvedBigIconPath;

        [SavedProperty]
        public int BlightAscensionLevel { get; set; } = 1;

        [SavedProperty]
        public string TriggeredDoubleWaveNodeKeys { get; set; } = string.Empty;

        [SavedProperty]
        public int ActEnteredCount { get; set; } = 0;

        [SavedProperty]
        public int TransitionRelicGrantCount { get; set; } = 0;

        public override async Task AfterActEntered()
        {
            ActEnteredCount++;

            int targetGrantCount = Math.Clamp(ActEnteredCount - 1, 0, 2);
            while (TransitionRelicGrantCount < targetGrantCount)
            {
                await BlightActTransitionRelicService.GrantForActTransitionAsync(base.RunState, TransitionRelicGrantCount + 1);
                TransitionRelicGrantCount++;
            }
        }
    }
}