using UnityEngine;

namespace TowerDefense.Core
{
    /// <summary>
    /// 成就配置 — 定义可解锁的成就及条件。
    /// </summary>
    [CreateAssetMenu(fileName = "Achievement", menuName = "Tower Defense/Config/Achievement")]
    public class AchievementConfig : ScriptableObject
    {
        [Header("基本信息")]
        public string achievementName;
        public string description;
        public Sprite icon;

        [Header("解锁条件")]
        public AchievementCondition condition;
        public int targetValue;

        [System.NonSerialized]
        public int currentValue;
    }

    public enum AchievementCondition
    {
        CompleteLevelWithoutDamage,  // 无伤通关（指定关卡）
        KillTotalEnemies,            // 累计击杀 N 个敌人
        ThreeStarAllLevels,          // 全部关卡 3 星
        SurviveEndlessWaves,         // 无尽模式存活 N 波
        BuildAllTowerTypes,          // 每种炮塔至少造一次
        EarnTotalGold,               // 累计获得 N 金币
    }
}
