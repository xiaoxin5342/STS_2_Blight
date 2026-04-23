# Blight 模式 Neow 三选一替换设计文档

## 1. 文档目的

本文档用于准确描述 `blight` mod 中“荒疫模式专属 Neow 开局三选一”系统的设计目标、原版链路、实现边界、推荐架构、兼容性要求、本地化兜底策略与后续实现步骤。

后续如果在其它对话中继续开发，只要引用本文档，新的 Agent 就应当能准确理解以下意图：

- 我们当前工作目录是 STS2 解包环境。
- **只能修改 `blight\` 目录下的内容**。
- **不能修改原版代码**。
- 所有对原版行为的改动都必须通过 **Harmony Patch** 完成。
- 我们要做的是：
	- 在 **荒疫模式** 下，
	- 当开局使用到了 **Neow 三选一** 时，
	- 将原版 Neow 开局选项替换为 **荒疫模式独有的开局选项**。
- **A3 的开局随机 buff / debuff 机制必须保持不变**，不能因为替换 Neow 选项而失效。

---

## 2. 当前项目上下文

### 2.1 工作区结构

- 原版解包源码主要参考目录：`st-s-2\src\`
- 原版 MegaCrit 相关目录：`st-s-2\MegaCrit\Sts2\Core\`
- 实际 mod 工程目录：`blight\`

### 2.2 开发规则

- 不允许直接改 `st-s-2` 内任何原版文件。
- 所有逻辑都应通过 `blight` 中的 C# 文件，以 Harmony patch 注入。
- 设计必须优先考虑：
	- 可读性
	- 可维护性
	- 与后续其它荒疫系统的兼容性
	- 本地化安全兜底

---

## 3. 需求定义

### 3.1 核心目标

在满足以下条件时，使用 Blight 自定义的 Neow 三选一逻辑替换原版逻辑：

1. 当前运行是 **Blight Mode**。
2. 当前开局事件是 **Neow**。
3. 当前这局 **确实走到了 Neow 开局流程**。

### 3.2 必须保持不变的内容

- `Blight A3` 的“开局随机 buff / debuff”逻辑保留当前行为。
- 非荒疫模式下，原版 Neow 逻辑完全不变。
- 若某些特殊自定义 run / modifier 已经依赖原版 `GenerateNeowOption()` 流程，需要尽量降低破坏性。

### 3.3 明确不做的事情

- 不修改原版 `Neow.cs`。
- 不在原版 `ModifierModel`、`AncientEventModel`、`RunManager` 内直接加字段或改逻辑。
- 不通过替换原版 DLL 或修改解包源码来实现功能。

---

## 4. 原版 Neow 行为分析

以下结论已基于原版源码确认。

### 4.1 关键入口文件

#### 原版文件

- `st-s-2\src\Core\Models\Events\Neow.cs`
- `st-s-2\src\Core\Models\AncientEventModel.cs`
- `st-s-2\src\Core\Models\EventModel.cs`
- `st-s-2\src\Core\Models\ModifierModel.cs`
- `st-s-2\src\Core\Runs\RunManager.cs`

### 4.2 原版 Neow 选项生成逻辑

`Neow.GenerateInitialOptions()` 的逻辑分两条分支：

#### 分支 A：普通 Neow 三选一

触发条件：

- `base.Owner.RunState.Modifiers.Count <= 0`

行为：

- 从 `CurseOptions` 中抽 1 个“代价/诅咒类”选项。
- 从 `PositiveOptions` 和若干条件选项中抽 2 个“正向”选项。
- 最终组成 3 个选项返回。

#### 分支 B：Modifier 专用 Neow 选项流

触发条件：

- `base.Owner.RunState.Modifiers.Count > 0`

行为：

- 遍历 `RunState.Modifiers`
- 调用每个 modifier 的 `GenerateNeowOption(EventModel eventModel)`
- 若返回 `Func<Task>` 非空，则包装为一个 `EventOption`
- 最终可能形成一个顺序执行的 modifier 开局流程

### 4.3 选项是如何应用的

原版 Neow 选项本质都是 `EventOption`。

#### `EventOption` 核心行为

文件：`st-s-2\src\Core\Events\EventOption.cs`

- `Chosen()` 被点击时会执行内部 `OnChosen`
- `WasChosen = true`
- 然后运行对应效果逻辑

#### Relic 类型选项

来自 `AncientEventModel.RelicOption(...)`

内部一般流程：

1. `RelicCmd.Obtain(relic, base.Owner)`
2. 设置完成页文案 key
3. 调用 `Done()`

#### Modifier 类型选项

来自 `ModifierModel.GenerateNeowOption(...)`

- 直接返回一个 `Func<Task>`
- 被 `Neow.GenerateInitialOptions()` 包装为 `EventOption`
- 点击后执行 modifier 自己定义的效果

### 4.4 历史记录如何保存

文件：`st-s-2\src\Core\Models\AncientEventModel.cs`

`Done()` 会调用 `UpdateRunHistory()`：

- 遍历 `GeneratedOptions`
- 把标题和是否被选中写入 `AncientChoices`

因此：

- **只要我们的 Blight Neow 选项最终仍然是标准 `EventOption` 列表**
- 并且仍然通过正常 `Done()` / `SetEventFinished()` 完成事件
- 原版历史记录与指标统计就会继续工作

### 4.5 Neow 开局何时触发

文件：`st-s-2\src\Core\Runs\RunManager.cs`

#### `SetStartedWithNeowFlag()`

```text
State.ExtraFields.StartedWithNeow = State.UnlockState.IsEpochRevealed<NeowEpoch>()
```

意味着：

- 是否“以 Neow 开局”由原版 `StartedWithNeow` 控制
- 我们不应该自行伪造另一套“是否走 Neow”的机制

#### `EnterAct(0)` 行为

如果：

- `currentActIndex == 0`
- 且 `State.ExtraFields.StartedWithNeow == true`

那么原版会直接进入第一格 map point 对应房间；Neow 流程作为 act0 开始的特殊事件链路已经内建。

### 4.6 A3 开局随机 buff 当前来自哪里

当前 `blight` 中已存在逻辑：

文件：`blight\Scripts\Patches\RunStartPatch.cs`

在 patch `RunState.CreateForNewRun` 时：

- 根据 `BlightAscensionLevel`
- 从 `BlightModifierPool` 中抽取 A3/A4/A5 开局 modifier
- 加入 `modifiers`

这意味着：

- 你现在的 A3 开局随机效果并不是 Neow 选项的一部分
- 而是 run 创建时就已经注入的全局 modifier

这条逻辑必须保留。

---

## 5. 当前已有兼容补丁的作用与问题

文件：`blight\Scripts\Patches\RunStartPatch.cs`

目前存在：

- `BlightNeowOptionsCompatPatch`

它的做法是：

- 在 `Neow.GenerateInitialOptions()` 前缀里
- 如果是纯 Blight modifier 运行
- 临时把 `RunState.Modifiers` 设为空数组
- 让原版误以为 `Modifiers.Count == 0`
- 从而继续显示原版 Neow 三选一

### 5.1 这个补丁为什么存在

因为原版只要 `Modifiers.Count > 0`，就不会显示普通 Neow 三选一。

而 Blight 又需要在开局提前注入 modifier，导致会错误进入原版“modifier 开局选项流”。

### 5.2 为什么后续不应继续沿用它

这个补丁适合“保留原版三选一”的兼容场景，但不适合“完全替换为 Blight 专属三选一”。

原因：

1. 语义不清晰：
	 - 它是“伪装成没有 modifier”，而不是“明确接管 Neow 逻辑”。
2. 可维护性一般：
	 - 以后要再区分多个 Blight Neow 方案时，会越来越难读。
3. 与其它 mod 交互较脆弱：
	 - 临时改 `RunState.Modifiers` 有副作用风险。
4. 不利于后续扩展：
	 - 比如以后想做不同 A 阶层不同 Neow 池、多人差异、动态权重等。

### 5.3 结论

后续正式实现时，应当：

- **移除或停用这段“临时隐藏 modifiers”的兼容逻辑**
- 改为对 `Neow.GenerateInitialOptions()` 做**真正的接管式 patch**

---

## 6. 推荐实现方案

## 6.1 总体原则

实现方式应为：

- 仅 patch 原版入口
- 在 Blight 条件满足时完全接管选项生成
- 返回标准 `EventOption` 列表
- 选项效果尽可能复用原版命令系统

### 6.2 推荐 patch 点

#### 主 patch 点

- `Neow.GenerateInitialOptions()`

#### 推荐 patch 形式

- Harmony `Prefix`
- 在满足 Blight 条件时：
	- 计算并返回自定义 `IReadOnlyList<EventOption>`
	- `return false`
- 在不满足条件时：
	- `return true`
	- 放行原版

### 6.3 为什么选这个 patch 点

优点：

1. 最接近原版“Neow 三选一生成”的源头。
2. 不需要修改 run 创建、地图生成、事件房间进入等其它流程。
3. 生成结果仍是原版 `EventOption`，可最大程度复用原版 UI 与历史记录。
4. 可读性高：后续任何人看到 patch 就能理解“Blight 在这里接管 Neow”。

---

## 7. 行为边界定义

### 7.1 应当接管的场景

应接管 Blight Neow 的条件建议为：

1. `BlightModeManager.IsBlightModeActive == true`
2. `__instance != null`
3. `__instance.Owner?.RunState != null`
4. 当前事件确实是 `Neow`
5. 当前局是 `StartedWithNeow == true` 的正常 Neow 开局

### 7.2 不应接管的场景

以下任一情况应放行原版：

- 非 Blight 模式
- 非 Neow 事件
- `Owner` / `RunState` 缺失
- 某些调试 / 特殊流程不满足正常 Neow 开局条件

### 7.3 A3 随机 modifier 的处理原则

必须保持：

- `RunStartPatch` 中对 `RunState.CreateForNewRun` 的 modifier 注入逻辑不变
- 也就是说：
	- Blight A3 的随机 debuff 仍然在 run 创建时进场
	- 不是 Neow 选项的一部分

**重要结论**：

Blight Neow 替换的是“开局三选一的界面与奖励逻辑”，
**不是**“Blight A3 随机 modifier”本身。

---

## 8. 推荐代码组织

建议新增以下结构：

### 8.1 Patch 层

文件建议：

- `blight\Scripts\Patches\BlightNeowPatch.cs`

职责：

- 判断是否应由 Blight 接管 Neow
- 调用工厂生成选项
- 将结果写入 `__result`
- `return false`

### 8.2 选项定义层

文件建议：

- `blight\Scripts\Neow\BlightNeowOptionDefinition.cs`
- `blight\Scripts\Neow\BlightNeowOptionRegistry.cs`

职责：

- 定义每个选项的：
	- Id
	- title key
	- description key
	- 效果实现委托
	- 是否可出现在某个 ascension
	- 是否允许多人模式
	- 是否需要额外 hover tip

这样后面要改池子、改权重、改条件时，不用直接翻 patch。

### 8.3 选项工厂层

文件建议：

- `blight\Scripts\Neow\BlightNeowOptionFactory.cs`

职责：

- 根据当前 run 状态生成最终 3 个 `EventOption`
- 负责抽取、去重、冲突过滤、按顺序返回

### 8.4 效果执行层

文件建议：

- `blight\Scripts\Neow\BlightNeowEffects.cs`

职责：

- 只负责实际效果逻辑
- 例如：加 relic、加卡、回血、减血、加金币、移牌、选牌等

好处：

- 不把所有逻辑堆在 patch 里
- 单独测试更方便
- 后续添加新选项更容易

### 8.5 本地化辅助层

可复用现有：

- `blight\Scripts\Localization\BlightLocalization.cs`

但建议新增轻量 helper：

- `blight\Scripts\Neow\BlightNeowLocalization.cs`

职责：

- 提供 Neow 文本专用的安全读取封装

---

## 9. 本地化设计要求

本节非常重要，后续实现必须遵守。

### 9.1 目标

无论本地化是否缺失，都不能因为 Neow 文本问题导致：

- 空引用
- `LocException`
- UI 崩溃
- 事件卡死

### 9.2 兜底顺序

必须采用如下兜底链：

1. 当前语言文本
2. 英文 `eng`
3. 固定兜底字符串，例如：`error`

注意：

- 用户原话里写的是 `eorro`，实际实现建议统一用 `error`。
- 目的不是展示漂亮文本，而是**确保绝不因缺文本崩溃**。

### 9.3 当前项目已有的本地化能力

文件：`blight\Scripts\Localization\BlightLocalization.cs`

当前 `GetText(string key)` 已经实现：

1. 当前语言 pack
2. `eng` pack
3. `MissingLocalizationFallback`

当前 fallback 常量为：

- `error本地化错误`

### 9.4 对后续实现的建议

Neow 新选项不要只依赖裸 `LocString`，建议使用“安全包装”：

#### 推荐原则

- 若可安全构造 `LocString` 且 key 一定已被 merged 到表中，可继续用 `LocString`
- 若 key 可能缺失，应用 **BlightLocalization.GetText(key)** 先拿到安全字符串

#### 推荐做法

为 Blight Neow 的 title / description 提供一个 helper：

- 先尝试 mod localization key
- 不存在则读英文
- 再不存在则返回 `error`

### 9.5 推荐 key 规范

建议使用统一命名空间：

- `BLIGHT_NEOW.option.<id>.title`
- `BLIGHT_NEOW.option.<id>.description`
- `BLIGHT_NEOW.done.<id>.description`
- `BLIGHT_NEOW.shared.title`
- `BLIGHT_NEOW.shared.description`

例如：

- `BLIGHT_NEOW.option.curse_gold.title`
- `BLIGHT_NEOW.option.curse_gold.description`

好处：

- 后续搜索方便
- 一眼可看出属于 Blight Neow 系统

---

## 10. 选项效果实现原则

### 10.1 尽量复用原版命令系统

优先使用原版命令/API，而不是直接改字段。

推荐优先级：

1. `RelicCmd.Obtain(...)`
2. `CardPileCmd.Add(...)`
3. `CreatureCmd.Heal(...)`
4. 原版已存在的奖励/选择命令
5. 最后才考虑直接改运行时数据

### 10.2 原则原因

这样做的好处：

- 更符合原版事件的执行模式
- 更容易触发必要的动画、回调、后处理
- 与多人同步、存档、历史记录更兼容

### 10.3 对 Model 创建的注意事项

根据当前用户记忆中的经验：

- **不要直接 `new` 任意 Model（Modifier / Enchantment 等）**
- 优先通过：
	- `ModelDb.<Category<T>>().ToMutable()`

这样能避免类似 `DuplicateModelException` 一类问题。

---

## 11. 与现有 Blight 系统的兼容性要求

### 11.1 与 `BlightModeManager` 的兼容

需要复用：

- `BlightModeManager.IsBlightModeActive`
- `BlightModeManager.BlightAscensionLevel`

不要再创建第二套“是否是 Blight 模式”的判断源。

### 11.2 与 `RunStartPatch` 的兼容

必须保留：

- `BlightRunTagModifier` 注入逻辑
- A3/A4/A5 modifier 抽取逻辑

可修改项：

- 当前 `BlightNeowOptionsCompatPatch` 这段“隐藏 modifiers”逻辑，后续应停用或移除

### 11.3 与原版 Ancient 历史记录的兼容

必须确保：

- 返回的是标准 `EventOption`
- 最终通过原版事件完成流程结束

这样：

- `AncientChoices`
- `RunMetrics`
- `PlayerMapPointHistoryEntry`

都能继续正常记录。

### 11.4 与多人模式的兼容

设计时需要考虑：

- 若某些 Neow 选项只适合单人，需要在 definition 层限制可用性
- 若效果涉及所有玩家，应明确写在定义里
- 若效果只对本地玩家生效，需确认是否符合 STS2 原版事件同步语义

后续实现时，优先选“天然易同步”的效果。

---

## 12. 推荐的抽象设计

以下是推荐的数据结构思路。

## 12.1 `BlightNeowOptionDefinition`

建议字段：

- `string Id`
- `string TitleKey`
- `string DescriptionKey`
- `Func<Neow, Task> ExecuteAsync`
- `Func<Neow, bool>? IsAvailable`
- `int MinBlightAscension`
- `int MaxBlightAscension`
- `bool AllowMultiplayer`
- `int Weight`

### 12.2 `BlightNeowOptionFactory`

建议职责：

1. 收集所有定义
2. 过滤不可用项
3. 根据权重 / 条件抽取 3 项
4. 转换成 `EventOption`

### 12.3 `BlightNeowEffects`

建议一项效果一个方法，例如：

- `GainGoldAndCurseAsync(Neow neow)`
- `TransformCardsAsync(Neow neow)`
- `GainRelicLoseMaxHpAsync(Neow neow)`

避免把大段匿名 lambda 直接写进 patch 或 registry。

---

## 13. 推荐实现流程

后续实际编码时，建议按下面顺序做。

### 第一步：补丁接管

新增：

- `blight\Scripts\Patches\BlightNeowPatch.cs`

实现：

- Prefix patch `Neow.GenerateInitialOptions`
- 如果不是 Blight 模式，直接放行
- 如果是 Blight 模式，调用 `BlightNeowOptionFactory.CreateOptions(__instance)`
- `__result = ...`
- `return false`

### 第二步：关闭旧兼容补丁

处理 `RunStartPatch.cs` 中的：

- `BlightNeowOptionsCompatPatch`

建议：

- 删除
或
- 临时保留文件但让其永远不生效，并加注释说明已由新 patch 取代

### 第三步：加入本地化 key

修改：

- `blight\localization\eng\all.loc`
- `blight\localization\zhs\all.loc`
- 若有需要再补 `rus`

至少保证：

- `eng` 一定完整
- `zhs` 可逐步补
- 缺失语言能回落到 `eng`

### 第四步：实现 3~N 个可选项定义

先实现最基础且同步简单的效果。

优先建议：

- 给 relic
- 给 gold
- 给 card
- 减 max hp / 当前 hp
- 加 curse

### 第五步：验证

需要验证：

- 非 Blight 模式：原版 Neow 正常
- Blight 模式：出现 Blight Neow 三选一
- A3 随机 modifier 仍然保留
- 历史记录正常
- 没有本地化时不崩溃

---

## 14. 建议的文档化约定

为了便于其它对话继续工作，后续编码时请保持以下约定：

### 14.1 文件命名统一

- `BlightNeowPatch`
- `BlightNeowOptionFactory`
- `BlightNeowOptionDefinition`
- `BlightNeowEffects`
- `BlightNeowLocalization`

### 14.2 注释重点

只在以下地方加简短注释：

- 为什么 patch 点选 `GenerateInitialOptions`
- 为什么 A3 modifier 不应并入 Neow 选项
- 为什么需要本地化兜底

不要在每个小函数里加噪音注释。

### 14.3 文本 key 统一前缀

- `BLIGHT_NEOW.`

这样后续任何对话都能快速 grep 到所有相关内容。

---

## 15. 后续实现时必须遵守的约束摘要

这是给后续 Agent 的最短执行摘要。

### 15.1 修改范围

- **只改 `blight\`**
- 不改原版 `st-s-2\` 文件

### 15.2 技术手段

- 必须通过 Harmony patch 实现

### 15.3 实现目标

- 荒疫模式下，用 Blight 自定义 Neow 三选一替换原版 Neow 三选一

### 15.4 不可破坏点

- A3 开局随机 modifier 保持当前逻辑
- 非 Blight 模式保持原版

### 15.5 关键 patch 点

- `Neow.GenerateInitialOptions()`

### 15.6 本地化兜底

- 当前语言 → `eng` → `error`

### 15.7 架构建议

- Patch 层
- Definition / Registry 层
- Factory 层
- Effects 层
- Localization helper 层

---

## 16. 最终结论

对这个需求，**最合理、最稳、最易维护的方案**是：

- 保留 `RunStartPatch` 里 Blight A3/A4/A5 modifier 的注入逻辑
- 停止使用“临时隐藏 modifiers 以显示原版 Neow”的兼容方案
- 改为在 `Neow.GenerateInitialOptions()` 上做一个明确的 Blight 接管 patch
- 由 `blight` 自己生成标准 `EventOption` 三选一
- 效果尽量走原版命令系统
- 本地化严格采用“当前语言 → 英文 → error”的安全兜底

这套方案在以下方面最优：

- 可读性
- 可维护性
- 和现有 Blight 系统兼容
- 不破坏 A3 逻辑
- 不改原版代码
- 便于以后继续扩展更多 Blight Neow 选项池

---

## 17. 给后续对话可直接复用的简述提示词

如果后续要继续开发，可以直接向 Agent 提供下面这段摘要：

```text
我们在 STS2 解包环境下做 mod，只能修改 blight 目录，不能改原版，必须用 Harmony patch。请根据 blight/BLight_Neow_Replacement_Design.md 实现荒疫模式专属 Neow 三选一替换：仅在 Blight Mode 且正常走到 Neow 开局时，用 Blight 自定义选项替换原版 Neow 三选一；A3 开局随机 modifier 保持现有 RunStartPatch 逻辑不变；本地化必须按 当前语言 -> eng -> error 兜底，避免缺文本卡死。优先 patch Neow.GenerateInitialOptions()，并把代码组织成 Patch / OptionFactory / OptionDefinition / Effects / Localization helper。
```
