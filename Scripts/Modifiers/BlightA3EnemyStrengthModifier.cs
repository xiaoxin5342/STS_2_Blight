using System.Threading.Tasks;
using BlightMod.Modifiers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace BlightMod.Modifiers.A3
{
    /// <summary>
    /// Applies 1 Strength to all enemies at combat start.
    /// </summary>
    public class BlightA3EnemyStrengthModifier : BlightBaseModifier
    {
        public override LocString Title => new LocString("modifiers", "BLIGHT_A3_ENEMY_STRENGTH.title");

        public override LocString Description => new LocString("modifiers", "BLIGHT_A3_ENEMY_STRENGTH.description");

        protected override string IconPath => ModelDb.Power<StrengthPower>().ResolvedBigIconPath;

        public override async Task AfterRoomEntered(AbstractRoom room)
        {
            if (!(room is CombatRoom combatRoom))
            {
                return;
            }

            // Apply to all enemies.
            foreach (Creature monsterCreature in combatRoom.CombatState.Enemies)
            {
                await BlightMod.Compat.BetaCompat.ApplyPower<StrengthPower>(monsterCreature, 1m, null, null);
            }
        }
    }
}

