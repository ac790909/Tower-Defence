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
        [SerializeField] private int defaultCrystal = 0;

        public int Gold { get; private set; }
        public int Lives { get; private set; }
        public int Crystal { get; private set; }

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
                costConfig = Resources.Load<CostConfig>("Configs/CostConfig");
                if (costConfig == null)
                    Debug.LogWarning("EconomyManager: Failed to load CostConfig from Resources/Configs/CostConfig. Using fallback values.");
            }

            Gold = defaultGold;
            Lives = defaultLives;
            Crystal = defaultCrystal;
        }

        public int GetTowerCost(string towerType)
        {
            return costConfig != null ? costConfig.GetTowerCost(towerType) : 50;
        }

        public int GetUpgradeCost(int currentLevel)
        {
            return costConfig != null ? costConfig.GetUpgradeCost(currentLevel) : 999;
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

        public bool SpendGold(int cost)
        {
            if (Gold < cost) return false;
            Gold -= cost;
            EventBus.Publish(new GoldChangedEvent { CurrentGold = Gold, Delta = -cost });
            return true;
        }

        public void EarnGold(int amount)
        {
            Gold += amount;
            EventBus.Publish(new GoldChangedEvent { CurrentGold = Gold, Delta = amount });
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

        public void EarnCrystal(int amount)
        {
            Crystal += amount;
            EventBus.Publish(new CrystalChangedEvent { CurrentCrystal = Crystal, Delta = amount });
        }

        public bool SpendCrystal(int amount)
        {
            if (Crystal < amount) return false;
            Crystal -= amount;
            EventBus.Publish(new CrystalChangedEvent { CurrentCrystal = Crystal, Delta = -amount });
            return true;
        }
    }
}
