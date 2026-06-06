using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TowerDefense.UI
{
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private string gameSceneName = "LevelSelect";

        [SerializeField] private GameObject settingsPanel;

        private void Start()
        {
            // Auto-wire buttons (scene YAML has empty onClick, bind at runtime)
            FindAndWireButton("StartBtn", OnStartGame);
            FindAndWireButton("SettingsBtn", OnOpenSettings);
            FindAndWireButton("QuitBtn", OnQuitGame);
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
    }
}
