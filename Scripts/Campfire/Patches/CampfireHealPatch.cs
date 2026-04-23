using BlightMod.Core;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.RestSite;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace BlightMod.Campfire.Patches
{
    [HarmonyPatch(typeof(HealRestSiteOption), nameof(HealRestSiteOption.GetHealAmount))]
    public static class CampfireHealPatch
    {
        private const decimal VanillaCampfireHealPercent = 0.3m;
        private const decimal CampfireHealPercent = 0.4m;

        [HarmonyPostfix]
        public static void Postfix(Player player, ref decimal __result)
        {
            if (!BlightModeManager.IsBlightModeActive || player?.Creature == null)
            {
                return;
            }

            decimal vanillaBaseHeal = GetVanillaCampfireBaseHealAmount(player.Creature);
            decimal blightBaseHeal = GetBlightCampfireHealAmount(player.Creature);
            decimal extraHeal = __result - vanillaBaseHeal;
            if (extraHeal < 0m)
            {
                extraHeal = 0m;
            }

            __result = blightBaseHeal + extraHeal;
        }

        internal static decimal GetVanillaCampfireBaseHealAmount(Creature creature)
        {
            return (decimal)creature.MaxHp * VanillaCampfireHealPercent;
        }

        internal static decimal GetBlightCampfireHealAmount(Creature creature)
        {
            return (decimal)creature.MaxHp * CampfireHealPercent;
        }

        internal static int GetDisplayedHealPercent()
        {
            return (int)(CampfireHealPercent * 100m);
        }
    }

    [HarmonyPatch(typeof(HealRestSiteOption), nameof(HealRestSiteOption.Description), MethodType.Getter)]
    public static class CampfireHealDescriptionPatch
    {
        [HarmonyPostfix]
        public static void Postfix(HealRestSiteOption __instance, ref LocString __result)
        {
            if (!BlightModeManager.IsBlightModeActive || __instance == null)
            {
                return;
            }

            Player owner = Traverse.Create(__instance).Property("Owner").GetValue<Player>();
            if (owner?.Creature == null)
            {
                return;
            }

            LocString description = new LocString("relics", "BLIGHT_CAMPFIRE_HEAL.description");
            HealVar healVar = new HealVar(CampfireHealPatch.GetBlightCampfireHealAmount(owner.Creature));
            description.Add("HealPercent", CampfireHealPatch.GetDisplayedHealPercent());
            description.Add(healVar);

            IReadOnlyList<LocString> source = Hook.ModifyExtraRestSiteHealText(owner.RunState, owner, Array.Empty<LocString>());
            if (source.Any())
            {
                description.Add("ExtraText", "\n" + string.Join("\n", source.Select((LocString s) => s.GetFormattedText())));
            }
            else
            {
                description.Add("ExtraText", string.Empty);
            }

            __result = description;
        }
    }
}
