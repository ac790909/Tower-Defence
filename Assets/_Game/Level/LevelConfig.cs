using UnityEngine;

namespace TowerDefense.Level
{
    /// <summary>
    /// 一档难度配置 — 用乘数实现难度差异化，无需维护多套波次数据。
    /// </summary>
    [System.Serializable]
    public class DifficultyConfig
    {
        [Header("敌人属性乘数")]
        [Range(0.5f, 2.0f)] public float enemyHpMultiplier = 1.0f;
        [Range(0.5f, 2.0f)] public float enemySpeedMultiplier = 1.0f;

        [Header("经济乘数")]
        [Range(0.5f, 2.0f)] public float towerCostMultiplier = 1.0f;
        [Range(0.5f, 2.0f)] public float rewardMultiplier = 1.0f;
        public int startGoldModifier = 0;
        public int extraLivesModifier = 0;
    }

    [CreateAssetMenu(fileName = "LevelConfig", menuName = "Tower Defense/Config/Level Config")]
    public class LevelConfig : ScriptableObject
    {
        [Header("基本信息")]
        public string levelName = "New Level";
        public int levelIndex = 1;
        public string sceneName;
        public string description;
        public Sprite previewImage;

        [Header("游戏设置")]
        public int startGold = 200;
        public int baseLives = 20;

        [Header("无尽模式")]
        [Tooltip("所有波次完成后自动进入无尽模式")]
        public bool endlessMode = false;

        [Header("关卡解锁")]
        public int requiredStarsToUnlock;
        public int previousLevelIndex;

        [Header("可用炮塔")]
        public string[] availableTowerTypes = { "Arrow", "Cannon", "Magic", "Sniper" };

        [Header("难度设置")]
        public DifficultyConfig[] difficultySettings = new DifficultyConfig[]
        {
            new DifficultyConfig // Easy
            {
                enemyHpMultiplier = 0.7f,
                enemySpeedMultiplier = 0.85f,
                towerCostMultiplier = 1.2f,
                rewardMultiplier = 1.2f,
                startGoldModifier = 50,
                extraLivesModifier = 10,
            },
            new DifficultyConfig // Normal
            {
                enemyHpMultiplier = 1.0f,
                enemySpeedMultiplier = 1.0f,
                towerCostMultiplier = 1.0f,
                rewardMultiplier = 1.0f,
                startGoldModifier = 0,
                extraLivesModifier = 0,
            },
            new DifficultyConfig // Hard
            {
                enemyHpMultiplier = 1.4f,
                enemySpeedMultiplier = 1.2f,
                towerCostMultiplier = 0.85f,
                rewardMultiplier = 0.75f,
                startGoldModifier = -50,
                extraLivesModifier = -5,
            },
        };

        [Header("波次配置")]
        public WaveConfig[] waves;

        [Header("关卡内经济")]
        [Tooltip("每波完成的基础奖励（覆盖 WaveConfig.waveBonus）")]
        public int waveCompletionBonus = 50;
        [Tooltip("每波自动获得的被动收入")]
        public int passiveIncomePerWave = 0;
        [Tooltip("存款利率（0.01 = 1%/波）")]
        [Range(0f, 0.1f)]
        public float interestRate = 0f;
        [Tooltip("计息上限")]
        public int interestCap = 500;

        [Header("星级评定")]
        public int starsOneLivesRemaining = 1;
        public int starsTwoLivesRemaining = 10;
        public int starsThreeLivesRemaining = 15;
    }
}
