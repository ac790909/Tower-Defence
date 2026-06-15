using UnityEngine;
using TowerDefense.Economy;
using TowerDefense.Level;
using TowerDefense.UI;

namespace TowerDefense.Core
{
    public enum GameDifficulty
    {
        Easy = 0,
        Normal = 1,
        Hard = 2,
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Game Settings")]
        [SerializeField] private int baseLives = 20;
        [SerializeField] private int startGold = 200;
        [SerializeField] private float gameSpeed = 1f;

        [Header("难度选择")]
        [SerializeField] private GameDifficulty currentDifficulty = GameDifficulty.Normal;
        public GameDifficulty CurrentDifficulty => currentDifficulty;

        public GameState CurrentState { get; private set; } = GameState.None;
        public int BaseLives => baseLives;
        public float GameSpeed => gameSpeed;

        private GameState previousState;

        public void SetDifficulty(GameDifficulty difficulty)
        {
            currentDifficulty = difficulty;
            Debug.Log($"[Game] Difficulty set to {difficulty}");
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
        }

        private void Start()
        {
            // 如果在关卡场景（有 LevelManager），不自动进入 Menu
            if (FindObjectOfType<Level.LevelManager>() == null)
                ChangeState(GameState.Menu);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<LevelCompletedEvent>(OnLevelCompleted);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<LevelCompletedEvent>(OnLevelCompleted);
        }

        private void OnLevelCompleted(LevelCompletedEvent e)
        {
            // Award level completion gold bonus
            if (EconomyManager.Instance?.CostConfig != null)
                EconomyManager.Instance.EarnGold(EconomyManager.Instance.CostConfig.levelCompletionBonus);

            // Persist via SaveManager only (unified persistence path)
            var saveData = SaveManager.Load();
            saveData.SetStars(e.LevelIndex, e.Stars);
            saveData.lastCompletedLevel = Mathf.Max(saveData.lastCompletedLevel, e.LevelIndex);
            SaveManager.Save(saveData);
        }

        public void ChangeState(GameState newState)
        {
            if (newState == CurrentState) return;

            previousState = CurrentState;
            CurrentState = newState;

            EventBus.Publish(new GameStateChangedEvent
            {
                NewState = newState,
                PreviousState = previousState
            });

            Debug.Log($"Game State: {previousState} → {newState}");

            switch (newState)
            {
                case GameState.Playing:
                    Time.timeScale = gameSpeed;
                    break;
                case GameState.Paused:
                    Time.timeScale = 0f;
                    break;
                default:
                    Time.timeScale = 1f;
                    break;
            }
        }

        public void StartGame()
        {
            var config = LevelManager.Instance?.CurrentLevelConfig;
            if (config == null)
            {
                Debug.LogWarning("[Game] StartGame: No LevelConfig found!");
                return;
            }
            ApplyDifficultySettings(config);
            if (EconomyManager.Instance != null)
            {
                int diffGold = config.startGold;
                int diffLives = config.baseLives;
                var diffConfig = GetDifficultyConfig(config);
                if (diffConfig != null)
                {
                    diffGold += diffConfig.startGoldModifier;
                    diffLives += diffConfig.extraLivesModifier;
                }
                EconomyManager.Instance.ResetGold(Mathf.Max(0, diffGold));
                EconomyManager.Instance.ResetLives(Mathf.Max(1, diffLives));
            }
            ChangeState(GameState.Playing);
        }

        private void ApplyDifficultySettings(LevelConfig config)
        {
            var diffConfig = GetDifficultyConfig(config);
            if (diffConfig == null) return;
            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.SetCostMultiplier(diffConfig.towerCostMultiplier);
                EconomyManager.Instance.SetRewardMultiplier(diffConfig.rewardMultiplier);
            }
            Debug.Log($"[Game] Applied difficulty: HP={diffConfig.enemyHpMultiplier} Speed={diffConfig.enemySpeedMultiplier} " +
                      $"Cost={diffConfig.towerCostMultiplier} Reward={diffConfig.rewardMultiplier}");
        }

        private DifficultyConfig GetDifficultyConfig(LevelConfig config)
        {
            if (config.difficultySettings == null || config.difficultySettings.Length == 0) return null;
            int idx = (int)currentDifficulty;
            if (idx < 0 || idx >= config.difficultySettings.Length) return null;
            return config.difficultySettings[idx];
        }

        public void PauseGame()
        {
            if (CurrentState == GameState.Playing)
                ChangeState(GameState.Paused);
        }

        public void ResumeGame()
        {
            if (CurrentState == GameState.Paused)
                ChangeState(GameState.Playing);
        }

        public void SetGameSpeed(float speed)
        {
            gameSpeed = speed;
            if (CurrentState == GameState.Playing)
                Time.timeScale = speed;
        }

        public void ToggleSpeed()
        {
            float next = gameSpeed >= 4f ? 1f : gameSpeed * 2f;
            SetGameSpeed(next);
        }

        public void OnVictory()
        {
            ChangeState(GameState.Victory);
        }

        public void OnDefeat()
        {
            ChangeState(GameState.Defeat);
        }

        public void ReturnToMenu()
        {
            ChangeState(GameState.Menu);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
