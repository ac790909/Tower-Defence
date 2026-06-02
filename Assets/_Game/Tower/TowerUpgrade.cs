using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Economy;

namespace TowerDefense.Tower
{
    public class TowerUpgrade : MonoBehaviour
    {
        [SerializeField] private TowerBase towerBase;
        private bool isSelling = false;

        private void Start()
        {
            if (towerBase == null)
                towerBase = GetComponent<TowerBase>();
        }

        public bool CanUpgrade()
        {
            if (towerBase == null) return false;
            if (!towerBase.CanUpgrade()) return false;

            int cost = towerBase.GetUpgradeCost();
            return EconomyManager.Instance.CanAfford(cost);
        }

        public void Upgrade()
        {
            if (towerBase == null) return;
            if (!towerBase.CanUpgrade()) return;

            int cost = towerBase.GetUpgradeCost();
            if (!EconomyManager.Instance.SpendGold(cost)) return;

            towerBase.Upgrade();

            EventBus.Publish(new TowerUpgradedEvent
            {
                Tower = towerBase.gameObject,
                Cost = cost,
                NewLevel = towerBase.CurrentLevel
            });
        }

        public void Sell()
        {
            // Prevent double-sell from rapid double-click
            if (towerBase == null || isSelling) return;
            isSelling = true;

            int refund = towerBase.GetSellRefund();
            EconomyManager.Instance.EarnGold(refund);

            EventBus.Publish(new TowerSoldEvent
            {
                Tower = towerBase.gameObject,
                Refund = refund
            });

            Destroy(towerBase.gameObject);
        }

        public int GetUpgradeCost()
        {
            return towerBase != null ? towerBase.GetUpgradeCost() : int.MaxValue;
        }

        public int GetSellRefund()
        {
            return towerBase != null ? towerBase.GetSellRefund() : 0;
        }
    }
}
