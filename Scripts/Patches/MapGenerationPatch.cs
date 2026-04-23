using HarmonyLib;
using BlightMod.Core;
// using MegaCrit.Sts2.Core.Map; // 根据实际引用的命名空间进行调整
// using MegaCrit.Sts2.Core.State;

namespace BlightMod.Patches
{
    // ---- 拦截地图生成（满足 A1 和 A5） ----
    // TODO: 目前挂载的类为假定的 StandardActMap 或 ActMap 衍生类。
    // [HarmonyPatch(typeof(StandardActMap), "GenerateMap")] 
    public class MapGenerationPatch
    {
        /*
        public static void Postfix(object __instance) // 或者 StandardActMap
        {
            if (!BlightModeManager.IsBlightModeActive) return;

            // 遍历生成的节点，利用游戏内的 RNG 进行概率判定
            // 此处需要获取 __instance 里的 MapPoint 列表，例如 __instance.Points.Values 或类似
            // 假设 __instance 具有 Points 集合
            
            // foreach (var node in __instance.Points.Values) {
            //     // 检查节点类型是否是怪物或者精英
            //     if (node.Type == MapPointType.Monster || node.Type == MapPointType.Elite) {
            //         
            //         // A1：变异个体标识
            //         if (BlightModeManager.BlightAscensionLevel >= 1) {
            //             float mutantChance = 0.15f; // 示例概率
            //             // if (RandomHelper.RandomFloat() < mutantChance) {
            //             //     node.AddModifiers("Blight_Mutant"); // 需要注入或维护自定义标记
            //             // }
            //         }
            //
            //         // A5：双波次精英/小怪标识
            //         if (BlightModeManager.BlightAscensionLevel >= 5) {
            //             float waveChance = 0.05f; // 示例概率
            //             // if (RandomHelper.RandomFloat() < waveChance) {
            //             //     node.AddModifiers("Blight_DoubleWave");
            //             // }
            //         }
            //     }
            // }
        }
        */
    }
}