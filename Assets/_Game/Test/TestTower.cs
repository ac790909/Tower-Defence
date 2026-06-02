using UnityEngine;
using TowerDefense.Tower;
using TowerDefense.Economy;
using System.Reflection;

namespace TowerDefense.Test
{
    /// <summary>
    /// 塔子系统独立测试组件。
    /// 附加到场景任意 GameObject 上，运行时按 F4 触发测试。
    ///
    /// 测试内容:
    ///   1. 创建 TowerConfig 实例并配置 2 级数据
    ///   2. 创建 TowerBase 验证配置读取正确
    ///   3. 测试 CanUpgrade / GetUpgradeCost
    ///   4. 测试预览放置 StartPlacement / CancelPlacement
    ///
    /// 不依赖现成预制件，所有测试对象通过 ScriptableObject.CreateInstance
    /// 和 GameObject.CreatePrimitive 在运行时动态创建。
    /// </summary>
    public class TestTower : MonoBehaviour
    {
        [Header("Test Settings")]
        public KeyCode testKey = KeyCode.F4;

        // ── 测试用临时对象 ──
        private TowerConfig testConfig;
        private CostConfig testCostConfig;
        private GameObject economyRoot;
        private GameObject towerRoot;
        private TowerBase testTowerBase;
        private GameObject placerRoot;
        private TowerPlacer testPlacer;

        private int passCount = 0;
        private int failCount = 0;

        private void Start()
        {
            Debug.Log("[TestTower] Tower subsystem test ready. Press F4 to run.");
        }

        private void Update()
        {
            if (Input.GetKeyDown(testKey))
            {
                RunAllTests();
            }
        }

        // ══════════════════════════════════════════════════
        //  Test Runner
        // ══════════════════════════════════════════════════

        private void RunAllTests()
        {
            passCount = 0;
            failCount = 0;

            Debug.Log("═══════════════════════════════════════════");
            Debug.Log("  TestTower: Tower Subsystem Test Start");
            Debug.Log("═══════════════════════════════════════════");

            SetupTestEnvironment();

            Test1_TowerConfigCreation();
            Test2_TowerBaseConfigReading();
            Test3_UpgradeLogic();
            Test4_PlacementPreview();

            TeardownTestEnvironment();

            Debug.Log("═══════════════════════════════════════════");
            Debug.Log($"  TestTower: Complete — Pass={passCount}  Fail={failCount}");
            Debug.Log("═══════════════════════════════════════════");
        }

        // ══════════════════════════════════════════════════
        //  Environment Setup / Teardown
        // ══════════════════════════════════════════════════

        private void SetupTestEnvironment()
        {
            // ── CostConfig 创建 ──
            testCostConfig = ScriptableObject.CreateInstance<CostConfig>();
            testCostConfig.arrowTowerCost = 50;
            testCostConfig.cannonTowerCost = 80;
            testCostConfig.magicTowerCost = 60;
            testCostConfig.sniperTowerCost = 120;
            testCostConfig.upgradeCosts = new int[] { 80, 150, 250 };
            testCostConfig.sellRefundRate = 0.6f;

            // ── EconomyManager 创建（如场景中不存在） ──
            if (EconomyManager.Instance == null)
            {
                economyRoot = new GameObject("[TestTower] EconomyManager");
                var eco = economyRoot.AddComponent<EconomyManager>();

                // 通过反射注入测试用 CostConfig（costConfig 为 [SerializeField] private）
                var costConfigField = typeof(EconomyManager)
                    .GetField("costConfig", BindingFlags.Instance | BindingFlags.NonPublic);
                if (costConfigField != null)
                {
                    costConfigField.SetValue(eco, testCostConfig);
                }
                else
                {
                    Debug.LogWarning("[TestTower] Could not find EconomyManager.costConfig field via reflection.");
                }
            }

            // ── TowerConfig 创建 ──
            testConfig = ScriptableObject.CreateInstance<TowerConfig>();
            testConfig.towerName = "TestArrowTower";
            testConfig.towerType = "Arrow";

            // 为测试 ApplyStats 中的模型逻辑，创建一个简单 Cube 作为 modelPrefab
            GameObject modelPrefab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            modelPrefab.name = "TestTowerModel";
            modelPrefab.transform.localScale = Vector3.one; // will be overridden by modelScale
            // 移除碰撞体避免在测试场景中产生干扰
            Object.DestroyImmediate(modelPrefab.GetComponent<Collider>());
            modelPrefab.SetActive(false);
            testConfig.modelPrefab = modelPrefab;

            // 配置 2 级数据
            testConfig.levelStats = new TowerConfig.TowerLevelStats[2];

            testConfig.levelStats[0] = new TowerConfig.TowerLevelStats
            {
                damage = 20,
                fireRate = 1f,
                range = 8f,
                projectileSpeed = 20f,
                splashDamage = false,
                pierce = false,
                modelScale = 1f
            };

            testConfig.levelStats[1] = new TowerConfig.TowerLevelStats
            {
                damage = 40,
                fireRate = 1.5f,
                range = 10f,
                projectileSpeed = 25f,
                splashDamage = true,
                splashRadius = 3f,
                pierce = true,
                maxPierceCount = 2,
                modelScale = 1.2f
            };

            // ── TowerBase 创建 ──
            towerRoot = new GameObject("[TestTower] TowerBase");
            testTowerBase = towerRoot.AddComponent<TowerBase>();

            // 通过反射设置 firePoint（默认空引用，防止 TowerAttack 等下游报错）
            var firePointGO = new GameObject("FirePoint");
            firePointGO.transform.SetParent(towerRoot.transform);
            var firePointField = typeof(TowerBase)
                .GetField("firePoint", BindingFlags.Instance | BindingFlags.NonPublic);
            firePointField?.SetValue(testTowerBase, firePointGO.transform);

            // ── TowerPlacer 创建 ──
            placerRoot = new GameObject("[TestTower] TowerPlacer");
            testPlacer = placerRoot.AddComponent<TowerPlacer>();
        }

        private void TeardownTestEnvironment()
        {
            // 按创建逆序销毁，避免残留引用

            if (testConfig != null && testConfig.modelPrefab != null)
            {
                Object.DestroyImmediate(testConfig.modelPrefab);
            }

            if (testConfig != null)
            {
                Object.DestroyImmediate(testConfig);
                testConfig = null;
            }

            if (testCostConfig != null)
            {
                Object.DestroyImmediate(testCostConfig);
                testCostConfig = null;
            }

            if (towerRoot != null)
            {
                Object.DestroyImmediate(towerRoot);
                towerRoot = null;
            }

            if (placerRoot != null)
            {
                Object.DestroyImmediate(placerRoot);
                placerRoot = null;
            }

            if (economyRoot != null)
            {
                Object.DestroyImmediate(economyRoot);
                economyRoot = null;
            }
        }

        // ══════════════════════════════════════════════════
        //  Test 1: TowerConfig Creation
        // ══════════════════════════════════════════════════

        private void Test1_TowerConfigCreation()
        {
            Debug.Log("--- [Test 1] TowerConfig Creation ---");

            bool allPass = true;

            // 验证 MaxLevel
            bool maxLevelOK = testConfig.MaxLevel == 2;
            if (!maxLevelOK)
            {
                Debug.LogError($"[FAIL] MaxLevel expected 2, got {testConfig.MaxLevel}");
            }
            allPass &= maxLevelOK;

            // 验证 GetStats 读取 Lv1
            var lv1 = testConfig.GetStats(1);
            bool lv1OK = lv1 != null
                         && lv1.damage == 20
                         && Mathf.Approximately(lv1.fireRate, 1f)
                         && Mathf.Approximately(lv1.range, 8f)
                         && Mathf.Approximately(lv1.projectileSpeed, 20f)
                         && Mathf.Approximately(lv1.modelScale, 1f);
            if (!lv1OK)
            {
                Debug.LogError($"[FAIL] Lv1 stats mismatch: damage={lv1?.damage} fireRate={lv1?.fireRate} range={lv1?.range} speed={lv1?.projectileSpeed} scale={lv1?.modelScale}");
            }
            allPass &= lv1OK;

            // 验证 GetStats 读取 Lv2
            var lv2 = testConfig.GetStats(2);
            bool lv2OK = lv2 != null
                         && lv2.damage == 40
                         && Mathf.Approximately(lv2.fireRate, 1.5f)
                         && Mathf.Approximately(lv2.range, 10f)
                         && Mathf.Approximately(lv2.projectileSpeed, 25f)
                         && lv2.splashDamage == true
                         && lv2.pierce == true
                         && lv2.maxPierceCount == 2
                         && Mathf.Approximately(lv2.modelScale, 1.2f);
            if (!lv2OK)
            {
                Debug.LogError($"[FAIL] Lv2 stats mismatch: damage={lv2?.damage} range={lv2?.range} splash={lv2?.splashDamage} pierce={lv2?.pierce}");
            }
            allPass &= lv2OK;

            // 验证越界访问（clamp 行为）
            var lvClamped = testConfig.GetStats(99);
            bool clampOK = lvClamped != null && lvClamped.damage == 40;
            if (!clampOK)
            {
                Debug.LogError($"[FAIL] GetStats(99) should clamp to last level, got damage={lvClamped?.damage}");
            }
            allPass &= clampOK;

            // 验证 name / type
            bool nameOK = testConfig.towerName == "TestArrowTower";
            bool typeOK = testConfig.towerType == "Arrow";

            LogResult("Test 1: TowerConfig Creation", allPass && nameOK && typeOK);
        }

        // ══════════════════════════════════════════════════
        //  Test 2: TowerBase Config Reading
        // ══════════════════════════════════════════════════

        private void Test2_TowerBaseConfigReading()
        {
            Debug.Log("--- [Test 2] TowerBase Config Reading ---");

            // 使用 Initialize 方法设置 TowerBase
            // 这需要 EconomyManager 已就绪（SetupTestEnvironment 中已创建）
            testTowerBase.Initialize("Arrow", testConfig, 1);
            // Initialize 内部已调用 ApplyStats()，配置已应用

            bool allPass = true;

            // 验证 Config 引用
            bool configRefOK = testTowerBase.Config == testConfig;
            if (!configRefOK)
            {
                Debug.LogError("[FAIL] TowerBase.Config does not match assigned config");
            }
            allPass &= configRefOK;

            // 验证 TowerType
            bool typeOK = testTowerBase.TowerType == "Arrow";
            if (!typeOK)
            {
                Debug.LogError($"[FAIL] TowerBase.TowerType expected 'Arrow', got '{testTowerBase.TowerType}'");
            }
            allPass &= typeOK;

            // 验证 CurrentLevel / MaxLevel
            bool levelOK = testTowerBase.CurrentLevel == 1 && testTowerBase.MaxLevel == 2;
            if (!levelOK)
            {
                Debug.LogError($"[FAIL] TowerBase level: current={testTowerBase.CurrentLevel} max={testTowerBase.MaxLevel}");
            }
            allPass &= levelOK;

            // 验证 GetCurrentStats 读取正确
            var stats = testTowerBase.GetCurrentStats();
            bool statsOK = stats != null
                           && stats.damage == 20
                           && Mathf.Approximately(stats.range, 8f)
                           && Mathf.Approximately(stats.fireRate, 1f);
            if (!statsOK)
            {
                Debug.LogError($"[FAIL] GetCurrentStats mismatch: damage={stats?.damage} range={stats?.range} fireRate={stats?.fireRate}");
            }
            allPass &= statsOK;

            // 验证模型已生成（ApplyStats 应实例化 modelPrefab）
            // 通过检查 TowerBase 的子对象中是否有名为 "TestTowerModel(Clone)" 的对象
            bool modelOK = false;
            foreach (Transform child in towerRoot.transform)
            {
                if (child.name.StartsWith("TestTowerModel"))
                {
                    modelOK = true;
                    // 验证 Lv1 的 modelScale = 1f
                    bool scaleOK = Mathf.Approximately(child.localScale.x, 1f);
                    if (!scaleOK)
                    {
                        Debug.LogError($"[FAIL] Model scale expected 1, got {child.localScale.x}");
                    }
                    allPass &= scaleOK;
                    break;
                }
            }
            if (!modelOK)
            {
                Debug.LogError("[FAIL] TowerBase did not instantiate model from config.modelPrefab");
            }
            allPass &= modelOK;

            // 验证 FirePoint 引用
            bool firePointOK = testTowerBase.FirePoint != null;
            if (!firePointOK)
            {
                Debug.LogError("[FAIL] TowerBase.FirePoint is null");
            }
            allPass &= firePointOK;

            LogResult("Test 2: TowerBase Config Reading", allPass);
        }

        // ══════════════════════════════════════════════════
        //  Test 3: CanUpgrade / GetUpgradeCost
        // ══════════════════════════════════════════════════

        private void Test3_UpgradeLogic()
        {
            Debug.Log("--- [Test 3] CanUpgrade / GetUpgradeCost ---");

            bool allPass = true;

            // ── 场景 A: currentLevel=1, MaxLevel=2 → 可升级 ──
            {
                // TowerBase 当前 level 仍是 1（来自 Test2）
                bool canUp1 = testTowerBase.CanUpgrade();
                int cost1 = testTowerBase.GetUpgradeCost();

                if (!canUp1)
                {
                    Debug.LogError("[FAIL] CanUpgrade should be true at level 1 (MaxLevel=2)");
                }
                // upgradeCosts[0] = 80, EconomyManager 已配置
                if (cost1 != 80)
                {
                    Debug.LogError($"[FAIL] GetUpgradeCost at level 1 expected 80, got {cost1}");
                }

                allPass &= canUp1 && (cost1 == 80);
                Debug.Log($"[TestTower]   Level=1 → CanUpgrade={canUp1}  Cost={cost1} (expected 80)");
            }

            // ── 场景 B: currentLevel=2, MaxLevel=2 → 不可升级 ──
            {
                // 通过反射提级
                var levelField = typeof(TowerBase)
                    .GetField("currentLevel", BindingFlags.Instance | BindingFlags.NonPublic);
                levelField?.SetValue(testTowerBase, 2);

                // 提级后应重新 ApplyStats
                var applyStatsMethod = typeof(TowerBase)
                    .GetMethod("ApplyStats", BindingFlags.Instance | BindingFlags.NonPublic);
                applyStatsMethod?.Invoke(testTowerBase, null);

                bool canUp2 = testTowerBase.CanUpgrade();
                int cost2 = testTowerBase.GetUpgradeCost();

                if (canUp2)
                {
                    Debug.LogError("[FAIL] CanUpgrade should be false at level 2 (MaxLevel=2)");
                }
                if (cost2 != int.MaxValue)
                {
                    Debug.LogError($"[FAIL] GetUpgradeCost should be int.MaxValue when at max level, got {cost2}");
                }

                allPass &= !canUp2 && (cost2 == int.MaxValue);
                Debug.Log($"[TestTower]   Level=2 → CanUpgrade={canUp2}  Cost={cost2} (expected int.MaxValue)");
            }

            // ── 场景 C: 提级后 stats 更新验证 ──
            {
                // 升级到 Lv2 后 stats 应为 Lv2 数据
                var stats = testTowerBase.GetCurrentStats();
                bool statsOK = stats != null && stats.damage == 40 && Mathf.Approximately(stats.range, 10f);
                if (!statsOK)
                {
                    Debug.LogError($"[FAIL] After upgrading to Lv2, stats expected damage=40 range=10, got damage={stats?.damage} range={stats?.range}");
                }
                allPass &= statsOK;

                // 模型 scale 应变为 1.2
                bool modelScaleOK = false;
                foreach (Transform child in towerRoot.transform)
                {
                    if (child.name.StartsWith("TestTowerModel"))
                    {
                        modelScaleOK = Mathf.Approximately(child.localScale.x, 1.2f);
                        if (!modelScaleOK)
                        {
                            Debug.LogError($"[FAIL] Model scale expected 1.2 after Lv2 upgrade, got {child.localScale.x}");
                        }
                        break;
                    }
                }
                allPass &= modelScaleOK;
                Debug.Log($"[TestTower]   Stats after upgrade: damage={stats?.damage} range={stats?.range} scaleOK={modelScaleOK}");
            }

            // ── 场景 D: Config 无 levelStats 时 MaxLevel 应返回 0 ──
            {
                // 创建空 Config 验证边界情况
                var emptyConfig = ScriptableObject.CreateInstance<TowerConfig>();
                bool emptyMaxOK = emptyConfig.MaxLevel == 0;
                if (!emptyMaxOK)
                {
                    Debug.LogError($"[FAIL] Empty TowerConfig.MaxLevel expected 0, got {emptyConfig.MaxLevel}");
                }
                Object.DestroyImmediate(emptyConfig);
                allPass &= emptyMaxOK;
            }

            LogResult("Test 3: CanUpgrade / GetUpgradeCost", allPass);
        }

        // ══════════════════════════════════════════════════
        //  Test 4: StartPlacement / CancelPlacement
        // ══════════════════════════════════════════════════

        private void Test4_PlacementPreview()
        {
            Debug.Log("--- [Test 4] StartPlacement / CancelPlacement ---");

            bool allPass = true;

            // ── 准备 TowerPlacer 所需的预制件引用 ──
            // 创建简单 Cube 作为测试用 towerPrefab
            GameObject testPrefab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            testPrefab.name = "TestTower_Preview";
            testPrefab.SetActive(false);

            // 确保预制件上有 TowerBase 组件（TowerPlacer 在 IsValidPlacement 中会检查）
            // 但这里只是测试 StartPlacement/CancelPlacement，不需要完整功能
            // 所以不添加 TowerBase

            // 通过反射设置 TowerPlacer 的 serialized 字段
            var prefabsField = typeof(TowerPlacer)
                .GetField("towerPrefabs", BindingFlags.Instance | BindingFlags.NonPublic);
            prefabsField?.SetValue(testPlacer, new GameObject[] { testPrefab });

            var typeNamesField = typeof(TowerPlacer)
                .GetField("towerTypeNames", BindingFlags.Instance | BindingFlags.NonPublic);
            typeNamesField?.SetValue(testPlacer, new string[] { "Arrow" });

            // ── 初始状态 ──
            bool initiallyPlacing = testPlacer.IsPlacing;
            if (initiallyPlacing)
            {
                Debug.LogError("[FAIL] TowerPlacer should NOT be placing initially");
            }
            allPass &= !initiallyPlacing;
            Debug.Log($"[TestTower]   Initial IsPlacing={initiallyPlacing} (expected false)");

            // ── StartPlacement ──
            testPlacer.StartPlacement("Arrow");
            bool afterStart = testPlacer.IsPlacing;
            if (!afterStart)
            {
                Debug.LogError("[FAIL] TowerPlacer.IsPlacing should be true after StartPlacement");
            }
            allPass &= afterStart;
            Debug.Log($"[TestTower]   After StartPlacement(Arrow) → IsPlacing={afterStart} (expected true)");

            // ── CancelPlacement ──
            testPlacer.CancelPlacement();
            bool afterCancel = testPlacer.IsPlacing;
            if (afterCancel)
            {
                Debug.LogError("[FAIL] TowerPlacer.IsPlacing should be false after CancelPlacement");
            }
            allPass &= !afterCancel;
            Debug.Log($"[TestTower]   After CancelPlacement → IsPlacing={afterCancel} (expected false)");

            // ── 重复取消（应安全无报错） ──
            testPlacer.CancelPlacement();
            bool afterDoubleCancel = testPlacer.IsPlacing;
            if (afterDoubleCancel)
            {
                Debug.LogError("[FAIL] Double CancelPlacement should remain false");
            }
            allPass &= !afterDoubleCancel;
            Debug.Log($"[TestTower]   Double Cancel → IsPlacing={afterDoubleCancel} (expected false)");

            // ── 清除测试预制件 ──
            Object.DestroyImmediate(testPrefab);

            LogResult("Test 4: StartPlacement / CancelPlacement", allPass);
        }

        // ══════════════════════════════════════════════════
        //  Helpers
        // ══════════════════════════════════════════════════

        private void LogResult(string testName, bool passed)
        {
            if (passed)
            {
                passCount++;
                Debug.Log($"[PASS] {testName}");
            }
            else
            {
                failCount++;
                Debug.LogError($"[FAIL] {testName}");
            }
        }
    }
}
