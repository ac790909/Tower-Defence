using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

namespace TowerDefense.Editor
{
    public static class MainMenuButtonFixer
    {
        [MenuItem("Tower Defense/Fix MainMenu Buttons")]
        public static void FixButtons()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError("Failed to open MainMenu scene.");
                return;
            }

            var allObjs = GameObject.FindObjectsOfType<MonoBehaviour>(true);
            UI.MainMenu mainMenu = null;
            foreach (var o in allObjs)
            {
                if (o is UI.MainMenu mm) { mainMenu = mm; break; }
            }
            if (mainMenu == null) { Debug.LogError("MainMenu not found!"); return; }

            var t = typeof(UI.MainMenu);
            var roots = scene.GetRootGameObjects();

            Wire(roots, "StartBtn",    mainMenu, t.GetMethod("OnStartGame",    BindingFlags.Public | BindingFlags.Instance));
            Wire(roots, "QuitBtn",     mainMenu, t.GetMethod("OnQuitGame",     BindingFlags.Public | BindingFlags.Instance));
            Wire(roots, "SettingsBtn", mainMenu, t.GetMethod("OnOpenSettings", BindingFlags.Public | BindingFlags.Instance));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("MainMenu buttons wired. You can delete MainMenuButtonFixer.cs now.");
        }

        private static void Wire(GameObject[] roots, string name, UI.MainMenu target, MethodInfo method)
        {
            foreach (var root in roots)
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name != name) continue;
                    var btn = t.GetComponent<Button>();
                    if (btn != null && method != null)
                    {
                        btn.onClick.RemoveAllListeners();
                        var action = (UnityAction)System.Delegate.CreateDelegate(typeof(UnityAction), target, method);
                        btn.onClick.AddListener(action);
                        Debug.Log($"Wired {name} → {method.Name}");
                        return;
                    }
                }
            }
            Debug.LogWarning($"Button '{name}' not found or missing Button component.");
        }
    }
}
