using HarmonyLib;
using BlightMod.Core;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;
using System;
using System.Linq;

namespace BlightMod.Patches
{
    internal static class A10BaselineRule
    {
        public static bool ShouldForceA10(AscensionLevel level)
        {
            bool blightActive = BlightModeManager.IsCurrentRunBlightActive();
            if (!blightActive)
            {
                return false;
            }

            // 荒疫模式下将原版 A1-A10 的判定全部视为满足。
            return level >= AscensionLevel.SwarmingElites && level <= AscensionLevel.DoubleBoss;
        }

        public static string BuildModifierSummary(RunState? state)
        {
            if (state?.Modifiers == null || state.Modifiers.Count == 0)
            {
                return "<none>";
            }

            return string.Join(",", state.Modifiers.Select(static m => m?.Id?.Entry ?? "<null>"));
        }

        public static bool HasBlightTagLikeModifier(RunState? state)
        {
            if (state?.Modifiers == null)
            {
                return false;
            }

            foreach (ModifierModel? modifier in state.Modifiers)
            {
                string? entry = modifier?.Id?.Entry;
                if (string.IsNullOrEmpty(entry))
                {
                    continue;
                }

                if (entry.StartsWith("BLIGHT_", StringComparison.OrdinalIgnoreCase)
                    || entry.IndexOf("BLIGHT_RUN_TAG", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }
    }

    [HarmonyPatch(typeof(RunManager), "HasAscension")]
    public static class RunManagerHasAscensionPatch
    {
        public static void Postfix(AscensionLevel level, ref bool __result)
        {
            bool before = __result;
            if (A10BaselineRule.ShouldForceA10(level))
            {
                __result = true;
            }

            if (level == AscensionLevel.DoubleBoss)
            {
                RunState? state = RunManager.Instance?.DebugOnlyGetState();
                Log.Info($"[Blight][A10Diag] RunManager.HasAscension(DoubleBoss): before={before}, after={__result}, stateAsc={state?.AscensionLevel}, blightFlag={BlightModeManager.IsBlightModeActive}, blightAsc={BlightModeManager.BlightAscensionLevel}, isCurrentRunBlight={BlightModeManager.IsCurrentRunBlightActive()}, hasTagLikeModifier={A10BaselineRule.HasBlightTagLikeModifier(state)}, modifiers={A10BaselineRule.BuildModifierSummary(state)}");
            }
        }
    }

    [HarmonyPatch(typeof(AscensionManager), "HasLevel")]
    public static class AscensionManagerHasLevelPatch
    {
        public static void Postfix(AscensionLevel level, ref bool __result)
        {
            bool before = __result;
            if (A10BaselineRule.ShouldForceA10(level))
            {
                __result = true;
            }

            if (level == AscensionLevel.DoubleBoss)
            {
                RunState? state = RunManager.Instance?.DebugOnlyGetState();
                Log.Info($"[Blight][A10Diag] AscensionManager.HasLevel(DoubleBoss): before={before}, after={__result}, stateAsc={state?.AscensionLevel}, blightFlag={BlightModeManager.IsBlightModeActive}, blightAsc={BlightModeManager.BlightAscensionLevel}, isCurrentRunBlight={BlightModeManager.IsCurrentRunBlightActive()}, hasTagLikeModifier={A10BaselineRule.HasBlightTagLikeModifier(state)}, modifiers={A10BaselineRule.BuildModifierSummary(state)}");
            }
        }
    }

    [HarmonyPatch(typeof(RunManager), nameof(RunManager.GenerateRooms))]
    public static class RunManagerGenerateRoomsDiagnosticPatch
    {
        public static void Prefix(RunManager __instance)
        {
            RunState? state = __instance?.DebugOnlyGetState();
            bool hasDoubleBossByAscension = __instance?.AscensionManager?.HasLevel(AscensionLevel.DoubleBoss) == true;
            Log.Info($"[Blight][A10Diag] GenerateRooms.Prefix: stateAsc={state?.AscensionLevel}, currentAct={state?.CurrentActIndex}, acts={state?.Acts?.Count}, hasDoubleBossByAscension={hasDoubleBossByAscension}, blightFlag={BlightModeManager.IsBlightModeActive}, blightAsc={BlightModeManager.BlightAscensionLevel}, isCurrentRunBlight={BlightModeManager.IsCurrentRunBlightActive()}, hasTagLikeModifier={A10BaselineRule.HasBlightTagLikeModifier(state)}, modifiers={A10BaselineRule.BuildModifierSummary(state)}");
        }

        public static void Postfix(RunManager __instance)
        {
            RunState? state = __instance?.DebugOnlyGetState();
            var lastAct = state?.Acts?.LastOrDefault();
            string boss1 = lastAct?.BossEncounter?.Id.Entry ?? "<null>";
            string boss2 = lastAct?.SecondBossEncounter?.Id.Entry ?? "<null>";
            Log.Info($"[Blight][A10Diag] GenerateRooms.Postfix: lastActBoss={boss1}, lastActSecondBoss={boss2}, hasSecondBoss={lastAct?.SecondBossEncounter != null}");
        }
    }
}
