using UnityEngine;
using TowerDefense.Economy;
using TowerDefense.Level;
using TowerDefense.UI;

namespace TowerDefense.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Game Settings")]
        [SerializeField] private int baseLives = 20;
        [SerializeField] private int startGold = 200;
        [SerializeField] private float gameSpeed = 1f;

        public GameState CurrentState { get; private set; } = GameState.None;
        public int BaseLives => baseLives;
        public float GameSpeed => gameSpeed;

        private GameState previousState;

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
            EconomyManager.Instance.ResetGold(config?.startGold ?? startGold);
            EconomyManager.Instance.ResetLives(config?.baseLives ?? baseLives);
            ChangeState(GameState.Playing);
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
            EventBus.Publish(new GameSpeedChangedEvent { Speed = speed });
        }

        public void ToggleSpeed()
        {
            SetGameSpeed(gameSpeed >= 2f ? 1f : 2f);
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
