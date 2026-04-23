# Blight 事件开发指南（仅荒疫模式触发）

本文是 blight 项目内的事件接入标准文档。后续开发按本文执行即可。

适用范围：

- 只改 blight 目录
- 不改原版代码
- 通过 Harmony + BaseLib 实现新事件
- 只在荒疫模式出现

---

## 1. 已确认的原版流程（为什么这样做）

根据解包代码，事件流关键点如下：

1. `ActModel.GenerateRooms` 会把 `AllEvents + ModelDb.AllSharedEvents` 放进房间事件池。
2. 进入事件房时，`ActModel.PullNextEvent` 会调用 `Hook.ModifyNextEvent(runState, _rooms.NextEvent)`。
3. `RoomSet.EnsureNextEventIsValid` 会依赖 `EventModel.IsAllowed(runState)` 来跳过不合法事件。

这意味着：

- 我们不需要改原版事件池。
- 只要在 Harmony 里拦截 `Hook.ModifyNextEvent`，就能把“原本抽到的事件”替换成自定义事件。
- 只要自定义事件的 `IsAllowed` 写好，就能自然融入原版过滤逻辑。

---

## 2. 与 blight 现有架构的对接点

项目内已经有荒疫模式总开关：

- `BlightModeManager.IsBlightModeActive`
- `BlightModeManager.BlightAscensionLevel`

因此“仅荒疫触发”的统一判定应该写成：

- 事件自身 `IsAllowed` 里判断一次
- 注入补丁里再判断一次（双保险）

这样在普通模式、每日、自定义普通局、联机普通局都不会污染。

---

## 3. 推荐目录结构

建议在 blight 下新增下面结构：

```
Scripts/
  Events/
    Models/
      BlightTestEvent.cs
    Patches/
      BlightEventInjectionPatch.cs
    BlightEventRoller.cs
```

说明：

- `Models`: BaseLib 事件模型（继承 `CustomEventModel`）
- `Patches`: Harmony 注入点（替换 `Hook.ModifyNextEvent` 结果）
- `BlightEventRoller`: 统一概率/权重策略，避免逻辑散在 patch 里

本项目 `harmony.PatchAll()` 已在入口执行，因此只要类上挂 `[HarmonyPatch]` 即可自动生效。

---

## 4. 最小化方案（先跑通再扩展）

这是最小工作量、稳定性最高的接入方式。先做这个。

### 4.1 新建事件模型

示例（放到 `Scripts/Events/Models/BlightTestEvent.cs`）：

```csharp
using BaseLib.Abstracts;
using BlightMod.Core;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace BlightMod.Events.Models;

public sealed class BlightTestEvent : CustomEventModel
{
    public override string? CustomInitialPortraitPath => "res://images/events/battleworn_dummy.png";

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(10m, ValueProp.Unblockable | ValueProp.Unpowered),
        new GoldVar(60)
    ];

    public override bool IsAllowed(RunState runState)
    {
        if (!BlightModeManager.IsBlightModeActive)
        {
            return false;
        }

        // 业务条件示例：所有玩家金币 >= 60
        return runState.Players.All(p => p.Gold >= DynamicVars.Gold.BaseValue);
    }

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Option(TakeDamage),
        Option(LoseGold),
    ];

    private async Task TakeDamage()
    {
        await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Owner!.Creature, DynamicVars.Damage, null, null);
        SetEventFinished(PageDescription("DONE"));
    }

    private async Task LoseGold()
    {
        await PlayerCmd.LoseGold(DynamicVars.Gold.BaseValue, Owner!, GoldLossType.Stolen);
        await RewardsCmd.OfferCustom(Owner!, [new GoldReward(30)]);
        SetEventFinished(PageDescription("DONE"));
    }
}
```

要点：

- `IsAllowed` 必须先看 `BlightModeManager.IsBlightModeActive`
- 事件逻辑内不要修改原版类源码，只用命令 API
- decimal 用 `m` 后缀（例如 `10m`）

### 4.2 新建注入补丁

示例（放到 `Scripts/Events/Patches/BlightEventInjectionPatch.cs`）：

```csharp
using BlightMod.Core;
using BlightMod.Events.Models;
using HarmonyLib;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace BlightMod.Events.Patches;

[HarmonyPatch(typeof(Hook), nameof(Hook.ModifyNextEvent))]
public static class BlightEventInjectionPatch
{
    [HarmonyPostfix]
    public static void Postfix(IRunState runState, EventModel currentEvent, ref EventModel __result)
    {
        if (!BlightModeManager.IsBlightModeActive)
        {
            return;
        }

        if (runState is not RunState state)
        {
            return;
        }

        // 最小化策略：20% 概率替换成荒疫事件
        float roll = state.Rng.Niche.NextSingle();
        if (roll >= 0.20f)
        {
            return;
        }

        // 必须用 canonical，不要 ToMutable
        EventModel blightEvent = ModelDb.Event<BlightTestEvent>();
        if (!blightEvent.IsAllowed(state))
        {
            return;
        }

        __result = blightEvent;
    }
}
```

为什么 patch 这里：

- `Hook.ModifyNextEvent` 是原版专门的事件改写钩子，兼容性最好
- 比直接 patch 各个 `ActModel` 更集中

### 4.3 加本地化键

把事件文本键放入：

- `localization/zhs/all.loc`
- `localization/eng/all.loc`
- `localization/rus/all.loc`（至少补英文兜底）

至少准备：

- 事件标题
- 初始描述
- 每个选项 title/description
- 结束页描述

---

## 5. 标准方案（多事件、可维护）

当你开始做多个荒疫事件时，按下面升级。

### 5.1 抽象一个事件抽选器

新增 `BlightEventRoller`，只做三件事：

1. 收集候选事件（canonical）
2. 过滤 `IsAllowed(runState)`
3. 用 `RunState.Rng` 按权重抽一个

建议权重维度：

- 荒疫等级（A1-A5）
- 当前 Act
- 是否多人
- 是否已访问过

### 5.2 防止连续重复

可用两种方式：

1. 利用原版 `VisitedEventIds`（简单）
2. 自己记录最近一次注入事件 ID（更精细）

如果做第 2 种，建议把状态挂在你已有的 run tag/modifier 序列化体系里，避免存档丢失。

### 5.3 与荒疫等级联动

建议约定：

- A1 起：基础荒疫事件可出现
- A3 起：高风险高收益事件池
- A5 起：极端事件池

这部分不要写死在 patch 里，放进 `BlightEventRoller`，保持注入层薄。

---

## 6. 兼容性与坑位清单

1. 不修改原版文件
- 只改 blight 目录

2. 不返回 mutable event 给房间
- 返回 canonical（`ModelDb.Event<T>()`）
- 不要在注入处 `ToMutable()`

3. Patch 目标尽量少且稳定
- 优先 `Hook.ModifyNextEvent`
- 避免 patch 多个 act 的 `AllEvents` getter

4. 双重开关检查
- patch 里检查 `IsBlightModeActive`
- event `IsAllowed` 里再检查一次

5. 多人局一致性
- 抽选只用运行内 RNG（`RunState.Rng`）
- 不用 `new Random()` 做本地随机

6. 文本与资源先补齐
- 事件键缺失会直接影响可读性

---

## 7. 一次完整接入的最短清单

1. 新建 `CustomEventModel` 事件类（含 `IsAllowed` 荒疫判断）
2. 新建 `Hook.ModifyNextEvent` 的 Harmony Postfix
3. 在 Postfix 中按概率替换 `__result`
4. 新增多语言文本键
5. `dotnet build` + 实机跑荒疫模式事件房验证

做到以上 5 步，就算“最小化方案完成”。

---

## 8. 快速验证建议

开发调试时建议：

1. 临时把注入概率调到 100%，确认流程与文本
2. 确认普通模式不会出现该事件
3. 确认联机房不会因随机源不一致导致不同步
4. 再把概率改回设计值

---

## 9. 后续扩展建议

- 做一个 `BlightEventRegistry` 集中声明所有荒疫事件和权重
- 将“可出现条件”从 patch 内移到每个事件或权重规则里
- 给每个事件写简短设计注释，便于版本迭代

以上流程可长期作为 blight 的事件接入规范。

---

## 10. 实战复盘（原始人部落事件）

本节记录一次真实接入过程里踩过的坑，后续新增事件可直接复用。

### 10.1 触发阶段限制（只在第一阶段出现）

- 需求是“仅第一阶段触发”，建议在注入 patch 里显式判断当前 act。
- 兼容写法建议：允许 `CurrentActIndex <= 1`。
    - 原因：不同构建/上下文里，第一阶段索引可能表现为 0 或 1。
- 事件自身 `IsAllowed` 仍保留业务约束，patch 做“阶段 + 模式”总开关。

### 10.2 BaseLib 自定义事件 ID 与本地化键前缀

- BaseLib 的 `CustomEventModel` 在运行时常见 ID 形式：`BLIGHTMOD-XXX`。
- 若本地化只写 `XXX.pages...`，而代码使用 `Id.Entry.pages...`，会出现键找不到。
- 推荐做法：
    1. 代码里统一做“去 mod 前缀”的本地化 key 适配（例如去掉 `BLIGHTMOD-`）。
    2. title 额外补一条别名键（`BLIGHTMOD-XXX.title`）作为兜底。

### 10.3 事件文案表必须合并 `events`

- 只合并 `cards/relics/enchantments/...` 不够；事件文本读取的是 `events` 表。
- 若未 merge 到 `events`，选项标题/描述可能为 null，触发事件构造期异常。
- 结论：本地化 patch 必须包含 `MergeTable(..., "events", ...)`。

### 10.4 事件头像资源路径

- 默认事件会按 `events/{event_id}.png` 规则查找头像。
- 自定义事件若没有对应资源，会在资源加载阶段报错并中断事件房。
- 推荐做法：
    - 显式覆盖 `CustomInitialPortraitPath` 指向一个已存在资源；
    - 或补齐对应路径的图片资源（并确保导入成功）。

### 10.5 本次编译期易错点（C#）

1. `IsAllowed` 签名
- 应使用 `public override bool IsAllowed(IRunState runState)`。

2. `RewardsCmd.OfferCustom` 参数类型
- 该 API 需要 `List<Reward>`，不是 `Reward[]`。

3. `CardCmd.TransformTo<T>` 返回值
- 返回 `CardPileAddResult?`，访问前要先判空（`HasValue`），再取 `Value.cardAdded`。

4. 缺失命名空间
- 事件里常见需要补：
    - `MegaCrit.Sts2.Core.HoverTips`（`HoverTipFactory`）
    - `MegaCrit.Sts2.Core.Nodes.CommonUi`（`CardPreviewStyle`）

### 10.6 文本可读性（分行与颜色）

- 事件文本建议主动分行（`\n`），不要把对话/结果挤在一行。
- 可用颜色标签强调收益与代价：
    - 正向收益：`[gold]` / `[blue]`
    - 代价与负面：`[red]`
- 多语言（至少 zhs/eng/rus）应同步调整排版，避免切语言后样式退化。

### 10.7 发布前检查清单（建议复制复用）

1. 仅荒疫模式触发：通过
2. 指定阶段触发：通过
3. `IsAllowed` 与 patch 双重校验：通过
4. 事件文本（events 表）完整：通过
5. 头像资源可加载：通过
6. `dotnet build` 无 error：通过
7. 实机进事件房验证（单人 + 联机主机/客机）：建议执行

---

## 11. 实战复盘（黄金回旋 + 恶魔铁匠）

本节记录本轮新增事件与注入策略调整后的结论，后续做荒疫事件可直接套用。

### 11.1 概率语义：这是“注入拦截率”，不是原版事件池权重

- 当前实现位于 `Scripts/Events/Patches/BlightEventInjectionPatch.cs`。
- `RareInjectChance = 0.04f` 表示：每次事件房有 4% 概率进入“荒疫稀有事件替换流程”。
- `InjectChance = 0.12f`（第一幕限定）表示：原始人部落在第一幕的额外注入拦截率。
- 该机制是“先抽到原版事件，再由 Postfix 覆盖 `__result`”，因此不等价于“加入原版事件池并使用原生权重”。

结论：

- 如果要“体感和原版稀有事件一致”，应进一步改成“同层替换”或统一权重管理，不建议长期把概率硬编码在 patch。

### 11.2 单局不重复：使用 `RunState.VisitedEventIds`

- 原版在 `ActModel.PullNextEvent` 里会对最终事件调用 `runState.AddVisitedEvent(eventModel)`。
- 本轮做法：注入前过滤 `state.VisitedEventIds.Contains(candidate.Id)`。
- 这样可保证每个自定义事件“本局最多出现一次”，不需要额外静态字段。

推荐实现要点：

1. 候选事件先 `IsAllowed(state)` 再判 `!state.VisitedEventIds.Contains(c.Id)`。
2. 稀有池与普通池都做相同去重，避免只有一半逻辑生效。

### 11.3 条件锁定选项：金币不足时用 `_LOCKED` 文案键

- 在 `CustomEventModel` 内，事件选项不可点的标准做法是：
    - `new EventOption(this, null, "...LOCKED")`
- 本轮“黄金回旋”中：
    - 金币 >= 99：`BUY_BLOOD`（可点击）
    - 金币 < 99：`BUY_BLOOD_LOCKED`（不可点击）

注意：

- 锁定选项需在三语本地化都补齐 `title/description`，否则会出现 `ERROR` 或显示退化。

### 11.4 事件实现细节（黄金回旋）

- 触发条件：荒疫开启 + 荒疫进阶 > 0。
- 禁止条件：任一玩家当前生命 < 10 时不允许事件注入。
- 交易行为：
    - 卖血：失去 4 最大生命，获得 99 金币，留在同页（可循环）
    - 买血：失去 99 金币，恢复 20% 最大生命，结束事件

### 11.5 本轮可复用检查项

1. 注入概率是否符合预期（拦截率 vs 权重）：已确认
2. 单局是否可能重复同一事件：已通过 `VisitedEventIds` 防重
3. 资源不足选项是否可误点：已通过 `_LOCKED` 防误触
4. 多语言键是否完整（zhs/eng/rus）：已补齐
5. `dotnet build ./blight`：通过（0 error）
