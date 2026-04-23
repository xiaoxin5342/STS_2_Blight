using System.Threading.Tasks;
using BlightMod.Localization;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Modding;

namespace BlightMod.Rewards.ForgeRelics.Models.Relics
{
    public sealed class ForgeBulwarkRelic : RelicModel
    {
        private const decimal BlockAmount = 4m;

        public override RelicRarity Rarity => RelicRarity.Uncommon;

        protected override string IconBaseName => "anchor";

        public override bool IsAllowed(MegaCrit.Sts2.Core.Runs.IRunState runState)
        {
            return true;
        }

        public override Task BeforeCombatStart()
        {
            Flash();
            return CreatureCmd.GainBlock(Owner.Creature, BlockAmount, default, cardPlay: null, fast: false);
        }

        public static void RegisterContent()
        {
            ModelDb.Inject(typeof(ForgeBulwarkRelic));
            ModHelper.AddModelToPool(typeof(DeprecatedRelicPool), typeof(ForgeBulwarkRelic));
        }
    }
}