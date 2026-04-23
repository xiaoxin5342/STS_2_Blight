using System.Collections.Generic;
using System.Threading.Tasks;
using BlightMod.Core;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace BlightMod.Relics
{
    public sealed class BlightNeowsLamentRelic : RelicModel
    {
        private int _combatsLeft = 3;

        public override RelicRarity Rarity => RelicRarity.Event;

        public override string PackedIconPath => ModelDb.Relic<NeowsTorment>().PackedIconPath;

        protected override string BigIconPath => ModelDb.Relic<NeowsTorment>().IconPath;

        public override bool ShowCounter => true;

        public override int DisplayAmount => CombatsLeft;

        [SavedProperty]
        public int CombatsLeft
        {
            get => _combatsLeft;
            set
            {
                AssertMutable();
                _combatsLeft = value;
                base.DynamicVars["Combats"].BaseValue = value;
                Status = _combatsLeft > 0 ? RelicStatus.Active : RelicStatus.Disabled;
                InvokeDisplayAmountChanged();
            }
        }

        protected override IEnumerable<DynamicVar> CanonicalVars =>
            new DynamicVar[]
            {
                new DynamicVar("Combats", 3m)
            };

        public override bool IsAllowed(IRunState runState)
        {
            return BlightModeManager.IsBlightModeActive && base.IsAllowed(runState);
        }

        public override Task AfterObtained()
        {
            CombatsLeft = _combatsLeft;
            return Task.CompletedTask;
        }

        public override Task AfterRoomEntered(AbstractRoom room)
        {
            if (room is not CombatRoom combatRoom || CombatsLeft <= 0)
            {
                return Task.CompletedTask;
            }

            Flash();

            foreach (var enemy in combatRoom.CombatState.Enemies)
            {
                if (enemy == null || enemy.IsDead)
                {
                    continue;
                }

                enemy.SetMaxHpInternal(1m);
                enemy.SetCurrentHpInternal(1m);
            }

            CombatsLeft -= 1;
            return Task.CompletedTask;
        }
    }
}