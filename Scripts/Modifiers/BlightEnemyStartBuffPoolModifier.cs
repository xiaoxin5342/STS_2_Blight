using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using BlightMod.AI.Buffs;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;

namespace BlightMod.Modifiers
{
    /// <summary>
    /// 每场战斗开始时，根据当前章节给每个敌人附加一个随机开场强化。
    /// </summary>
    public class BlightEnemyStartBuffPoolModifier : BlightBaseModifier
    {
        private enum EnemyStartBuffKind
        {
            Slippery,
            Artifact,
            Strength,
            Thorns,
            Plating,
            CurlUp,
            Meteor,
            Hard,
            Regen,
            Ignore,
            Limit,
            HardenedShell,
            HardToKill,
            Hive,
        }

        private readonly struct EnemyStartBuffRoll
        {
            public EnemyStartBuffRoll(EnemyStartBuffKind kind, decimal amount = 0m, decimal maxHpRatio = 0m)
            {
                Kind = kind;
                Amount = amount;
                MaxHpRatio = maxHpRatio;
            }

            public EnemyStartBuffKind Kind { get; }

            public decimal Amount { get; }

            public decimal MaxHpRatio { get; }
        }

        private static readonly IReadOnlyList<EnemyStartBuffRoll> Stage1Pool = new[]
        {
            new EnemyStartBuffRoll(EnemyStartBuffKind.Slippery, 1m),//滑溜
            new EnemyStartBuffRoll(EnemyStartBuffKind.Artifact, 1m),//人工制品
            new EnemyStartBuffRoll(EnemyStartBuffKind.Strength, 1m),//力量
            new EnemyStartBuffRoll(EnemyStartBuffKind.Thorns, 1m),//荆棘
            new EnemyStartBuffRoll(EnemyStartBuffKind.Plating, 3m),//装甲
            new EnemyStartBuffRoll(EnemyStartBuffKind.CurlUp, 5m),//卷缩
        };

        private static readonly IReadOnlyList<EnemyStartBuffRoll> Stage2Pool = new[]
        {
            new EnemyStartBuffRoll(EnemyStartBuffKind.Meteor, 1m),//陨石
            new EnemyStartBuffRoll(EnemyStartBuffKind.Plating, 4m),//装甲
            new EnemyStartBuffRoll(EnemyStartBuffKind.Slippery, 2m),//滑溜
            new EnemyStartBuffRoll(EnemyStartBuffKind.Artifact, 1m),//人工制品
            new EnemyStartBuffRoll(EnemyStartBuffKind.Strength, 2m),//力量
            new EnemyStartBuffRoll(EnemyStartBuffKind.Hard, 1m),//坚硬
            new EnemyStartBuffRoll(EnemyStartBuffKind.Regen, 5m),//再生
            new EnemyStartBuffRoll(EnemyStartBuffKind.Thorns, 1m),//荆棘
            new EnemyStartBuffRoll(EnemyStartBuffKind.Ignore, 6m),//忽视
            new EnemyStartBuffRoll(EnemyStartBuffKind.Limit, 50m),//限制
            new EnemyStartBuffRoll(EnemyStartBuffKind.HardenedShell, maxHpRatio: 0.60m),//硬化外壳
            new EnemyStartBuffRoll(EnemyStartBuffKind.CurlUp, 10m),//卷缩
        };

        private static readonly IReadOnlyList<EnemyStartBuffRoll> Stage3Pool = new[]
        {
            new EnemyStartBuffRoll(EnemyStartBuffKind.Meteor, 1m),//陨石
            new EnemyStartBuffRoll(EnemyStartBuffKind.Hive, 1m),//蜂巢
            new EnemyStartBuffRoll(EnemyStartBuffKind.Plating, 5m),//装甲
            new EnemyStartBuffRoll(EnemyStartBuffKind.Slippery, 2m),//滑溜
            new EnemyStartBuffRoll(EnemyStartBuffKind.Artifact, 2m),//人工制品
            new EnemyStartBuffRoll(EnemyStartBuffKind.Strength, 3m),//力量
            new EnemyStartBuffRoll(EnemyStartBuffKind.Hard, 3m),//坚硬
            new EnemyStartBuffRoll(EnemyStartBuffKind.Regen, 10m),//再生
            new EnemyStartBuffRoll(EnemyStartBuffKind.Thorns, 2m),//荆棘
            new EnemyStartBuffRoll(EnemyStartBuffKind.Ignore, 7m),//忽视
            new EnemyStartBuffRoll(EnemyStartBuffKind.HardenedShell, maxHpRatio: 0.40m),//硬化外壳
            new EnemyStartBuffRoll(EnemyStartBuffKind.HardToKill, maxHpRatio: 0.20m),//难以杀死
            new EnemyStartBuffRoll(EnemyStartBuffKind.CurlUp, 15m),//卷缩
        };

        private static readonly HashSet<string> ArtifactBlacklistMonsterIds = new(StringComparer.Ordinal)
        {
            "BygoneEffigy",
            "CeremonialBeast",
            "TerrorEel",
        };

        public override LocString Title => new LocString("modifiers", "BLIGHT_ENEMY_START_BUFF_POOL.title");

        public override LocString Description => new LocString("modifiers", "BLIGHT_ENEMY_START_BUFF_POOL.description");

        protected override string IconPath => ModelDb.Power<HardenedShellPower>().ResolvedBigIconPath;

        public override async Task AfterRoomEntered(AbstractRoom room)
        {
            if (room is not CombatRoom combatRoom || RunState == null)
            {
                return;
            }

            int playerCount = Math.Max(1, RunState.Players?.Count ?? combatRoom.CombatState.Players.Count);
            IReadOnlyList<EnemyStartBuffRoll> pool = GetPoolForCurrentStage();
            if (pool.Count == 0)
            {
                return;
            }

            var rng = RunState.Rng.Niche;
            foreach (Creature enemy in combatRoom.CombatState.Enemies)
            {
                if (enemy == null || enemy.IsDead)
                {
                    continue;
                }

                EnemyStartBuffRoll roll = RollBuffForEnemy(pool, rng, enemy);
                await ApplyBuffRoll(enemy, roll, playerCount);
            }
        }

        private static EnemyStartBuffRoll RollBuffForEnemy(IReadOnlyList<EnemyStartBuffRoll> pool, Rng rng, Creature enemy)
        {
            bool blockArtifact = IsArtifactBlacklistedEnemy(enemy);
            if (!blockArtifact)
            {
                return pool[rng.NextInt(pool.Count)];
            }

            int maxAttempts = Math.Max(4, pool.Count * 2);
            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                EnemyStartBuffRoll roll = pool[rng.NextInt(pool.Count)];
                if (roll.Kind != EnemyStartBuffKind.Artifact)
                {
                    return roll;
                }
            }

            foreach (EnemyStartBuffRoll roll in pool)
            {
                if (roll.Kind != EnemyStartBuffKind.Artifact)
                {
                    return roll;
                }
            }

            return pool[0];
        }

        private static bool IsArtifactBlacklistedEnemy(Creature enemy)
        {
            string monsterId = enemy?.Monster?.Id.Entry ?? enemy?.Monster?.GetType().Name ?? string.Empty;
            return ArtifactBlacklistMonsterIds.Contains(monsterId);
        }

        private IReadOnlyList<EnemyStartBuffRoll> GetPoolForCurrentStage()
        {
            int stage = ResolveStage();
            return stage switch
            {
                1 => Stage1Pool,
                2 => Stage2Pool,
                _ => Stage3Pool,
            };
        }

        private int ResolveStage()
        {
            string actId = RunState?.Act?.Id.Entry ?? string.Empty;
            if (string.Equals(actId, "OVERGROWTH", StringComparison.OrdinalIgnoreCase)
                || string.Equals(actId, "UNDERDOCKS", StringComparison.OrdinalIgnoreCase))
            {
                return 1;
            }

            if (string.Equals(actId, "HIVE", StringComparison.OrdinalIgnoreCase))
            {
                return 2;
            }

            if (string.Equals(actId, "GLORY", StringComparison.OrdinalIgnoreCase))
            {
                return 3;
            }

            int currentActIndex = RunState?.CurrentActIndex ?? 0;
            return currentActIndex switch
            {
                <= 0 => 1,
                1 => 2,
                _ => 3,
            };
        }

        private static async Task ApplyBuffRoll(Creature enemy, EnemyStartBuffRoll roll, int playerCount)
        {
            decimal amount = roll.MaxHpRatio > 0m
                ? Math.Max(1m, Math.Ceiling(enemy.MaxHp * roll.MaxHpRatio))
                : roll.Amount;

            decimal desiredAmount = GetDesiredAmount(roll.Kind, amount, playerCount);
            using IDisposable _ = EnemyStartBuffPoolMultiplayerScalingScope.BeginSuppressVanillaScaling();

            switch (roll.Kind)
            {
                case EnemyStartBuffKind.Slippery:
                    await PowerCmd.Apply<SlipperyPower>(enemy, desiredAmount, enemy, null);
                    break;
                case EnemyStartBuffKind.Artifact:
                    await PowerCmd.Apply<ArtifactPower>(enemy, desiredAmount, enemy, null);
                    break;
                case EnemyStartBuffKind.Strength:
                    await PowerCmd.Apply<StrengthPower>(enemy, desiredAmount, enemy, null);
                    break;
                case EnemyStartBuffKind.Thorns:
                    await PowerCmd.Apply<ThornsPower>(enemy, desiredAmount, enemy, null);
                    break;
                case EnemyStartBuffKind.Plating:
                    await PowerCmd.Apply<PlatingPower>(enemy, desiredAmount, enemy, null);
                    break;
                case EnemyStartBuffKind.CurlUp:
                    await PowerCmd.Apply<CurlUpPower>(enemy, desiredAmount, enemy, null);
                    break;
                case EnemyStartBuffKind.Meteor:
                    await PowerCmd.Apply<MeteorPower>(enemy, desiredAmount, enemy, null);
                    break;
                case EnemyStartBuffKind.Hard:
                    await PowerCmd.Apply<HardPower>(enemy, desiredAmount, enemy, null);
                    break;
                case EnemyStartBuffKind.Regen:
                    await PowerCmd.Apply<RegenPower>(enemy, desiredAmount, enemy, null);
                    break;
                case EnemyStartBuffKind.Ignore:
                    await PowerCmd.Apply<IgnorePower>(enemy, desiredAmount, enemy, null);
                    break;
                case EnemyStartBuffKind.Limit:
                    await PowerCmd.Apply<LimitPower>(enemy, desiredAmount, enemy, null);
                    break;
                case EnemyStartBuffKind.HardenedShell:
                    await PowerCmd.Apply<HardenedShellPower>(enemy, desiredAmount, enemy, null);
                    break;
                case EnemyStartBuffKind.HardToKill:
                    await PowerCmd.Apply<HardToKillPower>(enemy, desiredAmount, enemy, null);
                    break;
                case EnemyStartBuffKind.Hive:
                    await PowerCmd.Apply<HivePower>(enemy, desiredAmount, enemy, null);
                    break;
                default:
                    break;
            }
        }

        private static decimal GetDesiredAmount(EnemyStartBuffKind kind, decimal baseAmount, int playerCount)
        {
            if (playerCount <= 1 || baseAmount <= 0m)
            {
                return baseAmount;
            }

            return ShouldScaleByPlayerCount(kind)
                ? baseAmount * playerCount
                : baseAmount;
        }

        private static bool ShouldScaleByPlayerCount(EnemyStartBuffKind kind)
        {
            return kind switch
            {
                EnemyStartBuffKind.Slippery => ModelDb.Power<SlipperyPower>().ShouldScaleInMultiplayer,
                EnemyStartBuffKind.Artifact => ModelDb.Power<ArtifactPower>().ShouldScaleInMultiplayer,
                EnemyStartBuffKind.Strength => ModelDb.Power<StrengthPower>().ShouldScaleInMultiplayer,
                EnemyStartBuffKind.Thorns => ModelDb.Power<ThornsPower>().ShouldScaleInMultiplayer,
                EnemyStartBuffKind.Plating => ModelDb.Power<PlatingPower>().ShouldScaleInMultiplayer,
                EnemyStartBuffKind.CurlUp => ModelDb.Power<CurlUpPower>().ShouldScaleInMultiplayer,
                EnemyStartBuffKind.Meteor => ModelDb.Power<MeteorPower>().ShouldScaleInMultiplayer,
                EnemyStartBuffKind.Hard => ModelDb.Power<HardPower>().ShouldScaleInMultiplayer,
                EnemyStartBuffKind.Regen => ModelDb.Power<RegenPower>().ShouldScaleInMultiplayer,
                EnemyStartBuffKind.Ignore => ModelDb.Power<IgnorePower>().ShouldScaleInMultiplayer,
                EnemyStartBuffKind.Limit => ModelDb.Power<LimitPower>().ShouldScaleInMultiplayer,
                // Percent-based start buffs stay percentage-driven only, do not multiply by player count.
                EnemyStartBuffKind.HardenedShell => false,
                EnemyStartBuffKind.HardToKill => false,
                EnemyStartBuffKind.Hive => ModelDb.Power<HivePower>().ShouldScaleInMultiplayer,
                _ => false,
            };
        }

        internal static class EnemyStartBuffPoolMultiplayerScalingScope
        {
            private static readonly AsyncLocal<int> Depth = new();

            internal static bool IsSuppressingVanillaScaling => Depth.Value > 0;

            internal static IDisposable BeginSuppressVanillaScaling()
            {
                Depth.Value++;
                return new Scope();
            }

            private sealed class Scope : IDisposable
            {
                private bool _disposed;

                public void Dispose()
                {
                    if (_disposed)
                    {
                        return;
                    }

                    _disposed = true;
                    Depth.Value = Math.Max(0, Depth.Value - 1);
                }
            }
        }
    }
}