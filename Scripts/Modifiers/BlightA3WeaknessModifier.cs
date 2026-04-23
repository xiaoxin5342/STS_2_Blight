using System.Threading.Tasks;
using BlightMod.Modifiers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace BlightMod.Modifiers.A3
{
    /// <summary>
    /// 开局被动(示例1)：所有玩家在每一场战斗开始时会被施加 1 层虚弱。
    /// （类似于每日挑战的负面 Buff）
    /// </summary>
    public class BlightA3WeaknessModifier : BlightBaseModifier
    {
        public override LocString Title => new LocString("modifiers", "BLIGHT_A3_WEAKNESS.title");

        public override LocString Description => new LocString("modifiers", "BLIGHT_A3_WEAKNESS.description");

        protected override string IconPath => ModelDb.Power<WeakPower>().ResolvedBigIconPath;

        public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
        {
            if (player?.Creature?.CombatState == null)
            {
                return;
            }

            if (player.Creature.CombatState.RoundNumber != 1)
            {
                return;
            }

            if (!ReferenceEquals(player, RunState.Players[0]))
            {
                return;
            }

            foreach (Creature playerCreature in player.Creature.CombatState.PlayerCreatures)
            {
                PowerModel? power = await PowerCmd.Apply<WeakPower>(playerCreature, 1m, null, null);
                if (power != null)
                {
                    power.SkipNextDurationTick = false;
                }
            }
        }
    }
}
