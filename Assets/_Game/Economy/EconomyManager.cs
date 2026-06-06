using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Economy
{
    public class EconomyManager : MonoBehaviour
    {
        public static EconomyManager Instance { get; private set; }

        [Header("Config Reference")]
        [SerializeField] private CostConfig costConfig;
        public CostConfig CostConfig => costConfig;

        [Header("Starting Values")]
        [SerializeField] private int defaultGold = 200;
        [SerializeField] private int defaultLives = 20;
        public int Gold { get; private set; }
        public int Lives { get; private set; }

        /// <summary>用于难度缩放的全局乘数</summary>
        private float costMultiplier = 1.0f;
        private float rewardMultiplier = 1.0f;

        /// <summary>最近一次利息收入（供 UI 读取）</summary>
        public int LastInterestEarned { get; private set; }
        /// <summary>最近一次被动收入（供 UI 读取）</summary>
        public int LastPassiveIncome { get; private set; }
        /// <summary>最近一次波次完成奖金（供 UI 读取）</summary>
        public int LastWaveBonus { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (costConfig == null)
            {
                costConfig = ScriptableObject.CreateInstance<CostConfig>();
                costConfig.sellRefundRate = 0.6f;
                costConfig.levelCompletionBonus = 200;
            }

            Gold = defaultGold;
            Lives = defaultLives;
        }

        public int GetRefund(int totalSpent)
        {
            return costConfig != null ? costConfig.CalculateRefund(totalSpent) : Mathf.RoundToInt(totalSpent * 0.6f);
        }

        public void ResetGold(int amount)
        {
            Gold = amount;
            EventBus.Publish(new GoldChangedEvent { CurrentGold = Gold, Delta = amount });
        }

        public void ResetLives(int amount)
        {
            Lives = amount;
            EventBus.Publish(new LivesChangedEvent { CurrentLives = Lives, Delta = amount });
        }

        public bool CanAfford(int cost)
        {
            return Gold >= cost;
        }

        #region 难度缩放

        /// <summary>设置全局炮塔价格乘数</summary>
        public void SetCostMultiplier(float multiplier)
        {
            costMultiplier = multiplier;
            Debug.Log($"[Economy] Cost multiplier set to {multiplier}");
        }

        /// <summary>设置全局奖励乘数</summary>
        public void SetRewardMultiplier(float multiplier)
        {
            rewardMultiplier = multiplier;
            Debug.Log($"[Economy] Reward multiplier set to {multiplier}");
        }

        /// <summary>获取经过难度缩放后的价格</summary>
        public int GetAdjustedCost(int baseCost)
        {
            return Mathf.RoundToInt(baseCost * costMultiplier);
        }

        /// <summary>获取经过难度缩放后的奖励</summary>
        public int GetAdjustedReward(int baseReward)
        {
            return Mathf.RoundToInt(baseReward * rewardMultiplier);
        }

        #endregion

        public bool SpendGold(int cost)
        {
            int adjustedCost = Mathf.RoundToInt(cost * costMultiplier);
            if (Gold < adjustedCost) return false;
            Gold -= adjustedCost;
            EventBus.Publish(new GoldChangedEvent { CurrentGold = Gold, Delta = -adjustedCost });
            return true;
        }

        public void EarnGold(int amount)
        {
            int adjusted = Mathf.RoundToInt(amount * rewardMultiplier);
            Gold += adjusted;
            EventBus.Publish(new GoldChangedEvent { CurrentGold = Gold, Delta = adjusted });
        }

        /// <summary>关卡结算时的被动收入（不含乘数缩放，直接加算）</summary>
        public void EarnPassiveIncome(int amount)
        {
            if (amount <= 0) return;
            LastPassiveIncome = amount;
            Gold += amount;
            EventBus.Publish(new GoldChangedEvent { CurrentGold = Gold, Delta = amount });
        }

        /// <summary>发放利息收入</summary>
        public void EarnInterest(int amount)
        {
            if (amount <= 0) return;
            LastInterestEarned = amount;
            Gold += amount;
            EventBus.Publish(new GoldChangedEvent { CurrentGold = Gold, Delta = amount });
        }

        /// <summary>设置最近一次波次完成的奖金（由 LevelManager 调用）</summary>
        public void SetLastWaveBonus(int amount)
        {
            LastWaveBonus = amount;
        }

        /// <summary>重置结算追踪数据（每波开始时调用）</summary>
        public void ResetWaveSettlement()
        {
            LastInterestEarned = 0;
            LastPassiveIncome = 0;
            LastWaveBonus = 0;
        }

        public void LoseLife(int damage = 1)
        {
            if (Lives <= 0) return;
            Lives -= damage;
            EventBus.Publish(new LivesChangedEvent { CurrentLives = Lives, Delta = -damage });
            if (Lives <= 0)
            {
                GameManager.Instance?.OnDefeat();
            }
        }

    }
}
