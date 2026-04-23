# Blight 新事件扩展指南（STS2 / Harmony）

本文面向当前仓库的开发约束：

- 不能改原版代码，只能改 mod 代码。
- 原版参考代码在 st-s-2/src/Core（等价于你说的 MegaCrit/Core 解包逻辑层）。
- 产物只落在 blight 目录。

本文目标：

- 说明 STS2 事件系统的真实调用链。
- 给出最小可用实现（可直接照着做）。
- 给出接口清单与联机/兼容性注意事项。
- 给出建议的工程落点与排错流程。

---

## 1. 先讲结论：你现在最稳的做法

在当前 STS2 架构下，做“荒疫新事件”最稳路径是：

1. 复用一个原版事件壳（例如 TrashHeap、WhisperingHollow、WoodCarvings）。
2. 用 Harmony Patch 覆盖该事件的 GenerateInitialOptions，只在荒疫模式下生效。
3. 在选项回调里执行你的逻辑，然后通过反射调用 EventModel.SetEventFinished 完结事件。
4. 需要联机时，优先使用原版 Cmd 与选择 API（CardSelectCmd、RelicSelectCmd 等），不要手写本地输入分叉。

原因：

- 你不需要改 ModelDb，不需要改原版事件注册表。
- 版本波动时，只要目标事件类和方法名还在，维护成本最低。
- 与你现有 BlightNeowPatch 的设计思路一致，团队已经有相关经验。

---

## 2. 原版事件调用链（你真正要 patch 的位置）

### 2.1 地图点进入事件房间

- RunManager.CreateRoom 会在 Event 点创建 EventRoom。
- 普通事件走 State.Act.PullNextEvent(State)。
- Ancient 点走 State.Act.PullAncient()。

参考：

- [st-s-2/src/Core/Runs/RunManager.cs](st-s-2/src/Core/Runs/RunManager.cs#L685)

### 2.2 下一事件如何被选中

- ActModel.PullNextEvent 先调用 RoomSet.EnsureNextEventIsValid。
- 然后调用 Hook.ModifyNextEvent(runState, currentEvent)。
- 最终返回 eventModel，并记录 visited。

参考：

- [st-s-2/src/Core/Models/ActModel.cs](st-s-2/src/Core/Models/ActModel.cs#L327)
- [st-s-2/src/Core/Rooms/RoomSet.cs](st-s-2/src/Core/Rooms/RoomSet.cs#L104)
- [st-s-2/src/Core/Hooks/Hook.cs](st-s-2/src/Core/Hooks/Hook.cs#L1360)
- [st-s-2/src/Core/Models/AbstractModel.cs](st-s-2/src/Core/Models/AbstractModel.cs#L759)

重点：Hook.ModifyNextEvent 是官方留出的“事件替换钩子”。

### 2.3 事件启动与选项生成

- EventModel.BeginEvent 调用 SetInitialEventState。
- 默认 SetInitialEventState 会调用 GenerateInitialOptionsWrapper。
- GenerateInitialOptionsWrapper 最终调用抽象方法 GenerateInitialOptions。

参考：

- [st-s-2/src/Core/Models/EventModel.cs](st-s-2/src/Core/Models/EventModel.cs#L169)
- [st-s-2/src/Core/Models/EventModel.cs](st-s-2/src/Core/Models/EventModel.cs#L225)
- [st-s-2/src/Core/Models/EventModel.cs](st-s-2/src/Core/Models/EventModel.cs#L249)

重点：对具体事件类的 GenerateInitialOptions 打补丁，就是最直接、最稳定的入口。

### 2.4 选项点击与事件结束

- UI 层点击后会走 EventSynchronizer.ChooseLocalOption。
- EventOption.Chosen 触发你绑定的异步回调。
- 事件完成的标准方式是 EventModel.SetEventFinished(description)。
- 如果事件已 finished，UI 会自动显示 PROCEED。

参考：

- [st-s-2/src/Core/Nodes/Rooms/NEventRoom.cs](st-s-2/src/Core/Nodes/Rooms/NEventRoom.cs#L185)
- [st-s-2/src/Core/Events/EventOption.cs](st-s-2/src/Core/Events/EventOption.cs#L104)
- [st-s-2/src/Core/Models/EventModel.cs](st-s-2/src/Core/Models/EventModel.cs#L407)

---

## 3. 最小可用实现（MVP）

下面模板是“把某个原版事件改造成荒疫专属事件页”的最小实现。

建议新建文件：

- blight/Scripts/Events/Patches/BlightTrashHeapEventPatch.cs

示例代码：

    using HarmonyLib;
    using MegaCrit.Sts2.Core.Events;
    using MegaCrit.Sts2.Core.Localization;
    using MegaCrit.Sts2.Core.Models;
    using MegaCrit.Sts2.Core.Models.Events;
    using MegaCrit.Sts2.Core.Nodes.Rooms;
    using MegaCrit.Sts2.Core.Commands;
    using BlightMod.Core;
    using System.Reflection;

    namespace BlightMod.Events.Patches;

    [HarmonyPatch(typeof(TrashHeap), "GenerateInitialOptions")]
    public static class BlightTrashHeapEventPatch
    {
        private static readonly MethodInfo? SetEventFinishedMethod =
            AccessTools.Method(typeof(EventModel), "SetEventFinished");

        public static bool Prefix(TrashHeap __instance, ref IReadOnlyList<EventOption> __result)
        {
            if (!BlightModeManager.IsCurrentRunBlightActive())
            {
                return true;
            }

            EventOption gainGold = new EventOption(
                __instance,
                async () =>
                {
                    if (__instance.Owner == null)
                    {
                        return;
                    }

                    await PlayerCmd.GainGold(80m, __instance.Owner);
                    Finish(__instance, new LocString("relics", "BLIGHT_EVENT_TRASH_HEAP.done.gain_gold"));
                },
                new LocString("relics", "BLIGHT_EVENT_TRASH_HEAP.option.gain_gold.title"),
                new LocString("relics", "BLIGHT_EVENT_TRASH_HEAP.option.gain_gold.description"),
                "BLIGHT_EVENT_TRASH_HEAP_GAIN_GOLD",
                System.Array.Empty<MegaCrit.Sts2.Core.HoverTips.IHoverTip>());

            EventOption leave = new EventOption(
                __instance,
                () => NEventRoom.Proceed(),
                new LocString("relics", "BLIGHT_EVENT_TRASH_HEAP.option.leave.title"),
                new LocString("relics", "BLIGHT_EVENT_TRASH_HEAP.option.leave.description"),
                "BLIGHT_EVENT_TRASH_HEAP_LEAVE",
                System.Array.Empty<MegaCrit.Sts2.Core.HoverTips.IHoverTip>());

            __result = new EventOption[] { gainGold, leave };
            return false;
        }

        private static void Finish(EventModel eventModel, LocString description)
        {
            SetEventFinishedMethod?.Invoke(eventModel, new object[] { description });
        }
    }

最小本地化（放在 all.loc）：

    "BLIGHT_EVENT_TRASH_HEAP.option.gain_gold.title": "掘金",
    "BLIGHT_EVENT_TRASH_HEAP.option.gain_gold.description": "获得 [blue]80[/blue] 金币。",
    "BLIGHT_EVENT_TRASH_HEAP.option.leave.title": "离开",
    "BLIGHT_EVENT_TRASH_HEAP.option.leave.description": "不碰这些东西。",
    "BLIGHT_EVENT_TRASH_HEAP.done.gain_gold": "你从荒疫堆里翻出了可用的金币。",

为什么这里用 relics 表：

- 你当前的本地化补丁只 merge 了 relics/enchantments/modifiers/powers/cards。
- 没有 merge events 表。
- 所以最小实现直接复用 relics 表最省事。

参考：

- [blight/Scripts/Localization/Patches/ModLocalizationPatch.cs](blight/Scripts/Localization/Patches/ModLocalizationPatch.cs#L14)

---

## 4. 接口清单（开发时最常用）

### 4.1 事件模型与状态

- EventModel.GenerateInitialOptions
- EventModel.SetEventState
- EventModel.SetEventFinished
- EventModel.IsShared
- EventModel.EnterCombatWithoutExitingEvent

参考：

- [st-s-2/src/Core/Models/EventModel.cs](st-s-2/src/Core/Models/EventModel.cs#L249)
- [st-s-2/src/Core/Models/EventModel.cs](st-s-2/src/Core/Models/EventModel.cs#L437)
- [st-s-2/src/Core/Models/EventModel.cs](st-s-2/src/Core/Models/EventModel.cs#L407)
- [st-s-2/src/Core/Models/EventModel.cs](st-s-2/src/Core/Models/EventModel.cs#L463)

### 4.2 事件选项

- EventOption 构造函数（textKey 版、显式标题版）
- EventOption.WithRelic
- EventOption.ThatDoesDamage
- EventOption.ThatWontSaveToChoiceHistory
- EventOption.BeforeChosen 事件

参考：

- [st-s-2/src/Core/Events/EventOption.cs](st-s-2/src/Core/Events/EventOption.cs#L44)
- [st-s-2/src/Core/Events/EventOption.cs](st-s-2/src/Core/Events/EventOption.cs#L97)
- [st-s-2/src/Core/Events/EventOption.cs](st-s-2/src/Core/Events/EventOption.cs#L123)

### 4.3 事件池与替换

- ActModel.PullNextEvent
- Hook.ModifyNextEvent
- AbstractModel.ModifyNextEvent（可被 Modifier/Relic/Card 重写）

参考：

- [st-s-2/src/Core/Models/ActModel.cs](st-s-2/src/Core/Models/ActModel.cs#L327)
- [st-s-2/src/Core/Hooks/Hook.cs](st-s-2/src/Core/Hooks/Hook.cs#L1360)
- [st-s-2/src/Core/Models/AbstractModel.cs](st-s-2/src/Core/Models/AbstractModel.cs#L759)

### 4.4 联机同步

- EventSynchronizer（事件选项投票与同步）
- PlayerChoiceSynchronizer（卡牌/遗物选择类同步）

参考：

- [st-s-2/src/Core/Multiplayer/Game/EventSynchronizer.cs](st-s-2/src/Core/Multiplayer/Game/EventSynchronizer.cs#L47)
- [st-s-2/src/Core/GameActions/Multiplayer/PlayerChoiceSynchronizer.cs](st-s-2/src/Core/GameActions/Multiplayer/PlayerChoiceSynchronizer.cs#L13)

---

## 5. 两种实现策略（建议顺序）

## 5.1 策略 A：覆盖既有事件内容（推荐）

做法：

1. 选定一个原版事件类。
2. Patch 该类 GenerateInitialOptions。
3. 仅在荒疫模式下返回自定义选项。
4. 非荒疫模式 return true，走原版。

优点：

- 开发快。
- 风险最低。
- 不碰 ModelDb 事件注册。

适合：

- 先做玩法验证。
- 快速迭代事件文案和奖励。

## 5.2 策略 B：在事件池阶段做事件替换

做法：

- 在 Hook.ModifyNextEvent 链路替换 currentEvent。
- 常见手段是通过你自己的 ModifierModel 重写 ModifyNextEvent。

注意：

- 这条链路适合“重定向到某个已存在 EventModel”。
- 如果想真正新增全新 EventModel 类型，需要解决其 canonical/ModelDb 管理问题，复杂度明显更高。

因此建议：

- 先用策略 A 稳定内容。
- 后续再评估是否投入“全新事件模型注册”工程。

---

## 6. 联机与确定性注意事项（高优先级）

1. 事件内随机必须使用事件 RNG 或 run RNG，不能用 System.Random。

2. 选项回调里涉及玩家选择时，优先使用原版 Cmd（CardSelectCmd、RelicSelectCmd）。

3. 非共享事件不要手写自定义网络消息去同步“点了第几个选项”，EventSynchronizer 已经做了。

4. 共享事件（IsShared = true）会走投票逻辑；如果你只改普通事件，建议保持非共享，复杂度最低。

5. 事件结束必须走 SetEventFinished，避免 UI 只退出但状态没完成。

6. 不要在事件回调里直接改很多私有字段；优先命令式 API 和官方模型接口。

参考：

- [st-s-2/src/Core/Multiplayer/Game/EventSynchronizer.cs](st-s-2/src/Core/Multiplayer/Game/EventSynchronizer.cs#L188)
- [st-s-2/src/Core/Nodes/Rooms/NEventRoom.cs](st-s-2/src/Core/Nodes/Rooms/NEventRoom.cs#L198)

---

## 7. 版本兼容性注意事项（结合你仓库现状）

1. 优先 patch 稳定方法名，且在 Prefix 里做条件分支，不要全量替换。

2. 对原版私有方法调用（例如 SetEventFinished）要有空值保护和异常日志。

3. 避免和其他 custom run 起始选项冲突。你在 Neow 的处理已经是正确范式：

- 只在 Blight 模式接管。
- 检测 modifier 是否已有自定义起始选项，有则让回原版。

参考：

- [blight/Scripts/Patches/BlightNeowPatch.cs](blight/Scripts/Patches/BlightNeowPatch.cs#L11)
- [blight/Scripts/Patches/BlightNeowPatch.cs](blight/Scripts/Patches/BlightNeowPatch.cs#L53)

4. 一切事件逻辑都加模式门控：

- BlightModeManager.IsCurrentRunBlightActive()

参考：

- [blight/Scripts/Core/BlightModeManager.cs](blight/Scripts/Core/BlightModeManager.cs#L79)

---

## 8. 建议的目录组织（blight 内）

建议新增：

- blight/Scripts/Events/Patches/
- blight/Scripts/Events/Core/

建议文件：

- BlightEventGate.cs
- BlightEventFinishHelper.cs
- BlightEventLocalizationKeys.cs
- 各事件补丁文件（一个事件一个 patch 文件）

这样可维护性明显高于把事件补丁散落到 Patches 根目录。

---

## 9. 排错清单

1. 选项显示为 ERROR

- 通常是 textKey 找不到对应 title/description。
- 或者用了 textKey 构造但没给 events 表写 key。

2. 点完选项卡住

- 常见是没调用 SetEventFinished。
- 或异步回调里抛异常被吞。

3. 联机分歧

- 自定义随机源。
- 使用了本地 UI 选择而非 Cmd。
- 手动改状态没同步。

4. 启动就崩

- Harmony Patch 目标方法签名变动。
- 建议对高风险 patch 做反射探测和降级日志。

---

## 10. 你现在可以直接执行的落地步骤

1. 先选一个你最不介意替换的原版事件（建议 TrashHeap 或 WhisperingHollow）。
2. 按第 3 节模板写一个最小 patch，先做 2 个选项。
3. 在 all.loc 加 5-8 条文案 key（先放 eng 与 zhs）。
4. 单机验证：
   - 荒疫模式出现新选项。
   - 非荒疫模式仍走原版。
   - 选项执行后正常回地图。
5. 联机验证：
   - 两端点选项无分歧。
   - 涉及选择行为时使用 Cmd。

---

## 11. 补充：与当前 Blight 代码的对齐建议

你当前 Neow 自定义实现已经形成了可复用范式：

- 条件接管。
- 自定义选项工厂。
- 统一 Finish 封装。
- 同步与异常降级处理。

参考：

- [blight/Scripts/Patches/BlightNeowPatch.cs](blight/Scripts/Patches/BlightNeowPatch.cs)
- [blight/Scripts/Neow/BlightNeowOptionFactory.cs](blight/Scripts/Neow/BlightNeowOptionFactory.cs)
- [blight/Scripts/Neow/BlightNeowEffects.cs](blight/Scripts/Neow/BlightNeowEffects.cs)

建议你把“普通事件扩展”做成同样结构（Registry + Factory + Effects + Patch），这样后续从 1 个事件扩到 10 个事件时不会失控。

---

如果你准备好，我可以下一步直接在 blight/Scripts/Events 下给你落一个可编译的最小事件补丁实现（含 eng/zhs 本地化 key），你只要改数值和文案即可。