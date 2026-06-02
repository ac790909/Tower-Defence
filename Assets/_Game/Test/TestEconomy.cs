using System.Reflection;
using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Economy;

namespace TowerDefense.Test
{
    /// <summary>
    /// 经济系统独立测试组件。
    /// 挂到空场景的任意 GameObject 上，运行时按 F2 触发测试。
    /// 自己创建 EconomyManager 和 CostConfig 实例，不依赖其他子系统。
    /// </summary>
    public class TestEconomy : MonoBehaviour
    {
        private int passCount;
        private int failCount;
        private EconomyManager eco;
        private CostConfig costConfig;
        private GameObject ecoGO;

        private void Start()
        {
            Debug.Log("================================================");
            Debug.Log("TestEconomy: 按 F2 执行经济系统测试");
            Debug.Log("================================================");
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F2))
            {
                RunAllTests();
            }
        }

        // ───────── 测试入口 ─────────

        private void RunAllTests()
        {
            passCount = 0;
            failCount = 0;
            Debug.Log("================================================");
            Debug.Log("TestEconomy: 开始测试");
            Debug.Log("================================================");

            Setup();

            TestGoldEarnSpend();
            TestCanAfford();
            TestLoseLife();
            TestLoseLifeToZero();
            TestCostConfig();
            TestReset();

            Teardown();

            Debug.Log("================================================");
            Debug.Log($"TestEconomy: 完成 — PASS={passCount}  FAIL={failCount}");
            Debug.Log("================================================");
        }

        // ───────── 夹具 ─────────

        private void Setup()
        {
            // 清理上一次运行的 singleton 残留
            ClearEconomySingleton();

            // 创建测试用的 CostConfig（ScriptableObject，不需要 Resources 加载）
            costConfig = ScriptableObject.CreateInstance<CostConfig>();
            costConfig.arrowTowerCost = 50;
            costConfig.cannonTowerCost = 80;
            costConfig.magicTowerCost = 60;
            costConfig.sniperTowerCost = 120;
            costConfig.upgradeCosts = new[] { 80, 150, 250 };

            // 创建测试用的 EconomyManager
            ecoGO = new GameObject("TestEconomy_Manager") { hideFlags = HideFlags.HideAndDontSave };
            eco = ecoGO.AddComponent<EconomyManager>();

            // costConfig 是 [SerializeField] private 字段，通过反射注入测试实例
            var field = typeof(EconomyManager).GetField("costConfig",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (field != null)
            {
                field.SetValue(eco, costConfig);
                Debug.Log("[TestEconomy] CostConfig injected into EconomyManager");
            }
            else
            {
                Debug.LogWarning("[TestEconomy] costConfig field not found — tests may use fallback values");
            }

            // 重置到已知的初始状态
            eco.ResetGold(200);
            eco.ResetLives(20);
        }

        private void Teardown()
        {
            if (ecoGO != null) Destroy(ecoGO);
            if (costConfig != null) DestroyImmediate(costConfig);

            ClearEconomySingleton();

            eco = null;
            costConfig = null;
            ecoGO = null;
        }

        /// <summary>
        /// 通过反射清除 EconomyManager 的静态 singleton，
        /// 避免多次按 F2 时 Instance 残留导致新实例自毁。
        /// </summary>
        private static void ClearEconomySingleton()
        {
            // 自动属性 <Instance>k__BackingField
            var field = typeof(EconomyManager).GetField("<Instance>k__BackingField",
                BindingFlags.Static | BindingFlags.NonPublic);
            if (field != null)
            {
                field.SetValue(null, null);
            }
        }

        // ───────── 断言辅助 ─────────

        private void Assert(string testName, bool condition)
        {
            if (condition)
            {
                passCount++;
                Debug.Log($"[PASS] {testName}");
            }
            else
            {
                failCount++;
                Debug.Log($"[FAIL] {testName}");
            }
        }

        // ───────── 测试用例：Gold EarnGold / SpendGold ─────────

        private void TestGoldEarnSpend()
        {
            Debug.Log("--- TestGoldEarnSpend ---");

            eco.ResetGold(100);

            // EarnGold 基本加法
            eco.EarnGold(50);
            Assert("EarnGold(50): Gold == 100 + 50 = 150", eco.Gold == 150);

            // SpendGold 基本减法（余额充足）
            bool spent = eco.SpendGold(30);
            Assert("SpendGold(30): returns true", spent);
            Assert("SpendGold(30): Gold == 150 - 30 = 120", eco.Gold == 120);

            // SpendGold 余额不足
            int before = eco.Gold;
            bool spentFail = eco.SpendGold(9999);
            Assert("SpendGold(9999): returns false (余额不足)", !spentFail);
            Assert("SpendGold(9999): Gold 不变", eco.Gold == before);
        }

        // ───────── 测试用例：CanAfford 边界 ─────────

        private void TestCanAfford()
        {
            Debug.Log("--- TestCanAfford ---");

            eco.ResetGold(100);

            // 刚好够
            Assert("CanAfford(100): Gold == 100, 刚好够", eco.CanAfford(100));

            // 差 1
            Assert("CanAfford(101): Gold == 100, 不够", !eco.CanAfford(101));

            // 0 花费
            Assert("CanAfford(0): 免费, 永远够", eco.CanAfford(0));

            // 远大于余额
            Assert("CanAfford(99999): 远远不够", !eco.CanAfford(99999));
        }

        // ───────── 测试用例：LoseLife 减命 ─────────

        private void TestLoseLife()
        {
            Debug.Log("--- TestLoseLife ---");

            eco.ResetLives(20);

            eco.LoseLife(1);
            Assert("LoseLife(1): Lives == 19", eco.Lives == 19);

            eco.LoseLife(3);
            Assert("LoseLife(3): Lives == 16", eco.Lives == 16);

            eco.LoseLife(0);
            Assert("LoseLife(0): Lives == 16 (不变)", eco.Lives == 16);
        }

        // ───────── 测试用例：LoseLife 到 0 不再继续减 ─────────

        private void TestLoseLifeToZero()
        {
            Debug.Log("--- TestLoseLifeToZero ---");

            eco.ResetLives(3);

            eco.LoseLife(3);
            Assert("LoseLife(3): Lives == 0", eco.Lives == 0);

            // 到 0 后不应再减（LoseLife 中 if (Lives <= 0) return;）
            eco.LoseLife(1);
            Assert("LoseLife(1) after 0: Lives == 0 (不再减少)", eco.Lives == 0);

            eco.LoseLife(5);
            Assert("LoseLife(5) after 0: Lives == 0 (仍然不变)", eco.Lives == 0);
        }

        // ───────── 测试用例：CostConfig 查询 ─────────

        private void TestCostConfig()
        {
            Debug.Log("--- TestCostConfig ---");

            // 验证反射注入生效
            int arrowCost = eco.GetTowerCost("Arrow");
            Debug.Log($"[TestEconomy] GetTowerCost(\"Arrow\") = {arrowCost} (expected 50)");

            // GetTowerCost 各炮塔类型
            Assert("GetTowerCost(Arrow) == 50", eco.GetTowerCost("Arrow") == 50);
            Assert("GetTowerCost(Cannon) == 80", eco.GetTowerCost("Cannon") == 80);
            Assert("GetTowerCost(Magic) == 60", eco.GetTowerCost("Magic") == 60);
            Assert("GetTowerCost(Sniper) == 120", eco.GetTowerCost("Sniper") == 120);

            // 未知类型 → fallback 50
            Assert("GetTowerCost(Unknown) fallback == 50", eco.GetTowerCost("Unknown") == 50);

            // GetUpgradeCost
            Assert("GetUpgradeCost(1) == upgradeCosts[0] == 80", eco.GetUpgradeCost(1) == 80);
            Assert("GetUpgradeCost(2) == upgradeCosts[1] == 150", eco.GetUpgradeCost(2) == 150);
            Assert("GetUpgradeCost(3) == upgradeCosts[2] == 250", eco.GetUpgradeCost(3) == 250);

            // 超出最高等级 → int.MaxValue
            Assert("GetUpgradeCost(4) == int.MaxValue (超出范围)", eco.GetUpgradeCost(4) == int.MaxValue);
            Assert("GetUpgradeCost(0) == int.MaxValue (无效等级)", eco.GetUpgradeCost(0) == int.MaxValue);
        }

        // ───────── 测试用例：重置 ─────────

        private void TestReset()
        {
            Debug.Log("--- TestReset ---");

            // ResetGold
            eco.ResetGold(500);
            Assert("ResetGold(500): Gold == 500", eco.Gold == 500);

            // ResetLives
            eco.ResetLives(10);
            Assert("ResetLives(10): Lives == 10", eco.Lives == 10);

            // 重置为 0
            eco.ResetGold(0);
            Assert("ResetGold(0): Gold == 0", eco.Gold == 0);

            // 重置为大数值
            eco.ResetLives(99);
            Assert("ResetLives(99): Lives == 99", eco.Lives == 99);

            // 验证 ResetGold 后 SpendGold 正常工作
            eco.ResetGold(100);
            eco.SpendGold(40);
            Assert("ResetGold(100) + SpendGold(40): Gold == 60", eco.Gold == 60);
        }
    }
}
