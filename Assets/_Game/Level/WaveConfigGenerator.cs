using UnityEngine;
using TowerDefense.Enemy;
using System.Collections.Generic;

namespace TowerDefense.Level
{
    /// <summary>
    /// 波次配置生成器 — 目前仅用于无尽模式波次生成。
    /// </summary>
    public static class WaveConfigGenerator
    {
        /// <summary>
        /// 生成无尽模式波次（运行时自动生成）
        /// </summary>
        public static WaveConfig GenerateEndlessWave(
            int endlessWaveIndex,
            WaveScalingConfig scaling,
            System.Random rng = null)
        {
            if (rng == null) rng = new System.Random();
            bool isBoss = (endlessWaveIndex % 10 == 0);

            var wave = ScriptableObject.CreateInstance<WaveConfig>();
            wave.waveName = isBoss ? $"Boss Wave {endlessWaveIndex}" : $"Wave {endlessWaveIndex}";
            wave.waveBonus = 50 + endlessWaveIndex * 5;

            int budget = scaling != null
                ? scaling.GetWaveBudget(endlessWaveIndex) * (isBoss ? 2 : 1)
                : 200 + endlessWaveIndex * 20;

            var groups = new List<EnemyGroup>();

            // Boss 波：强制包含 Boss
            if (isBoss)
            {
                var bossConfig = FindEnemyConfig("Enemy_Boss");
                if (bossConfig != null)
                {
                    groups.Add(new EnemyGroup
                    {
                        enemyConfig = bossConfig,
                        count = Mathf.Min(1 + endlessWaveIndex / 20, 5),
                        spawnInterval = 1.0f,
                        delayBeforeGroup = 1.0f,
                        spawnPointIndex = 0,
                    });
                    budget -= 100;
                }
            }

            // 用剩余预算填充
            string[] fallbackNames = { "Enemy_Basic", "Enemy_Fast", "Enemy_Heavy", "Enemy_Flying",
                                        "Enemy_Stealth", "Enemy_Healer", "Enemy_Armored", "Enemy_Basic" };
            while (budget > 0 && groups.Count < 4)
            {
                var name = fallbackNames[rng.Next(fallbackNames.Length)];
                var config = FindEnemyConfig(name);
                if (config == null) continue;

                int cost = GetDefaultCost(config.archetype);
                int maxCount = Mathf.Max(1, budget / cost);
                int count = Mathf.Min(maxCount, 3 + endlessWaveIndex / 5);
                if (count <= 0) break;

                groups.Add(new EnemyGroup
                {
                    enemyConfig = config,
                    count = count,
                    spawnInterval = Mathf.Max(0.2f, 1.0f - endlessWaveIndex * 0.01f),
                    delayBeforeGroup = 0.5f,
                    spawnPointIndex = groups.Count % 3,
                });
                budget -= cost * count;
            }

            wave.enemyGroups = groups.ToArray();
            return wave;
        }

        private static EnemyConfig FindEnemyConfig(string name)
        {
            // 尝试 EnemyDatabase（如果存在）
            if (EnemyDatabase.Instance != null)
            {
                var config = EnemyDatabase.Instance.GetByName(name);
                if (config != null) return config;
            }
            return null;
        }

        private static int GetDefaultCost(EnemyArchetype archetype)
        {
            return archetype switch
            {
                EnemyArchetype.Basic => 10,
                EnemyArchetype.Fast => 15,
                EnemyArchetype.Heavy => 30,
                EnemyArchetype.Flying => 20,
                EnemyArchetype.Boss => 100,
                EnemyArchetype.Stealth => 25,
                EnemyArchetype.Healer => 25,
                EnemyArchetype.Armored => 25,
                EnemyArchetype.Swarm => 8,
                _ => 15,
            };
        }
    }
}
