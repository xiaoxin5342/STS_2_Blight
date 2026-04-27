using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using BlightMod.Modifiers;

namespace BlightMod.Modifiers.A3
{
    /// <summary>
    /// Applies 1 Artifact to each player at combat start.
    /// </summary>
    public class BlightA3ArtifactModifier : BlightBaseModifier
    {
        public override async Task AfterRoomEntered(AbstractRoom room)
        {
            // Only apply in combat rooms.
            if (!(room is CombatRoom combatRoom))
            {
                return;
            }

            // Apply to all players.
            foreach (Creature playerCreature in combatRoom.CombatState.PlayerCreatures)
            {
                await BlightMod.Compat.BetaCompat.ApplyPower<ArtifactPower>(playerCreature, 1m, null, null);
            }
        }
    }
}
