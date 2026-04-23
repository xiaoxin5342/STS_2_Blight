# 08 Enchantment File Map

本文档专门说明 `blight` 里所有“与附魔系统相关的文件”分别负责什么、彼此如何协作，以及后续排查问题时应该先看哪一层。

适用目标：

1. 快速理解附魔系统目录结构。
2. 知道一个改动应该落在哪类文件。
3. 出问题时能快速定位到对应层。

---

## 1. 总体结构

当前附魔系统主要分成 7 层：

1. **接口与基础数据层**：定义附魔需要的公共协议和数据结构。
2. **附魔实现层**：每个具体附魔的效果逻辑。
3. **注册与池层**：决定附魔进哪些池、什么稀有度、默认数值是多少。
4. **应用与运行时层**：真正把附魔挂到卡上，并处理复合附魔与同步。
5. **保存与恢复层**：保证复合附魔在升级、读档、刷新后不丢。
6. **UI 展示层**：控制标签、图标、标题、显示数字。
7. **Harmony Patch 接入层**：把附魔系统接进原版奖励、商店、命令、卡牌 UI 等流程。

可以把它理解成下面这条链：

`具体附魔类 -> 注册表定义 -> 候选池 -> 管理器应用 -> 复合附魔持久化 -> UI 渲染 -> Harmony 接入原版流程`

---

## 2. 目录分工

### 2.1 `Scripts/Enchantments/Interfaces`

#### `IBlightEnchantment.cs`

作用：

1. 定义 `Blight` 自定义附魔的统一能力接口。
2. 当前只有一个核心方法：`CanApplyTo(CardModel card)`。

意义：

1. 原版很多附魔只提供 `CanEnchantCardType(...)`，这只够做“类型粗筛”。
2. `IBlightEnchantment` 让 mod 自己补上“能不能附到这张具体卡”的业务判定。
3. `BlightEnchantmentPool`、`BlightEnchantmentManager`、UI 等都会优先识别它。

什么时候看它：

1. 新增附魔时。
2. 某个附魔明明类型匹配却仍无法附上时。

---

### 2.2 `Scripts/Enchantments/Enums`

#### `BlightEnchantmentRarity.cs`

作用：

1. 定义附魔稀有度枚举。
2. 当前包含：`Common / Uncommon / Rare / Negative / UltraRare`。

意义：

1. 奖励池 roll、锻造档位、UI 颜色、负面附魔判断都依赖它。
2. `Negative` 不是普通 rarity 变体，而是诅咒层语义。

什么时候看它：

1. 调整附魔掉落分层时。
2. 做 rarity 对应 UI 或锻造表现时。

---

### 2.3 `Scripts/Enchantments/Data`

这一层是“附魔元数据与持久条目结构”。

#### `BlightEnchantmentPoolType.cs`

作用：

1. 定义附魔属于哪个候选池。
2. 当前是位标记：`CardReward / Forge / Curse / Shared`。

意义：

1. 一个附魔能不能出现在奖励、锻造、变异诅咒，不是写死在附魔类里，而是通过这个枚举组合控制。

#### `BlightEnchantmentDefinition.cs`

作用：

1. 描述一个附魔在某个 rarity 档位下的完整定义。
2. 包含 `ModelId`、`Rarity`、`Pools`、`DefaultAmount`、`DisplayAmount`、重复规则等。

意义：

1. 这是注册表真正存放的配置对象。
2. 一个附魔类可以对应多条 definition，比如 Common / Uncommon / Rare 三档。

什么时候看它：

1. 你发现“同一个附魔类在不同档位数值不一样”时。
2. 你想控制重复数、默认层数、显示层数时。

#### `BlightEnchantmentEntry.cs`

作用：

1. 表示复合附魔里的一个实际子条目。
2. 保存 `EnchantmentId / Amount / Rarity / IsNegative`。

意义：

1. `BlightCompositeEnchantment` 真正持久化保存的是它，而不是 runtime 子附魔实例。
2. 读档、升级保留、奖励叠层、禁用状态恢复，都是围绕它展开。

什么时候看它：

1. 多重附魔数据异常时。
2. 附魔条目数量、顺序、amount 持久化有问题时。

---

### 2.4 `Scripts/Enchantments/CustomEnchantments`

这一层是“每个具体附魔效果类”。

典型文件：

1. `BlightSharpEnchantment.cs`
2. `BlightBlockEnchantment.cs`
3. `BlightGoopyEnchantment.cs`
4. `BlightInstinctEnchantment.cs`
5. `BlightMomentumEnchantment.cs`
6. `BlightSwiftEnchantment.cs`
7. `BlightSoulsPowerEnchantment.cs`
8. `BlightRoyallyApprovedEnchantment.cs`

作用：

1. 写具体附魔效果逻辑。
2. 决定数值如何改伤害、格挡、抽牌、费用、关键词等。
3. 决定 `CanApplyTo(...)`。
4. 有些附魔还会在 `OnPlay`、`AfterCardPlayed`、`ModifyCard()` 中写副作用。

要点：

1. 现在推荐“一个效果一个类”。
2. 同一效果不同档位通常不再拆多个 `.cs`，而是由注册表决定 `Amount`。
3. 目录里很多 `...1Enchantment.cs.uid`、`...2Enchantment.cs.uid` 只是旧 Godot 资源残留，不代表当前仍保留对应 C# 实现。

什么时候看它：

1. 某个具体附魔效果不正确时。
2. 某个附魔能挂上但逻辑没触发时。
3. 要新增一个附魔时。

---

### 2.5 `Scripts/Enchantments/Core`

这是附魔系统真正的核心层。

#### `BlightEnchantmentRegistry.cs`

作用：

1. 集中注册所有附魔 definition。
2. 决定每个附魔属于哪个 rarity、哪个池、默认 amount、显示 amount、是否可重复。

它是：

1. 附魔元数据总表。
2. 候选池构建的源头。
3. 单类多档位的实现基础。

问题定位：

1. 某附魔不出现在奖励/锻造里。
2. 同类附魔掉落档位不对。
3. 默认 amount 错误。
4. 重复限制不生效。

#### `BlightEnchantmentPool.cs`

作用：

1. 从注册表生成 `CardReward / Forge / Curse` 候选池。
2. 负责 rarity roll。
3. 负责从候选池里筛掉当前不能附的附魔。
4. 负责创建正确 amount 的 runtime 附魔实例。

它解决的是：

1. “这次应该掉什么档位？”
2. “这一档里有哪些附魔可选？”
3. “这张卡现在还能附哪个？”

问题定位：

1. 奖励稀有度分布异常。
2. 锻造某档位根本抽不到候选。
3. 某附魔一直被误判为不可附。

#### `BlightEnchantmentManager.cs`

作用：

1. 统一附魔应用入口。
2. 处理单附魔转复合附魔。
3. 负责追加新 entry。
4. 负责在复合附魔路径里补执行卡面副作用。
5. 负责卡牌奖励随机附魔、锻造附魔、变异诅咒附魔等高层入口。

它相当于：

1. “附魔系统总调度器”。
2. “池层”和“卡牌实际数据层”之间的桥梁。

问题定位：

1. 明明抽到了附魔，但没有真正挂上。
2. 单附魔转复合附魔时行为异常。
3. 追加 entry 后卡面不更新。
4. 变异诅咒注入异常。

#### `BlightCompositeEnchantmentSaveExtension.cs`

作用：

1. 处理复合附魔的保存/恢复扩展。
2. 让读档后能把复合附魔重新挂回卡上。
3. 恢复后补执行 entry 对应的卡面副作用。

问题定位：

1. 存档再读档后多重附魔丢失。
2. 读档后 entry 还在，但关键词/费用/效果没恢复。

#### `BlightEnchantmentRuntimeHelper.cs`

作用：

1. 提供复合附魔环境下的通用工具。
2. 枚举卡上的所有附魔。
3. 查找特定附魔是否存在。
4. 同步永久变化到 `DeckVersion`。
5. 触发附魔变更通知。

问题定位：

1. 需要安全判断“这张卡是否已有某附魔”。
2. 永久成长附魔没有正确同步到牌库版本。

#### `BlightEnchantmentUiRenderer.cs`

作用：

1. 负责附魔标签 UI 的真正渲染。
2. 单附魔时渲染基础标签。
3. 复合附魔时复制 tab，生成多层标签。
4. 处理 rarity 颜色、数字显示、disabled 灰化。

问题定位：

1. 左侧标签没显示。
2. 多附魔标签数量不对。
3. disabled 后标签没变灰。
4. 图标或数字显示异常。

#### `BlightDeckSanitizer.cs`

作用：

1. 用于整理 / 清洗牌库里附魔相关异常状态。
2. 常用于防止错误数据在持久层持续污染。

什么时候看它：

1. 怀疑某些旧版本遗留数据导致牌库状态异常时。
2. 做兼容迁移时。

---

### 2.6 `Scripts/Enchantments/Models`

#### `BlightCompositeEnchantment.cs`

作用：

1. 多重附魔真正的容器模型。
2. 持有 `Entries`。
3. 运行时构建子附魔。
4. 序列化 entry 与 disabled 索引。
5. 在多个回调后把 runtime 状态回写到持久 entry。

它是整套系统的核心事实来源：

1. 卡上挂多重附魔时，真正挂上的就是它。
2. 子附魔实例只是它临时生成出来的运行时视图。

问题定位：

1. 多重附魔数量不对。
2. amount 丢失。
3. disabled 状态丢失。
4. 运行时回调后状态没有持久化。

---

### 2.7 `Scripts/Enchantments/Patches`

这一层负责把附魔系统接入原版流程。

#### `CardCmdEnchantPatch.cs`

作用：

1. Patch 原版 `CardCmd.Enchant(...)`。
2. 在 `Blight` 模式下，把原版单附魔命令重定向到 `BlightEnchantmentManager.TryApply(...)`。
3. 让原版“附魔一张卡”的入口也兼容复合附魔。

什么时候看它：

1. 原版命令链导致多附魔失效时。
2. 某些系统调用 `CardCmd.Enchant` 后没有走进复合附魔逻辑时。

#### `CardCmdUpgradePreserveCompositePatch.cs`

作用：

1. Patch 原版升级流程。
2. 在升级前暂存复合附魔 entry。
3. 升级后把复合附魔重新挂回去。

什么时候看它：

1. 卡升级后多重附魔丢失时。
2. 升级后只剩一个附魔或直接清空时。

#### `CardRewardPopulatePatch.cs`

作用：

1. Patch 卡牌奖励生成。
2. 按战斗类型决定目标正面层数与负面层数。
3. 批量把奖励卡附上应有层数。

什么时候看它：

1. 普通/精英/变异奖励层数不对。
2. 某张奖励卡只附了一层，本应两层。
3. 负面层没有挂上。

#### `MerchantCardEnchantPatch.cs`

作用：

1. 处理商店卡牌与附魔系统的接入。
2. 保证商店相关流程下附魔状态正确生成或显示。

什么时候看它：

1. 商店出现的卡与附魔交互异常时。

#### `NCardEnchantmentVisualPatch.cs`

作用：

1. Patch `NCard.UpdateEnchantmentVisuals`。
2. 在原版刷新卡牌附魔显示后，调用 `BlightEnchantmentUiRenderer.RenderTabs(...)`。

什么时候看它：

1. 数据正确但 UI 没刷新时。
2. 多附魔标签只显示原版单标签时。

#### `BlightEnchantmentIconPatch.cs`

作用：

1. 负责附魔图标映射。
2. 可把附魔映射到原版 power 图标，或使用自定义图标路径。

什么时候看它：

1. 图标缺失。
2. 图标映射错到别的效果。

#### `BlightEnchantmentTitlePatch.cs`

作用：

1. Patch `EnchantmentModel.Title`。
2. 根据 definition 的 `DisplayAmount` 给标题追加层数字样式。

什么时候看它：

1. 标题没带层数。
2. 标题数字不对。

#### `NCardPoolCleanupPatch.cs`

作用：

1. 清理卡牌节点池中注入过的附魔 tab 或附着 UI。
2. 防止对象池复用时把旧的附魔视觉残留到新卡上。

什么时候看它：

1. 卡牌 UI 出现“上一张卡的附魔标签残留”时。

#### `RewardGenerationContext.cs`

作用：

1. 保存奖励生成上下文信息，例如当前奖励是否来自精英、是否变异。
2. 让奖励附魔 patch 能在实际生成卡时拿到上下文。

什么时候看它：

1. 奖励附魔层数和房间类型不匹配时。

---

## 3. 这些文件之间的关系

### 3.1 从“新增一个附魔”角度看

你新增一个附魔时，通常会碰到这些文件：

1. `CustomEnchantments/YourEnchant.cs`
2. `Interfaces/IBlightEnchantment.cs`
3. `Core/BlightEnchantmentRegistry.cs`
4. `Patches/BlightEnchantmentIconPatch.cs`
5. `localization/*/all.json`
6. 视情况：`Core/BlightEnchantmentUiRenderer.cs`

顺序通常是：

1. 写附魔类。
2. 在注册表里定义 rarity / pool / amount。
3. 补图标。
4. 补本地化。
5. 如果是特殊视觉，再看 UI 层。

### 3.2 从“奖励给卡附魔”角度看

链路是：

1. `RewardGenerationContext.cs`
2. `CardRewardPopulatePatch.cs`
3. `BlightEnchantmentManager.cs`
4. `BlightEnchantmentPool.cs`
5. `BlightEnchantmentRegistry.cs`
6. `BlightCompositeEnchantment.cs`
7. `BlightEnchantmentUiRenderer.cs`

可以理解为：

1. Patch 决定“要附几层”。
2. Pool 决定“从哪档里抽谁”。
3. Registry 决定“每个附魔的配置是什么”。
4. Manager 决定“怎么挂到卡上”。
5. Composite 决定“怎么持久保存多层”。
6. UI 决定“怎么显示给玩家看”。

### 3.3 从“锻造给卡附魔”角度看

锻造虽然文件在 `Rewards/ForgeOptions`，但附魔部分仍依赖同一套核心：

1. `Rewards/ForgeOptions/ForgeOptionPool.cs`
2. `Rewards/ForgeOptions/ForgeOptionAddEnchant.cs`
3. `Enchantments/Core/BlightEnchantmentPool.cs`
4. `Enchantments/Core/BlightEnchantmentManager.cs`
5. `Enchantments/Models/BlightCompositeEnchantment.cs`

也就是说：

1. 锻造负责“给出选项”。
2. 附魔核心层负责“判断能不能附、以及实际怎么附”。

### 3.4 从“读档恢复”角度看

关键链路：

1. `BlightCompositeEnchantment.cs`
2. `BlightCompositeEnchantmentSaveExtension.cs`
3. `BlightEnchantmentRuntimeHelper.cs`
4. 具体 `CustomEnchantments/*.cs`

逻辑是：

1. `Composite` 保存 entry 数据。
2. Save extension 负责重新装回。
3. runtime helper / 外层逻辑辅助恢复和同步。
4. 各具体附魔必须支持被重新构建与重放。

---

## 4. 出问题时先看哪一层

### 4.1 抽不到某个附魔

优先看：

1. `BlightEnchantmentRegistry.cs`
2. `BlightEnchantmentPool.cs`

### 4.2 某个附魔能抽到，但附不上卡

优先看：

1. `CustomEnchantments/<YourEnchant>.cs`
2. `IBlightEnchantment.cs`
3. `BlightEnchantmentPool.cs`
4. `BlightEnchantmentManager.cs`

### 4.3 附上了，但卡面没变化

优先看：

1. `CustomEnchantments/<YourEnchant>.cs`
2. `BlightEnchantmentManager.cs`
3. `BlightCompositeEnchantmentSaveExtension.cs`

### 4.4 多重附魔状态丢失

优先看：

1. `BlightCompositeEnchantment.cs`
2. `BlightEnchantmentRuntimeHelper.cs`
3. `CardCmdUpgradePreserveCompositePatch.cs`
4. `BlightCompositeEnchantmentSaveExtension.cs`

### 4.5 标签 / 图标 / 数字显示不对

优先看：

1. `BlightEnchantmentUiRenderer.cs`
2. `NCardEnchantmentVisualPatch.cs`
3. `BlightEnchantmentIconPatch.cs`
4. `BlightEnchantmentTitlePatch.cs`
5. `NCardPoolCleanupPatch.cs`

### 4.6 奖励层数不对

优先看：

1. `RewardGenerationContext.cs`
2. `CardRewardPopulatePatch.cs`
3. `BlightEnchantmentManager.cs`

### 4.7 锻造选项异常

优先看：

1. `Rewards/ForgeOptions/ForgeOptionPool.cs`
2. `Rewards/ForgeOptions/ForgeOptionAddEnchant.cs`
3. `BlightEnchantmentPool.cs`
4. `BlightEnchantmentManager.cs`

---

## 5. 后续参考建议

如果以后你只想快速定位，建议记住这几个“第一入口”：

1. **定义看**：`Scripts/Enchantments/Core/BlightEnchantmentRegistry.cs`
2. **掉落看**：`Scripts/Enchantments/Core/BlightEnchantmentPool.cs`
3. **应用看**：`Scripts/Enchantments/Core/BlightEnchantmentManager.cs`
4. **多附魔本体看**：`Scripts/Enchantments/Models/BlightCompositeEnchantment.cs`
5. **读档恢复看**：`Scripts/Enchantments/Core/BlightCompositeEnchantmentSaveExtension.cs`
6. **UI 看**：`Scripts/Enchantments/Core/BlightEnchantmentUiRenderer.cs`
7. **奖励入口看**：`Scripts/Enchantments/Patches/CardRewardPopulatePatch.cs`
8. **命令接管看**：`Scripts/Enchantments/Patches/CardCmdEnchantPatch.cs`

---

## 6. 结论

整个附魔系统并不是“很多独立文件各管各的”，而是一个分层明确的体系：

1. **CustomEnchantments** 提供效果。
2. **Registry / Definition / Pool** 提供配置与筛选。
3. **Manager / RuntimeHelper / Composite** 提供真实应用与持久化。
4. **SaveExtension / UpgradePatch** 保证跨流程不丢。
5. **UI Renderer / Visual Patches** 负责玩家看到的表现。
6. **Reward / Command / Merchant Patch** 负责把系统接入原版流程。

后续你要扩展附魔时，优先从“自己要改的是哪一层”开始判断，而不是直接全局搜字符串乱改。
