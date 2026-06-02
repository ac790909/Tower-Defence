using UnityEngine;
using UnityEditor;

public class TowerDefenseSetupWizard : EditorWindow
{
    private int tab = 0;
    private string[] tabs = { "Quick Setup", "Configs", "Scenes", "Prefabs", "Help" };

    [MenuItem("Tower Defense/Setup Wizard %#T")]
    public static void ShowWindow() { GetWindow<TowerDefenseSetupWizard>("TD Setup"); }

    private void OnGUI()
    {
        var ts = new GUIStyle(EditorStyles.boldLabel) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
        GUILayout.Space(10); GUILayout.Label("Tower Defense - Project Setup", ts); GUILayout.Space(10);
        tab = GUILayout.Toolbar(tab, tabs); GUILayout.Space(10);

        switch (tab)
        {
            case 0: QuickSetup(); break;
            case 1: DrawB("Config Generator", new (string, System.Action)[] {
                ("Create CostConfig",   () => ConfigGen.CreateCostConfig()),
                ("Create TowerConfigs",  () => ConfigGen.CreateTowerConfigs()),
                ("Create LevelConfigs",  () => ConfigGen.CreateLevelConfigs()),
                ("Create WaveConfigs",   () => ConfigGen.CreateWaveConfigs()),
                ("Link Waves to Levels", () => ConfigGen.LinkWavesToLevels()),
                ("Create ALL Configs",   () => ConfigGen.CreateAll()),
            }); break;
            case 2: DrawB("Scene Generator", new (string, System.Action)[] {
                ("MainMenu Scene",    () => SceneGen.CreateMainMenu()),
                ("LevelSelect Scene", () => SceneGen.CreateLevelSelect()),
                ("Level_1 Scene",     () => SceneGen.CreateLevel(1)),
                ("Create All 5 Levels", () => { for (int i = 1; i <= 5; i++) SceneGen.CreateLevel(i); }),
                ("Add to Build Settings", () => SceneGen.AddToBuild()),
            }); break;
            case 3: DrawB("Prefab Generator", new (string, System.Action)[] {
                ("Materials",      () => PrefabGen.CreateMaterials()),
                ("Tower Prefabs",  () => PrefabGen.CreateTowerPrefabs()),
                ("Enemy Prefabs",  () => PrefabGen.CreateEnemyPrefabs()),
                ("Projectile Prefabs", () => PrefabGen.CreateProjectilePrefabs()),
                ("Link TowerConfigs",  () => PrefabGen.LinkTowerConfigs()),
                ("Validate All",       () => PrefabGen.ValidateAll()),
                ("CREATE ALL PREFABS", () => { PrefabGen.All(); PrefabGen.LinkTowerConfigs(); }),
            }); break;
            case 4: HelpTab(); break;
        }
    }

    private void QuickSetup()
    {
        GUILayout.Label("One-Click Setup", EditorStyles.boldLabel); GUILayout.Space(5);
        if (GUILayout.Button("1. Create All Prefabs (linked)", GUILayout.Height(28))) { PrefabGen.All(); PrefabGen.LinkTowerConfigs(); }
        if (GUILayout.Button("2. Create All Config Assets", GUILayout.Height(28))) { ConfigGen.CreateAll(); ConfigGen.LinkEnemyPrefabs(); }
        if (GUILayout.Button("3. Create All Scenes + HUD", GUILayout.Height(28))) SceneGen.CreateAll();
        GUILayout.Space(8);
        EditorGUI.DrawRect(EditorGUILayout.GetControlRect(false, 2), Color.gray); GUILayout.Space(5);
        GUI.color = Color.green;
        if (GUILayout.Button("⚡ FULL AUTO SETUP (Steps 1+2+3)", GUILayout.Height(45)))
        {
            PrefabGen.All(); PrefabGen.LinkTowerConfigs();
            ConfigGen.CreateAll(); ConfigGen.LinkEnemyPrefabs();
            SceneGen.CreateAll();
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("=== Full Setup Complete! ===");
            EditorUtility.DisplayDialog("Done", "Everything created!\nOpen Assets/Scenes/MainMenu to test.", "OK");
        }
        GUI.color = Color.white;
        GUILayout.Space(10);
        if (GUILayout.Button("Validate All Prefabs", GUILayout.Height(22))) PrefabGen.ValidateAll();
    }

    private void DrawB(string title, (string label, System.Action action)[] items)
    {
        GUILayout.Label(title, EditorStyles.boldLabel); GUILayout.Space(5);
        foreach (var (label, action) in items)
            if (GUILayout.Button(label, GUILayout.Height(25))) action();
    }

    private void HelpTab()
    {
        EditorGUILayout.HelpBox(
            "1. Click FULL AUTO SETUP\n2. Open Assets/Scenes/MainMenu\n3. Press Play ▶\n\n" +
            "Or open Level_1 to test gameplay directly.\n\n" +
            "After testing, import Kenney 3D models:\n" +
            "kenney.nl/assets/tower-defense-kit\n" +
            "Replace prefabs in Assets/Art/Prefabs/", MessageType.Info);
    }
}
