using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Economy;
using TowerDefense.Effects;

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
            if (towerBase == null) towerBase = GetComponent<TowerBase>();
            if (towerBase == null) return false;
            if (!towerBase.CanUpgrade()) return false;

            int cost = towerBase.GetUpgradeCost();
            return EconomyManager.Instance.CanAfford(cost);
        }

        /// <summary>检查是否可以升级到指定分支</summary>
        public bool CanUpgradeToBranch(int branchIndex)
        {
            if (towerBase == null) towerBase = GetComponent<TowerBase>();
            if (towerBase == null) return false;
            if (!towerBase.CanUpgrade()) return false;

            int cost = towerBase.GetBranchUpgradeCost(branchIndex);
            return EconomyManager.Instance.CanAfford(cost);
        }

        /// <summary>线性升级（默认分支 0）</summary>
        public void Upgrade()
        {
            Upgrade(0);
        }

        /// <summary>分支升级</summary>
        public void Upgrade(int branchIndex)
        {
            if (towerBase == null) towerBase = GetComponent<TowerBase>();
            if (towerBase == null) return;
            if (!CanUpgradeToBranch(branchIndex)) return;

            int cost = towerBase.GetBranchUpgradeCost(branchIndex);
            if (!EconomyManager.Instance.SpendGold(cost)) return;

            towerBase.Upgrade(branchIndex);
            towerBase.AddToTotalSpent(cost);

            // 升级特效 — 简约金色粒子柱
            var upgradeFX = towerBase?.Config?.upgradeEffectPrefab;
            if (upgradeFX != null)
            {
                var fx = Instantiate(upgradeFX, transform.position + Vector3.up * 0.3f, Quaternion.identity);
                fx.transform.localScale = Vector3.one * 0.6f;
                Object.Destroy(fx, 1.5f);
            }
            else
            {
                var psGO = new GameObject("UpgradeSpark");
                psGO.transform.position = transform.position + Vector3.up * 0.3f;
                var ps = psGO.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.startColor = new Color(1f, 0.85f, 0.2f);
                main.startSize = 0.08f;
                main.startLifetime = 0.6f;
                main.maxParticles = 15;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var emit = ps.emission;
                emit.enabled = true;
                emit.rateOverTime = 30;
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 15f;
                shape.radius = 0.2f;
                var vel = ps.velocityOverLifetime;
                vel.enabled = true;
                vel.y = new ParticleSystem.MinMaxCurve(1.5f);
                Object.Destroy(psGO, 1.5f);
            }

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
