using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TowerDefense.UI
{
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private string gameSceneName = "LevelSelect";

        [SerializeField] private GameObject settingsPanel;

        private AchievementPanel achievementPanel;

        private void Start()
        {
            FindAndWireButton("StartBtn", OnStartGame);
            FindAndWireButton("SettingsBtn", OnOpenSettings);
            FindAndWireButton("QuitBtn", OnQuitGame);
            FindAndWireButton("CodexBtn", OnOpenCodex);
            FindAndWireButton("AchievementBtn", OnOpenAchievement);
        }

        private void FindAndWireButton(string buttonName, UnityEngine.Events.UnityAction action)
        {
            // Search all transforms in the Canvas for the named button
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindObjectOfType<Canvas>();
            var transforms = (canvas != null ? canvas.transform : transform).GetComponentsInChildren<Transform>(true);

            foreach (var t in transforms)
            {
                if (t.name == buttonName)
                {
                    var btn = t.GetComponent<Button>();
                    if (btn != null)
                    {
                        btn.onClick.RemoveAllListeners();
                        btn.onClick.AddListener(action);
                        Debug.Log($"MainMenu: Auto-wired {buttonName}");
                        return;
                    }
                    // Button might be on parent — check up one level
                    if (t.parent != null)
                    {
                        btn = t.parent.GetComponent<Button>();
                        if (btn != null)
                        {
                            btn.onClick.RemoveAllListeners();
                            btn.onClick.AddListener(action);
                            Debug.Log($"MainMenu: Auto-wired {buttonName} (on parent)");
                            return;
                        }
                    }
                }
            }
            Debug.LogWarning($"MainMenu: Could not find Button '{buttonName}' to auto-wire.");
        }

        public void OnStartGame()
        {
            SceneManager.LoadScene("LevelSelect");
        }

        public void OnOpenSettings()
        {
            if (settingsPanel != null)
                settingsPanel.SetActive(true);
        }

        public void OnCloseSettings()
        {
            if (settingsPanel != null)
                settingsPanel.SetActive(false);
        }

        public void OnQuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void OnOpenCodex()
        {
            SceneManager.LoadScene("VFX_Codex");
        }

        public void OnOpenAchievement()
        {
            if (achievementPanel == null)
            {
                var go = new GameObject("AchievementPanel");
                go.transform.SetParent(transform, false);
                var rt = go.AddComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.sizeDelta = Vector2.zero;
                achievementPanel = go.AddComponent<AchievementPanel>();
                // 先 Build() 再隐藏，避免 Build 时找不到 RectTransform
                achievementPanel.Build();
                achievementPanel.gameObject.SetActive(false);
            }
            achievementPanel.Show();
        }
    }
}
