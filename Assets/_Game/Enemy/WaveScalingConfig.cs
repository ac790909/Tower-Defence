using UnityEngine;

namespace TowerDefense.Enemy
{
    /// <summary>
    /// 波次数值缩放配置 — 控制敌人在后续波次中的属性增长。
    /// 支持指数缩放和预算制两种模式。
    /// </summary>
    [CreateAssetMenu(fileName = "WaveScalingConfig", menuName = "Tower Defense/Config/Wave Scaling Config")]
    public class WaveScalingConfig : ScriptableObject
    {
        [Header("指数缩放系数")]
        [Tooltip("HP 每波增长倍率 1.08 = +8%")]
        public float healthGrowth = 1.08f;
        [Tooltip("速度每波增长倍率")]
        public float speedGrowth = 1.01f;
        [Tooltip("奖励每波增长倍率")]
        public float rewardGrowth = 1.05f;

        [Header("预算制生成")]
        public bool useBudgetSystem = false;
        public int baseWaveBudget = 200;
        public float budgetGrowth = 1.15f;

        [System.Serializable]
        public struct EnemyBudgetCost
        {
            public EnemyArchetype archetype;
            public int budgetCost;
        }
        public EnemyBudgetCost[] budgetCosts;

        /// <summary>获取指定波次的 HP 倍率（waveIndex 从 1 开始）</summary>
        public float GetHealthMultiplier(int waveIndex)
            => Mathf.Pow(healthGrowth, Mathf.Max(0, waveIndex - 1));

        /// <summary>获取指定波次的速度倍率</summary>
        public float GetSpeedMultiplier(int waveIndex)
            => Mathf.Pow(speedGrowth, Mathf.Max(0, waveIndex - 1));

        /// <summary>获取指定波次的奖励倍率</summary>
        public float GetRewardMultiplier(int waveIndex)
            => Mathf.Pow(rewardGrowth, Mathf.Max(0, waveIndex - 1));

        /// <summary>获取指定波次的预算</summary>
        public int GetWaveBudget(int waveIndex)
            => Mathf.RoundToInt(baseWaveBudget * Mathf.Pow(budgetGrowth, Mathf.Max(0, waveIndex - 1)));
    }
}
