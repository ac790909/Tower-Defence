using UnityEngine;
using UnityEngine.EventSystems;
using TowerDefense.Core;
using TowerDefense.Economy;
using TowerDefense.Level;
using TowerDefense.UI;
using TowerDefense.Audio;
using TowerDefense.Enemy;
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

        [Header("Pool Prefabs (auto-linked by SceneGenerator)")]
        [SerializeField] private GameObject[] enemyPrefabs;
        [SerializeField] private GameObject[] projectilePrefabs;

        [Header("Scene References (set if not auto-found)")]
        [SerializeField] private LevelManager levelManager;
        [SerializeField] private Tutorial.TutorialManager tutorialManager;
        [SerializeField] private Camera.CameraController cameraController;
        [SerializeField] private Tower.TowerPlacer towerPlacer;

        private void Awake()
        {
            InitializeCoreSystems();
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

            // AudioManager — create if missing (causes NRE in TowerAttack, ProjectileBase, TowerBase otherwise)
            if (AudioManager.Instance == null)
            {
                var audioGO = new GameObject("AudioManager");
                audioGO.AddComponent<AudioManager>();
                audioGO.AddComponent<AudioListener>(); // fallback listener
            }

            // Find scene-specific references
            if (levelManager == null)
                levelManager = FindObjectOfType<LevelManager>();

            if (tutorialManager == null)
                tutorialManager = FindObjectOfType<Tutorial.TutorialManager>();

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

            // Register enemy prefabs with EnemyPool
            RegisterPools();

            // Start tutorial if configured
            var levelConfig = LevelManager.Instance?.CurrentLevelConfig;
            if (levelConfig != null && levelConfig.hasTutorial && Tutorial.TutorialManager.Instance != null)
            {
                Tutorial.TutorialManager.Instance.StartTutorial(levelConfig.tutorialSteps);
            }
        }

        private void RegisterPools()
        {
            // Register enemies with EnemyPool
            var enemyPool = EnemyPool.Instance;
            if (enemyPool != null && enemyPrefabs != null)
            {
                foreach (var prefab in enemyPrefabs)
                {
                    if (prefab != null)
                        enemyPool.RegisterEnemy(prefab.name, prefab);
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
