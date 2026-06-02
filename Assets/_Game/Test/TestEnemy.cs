using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Economy;
using TowerDefense.Enemy;
using TowerDefense.Level;

namespace TowerDefense.Test
{
    /// <summary>
    /// 敌人子系统独立测试组件。
    /// 附加到场景任意 GameObject 上，运行时按 F3 触发敌人全部测试。
    ///
    /// 测试内容:
    ///   1. 创建 EnemyBase 实例 + 3 个航点，验证向航点移动
    ///   2. TakeDamage 减少血量，到 0 触发死亡
    ///   3. ApplySlow 减速效果
    ///   4. 死亡后触发金币奖励事件 (EnemyKilledEvent)
    ///
    /// 无需场景预制，所有临时对象在测试结束时自动清理。
    /// </summary>
    public class TestEnemy : MonoBehaviour
    {
        [Header("Test Key")]
        public KeyCode testKey = KeyCode.F3;

        // Runtime state
        private bool testRunning;
        private readonly List<GameObject> tempObjects = new List<GameObject>();
        private int passed;
        private int failed;

        // Cached reflection info for verifying protected/private state
        private FieldInfo fiCurrentHealth;
        private FieldInfo fiCurrentSpeed;
        private FieldInfo fiIsDead;
        private FieldInfo fiWaypointIndex;

        // Event tracking
        private bool killedEventReceived;
        private int killedEventGold;

        // ======================================================================
        //  Unity Lifecycle
        // ======================================================================

        private void Awake()
        {
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            fiCurrentHealth = typeof(EnemyBase).GetField("currentHealth", flags);
            fiCurrentSpeed = typeof(EnemyBase).GetField("currentSpeed", flags);
            fiIsDead = typeof(EnemyBase).GetField("isDead", flags);
            fiWaypointIndex = typeof(EnemyBase).GetField("currentWaypointIndex", flags);

            Debug.Assert(fiCurrentHealth != null, "TestEnemy: Cannot find currentHealth field via reflection.");
            Debug.Assert(fiCurrentSpeed != null, "TestEnemy: Cannot find currentSpeed field via reflection.");
            Debug.Assert(fiIsDead != null, "TestEnemy: Cannot find isDead field via reflection.");
            Debug.Assert(fiWaypointIndex != null, "TestEnemy: Cannot find currentWaypointIndex field via reflection.");
        }

        private void Start()
        {
            Debug.Log("[TestEnemy] Ready. Press F3 to run Enemy subsystem test.");
        }

        private void Update()
        {
            if (Input.GetKeyDown(testKey) && !testRunning)
            {
                StartCoroutine(RunEnemyTest());
            }
        }

        // ======================================================================
        //  Main Test Runner
        // ======================================================================

        private IEnumerator RunEnemyTest()
        {
            testRunning = true;
            Cleanup();
            passed = 0;
            failed = 0;

            Debug.Log("================================================");
            Debug.Log("  Enemy Subsystem Test Started");
            Debug.Log("================================================");

            // ---- Setup: 3 waypoints ----
            LogStep("Setup: Creating 3 waypoints");
            Transform[] waypoints = CreateWaypoints(3);
            yield return null;

            // ---- Setup: enemy capsule with EnemyBase component ----
            LogStep("Setup: Creating enemy capsule + EnemyBase component");
            GameObject enemyObj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            enemyObj.name = "TestEnemy";
            enemyObj.transform.position = Vector3.zero;
            tempObjects.Add(enemyObj);

            var enemy = enemyObj.AddComponent<EnemyBase>();
            enemy.Initialize(waypoints, EnemyType.Basic);
            yield return null; // let Initialize / Start settle

            // Verify initial state
            int initHealth = (int)fiCurrentHealth.GetValue(enemy);
            Debug.Log($"[TestEnemy] Initial health = {initHealth}, speed = {fiCurrentSpeed.GetValue(enemy):F2}");

            // ====================================================================
            //  Test 1: Movement toward waypoints
            // ====================================================================
            LogStep("Test 1: Enemy moves toward first waypoint");
            {
                Vector3 posBefore = enemyObj.transform.position;
                int wpBefore = (int)fiWaypointIndex.GetValue(enemy);

                yield return new WaitForSeconds(1.5f);

                Vector3 posAfter = enemyObj.transform.position;
                int wpAfter = (int)fiWaypointIndex.GetValue(enemy);
                float distMoved = Vector3.Distance(posAfter, posBefore);

                bool moved = distMoved > 0.5f && posAfter.x > posBefore.x;
                if (moved)
                {
                    Debug.Log($"[PASS] Enemy moved {distMoved:F2} units toward waypoint " +
                              $"(x: {posBefore.x:F2} -> {posAfter.x:F2}, " +
                              $"wpIndex: {wpBefore} -> {wpAfter})");
                    passed++;
                }
                else
                {
                    Debug.Log($"[FAIL] Enemy did not move sufficiently. " +
                              $"dist={distMoved:F2}, startX={posBefore.x:F2}, nowX={posAfter.x:F2}");
                    failed++;
                }
            }

            // ====================================================================
            //  Test 2: ApplySlow reduces speed, then recovers
            // ====================================================================
            LogStep("Test 2: ApplySlow reduces movement speed");
            {
                // Measure speed before slow
                Vector3 pos1 = enemyObj.transform.position;
                yield return new WaitForSeconds(0.3f);
                Vector3 pos2 = enemyObj.transform.position;
                float speedBeforeSlow = Vector3.Distance(pos2, pos1) / 0.3f;
                float speedFromField = (float)fiCurrentSpeed.GetValue(enemy);

                Debug.Log($"[TestEnemy] Pre-slow: measuredSpeed={speedBeforeSlow:F2}, fieldSpeed={speedFromField:F2}");

                // Apply slow: 50% speed for 3 seconds
                enemy.ApplySlow(0.5f, 3f);
                yield return new WaitForSeconds(0.2f); // let slow take effect

                float slowedSpeed = (float)fiCurrentSpeed.GetValue(enemy);
                bool slowApplied = slowedSpeed < speedFromField * 0.9f;
                if (slowApplied)
                {
                    Debug.Log($"[PASS] Slow applied: speed dropped from {speedFromField:F2} to {slowedSpeed:F2}");
                    passed++;
                }
                else
                {
                    Debug.Log($"[FAIL] Slow did not reduce speed enough. Before={speedFromField:F2}, After={slowedSpeed:F2}");
                    failed++;
                }

                // Wait for slow to expire, verify speed recovers
                yield return new WaitForSeconds(3.5f);
                float recoveredSpeed = (float)fiCurrentSpeed.GetValue(enemy);
                bool speedRecovered = Mathf.Abs(recoveredSpeed - speedFromField) < 0.01f;
                if (speedRecovered)
                {
                    Debug.Log($"[PASS] Slow expired: speed recovered to {recoveredSpeed:F2} (original was {speedFromField:F2})");
                    passed++;
                }
                else
                {
                    Debug.Log($"[FAIL] Speed did not recover after slow expired. " +
                              $"Recovered={recoveredSpeed:F2}, expected~{speedFromField:F2}");
                    failed++;
                }
            }

            // ====================================================================
            //  Test 3: TakeDamage reduces health; death at zero
            // ====================================================================
            LogStep("Test 3: TakeDamage reduces health, reaching 0 triggers death");
            {
                // Read current health
                int healthBefore = (int)fiCurrentHealth.GetValue(enemy);
                bool aliveBefore = !(bool)fiIsDead.GetValue(enemy);
                Debug.Log($"[TestEnemy] Health before damage = {healthBefore}, alive = {aliveBefore}");

                // Apply non-fatal damage
                enemy.TakeDamage(30);
                int healthAfter = (int)fiCurrentHealth.GetValue(enemy);
                bool healthReduced = healthAfter == healthBefore - 30;
                if (healthReduced)
                {
                    Debug.Log($"[PASS] TakeDamage(30) reduced health: {healthBefore} -> {healthAfter}");
                    passed++;
                }
                else
                {
                    Debug.Log($"[FAIL] TakeDamage(30) did not reduce health correctly. " +
                              $"Before={healthBefore}, After={healthAfter}, expected={healthBefore - 30}");
                    failed++;
                }

                // Verify enemy is still alive after non-fatal damage
                bool stillAlive = !(bool)fiIsDead.GetValue(enemy);
                if (stillAlive)
                {
                    Debug.Log($"[PASS] Enemy still alive after non-fatal damage");
                    passed++;
                }
                else
                {
                    Debug.Log($"[FAIL] Enemy died from non-fatal damage (health was {healthAfter})");
                    failed++;
                }

                // Subscribe to death event before applying fatal damage
                killedEventReceived = false;
                killedEventGold = 0;
                System.Action<EnemyKilledEvent> onKilled = null;
                onKilled = (EnemyKilledEvent e) =>
                {
                    killedEventReceived = true;
                    killedEventGold = e.GoldReward;
                };
                EventBus.Subscribe(onKilled);

                // Apply fatal damage (ensure health <= 0)
                enemy.TakeDamage(9999);
                yield return null;

                bool isDead = (bool)fiIsDead.GetValue(enemy);
                if (isDead)
                {
                    Debug.Log($"[PASS] Enemy isDead=true after fatal damage");
                    passed++;
                }
                else
                {
                    Debug.Log($"[FAIL] Enemy did not die after fatal damage");
                    failed++;
                }

                // Check that the enemy game object is destroyed or inactive
                yield return new WaitForSeconds(0.2f);
                bool objectGone = enemyObj == null || !enemyObj.activeInHierarchy;
                if (objectGone)
                {
                    Debug.Log($"[PASS] Enemy GameObject was destroyed/deactivated after death");
                    passed++;
                }
                else
                {
                    Debug.Log($"[FAIL] Enemy GameObject still active after death");
                    failed++;
                }

                // Clean up event subscription
                EventBus.Unsubscribe(onKilled);
            }

            // ====================================================================
            //  Test 4: Death triggers EnemyKilledEvent with gold reward
            // ====================================================================
            LogStep("Test 4: Death triggers EnemyKilledEvent with correct gold reward");
            {
                if (killedEventReceived)
                {
                    Debug.Log($"[PASS] EnemyKilledEvent was published on death");
                    passed++;

                    int expectedGold = EconomyManager.Instance != null
                        ? EconomyManager.Instance.CostConfig.GetEnemyReward(EnemyType.Basic)
                        : 10;
                    bool goldCorrect = killedEventGold == expectedGold;
                    if (goldCorrect)
                    {
                        Debug.Log($"[PASS] EnemyKilledEvent.GoldReward = {killedEventGold} (expected {expectedGold})");
                        passed++;
                    }
                    else
                    {
                        Debug.Log($"[FAIL] EnemyKilledEvent.GoldReward = {killedEventGold}, expected {expectedGold}");
                        failed++;
                    }
                }
                else
                {
                    Debug.Log($"[FAIL] EnemyKilledEvent was NOT published on death");
                    failed++;
                }
            }

            // ====================================================================
            //  Summary
            // ====================================================================
            Debug.Log("================================================");
            Debug.Log($"  Test Complete: {passed} passed, {failed} failed");
            Debug.Log("================================================");

            // Cleanup all temp objects
            Cleanup();
            testRunning = false;
        }

        // ======================================================================
        //  Helpers
        // ======================================================================

        /// <summary>Create N waypoint GameObjects in a line along X axis.</summary>
        private Transform[] CreateWaypoints(int count)
        {
            var wps = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject($"Waypoint_{i}");
                go.transform.position = new Vector3((i + 1) * 5f, 0, 0);
                tempObjects.Add(go);
                wps[i] = go.transform;
            }
            Debug.Log($"[TestEnemy] Created {count} waypoints at x=5, x=10, x=15");
            return wps;
        }

        /// <summary>Log a step header.</summary>
        private static void LogStep(string msg)
        {
            Debug.Log($"[TestEnemy] --- {msg} ---");
        }

        /// <summary>Destroy all temporarily spawned objects.</summary>
        private void Cleanup()
        {
            foreach (var obj in tempObjects)
            {
                if (obj != null)
                    Destroy(obj);
            }
            tempObjects.Clear();
            Debug.Log("[TestEnemy] Cleanup: all temporary objects destroyed");
        }
    }
}
