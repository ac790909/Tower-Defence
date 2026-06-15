using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using TowerDefense.Core;
using TowerDefense.Economy;

namespace TowerDefense.Tower
{
    public class TowerBase : MonoBehaviour, IPointerClickHandler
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
        [SerializeField] private TowerDefense.Tower.CounterAbility activeCounters = TowerDefense.Tower.CounterAbility.None;

        public TowerConfig Config => towerConfig;
        public string TowerType => towerType;
        public int CurrentLevel => currentLevel;
        public int TotalSpent => totalSpent;
        public int MaxLevel => towerConfig != null ? towerConfig.MaxLevel : 0;
        public Transform FirePoint => firePoint;
        public TowerDefense.Tower.CounterAbility ActiveCounters => activeCounters;

        // 已选择的分支索引（第 N 次升级选了哪个分支）
        private List<int> selectedBranches = new List<int>();
        private TowerConfig.TowerLevelStats currentStats;
        private GameObject currentModel;
        private bool isPlaced = false;
        private Collider clickCollider;

        private void Start()
        {
            // 不做任何事 — TowerPlacer 通过 Initialize() 完成初始化
            // 在此调用 ApplyStats() 如果 modelPrefab 引用了完整炮塔预制体（含 TowerBase/TowerController）
            // 会导致 Instantiate → Start() → 无限递归
        }

        public void Initialize(string type, TowerConfig config, int startLevel = 1)
        {
            towerType = type;
            towerConfig = config;
            currentLevel = startLevel;
            totalSpent = config.buildCost;
            isPlaced = true;
            selectedBranches.Clear();

            // 初始化基础等级的反制能力（upgradeTree[0] 的 Lv.1 分支）
            activeCounters = CounterAbility.None;
            if (towerConfig != null && towerConfig.upgradeTree != null && towerConfig.upgradeTree.Length > 0)
            {
                var baseBranch = towerConfig.upgradeTree[0]?.branches;
                if (baseBranch != null && baseBranch.Length > 0 && baseBranch[0] != null)
                    activeCounters = baseBranch[0].counterAbility;
            }

            ApplyStats();
            EnsureClickCollider();

            // 直接通知 TowerController（避免脚本执行顺序导致 Start() 中读不到 config）
            var tc = GetComponent<TowerController>();
            if (tc != null) tc.OnConfigReady(config);
        }

        public void OnPlaced()
        {
            isPlaced = true;
            if (rangeIndicator != null)
                rangeIndicator.SetActive(false);
            EnsureClickCollider();

            // 直接为 Buff 塔创建自身光环
            if (towerConfig != null && towerConfig.auraPrefab != null)
            {
                var aura = Instantiate(towerConfig.auraPrefab, transform.position, Quaternion.identity, transform);
            }

            // 立即触发一次非投射物策略，确保被增益友方塔获得特效
            var tc = GetComponent<TowerController>();
            if (tc != null && towerConfig != null && towerConfig.attackStrategy != null && !towerConfig.attackStrategy.RequiresProjectile)
            {
                var stats = GetCurrentStats();
                if (stats != null) towerConfig.attackStrategy.Execute(tc, null, stats);
            }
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
                clickCollider.isTrigger = false;
            }
        }

        private void OnMouseDown()
        {
            // OnMouseDown may not work with PhysicsRaycaster active.
            // Use IPointerClickHandler.OnPointerClick instead.
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!isPlaced) return;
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

            // 找出产生当前等级的升级所属的树索引和分支索引
            // upgradeTree[0] → Lv.2, upgradeTree[1] → Lv.3
            int upgradeTreeIndex = currentLevel - 2; // Lv.1=-1, Lv.2=0, Lv.3=1
            bool hasUpgradeData = upgradeTreeIndex >= 0
                && selectedBranches.Count > upgradeTreeIndex;

            TowerConfig.TowerLevelStats newStats = null;

            if (hasUpgradeData)
            {
                // 从产生当前等级的升级分支获取属性
                int branchIndex = selectedBranches[upgradeTreeIndex];
                var branches = towerConfig.GetBranchesForLevel(upgradeTreeIndex + 1);
                if (branches != null && branchIndex >= 0 && branchIndex < branches.Length)
                    newStats = branches[branchIndex]?.stats;
            }

            // 回退：level 1 或分支查找失败
            if (newStats == null)
                newStats = towerConfig.GetStats(currentLevel);

            currentStats = newStats;
            if (currentStats == null) return;

            // 模型切换
            if (currentModel != null)
                Destroy(currentModel);

            GameObject modelToUse = towerConfig.modelPrefab;
            Material mat = currentStats.levelMaterial;

            // 分支模型/材质覆盖
            if (hasUpgradeData)
            {
                int branchIndex = selectedBranches[upgradeTreeIndex];
                var branches = towerConfig.GetBranchesForLevel(upgradeTreeIndex + 1);
                if (branches != null && branchIndex >= 0 && branchIndex < branches.Length)
                {
                    var branch = branches[branchIndex];
                    if (branch != null)
                    {
                        if (branch.modelPrefab != null) modelToUse = branch.modelPrefab;
                        if (branch.materialOverride != null) mat = branch.materialOverride;
                    }
                }
            }

            if (modelToUse != null)
            {
                // 防止自嵌套：如果 modelPrefab 指向的预制体自身包含 TowerBase（即完整塔预制体），
                // 说明不需要额外模型实例，跳过 Instantiate 避免无限递归。
                if (modelToUse.GetComponent<TowerBase>() != null)
                {
                    currentModel = null;
                    return;
                }

                currentModel = Instantiate(modelToUse, transform.position, transform.rotation, transform);
                currentModel.transform.localScale = Vector3.one * currentStats.modelScale;

                if (mat != null)
                {
                    var modelRenderers = currentModel.GetComponentsInChildren<Renderer>();
                    foreach (var mr in modelRenderers)
                        mr.sharedMaterial = mat;
                }
            }

            if (rangeIndicator != null)
            {
                float range = currentStats.range;
                rangeIndicator.transform.localScale = Vector3.one * range * 2f;
                rangeIndicator.SetActive(false);
            }
        }

        /// <summary>获取当前属性</summary>
        public TowerConfig.TowerLevelStats GetCurrentStats()
        {
            return currentStats ?? towerConfig?.GetStats(currentLevel);
        }

        /// <summary>获取当前等级的可用分支选项</summary>
        public TowerConfig.UpgradeBranch[] GetUpgradeOptions()
        {
            if (towerConfig == null) return null;
            // upgradeTree[0] = 1→2 的分支，upgradeTree[1] = 2→3 的分支
            return towerConfig.GetBranchesForLevel(currentLevel);
        }

        public bool HasBranchesForNextLevel()
        {
            return GetUpgradeOptions() != null;
        }

        public bool CanUpgrade()
        {
            return currentLevel < MaxLevel;
        }

        /// <summary>线性升级花费（回退值 — 分支升级优先使用 costOverride）</summary>
        public int GetUpgradeCost()
        {
            if (!CanUpgrade()) return int.MaxValue;
            if (towerConfig == null) return 999;
            // 尝试第一分支的 costOverride
            var branches = towerConfig.GetBranchesForLevel(currentLevel);
            if (branches != null && branches.Length > 0 && branches[0] != null && branches[0].costOverride > 0)
                return branches[0].costOverride;
            // 回退：建造成本的 2 倍
            return towerConfig.buildCost * 2;
        }

        /// <summary>获取指定分支的升级花费（分支可覆盖价格）</summary>
        public int GetBranchUpgradeCost(int branchIndex)
        {
            if (!CanUpgrade()) return int.MaxValue;
            var branches = towerConfig?.GetBranchesForLevel(currentLevel);
            if (branches != null && branchIndex >= 0 && branchIndex < branches.Length)
            {
                if (branches[branchIndex]?.costOverride > 0)
                    return branches[branchIndex].costOverride;
            }
            return GetUpgradeCost();
        }

        /// <summary>分支升级</summary>
        public void Upgrade(int branchIndex)
        {
            if (!CanUpgrade()) return;
            currentLevel++;
            selectedBranches.Add(branchIndex);
            ApplyStats();

            // 累加新分支的 CounterAbility
            var branches = towerConfig?.GetBranchesForLevel(currentLevel - 1);
            if (branches != null && branchIndex >= 0 && branchIndex < branches.Length)
            {
                var branch = branches[branchIndex];
                if (branch != null)
                    activeCounters |= branch.counterAbility;
            }

            var audioMgr = Audio.AudioManager.Instance;
            if (audioMgr != null && towerConfig != null && towerConfig.upgradeSound != null)
                audioMgr.PlaySFX(towerConfig.upgradeSound);
        }

        /// <summary>记录额外花费（用于出售退款计算）</summary>
        public void AddToTotalSpent(int amount)
        {
            totalSpent += amount;
        }

        public int GetSellRefund()
        {
            return EconomyManager.Instance?.GetRefund(totalSpent) ?? Mathf.RoundToInt(totalSpent * 0.6f);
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
