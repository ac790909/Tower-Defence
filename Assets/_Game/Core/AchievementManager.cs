using UnityEngine;
using System.Collections.Generic;
using TowerDefense.Economy;
using TowerDefense.Level;

namespace TowerDefense.Core
{
    /// <summary>
    /// 成就管理器 — 跟踪成就进度、解锁成就。
    /// </summary>
    public class AchievementManager : MonoBehaviour
    {
        public static AchievementManager Instance { get; private set; }

        [Header("成就资产引用")]
        [Tooltip("拖入所有 AchievementConfig 资产。为空时自动从 Assets/Configs/Achievements/ 加载")]
        public AchievementConfig[] achievements;

        // 运行时统计数据
        private int totalKills = 0;
        private int totalGoldEarned = 0;
        private int endlessWavesSurvived = 0;
        private HashSet<int> threeStarLevels = new HashSet<int>();
        private HashSet<string> builtTowerTypes = new HashSet<string>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // 自动加载资产（如果数组为空）
            AutoLoadAssets();
        }

        private void AutoLoadAssets()
        {
            if (achievements == null || achievements.Length == 0)
            {
                #if UNITY_EDITOR
                var guids = UnityEditor.AssetDatabase.FindAssets("t:AchievementConfig", new[] { "Assets/Configs/Achievements" });
                if (guids.Length > 0)
                {
                    achievements = new AchievementConfig[guids.Length];
                    for (int i = 0; i < guids.Length; i++)
                        achievements[i] = UnityEditor.AssetDatabase.LoadAssetAtPath<AchievementConfig>(
                            UnityEditor.AssetDatabase.GUIDToAssetPath(guids[i]));
                }
                #endif
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<EnemyKilledEvent>(OnEnemyKilled);
            EventBus.Subscribe<LevelCompletedEvent>(OnLevelCompleted);
            EventBus.Subscribe<GoldChangedEvent>(OnGoldChanged);
            EventBus.Subscribe<WaveCompletedEvent>(OnWaveCompleted);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EnemyKilledEvent>(OnEnemyKilled);
            EventBus.Unsubscribe<LevelCompletedEvent>(OnLevelCompleted);
            EventBus.Unsubscribe<GoldChangedEvent>(OnGoldChanged);
            EventBus.Unsubscribe<WaveCompletedEvent>(OnWaveCompleted);
        }

        public void OnTowerBuilt(string towerType)
        {
            if (string.IsNullOrEmpty(towerType)) return;
            if (builtTowerTypes.Add(towerType))
            {
                Debug.Log($"[Achievement] New tower type built: {towerType} ({builtTowerTypes.Count}/7)");
                CheckBuildAllTowers();
            }
        }

        private void OnEnemyKilled(EnemyKilledEvent e)
        {
            totalKills++;
            CheckKillAchievements();
        }

        private void OnLevelCompleted(LevelCompletedEvent e)
        {
            if (e.Stars >= 3)
                threeStarLevels.Add(e.LevelIndex);

            if (threeStarLevels.Count >= 5)
                UnlockAchievement(AchievementCondition.ThreeStarAllLevels);

            var mgr = LevelManager.Instance;
            int lives = EconomyManager.Instance?.Lives ?? 0;
            int maxLives = mgr?.CurrentLevelConfig?.baseLives ?? 0;
            if (lives >= maxLives)
                UnlockAchievement(AchievementCondition.CompleteLevelWithoutDamage);
        }

        private void OnGoldChanged(GoldChangedEvent e)
        {
            if (e.Delta > 0)
            {
                totalGoldEarned += e.Delta;
                CheckGoldAchievements();
            }
        }

        private void OnWaveCompleted(WaveCompletedEvent e)
        {
            var lm = LevelManager.Instance;
            if (lm != null && lm.TotalWaves == int.MaxValue)
            {
                endlessWavesSurvived++;
                CheckEndlessAchievement();
            }
        }

        private void CheckKillAchievements()
        {
            if (totalKills >= 100 && totalKills < 500)
                CheckAchievementTarget(AchievementCondition.KillTotalEnemies, 100);
            else if (totalKills >= 500)
                CheckAchievementTarget(AchievementCondition.KillTotalEnemies, 500);
            else if (totalKills >= 1000)
                CheckAchievementTarget(AchievementCondition.KillTotalEnemies, 1000);
        }

        private void CheckGoldAchievements()
        {
            if (totalGoldEarned >= 1000)
                CheckAchievementTarget(AchievementCondition.EarnTotalGold, 1000);
            if (totalGoldEarned >= 5000)
                CheckAchievementTarget(AchievementCondition.EarnTotalGold, 5000);
        }

        private void CheckEndlessAchievement()
        {
            if (endlessWavesSurvived >= 10)
                CheckAchievementTarget(AchievementCondition.SurviveEndlessWaves, 10);
            if (endlessWavesSurvived >= 25)
                CheckAchievementTarget(AchievementCondition.SurviveEndlessWaves, 25);
        }

        private void CheckBuildAllTowers()
        {
            if (builtTowerTypes.Count >= 7)
                UnlockAchievement(AchievementCondition.BuildAllTowerTypes);
        }

        private void CheckAchievementTarget(AchievementCondition condition, int target)
        {
            if (achievements == null) return;
            foreach (var ach in achievements)
            {
                if (ach != null && ach.condition == condition && ach.targetValue <= target)
                {
                    if (ach.currentValue == 0)
                    {
                        ach.currentValue = target;
                        Debug.Log($"[Achievement] Unlocked: {ach.achievementName}");
                        EventBus.Publish(new AchievementUnlockedEvent
                        {
                            Name = ach.achievementName,
                            Description = ach.description
                        });
                    }
                }
            }
        }

        private void UnlockAchievement(AchievementCondition condition)
        {
            if (achievements == null) return;
            foreach (var ach in achievements)
            {
                if (ach != null && ach.condition == condition)
                {
                    if (ach.currentValue == 0)
                    {
                        ach.currentValue = 1;
                        Debug.Log($"[Achievement] Unlocked: {ach.achievementName}");
                        EventBus.Publish(new AchievementUnlockedEvent
                        {
                            Name = ach.achievementName,
                            Description = ach.description
                        });
                    }
                }
            }
        }
    }
}
