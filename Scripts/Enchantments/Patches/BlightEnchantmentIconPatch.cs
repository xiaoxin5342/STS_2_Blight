using System;
using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Powers;

namespace BlightMod.Enchantments.Patches
{
    [HarmonyPatch(typeof(EnchantmentModel), "get_Icon")]
    public static class BlightEnchantmentIconPatch
    {
        private delegate void IconResolver(ref CompressedTexture2D result);

        private static readonly Dictionary<string, IconResolver> ExactRules = BuildExactRules();

        [HarmonyPrefix]
        public static bool Prefix(EnchantmentModel __instance, ref CompressedTexture2D __result)
        {
            ModelId id = __instance.Id;
            if (id.Category != "ENCHANTMENT" || string.IsNullOrEmpty(id.Entry) || !id.Entry.StartsWith("BLIGHT_", StringComparison.Ordinal))
            {
                return true;
            }

            string entry = id.Entry;

            if (ExactRules.TryGetValue(entry, out IconResolver? resolver))
            {
                resolver(ref __result);
                return false;
            }
           
            // If a custom icon exists at images/enchantments/<entry_lowercase>.png, let vanilla logic load it.
            if (ResourceLoader.Exists(__instance.IntendedIconPath))
            {
                return true;
            }

            __result = ModelDb.Enchantment<Sharp>().Icon;
            return false;
        }

        private static Dictionary<string, IconResolver> BuildExactRules()
        {
            Dictionary<string, IconResolver> map = new Dictionary<string, IconResolver>(StringComparer.Ordinal);

            AddPowerRule<GenesisPower>(map, "BLIGHT_COMPOSITE_ENCHANTMENT");
            AddPowerRule<DoomPower>(map, "BLIGHT_DOOM_ENCHANTMENT");
            AddPowerRule<FeralPower>(map, "BLIGHT_PAIN_ENCHANTMENT");
            AddPowerRule<KnockdownPower>(map, "BLIGHT_DAZED_ENCHANTMENT");
            AddPowerRule<DuplicationPower>(map, "BLIGHT_DUPLICATION_ENCHANTMENT");
            AddPowerRule<StrengthPower>(map, "BLIGHT_TEMPORARY_STRENGTH_ENCHANTMENT");
            AddPowerRule<VulnerablePower>(map, "BLIGHT_WOUND_ENCHANTMENT", "BLIGHT_VULNERABLE_SELF_ENCHANTMENT");
            AddPowerRule<WeakPower>(map, "BLIGHT_BROKEN_BLADE_ENCHANTMENT", "BLIGHT_WEAK_SELF_ENCHANTMENT");
            AddPowerRule<FrailPower>(map, "BLIGHT_RAVAGE_ENCHANTMENT", "BLIGHT_FRAIL_SELF_ENCHANTMENT");
            AddPowerRule<InfernoPower>(map, "BLIGHT_EXPLOSION_ENCHANTMENT");
            AddPowerRule<EnvenomPower>(map, "BLIGHT_ENVENOM_ENCHANTMENT");
            AddPowerRule<DoubleDamagePower>(map, "BLIGHT_SWORD_DANCE_ENCHANTMENT");
            AddPowerRule<LightningRodPower>(map, "BLIGHT_CURRENT_ENCHANTMENT");
            
            
            AddEnchantmentRule<Spiral>(map, "BLIGHT_DOUBLE_PLAY_ENCHANTMENT");
            AddEnchantmentRule<Nimble>(map, "BLIGHT_BLOCK_ENCHANTMENT");
            AddEnchantmentRule<Sharp>(map, "BLIGHT_SHARP_ENCHANTMENT");
            AddEnchantmentRule<Corrupted>(map, "BLIGHT_CORRUPTED_ENCHANTMENT");
            AddEnchantmentRule<Adroit>(map, "BLIGHT_ADROIT_ENCHANTMENT");
            AddEnchantmentRule<Sharp>(map, "BLIGHT_FAVORED_ENCHANTMENT");//Favored
            AddEnchantmentRule<Goopy>(map, "BLIGHT_GOOPY_ENCHANTMENT");
            AddEnchantmentRule<Glam>(map, "BLIGHT_GLAM_ENCHANTMENT");
            AddEnchantmentRule<Imbued>(map, "BLIGHT_IMBUED_ENCHANTMENT");
            AddEnchantmentRule<Instinct>(map, "BLIGHT_INSTINCT_ENCHANTMENT");
            AddEnchantmentRule<Momentum>(map, "BLIGHT_MOMENTUM_ENCHANTMENT");
            AddEnchantmentRule<PerfectFit>(map, "BLIGHT_PERFECT_ENCHANTMENT");
            AddEnchantmentRule<RoyallyApproved>(map, "BLIGHT_ROYALLY_APPROVED_ENCHANTMENT");
            AddEnchantmentRule<Slither>(map, "BLIGHT_SLITHER_ENCHANTMENT");
            AddEnchantmentRule<SlumberingEssence>(map, "BLIGHT_SLUMBERING_ESSENCE_ENCHANTMENT");
            AddEnchantmentRule<Steady>(map, "BLIGHT_STEADY_ENCHANTMENT");
            AddEnchantmentRule<TezcatarasEmber>(map, "BLIGHT_TEZCATARAS_EMBER_ENCHANTMENT");
            AddEnchantmentRule<Swift>(map, "BLIGHT_SWIFT_ENCHANTMENT");
            AddEnchantmentRule<Vigorous>(map, "BLIGHT_VIGOROUS_ENCHANTMENT");
            AddEnchantmentRule<Sown>(map, "BLIGHT_SOWN_ENCHANTMENT");
            AddEnchantmentRule<SoulsPower>(map, "BLIGHT_SOULS_POWER_ENCHANTMENT");

            return map;
        }

        private static void AddPowerRule<TPower>(Dictionary<string, IconResolver> map, params string[] entries)
            where TPower : PowerModel
        {
            for (int i = 0; i < entries.Length; i++)
            {
                map[entries[i]] = ResolvePowerIcon<TPower>;
            }
        }

        private static void AddEnchantmentRule<TEnchantment>(Dictionary<string, IconResolver> map, params string[] entries)
            where TEnchantment : EnchantmentModel
        {
            for (int i = 0; i < entries.Length; i++)
            {
                map[entries[i]] = ResolveEnchantmentIcon<TEnchantment>;
            }
        }

        private static void ResolvePowerIcon<TPower>(ref CompressedTexture2D result)
            where TPower : PowerModel
        {
            if (TryLoadPowerIcon<TPower>(out CompressedTexture2D? icon))
            {
                result = icon!;
                return;
            }

            result = ModelDb.Enchantment<Sharp>().Icon;
        }

        private static void ResolveEnchantmentIcon<TEnchantment>(ref CompressedTexture2D result)
            where TEnchantment : EnchantmentModel
        {
            result = ModelDb.Enchantment<TEnchantment>().Icon;
        }

        private static bool TryLoadPowerIcon<TPower>(out CompressedTexture2D? icon) where TPower : PowerModel
        {
            icon = null;
            PowerModel power = ModelDb.Power<TPower>();

            // Power atlas icons are often AtlasTexture; EnchantmentModel.Icon requires CompressedTexture2D.
            // Prefer big icon png path (usually imported as CompressedTexture2D), then fall back safely.
            if (TryLoadCompressed(power.ResolvedBigIconPath, out icon))
            {
                return true;
            }

            if (TryLoadCompressed(power.IconPath, out icon))
            {
                return true;
            }

            return false;
        }

        private static bool TryLoadCompressed(string path, out CompressedTexture2D? icon)
        {
            icon = null;
            Resource resource;
            try
            {
                resource = ResourceLoader.Load(path, string.Empty, ResourceLoader.CacheMode.Reuse);
            }
            catch
            {
                return false;
            }

            icon = resource as CompressedTexture2D;
            return icon != null;
        }
    }
}
