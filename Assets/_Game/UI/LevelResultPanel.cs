using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TowerDefense.Core;
using TowerDefense.Level;

namespace TowerDefense.UI
{
    public class LevelResultPanel : MonoBehaviour
    {
        [Header("Panel")]
        [SerializeField] private GameObject panelRoot;

        [Header("Results")]
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private GameObject[] starObjects;
        [SerializeField] private TextMeshProUGUI statsText;

        [Header("Buttons")]
        [SerializeField] private Button retryButton;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private Button menuButton;

        private int currentLevelIndex;
        private int earnedStars;

        private void Start()
        {
            if (retryButton != null) retryButton.onClick.AddListener(OnRetry);
            if (nextLevelButton != null) nextLevelButton.onClick.AddListener(OnNextLevel);
            if (menuButton != null) menuButton.onClick.AddListener(OnMenu);

            panelRoot.SetActive(false);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<GameStateChangedEvent>(OnGameStateChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<GameStateChangedEvent>(OnGameStateChanged);
        }

        private void OnGameStateChanged(GameStateChangedEvent e)
        {
            if (e.NewState == GameState.Victory)
            {
                ShowVictory();
            }
            else if (e.NewState == GameState.Defeat)
            {
                ShowDefeat();
            }
        }

        private int GetCurrentLevelIndex()
        {
            var config = LevelManager.Instance?.CurrentLevelConfig;
            if (config != null && config.levelIndex > 0)
                return config.levelIndex - 1;
            return 0;
        }

        public void ShowVictory()
        {
            currentLevelIndex = GetCurrentLevelIndex();
            panelRoot.SetActive(true);

            int livesRemaining = Economy.EconomyManager.Instance?.Lives ?? 0;
            var levelConfig = LevelManager.Instance?.CurrentLevelConfig;

            if (levelConfig != null)
            {
                if (livesRemaining >= levelConfig.starsThreeLivesRemaining)
                    earnedStars = 3;
                else if (livesRemaining >= levelConfig.starsTwoLivesRemaining)
                    earnedStars = 2;
                else
                    earnedStars = 1;
            }
            else
            {
                earnedStars = 1;
            }

            if (titleText != null)
            {
                titleText.text = "VICTORY!";
                titleText.color = Color.green;
            }

            UpdateStars();
            UpdateStats(true);

            if (currentLevelIndex >= 0)
            {
                EventBus.Publish(new LevelCompletedEvent { LevelIndex = currentLevelIndex, Stars = earnedStars });
            }
        }

        public void ShowDefeat()
        {
            currentLevelIndex = GetCurrentLevelIndex();
            panelRoot.SetActive(true);
            earnedStars = 0;

            if (titleText != null)
            {
                titleText.text = "DEFEAT";
                titleText.color = Color.red;
            }

            UpdateStars();
            UpdateStats(false);
        }

        private void UpdateStars()
        {
            for (int i = 0; i < (starObjects?.Length ?? 0); i++)
            {
                if (starObjects[i] != null)
                    starObjects[i].SetActive(i < earnedStars);
            }
        }

        private void UpdateStats(bool victory)
        {
            if (statsText == null) return;

            var eco = Economy.EconomyManager.Instance;
            string stats = victory
                ? $"Lives Remaining: {eco?.Lives ?? 0}\nGold: {eco?.Gold ?? 0}"
                : $"Game Over\nFinal Wave: {LevelManager.Instance?.CurrentWaveIndex ?? 0}";

            statsText.text = stats;
        }

        private string GetNextLevelSceneName()
        {
            var config = LevelManager.Instance?.CurrentLevelConfig;
            if (config != null)
            {
                int nextIndex = config.levelIndex + 1;
                return $"Level_{nextIndex}";
            }
            int fallbackIndex = currentLevelIndex + 2;
            return $"Level_{fallbackIndex}";
        }

        private bool HasNextLevel()
        {
            string nextScene = GetNextLevelSceneName();
            return Application.CanStreamedLevelBeLoaded(nextScene);
        }

        private void OnRetry()
        {
            panelRoot.SetActive(false);
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }

        private void OnNextLevel()
        {
            if (!HasNextLevel()) return;

            panelRoot.SetActive(false);
            string sceneName = GetNextLevelSceneName();
            UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
        }

        private void OnMenu()
        {
            panelRoot.SetActive(false);
            UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        }
    }
}
