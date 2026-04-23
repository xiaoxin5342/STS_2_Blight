// using System;
// using System.Linq;
// using System.Reflection;
// using HarmonyLib;
// using MegaCrit.Sts2.Core.Models;

// namespace BlightMod.Patches
// {
//     public static class MonsterHpPatcher
//     {
//         public static void PatchAll(Harmony harmony)
//         {
//             try
//             {
//                 var monsterBaseType = typeof(MonsterModel);
//                 var allTypes = monsterBaseType.Assembly.GetTypes()
//                     .Where(t => t.IsSubclassOf(monsterBaseType) && !t.IsAbstract && t.GetConstructor(Type.EmptyTypes) != null)
//                     .ToList();

//                 // 获取所有已专门patch的怪物ID（即已注册到BlightMonsterDirector的）
//                 var customIds = BlightMod.AI.BlightMonsterDirector
//                     .GetType()
//                     .GetField("_registry", BindingFlags.NonPublic | BindingFlags.Static)
//                     ?.GetValue(null) as System.Collections.IDictionary;
//                 var customIdSet = customIds != null ? customIds.Keys.Cast<string>().ToHashSet() : new System.Collections.Generic.HashSet<string>();

//                 foreach (var type in allTypes)
//                 {
//                     // 跳过已专门patch的怪物
//                     var idProp = type.GetProperty("Id", BindingFlags.Public | BindingFlags.Instance);
//                     if (idProp == null) continue;
//                     var idEntryProp = idProp.PropertyType.GetProperty("Entry");
//                     if (idEntryProp == null) continue;
//                     // 用无参构造获取id
//                     var instance = Activator.CreateInstance(type);
//                     var idObj = idProp.GetValue(instance);
//                     var idEntry = idEntryProp.GetValue(idObj) as string;
//                     if (idEntry != null && customIdSet.Contains(idEntry))
//                     {
//                         continue;
//                     }

//                     // patch MinInitialHp
//                     var minHpGetter = type.GetMethod("get_MinInitialHp", BindingFlags.Public | BindingFlags.Instance);
//                     if (minHpGetter != null)
//                     {
//                         var postfix = typeof(BlightMod.Patches.DynamicMonsterHpPatch).GetMethod("MinInitialHpPostfix", BindingFlags.Public | BindingFlags.Static);
//                         harmony.Patch(minHpGetter, postfix: new HarmonyMethod(postfix));
//                     }
//                     // patch MaxInitialHp
//                     var maxHpGetter = type.GetMethod("get_MaxInitialHp", BindingFlags.Public | BindingFlags.Instance);
//                     if (maxHpGetter != null)
//                     {
//                         var postfix = typeof(BlightMod.Patches.DynamicMonsterHpPatch).GetMethod("MaxInitialHpPostfix", BindingFlags.Public | BindingFlags.Static);
//                         harmony.Patch(maxHpGetter, postfix: new HarmonyMethod(postfix));
//                     }
//                 }
//                 MegaCrit.Sts2.Core.Logging.Log.Info($"[BLIGHT PATCH] 动态patch怪物血量getter完成，类型数={allTypes.Count}");
//             }
//             catch (Exception ex)
//             {
//                 MegaCrit.Sts2.Core.Logging.Log.Error($"[BLIGHT PATCH] 动态patch怪物血量getter异常：{ex}");
//             }
//         }
//     }
// }
