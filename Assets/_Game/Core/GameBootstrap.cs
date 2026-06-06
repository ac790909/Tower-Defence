using UnityEngine;
using UnityEngine.EventSystems;
using TowerDefense.Core;
using TowerDefense.Enemy;
using TowerDefense.Economy;
using TowerDefense.Level;
using TowerDefense.UI;
using TowerDefense.Audio;
using TowerDefense.Projectile;
using TowerDefense.Tower;

namespace TowerDefense.Core
{
    public class GameBootstrap : MonoBehaviour
    {
        [Header("Prefab References")]
        [SerializeField] private GameObject gameManagerPrefab;
        [SerializeField] private GameObject poolManagerPrefab;
        [SerializeField] private GameObject economyManagerPrefab;
        [SerializeField] private GameObject eventSystemPrefab;

        [Header("Enemy Configs (auto-linked by SceneGenerator)")]
        [SerializeField] private EnemyConfig[] enemyConfigs;
        [SerializeField] private GameObject[] projectilePrefabs;

        [Header("Scene References (set if not auto-found)")]
        [SerializeField] private LevelManager levelManager;
        [SerializeField] private Camera.CameraController cameraController;
        [SerializeField] private Tower.TowerPlacer towerPlacer;

        private void Awake()
        {
            InitializeCoreSystems();
        }

        private void OnEnable()
        {
            // Re-register pools on every scene load (GameBootstrap is DontDestroyOnLoad, Start() won't re-run)
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            // On scene transitions, re-acquire scene references and re-register pools
            if (GameManager.Instance != null && LevelManager.Instance != null)
                StartGame();
        }

        private void InitializeCoreSystems()
        {
            // Core managers are DontDestroyOnLoad, check if they exist
            if (GameManager.Instance == null && gameManagerPrefab != null)
                Instantiate(gameManagerPrefab);

            if (PoolManager.Instance == null && poolManagerPrefab != null)
                Instantiate(poolManagerPrefab);

            if (EconomyManager.Instance == null && economyManagerPrefab != null)
                Instantiate(economyManagerPrefab);

            // AudioManager — create if missing (causes NRE in TowerController, ProjectileBase, TowerBase otherwise)
            // Note: Do NOT add AudioListener here — main camera already has one
            if (AudioManager.Instance == null)
            {
                var audioGO = new GameObject("AudioManager");
                audioGO.AddComponent<AudioManager>();
            }

            // Find scene-specific references
            if (levelManager == null)
                levelManager = FindObjectOfType<LevelManager>();

            if (cameraController == null)
                cameraController = FindObjectOfType<Camera.CameraController>();

            if (towerPlacer == null)
                towerPlacer = FindObjectOfType<Tower.TowerPlacer>();

            // If no TowerPlacer exists, create one on a persistent object
            if (towerPlacer == null)
            {
                var tpGO = new GameObject("TowerPlacer");
                towerPlacer = tpGO.AddComponent<TowerPlacer>();
                DontDestroyOnLoad(tpGO);
            }

            // Ensure EventSystem exists (uGUI buttons require it)
            if (FindObjectOfType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
                es.AddComponent<StandaloneInputModule>();
                DontDestroyOnLoad(es);
            }

            // Add PhysicsRaycaster to main camera for 3D UI interaction support
            var mainCam = UnityEngine.Camera.main;
            if (mainCam != null && mainCam.GetComponent<PhysicsRaycaster>() == null)
                mainCam.gameObject.AddComponent<PhysicsRaycaster>();
        }

        private void Start()
        {
            // Check if we're in a game scene and need to start
            if (GameManager.Instance != null && LevelManager.Instance != null)
            {
                StartGame();
            }
        }

        private void StartGame()
        {
            GameManager.Instance.StartGame();

            // Create LevelResultPanel (auto-builds its UI in Awake)
            if (FindObjectOfType<LevelResultPanel>() == null)
            {
                var resultGO = new GameObject("LevelResultPanel");
                resultGO.AddComponent<LevelResultPanel>();
            }

            // Create TowerInfoPanel (auto-builds its UI in Awake)
            if (FindObjectOfType<TowerInfoPanel>() == null)
            {
                var infoGO = new GameObject("TowerInfoPanel");
                infoGO.AddComponent<TowerInfoPanel>();
            }

            // Register enemy prefabs with EnemyPool
            RegisterPools();
        }

        private void RegisterPools()
        {
            // Register enemies with EnemyPool using EnemyConfig
            var enemyPool = EnemyPool.Instance;
            if (enemyPool != null && enemyConfigs != null)
            {
                foreach (var config in enemyConfigs)
                {
                    if (config != null)
                        enemyPool.RegisterEnemy(config);
                }
            }

            // Register projectiles with ProjectilePool
            var projectilePool = ProjectilePool.Instance;
            if (projectilePool != null && projectilePrefabs != null)
            {
                foreach (var prefab in projectilePrefabs)
                {
                    if (prefab != null)
                        projectilePool.Register(prefab.name, prefab);
                }
            }
        }
    }
}
