using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Economy;
using TowerDefense.Enemy;
using TowerDefense.UI;
using TowerDefense.Camera;

namespace TowerDefense.Level
{
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance { get; private set; }

        [Header("References")]
        [SerializeField] private Transform enemySpawnPoint;
        [SerializeField] private Transform[] spawnPoints; // multiple entrances
        [SerializeField] private Transform basePoint;
        [SerializeField] private Transform destinationPoint;
        [SerializeField] private LevelConfig levelConfig;
        [SerializeField] private MazeConfig mazeConfig; // if set, overrides hardcoded maze
        [SerializeField] private WaveScalingConfig waveScalingConfig; // 波次数值缩放

        [Header("Build Area")]
        [SerializeField] private Vector3 buildAreaCenter;
        [SerializeField] private Vector3 buildAreaSize = new Vector3(20, 0, 20);
        [SerializeField] private float gridCellSize = 2f;
        [SerializeField] private LayerMask buildableLayer;

        public LevelConfig CurrentLevelConfig => levelConfig;
        public Transform BasePoint => basePoint;
        public Transform EnemySpawnPoint => enemySpawnPoint;
        public Transform[] SpawnPoints => spawnPoints;
        public Transform DestinationPoint => destinationPoint;
        public Vector3 BuildAreaCenter => buildAreaCenter;
        public Vector3 BuildAreaSize => buildAreaSize;
        public float GridCellSize => gridCellSize;
        public LayerMask BuildableLayer => buildableLayer;

        private int currentWaveIndex = -1;
        private int aliveEnemyCount = 0;
        private bool isWaveActive = false;
        private bool firstWaveAutoScheduled = false;
        /// <summary>由外部测试脚本设置，阻止波次结束后自动进入下一波</summary>
        public bool blockAutoNextWave = false;
        private int totalWaves => levelConfig != null ? levelConfig.waves.Length : 0;
        public int CurrentWaveIndex => currentWaveIndex;
        public int TotalWaves => totalWaves;
        public bool AllWavesComplete => currentWaveIndex >= totalWaves - 1;

        private int enemySpawnCounter = 0; // round-robin spawn index

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            aliveEnemyCount = 0;
        }

        private Canvas gameCanvas;

        private void Start()
        {
            // ── 摄像机 ──
            var mainCam = UnityEngine.Camera.main;
            if (mainCam != null)
            {
                mainCam.clearFlags = CameraClearFlags.Skybox;
                mainCam.fieldOfView = 55;
            }

            // ── 初始化 Tenkoku 完整动态天空（氛围：星/云/雨/雪/风）──
#if UNITY_EDITOR
            var tenkokuPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/TENKOKU - DYNAMIC SKY/PREFABS/Tenkoku DynamicSky.prefab");
            if (tenkokuPrefab != null && GameObject.Find("Tenkoku DynamicSky") == null)
            {
                var tenkokuObj = Object.Instantiate(tenkokuPrefab);
                tenkokuObj.name = "Tenkoku DynamicSky";
                var module = tenkokuObj.GetComponent("TenkokuModule");
                if (module != null)
                    ApplyLevelWeather(module);
            }
#endif

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;

            // ── 摄像机 ──
            if (mainCam != null)
            {
                mainCam.transform.position = new Vector3(0f, 16f, -18f);
                mainCam.transform.rotation = Quaternion.Euler(38f, 0f, 0f);
                var cc = mainCam.GetComponent<CameraController>();
                if (cc != null)
                {
                    cc.FixedPosition = mainCam.transform.position;
                    cc.FixedRotation = mainCam.transform.rotation;
                }
            }

            // Generate maze terrain
            EnsureMazeTerrain();

            // Re-register main camera on Tenkoku (terrain gen may have reordered things)
            var tenkokuAgain = GameObject.Find("Tenkoku DynamicSky");
            if (tenkokuAgain != null)
            {
                var mod2 = tenkokuAgain.GetComponent("TenkokuModule");
                if (mod2 != null)
                    mod2.GetType().GetField("mainCamera")?.SetValue(mod2, mainCam.transform);
            }

            gameCanvas = GameObject.Find("GameHUD")?.GetComponent<Canvas>();
            if (gameCanvas == null) gameCanvas = FindObjectOfType<Canvas>();

            FixHUDButton("PauseBtn", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-16, -28), new Vector2(36, 28));
            FixHUDButton("SpeedBtn", new Vector2(1, 1), new Vector2(1, 1), new Vector2(-75, -28), new Vector2(55, 28));
            var swBtn = FixHUDButton("StartWaveBtn", new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -60), new Vector2(160, 34));
            if (swBtn != null)
            {
                swBtn.onClick.RemoveAllListeners();
                swBtn.onClick.AddListener(StartNextWave);
            }

            DisableLabelRaycast("PauseBtn");
            DisableLabelRaycast("SpeedBtn");
            DisableLabelRaycast("BuildBtn");
            DisableLabelRaycast("StartWaveBtn");

            firstWaveAutoScheduled = true;
            Debug.Log("[Wave] Auto-start scheduled via Update()");

            Transform pausePanelTr = null;
            if (gameCanvas != null)
                pausePanelTr = gameCanvas.transform.Find("PauseMenuPanel");
            var pausePanel = pausePanelTr != null ? pausePanelTr.gameObject : null;

            var pauseBtn = GameObject.Find("PauseBtn");
            if (pauseBtn != null)
            {
                var btn = pauseBtn.GetComponent<UnityEngine.UI.Button>();
                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() => {
                        if (GameManager.Instance != null)
                            GameManager.Instance.PauseGame();
                        if (pausePanel != null) pausePanel.SetActive(true);
                    });
                }
            }

            if (pausePanel != null)
            {
                var resumeBtn = pausePanel.transform.Find("ResumeBtn")?.GetComponent<UnityEngine.UI.Button>();
                if (resumeBtn != null)
                {
                    resumeBtn.onClick.RemoveAllListeners();
                    resumeBtn.onClick.AddListener(() => {
                        if (GameManager.Instance != null) GameManager.Instance.ResumeGame();
                        pausePanel.SetActive(false);
                    });
                }

                var restartBtn = pausePanel.transform.Find("RestartBtn")?.GetComponent<UnityEngine.UI.Button>();
                if (restartBtn != null)
                {
                    restartBtn.onClick.RemoveAllListeners();
                    restartBtn.onClick.AddListener(() => {
                        Time.timeScale = 1;
                        UnityEngine.SceneManagement.SceneManager.LoadScene(
                            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
                    });
                }

                var menuBtn = pausePanel.transform.Find("MainMenuBtn")?.GetComponent<UnityEngine.UI.Button>();
                if (menuBtn != null)
                {
                    menuBtn.onClick.RemoveAllListeners();
                    menuBtn.onClick.AddListener(() => {
                        Time.timeScale = 1;
                        UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
                    });
                }
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<EnemyKilledEvent>(OnEnemyKilled);
            EventBus.Subscribe<EnemyReachedBaseEvent>(OnEnemyReachedBase);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EnemyKilledEvent>(OnEnemyKilled);
            EventBus.Unsubscribe<EnemyReachedBaseEvent>(OnEnemyReachedBase);
            isWaveActive = false;
        }

        private void OnEnemyKilled(EnemyKilledEvent e) { aliveEnemyCount--; }
        private void OnEnemyReachedBase(EnemyReachedBaseEvent e) { aliveEnemyCount--; }

        private float autoStartTimer = 0f;

        private void Update()
        {
            if (firstWaveAutoScheduled && currentWaveIndex < 0 && !blockAutoNextWave)
            {
                autoStartTimer += Time.unscaledDeltaTime;
                if (autoStartTimer >= 1.5f)
                {
                    firstWaveAutoScheduled = false;
                    Debug.Log("[Wave] Auto-starting wave 1");
                    StartNextWave();
                }
            }
        }

        public void StartNextWave()
        {
            if (levelConfig == null) { Debug.LogWarning("[Wave] StartNextWave: levelConfig is null!"); return; }
            if (totalWaves == 0) { Debug.LogWarning("[Wave] StartNextWave: totalWaves == 0!"); return; }
            if (currentWaveIndex >= totalWaves - 1 && currentWaveIndex >= 0) { Debug.Log($"[Wave] All waves done (index={currentWaveIndex}/{totalWaves})"); return; }
            if (isWaveActive) { Debug.Log("[Wave] Already active, ignoring double-click"); return; }

            isWaveActive = true;
            currentWaveIndex++;
            Debug.Log($"[Wave] Starting wave {currentWaveIndex + 1}/{totalWaves}");
            EventBus.Publish(new WaveChangedEvent { CurrentWave = currentWaveIndex + 1, TotalWaves = totalWaves });

            WaveConfig wave = levelConfig.waves[currentWaveIndex];
            if (wave != null)
                StartCoroutine(SpawnWave(wave));
        }

        private IEnumerator SpawnWave(WaveConfig wave)
        {
            // ── 重置经济结算追踪数据 ──
            if (EconomyManager.Instance != null)
                EconomyManager.Instance.ResetWaveSettlement();

            // ── 敌人生成阶段 ──
            foreach (var group in wave.enemyGroups)
            {
                if (group.delayBeforeGroup > 0)
                    yield return new WaitForSeconds(group.delayBeforeGroup);

                for (int i = 0; i < group.count; i++)
                {
                    if (GameManager.Instance?.CurrentState == GameState.Defeat)
                    {
                        isWaveActive = false;
                        yield break;
                    }
                    if (SpawnEnemy(group.enemyConfig, group.spawnPointIndex))
                        aliveEnemyCount++;
                    yield return new WaitForSeconds(group.spawnInterval);
                }
            }

            // ── 波次内事件监测 ──
            // 与等待消灭并行运行
            if (wave.events != null && wave.events.Length > 0)
            {
                yield return StartCoroutine(MonitorWaveEvents(wave, Time.time));
            }

            // ── 等待敌人全部消灭 ──
            while (aliveEnemyCount > 0)
            {
                if (GameManager.Instance?.CurrentState == GameState.Defeat)
                {
                    isWaveActive = false;
                    yield break;
                }
                yield return null;
            }

            // ── 波次完成 ──
            // 经济结算：利息 + 被动收入 + 波次奖励
            var levelCfg = levelConfig;
            if (levelCfg != null)
            {
                // 利息（仅在有存款时）
                if (levelCfg.interestRate > 0f)
                {
                    var eco = EconomyManager.Instance;
                    if (eco != null && eco.Gold > 0)
                    {
                        int capped = Mathf.Min(eco.Gold, levelCfg.interestCap);
                        int interest = Mathf.FloorToInt(capped * levelCfg.interestRate);
                        if (interest > 0) eco.EarnInterest(interest);
                    }
                }
                // 被动收入
                if (levelCfg.passiveIncomePerWave > 0 && EconomyManager.Instance != null)
                    EconomyManager.Instance.EarnPassiveIncome(levelCfg.passiveIncomePerWave);
            }
            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.SetLastWaveBonus(wave.waveBonus);
                EconomyManager.Instance.EarnGold(wave.waveBonus);
            }
            EventBus.Publish(new WaveCompletedEvent { WaveNumber = currentWaveIndex + 1 });

            // ── 检查是否全部波次完成 ──
            if (AllWavesComplete)
            {
                // 无尽模式：进入无尽循环
                if (levelConfig != null && levelConfig.endlessMode)
                {
                    Debug.Log("[Wave] BossRush complete — triggering endless continuation");
                    isWaveActive = false;
                    yield return new WaitForSeconds(3f);
                    StartCoroutine(EndlessLoop());
                    yield break;
                }

                if (GameManager.Instance?.CurrentState != GameState.Defeat)
                    GameManager.Instance?.OnVictory();
                isWaveActive = false;
                yield break;
            }

            isWaveActive = false;

            if (!AllWavesComplete && GameManager.Instance?.CurrentState != GameState.Defeat
                && !blockAutoNextWave)
            {
                yield return new WaitForSeconds(3f);
                if (GameManager.Instance?.CurrentState == GameState.Playing && !blockAutoNextWave)
                    StartNextWave();
            }
        }

        /// <summary>
        /// 监测并触发波次内事件
        /// </summary>
        private IEnumerator MonitorWaveEvents(WaveConfig wave, float waveStartTime)
        {
            if (wave.events == null || wave.events.Length == 0) yield break;

            // 重置事件触发标记
            foreach (var evt in wave.events)
                if (evt != null) evt.triggered = false;

            int initialEnemyCount = aliveEnemyCount;
            float checkInterval = 0.5f;

            while (aliveEnemyCount > 0)
            {
                float elapsed = Time.time - waveStartTime;
                int deadCount = Mathf.Max(0, initialEnemyCount - aliveEnemyCount);
                float deadPercent = initialEnemyCount > 0
                    ? (float)deadCount / initialEnemyCount : 0f;

                foreach (var evt in wave.events)
                {
                    if (evt == null || evt.triggered) continue;

                    bool shouldTrigger = false;
                    switch (evt.trigger)
                    {
                        case EventTrigger.TimeAfterWaveStart:
                            shouldTrigger = elapsed >= evt.triggerValue;
                            break;
                        case EventTrigger.PercentageOfWaveDead:
                            shouldTrigger = deadPercent >= evt.triggerValue;
                            break;
                        case EventTrigger.EnemyCountRemaining:
                            shouldTrigger = aliveEnemyCount <= evt.triggerValue;
                            break;
                    }

                    if (shouldTrigger)
                    {
                        evt.triggered = true;
                        StartCoroutine(ExecuteWaveEvent(evt));
                    }
                }

                yield return new WaitForSeconds(checkInterval);
            }
        }

        /// <summary>
        /// 执行单个波次内事件
        /// </summary>
        private IEnumerator ExecuteWaveEvent(WaveEvent evt)
        {
            // 显示消息
            if (!string.IsNullOrEmpty(evt.message))
            {
                Debug.Log($"[WaveEvent] {evt.eventName}: {evt.message}");
                // 发布消息事件供 UI 显示
                EventBus.Publish(new WaveMessageEvent
                {
                    Message = evt.message,
                    Duration = evt.messageDuration,
                });
            }

            switch (evt.action)
            {
                case EventAction.SpawnReinforcements:
                    if (evt.reinforcementEnemies != null)
                    {
                        for (int i = 0; i < evt.reinforcementEnemies.Length; i++)
                        {
                            var config = evt.reinforcementEnemies[i];
                            if (config == null) continue;

                            int count = (evt.reinforcementCounts != null && i < evt.reinforcementCounts.Length)
                                ? evt.reinforcementCounts[i] : 1;
                            int spawnIdx = (evt.reinforcementSpawnPoints != null && i < evt.reinforcementSpawnPoints.Length)
                                ? evt.reinforcementSpawnPoints[i] : 0;

                            for (int n = 0; n < count; n++)
                            {
                                if (GameManager.Instance?.CurrentState == GameState.Defeat)
                                    yield break;

                                if (SpawnEnemy(config, spawnIdx))
                                    aliveEnemyCount++;
                                yield return new WaitForSeconds(evt.reinforcementInterval);
                            }
                        }
                    }
                    break;

                case EventAction.MessageOnly:
                    // 消息已显示，无需额外操作
                    break;

                case EventAction.HealAll:
                    // 治疗所有存活敌人 20% HP
                    var enemies = FindObjectsByType<TowerDefense.Enemy.EnemyBase>(
                        FindObjectsSortMode.None);
                    foreach (var e in enemies)
                    {
                        if (e != null && e.gameObject.activeInHierarchy && !e.IsDead)
                        {
                            int healAmt = Mathf.Max(1, e.Config.baseMaxHealth / 5);
                            e.Heal(healAmt);
                        }
                    }
                    break;

                case EventAction.SpeedBoost:
                    // 所有敌人临时加速 50%，持续 5 秒
                    var allEnemies = FindObjectsByType<TowerDefense.Enemy.EnemyBase>(
                        FindObjectsSortMode.None);
                    foreach (var e in allEnemies)
                    {
                        if (e != null && !e.IsDead)
                        {
                            e.SetScaling(1f, 1.5f, 1f);
                        }
                    }
                    break;
            }
        }

        /// <summary>
        /// 无尽模式循环 — 在全部波次完成后自动进入，持续生成敌人。
        /// </summary>
        private IEnumerator EndlessLoop()
        {
            int endlessWave = totalWaves + 1;
            Debug.Log($"[Endless] Starting endless mode at wave {endlessWave}");

            while (GameManager.Instance?.CurrentState != GameState.Defeat &&
                   GameManager.Instance?.CurrentState != GameState.Victory)
            {
                EventBus.Publish(new WaveChangedEvent
                {
                    CurrentWave = endlessWave,
                    TotalWaves = int.MaxValue // 无尽模式无上限
                });

                // 用 WaveConfigGenerator 生成无尽波次
                var wave = WaveConfigGenerator.GenerateEndlessWave(
                    endlessWave, waveScalingConfig, null);

                if (wave != null)
                {
                    Debug.Log($"[Endless] Spawning wave {endlessWave}");
                    yield return StartCoroutine(SpawnWave(wave));
                }

                endlessWave++;

                // 每 10 波之间的间隔
                yield return new WaitForSeconds(2f);
            }
        }

        private bool SpawnEnemy(EnemyConfig config, int spawnIndex = 0)
        {
            if (config == null || config.modelPrefab == null) return false;

            // 使用波次配表中指定的出生点索引（wave group.spawnPointIndex）
            // 仅当索引有效时才使用指定出生点，否则 fallback 到 round-robin
            int numSpawns = spawnPoints != null && spawnPoints.Length > 0 ? spawnPoints.Length : 1;
            int actualSpawn = spawnIndex;
            if (actualSpawn < 0 || actualSpawn >= numSpawns)
            {
                actualSpawn = enemySpawnCounter % numSpawns;
                enemySpawnCounter = (enemySpawnCounter + 1) % numSpawns;
            }

            Vector3 spawnPos = GetSpawnPosition(actualSpawn);
            Debug.Log($"[Spawn] {config.enemyName} (archetype={config.archetype}, spawn={actualSpawn}) wave {CurrentWaveIndex + 1}");

            // 使用 config.enemyName 作为池键名
            string poolKey = config.enemyName;
            GameObject enemyObj = Enemy.EnemyPool.Instance != null
                ? Enemy.EnemyPool.Instance.Get(poolKey)
                : null;

            if (enemyObj == null)
                enemyObj = Instantiate(config.modelPrefab, spawnPos, Quaternion.identity);

            if (enemyObj == null) return false;

            enemyObj.tag = "Enemy";
            enemyObj.transform.position = spawnPos;

            // Get BFS distance-map path (cell-by-cell, guaranteed wall-free, random tie-break)
            List<Vector3> path = null;
            if (MazePathfinder.IsReady)
            {
                path = MazePathfinder.GetFullPath(spawnPos);
                if (path.Count > 0) path.Insert(0, spawnPos);
            }

            var enemy = enemyObj.GetComponent<TowerDefense.Enemy.EnemyBase>();
            if (enemy != null)
            {
                if (path != null && path.Count > 1)
                {
                    Debug.Log($"[Spawn] BFS path: {path.Count} waypoints");
                    enemy.Initialize(path, config);
                }
                else
                {
                    Vector3 dest = basePoint != null ? basePoint.position : Vector3.zero;
                    enemy.Initialize(new List<Vector3> { spawnPos, dest }, config);
                }
                if (Enemy.EnemyPool.Instance != null)
                    enemy.SetPoolReference(Enemy.EnemyPool.Instance, poolKey);

                // 波次数值缩放 × 难度缩放
                int waveNum = currentWaveIndex + 1; // 1-based
                float hpMul = 1f, spdMul = 1f, rewMul = 1f;

                if (waveScalingConfig != null)
                {
                    hpMul = waveScalingConfig.GetHealthMultiplier(waveNum);
                    spdMul = waveScalingConfig.GetSpeedMultiplier(waveNum);
                    rewMul = waveScalingConfig.GetRewardMultiplier(waveNum);
                }

                // 应用难度乘数
                var gm = Core.GameManager.Instance;
                if (gm != null)
                {
                    var levelCfg = levelConfig;
                    if (levelCfg != null && levelCfg.difficultySettings != null)
                    {
                        int diffIdx = (int)gm.CurrentDifficulty;
                        if (diffIdx >= 0 && diffIdx < levelCfg.difficultySettings.Length)
                        {
                            var diff = levelCfg.difficultySettings[diffIdx];
                            hpMul *= diff.enemyHpMultiplier;
                            spdMul *= diff.enemySpeedMultiplier;
                            rewMul *= diff.rewardMultiplier;
                        }
                    }
                }

                if (hpMul != 1f || spdMul != 1f || rewMul != 1f)
                    enemy.SetScaling(hpMul, spdMul, rewMul);
            }
            return true;
        }

        private Vector3 GetSpawnPosition(int spawnIndex)
        {
            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                int idx = spawnIndex % spawnPoints.Length;
                if (spawnPoints[idx] != null)
                    return spawnPoints[idx].position;
            }
            if (BlockTerrainGenerator.SpawnPoints != null && BlockTerrainGenerator.SpawnPoints.Count > 0)
            {
                int idx = spawnIndex % BlockTerrainGenerator.SpawnPoints.Count;
                return BlockTerrainGenerator.SpawnPoints[idx];
            }
            return enemySpawnPoint != null ? enemySpawnPoint.position : Vector3.zero;
        }

        private void BuildMazePathfinding()
        {
            var mazeGrid = BlockTerrainGenerator.MazeGrid;
            if (mazeGrid == null) { Debug.LogWarning("[BFS] No maze grid!"); return; }

            int mw = BlockTerrainGenerator.MazeW;
            int mh = BlockTerrainGenerator.MazeH;

            var destCells = new System.Collections.Generic.List<(int, int)>();

            // If MazeConfig provided destinations, use those as BFS seeds
            if (BlockTerrainGenerator.DestinationPoints != null && BlockTerrainGenerator.DestinationPoints.Count > 0)
            {
                foreach (var dp in BlockTerrainGenerator.DestinationPoints)
                {
                    int gx = Mathf.FloorToInt((dp.x - BlockTerrainGenerator.MazeOriginX) / BlockTerrainGenerator.MazeCell);
                    int gz = Mathf.FloorToInt((dp.z - BlockTerrainGenerator.MazeOriginZ) / BlockTerrainGenerator.MazeCell);
                    gx = Mathf.Clamp(gx, 0, mw - 1);
                    gz = Mathf.Clamp(gz, 0, mh - 1);
                    // If destination cell is a wall, find nearest path cell
                    if (mazeGrid[gz, gx] != 0)
                    {
                        bool found = false;
                        for (int r = 1; r < 10 && !found; r++)
                        {
                            for (int dx = -r; dx <= r && !found; dx++)
                            {
                                for (int dz = -r; dz <= r && !found; dz++)
                                {
                                    int nx = Mathf.Clamp(gx + dx, 0, mw - 1);
                                    int nz = Mathf.Clamp(gz + dz, 0, mh - 1);
                                    if (mazeGrid[nz, nx] == 0) { gx = nx; gz = nz; found = true; }
                                }
                            }
                        }
                    }
                    if (mazeGrid[gz, gx] == 0)
                        destCells.Add((gx, gz));
                }
                Debug.Log($"[BFS] Using {destCells.Count} destinations from config");
            }
            else
            {
                // Fallback: scan right-edge path cells
                for (int z = 0; z < mh; z++)
                {
                    if (mazeGrid[z, mw - 1] == 0)
                        destCells.Add((mw - 1, z));
                }
                Debug.Log($"[BFS] Destination cells on right edge: {destCells.Count}");

                if (destCells.Count == 0)
                {
                    Vector3 dest = basePoint != null ? basePoint.position : (destinationPoint != null ? destinationPoint.position : Vector3.zero);
                    int dgx = Mathf.FloorToInt((dest.x - BlockTerrainGenerator.MazeOriginX) / BlockTerrainGenerator.MazeCell);
                    int dgz = Mathf.FloorToInt((dest.z - BlockTerrainGenerator.MazeOriginZ) / BlockTerrainGenerator.MazeCell);
                    dgx = Mathf.Clamp(dgx, 0, mw - 1);
                    dgz = Mathf.Clamp(dgz, 0, mh - 1);
                    destCells.Add((dgx, dgz));
                }
            }

            MazePathfinder.BuildMap(mazeGrid, mw, mh,
                BlockTerrainGenerator.MazeCell,
                BlockTerrainGenerator.MazeOriginX,
                BlockTerrainGenerator.MazeOriginZ,
                destCells);

            // Draw visualization of all paths from each spawn
            DrawPathHints();
        }

        /// <summary>
        /// 绘制路径提示线 — 从每个出生点到终点的可视化引导。
        /// 出生点紧邻终点时也能正确绘制，线宽加大确保可见。
        /// </summary>
        private void DrawPathHints()
        {
            if (spawnPoints == null) return;

            var mat = new Material(Shader.Find("Sprites/Default"));

            for (int i = 0; i < spawnPoints.Length; i++)
            {
                if (spawnPoints[i] == null) continue;

                var points = MazePathfinder.GetFullPath(spawnPoints[i].position);
                if (points == null || points.Count < 2) continue;
                points.Insert(0, spawnPoints[i].position);

                var visGO = new GameObject($"PathHint_{i}");
                var lr = visGO.AddComponent<LineRenderer>();
                lr.positionCount = points.Count;
                lr.startWidth = 0.8f; lr.endWidth = 0.8f;
                lr.startColor = new Color(0.2f, 0.9f, 0.2f, 0.9f);
                lr.endColor = new Color(1f, 0.2f, 0.2f, 0.8f);
                lr.material = mat;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lr.receiveShadows = false;
                for (int j = 0; j < points.Count; j++)
                {
                    var p = points[j];
                    p.y = 0.1f;
                    lr.SetPosition(j, p);
                }
            }
        }

        public bool IsInBuildArea(Vector3 position)
        {
            Vector3 localPos = position - buildAreaCenter;
            return Mathf.Abs(localPos.x) <= buildAreaSize.x / 2 &&
                   Mathf.Abs(localPos.z) <= buildAreaSize.z / 2;
        }

        public Vector3 SnapToGrid(Vector3 position)
        {
            float x = Mathf.Round((position.x - buildAreaCenter.x) / gridCellSize) * gridCellSize + buildAreaCenter.x;
            float z = Mathf.Round((position.z - buildAreaCenter.z) / gridCellSize) * gridCellSize + buildAreaCenter.z;
            return new Vector3(x, position.y, z);
        }

        #region Weather & Atmosphere

        /// <summary>
        /// 根据关卡索引应用 Tenkoku 天气和时间设定。
        /// Level 1=黄昏 Level 2=雨天 Level 3=月光 Level 4=雪天 Level 5=黎明
        /// </summary>
        private void ApplyLevelWeather(object moduleObj)
        {
            var t = moduleObj.GetType();
            int lvl = levelConfig != null ? levelConfig.levelIndex : 1;

            var mainCam = UnityEngine.Camera.main;
            if (mainCam != null)
                t.GetField("mainCamera")?.SetValue(moduleObj, mainCam.transform);

            t.GetField("useAutoFX")?.SetValue(moduleObj, true);
            t.GetField("enableAutoAdvance")?.SetValue(moduleObj, false);
            t.GetField("useAmbient")?.SetValue(moduleObj, true);
            t.GetField("enableFog")?.SetValue(moduleObj, true);

            switch (lvl)
            {
                case 1: // 黄昏 Sunset (18:30 暖橙晚霞)
                    t.GetField("systemTime")?.SetValue(moduleObj, 18.5f);
                    t.GetField("weather_OvercastAmt")?.SetValue(moduleObj, 0.1f);
                    t.GetField("weather_cloudCumulusAmt")?.SetValue(moduleObj, 0.3f);
                    t.GetField("weather_RainAmt")?.SetValue(moduleObj, 0f);
                    t.GetField("weather_SnowAmt")?.SetValue(moduleObj, 0f);
                    t.GetField("weather_WindAmt")?.SetValue(moduleObj, 0.1f);
                    t.GetField("weather_FogAmt")?.SetValue(moduleObj, 0f);
                    t.GetField("weather_temperature")?.SetValue(moduleObj, 80f);
                    break;

                case 2: // 雨天 Rainstorm
                    t.GetField("systemTime")?.SetValue(moduleObj, 13f);
                    t.GetField("weather_OvercastAmt")?.SetValue(moduleObj, 0.95f);
                    t.GetField("weather_cloudCumulusAmt")?.SetValue(moduleObj, 0.6f);
                    t.GetField("weather_RainAmt")?.SetValue(moduleObj, 0.7f);
                    t.GetField("weather_SnowAmt")?.SetValue(moduleObj, 0f);
                    t.GetField("weather_WindAmt")?.SetValue(moduleObj, 0.6f);
                    t.GetField("weather_FogAmt")?.SetValue(moduleObj, 0.3f);
                    t.GetField("weather_lightning")?.SetValue(moduleObj, 0.4f);
                    t.GetField("weather_temperature")?.SetValue(moduleObj, 60f);
                    break;

                case 3: // 月光 Moonlight
                    t.GetField("systemTime")?.SetValue(moduleObj, 23f);
                    t.GetField("weather_OvercastAmt")?.SetValue(moduleObj, 0.2f);
                    t.GetField("weather_cloudCumulusAmt")?.SetValue(moduleObj, 0.15f);
                    t.GetField("weather_RainAmt")?.SetValue(moduleObj, 0f);
                    t.GetField("weather_SnowAmt")?.SetValue(moduleObj, 0f);
                    t.GetField("weather_WindAmt")?.SetValue(moduleObj, 0.05f);
                    t.GetField("weather_FogAmt")?.SetValue(moduleObj, 0f);
                    t.GetField("weather_temperature")?.SetValue(moduleObj, 55f);
                    break;

                case 4: // 雪天 Snow
                    t.GetField("systemTime")?.SetValue(moduleObj, 14f);
                    t.GetField("weather_OvercastAmt")?.SetValue(moduleObj, 0.85f);
                    t.GetField("weather_cloudCumulusAmt")?.SetValue(moduleObj, 0.4f);
                    t.GetField("weather_RainAmt")?.SetValue(moduleObj, 0f);
                    t.GetField("weather_SnowAmt")?.SetValue(moduleObj, 0.7f);
                    t.GetField("weather_WindAmt")?.SetValue(moduleObj, 0.5f);
                    t.GetField("weather_FogAmt")?.SetValue(moduleObj, 0.4f);
                    t.GetField("weather_temperature")?.SetValue(moduleObj, 28f);
                    break;

                default: // Level 5 黎明 Dawn
                    t.GetField("systemTime")?.SetValue(moduleObj, 5.5f);
                    t.GetField("weather_OvercastAmt")?.SetValue(moduleObj, 0.15f);
                    t.GetField("weather_cloudCumulusAmt")?.SetValue(moduleObj, 0.25f);
                    t.GetField("weather_RainAmt")?.SetValue(moduleObj, 0f);
                    t.GetField("weather_SnowAmt")?.SetValue(moduleObj, 0f);
                    t.GetField("weather_WindAmt")?.SetValue(moduleObj, 0.1f);
                    t.GetField("weather_FogAmt")?.SetValue(moduleObj, 0.05f);
                    t.GetField("weather_temperature")?.SetValue(moduleObj, 65f);
                    break;
            }
        }

        #endregion

        #region Maze Terrain Generation

        private void EnsureMazeTerrain()
        {
            // Always delete and regenerate terrain to reflect latest maze data
            var existing = GameObject.Find("Terrain");
            if (existing != null) DestroyImmediate(existing);

            var oldGround = GameObject.Find("Ground");
            if (oldGround != null) Destroy(oldGround);

            var terrainRoot = new GameObject("Terrain");

            if (mazeConfig != null)
            {
                BlockTerrainGenerator.Generate(terrainRoot.transform, mazeConfig);
            }
            else
            {
                // Fallback: use level index and hardcoded maze data
                int lvl = levelConfig != null ? levelConfig.levelIndex : 1;
                BlockTerrainGenerator.Generate(terrainRoot.transform, lvl);
            }

            // Create spawn point GameObjects from generator data
            CreateSpawnAndDestinationGOs();

            // Build BFS distance-map pathfinding
            BuildMazePathfinding();

            // ── 环境装饰：运行时生成树木/岩石/草丛 ──
            SpawnEnvironment();
        }

        /// <summary>在迷宫四周生成环境装饰（天空盒在场景中设置）</summary>
        private void SpawnEnvironment()
        {
            if (GameObject.Find("Environment") != null) return;
            if (BlockTerrainGenerator.MazeGrid == null) return;

            var envRoot = new GameObject("Environment");
            var rng = new System.Random(42);

            // 尝试从 AssetDatabase 加载（编辑器运行时）或 Resources（构建后）
            GameObject treePrefab = null, rockPrefab = null, grassPrefab = null, barrelPrefab = null, housePrefab = null;
#if UNITY_EDITOR
            treePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Nicrom/Shaders/Wind/Prefabs/LPW_Tree_C1_9m_01.prefab");
            rockPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Nicrom/Shaders/Wind/Prefabs/LPW_Rock_Boulder_A1_01.prefab");
            grassPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Nicrom/Shaders/Wind/Prefabs/LPW_Grass_B1_40cm_01.prefab");
            barrelPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/LowpolyBakersHouse/Prefabs/Barrel.prefab");
            housePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/LowpolyBakersHouse/Prefabs/Baker_house.prefab");
#endif
            if (treePrefab == null) return;

            // 环境装饰散布范围：扩展的草地范围（迷宫外 10 格）
            for (int i = 0; i < 12; i++) {
                float x = (float)(-22 + rng.NextDouble() * 44);
                float z = (float)(-20 + rng.NextDouble() * 40);
                var go = Instantiate(treePrefab, new Vector3(x, -0.5f, z), Quaternion.identity, envRoot.transform);
                go.transform.localScale = Vector3.one * (0.8f + (float)rng.NextDouble() * 0.7f);
                DestroyColliders(go);
            }
            for (int i = 0; i < 10; i++) {
                float x = (float)(-22 + rng.NextDouble() * 44);
                float z = (float)(-20 + rng.NextDouble() * 40);
                var go = Instantiate(rockPrefab, new Vector3(x, -0.5f, z), Quaternion.identity, envRoot.transform);
                DestroyColliders(go);
            }
            for (int i = 0; i < 30; i++) {
                float x = (float)(-22 + rng.NextDouble() * 44);
                float z = (float)(-20 + rng.NextDouble() * 40);
                var go = Instantiate(grassPrefab, new Vector3(x, -0.5f, z), Quaternion.identity, envRoot.transform);
                go.transform.localScale = Vector3.one * (0.6f + (float)rng.NextDouble() * 0.4f);
                DestroyColliders(go);
            }
            // 木桶 — 散落在迷宫周围
            if (barrelPrefab != null) {
                for (int i = 0; i < 6; i++) {
                    float x = (float)(-22 + rng.NextDouble() * 44);
                    float z = (float)(-20 + rng.NextDouble() * 40);
                    var go = Instantiate(barrelPrefab, new Vector3(x, -0.5f, z), Quaternion.identity, envRoot.transform);
                    float s = 0.8f + (float)rng.NextDouble() * 0.4f;
                    go.transform.localScale = Vector3.one * s;
                    go.transform.rotation = Quaternion.Euler(0, (float)(rng.NextDouble() * 360), 0);
                    DestroyColliders(go);
                }
            }

            // ── 远景山脉：在迷宫边缘用大岩石堆成山形 ──
            // 注意：地面在 y=-0.6，表面在 y=-0.5。岩石以底部计算位置，按比例抬升
            if (rockPrefab != null) {
                for (int side = 0; side < 2; side++) {
                    float baseX = (side == 0) ? -25f : 21f;
                    for (int i = 0; i < 6; i++) {
                        float x = baseX + (float)rng.NextDouble() * 4f;
                        float z = (float)(-14 + rng.NextDouble() * 28);
                        float s = 1.2f + (float)rng.NextDouble() * 1.0f;
                        // 岩石底座在地面表面：中心 y = 地面表面 y + 半高
                        float y = -0.5f + s * 0.5f;
                        var go = Instantiate(rockPrefab, new Vector3(x, y, z), Quaternion.identity, envRoot.transform);
                        go.transform.localScale = Vector3.one * s;
                        DestroyColliders(go);
                    }
                }
            }
        }

        private static void DestroyColliders(GameObject go)
        {
            var cols = go.GetComponentsInChildren<Collider>(true);
            foreach (var c in cols) Destroy(c);
        }

        private void CreateSpawnAndDestinationGOs()
        {
            var spawnList = BlockTerrainGenerator.SpawnPoints;
            if (spawnList != null && spawnList.Count > 0)
            {
                spawnPoints = new Transform[spawnList.Count];
                for (int i = 0; i < spawnList.Count; i++)
                {
                    var go = new GameObject($"SpawnPoint_{i}");
                    go.transform.position = spawnList[i];
                    go.tag = "SpawnPoint";
                    spawnPoints[i] = go.transform;
                    // 出生点标记：一个木桶
#if UNITY_EDITOR
                    var barrelPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/LowpolyBakersHouse/Prefabs/Barrel.prefab");
                    if (barrelPrefab != null)
                    {
                        var marker = Instantiate(barrelPrefab);
                        marker.transform.position = spawnList[i];
                        marker.transform.localScale = Vector3.one * 0.8f;
                        marker.transform.SetParent(go.transform);
                        var cols = marker.GetComponentsInChildren<Collider>(true);
                        foreach (var c in cols) Destroy(c);
                    }
#endif
                }
                Debug.Log($"[Maze] Created {spawnList.Count} spawn points");
            }

            // Create destination buildings per corridor
            var destList = BlockTerrainGenerator.DestinationPoints;
            if (destList != null && destList.Count > 0)
            {
                var barrelPrefab = Resources.Load<GameObject>("Barrel");
                if (barrelPrefab == null)
                {
#if UNITY_EDITOR
                    barrelPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/LowpolyBakersHouse/Prefabs/Barrel.prefab");
#endif
                }
                for (int i = 0; i < destList.Count; i++)
                {
                    GameObject destObj = null;
#if UNITY_EDITOR
                    var housePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/LowpolyBakersHouse/Prefabs/Baker_house.prefab");
                    if (housePrefab != null)
                    {
                        if (i == 0)
                        {
                            var oldBase = GameObject.Find("Base");
                            if (oldBase != null) Destroy(oldBase);
                        }

                        destObj = Instantiate(housePrefab);
                        destObj.name = (i == 0) ? "Base" : $"Destination_{i}";
                        destObj.transform.position = destList[i] + Vector3.up * 0.2f;
                        destObj.transform.localScale = Vector3.one * (i == 0 ? 0.55f : 0.45f);
                        destObj.transform.rotation = Quaternion.Euler(0, i * 45f, 0);
                        destObj.tag = "Base";
                        DestroyColliders(destObj);

                        if (i == 0)
                        {
                            if (basePoint != null) basePoint = destObj.transform;
                            if (destinationPoint != null) destinationPoint.position = destList[i];
                        }
                        continue;
                    }
#endif
                    // Fallback: barrel
                    if (barrelPrefab != null)
                    {
                        destObj = Instantiate(barrelPrefab);
                        destObj.name = $"Destination_{i}";
                        destObj.transform.position = destList[i];
                        destObj.transform.localScale = Vector3.one * 1.2f;
                        DestroyColliders(destObj);
                        destObj.tag = "Base";
                    }
                    else
                    {
                        destObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        destObj.name = $"Destination_{i}";
                        destObj.transform.position = destList[i];
                        destObj.transform.localScale = new Vector3(2, 0.5f, 2);
                        var redMat = new Material(Shader.Find("Standard"));
                        redMat.color = Color.red;
                        destObj.GetComponent<Renderer>().material = redMat;
                        destObj.tag = "Base";
                    }
                }
                Debug.Log($"[Maze] Created {destList.Count} destination cubes");
            }
            else
            {
                // Fallback: single destination
                var dest = BlockTerrainGenerator.DestinationPoint;
                if (dest != Vector3.zero)
                {
                    var destGO = new GameObject("Destination");
                    destGO.transform.position = dest;
                    destinationPoint = destGO.transform;
                    Debug.Log($"[Maze] Destination at {dest}");
                }
            }
        }

        #endregion

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0, 1, 0, 0.2f);
            Gizmos.DrawCube(buildAreaCenter, buildAreaSize);
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(buildAreaCenter, buildAreaSize);
        }

        private void DisableLabelRaycast(string btnName)
        {
            if (gameCanvas == null) return;
            var tr = gameCanvas.transform.Find(btnName);
            if (tr == null) return;
            var labelTr = tr.Find("Label");
            if (labelTr == null) return;
            var tmp = labelTr.GetComponent<TMPro.TextMeshProUGUI>();
            if (tmp != null) tmp.raycastTarget = false;
            var labelRT = labelTr.GetComponent<RectTransform>();
            if (labelRT != null)
            {
                labelRT.anchorMin = Vector2.zero;
                labelRT.anchorMax = Vector2.one;
                labelRT.sizeDelta = Vector2.zero;
                labelRT.anchoredPosition = Vector2.zero;
            }
        }

        private UnityEngine.UI.Button FixHUDButton(string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            if (gameCanvas == null) return null;
            var tr = gameCanvas.transform.Find(name);
            if (tr == null) return null;
            var rt = tr.GetComponent<RectTransform>();
            if (rt == null) return null;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var btn = tr.GetComponent<UnityEngine.UI.Button>();
            return btn;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
