# 新建荒疫怪物实例（Bestiary）

本文档用于指导你在 `blight/Scripts/AI/Bestiary/` 下新增一个“荒疫怪物实例”，包含：

- 怪物 AI 覆写（出招逻辑、意图显示、回合循环）。
- 怪物数值覆写（血量、伤害、变异叠加）。
- 与现有入口对接（Director 注册、战斗时机触发）。

目标原则：

- 不改原版文件。
- 所有行为通过 Harmony 和你自己的 Mod 文件注入。
- 能够独立控制“普通个体”和“变异个体”。

---

## 1. 先理解：每一部分会影响什么

### 1.1 原版怪物类（只读参考）
- 位置：`st-s-2/src/Core/Models/Monsters/<Monster>.cs`
- 影响：告诉你原版的血量、伤害、状态机、动画是怎么写的。
- 你不会改它，但你需要知道它的属性名和方法名，作为 Harmony Patch 的锚点。

### 1.2 `YourMonsterBlightAI.cs`
- 作用：决定“怪怎么打”。
- 影响：
- 怪物头顶意图（单攻、多段、Buff）。
- 回合动作链（谁先手、循环顺序、是否有开场压制）。
- 变异个体是否有专属连招。

### 1.3 `YourMonsterStatPatch.cs`
- 作用：决定“怪有多硬、打多疼”。
- 影响：
- 面板 HP（`MinInitialHp` / `MaxInitialHp`）。
- 面板伤害（对应技能 getter，比如 `WhirlDamage`）。
- 变异个体额外加值。

### 1.4 `BlightMonsterDirector.cs`
- 作用：总路由。
- 影响：只有注册到 Director 的怪，才会被替换 AI。
- 忘记注册时，战斗会继续走原版 AI。

### 1.5 `MonsterAIPatch.cs`
- 作用：战斗接线点。
- 影响：
- 什么时候替换状态机。
- 什么时候应用开场 Buff。
- 如果这里不触发，`YourMonsterBlightAI` 即使写好了也不会生效。

### 1.6 `BlightModeManager.IsNodeMutant`
- 作用：判定当前节点是否是变异。
- 影响：
- 变异个体开场 Buff 是否触发。
- 变异个体是否走另一套 AI。
- 变异个体的数值是否额外叠加。

---

## 2. 新建怪物前的检查清单

在正式写代码前，先确认以下信息：

1. 怪物原版 ID 是什么（用于 `TargetMonsterId`）。
2. 原版血量属性名是哪些（如 `MinInitialHp/MaxInitialHp`）。
3. 原版伤害属性名是哪些（如 `WhirlDamage`、`SpikeSpitDamage`）。
4. 原版状态机入口是什么（通常 `GenerateMoveStateMachine`）。
5. 你要支持的荒疫行为有哪些：
- 仅改数值。
- 仅改 AI。
- 或 AI + 数值都改。

---

## 3. 手把手教程（从 0 到可跑）

下面给你一套完整流程，按顺序做基本不会出错。

### 第 1 步：查看原版怪物锚点

1. 打开原版怪物文件：
- `st-s-2/src/Core/Models/Monsters/<Monster>.cs`
2. 找出：
- HP getter。
- 伤害 getter。
- 状态机方法。
3. 记下精确名字，后面 Patch 必须一字不差。

示例（Toadpole）：

- `MinInitialHp`
- `MaxInitialHp`
- `SpikeSpitDamage`
- `WhirlDamage`
- `GenerateMoveStateMachine()`

### 第 2 步：在 Bestiary 新建 AI 文件

1. 新建文件：`Scripts/AI/Bestiary/<Monster>BlightAI.cs`
2. 实现 `IBlightMonsterAI`。
3. 填写 `TargetMonsterId`。
4. 在 `GenerateBlightStateMachine` 里定义动作状态。
5. 在 `ApplyBlightStartBuffs` 里处理变异开场强化。

最低模板：

```csharp
public sealed class YourMonsterBlightAI : IBlightMonsterAI
{
	public string TargetMonsterId => "YourMonsterId";

	public void ApplyBlightStartBuffs(MonsterModel monster, int ascensionLevel)
	{
		// 变异节点开场强化
	}

	public MonsterMoveStateMachine GenerateBlightStateMachine(MonsterModel monster, int ascensionLevel)
	{
		// 组状态并返回
	}
}
```

### 第 3 步：在 Bestiary 新建数值 Patch 文件

1. 新建文件：`Scripts/AI/Bestiary/<Monster>StatPatch.cs`
2. 对目标 getter 写 `HarmonyPatch` + `Postfix`。
3. 在 `Postfix` 里做加法：`__result += ...`。
4. 根据变异判定额外叠加。

最低模板：

```csharp
[HarmonyPatch(typeof(YourMonsterType), "get_MinInitialHp")]
public static class YourMonsterMinHpPatch
{
	public static void Postfix(ref int __result)
	{
		if (!BlightModeManager.IsBlightModeActive) return;
		__result += 3;
	}
}
```

### 第 4 步：注册 AI 到 Director

1. 打开 `Scripts/AI/BlightMonsterDirector.cs`。
2. 在静态构造函数里注册：

```csharp
Register(new Bestiary.YourMonsterBlightAI());
```

不注册的后果：

- 该怪不会替换 AI，仍走原版状态机。

### 第 5 步：确认战斗入口已接通

确认 `Scripts/Patches/MonsterAIPatch.cs` 里有两件事：

1. `TryGenerateStateMachine` 用于替换状态机。
2. `TryApplyStartBuffs` 用于开场强化。

没有第 2 条时：

- 你写的 `ApplyBlightStartBuffs` 不会生效。

### 第 6 步：本地构建

运行：

```powershell
dotnet build ./blight
```

若失败，优先检查：

1. `TargetMonsterId` 是否和原版 `monster.Id.Entry` 一致。
2. Harmony patch 的 getter 名字是否拼错。
3. 命名空间是否正确（建议 `BlightMod.AI.Bestiary`）。

### 第 7 步：进游戏验证

至少验证 4 项：

1. 该怪头顶意图是否已经不是原版节奏。
2. 该怪面板 HP 是否有加值。
3. 该怪伤害数字是否有加值。
4. 变异节点是否触发额外 Buff 或变异链路。

---

## 4. 调参建议（实战经验）

### 4.1 先固定结构，再调数字
- 先把链路跑通（例如 `Buff -> 单攻 -> 多段`）。
- 再调整伤害和层数，不要一开始同时改太多变量。

### 4.2 先做“可观察”强化
- 例如变异开场先上荆棘或力量。
- 这样一进战就能确认变异逻辑是否命中。

### 4.3 加法优先于倍率（你当前风格）
- 统一 `__result += x` 比较好控。
- 便于在 A0-A5 做线性爬升，不容易爆表。

---

## 5. 常见问题与排查

### 问题 1：写了 AI 但怪物行为没变化
- 原因：未注册到 Director，或 `TargetMonsterId` 写错。
- 检查：`BlightMonsterDirector.cs` 是否 `Register(new Bestiary.YourMonsterBlightAI())`。

### 问题 2：写了 StatPatch 但面板数值没变化
- 原因：getter 名写错，Patch 未命中。
- 检查：原版怪物文件里属性名是否完全一致（区分大小写）。

### 问题 3：变异逻辑不稳定
- 原因：没用 `BlightModeManager.IsNodeMutant(point, seed)` 的确定性判定。
- 检查：是否使用当前节点 + seed 判定，而不是临时随机。

### 问题 4：看起来像改了，但实战没体感
- 原因：数值变化太小，或链路和原版太接近。
- 处理：先放大测试值确认生效，再回调到目标强度。

---

## 6. 推荐命名规范

- AI 文件：`<MonsterId>BlightAI.cs`
- 数值文件：`<MonsterId>StatPatch.cs`
- 命名空间：`BlightMod.AI.Bestiary`

推荐同目录放置：

- `<MonsterId>BlightAI.cs`
- `<MonsterId>StatPatch.cs`
- （可选）`<MonsterId>Notes.md` 用于记录调参历史

---

## 7. 一句话流程回顾

找原版锚点 -> 写 AI -> 写数值 Patch -> 注册 Director -> 确认战斗入口 -> 编译 -> 进战验证。

按这套流程，你可以稳定、可控地新增任意荒疫怪物实例。
