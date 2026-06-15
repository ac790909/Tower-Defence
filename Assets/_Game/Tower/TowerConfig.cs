using UnityEngine;
using TowerDefense.Tower.Attack;
using TowerDefense.Tower.Targeting;

namespace TowerDefense.Tower
{
    /// <summary>
    /// 炮塔应对高级属性的能力（Flags 枚举，可组合）。
    /// 只解锁"能不能做"的权限，不加伤害乘数。
    /// </summary>
    [System.Flags]
    public enum CounterAbility
    {
        None         = 0,
        RevealStealth = 1 << 0,  // 反隐 — 可锁定隐身敌人
        ArmorPierce  = 1 << 1,   // 破甲 — 无视 ArmoredAbility 减伤
        AntiHeal     = 1 << 2,   // 禁疗 — 目标无法被治疗/回复
        EnableAir    = 1 << 3,   // 解锁对空 — 可攻击飞行敌人
    }

    /// <summary>
    /// 炮塔攻击类型 — 决定对敌人护甲的伤害乘数
    /// </summary>
    public enum AttackType
    {
        Physical,    // 物理（箭塔、狙击）
        Magic,       // 魔法（魔法塔、特斯拉）
        Explosive,   // 爆炸（加农炮）
        Frost,       // 冰霜
    }

    [CreateAssetMenu(fileName = "TowerConfig", menuName = "Tower Defense/Config/Tower Config")]
    public class TowerConfig : ScriptableObject
    {
        [Header("基本信息")]
        public string towerName = "Tower";
        public string towerType = "Arrow";
        public string description;
        public GameObject modelPrefab;

        [Header("经济")]
        public int buildCost = 50;

        [Header("攻击策略")]
        public TowerAttackStrategy attackStrategy;

        [Header("瞄准模式")]
        public TargetingMode targetingMode = TargetingMode.Nearest;

        [Header("克制系统")]
        [Tooltip("炮塔的攻击类型，决定对敌人护甲的伤害乘数")]
        public AttackType attackType = AttackType.Physical;
        [Tooltip("能否攻击飞行敌人")]
        public bool canAttackAir = true;

        [Header("攻击")]
        public GameObject projectilePrefab;
        public AudioClip attackSound;
        public AudioClip upgradeSound;

        [Header("视觉效果")]
        [Tooltip("建造时播放的特效预制体")]
        public GameObject buildEffectPrefab;
        [Tooltip("升级时播放的特效预制体")]
        public GameObject upgradeEffectPrefab;
        [Tooltip("持续光环特效（如增益塔的 Buff 光环）")]
        public GameObject auraPrefab;
        [Tooltip("开火时在 FirePoint 播放的炮口闪光")]
        public GameObject muzzleFlashPrefab;

        [Header("分支升级树")]
        [Tooltip("每个元素代表一个等级的分支选项。branches.Length > 1 提供分支选择，= 1 为单一升级。")]
        public UpgradeLevel[] upgradeTree;

        [System.Serializable]
        public class TowerLevelStats
        {
            public int damage = 20;
            public float fireRate = 1f;
            public float range = 8f;
            public float projectileSpeed = 20f;
            public bool splashDamage = false;
            public float splashRadius = 3f;
            public bool slowEffect = false;
            public float slowAmount = 0.5f;
            public float slowDuration = 2f;
            public bool pierce = false;
            public int maxPierceCount = 0;
            public Material levelMaterial;
            public float modelScale = 1f;

            // 增益塔专用字段（0 = 使用策略默认值）
            public float buffDamageMultiplier = 0f;
            public float buffFireRateMultiplier = 0f;
        }

        [System.Serializable]
        public class UpgradeLevel
        {
            public string levelName = "升级";
            public UpgradeBranch[] branches;
        }

        [System.Serializable]
        public class UpgradeBranch
        {
            [Header("显示信息")]
            public string branchName = "强化";
            public string description = "";
            public Sprite icon;

            [Header("花费（0 = 使用全局升级价格）")]
            public int costOverride = 0;

            [Header("属性加成")]
            public TowerLevelStats stats;

            [Header("应对能力（不加伤害，只解锁权限）")]
            public CounterAbility counterAbility = CounterAbility.None;

            [Header("可选覆盖")]
            public TowerAttackStrategy attackStrategyOverride;
            public TargetingMode targetingModeOverride = TargetingMode.Nearest;
            public GameObject modelPrefab;
            public Material materialOverride;
        }

        /// <summary>
        /// 获取指定等级下次升级的分支选项。
        /// level 1 → upgradeTree[1]（Lv.1→Lv.2），level 2 → upgradeTree[2]（Lv.2→Lv.3）
        /// upgradeTree[0] 为 Lv.1 基础属性（无分支选择）。
        /// </summary>
        public UpgradeBranch[] GetBranchesForLevel(int level)
        {
            if (upgradeTree == null) return null;
            int index = level; // level 1→1, level 2→2 (skip upgradeTree[0]=base)
            if (index < 0 || index >= upgradeTree.Length) return null;
            return upgradeTree[index]?.branches;
        }

        /// <summary>
        /// 获取指定等级的属性（使用第一个分支属性）。
        /// upgradeTree[0] = Lv.1 基础（单分支）
        /// upgradeTree[1] = Lv.2 升级分支
        /// upgradeTree[2] = Lv.3 升级分支
        /// </summary>
        public TowerLevelStats GetStats(int level)
        {
            if (upgradeTree == null || upgradeTree.Length == 0)
            {
                Debug.LogError($"TowerConfig '{towerName}': upgradeTree is null or empty!");
                return null;
            }

            // Level 1: upgradeTree[0] 为 Lv.1 基础
            if (level == 1)
            {
                var b0 = upgradeTree[0]?.branches;
                if (b0 != null && b0.Length > 0 && b0[0] != null)
                    return b0[0].stats;
                return null;
            }

            // Level 2+: upgradeTree[level-1] 为对应等级的升级分支
            int treeIndex = level - 1; // Lv.2→1, Lv.3→2
            if (treeIndex < upgradeTree.Length)
            {
                var branches = upgradeTree[treeIndex]?.branches;
                if (branches != null && branches.Length > 0 && branches[0] != null)
                    return branches[0].stats;
            }

            Debug.LogError($"TowerConfig '{towerName}': no upgrade branches defined for level {level}!");
            return null;
        }

        /// <summary>获取指定分支的属性</summary>
        public TowerLevelStats GetBranchStats(int level, int branchIndex)
        {
            var branches = GetBranchesForLevel(level);
            if (branches == null || branchIndex < 0 || branchIndex >= branches.Length)
                return GetStats(level);
            return branches[branchIndex]?.stats;
        }

        /// <summary>最大等级 = upgradeTree 等级数（upgradeTree[0] 为 Lv.1 基础）</summary>
        public int MaxLevel
        {
            get
            {
                if (upgradeTree == null || upgradeTree.Length == 0)
                {
                    Debug.LogError($"TowerConfig '{towerName}': upgradeTree is null or empty!");
                    return 0;
                }
                return upgradeTree.Length;
            }
        }

#if UNITY_EDITOR
        /// <summary>
        /// 从等级数自动生成初始分支树。
        /// upgradeTree[0] = Lv.1 基础（单分支）
        /// upgradeTree[1] = Lv.1→Lv.2 升级分支
        /// upgradeTree[2] = Lv.2→Lv.3 升级分支
        /// </summary>
        [ContextMenu("Initialize Branch Tree")]
        public void InitializeBranchTree()
        {
            int currentBranchCount = (upgradeTree != null) ? upgradeTree.Length : 0;
            if (currentBranchCount > 0)
            {
                Debug.Log($"[{towerName}] upgradeTree already has {currentBranchCount} levels. To reset, set upgradeTree Size to 0 first.");
                return;
            }

            int levelCount = 3;
            upgradeTree = new UpgradeLevel[levelCount];
            var baseDefaults = new TowerLevelStats { damage = 10, fireRate = 1f, range = 7f, modelScale = 1f };

            upgradeTree[0] = new UpgradeLevel
            {
                levelName = "Lv.1 基础",
                branches = new UpgradeBranch[]
                {
                    new UpgradeBranch
                    {
                        branchName = "Lv.1 基础",
                        stats = baseDefaults
                    }
                }
            };

            for (int i = 0; i < levelCount - 1; i++)
            {
                int lvl = i + 2;
                upgradeTree[i + 1] = new UpgradeLevel
                {
                    levelName = $"Lv.{lvl - 1} → Lv.{lvl}",
                    branches = new UpgradeBranch[]
                    {
                        new UpgradeBranch
                        {
                            branchName = $"Lv.{lvl} 标准",
                            description = "标准升级",
                            stats = new TowerLevelStats
                            {
                                damage = 20 + i * 10,
                                fireRate = 1f + i * 0.1f,
                                range = 8f + i * 1f,
                                modelScale = 1f + i * 0.15f
                            }
                        }
                    }
                };
            }

            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log($"[{towerName}] Initialized branch tree for {levelCount} levels ({levelCount - 1} upgrades). " +
                "Expand upgradeTree in Inspector and adjust values.");
        }
#endif
    }
}
