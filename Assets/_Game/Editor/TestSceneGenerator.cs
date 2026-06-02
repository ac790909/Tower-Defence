using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.IO;
using TowerDefense.Camera;
using TowerDefense.Test;

public static class TestSceneGenerator
{
    [MenuItem("Tower Defense/Create Test Scenes/Create ALL Test Scenes")]
    public static void CreateAll()
    {
        CreateTestScene("Test_Core", "TestCore", typeof(TestCore));
        CreateTestScene("Test_Economy", "TestEconomy", typeof(TestEconomy));
        CreateTestScene("Test_Enemy", "TestEnemy", typeof(TestEnemy));
        CreateTestScene("Test_Tower", "TestTower", typeof(TestTower));
        CreateTestScene("Test_Projectile", "TestProjectile", typeof(TestProjectile));
        CreateTestScene("Test_Level", "TestLevel", typeof(TestLevel));
        CreateTestScene("Test_Camera", "TestCamera", typeof(TestCamera), true);
        CreateTestScene("Test_Audio", "TestAudio", typeof(TestAudio));
        CreateTestScene("Test_UI", "TestUI", typeof(TestUI));
        CreateTestScene("Test_Tutorial", "TestTutorial", typeof(TestTutorial));
        AddToBuild();
        Debug.Log("=== All 10 test scenes created at Assets/Scenes/Tests/ ===");
    }

    [MenuItem("Tower Defense/Create Test Scenes/Create Core Test Scene")]
    public static void CreateCore() { CreateTestScene("Test_Core", "TestCore", typeof(TestCore)); }
    [MenuItem("Tower Defense/Create Test Scenes/Create Economy Test Scene")]
    public static void CreateEconomy() { CreateTestScene("Test_Economy", "TestEconomy", typeof(TestEconomy)); }
    [MenuItem("Tower Defense/Create Test Scenes/Create Enemy Test Scene")]
    public static void CreateEnemy() { CreateTestScene("Test_Enemy", "TestEnemy", typeof(TestEnemy)); }
    [MenuItem("Tower Defense/Create Test Scenes/Create Tower Test Scene")]
    public static void CreateTower() { CreateTestScene("Test_Tower", "TestTower", typeof(TestTower)); }
    [MenuItem("Tower Defense/Create Test Scenes/Create Projectile Test Scene")]
    public static void CreateProjectile() { CreateTestScene("Test_Projectile", "TestProjectile", typeof(TestProjectile)); }
    [MenuItem("Tower Defense/Create Test Scenes/Create Level Test Scene")]
    public static void CreateLevel() { CreateTestScene("Test_Level", "TestLevel", typeof(TestLevel)); }
    [MenuItem("Tower Defense/Create Test Scenes/Create Camera Test Scene")]
    public static void CreateCamera() { CreateTestScene("Test_Camera", "TestCamera", typeof(TestCamera), true); }
    [MenuItem("Tower Defense/Create Test Scenes/Create Audio Test Scene")]
    public static void CreateAudio() { CreateTestScene("Test_Audio", "TestAudio", typeof(TestAudio)); }
    [MenuItem("Tower Defense/Create Test Scenes/Create UI Test Scene")]
    public static void CreateUI() { CreateTestScene("Test_UI", "TestUI", typeof(TestUI)); }
    [MenuItem("Tower Defense/Create Test Scenes/Create Tutorial Test Scene")]
    public static void CreateTutorial() { CreateTestScene("Test_Tutorial", "TestTutorial", typeof(TestTutorial)); }

    private static void CreateTestScene(string sceneName, string gameObjName, System.Type componentType, bool addCamera = false)
    {
        EnsureFolder("Assets/Scenes/Tests");
        string path = $"Assets/Scenes/Tests/{sceneName}.unity";
        if (File.Exists(path))
        {
            Debug.Log($"Scene {sceneName} already exists at {path}, skipping.");
            return;
        }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        scene.name = sceneName;

        // Create the test GameObject
        var testGO = new GameObject(gameObjName);
        testGO.AddComponent(componentType);

        // For Camera test, ensure CameraController on the main camera
        if (addCamera)
        {
            var camGO = GameObject.FindWithTag("MainCamera");
            if (camGO == null) camGO = Camera.main?.gameObject;
            if (camGO == null)
            {
                camGO = new GameObject("MainCamera");
                camGO.tag = "MainCamera";
                camGO.AddComponent<Camera>();
                camGO.AddComponent<AudioListener>();
            }
            camGO.AddComponent<CameraController>();
        }

        // Ensure EventSystem exists for UI tests (F9, F10)
        if (componentType == typeof(TestUI) || componentType == typeof(TestTutorial))
        {
            var es = Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>();
            if (es == null)
            {
                var esGO = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem));
                esGO.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }
        }

        EditorSceneManager.SaveScene(scene, path);
        Debug.Log($"Created test scene: {path}");
    }

    private static void AddToBuild()
    {
        var dir = new DirectoryInfo("Assets/Scenes/Tests");
        if (!dir.Exists) return;
        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (var f in dir.GetFiles("*.unity"))
        {
            string p = f.FullName.Replace("\\", "/").Replace(Application.dataPath, "Assets");
            if (!list.Exists(s => s.path == p))
                list.Add(new EditorBuildSettingsScene(p, false)); // not in main build, but accessible
        }
        EditorBuildSettings.scenes = list.ToArray();
    }

    private static void EnsureFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            var parent = Path.GetDirectoryName(path).Replace("\\", "/");
            var name = Path.GetFileName(path);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
