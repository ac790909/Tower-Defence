using UnityEngine;
using TowerDefense.Level;

namespace TowerDefense.Economy
{
    [CreateAssetMenu(fileName = "CostConfig", menuName = "Tower Defense/Cost Config")]
    public class CostConfig : ScriptableObject
    {
        [Header("Tower Build Costs")]
        public int arrowTowerCost = 50;
        public int cannonTowerCost = 80;
        public int magicTowerCost = 60;
        public int sniperTowerCost = 120;

        [Header("Upgrade Costs (by level, index 0 = 1→2)")]
        public int[] upgradeCosts = { 80, 150, 250 };

        [Header("Sell Refund")]
        [Range(0f, 1f)] public float sellRefundRate = 0.6f;

        [Header("Enemy Rewards")]
        public int basicEnemyReward = 10;
        public int fastEnemyReward = 15;
        public int heavyEnemyReward = 25;
        public int flyingEnemyReward = 20;
        public int bossEnemyReward = 150;

        [Header("Wave Bonuses")]
        [System.Obsolete("Not yet implemented — reserved for future wave-completion gold bonus.")]
        public int waveCompletionBonus = 50;
        [System.Obsolete("Not yet implemented — reserved for future level-completion gold bonus.")]
        public int levelCompletionBonus = 200;

        public int GetTowerCost(string towerType)
        {
            return towerType.ToLower() switch
            {
                "arrow" => arrowTowerCost,
                "cannon" => cannonTowerCost,
                "magic" => magicTowerCost,
                "sniper" => sniperTowerCost,
                _ => 50
            };
        }

        public int GetUpgradeCost(int currentLevel)
        {
            int index = currentLevel - 1;
            if (index >= 0 && index < upgradeCosts.Length)
                return upgradeCosts[index];
            return int.MaxValue;
        }

        public int CalculateRefund(int totalSpent)
        {
            return Mathf.RoundToInt(totalSpent * sellRefundRate);
        }

        /// <summary>Get gold reward for killing an enemy of the given type.</summary>
        public int GetEnemyReward(EnemyType type)
        {
            return type switch
            {
                EnemyType.Basic => basicEnemyReward,
                EnemyType.Fast => fastEnemyReward,
                EnemyType.Heavy => heavyEnemyReward,
                EnemyType.Flying => flyingEnemyReward,
                EnemyType.Boss => bossEnemyReward,
                _ => basicEnemyReward
            };
        }
    }
}
