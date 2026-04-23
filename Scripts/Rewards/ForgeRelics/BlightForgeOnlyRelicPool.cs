// using System.Collections.Generic;
// using MegaCrit.Sts2.Core.Models;

// namespace BlightMod.Rewards.ForgeRelics
// {
//     /// <summary>
//     /// 提供给 Forge 专属遗物使用的独立池。
//     /// 它只为保证 `RelicModel.Pool` 可解析，不参与原版 RelicGrabBag 构建。
//     /// </summary>
//     public sealed class BlightForgeOnlyRelicPool : RelicPoolModel
//     {
//         public override string EnergyColorName => "colorless";

//         protected override IEnumerable<RelicModel> GenerateAllRelics()
//         {
//             return BlightForgeRelicRegistry.GetCanonicalRelics();
//         }
//     }
// }