# `blight` beta_1.03 兼容记录

## 目标

本次修改的目标是：

- 让 `blight` 同时兼容 **EA** 与 **beta_1.03**。
- 不直接修改原版代码，只修改 `blight/` 下的 mod 代码。
- 尽量把 beta 差异集中隔离，方便未来继续跟进新 beta。
- 保持代码可读、可维护，避免为了快速通过编译而把兼容逻辑散落到各处。

## 本次兼容的总体策略

本次没有采用“单独开一个 beta 分支”的方式，而是采用：

- **单分支维护**
- **局部兼容层隔离**
- **业务逻辑最小改动**

原因：

- 当前 EA 与 beta_1.03 的差异还没有大到必须双分支维护。
- 大多数问题集中在少量 API 签名变化上。
- 如果现在就拆分支，后续功能修改、bug 修复、平衡调整都要双份同步，维护成本更高。

因此，本次选择在主线中加入兼容层，把“容易变的接口”收束到少数文件里。

---

## 这次实际遇到的问题

### 1. `TalkCmd.Play` 签名变化

beta_1.03 中 `TalkCmd.Play` 不再接受旧的简化调用形式。

新版签名实际为：

- `TalkCmd.Play(LocString line, Creature speaker, VfxColor vfxColor, VfxDuration duration = VfxDuration.Custom)`

而 mod 中原来仍在直接调用：

- `TalkCmd.Play(line, creature)`

这导致以下文件编译失败：

- `Scripts/AI/Bestiary/ChomperBlightAI.cs`
- `Scripts/AI/Bestiary/GremlinMercBlightAI.cs`

### 2. `NCreatureVisuals` 结构变化

旧代码直接访问：

- `visuals.Body`

beta_1.03 中 `Body` 不再可直接访问，改成通过：

- `GetCurrentBody()`

这导致以下文件编译失败：

- `Scripts/Visuals/MutantVisualShaderController.cs`

### 3. 地图进入 API 变化

`RunManager.EnterMapPointInternal(...)` 的签名发生变化。

旧逻辑调用时传入了旧参数列表，beta_1.03 下会报：

- 命名参数重复/参数顺序不匹配

受影响文件：

- `Scripts/Patches/DoubleWaveProceedPatch.cs`

### 4. 原版附魔类型变化

`Favored` 类型在当前引用的版本中不存在，导致图标 patch 编译失败。

受影响文件：

- `Scripts/Enchantments/Patches/BlightEnchantmentIconPatch.cs`

### 5. 多人开局入口变化，导致启动时 Harmony 直接失败

启动日志中最关键的错误是：

- `Undefined target method for patch method static System.Void BlightMod.Patches.StartRunLobbyBeginRunPatch::Prefix(...)`

原因是 patch 仍然补在旧方法：

- `StartRunLobby.BeginRun`

而 beta_1.03 实际多人开局入口变成了：

- `StartRunLobby.BeginRunForAllPlayers`

这类错误非常严重，因为它会让 `Harmony.PatchAll()` 在 mod 初始化阶段直接失败，导致 mod 启动报错。

这里后续又发现了一个更完整的事实：

- **EA** 使用的是 `StartRunLobby.BeginRun(...)`
- **beta_1.03** 使用的是 `StartRunLobby.BeginRunForAllPlayers(...)`

也就是说，这不是“只把旧方法改成新方法”就能彻底解决的问题，而是一个**EA / beta 方法名分叉**问题。

如果只补其中一个方法名：

- 在 beta 下能启动，但 EA 会 `Undefined target method`
- 或者在 EA 下能启动，但 beta 会 `Undefined target method`

因此这类 patch 不能再写死单个 `[HarmonyPatch(typeof(...), "固定方法名")]`，而要用运行时动态目标查找。

### 6. `RunLocation` / `VfxDuration` / `EnterMapPointInternal` 不是简单“同名不同实现”，而是编译期签名就不同

后续在切回 EA 编译时，又暴露出一组新的问题：

- `RunLocation` 在 EA 与 beta 的构造函数参数数量不同
- `VfxDuration.Custom` 只存在于 beta，不存在于 EA
- `RunManager.EnterMapPointInternal(...)` 在 EA 与 beta 的参数表不同

这说明：

- 即使代码逻辑“看起来兼容”
- 只要源码里**直接写死了 beta 新签名**
- 切回 EA 仍然会在**编译阶段**失败

这也是为什么后续又必须把这些调用改成运行时反射分派。

### 7. 联机 Overlay 同步与怪物 AI 运行期成员变更

后续运行日志中还出现了两类重要问题：

#### `ScreenStateTracker` 私有字段变化

联机日志中出现：

- `ScreenStateTracker._connectedRewardsScreen not found`

说明 beta_1.03 的 `ScreenStateTracker` 内部结构已经改动：

- 旧逻辑依赖 `_connectedRewardsScreen`
- 新版原版改成通过 `_onRewardsScreenCompleted` 回调来处理 rewards screen 同步

这类问题属于：

- **编译能过**
- **启动能过**
- 但在联机流程中运行到对应逻辑时才会炸

#### `SkulkingColony` 私有成员变化

战斗日志中出现：

- `SkulkingColony.SuperCrabDamage not found`

说明怪物私有成员名已经变化：

- 旧版：`SuperCrabDamage` / `SuperCrabRepeat` / `SuperCrabMove`
- 新版：`PiercingStabsDamage` / `PiercingStabsRepeat` / `PiercingStabsMove`

这类问题属于典型的：

- **怪物 AI 代码依赖原版私有成员名**
- 一旦原版重构命名，进入对应战斗就会 `MissingMemberException`

### 8. manifest 字段命名变化

原本 `blight.json` 使用的是：

- `has_pck`
- `has_dll`
- `affects_gameplay`

而 beta 说明中已经出现：

- `hasPck`
- `hasDll`
- `affectsGameplay`

这部分不一定立即触发编译问题，但可能影响 mod loader 正确识别 manifest。

---

## 本次修改了哪些文件

### 新增文件

#### `Scripts/Compat/BetaCompat.cs`

这是本次最重要的兼容层文件。

它的职责是把“EA 与 beta 之间容易变化的接口”集中到一个地方处理，而不是在业务代码里到处写反射和兼容判断。

目前它主要处理：

- `TalkCmd.Play` 的新旧签名差异
- `NCreatureVisuals` 的 `Body / GetCurrentBody` 差异
- 运行期读取视觉 body 节点的统一入口

这个文件的存在，是为了让未来继续兼容新 beta 时，优先只改这里，而不用全项目搜索替换业务代码。

后续这个文件又承担了更多职责，不再只是 beta 适配，而是开始真正承担 **EA + beta 双版本门面层** 的作用。

后续新增的职责包括：

- 运行时构造正确版本的 `RunLocation`
- 运行时解析 `TalkCmd.Play` 的 duration 参数类型/枚举值
- 运行时根据当前程序集签名调用 `RunManager.EnterMapPointInternal(...)`

换句话说，`BetaCompat.cs` 虽然名字里是 `Beta`，但实际已经承担了：

- **多版本运行时适配层**

未来如果继续演进，建议考虑是否重命名为更中性的：

- `GameCompat.cs`
- `Sts2Compat.cs`

以反映它已经不是“只兼容 beta”的文件。

#### `Scripts/AI/Bestiary/BlightBestiaryCompat.cs`

这是后续新增的 **怪物 AI 兼容辅助层**。

它的职责是把怪物 AI 中最常见、最脆弱的反射访问统一收口，避免每个怪物文件自己重复写一套：

- 读取 `_moveStateMachine`
- 读取 `int` / `bool` 私有属性
- 读取私有字段
- 调用原版 move 方法
- 设置私有属性

这个文件的意义很大，因为 AI 文件是当前最容易因为 beta 更新而反复炸掉的一类代码。

---

### 修改文件

#### `Scripts/AI/Bestiary/ChomperBlightAI.cs`

把：

- 直接调用 `TalkCmd.Play(...)`

改为：

- 通过 `BetaCompat.PlayTalk(...)`

#### `Scripts/AI/Bestiary/GremlinMercBlightAI.cs`

同上，统一改成走兼容层的说话接口。

#### `Scripts/Visuals/MutantVisualShaderController.cs`

把：

- 直接访问 `visuals.Body`

改为：

- `BetaCompat.GetCurrentVisualBody(visuals)`

这样可以同时兼容旧结构和新结构。

#### `Scripts/Patches/DoubleWaveProceedPatch.cs`

修复 `EnterMapPointInternal(...)` 的调用参数，适配 beta_1.03 的新签名。

这是功能性 patch，不能只改到“能编译”，还要保证第二波战斗切换逻辑不被破坏。

后续又继续修复了两点：

- `ScreenStateTracker` 不再依赖已删除的 `_connectedRewardsScreen`
- `EnterMapPointInternal(...)` 改成统一走兼容层 `BetaCompat.EnterMapPointInternalCompat(...)`

这让它从“只适配 beta”变成了“EA / beta 都能走”的调用路径。

#### `Scripts/Enchantments/Patches/BlightEnchantmentIconPatch.cs`

`Favored` 在当前版本里不存在，因此不能继续直接引用。

本次先将：

- `BLIGHT_FAVORED_ENCHANTMENT`

的图标映射回退到一个稳定存在的原版附魔图标类型，保证：

- 不阻塞编译
- 不在运行时因缺少类型直接炸掉

这属于“安全回退策略”。如果以后确认 beta 中 `Favored` 被哪个新附魔替代，可以再精确映射。

#### `Scripts/Patches/MultiplayerRunPatch.cs`

这是修启动报错最关键的文件。

一开始这里曾简单把：

- `[HarmonyPatch(typeof(StartRunLobby), "BeginRun")]`

改成：

- `[HarmonyPatch(typeof(StartRunLobby), "BeginRunForAllPlayers")]`

这样可以让 beta 启动正常，但后续发现：

- beta 可以启动
- EA 又会因为找不到 `BeginRunForAllPlayers` 而在 `PatchAll()` 阶段失败

最终正确修法是：

- 改为 `[HarmonyPatch]`
- 用 `TargetMethod()` 动态查找：
	- 优先 `BeginRunForAllPlayers`
	- 找不到则回退 `BeginRun`

这是一个典型例子：

- **不要把“版本差异”写死在 HarmonyPatch 属性字符串里**
- 应当把目标方法查找做成运行时兼容逻辑

#### `Scripts/AI/Bestiary/SkulkingColonyBlightAI.cs`

后续这个文件增加了 EA / beta 双成员名兼容：

- `SuperCrabDamage` / `PiercingStabsDamage`
- `SuperCrabRepeat` / `PiercingStabsRepeat`
- `SuperCrabMove` / `PiercingStabsMove`

这是第一次明确把“怪物私有成员改名”做成同文件内多名称回退兼容。

这类策略适合：

- 已知只是一两个成员名变化
- 业务逻辑本身没有变

如果未来类似问题越来越多，则更适合统一抽到 `BlightBestiaryCompat.cs`。

#### `Scripts/AI/Bestiary/WaterfallGiantBlightAI.cs`

后续接入 `BlightBestiaryCompat`，统一封装：

- 原始状态机读取
- 私有属性读取
- 私有属性设置
- 原版无参方法调用

#### `Scripts/AI/Bestiary/VantomBlightAI.cs`

后续接入 `BlightBestiaryCompat`，统一处理：

- 原始状态机回退
- 伤害私有属性读取
- 原版 move 方法调用

#### `Scripts/AI/Bestiary/KnowledgeDemonBlightAI.cs`

后续接入 `BlightBestiaryCompat`，统一处理：

- 原始状态机回退
- 伤害属性读取
- `_curseOfKnowledgeCounter` 私有字段读取
- 原版 move 方法调用

#### `Scripts/AI/Bestiary/FrogKnightBlightAI.cs`

后续接入 `BlightBestiaryCompat`，统一处理：

- 伤害私有属性读取
- `HasBeetleCharged` 私有 bool 属性读取
- 原版 move 方法调用

#### `blight.json`

为了同时兼容 EA 与 beta loader，本次没有直接替换旧字段，而是**同时保留新旧字段**：

- 保留：`has_pck`、`has_dll`、`affects_gameplay`
- 新增：`hasPck`、`hasDll`、`affectsGameplay`

这样做的目的是尽量降低不同 loader 分支对字段格式要求不同带来的风险。

---

## 兼容设计原则

### 原则 1：优先隔离变化点，不污染业务逻辑

像 `TalkCmd.Play`、`NCreatureVisuals` 这种明显可能继续变的接口，不应该让几十个业务文件都直接依赖。

正确做法是：

- 在 `Compat` 层做一次封装
- 业务代码只调用兼容层

这样未来变动时，只需要改少量文件。

### 原则 2：优先修“启动即炸”的问题

像 `HarmonyPatch` 找不到目标方法这种问题，会导致 mod 连初始化都过不去。

这类问题优先级最高，因为：

- 编译通过也没用
- 运行时根本不会加载成功

### 原则 3：先保守回退，再精确优化

例如 `Favored` 消失后，这次没有贸然猜测它一定对应哪个新类型，而是先回退到稳定可用图标。

这样可以先保证：

- mod 能编译
- mod 能启动
- patch 不直接崩溃

然后再在后续版本里做更精确的视觉/语义映射。

### 原则 4：单分支优先，分支化延后

目前更适合的是：

- 业务逻辑保持一套
- 兼容差异集中到 `Compat`

只有在未来出现以下情况时，才建议拆出单独 beta 适配层或条件编译层：

- 同一 API 在 EA 与 beta 的结构差异越来越大
- Harmony patch 目标方法大面积分叉
- 多个核心系统（ModManager、地图、联机、存档）同时出现不同版本实现

### 原则 5：编译兼容和运行兼容是两回事，必须分别验证

这次实际工作里，一个很重要的经验是：

- **代码能在 beta 编译通过，不代表切回 EA 还能编译**
- **代码能在 EA 与 beta 都编译通过，也不代表运行时都不报错**

因此以后一定要分别验证两层：

#### 编译层

检查的是：

- 类型是否存在
- 构造函数签名是否一致
- 方法参数表是否一致
- 枚举成员是否一致

#### 运行层

检查的是：

- `HarmonyPatch` 目标方法是否存在
- 私有字段/属性/方法名是否仍可反射访问
- 联机流程中是否命中新的内部结构变化
- 进入特定怪物战时是否触发 `MissingMemberException`

如果只做其中一层验证，很容易出现“看起来已经修好了，但换个版本/流程又炸”的假兼容。

---

## 未来更新时应该怎么做

### 先做什么

每次官方 beta 更新后，建议按下面顺序处理：

1. **先编译一次 `blight`**
2. **再看启动日志**
3. **最后进游戏验证功能**

顺序不要反。

原因：

- 编译错误说明 API/类型签名变了
- 启动日志错误说明 Harmony 目标方法或初始化流程变了
- 游戏内错误才说明业务逻辑或同步逻辑变了

### 编译失败时怎么查

优先检查这几类变化：

- 方法签名是否改了
- 属性是否被改名或隐藏
- 原版类型是否被删除、替换或移命名空间
- 构造函数参数顺序是否变了
- 枚举成员是否只存在于某个版本

优先查看：

- `beta` 的真实 `sts2.dll`
- `st-s-2/src` 或反编译结果

### 启动时报 `HarmonyException` 时怎么查

优先搜日志里的：

- `Undefined target method`
- `HarmonyException`
- `PatchAll`

然后去对应 patch 文件看：

- `[HarmonyPatch(typeof(...), "...")]`

大部分情况下，问题不是 patch 逻辑错了，而是**目标方法已经改名、改签名或被拆分**。

如果日志里是：

- `MissingFieldException`
- `MissingMemberException`
- `MissingMethodException`

则通常说明：

- 不是 Harmony 目标没找到
- 而是 mod 自己在运行时反射访问了原版内部成员，但那个成员已经改名或删除

这类问题常见于：

- 怪物 AI
- 联机屏幕同步
- 主菜单状态读取
- 奖励 / 卡牌 UI patch

### 推荐的未来更新流程

#### 第一步：找硬错误

- `dotnet build`
- 修所有 error，不急着先管 warning

#### 第二步：找启动期 patch 失效

- 打开游戏
- 查看 `log.txt` 或 `godot.log`
- 优先修 `HarmonyException`

补充：

- 如果启动能过，但流程中报错，则继续查 `MissingFieldException` / `MissingMemberException`
- 这通常意味着需要继续做“运行时成员兼容”，而不是再改 `HarmonyPatch`

#### 第三步：回归测试重点功能

建议每次都检查：

- mod 是否正常加载为 `Loaded`
- 主菜单/继续游戏
- Neow 相关逻辑
- Forge 奖励相关逻辑
- DoubleWave 相关地图推进
- 联机同步相关逻辑
- 联机 rewards / overlay / screen state
- 存档/读档相关逻辑
- 进入若干高风险怪物战（尤其是使用自定义 AI 的怪物）

#### 第四步：再考虑清理 warning

warning 不一定会立即炸，但建议持续收敛，尤其是：

- 可空引用 warning
- 反射结果未判空
- 联机同步链路中的潜在 null 问题

---

## 如果以后 beta 差异继续扩大，建议怎么重构

如果未来 beta 与 EA 差异继续扩大，推荐按下面结构进一步演进：

### 方案 A：继续强化 `Compat` 层

例如继续拆成：

- `Scripts/Compat/ModdingCompat.cs`
- `Scripts/Compat/MultiplayerCompat.cs`
- `Scripts/Compat/MapCompat.cs`
- `Scripts/Compat/UiCompat.cs`

优点：

- 仍然单分支
- 结构清晰
- 易维护

### 方案 B：引入按功能拆分的 beta 专用兼容文件

例如：

- `Scripts/Compat/Beta103/MultiplayerCompat_103.cs`
- `Scripts/Compat/Beta103/MapCompat_103.cs`

然后主业务代码只依赖一个稳定门面。

这样做的好处是：

- 未来 beta_1.04、beta_1.05 更新时，可以局部替换 compat 实现
- 不需要复制整套业务逻辑

### 方案 C：最后才考虑双分支

只有在下面情况出现时，才真的建议分支：

- EA 与 beta 使用不同的 mod 加载体系
- Harmony patch 目标大面积完全不同
- 联机/地图/存档结构差异无法再靠轻量 compat 收敛

在此之前，双分支通常不是最优解。

---

## 本次兼容后的当前状态

当前状态：

- `blight` 可以在当前处理过的 **EA** 与 **beta_1.03** 目录状态下编译
- `StartRunLobby` 的开局 patch 已改成 EA / beta 双目标动态查找
- `EnterMapPointInternal`、`RunLocation`、`TalkCmd.Play` 已改成运行时兼容分派
- 已增加基础兼容层与 AI 兼容层，用于吸收后续 API / 私有成员变化
- 仍存在一批可空引用 warning，但这些不是当前阻塞启动的硬错误

---

## 后续维护建议

### 强烈建议保留这条原则

以后凡是遇到这类变化：

- API 改签名
- 原版属性/方法改名
- 构造参数顺序变动
- 不同版本类型存在性不同

都优先考虑：

- **先加到 `Compat` 层**

而不是在业务 patch 里直接堆反射逻辑。

对于怪物 AI，再补充一条：

- 如果只是少量成员名变化，可以先在单个怪物文件内做多名称回退
- 如果已经是同一类问题反复出现，应尽快提炼到 `BlightBestiaryCompat.cs`

这样未来再遇到：

- `xxxDamage` 改名
- `xxxMove` 改名
- 状态字段名变化

就能更快批量修复，而不是每次都从头排查。

### 日志定位建议

如果未来又出现“已加载一个 mod 但报错”，优先看：

- `blight/log.txt`
- `%AppData%\SlayTheSpire2\logs\godot.log`

重点搜索：

- `HarmonyException`
- `Undefined target method`
- `TargetInvocationException`
- `PatchAll`

---

## 简短结论

这次 beta_1.03 兼容不是通过“另起一套代码”完成的，而是通过：

- 修复已变更的原版接口
- 修复失效的 Harmony 目标方法
- 增加 `Compat` 层吸收版本差异
- 在 manifest 中同时保留新旧字段

来实现 **EA 与 beta 共存兼容**。

未来如果官方继续更新，优先沿着这套思路扩展，而不是立刻分叉整个 mod 工程。
