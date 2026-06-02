using System;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Test
{
    /// <summary>
    /// Core 子系统独立测试组件。
    /// 挂到空场景的任意 GameObject 上，Start() 自动运行全部测试，
    /// 之后可按 F1 重新运行。
    /// 不依赖其他子系统，测试完成后销毁所有临时创建的对象。
    /// </summary>
    public class TestCore : MonoBehaviour
    {
        private int passed = 0;
        private int failed = 0;

        private void Start()
        {
            RunAllTests();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1))
            {
                RunAllTests();
            }
        }

        private void RunAllTests()
        {
            passed = 0;
            failed = 0;

            Debug.Log("==============================================");
            Debug.Log("      Core Subsystem Test Suite");
            Debug.Log("==============================================");

            TestGameStateEnum();
            TestEventBusSubscribePublishUnsubscribe();
            TestEventBusDuplicateSubscription();
            TestPoolManagerRegisterGetReturn();

            int total = passed + failed;
            Debug.Log("==============================================");
            if (failed == 0)
                Debug.Log($"  <color=green>All {total} test(s) PASSED</color>");
            else
                Debug.Log($"  <color=red>{failed}/{total} test(s) FAILED</color>");
            Debug.Log("==============================================");

            // Clear EventBus to avoid state leaking between runs
            EventBus.Clear();
        }

        private void Pass(string message)
        {
            passed++;
            Debug.Log($"<color=green>[PASS]</color> {message}");
        }

        private void Fail(string message)
        {
            failed++;
            Debug.Log($"<color=red>[FAIL]</color> {message}");
        }

        // ──────────────────────────────────────────────────────
        // Test 1: GameState 枚举值完整性
        // ──────────────────────────────────────────────────────
        private void TestGameStateEnum()
        {
            Debug.Log("--- [Test 1] GameState Enum Completeness ---");

            bool ok = true;
            ok &= AssertEnum("None",        GameState.None,        0);
            ok &= AssertEnum("Menu",        GameState.Menu,        1);
            ok &= AssertEnum("Loading",     GameState.Loading,     2);
            ok &= AssertEnum("Playing",     GameState.Playing,     3);
            ok &= AssertEnum("Paused",      GameState.Paused,      4);
            ok &= AssertEnum("WaveComplete", GameState.WaveComplete, 5);
            ok &= AssertEnum("Victory",     GameState.Victory,     6);
            ok &= AssertEnum("Defeat",      GameState.Defeat,      7);

            // 验证枚举总数，确保没有遗漏或多余
            Array values = Enum.GetValues(typeof(GameState));
            if (values.Length != 8)
            {
                Fail($"GameState has {values.Length} values, expected 8");
                ok = false;
            }

            if (ok)
                Pass("All 8 GameState values exist with correct integer mappings");
        }

        private bool AssertEnum(string name, GameState value, int expectedInt)
        {
            if ((int)value != expectedInt)
            {
                Fail($"GameState.{name} == {(int)value}, expected {expectedInt}");
                return false;
            }
            return true;
        }

        // ──────────────────────────────────────────────────────
        // Test 2: EventBus Subscribe / Publish / Unsubscribe
        // ──────────────────────────────────────────────────────
        private void TestEventBusSubscribePublishUnsubscribe()
        {
            Debug.Log("--- [Test 2] EventBus Subscribe/Publish/Unsubscribe ---");

            int callCount = 0;
            Action<GoldChangedEvent> handler = _ => callCount++;

            // Subscribe -> Publish -> handler should fire
            EventBus.Subscribe(handler);
            EventBus.Publish(new GoldChangedEvent { CurrentGold = 100, Delta = 50 });
            bool subOk = callCount == 1;

            // Unsubscribe -> Publish again -> handler should NOT fire
            EventBus.Unsubscribe(handler);
            EventBus.Publish(new GoldChangedEvent { CurrentGold = 200, Delta = 100 });
            bool unsubOk = callCount == 1; // Must still be 1

            if (subOk && unsubOk)
                Pass("Subscribe -> Publish -> Unsubscribe lifecycle works correctly");
            else
            {
                if (!subOk)  Fail("Subscribe/Publish: handler was not invoked");
                if (!unsubOk) Fail("Unsubscribe: handler still invoked after removal");
            }
        }

        // ──────────────────────────────────────────────────────
        // Test 3: EventBus 重复订阅保护
        // ──────────────────────────────────────────────────────
        private void TestEventBusDuplicateSubscription()
        {
            Debug.Log("--- [Test 3] EventBus Duplicate Subscription Prevention ---");

            int callCount = 0;
            Action<GoldChangedEvent> handler = _ => callCount++;

            // 同一个 handler 订阅两次
            EventBus.Subscribe(handler);
            EventBus.Subscribe(handler); // duplicate

            EventBus.Publish(new GoldChangedEvent { CurrentGold = 100, Delta = 50 });

            // 清理订阅
            EventBus.Unsubscribe(handler);

            if (callCount == 1)
                Pass("Duplicate subscription prevented (handler invoked once)");
            else
                Fail($"Duplicate subscription: handler invoked {callCount} times, expected 1");
        }

        // ──────────────────────────────────────────────────────
        // Test 4: PoolManager RegisterPool / Get / Return 循环
        // ──────────────────────────────────────────────────────
        private void TestPoolManagerRegisterGetReturn()
        {
            Debug.Log("--- [Test 4] PoolManager Register/Get/Return ---");

            PoolManager originalInstance = PoolManager.Instance;
            bool hadExistingInstance = originalInstance != null;
            PoolManager pm = null;
            GameObject pmGO = null;
            GameObject prefab = null;

            try
            {
                // ── 创建或复用 PoolManager ──
                if (!hadExistingInstance)
                {
                    pmGO = new GameObject("_TempPoolManager_TestOnly");
                    pm = pmGO.AddComponent<PoolManager>();
                }
                else
                {
                    pm = originalInstance;
                }

                // ── 创建测试用 prefab ──
                prefab = GameObject.CreatePrimitive(PrimitiveType.Cube);
                prefab.name = "TestBullet";
                // Immediate disable — Instantiate preserves active state in some Unity versions
                // but RegisterPool/InitializePools always force inactive anyway
                prefab.SetActive(false);

                // ── 4a: RegisterPool 预创建对象 ──
                pm.RegisterPool(prefab, preloadCount: 3, expandable: true);
                // 注册后，PoolManager 下应有 3 个未激活的子对象
                int childCountAfterRegister = pm.transform.childCount;

                // ── 4b: Get 取出对象 ──
                GameObject objA = pm.Get("TestBullet");
                GameObject objB = pm.Get("TestBullet");
                GameObject objC = pm.Get("TestBullet");

                bool allGot    = objA != null && objB != null && objC != null;
                bool allActive = objA != null && objA.activeInHierarchy
                              && objB != null && objB.activeInHierarchy
                              && objC != null && objC.activeInHierarchy;

                if (allGot && allActive)
                    Pass("Get returns preloaded objects in active state");
                else
                {
                    if (!allGot)    Fail("Get returned null for preloaded pool");
                    if (!allActive) Fail("Get returned objects that are not active");
                }

                // ── 4c: Return 归还对象 ──
                pm.Return("TestBullet", objA);
                pm.Return("TestBullet", objB);
                pm.Return("TestBullet", objC);

                bool allInactive = !objA.activeInHierarchy
                                && !objB.activeInHierarchy
                                && !objC.activeInHierarchy;
                if (allInactive)
                    Pass("Return deactivates objects and enqueues them for reuse");
                else
                    Fail("Return did not deactivate returned objects");

                // ── 验证可复用：再次取出已归还的对象 ──
                GameObject reuse1 = pm.Get("TestBullet");
                GameObject reuse2 = pm.Get("TestBullet");
                GameObject reuse3 = pm.Get("TestBullet");
                bool reuseOk = reuse1 != null && reuse2 != null && reuse3 != null
                            && reuse1.activeInHierarchy;

                // 还给池子
                pm.Return("TestBullet", reuse1);
                pm.Return("TestBullet", reuse2);
                pm.Return("TestBullet", reuse3);

                if (reuseOk)
                    Pass("Returned objects can be retrieved via Get again (queue cycles)");
                else
                    Fail("Returned objects are not retrievable via Get");

                // ── 4d: expandable —— 预创建数量耗尽时自动新建 ──
                // 已全部归还，池中有 3 个，取 4 个迫使 expand
                GameObject extra1 = pm.Get("TestBullet");
                GameObject extra2 = pm.Get("TestBullet");
                GameObject extra3 = pm.Get("TestBullet");
                GameObject extra4 = pm.Get("TestBullet"); // triggers expansion
                bool expandOk = extra1 != null && extra2 != null && extra3 != null && extra4 != null;

                pm.Return("TestBullet", extra1);
                pm.Return("TestBullet", extra2);
                pm.Return("TestBullet", extra3);
                pm.Return("TestBullet", extra4);

                if (expandOk)
                    Pass("Expandable pool auto-creates new objects when queue is exhausted");
                else
                    Fail("Expandable pool failed to create new object");

                // ── 4e: 不存在的 key 返回 null ──
                GameObject missing = pm.Get("NonExistentPool");
                if (missing == null)
                    Pass("Get returns null for unregistered pool key");
                else
                    Fail("Get should return null for unregistered pool key");
            }
            finally
            {
                // ── 清理 ──
                if (prefab != null) DestroyImmediate(prefab);

                // 只有当我们临时创建了 PoolManager 时才销毁它
                if (!hadExistingInstance && pmGO != null)
                {
                    // PoolManager.Awake 设置了 DontDestroyOnLoad，
                    // 但 DestroyImmediate 仍然立即可靠地销毁
                    DestroyImmediate(pmGO);
                }
            }
        }
    }
}
