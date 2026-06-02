using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Economy;
using TowerDefense.UI;

namespace TowerDefense.Level
{
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance { get; private set; }

        [Header("References")]
        [SerializeField] private Transform enemySpawnPoint;
        [SerializeField] private Transform basePoint;
        [SerializeField] private Transform[] waypoints;
        [SerializeField] private LevelConfig levelConfig;

        [Header("Build Area")]
        [SerializeField] private Vector3 buildAreaCenter;
        [SerializeField] private Vector3 buildAreaSize = new Vector3(20, 0, 20);
        [SerializeField] private float gridCellSize = 2f;
        [SerializeField] private LayerMask buildableLayer;

        public LevelConfig CurrentLevelConfig => levelConfig;
        public Transform[] Waypoints => waypoints;
        public Transform BasePoint => basePoint;
        public Transform EnemySpawnPoint => enemySpawnPoint;
        public Vector3 BuildAreaCenter => buildAreaCenter;
        public Vector3 BuildAreaSize => buildAreaSize;
        public float GridCellSize => gridCellSize;
        public LayerMask BuildableLayer => buildableLayer;

        private int currentWaveIndex = -1;
        private int aliveEnemyCount = 0;
        private bool isWaveActive = false;
        private int totalWaves => levelConfig != null ? levelConfig.waves.Length : 0;
        public int CurrentWaveIndex => currentWaveIndex;
        public int TotalWaves => totalWaves;
        public bool AllWavesComplete => currentWaveIndex >= totalWaves - 1;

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

        private void OnEnable()
        {
            EventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Subscribe<EnemyKilledEvent>(OnEnemyKilled);
            EventBus.Subscribe<EnemyReachedBaseEvent>(OnEnemyReachedBase);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
            EventBus.Unsubscribe<EnemyKilledEvent>(OnEnemyKilled);
            EventBus.Unsubscribe<EnemyReachedBaseEvent>(OnEnemyReachedBase);
            isWaveActive = false;
        }

        private void OnEnemyKilled(EnemyKilledEvent e)
        {
            aliveEnemyCount--;
        }

        private void OnEnemyReachedBase(EnemyReachedBaseEvent e)
        {
            aliveEnemyCount--;
        }

        private void OnGameStateChanged(GameStateChangedEvent e)
        {
            // Waves are started manually via the START WAVE button — no auto-trigger
        }

        public void StartNextWave()
        {
            if (levelConfig == null) return;
            if (currentWaveIndex >= totalWaves - 1 && currentWaveIndex >= 0) return;
            if (isWaveActive) return; // Prevent double-click while a wave is in progress

            isWaveActive = true; // Set immediately to prevent double-spawn
            currentWaveIndex++;
            EventBus.Publish(new WaveChangedEvent { CurrentWave = currentWaveIndex + 1, TotalWaves = totalWaves });
            EventBus.Publish(new WaveStartedEvent { WaveNumber = currentWaveIndex + 1 });

            WaveConfig wave = levelConfig.waves[currentWaveIndex];
            if (wave != null)
            {
                StartCoroutine(SpawnWave(wave));
            }
        }

        private IEnumerator SpawnWave(WaveConfig wave)
        {

            foreach (var group in wave.enemyGroups)
            {
                if (group.delayBeforeGroup > 0)
                    yield return new WaitForSeconds(group.delayBeforeGroup);

                for (int i = 0; i < group.count; i++)
                {
                    SpawnEnemy(group.enemyPrefab, group.enemyType);
                    aliveEnemyCount++;
                    yield return new WaitForSeconds(group.spawnInterval);
                }
            }

            while (aliveEnemyCount > 0)
            {
                if (GameManager.Instance?.CurrentState == GameState.Defeat)
                    yield break;
                yield return null;
            }

            EconomyManager.Instance.EarnGold(wave.waveBonus);
            EventBus.Publish(new WaveCompletedEvent { WaveNumber = currentWaveIndex + 1 });

            if (AllWavesComplete)
            {
                GameManager.Instance?.OnVictory();
            }

            isWaveActive = false;
        }

        private void SpawnEnemy(GameObject prefab, EnemyType type)
        {
            if (prefab == null || enemySpawnPoint == null) return;

            GameObject enemyObj = Enemy.EnemyPool.Instance != null
                ? Enemy.EnemyPool.Instance.Get(prefab.name)
                : null;

            if (enemyObj == null)
                enemyObj = Instantiate(prefab, enemySpawnPoint.position, Quaternion.identity);

            enemyObj.tag = "Enemy";
            enemyObj.transform.position = enemySpawnPoint.position;

            var enemy = enemyObj.GetComponent<TowerDefense.Enemy.EnemyBase>();
            if (enemy != null)
            {
                enemy.Initialize(waypoints, type);
                if (Enemy.EnemyPool.Instance != null)
                    enemy.SetPoolReference(Enemy.EnemyPool.Instance, prefab.name);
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

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0, 1, 0, 0.2f);
            Gizmos.DrawCube(buildAreaCenter, buildAreaSize);
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(buildAreaCenter, buildAreaSize);

            if (waypoints != null)
            {
                Gizmos.color = Color.red;
                for (int i = 0; i < waypoints.Length; i++)
                {
                    if (waypoints[i] != null)
                    {
                        Gizmos.DrawSphere(waypoints[i].position, 0.5f);
                        if (i > 0 && waypoints[i - 1] != null)
                            Gizmos.DrawLine(waypoints[i - 1].position, waypoints[i].position);
                    }
                }
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
