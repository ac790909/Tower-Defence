using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using TowerDefense.Level;
using TowerDefense.Enemy;

public static class CreateTestScene
{
    [MenuItem("塔防游戏/生成测试关卡")]
    public static void Create()
    {
        // 1. 创建测试波次（全兵种）
        var wave = ScriptableObject.CreateInstance<WaveConfig>();
        wave.waveName = "Test Wave (All Enemies)";
        wave.waveBonus = 100;

        string[] allEnemyTypes = { "Basic", "Fast", "Heavy", "Flying", "Boss", "Stealth", "Healer", "Armored", "Regen" };
        var groups = new List<EnemyGroup>();
        foreach (var type in allEnemyTypes)
        {
            var cfg = AssetDatabase.LoadAssetAtPath<EnemyConfig>($"Assets/Configs/Enemies/Enemy_{type}.asset");
            if (cfg != null)
            {
                groups.Add(new EnemyGroup
                {
                    count = 2,
                    spawnInterval = 1f,
                    delayBeforeGroup = 0.5f,
                    enemyConfig = cfg
                });
            }
        }
        wave.enemyGroups = groups.ToArray();

        string wavePath = "Assets/Configs/Waves/TestLevel_Wave.asset";
        AssetDatabase.CreateAsset(wave, wavePath);
        Debug.Log("Wave created");

        // 2. 创建测试关卡配置
        var lc = ScriptableObject.CreateInstance<LevelConfig>();
        lc.levelName = "炮塔测试场";
        lc.sceneName = "TestLevel";
        lc.levelIndex = 0;
        lc.description = "All towers, all enemies";
        lc.startGold = 9999;
        lc.baseLives = 99;
        lc.availableTowerTypes = new[] { "Arrow", "Cannon", "Magic", "Sniper", "Ice", "Buff", "Tesla" };
        lc.waves = new[] { wave };
        lc.waveCompletionBonus = 100;
        lc.starsOneLivesRemaining = 1;
        lc.starsTwoLivesRemaining = 10;
        lc.starsThreeLivesRemaining = 18;

        string lcPath = "Assets/Configs/Levels/TestLevel_Config.asset";
        AssetDatabase.CreateAsset(lc, lcPath);
        AssetDatabase.SaveAssets();
        Debug.Log("Level config created");

        // 3. 生成场景
        string scenePath = "Assets/Scenes/TestLevel.unity";
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        scene.name = "TestLevel";

        // 使用 Level_1 的迷宫生成器
        BlockTerrainGenerator.Generate(null, 1);
        var terrainObj = GameObject.Find("Terrain");

        // 配置渲染
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 0.35f;

        Camera.main.transform.position = new Vector3(0, 16, -18);
        Camera.main.transform.rotation = Quaternion.Euler(38, 0, 0);

        var lightGO = GameObject.Find("Directional Light");
        if (lightGO != null)
        {
            lightGO.transform.rotation = Quaternion.Euler(10, -160, 0);
            var l = lightGO.GetComponent<Light>();
            l.intensity = 0.4f;
            l.shadowStrength = 0.4f;
        }

        // 管理器
        var gmGO = new GameObject("GameManager");
        gmGO.AddComponent<TowerDefense.Core.GameManager>();
        gmGO.AddComponent<TowerDefense.Core.PoolManager>();
        var gb = gmGO.AddComponent<TowerDefense.Core.GameBootstrap>();
        gmGO.AddComponent<TowerDefense.Core.AchievementManager>();

        // 设置 GameBootstrap 引用
        var gbSo = new SerializedObject(gb);
        var enemyConfigsArray = gbSo.FindProperty("enemyConfigs");
        enemyConfigsArray.arraySize = 9;
        string[] enemyNames = { "Enemy_Basic", "Enemy_Fast", "Enemy_Heavy", "Enemy_Flying", "Enemy_Boss",
            "Enemy_Stealth", "Enemy_Healer", "Enemy_Armored", "Enemy_Regen" };
        for (int i = 0; i < 9; i++)
            enemyConfigsArray.GetArrayElementAtIndex(i).objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<EnemyConfig>($"Assets/Configs/Enemies/{enemyNames[i]}.asset");
        var projPrefabsArray = gbSo.FindProperty("projectilePrefabs");
        projPrefabsArray.arraySize = 5;
        string[] projNames = { "Projectile_Arrow", "Projectile_Cannon", "Projectile_Magic", "Projectile_Sniper", "Projectile_Ice" };
        for (int i = 0; i < 5; i++)
            projPrefabsArray.GetArrayElementAtIndex(i).objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Prefabs/{projNames[i]}.prefab");
        gbSo.ApplyModifiedProperties();

        new GameObject("EnemyPool").AddComponent<TowerDefense.Enemy.EnemyPool>();
        new GameObject("ProjectilePool").AddComponent<TowerDefense.Projectile.ProjectilePool>();
        new GameObject("EconomyManager").AddComponent<TowerDefense.Economy.EconomyManager>();

        // LevelManager
        var baseObj = GameObject.Find("Base");
        var lmGO = new GameObject("LevelManager");
        var lm = lmGO.AddComponent<LevelManager>();
        var lmSo = new SerializedObject(lm);
        if (baseObj != null)
        {
            lmSo.FindProperty("enemySpawnPoint").objectReferenceValue = baseObj.transform;
            lmSo.FindProperty("basePoint").objectReferenceValue = baseObj.transform;
            lmSo.FindProperty("destinationPoint").objectReferenceValue = baseObj.transform;
        }
        lmSo.FindProperty("buildAreaCenter").vector3Value = Vector3.zero;
        lmSo.FindProperty("buildAreaSize").vector3Value = new Vector3(28, 0, 22);
        lmSo.FindProperty("gridCellSize").floatValue = 2f;
        lmSo.FindProperty("levelConfig").objectReferenceValue = lc;
        var mc = AssetDatabase.LoadAssetAtPath<MazeConfig>("Assets/Configs/Mazes/Level_1_Maze.asset");
        if (mc != null) lmSo.FindProperty("mazeConfig").objectReferenceValue = mc;
        lmSo.ApplyModifiedProperties();

        // TowerPlacer
        var tpGO = new GameObject("TowerPlacer");
        var tp = tpGO.AddComponent<TowerDefense.Tower.TowerPlacer>();
        var tpSo = new SerializedObject(tp);
        tpSo.FindProperty("groundLayer").intValue = 1;
        tpSo.FindProperty("obstacleLayer").intValue = 1;
        var typeNames = tpSo.FindProperty("towerTypeNames");
        typeNames.arraySize = 7;
        string[] types = { "Arrow", "Cannon", "Magic", "Sniper", "Ice", "Buff", "Tesla" };
        string[] paths = {
            "Assets/Art/Prefabs/Tower_Arrow.prefab", "Assets/Art/Prefabs/Tower_Cannon.prefab",
            "Assets/Art/Prefabs/Tower_Magic.prefab", "Assets/Art/Prefabs/Tower_Sniper.prefab",
            "Assets/Art/Prefabs/Tower_Ice.prefab", "Assets/Art/Prefabs/Tower_Buff.prefab",
            "Assets/Art/Prefabs/Tower_Tesla.prefab"
        };
        var prefabs = tpSo.FindProperty("towerPrefabs");
        prefabs.arraySize = 7;
        for (int i = 0; i < 7; i++)
        {
            typeNames.GetArrayElementAtIndex(i).stringValue = types[i];
            prefabs.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
        }
        tpSo.ApplyModifiedProperties();

        var audioGO = GameObject.Find("AudioManager");
        if (audioGO == null) { audioGO = new GameObject("AudioManager"); audioGO.AddComponent<TowerDefense.Audio.AudioManager>(); }

        EditorSceneManager.SaveScene(scene, scenePath);
        Debug.Log($"TestLevel created at {scenePath}");
    }
}
