using UnityEngine;

namespace TowerDefense.Economy
{
    [CreateAssetMenu(fileName = "CostConfig", menuName = "Tower Defense/Config/Economy Config")]
    public class CostConfig : ScriptableObject
    {
        [Header("出售退款")]
        [Range(0f, 1f)] public float sellRefundRate = 0.6f;

        [Header("关卡通关奖励")]
        public int levelCompletionBonus = 200;

        public int CalculateRefund(int totalSpent)
        {
            return Mathf.RoundToInt(totalSpent * sellRefundRate);
        }
    }
}
