# Blight Neow 扩展指南

本文档记录 `blight` 中荒疫模式 Neow 三选一系统的实际实现方式，便于未来继续加新选项或调整现有行为。

## 1. 相关文件

- `Scripts\Patches\BlightNeowPatch.cs`
  - Harmony 接管入口。
  - 只在 `BlightModeManager.IsBlightModeActive == true` 且 `RunState.ExtraFields.StartedWithNeow == true` 时接管原版 `Neow.GenerateInitialOptions()`。

- `Scripts\Neow\BlightNeowOptionRegistry.cs`
  - 统一注册所有可抽取的 Neow 选项。
  - 在这里新增条目最合适。

- `Scripts\Neow\BlightNeowOptionFactory.cs`
  - 负责从注册表中过滤可用项、按权重随机抽取 `3` 个，并转换为 `EventOption`。

- `Scripts\Neow\BlightNeowEffects.cs`
  - 负责每个选项的实际效果实现。
  - 不建议把大量效果逻辑直接塞进 patch 或 registry。

- `Scripts\Neow\BlightNeowLocalization.cs`
  - 负责读取 Neow 文本并提供 `当前语言 -> eng -> error` 的兜底。

- `localization\eng\all.loc`
- `localization\zhs\all.loc`
  - Neow 文本所在位置。

## 2. 如何新增一个 Neow 选项

推荐按以下步骤做。

### 第一步：在 `BlightNeowEffects.cs` 新增效果方法

新增一个返回 `BlightNeowResolvedOption` 的方法，例如：

- `CreateSomeNewOption(NeowEvent neow)`

通常需要设置：

- `PreviewRelic`
  - 用于前端显示图标。
  - 现在所有选项都建议带图标，保持 UI 一致。

- `HoverTips`
  - 一般直接复用 `PreviewRelic.HoverTipsExcludingRelic`。

- `ExecuteAsync`
  - 真正的效果逻辑。
  - 结束时必须调用：
    - `Finish(neow, "your_option_id")`

### 第二步：在 `BlightNeowOptionRegistry.cs` 注册

新增一个 `BlightNeowOptionDefinition`：

- `Id`
  - 必须唯一。
  - 同时决定本地化 key。

- `Weight`
  - 权重越高越容易被抽中。

- `MinBlightAscension` / `MaxBlightAscension`
  - 可选，用于限制荒疫等级范围。

- `AllowMultiplayer`
  - 默认可为 `true`。

- `IsAvailable`
  - 用于限制条件，比如：
    - 牌组中必须有可移除牌
    - 必须至少有 2 张可变化牌

- `Resolve`
  - 指向你在 `BlightNeowEffects.cs` 中新增的方法。

### 第三步：补本地化

在 `eng` 和 `zhs` 中新增：

- `BLIGHT_NEOW.option.<id>.title`
- `BLIGHT_NEOW.option.<id>.description`
- `BLIGHT_NEOW.done.<id>.description`

例如：

- `BLIGHT_NEOW.option.some_new_option.title`
- `BLIGHT_NEOW.option.some_new_option.description`
- `BLIGHT_NEOW.done.some_new_option.description`

至少保证 `eng` 完整。

## 3. 效果实现建议

### 3.1 优先复用原版命令系统

优先用这些：

- `RelicCmd.Obtain(...)`
- `PlayerCmd.GainGold(...)`
- `CardPileCmd.AddCurseToDeck<T>(...)`
- `CardSelectCmd.FromDeckForRemoval(...)`
- `CardSelectCmd.FromDeckForTransformation(...)`
- `CardCmd.TransformToRandom(...)`
- `CreatureCmd.LoseMaxHp(...)`
- `CreatureCmd.Damage(...)`
- `CardCmd.ApplyKeyword(...)`

### 3.2 不要直接改原版代码

只能修改 `blight\` 下内容。

### 3.3 A3 逻辑不要并入 Neow

`RunStartPatch.cs` 里的 A3/A4/A5 modifier 注入应保持独立。

## 4. 当前实现约定

### 4.1 选项数量

- 当前每次从候选池里随机抽 `3` 个。

### 4.2 图标约定

- 当前所有选项都显示图标。
- 如果选项本身没有自然对应遗物，也应给一个固定预览 relic，保持 UI 统一。

### 4.3 受咒藏品的当前规则

- 获得一个随机普通遗物。
- 随机选择牌组中的一张合法牌。
- 为该牌附加一个 `稀有诅咒附魔`。
- 直接对该牌调用 `CardCmd.ApplyKeyword(card, CardKeyword.Eternal)` 添加 `Eternal`。
- 注意：这里的 `Eternal` 不是通过附魔实现的，而是直接加卡牌关键词。

## 5. 修改已有选项时的注意事项

### 5.1 如果涉及百分比生命

当前 `BlightNeowEffects.cs` 使用：

- `CalculatePercentRoundUp(value, ratio)`

规则是：

- 向上取整
- 最少 `1`

### 5.2 如果涉及随机挑牌

如果需求写的是“随机一张牌”，不要弹选择 UI，直接用 RNG 从合法候选中抽取。

### 5.3 如果涉及附魔

建议先通过：

- `BlightEnchantmentManager.GetEntries(card)`
- `BlightEnchantmentPool.TryCreateCurseFromRarity(...)`

确认候选是否可应用，再调用：

- `BlightEnchantmentManager.TryApply(...)`

## 6. 验证建议

修改后至少验证：

- `dotnet build`
- 非荒疫模式是否仍走原版 Neow
- 荒疫模式是否出现自定义 Neow 三选一
- 本地化缺失时是否回退到 `eng` / `error`
