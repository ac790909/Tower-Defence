using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TowerDefense.UI.Codex;
using TowerDefense.Core;

namespace TowerDefense.UI
{
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private string gameSceneName = "LevelSelect";

        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private CodexDatabase codexDatabase;

        private CodexPanel codexPanel;
        private AchievementPanel achievementPanel;
        private Canvas mainCanvas;

        private void Start()
        {
            // Auto-wire buttons (scene YAML has empty onClick, bind at runtime)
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
            if (codexPanel == null)
            {
                var go = new GameObject("CodexPanel");
                go.transform.SetParent(transform, false);
                var rt = go.AddComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.sizeDelta = Vector2.zero;
                codexPanel = go.AddComponent<CodexPanel>();
                // 通过反射设置 private SerializeField database
                var field = typeof(CodexPanel).GetField("database",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (field != null && codexDatabase != null)
                    field.SetValue(codexPanel, codexDatabase);

                // 缓存主 Canvas 引用（ScreenSpaceOverlay 会遮挡演示竞技场）
                if (mainCanvas == null)
                    mainCanvas = GetComponent<Canvas>() ?? GetComponentInParent<Canvas>() ?? FindObjectOfType<Canvas>();

                // Attack Demo 时隐藏主菜单 Canvas 让演示可见，完成后恢复
                codexPanel.OnBeforeDemo = () => { if (mainCanvas != null) mainCanvas.gameObject.SetActive(false); };
                codexPanel.OnAfterDemo = () => { if (mainCanvas != null) mainCanvas.gameObject.SetActive(true); };
            }
            codexPanel.Show();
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
