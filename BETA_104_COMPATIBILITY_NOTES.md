# `blight` beta104 兼容记录

## 背景

beta104 对 `AbstractModel` 的部分 Hook 虚方法签名做了升级，导致 `blight` 里旧签名 `override` 编译失败（`CS0115`）。

本次兼容目标：

- 继续保持单分支维护。
- 仅修改 `blight/` 目录。
- 同时兼容 EA（`sts_103`）与 beta104（`sts2_beta104`）。

## 这次的签名变化

对照原版 `AbstractModel`：

- `AfterAttack`：beta104 新增 `PlayerChoiceContext` 参数。
- `AfterPowerAmountChanged`：beta104 新增 `PlayerChoiceContext` 参数。
- `BeforeSideTurnStart`：第三个参数由 `CombatState` 变为 `ICombatState`。

这类变化会直接影响 `override`，不能靠 Extension 方法替代。

## 实际改动

### 1) 条件编译桥接 override 签名

受影响文件：

- `Scripts/AI/Buffs/BloodragePower.cs`
- `Scripts/AI/Buffs/BlightExplosionPower.cs`
- `Scripts/AI/Buffs/FlawPower.cs`
- `Scripts/AI/Buffs/HardPower.cs`
- `Scripts/Relics/BlightTimeMazeRelic.cs`

做法：

- 用 `#if STS2_BETA104` 切换方法签名。
- 把业务逻辑收敛到 `Core` 私有方法，避免重复实现。

### 2) 新增项目级编译开关

修改文件：

- `blight.csproj`

新增属性：

- `Sts2CompatProfile`（默认 `EA`）
- `DefineConstants` 自动追加 `STS2_$(Sts2CompatProfile)`

效果：

- 默认构建使用 `STS2_EA`。
- 指定 `-p:Sts2CompatProfile=BETA104` 时启用 `STS2_BETA104`。

### 3) 统一命令兼容门面（Power/CardPile）

修改文件：

- `Scripts/Compat/BetaCompat.cs`

新增兼容入口：

- `ApplyPower<T>(...)`
- `ModifyPowerAmount(...)`
- `AddGeneratedCardToCombatCompat(...)`
- `AddToCombatAndPreviewCompat<T>(...)`

目的：

- 兼容 `PowerCmd.Apply` 在 beta104 需要 `PlayerChoiceContext` 的变更。
- 兼容 `CardPileCmd.AddGeneratedCardToCombat` / `AddToCombatAndPreview` 在 beta104 从 `addedByPlayer: bool` 切到 `creator: Player?` 的变更。
- 让业务代码不再直接依赖易变签名。

落地方式：

- 将项目内高频调用统一切换到 `BetaCompat` 门面。
- 兼容分支在门面层做，业务层保持稳定。

### 4) 运行期成员与状态类型兼容修正

补充修复：

- `KnowledgeDemonPreludeChoicePatch`：`Creature.CombatState` 改为安全的 `as CombatState` 转换，兼容 beta104 的 `ICombatState` 暴露。
- `GremlinMercBlightAI`：`HeheDamage` 改为反射读取并带回退名，避免私有成员名变化导致编译/运行错误。

### 5) 清理重复定义文件

删除重复定义文件（阻塞编译）：

- `Scripts/Enchantments/Core/BlightDeckSanitizer.cs`
- `Scripts/Rewards/ForgeRelics/EmbershardRelic.cs`
- `Scripts/Patches/LivingFogBloatMoveLogPatch.cs`

## 构建方式

### EA（正式版）

```powershell
dotnet build
```

### beta104

```powershell
dotnet build -p:Sts2CompatProfile=BETA104
```

## 设计结论

- 对于 Hook `override` 的跨版本兼容，优先使用“条件编译签名桥接 + 单一业务核心方法”。
- Extension 适合作为调用层的复用工具，不适合解决基类签名不匹配导致的 `CS0115`。
- 后续若 beta 持续改动，可继续沿用这个模板处理其他 `AbstractModel` Hook。

## 当前结果

- `dotnet build -p:Sts2CompatProfile=BETA104` 已通过。
- 当前仍有可空相关 warning（约 55 条），但无阻塞编译的 error。
