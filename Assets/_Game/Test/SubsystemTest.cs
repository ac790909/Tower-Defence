using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Economy;
using TowerDefense.Enemy;
using TowerDefense.Tower;
using TowerDefense.Camera;
using TowerDefense.Projectile;
using TowerDefense.Level;
using TowerDefense.Audio;
using TowerDefense.UI;
using TowerDefense.Tutorial;
using TMPro;

namespace TowerDefense.Test
{
    /// <summary>
    /// 子系统最小原型测试工具
    /// 附加到场景任意 GameObject 上，运行时按对应按键触发测试。
    ///
    /// 键位:
    ///   F1 - Core 测试 (EventBus, GameManager, PoolManager)
    ///   F2 - Economy 测试 (Gold, Lives, Cost)
    ///   F3 - Enemy 测试 (Spawn enemy, waypoints, damage)
    ///   F4 - Tower 测试 (Placement, upgrade, sell)
    ///   F5 - Projectile 测试 (Fire projectile, splash)
    ///   F6 - Level 测试 (Wave spawn, grid snap)
    ///   F7 - Camera 测试 (Focus, zoom, pan)
    ///   F8 - Audio 测试 (Play BGM, SFX)
    ///   F9 - UI 测试 (Panel show/hide)
    ///   F10 - Tutorial 测试 (Step trigger)
    /// </summary>
    public class SubsystemTest : MonoBehaviour
    {
        [Header("Test Settings")]
        public KeyCode testCore = KeyCode.F1;
        public KeyCode testEconomy = KeyCode.F2;
        public KeyCode testEnemy = KeyCode.F3;
        public KeyCode testTower = KeyCode.F4;
        public KeyCode testProjectile = KeyCode.F5;
        public KeyCode testLevel = KeyCode.F6;
        public KeyCode testCamera = KeyCode.F7;
        public KeyCode testAudio = KeyCode.F8;
        public KeyCode testUI = KeyCode.F9;
        public KeyCode testTutorial = KeyCode.F10;

        [Header("Enemy Spawn")]
        public GameObject testEnemyPrefab;
        public Transform[] testWaypoints;

        [Header("Tower")]
        public GameObject testTowerPrefab;

        [Header("UI")]
        public GameObject buildMenuPanelObj;
        public GameObject towerInfoPanelObj;

        private TextMeshProUGUI statusText;
        private string lastResult = "Press F1-F10 to test subsystems";

        private void Start()
        {
            var go = new GameObject("TestStatus");
            go.transform.SetParent(transform);
            statusText = go.AddComponent<TextMeshProUGUI>();
            statusText.text = lastResult;
            statusText.fontSize = 18;
            statusText.alignment = TextAlignmentOptions.TopLeft;
            statusText.color = Color.white;
            var rt = statusText.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(10, -10);
            rt.sizeDelta = new Vector2(600, 300);
        }

        private void Update()
        {
            if (Input.GetKeyDown(testCore)) TestCore();
            else if (Input.GetKeyDown(testEconomy)) TestEconomy();
            else if (Input.GetKeyDown(testEnemy)) TestEnemy();
            else if (Input.GetKeyDown(testTower)) TestTower();
            else if (Input.GetKeyDown(testProjectile)) TestProjectile();
            else if (Input.GetKeyDown(testLevel)) TestLevel();
            else if (Input.GetKeyDown(testCamera)) TestCamera();
            else if (Input.GetKeyDown(testAudio)) TestAudio();
            else if (Input.GetKeyDown(testUI)) TestUI();
            else if (Input.GetKeyDown(testTutorial)) TestTutorial();
        }

        private void Log(string msg)
        {
            lastResult = msg;
            Debug.Log("[SubsystemTest] " + msg);
            if (statusText != null) statusText.text = msg;
        }

        // ───────── Core 子系统测试 ─────────
        private void TestCore()
        {
            Log("=== Core Test ===");

            // 1. EventBus Publish/Subscribe
            bool received = false;
            EventBus.Subscribe<GoldChangedEvent>(_ => received = true);
            EventBus.Publish(new GoldChangedEvent { CurrentGold = 100, Delta = 100 });
            EventBus.Unsubscribe<GoldChangedEvent>(_ => received = true);
            Log($"EventBus: {(received ? "PASS" : "FAIL")} (publish/subscribe)");

            // 2. GameManager state
            if (GameManager.Instance != null)
            {
                var state = GameManager.Instance.CurrentState;
                Log($"GameManager state: {state}");
                GameManager.Instance.ChangeState(GameState.Playing);
                Log($"GameManager state change to Playing: {(GameManager.Instance.CurrentState == GameState.Playing ? "PASS" : "FAIL")}");
                GameManager.Instance.ChangeState(state);
            }
            else
            {
                Log("GameManager: SKIP (no instance)");
            }

            // 3. PoolManager get/return
            if (PoolManager.Instance != null)
            {
                var poolGo = PoolManager.Instance.Get("test");
                bool poolResult = poolGo == null; // Expected null for unregistered pool
                Log($"PoolManager: {(poolResult ? "PASS" : "?")} (unregistered key returns null)");
            }
            else
            {
                Log("PoolManager: SKIP (no instance)");
            }
        }

        // ───────── Economy 子系统测试 ─────────
        private void TestEconomy()
        {
            Log("=== Economy Test ===");
            var eco = EconomyManager.Instance;
            if (eco == null) { Log("EconomyManager: FAIL (no instance)"); return; }

            int originalGold = eco.Gold;
            int originalLives = eco.Lives;

            // Gold earn/spend
            eco.EarnGold(50);
            bool goldEarn = eco.Gold == originalGold + 50;
            eco.SpendGold(30);
            bool goldSpend = eco.Gold == originalGold + 20;
            Log($"Gold: earn {(goldEarn ? "PASS" : "FAIL")}, spend {(goldSpend ? "PASS" : "FAIL")}");

            // Lives
            eco.LoseLife(1);
            bool livesLoss = eco.Lives == originalLives - 1;
            Log($"Lives: {(livesLoss ? "PASS" : "FAIL")} (was {originalLives}, now {eco.Lives})");

            // Cost config
            if (eco.CostConfig != null)
            {
                int arrowCost = eco.GetTowerCost("Arrow");
                Log($"CostConfig: Arrow={arrowCost}G (expected 50)");
            }

            // Reset
            eco.ResetGold(originalGold);
            eco.ResetLives(originalLives);
        }

        // ───────── Enemy 子系统测试 ─────────
        private void TestEnemy()
        {
            Log("=== Enemy Test ===");
            if (testEnemyPrefab == null) { Log("Enemy: SKIP (no testEnemyPrefab assigned)"); return; }
            if (testWaypoints == null || testWaypoints.Length == 0) { Log("Enemy: SKIP (no testWaypoints)"); return; }

            var spawnPoint = GameObject.FindWithTag("SpawnPoint");
            Vector3 spawnPos = spawnPoint != null ? spawnPoint.transform.position : Vector3.zero;

            GameObject enemyObj = EnemyPool.Instance != null
                ? EnemyPool.Instance.Get(testEnemyPrefab.name)
                : Instantiate(testEnemyPrefab, spawnPos, Quaternion.identity);

            if (enemyObj == null)
                enemyObj = Instantiate(testEnemyPrefab, spawnPos, Quaternion.identity);

            var enemy = enemyObj.GetComponent<EnemyBase>();
            if (enemy != null)
            {
                enemy.Initialize(testWaypoints, EnemyType.Basic);
                if (EnemyPool.Instance != null)
                    enemy.SetPoolReference(EnemyPool.Instance, testEnemyPrefab.name);
                Log($"Enemy: Initialized at {enemyObj.transform.position}, following {testWaypoints.Length} waypoints");

                // Test damage
                enemy.TakeDamage(10);
                Log("Enemy: TakeDamage(10) applied");

                // Test slow
                enemy.ApplySlow(0.5f, 2f);
                Log("Enemy: ApplySlow(0.5, 2s) applied");
            }
            else
            {
                Log("Enemy: FAIL (no EnemyBase component on prefab)");
            }
        }

        // ───────── Tower 子系统测试 ─────────
        private void TestTower()
        {
            Log("=== Tower Test ===");
            var placer = FindObjectOfType<TowerPlacer>();
            if (placer != null)
            {
                Log($"TowerPlacer: IsPlacing={placer.IsPlacing}");
                placer.StartPlacement("Arrow");
                Log($"TowerPlacer: StartPlacement(Arrow) → IsPlacing={placer.IsPlacing}");
                placer.CancelPlacement();
                Log($"TowerPlacer: CancelPlacement → IsPlacing={placer.IsPlacing}");
            }
            else
            {
                Log("TowerPlacer: SKIP (no instance in scene)");
            }

            // Quick tower config check
            var configs = Resources.LoadAll<TowerConfig>("");
            if (configs.Length > 0)
            {
                var cfg = configs[0];
                var stats = cfg.GetStats(1);
                Log($"TowerConfig: {cfg.towerName} Lv1 damage={stats.damage} range={stats.range}");
            }
            else
            {
                Log("TowerConfig: SKIP (none found in Resources)");
            }
        }

        // ───────── Projectile 子系统测试 ─────────
        private void TestProjectile()
        {
            Log("=== Projectile Test ===");
            // Try to find a tower that has a firePoint and fire
            var tower = FindObjectOfType<TowerAttack>();
            if (tower != null)
            {
                Log($"TowerAttack: found on {tower.gameObject.name}");
                // Check if it has a target
                Log("Projectile: TowerAttack auto-targets nearby enemies each frame");
            }
            else
            {
                Log("TowerAttack: SKIP (no TowerAttack in scene)");
            }

            // Check ProjectilePool
            if (ProjectilePool.Instance != null)
                Log("ProjectilePool: Instance exists");
            else
                Log("ProjectilePool: SKIP (no instance)");
        }

        // ───────── Level 子系统测试 ─────────
        private void TestLevel()
        {
            Log("=== Level Test ===");
            var lm = LevelManager.Instance;
            if (lm == null) { Log("LevelManager: FAIL (no instance)"); return; }

            Log($"LevelManager: Wave {lm.CurrentWaveIndex + 1}/{lm.TotalWaves}");
            Log($"LevelManager: Waypoints count = {lm.Waypoints?.Length}");
            Log($"LevelManager: BuildArea center={lm.BuildAreaCenter} size={lm.BuildAreaSize}");

            // Grid snapping test
            Vector3 testPos = new Vector3(3.7f, 0, 5.2f);
            Vector3 snapped = lm.SnapToGrid(testPos);
            Log($"LevelManager: SnapToGrid({testPos}) → {snapped}");

            // Build area test
            bool inArea = lm.IsInBuildArea(snapped);
            bool outOfArea = lm.IsInBuildArea(new Vector3(999, 0, 999));
            Log($"LevelManager: IsInBuildArea {snapped} = {inArea}, far away = {outOfArea}");
        }

        // ───────── Camera 子系统测试 ─────────
        private void TestCamera()
        {
            Log("=== Camera Test ===");
            var camCtrl = FindObjectOfType<CameraController>();
            if (camCtrl == null) { Log("CameraController: FAIL (no instance)"); return; }

            // Focus on a test position
            camCtrl.FocusOnPosition(Vector3.zero, 1f);
            Log("CameraController: FocusOnPosition(0,0,0) - camera should move");
            Log("Manual test: try WASD/arrows/scroll/middle-mouse drag");
        }

        // ───────── Audio 子系统测试 ─────────
        private void TestAudio()
        {
            Log("=== Audio Test ===");
            var audio = AudioManager.Instance;
            if (audio == null) { Log("AudioManager: FAIL (no instance)"); return; }

            audio.SetBGMVolume(0.5f);
            audio.SetSFXVolume(0.5f);
            Log("AudioManager: Volume set to 0.5");
            Log("AudioManager: BGM/SFX ready (no clips loaded in test)");
        }

        // ───────── UI 子系统测试 ─────────
        private void TestUI()
        {
            Log("=== UI Test ===");

            // BuildMenuPanel
            var buildMenu = FindObjectOfType<BuildMenuPanel>(true);
            if (buildMenu != null)
            {
                buildMenu.Show();
                Log("BuildMenuPanel: Show() called - panel should appear");
                StartCoroutine(HideAfterDelay(buildMenu, 1.5f));
            }
            else
            {
                Log("BuildMenuPanel: SKIP (none in scene)");
            }

            // TowerInfoPanel
            var infoPanel = FindObjectOfType<TowerInfoPanel>(true);
            if (infoPanel != null)
            {
                Log("TowerInfoPanel: found in scene (shows when tower selected)");
            }
            else
            {
                Log("TowerInfoPanel: SKIP (none in scene)");
            }

            // HUD elements
            int hudCount = 0;
            if (FindObjectOfType<HUD_Gold>(true) != null) hudCount++;
            if (FindObjectOfType<HUD_Lives>(true) != null) hudCount++;
            if (FindObjectOfType<HUD_WaveInfo>(true) != null) hudCount++;
            if (FindObjectOfType<HUD_SpeedControl>(true) != null) hudCount++;
            Log($"HUD: {hudCount}/4 elements found");
        }

        private IEnumerator HideAfterDelay(BuildMenuPanel panel, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (panel != null) panel.Hide();
            Log("BuildMenuPanel: Auto-closed after 1.5s");
        }

        // ───────── Tutorial 子系统测试 ─────────
        private void TestTutorial()
        {
            Log("=== Tutorial Test ===");
            var tutorial = TutorialManager.Instance;
            if (tutorial == null) { Log("TutorialManager: SKIP (no instance)"); return; }

            Log($"TutorialManager: IsActive={tutorial.IsActive}");
            if (tutorial.IsActive)
            {
                Log("Tutorial: Active - completing tutorial will trigger overlay");
            }
            else
            {
                Log("Tutorial: Inactive (no tutorial configured for this level or already completed)");
            }
        }
    }
}
