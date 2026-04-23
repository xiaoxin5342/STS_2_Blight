using HarmonyLib;
using BlightMod.Core;
using BlightMod.Modifiers;
using MegaCrit.Sts2.Core.Runs;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Models;
using System;
using System.Linq;
using MegaCrit.Sts2.Core.Logging;

namespace BlightMod.Patches
{
    [HarmonyPatch(typeof(RunState), "CreateForNewRun")]
    public class RunStartPatch
    {
        public static void Prefix(ref IReadOnlyList<ModifierModel> modifiers, string seed)
        {
            string incomingModifiers = modifiers == null
                ? "<null>"
                : string.Join(",", modifiers.Select(static m => m?.Id?.Entry ?? "<null>"));

            Log.Info($"[Blight][A10Diag] RunState.CreateForNewRun.Prefix: blightFlag={BlightModeManager.IsBlightModeActive}, blightAsc={BlightModeManager.BlightAscensionLevel}, seed={seed}, incomingModifiers={incomingModifiers}");

            if (!BlightModeManager.IsBlightModeActive)
            {
                Log.Info("[Blight][A10Diag] RunState.CreateForNewRun.Prefix skipped: blight flag is false, no BLIGHT_RUN_TAG injected.");
                return;
            }

            try {
                BlightModeManager.ResetRuntimeState();
                BlightRunSaveSlotManager.SetCurrentRunSlotByMode(isBlight: true);

                var mutableList = modifiers != null ? new List<ModifierModel>(modifiers) : new List<ModifierModel>();

                BlightRunTagModifier? runTag = mutableList.OfType<BlightRunTagModifier>().FirstOrDefault();
                if (runTag == null)
                {
                    runTag = (BlightRunTagModifier)ModelDb.Modifier<BlightRunTagModifier>().ToMutable();
                    mutableList.Add(runTag);
                }

                runTag.BlightAscensionLevel = Math.Clamp(BlightModeManager.BlightAscensionLevel, 0, 5);
                runTag.TriggeredDoubleWaveNodeKeys = string.Empty;

                if (!mutableList.Any(static m => m is BlightEnemyStartBuffPoolModifier))
                {
                    mutableList.Add(ModelDb.Modifier<BlightEnemyStartBuffPoolModifier>().ToMutable());
                }

                int asc = BlightModeManager.BlightAscensionLevel;
                ModifierModel? startModifier = null;
                if (asc >= 5)
                {
                    startModifier = BlightModifierPool.GetRandomA5Modifier(seed);
                }
                else if (asc >= 4)
                {
                    startModifier = BlightModifierPool.GetRandomA4Modifier(seed);
                }
                else if (asc >= 3)
                {
                    startModifier = BlightModifierPool.GetRandomA3Modifier(seed);
                }

                if (startModifier != null && !mutableList.Any(m => m.GetType() == startModifier.GetType()))
                {
                    mutableList.Add(startModifier);
                }

                modifiers = mutableList.AsReadOnly();

                string outgoingModifiers = string.Join(",", mutableList.Select(static m => m?.Id?.Entry ?? "<null>"));
                Log.Info($"[Blight][A10Diag] RunState.CreateForNewRun.Prefix applied: runTagAsc={runTag.BlightAscensionLevel}, extraStartModifier={startModifier?.Id?.Entry ?? "<none>"}, outgoingModifiers={outgoingModifiers}");
            } catch (Exception e) {
                MegaCrit.Sts2.Core.Logging.Log.Error($"Blight RunStartPatch failed: {e}");
            }
        }
    }
}
