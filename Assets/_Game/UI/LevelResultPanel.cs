using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TowerDefense.Core;
using TowerDefense.Level;

namespace TowerDefense.UI
{
    public class LevelResultPanel : MonoBehaviour
    {
        private GameObject panelRoot;
        private TextMeshProUGUI titleText;
        private TextMeshProUGUI statsText;
        private Button retryButton;
        private Button nextLevelButton;
        private Button menuButton;

        private int currentLevelIndex;
        private int earnedStars;

        private void Awake()
        {
            CreateUI();
        }

        private void CreateUI()
        {
            var canvas = GameObject.Find("GameHUD")?.GetComponent<Canvas>();
            if (canvas == null) canvas = FindObjectOfType<Canvas>();
            if (canvas == null) return;

            // Root panel (overlay)
            panelRoot = new GameObject("LevelResultPanel");
            panelRoot.transform.SetParent(canvas.transform, false);
            var rootRT = panelRoot.AddComponent<RectTransform>();
            rootRT.anchorMin = Vector2.zero;
            rootRT.anchorMax = Vector2.one;
            rootRT.sizeDelta = Vector2.zero;
            var bg = panelRoot.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.75f);

            // Title
            var titleGO = new GameObject("Title");
            titleGO.transform.SetParent(panelRoot.transform, false);
            titleText = titleGO.AddComponent<TextMeshProUGUI>();
            titleText.fontSize = 48;
            titleText.fontStyle = FontStyles.Bold;
            titleText.alignment = TextAlignmentOptions.Center;
            var titleRT = titleGO.GetComponent<RectTransform>();
            titleRT.anchorMin = new Vector2(0.5f, 0.5f);
            titleRT.anchorMax = new Vector2(0.5f, 0.5f);
            titleRT.sizeDelta = new Vector2(400, 60);
            titleRT.anchoredPosition = new Vector2(0, 80);

            // Stats
            var statsGO = new GameObject("Stats");
            statsGO.transform.SetParent(panelRoot.transform, false);
            statsText = statsGO.AddComponent<TextMeshProUGUI>();
            statsText.fontSize = 24;
            statsText.alignment = TextAlignmentOptions.Center;
            statsText.color = new Color(0.85f, 0.85f, 0.85f);
            var statsRT = statsGO.GetComponent<RectTransform>();
            statsRT.anchorMin = new Vector2(0.5f, 0.5f);
            statsRT.anchorMax = new Vector2(0.5f, 0.5f);
            statsRT.sizeDelta = new Vector2(400, 80);
            statsRT.anchoredPosition = new Vector2(0, 10);

            // Retry button
            retryButton = MakeButton("RetryBtn", "重试", new Vector2(0, -70), () => {
                panelRoot.SetActive(false);
                UnityEngine.SceneManagement.SceneManager.LoadScene(
                    UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            });

            // Next Level button
            nextLevelButton = MakeButton("NextBtn", "下一关", new Vector2(0, -140), () => {
                if (!HasNextLevel()) return;
                panelRoot.SetActive(false);
                string sceneName = GetNextLevelSceneName();
                UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
            });

            // Main Menu button
            menuButton = MakeButton("MenuBtn", "主菜单", new Vector2(0, -210), () => {
                panelRoot.SetActive(false);
                UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
            });

            panelRoot.SetActive(false);
        }

        private Button MakeButton(string name, string label, Vector2 pos, UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject(name);
            go.transform.SetParent(panelRoot.transform, false);
            var btn = go.AddComponent<Button>();
            var img = go.AddComponent<Image>();
            img.color = new Color(0.2f, 0.4f, 0.8f);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(260, 55);
            rt.anchoredPosition = pos;

            var labelGO = new GameObject("Label");
            labelGO.transform.SetParent(go.transform, false);
            var tmp = labelGO.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 24;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            var lrt = labelGO.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.sizeDelta = Vector2.zero;

            btn.onClick.AddListener(action);
            return btn;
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
                ShowVictory();
            else if (e.NewState == GameState.Defeat)
                ShowDefeat();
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

            titleText.text = "胜利！";
            titleText.color = Color.green;
            UpdateStats(true);
            RefreshButtons();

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

            titleText.text = "失败";
            titleText.color = Color.red;
            UpdateStats(false);

            // Defeat: hide NEXT LEVEL button, show only RETRY + MAIN MENU
            nextLevelButton.interactable = false;
            nextLevelButton.gameObject.SetActive(false);
        }

        private void RefreshButtons()
        {
            bool hasNext = HasNextLevel();
            nextLevelButton.interactable = hasNext;
            nextLevelButton.gameObject.SetActive(hasNext);
        }

        private void UpdateStats(bool victory)
        {
            var eco = Economy.EconomyManager.Instance;
            int displayWave = LevelManager.Instance != null
                ? LevelManager.Instance.CurrentWaveIndex + 1
                : 0;
            string starsStr = earnedStars > 0 ? new string('*', earnedStars) : "";
            string stats = victory
                ? $"{starsStr}\n剩余生命: {eco?.Lives ?? 0}\n金币: {eco?.Gold ?? 0}"
                : $"游戏结束\n最终波次: {displayWave}";
            statsText.text = stats;
        }

        private string GetNextLevelSceneName()
        {
            var config = LevelManager.Instance?.CurrentLevelConfig;
            if (config != null)
            {
                int nextIndex = config.levelIndex + 1;
                string name = $"Level_{nextIndex}";
                Debug.Log($"[Result] Next level = {name} (config.levelIndex={config.levelIndex}+1)");
                return name;
            }
            int fallbackIndex = currentLevelIndex + 2;
            string fb = $"Level_{fallbackIndex}";
            Debug.Log($"[Result] Next level = {fb} (fallback, currentLevelIndex={currentLevelIndex}+2)");
            return fb;
        }

        private bool HasNextLevel()
        {
            string nextScene = GetNextLevelSceneName();
            bool ok = Application.CanStreamedLevelBeLoaded(nextScene);
            Debug.Log($"[Result] HasNextLevel('{nextScene}'): {ok}");
            return ok;
        }
    }
}
