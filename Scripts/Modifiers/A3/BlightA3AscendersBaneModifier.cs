using BlightMod.Modifiers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;

namespace BlightMod.Modifiers.A3
{
    /// <summary>
    /// 开局被动：开局卡组额外加入一张进阶之灾。
    /// 仅在新建 run 时注入一次。
    /// </summary>
    public class BlightA3AscendersBaneModifier : BlightBaseModifier
    {
        public override LocString Title => new LocString("modifiers", "BLIGHT_A3_ASCENDERS_BANE.title");

        public override LocString Description => new LocString("modifiers", "BLIGHT_A3_ASCENDERS_BANE.description");

        protected override string IconPath => ModelDb.Card<AscendersBane>().PortraitPath;

        protected override void AfterRunCreated(MegaCrit.Sts2.Core.Runs.RunState runState)
        {
            foreach (var player in runState.Players)
            {
                AscendersBane ascendersBane = runState.CreateCard<AscendersBane>(player);
                ascendersBane.FloorAddedToDeck = 1;
                player.Deck.AddInternal(ascendersBane, -1, silent: true);
            }
        }
    }
}
