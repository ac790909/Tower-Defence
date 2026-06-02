using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using TowerDefense.Core;
using TowerDefense.Audio;

namespace TowerDefense.Tower
{
    public class TowerBase : MonoBehaviour
    {
        [Header("Config")]
        [SerializeField] private TowerConfig towerConfig;
        [SerializeField] private string towerType = "Arrow";

        [Header("References")]
        [SerializeField] private Transform firePoint;
        [SerializeField] private GameObject rangeIndicator;

        [Header("Runtime Stats")]
        [SerializeField] private int currentLevel = 1;
        [SerializeField] private int totalSpent = 0;

        public TowerConfig Config => towerConfig;
        public string TowerType => towerType;
        public int CurrentLevel => currentLevel;
        public int TotalSpent => totalSpent;
        public int MaxLevel => towerConfig != null ? towerConfig.MaxLevel : 3;
        public Transform FirePoint => firePoint;

        private TowerConfig.TowerLevelStats currentStats;
        private GameObject currentModel;
        private bool isPlaced = false;
        private Collider clickCollider;

        private void Start()
        {
            if (towerConfig != null)
                ApplyStats();
        }

        public void Initialize(string type, TowerConfig config, int startLevel = 1)
        {
            towerType = type;
            towerConfig = config;
            currentLevel = startLevel;
            totalSpent = Economy.EconomyManager.Instance.GetTowerCost(type);
            isPlaced = true;
            ApplyStats();
            EnsureClickCollider();
        }

        public void OnPlaced()
        {
            isPlaced = true;
            if (rangeIndicator != null)
                rangeIndicator.SetActive(false);
            EnsureClickCollider();
        }

        private void EnsureClickCollider()
        {
            if (GetComponent<Collider>() == null)
            {
                clickCollider = gameObject.AddComponent<SphereCollider>();
                var sc = clickCollider as SphereCollider;
                if (sc != null)
                {
                    sc.radius = 1.5f;
                    sc.center = Vector3.zero;
                }
                clickCollider.isTrigger = true;
            }
        }

        // TODO: Consider migrating to IPointerClickHandler for event-system-based input.
        // PhysicsRaycaster is now added to the main camera in GameBootstrap to enable this.
        private void OnMouseDown()
        {
            if (!isPlaced) return;
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
            EventBus.Publish(new TowerSelectedEvent { Tower = gameObject });
            ShowRange(true);
        }

        public void Deselect()
        {
            ShowRange(false);
            EventBus.Publish(new TowerDeselectedEvent { });
        }

        private void ApplyStats()
        {
            if (towerConfig == null) return;
            currentStats = towerConfig.GetStats(currentLevel);
            if (currentStats == null) return;

            if (currentModel != null)
                Destroy(currentModel);

            if (towerConfig.modelPrefab != null)
            {
                currentModel = Instantiate(towerConfig.modelPrefab, transform.position, transform.rotation, transform);
                currentModel.transform.localScale = Vector3.one * currentStats.modelScale;

                if (currentStats.levelMaterial != null)
                {
                    var modelRenderers = currentModel.GetComponentsInChildren<Renderer>();
                    foreach (var mr in modelRenderers)
                        mr.sharedMaterial = currentStats.levelMaterial;
                }
            }

            if (rangeIndicator != null)
            {
                float range = currentStats.range;
                rangeIndicator.transform.localScale = Vector3.one * range * 2f;
                rangeIndicator.SetActive(false);
            }
        }

        public TowerConfig.TowerLevelStats GetCurrentStats()
        {
            return currentStats ?? towerConfig?.GetStats(currentLevel);
        }

        public bool CanUpgrade()
        {
            return currentLevel < MaxLevel;
        }

        public int GetUpgradeCost()
        {
            if (!CanUpgrade()) return int.MaxValue;
            return Economy.EconomyManager.Instance?.GetUpgradeCost(currentLevel) ?? 999;
        }

        public void Upgrade()
        {
            if (!CanUpgrade()) return;
            int cost = GetUpgradeCost();
            currentLevel++;
            totalSpent += cost;
            ApplyStats();

            // Play upgrade sound
            var audioMgr = Audio.AudioManager.Instance;
            if (audioMgr != null && towerConfig != null && towerConfig.upgradeSound != null)
                audioMgr.PlaySFX(towerConfig.upgradeSound);
        }

        public int GetSellRefund()
        {
            return Economy.EconomyManager.Instance?.GetRefund(totalSpent) ?? Mathf.RoundToInt(totalSpent * 0.6f);
        }

        public void ShowRange(bool show)
        {
            if (rangeIndicator != null)
                rangeIndicator.SetActive(show);
        }

        private void OnDestroy()
        {
            if (currentModel != null)
                Destroy(currentModel);
        }

        private void OnDrawGizmosSelected()
        {
            if (currentStats != null)
            {
                Gizmos.color = new Color(1, 0, 0, 0.15f);
                Gizmos.DrawWireSphere(transform.position, currentStats.range);
            }
        }
    }
}
