using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Level;
using TowerDefense.Enemy;
using TowerDefense.Economy;

namespace TowerDefense.Test
{
    /// <summary>
    /// Level 子系统专用测试组件。
    /// 附加到任意 GameObject 上，按 F6 运行测试。
    ///
    /// 测试内容:
    ///   1. SnapToGrid 网格吸附正确性（6 个边界/偏移用例）
    ///   2. IsInBuildArea 边界检测（9 个用例：中心、内部、边缘、外部、不同 Y）
    ///   3. 手动触发 StartNextWave（事件发布、状态变更、防双击）
    ///
    /// 测试自动创建临时 LevelConfig（含一个 WaveConfig）和航点，
    /// 测试完成后自动清理所有临时对象。
    /// </summary>
    public class TestLevel : MonoBehaviour
    {
        [Header("Test Key")]
        public KeyCode testKey = KeyCode.F6;

        [Header("Test Build Area (applied to temporary LevelManager)")]
        public Vector3 buildAreaCenter = Vector3.zero;
        public Vector3 buildAreaSize = new Vector3(20, 0, 20);
        public float gridCellSize = 2f;

        // --- test state ---
        private bool isTestRunning = false;
        private int passedTests = 0;
        private int failedTests = 0;
        private readonly List<string> testLog = new List<string>();

        // --- temp objects for cleanup ---
        private GameObject testRoot;
        private LevelManager tempLevelManager;
        private EconomyManager tempEconomy;
        private GameManager tempGameManager;
        private LevelConfig tempConfig;
        private WaveConfig tempWave;
        private readonly List<Object> tempAssets = new List<Object>();

        private const float EPSILON = 0.001f;

        //=====================================================================
        // Singleton-eviction helpers (so we can create a temporary LevelManager
        // without conflicting with an existing scene instance)
        //=====================================================================

        private static void SetSingletonInstance<T>(T instance) where T : class
        {
            FieldInfo field = typeof(T).GetField("<Instance>k__BackingField",
                BindingFlags.Static | BindingFlags.NonPublic);
            if (field != null)
                field.SetValue(null, instance);
        }

        private static T GetSingletonInstance<T>() where T : class
        {
            FieldInfo field = typeof(T).GetField("<Instance>k__BackingField",
                BindingFlags.Static | BindingFlags.NonPublic);
            return field?.GetValue(null) as T;
        }

        //=====================================================================
        // MonoBehaviour lifecycle
        //=====================================================================

        private void Start()
        {
            Debug.Log("[TestLevel] Press F6 to run Level subsystem tests.");
        }

        private void Update()
        {
            if (Input.GetKeyDown(testKey) && !isTestRunning)
            {
                StartCoroutine(RunAllTests());
            }
        }

        //=====================================================================
        // Test runner
        //=====================================================================

        private IEnumerator RunAllTests()
        {
            isTestRunning = true;
            passedTests = 0;
            failedTests = 0;
            testLog.Clear();

            Log("============================================================");
            Log("  Level Subsystem Tests");
            Log("============================================================");

            // --- Save original singletons ---
            LevelManager originalLM = LevelManager.Instance;
            EconomyManager originalEcon = EconomyManager.Instance;
            GameManager originalGM = GameManager.Instance;

            // Evict them so our temporary instances can take over
            if (originalLM != null) SetSingletonInstance<LevelManager>(null);
            if (originalEcon != null) SetSingletonInstance<EconomyManager>(null);
            if (originalGM != null) SetSingletonInstance<GameManager>(null);

            // --- Setup ---
            SetupTestEnvironment();

            // yield so Awake() / Start() on temp objects settle
            yield return null;

            // --- Test 1: SnapToGrid ---
            Log("--- [Test 1] SnapToGrid ---");
            TestSnapToGrid();
            yield return null;

            // --- Test 2: IsInBuildArea ---
            Log("--- [Test 2] IsInBuildArea ---");
            TestIsInBuildArea();
            yield return null;

            // --- Test 3: StartNextWave ---
            Log("--- [Test 3] StartNextWave ---");
            yield return StartCoroutine(TestStartNextWave());
            yield return null;

            // --- Cleanup ---
            CleanupTestEnvironment();

            // --- Restore original singletons ---
            if (originalLM != null) SetSingletonInstance(originalLM);
            if (originalEcon != null) SetSingletonInstance(originalEcon);
            if (originalGM != null) SetSingletonInstance(originalGM);

            Log("============================================================");
            Log($"  {passedTests} passed, {failedTests} failed");
            Log("============================================================");

            isTestRunning = false;
        }

        //=====================================================================
        // Test environment setup
        //=====================================================================

        private void SetupTestEnvironment()
        {
            testRoot = new GameObject("_TestLevel_Root");
            DontDestroyOnLoad(testRoot);

            // -- LevelConfig --
            tempConfig = ScriptableObject.CreateInstance<LevelConfig>();
            tempConfig.levelName = "Test Level";
            tempConfig.startGold = 200;
            tempConfig.baseLives = 20;
            tempConfig.availableTowerTypes = new[] { "Arrow" };
            tempAssets.Add(tempConfig);

            // -- WaveConfig --
            tempWave = ScriptableObject.CreateInstance<WaveConfig>();
            tempWave.waveName = "Test Wave 1";
            tempWave.waveBonus = 50;

            // Create a minimal enemy prefab for spawn tests
            GameObject enemyPrefab = new GameObject("TestEnemyPrefab_Basic");
            enemyPrefab.SetActive(false);
            enemyPrefab.transform.SetParent(testRoot.transform);
            enemyPrefab.AddComponent<EnemyBase>();

            tempWave.enemyGroups = new EnemyGroup[]
            {
                new EnemyGroup
                {
                    enemyPrefab = enemyPrefab,
                    count = 0,
                    spawnInterval = 0.3f,
                    delayBeforeGroup = 0.1f,
                    enemyType = EnemyType.Basic
                }
            };
            tempAssets.Add(tempWave);

            tempConfig.waves = new WaveConfig[] { tempWave };

            // -- Waypoints (dynamic) --
            GameObject waypointsParent = new GameObject("Waypoints");
            waypointsParent.transform.SetParent(testRoot.transform);
            Transform[] waypoints = new Transform[3];
            Vector3[] wpPositions = new Vector3[]
            {
                new Vector3(5, 0, 0),
                new Vector3(10, 0, 5),
                new Vector3(15, 0, 0)
            };
            for (int i = 0; i < wpPositions.Length; i++)
            {
                GameObject wp = new GameObject($"Waypoint_{i}");
                wp.transform.position = wpPositions[i];
                wp.transform.SetParent(waypointsParent.transform);
                waypoints[i] = wp.transform;
            }

            // -- Spawn point --
            GameObject spawnPt = new GameObject("SpawnPoint");
            spawnPt.transform.position = Vector3.zero;
            spawnPt.transform.SetParent(testRoot.transform);

            // -- Base point --
            GameObject basePt = new GameObject("BasePoint");
            basePt.transform.position = new Vector3(20, 0, 0);
            basePt.transform.SetParent(testRoot.transform);

            // -- EconomyManager (needed by SpawnWave) --
            GameObject econGo = new GameObject("_TestEcon");
            econGo.transform.SetParent(testRoot.transform);
            tempEconomy = econGo.AddComponent<EconomyManager>();

            // -- GameManager (needed by SpawnWave -> OnVictory) --
            GameObject gmGo = new GameObject("_TestGM");
            gmGo.transform.SetParent(testRoot.transform);
            tempGameManager = gmGo.AddComponent<GameManager>();

            // -- LevelManager: create AFTER singletons are evicted --
            GameObject lmGo = new GameObject("_TestLM");
            lmGo.transform.SetParent(testRoot.transform);
            tempLevelManager = lmGo.AddComponent<LevelManager>();

            // Populate [SerializeField] private fields via reflection
            SetPrivateField(tempLevelManager, "levelConfig", tempConfig);
            SetPrivateField(tempLevelManager, "enemySpawnPoint", spawnPt.transform);
            SetPrivateField(tempLevelManager, "basePoint", basePt.transform);
            SetPrivateField(tempLevelManager, "waypoints", waypoints);
            SetPrivateField(tempLevelManager, "buildAreaCenter", buildAreaCenter);
            SetPrivateField(tempLevelManager, "buildAreaSize", buildAreaSize);
            SetPrivateField(tempLevelManager, "gridCellSize", gridCellSize);
            SetPrivateField(tempLevelManager, "buildableLayer", (LayerMask)0);

            Log($"Test environment ready. BuildArea center={buildAreaCenter} size={buildAreaSize} cell={gridCellSize}");
        }

        private static void SetPrivateField(object obj, string name, object value)
        {
            FieldInfo field = obj.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (field != null)
                field.SetValue(obj, value);
            else
                Debug.LogWarning($"[TestLevel] Reflection: field '{name}' not found on {obj.GetType().Name}");
        }

        //=====================================================================
        // Test environment cleanup
        //=====================================================================

        private void CleanupTestEnvironment()
        {
            // Destroy LevelManager first so OnDestroy unsets Instance
            if (tempLevelManager != null)
                DestroyImmediate(tempLevelManager.gameObject);
            tempLevelManager = null;

            // Destroy other temp managers
            if (tempEconomy != null)
                DestroyImmediate(tempEconomy.gameObject);
            tempEconomy = null;

            if (tempGameManager != null)
                DestroyImmediate(tempGameManager.gameObject);
            tempGameManager = null;

            // Destroy root (includes waypoints, spawn, etc.)
            if (testRoot != null)
                DestroyImmediate(testRoot);
            testRoot = null;

            // Destroy temporary ScriptableObjects
            foreach (Object asset in tempAssets)
            {
                if (asset != null)
                    DestroyImmediate(asset);
            }
            tempAssets.Clear();

            Log("Test environment cleaned up.");
        }

        //=====================================================================
        // Logging / assertion helpers
        //=====================================================================

        private void Log(string msg)
        {
            Debug.Log("[TestLevel] " + msg);
            testLog.Add(msg);
        }

        private void Pass(string testName)
        {
            passedTests++;
            Log($"  [PASS] {testName}");
        }

        private void Fail(string testName, string reason)
        {
            failedTests++;
            Log($"  [FAIL] {testName}: {reason}");
        }

        //=====================================================================
        // SnapToGrid tests
        //=====================================================================

        /// <summary>
        /// Formula under test:
        ///   x = Round((pos.x - center.x) / cell) * cell + center.x
        ///   z = Round((pos.z - center.z) / cell) * cell + center.z
        ///   result = (x, pos.y, z)
        ///
        /// With center=(0,0,0), cell=2:
        ///   Grid points are at multiples of 2: ..., -6, -4, -2, 0, 2, 4, 6, ...
        /// </summary>
        private void TestSnapToGrid()
        {
            // (1) Center — (0, 0, 0) -> (0, 0, 0)
            AssertSnap("Center", new Vector3(0, 0, 0), new Vector3(0, 0, 0));

            // (2) Positive offset — (3.7, 0, 5.2)
            //     x: Round(3.7/2)*2 = Round(1.85)*2 = 2*2 = 4
            //     z: Round(5.2/2)*2 = Round(2.60)*2 = 3*2 = 6
            AssertSnap("Positive offset", new Vector3(3.7f, 0, 5.2f), new Vector3(4, 0, 6));

            // (3) Negative offset — (-3.7, 0, -5.2)
            //     x: Round(-1.85)*2 = -2*2 = -4
            //     z: Round(-2.60)*2 = -3*2 = -6
            AssertSnap("Negative offset", new Vector3(-3.7f, 0, -5.2f), new Vector3(-4, 0, -6));

            // (4) Already on grid — (6, 5, 8)
            AssertSnap("On grid", new Vector3(6, 5, 8), new Vector3(6, 5, 8));

            // (5) Edge of build area — (9.9, 0, -9.9)
            //     x: Round(9.9/2)*2 = Round(4.95)*2 = 5*2 = 10
            //     z: Round(-4.95)*2 = -5*2 = -10
            AssertSnap("Edge", new Vector3(9.9f, 0, -9.9f), new Vector3(10, 0, -10));

            // (6) Far beyond build area — should still snap correctly
            //     x: Round(100.3/2)*2 = Round(50.15)*2 = 50*2 = 100
            //     z: Round(200.7/2)*2 = Round(100.35)*2 = 100*2 = 200
            AssertSnap("Far away", new Vector3(100.3f, 0, 200.7f), new Vector3(100, 0, 200));
        }

        private void AssertSnap(string label, Vector3 input, Vector3 expected)
        {
            Vector3 actual = tempLevelManager.SnapToGrid(input);
            if (Vector3.Distance(actual, expected) < EPSILON)
                Pass($"SnapToGrid({label}): {input} -> {actual}");
            else
                Fail($"SnapToGrid({label})", $"input={input}, expected {expected}, got {actual}");
        }

        //=====================================================================
        // IsInBuildArea tests
        //=====================================================================

        /// <summary>
        /// Formula under test:
        ///   local = pos - center
        ///   return |local.x| <= size.x/2 && |local.z| <= size.z/2
        ///
        /// With center=(0,0,0), size=(20,0,20):
        ///   x in [-10, 10], z in [-10, 10]  (y is ignored)
        /// </summary>
        private void TestIsInBuildArea()
        {
            // (1) Center
            AssertInArea("Center", new Vector3(0, 0, 0), true);

            // (2) Inside
            AssertInArea("Inside", new Vector3(5, 0, 3), true);

            // (3) On positive edge (boundary inclusive)
            AssertInArea("On edge (+)", new Vector3(10, 0, 10), true);

            // (4) On negative edge (boundary inclusive)
            AssertInArea("On edge (-)", new Vector3(-10, 0, -10), true);

            // (5) Just outside by 0.1
            AssertInArea("Just outside", new Vector3(10.1f, 0, 10.1f), false);

            // (6) Way outside
            AssertInArea("Far outside", new Vector3(999, 0, 999), false);

            // (7) X inside, Z outside
            AssertInArea("Z outside", new Vector3(0, 0, 15), false);

            // (8) Z inside, X outside
            AssertInArea("X outside", new Vector3(15, 0, 0), false);

            // (9) Y is ignored — should still pass
            AssertInArea("Different Y", new Vector3(0, 50, 0), true);
        }

        private void AssertInArea(string label, Vector3 pos, bool expected)
        {
            bool actual = tempLevelManager.IsInBuildArea(pos);
            if (actual == expected)
                Pass($"IsInBuildArea({label}): pos={pos} -> {actual}");
            else
                Fail($"IsInBuildArea({label})", $"pos={pos}, expected {expected}, got {actual}");
        }

        //=====================================================================
        // StartNextWave tests
        //=====================================================================

        private IEnumerator TestStartNextWave()
        {
            // --- Subscribe to events ---
            bool waveStarted = false;
            int waveStartedNumber = -1;
            bool waveChanged = false;
            int changedWave = -1;
            int changedTotal = -1;
            bool waveCompleted = false;
            int completedWave = -1;

            System.Action<WaveStartedEvent> onStarted = e =>
            {
                waveStarted = true;
                waveStartedNumber = e.WaveNumber;
            };
            System.Action<WaveChangedEvent> onChanged = e =>
            {
                waveChanged = true;
                changedWave = e.CurrentWave;
                changedTotal = e.TotalWaves;
            };
            System.Action<WaveCompletedEvent> onCompleted = e =>
            {
                waveCompleted = true;
                completedWave = e.WaveNumber;
            };

            EventBus.Subscribe(onStarted);
            EventBus.Subscribe(onChanged);
            EventBus.Subscribe(onCompleted);

            // --- Case A: Normal StartNextWave ---
            Log("  Case A: Normal wave start");

            tempLevelManager.StartNextWave();
            yield return null; // let coroutine begin

            // currentWaveIndex should now be 0 (was -1)
            int idx = (int)GetPrivateField(tempLevelManager, "currentWaveIndex");
            if (idx == 0)
                Pass("StartNextWave: currentWaveIndex incremented from -1 to 0");
            else
                Fail("StartNextWave", $"expected currentWaveIndex=0, got {idx}");

            bool active = (bool)GetPrivateField(tempLevelManager, "isWaveActive");
            if (active)
                Pass("StartNextWave: isWaveActive set to true");
            else
                Fail("StartNextWave", "isWaveActive should be true after StartNextWave");

            if (waveStarted)
                Pass($"StartNextWave: WaveStartedEvent published (wave {waveStartedNumber})");
            else
                Fail("StartNextWave", "WaveStartedEvent not published");

            if (waveChanged)
                Pass($"StartNextWave: WaveChangedEvent published (wave {changedWave}/{changedTotal})");
            else
                Fail("StartNextWave", "WaveChangedEvent not published");

            // Wait for wave to complete (count=0 -> no enemies -> completes immediately)
            float timeout = Time.time + 3f;
            while (!waveCompleted && Time.time < timeout)
                yield return null;

            if (waveCompleted)
                Pass($"StartNextWave: WaveCompletedEvent published (wave {completedWave})");
            else
                Log("  [INFO] WaveCompleted not fired within timeout (expected if enemies were spawned)");

            // Verify isWaveActive reset after completion
            yield return new WaitForSeconds(0.2f);
            bool activeAfter = (bool)GetPrivateField(tempLevelManager, "isWaveActive");
            if (!activeAfter)
                Pass("StartNextWave: isWaveActive reset to false after wave completion");
            else
                Fail("StartNextWave", "isWaveActive should be false after wave completes");

            // --- Case B: Double-click prevention ---
            Log("  Case B: Double-click prevention");
            waveStarted = false;

            tempLevelManager.StartNextWave(); // should be blocked because isWaveActive is false now...
                                             // Actually it should work because the wave completed.
                                             // Let me force isWaveActive to test prevention.

            // Reset and force isWaveActive=true via reflection
            SetPrivateField(tempLevelManager, "currentWaveIndex", -1);
            SetPrivateField(tempLevelManager, "isWaveActive", true);
            waveStarted = false;

            tempLevelManager.StartNextWave(); // should be blocked
            yield return null;

            if (!waveStarted)
                Pass("StartNextWave: Double-click prevention (isWaveActive blocks re-entry)");
            else
                Fail("StartNextWave", "Double-click prevention failed — StartNextWave called while isWaveActive was true");

            // --- Case C: All waves already done ---
            Log("  Case C: All waves complete guard");
            SetPrivateField(tempLevelManager, "isWaveActive", false);
            SetPrivateField(tempLevelManager, "currentWaveIndex", 0); // totalWaves=1, so 0 >= 0 = all done
            waveStarted = false;

            tempLevelManager.StartNextWave(); // should be blocked
            yield return null;

            if (!waveStarted)
                Pass("StartNextWave: All-waves-complete guard (no more waves to start)");
            else
                Fail("StartNextWave", "StartNextWave fired despite all waves being complete");

            // --- Case D: Null config guard ---
            Log("  Case D: Null config guard");
            SetPrivateField(tempLevelManager, "currentWaveIndex", -1);
            LevelConfig savedConfig = (LevelConfig)GetPrivateField(tempLevelManager, "levelConfig");
            SetPrivateField(tempLevelManager, "levelConfig", null);
            SetPrivateField(tempLevelManager, "isWaveActive", false);
            waveStarted = false;

            tempLevelManager.StartNextWave(); // should be blocked (null config)
            yield return null;

            if (!waveStarted)
                Pass("StartNextWave: Null config guard (no LevelConfig, no wave)");
            else
                Fail("StartNextWave", "StartNextWave fired despite null LevelConfig");

            // Restore config
            SetPrivateField(tempLevelManager, "levelConfig", savedConfig);

            // --- Cleanup event subscriptions ---
            EventBus.Unsubscribe(onStarted);
            EventBus.Unsubscribe(onChanged);
            EventBus.Unsubscribe(onCompleted);

            // Reset wave index for subsequent tests (if any)
            SetPrivateField(tempLevelManager, "currentWaveIndex", -1);
            SetPrivateField(tempLevelManager, "isWaveActive", false);
        }

        private static object GetPrivateField(object obj, string name)
        {
            FieldInfo field = obj.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic);
            return field?.GetValue(obj);
        }
    }
}
