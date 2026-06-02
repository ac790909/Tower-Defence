using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

namespace TowerDefense.UI
{
    public class LevelSelectUI : MonoBehaviour
    {
        [System.Serializable]
        public class LevelInfo
        {
            public string levelName = "Level 1";
            public string sceneName = "Level_1";
            public string description;
            public Sprite previewImage;
            public int unlockCost = 0;
        }

        [Header("Level List")]
        [SerializeField] private LevelInfo[] levels;

        [Header("UI References")]
        [SerializeField] private Transform levelButtonContainer;
        [SerializeField] private GameObject levelButtonPrefab;

        [Header("Info Panel")]
        [SerializeField] private GameObject infoPanel;
        [SerializeField] private TextMeshProUGUI levelNameText;
        [SerializeField] private TextMeshProUGUI levelDescriptionText;
        [SerializeField] private Image levelPreviewImage;
        [SerializeField] private Button playButton;
        [SerializeField] private Button backButton;

        private int selectedLevelIndex = -1;

        private Dictionary<int, int> starProgress = new Dictionary<int, int>();

        private void Start()
        {
            LoadProgress();
            GenerateLevelButtons();

            if (backButton != null)
                backButton.onClick.AddListener(OnBack);
            if (playButton != null)
                playButton.onClick.AddListener(OnPlayLevel);

            if (infoPanel != null)
                infoPanel.SetActive(false);
        }

        private void LoadProgress()
        {
            // Primary: PlayerPrefs
            // Fallback: SaveManager JSON
            var saveData = Core.SaveManager.Load();

            for (int i = 0; i < levels.Length; i++)
            {
                int stars = PlayerPrefs.GetInt($"Level_{i}_Stars", 0);

                // Fallback: if PlayerPrefs has 0, try SaveManager
                if (stars == 0)
                {
                    stars = saveData.GetStars(i);
                    if (stars > 0)
                    {
                        // Sync back to PlayerPrefs so next load is consistent
                        PlayerPrefs.SetInt($"Level_{i}_Stars", stars);
                    }
                }

                starProgress[i] = stars;
            }

            PlayerPrefs.Save();
        }

        private void SaveProgress()
        {
            var saveData = Core.SaveManager.Load();

            foreach (var kvp in starProgress)
            {
                PlayerPrefs.SetInt($"Level_{kvp.Key}_Stars", kvp.Value);
                saveData.SetStars(kvp.Key, kvp.Value);
            }

            PlayerPrefs.Save();
            Core.SaveManager.Save(saveData);
        }

        private void GenerateLevelButtons()
        {
            for (int i = 0; i < levels.Length; i++)
            {
                int index = i;
                GameObject btnObj = Instantiate(levelButtonPrefab, levelButtonContainer);
                btnObj.SetActive(true);  // template is inactive, activate the copy

                var button = btnObj.GetComponent<Button>();
                var text = btnObj.GetComponentInChildren<TextMeshProUGUI>();
                var starsText = btnObj.transform.Find("StarsText")?.GetComponent<TextMeshProUGUI>();

                bool unlocked = IsLevelUnlocked(index);
                if (button != null)
                {
                    button.interactable = unlocked;
                    button.onClick.AddListener(() => OnLevelSelected(index));
                }

                if (text != null)
                {
                    text.text = unlocked ? levels[index].levelName : "\U0001f512 Locked";
                }

                if (starsText != null && unlocked)
                {
                    int stars = starProgress.GetValueOrDefault(index, 0);
                    starsText.text = new string('⭐', stars);
                }
            }
        }

        private bool IsLevelUnlocked(int levelIndex)
        {
            if (levelIndex == 0) return true;
            // Unlock if previous level has at least 1 star
            return starProgress.GetValueOrDefault(levelIndex - 1, 0) >= 1;
        }

        private void OnLevelSelected(int index)
        {
            selectedLevelIndex = index;
            var level = levels[index];

            if (infoPanel != null)
            {
                infoPanel.SetActive(true);
                if (levelNameText != null)
                    levelNameText.text = level.levelName;
                if (levelDescriptionText != null)
                    levelDescriptionText.text = level.description;
                if (levelPreviewImage != null && level.previewImage != null)
                    levelPreviewImage.sprite = level.previewImage;

                int stars = starProgress.GetValueOrDefault(index, 0);
                if (playButton != null)
                    playButton.interactable = stars > 0 || index == 0;
            }
        }

        private void OnPlayLevel()
        {
            if (selectedLevelIndex >= 0 && selectedLevelIndex < levels.Length)
            {
                SceneManager.LoadScene(levels[selectedLevelIndex].sceneName);
            }
        }

        private void OnBack()
        {
            SceneManager.LoadScene("MainMenu");
        }

        private void OnEnable()
        {
            Core.EventBus.Subscribe<Core.LevelCompletedEvent>(OnLevelCompleted);
        }

        private void OnDisable()
        {
            Core.EventBus.Unsubscribe<Core.LevelCompletedEvent>(OnLevelCompleted);
        }

        private void OnLevelCompleted(Core.LevelCompletedEvent e)
        {
            if (starProgress.ContainsKey(e.LevelIndex))
            {
                if (e.Stars > starProgress[e.LevelIndex])
                {
                    starProgress[e.LevelIndex] = e.Stars;
                    SaveProgress();
                }
            }
            else
            {
                starProgress[e.LevelIndex] = e.Stars;
                SaveProgress();
            }
        }
    }
}
