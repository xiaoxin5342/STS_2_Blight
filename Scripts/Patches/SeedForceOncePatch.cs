// using HarmonyLib;
// using MegaCrit.Sts2.Core.Logging;
// using MegaCrit.Sts2.Core.Runs;

// namespace BlightMod.Patches
// {
//     [HarmonyPatch(typeof(RunState), "CreateForNewRun")]
//     public static class SeedForceOncePatch
//     {
//         private const string ForcedSeed = "BEB5BYVYYE";
//         private static bool _used;

//         [HarmonyPriority(Priority.First)]
//         public static void Prefix(ref string seed)
//         {
//             if (_used)
//             {
//                 return;
//             }

//             _used = true;
//             seed = ForcedSeed;
//             Log.Info($"[Blight][Seed] Force seed once => {ForcedSeed}");
//         }
//     }
// }