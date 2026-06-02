using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.IO;
using System.Collections.Generic;
using TowerDefense.Core;
using TowerDefense.Level;
using TowerDefense.UI;
using TowerDefense.Tower;
using TowerDefense.Camera;
using TowerDefense.Economy;
using TowerDefense.Audio;
using TowerDefense.Enemy;
using TowerDefense.Projectile;
using UnityEngine.UI;
using TMPro;
using Object = UnityEngine.Object;

public static class SceneGen
{
    public static void CreateAll()
    {
        CreateMainMenu(); CreateLevelSelect();
        for (int i = 1; i <= 5; i++) CreateLevel(i);
        AddToBuild(); Debug.Log("All scenes created.");
    }

    public static void CreateMainMenu()
    {
        EnsureFolder("Assets/Scenes");
        string path = "Assets/Scenes/MainMenu.unity";
        if (File.Exists(path)) return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        scene.name = "MainMenu";
        var canvas = CreateCanvas("MainMenuCanvas");
        canvas.sortingOrder = 10;
        CreatePanel(canvas.transform, "BG", Color.black);

        var title = CreateText(canvas.transform, "Title", "TOWER DEFENSE", 52, FontStyles.Bold, Color.white);
        title.rectTransform.anchoredPosition = new Vector2(0, 120);
        var sub = CreateText(canvas.transform, "Subtitle", "A 3D Tower Defense Game", 22, FontStyles.Normal, new Color(0.7f, 0.7f, 0.7f));
        sub.rectTransform.anchoredPosition = new Vector2(0, 70);

        CreateButton(canvas.transform, "StartBtn", "START GAME", new Vector2(0, -20), () => SceneManager.LoadScene("LevelSelect"));
        CreateButton(canvas.transform, "SettingsBtn", "SETTINGS", new Vector2(0, -90), null);
        CreateButton(canvas.transform, "QuitBtn", "QUIT", new Vector2(0, -160), () =>
        {
#if UNITY_EDITOR
            EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        });
        // Ensure EventSystem for button input
        if (Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem));
            es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }
        canvas.gameObject.AddComponent<MainMenu>();
        EditorSceneManager.SaveScene(scene, path);
        Debug.Log("MainMenu scene created.");
    }

    public static void CreateLevelSelect()
    {
        EnsureFolder("Assets/Scenes");
        string path = "Assets/Scenes/LevelSelect.unity";
        if (File.Exists(path)) return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        scene.name = "LevelSelect";
        var canvas = CreateCanvas("LevelSelectCanvas");
        CreatePanel(canvas.transform, "BG", new Color(0.1f, 0.1f, 0.15f));
        var title = CreateText(canvas.transform, "Title", "SELECT LEVEL", 42, FontStyles.Bold, Color.white);
        title.rectTransform.anchoredPosition = new Vector2(0, 250);

        // Level button grid container
        var gridObj = new GameObject("LevelGrid");
        gridObj.transform.SetParent(canvas.transform, false);
        var grid = gridObj.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(160, 180); grid.spacing = new Vector2(20, 20);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 3;
        var gr = gridObj.GetComponent<RectTransform>();
        gr.anchorMin = gr.anchorMax = new Vector2(0.5f, 0.5f);
        gr.sizeDelta = new Vector2(560, 420); gr.anchoredPosition = Vector2.zero;

        // Create button template (inactive) for LevelSelectUI to instantiate
        var btnTemplate = new GameObject("LevelBtnTemplate");
        btnTemplate.transform.SetParent(canvas.transform, false);
        btnTemplate.SetActive(false);
        btnTemplate.AddComponent<Button>();
        btnTemplate.AddComponent<Image>().color = new Color(0.2f, 0.3f, 0.5f);
        var btnLabel = new GameObject("Label"); btnLabel.transform.SetParent(btnTemplate.transform, false);
        var btnLabelTMP = btnLabel.AddComponent<TextMeshProUGUI>();
        btnLabelTMP.text = "Level"; btnLabelTMP.fontSize = 20; btnLabelTMP.alignment = TextAlignmentOptions.Center; btnLabelTMP.color = Color.white;
        var btnLabelRect = btnLabel.GetComponent<RectTransform>();
        btnLabelRect.anchorMin = Vector2.zero; btnLabelRect.anchorMax = Vector2.one; btnLabelRect.sizeDelta = Vector2.zero; btnLabelRect.anchoredPosition = new Vector2(0, 20);
        var starsText = new GameObject("StarsText"); starsText.transform.SetParent(btnTemplate.transform, false);
        var starsTMP = starsText.AddComponent<TextMeshProUGUI>();
        starsTMP.text = ""; starsTMP.fontSize = 16; starsTMP.alignment = TextAlignmentOptions.Center; starsTMP.color = Color.yellow;
        var starsRect = starsText.GetComponent<RectTransform>();
        starsRect.anchorMin = Vector2.zero; starsRect.anchorMax = Vector2.one; starsRect.sizeDelta = Vector2.zero; starsRect.anchoredPosition = new Vector2(0, -30);

        var backBtn = CreateButton(canvas.transform, "BackBtn", "BACK", new Vector2(-400, -300), () => SceneManager.LoadScene("MainMenu"));

        // Info panel (initially inactive) — required by LevelSelectUI
        var infoPanel = new GameObject("InfoPanel");
        infoPanel.transform.SetParent(canvas.transform, false);
        infoPanel.SetActive(false);
        var infoImg = infoPanel.AddComponent<Image>();
        infoImg.color = new Color(0.15f, 0.15f, 0.2f, 0.9f);
        var infoRect = infoPanel.GetComponent<RectTransform>();
        infoRect.anchorMin = infoRect.anchorMax = new Vector2(0.5f, 0.5f);
        infoRect.sizeDelta = new Vector2(400, 250); infoRect.anchoredPosition = new Vector2(0, -80);

        // Info panel: level name
        var infoName = new GameObject("LevelNameText"); infoName.transform.SetParent(infoPanel.transform, false);
        var infoNameTMP = infoName.AddComponent<TextMeshProUGUI>();
        infoNameTMP.text = ""; infoNameTMP.fontSize = 24; infoNameTMP.alignment = TextAlignmentOptions.Center; infoNameTMP.color = Color.white;
        var infoNameRect = infoName.GetComponent<RectTransform>();
        infoNameRect.anchorMin = infoNameRect.anchorMax = new Vector2(0.5f, 1f);
        infoNameRect.sizeDelta = new Vector2(360, 40); infoNameRect.anchoredPosition = new Vector2(0, -30);

        // Info panel: description
        var infoDesc = new GameObject("LevelDescriptionText"); infoDesc.transform.SetParent(infoPanel.transform, false);
        var infoDescTMP = infoDesc.AddComponent<TextMeshProUGUI>();
        infoDescTMP.text = ""; infoDescTMP.fontSize = 16; infoDescTMP.alignment = TextAlignmentOptions.Center; infoDescTMP.color = new Color(0.8f, 0.8f, 0.8f);
        var infoDescRect = infoDesc.GetComponent<RectTransform>();
        infoDescRect.anchorMin = infoDescRect.anchorMax = new Vector2(0.5f, 1f);
        infoDescRect.sizeDelta = new Vector2(360, 60); infoDescRect.anchoredPosition = new Vector2(0, -80);

        // Info panel: play button
        var playBtnGO = new GameObject("PlayBtn"); playBtnGO.transform.SetParent(infoPanel.transform, false);
        playBtnGO.AddComponent<Button>(); var playImg = playBtnGO.AddComponent<Image>(); playImg.color = new Color(0.2f, 0.6f, 0.2f);
        var playBtnRect = playBtnGO.GetComponent<RectTransform>();
        playBtnRect.anchorMin = playBtnRect.anchorMax = new Vector2(0.5f, 0.5f);
        playBtnRect.sizeDelta = new Vector2(160, 50); playBtnRect.anchoredPosition = new Vector2(0, -40);
        var playLabel = new GameObject("Label"); playLabel.transform.SetParent(playBtnGO.transform, false);
        var playLabelTMP = playLabel.AddComponent<TextMeshProUGUI>();
        playLabelTMP.text = "PLAY"; playLabelTMP.fontSize = 22; playLabelTMP.alignment = TextAlignmentOptions.Center; playLabelTMP.color = Color.white;
        var playLabelRect = playLabel.GetComponent<RectTransform>();
        playLabelRect.anchorMin = Vector2.zero; playLabelRect.anchorMax = Vector2.one; playLabelRect.sizeDelta = Vector2.zero;
        var playBtn = playBtnGO.GetComponent<Button>();

        // LevelSelectUI component — assign all fields via SerializedObject
        var lvlSelect = canvas.gameObject.AddComponent<LevelSelectUI>();
        var lsSo = new SerializedObject(lvlSelect);

        // levels array
        var levelsArray = lsSo.FindProperty("levels");
        levelsArray.arraySize = 5;
        var levelNames = new[] { "Grassland", "Desert", "Forest", "Snow Mountain", "Volcano" };
        var descriptions = new[] { "Learn the basics", "S-shaped path", "Split path", "Winding + Boss", "Final challenge" };
        for (int i = 0; i < 5; i++)
        {
            var elem = levelsArray.GetArrayElementAtIndex(i);
            elem.FindPropertyRelative("levelName").stringValue = levelNames[i];
            elem.FindPropertyRelative("sceneName").stringValue = $"Level_{i + 1}";
            elem.FindPropertyRelative("description").stringValue = descriptions[i];
        }

        // UI references
        lsSo.FindProperty("levelButtonContainer").objectReferenceValue = gridObj.transform;
        lsSo.FindProperty("levelButtonPrefab").objectReferenceValue = btnTemplate;
        lsSo.FindProperty("infoPanel").objectReferenceValue = infoPanel;
        lsSo.FindProperty("levelNameText").objectReferenceValue = infoNameTMP;
        lsSo.FindProperty("levelDescriptionText").objectReferenceValue = infoDescTMP;
        lsSo.FindProperty("playButton").objectReferenceValue = playBtn;
        lsSo.FindProperty("backButton").objectReferenceValue = backBtn.GetComponent<Button>();

        lsSo.ApplyModifiedProperties();

        // Ensure EventSystem for button input
        if (Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem));
            es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        EditorSceneManager.SaveScene(scene, path);
    }

    public static void CreateLevel(int lvl)
    {
        EnsureFolder("Assets/Scenes");
        string path = $"Assets/Scenes/Level_{lvl}.unity";
        if (File.Exists(path)) return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        scene.name = $"Level_{lvl}";

        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground"; ground.transform.localScale = Vector3.one * 5; ground.transform.position = new Vector3(0, -0.1f, 0);

        // Per-level ground color
        var groundColor = lvl switch
        {
            1 => new Color(0.3f, 0.7f, 0.2f),
            2 => new Color(0.76f, 0.7f, 0.5f),
            3 => new Color(0.2f, 0.5f, 0.15f),
            4 => new Color(0.9f, 0.9f, 0.95f),
            5 => new Color(0.35f, 0.15f, 0.1f),
            _ => new Color(0.3f, 0.7f, 0.2f)
        };
        var gmat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Ground_Mat.mat");
        if (gmat != null)
        {
            var instMat = new Material(gmat);
            instMat.color = groundColor;
            ground.GetComponent<Renderer>().material = instMat;
        }
        else
        {
            var fallbackMat = new Material(Shader.Find("Standard"));
            fallbackMat.color = groundColor;
            ground.GetComponent<Renderer>().material = fallbackMat;
        }

        var baseObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        baseObj.name = "Base"; baseObj.transform.position = new Vector3(18, 0.5f, 0); baseObj.transform.localScale = new Vector3(3, 1, 3); baseObj.tag = "Base";
        var bmat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Base_Mat.mat");
        if (bmat != null) baseObj.GetComponent<Renderer>().material = bmat;

        var spawnPoint = new GameObject("SpawnPoint"); spawnPoint.transform.position = new Vector3(-18, 0, 0); spawnPoint.tag = "SpawnPoint";
        var wpParent = new GameObject("Waypoints");
        var wpPos = Waypoints(lvl);
        for (int i = 0; i < wpPos.Length; i++)
        {
            var wp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            wp.name = $"Waypoint_{i}"; wp.transform.position = wpPos[i]; wp.transform.localScale = Vector3.one * 0.5f;
            wp.transform.parent = wpParent.transform; wp.tag = "Waypoint";
            if (wp.TryGetComponent<SphereCollider>(out var sc)) Object.DestroyImmediate(sc);
        }

        var camGO = Camera.main?.gameObject;
        if (camGO == null) { camGO = new GameObject("MainCamera"); camGO.AddComponent<Camera>(); camGO.AddComponent<AudioListener>(); }
        camGO.tag = "MainCamera"; camGO.transform.position = new Vector3(0, 22, -18); camGO.transform.rotation = Quaternion.Euler(50, 0, 0);
        camGO.AddComponent<CameraController>();

        var lightGO = GameObject.Find("Directional Light");
        if (lightGO == null) { lightGO = new GameObject("Directional Light"); lightGO.AddComponent<Light>().type = LightType.Directional; }
        lightGO.transform.rotation = Quaternion.Euler(50, -30, 0);

        var gmGO = new GameObject("GameManager");
        gmGO.AddComponent<GameManager>(); gmGO.AddComponent<PoolManager>();
        gmGO.AddComponent<GameBootstrap>();

        // Enemy + Projectile pools
        var enemyPoolGO = new GameObject("EnemyPool");
        enemyPoolGO.AddComponent<TowerDefense.Enemy.EnemyPool>();
        var projPoolGO = new GameObject("ProjectilePool");
        projPoolGO.AddComponent<TowerDefense.Projectile.ProjectilePool>();

        // Populate GameBootstrap prefab arrays for pool registration
        var gbSo = new SerializedObject(gmGO.GetComponent<GameBootstrap>());
        var enemyPrefabsArray = gbSo.FindProperty("enemyPrefabs");
        enemyPrefabsArray.arraySize = 5;
        string[] enemyNames = { "Enemy_Basic", "Enemy_Fast", "Enemy_Heavy", "Enemy_Flying", "Enemy_Boss" };
        for (int ei = 0; ei < 5; ei++)
            enemyPrefabsArray.GetArrayElementAtIndex(ei).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Prefabs/{enemyNames[ei]}.prefab");
        var projPrefabsArray = gbSo.FindProperty("projectilePrefabs");
        projPrefabsArray.arraySize = 4;
        string[] projNames = { "Projectile_Arrow", "Projectile_Cannon", "Projectile_Magic", "Projectile_Sniper" };
        for (int pi = 0; pi < 4; pi++)
            projPrefabsArray.GetArrayElementAtIndex(pi).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Prefabs/{projNames[pi]}.prefab");
        gbSo.ApplyModifiedProperties();

        var ecoGO = new GameObject("EconomyManager");
        var eco = ecoGO.AddComponent<EconomyManager>();

        var lmGO = new GameObject("LevelManager");
        var lm = lmGO.AddComponent<LevelManager>();
        var so = new SerializedObject(lm);
        so.FindProperty("enemySpawnPoint").objectReferenceValue = spawnPoint.transform;
        so.FindProperty("basePoint").objectReferenceValue = baseObj.transform;
        var wpArray = so.FindProperty("waypoints"); wpArray.arraySize = wpPos.Length;
        for (int i = 0; i < wpPos.Length; i++) wpArray.GetArrayElementAtIndex(i).objectReferenceValue = GameObject.Find($"Waypoint_{i}")?.transform;
        so.FindProperty("buildAreaCenter").vector3Value = Vector3.zero;
        so.FindProperty("buildAreaSize").vector3Value = new Vector3(28, 0, 22);
        so.FindProperty("gridCellSize").floatValue = 2f;
        var lc = AssetDatabase.LoadAssetAtPath<LevelConfig>($"Assets/Configs/Level_{lvl}_Config.asset");
        if (lc != null) so.FindProperty("levelConfig").objectReferenceValue = lc;
        so.ApplyModifiedProperties();

        // TowerPlacer
        var tpGO = new GameObject("TowerPlacer");
        var tp = tpGO.AddComponent<TowerPlacer>();
        var tpSo = new SerializedObject(tp);
        tpSo.FindProperty("groundLayer").intValue = 1;
        tpSo.FindProperty("obstacleLayer").intValue = 0;

        var typeNames = tpSo.FindProperty("towerTypeNames");
        typeNames.arraySize = 4;
        typeNames.GetArrayElementAtIndex(0).stringValue = "Arrow";
        typeNames.GetArrayElementAtIndex(1).stringValue = "Cannon";
        typeNames.GetArrayElementAtIndex(2).stringValue = "Magic";
        typeNames.GetArrayElementAtIndex(3).stringValue = "Sniper";

        var prefabs = tpSo.FindProperty("towerPrefabs");
        prefabs.arraySize = 4;
        prefabs.GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/Tower_Arrow.prefab");
        prefabs.GetArrayElementAtIndex(1).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/Tower_Cannon.prefab");
        prefabs.GetArrayElementAtIndex(2).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/Tower_Magic.prefab");
        prefabs.GetArrayElementAtIndex(3).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/Tower_Sniper.prefab");

        var validMat = new Material(Shader.Find("UI/Default"));
        validMat.color = new Color(0, 1, 0, 0.5f);
        tpSo.FindProperty("validPlacementMaterial").objectReferenceValue = validMat;

        var invalidMat = new Material(Shader.Find("UI/Default"));
        invalidMat.color = new Color(1, 0, 0, 0.5f);
        tpSo.FindProperty("invalidPlacementMaterial").objectReferenceValue = invalidMat;

        tpSo.ApplyModifiedProperties();

        // Full HUD Canvas
        BuildHUD(lmGO.transform, lvl);

        // SettingsPanel
        var settingsGO = new GameObject("SettingsPanel");
        var settingsPanel = settingsGO.AddComponent<SettingsPanel>();
        var spSo = new SerializedObject(settingsPanel);
        spSo.FindProperty("panelRoot").objectReferenceValue = settingsGO;
        spSo.ApplyModifiedProperties();
        settingsGO.SetActive(false);

        // AudioManager
        var audioGO = GameObject.Find("AudioManager");
        if (audioGO == null)
        {
            audioGO = new GameObject("AudioManager");
            audioGO.AddComponent<AudioManager>();
        }

        EditorSceneManager.SaveScene(scene, path);
        Debug.Log($"Level_{lvl} scene created with full HUD.");
    }

    private static void BuildHUD(Transform parent, int lvl)
    {
        var canvas = CreateCanvas("GameHUD");

        var goldTMP = HUDText(canvas.transform, "GoldText", "Gold: 0", new Vector2(-600, 310)); goldTMP.gameObject.AddComponent<HUD_Gold>();
        var livesTMP = HUDText(canvas.transform, "LivesText", "Lives: 20", new Vector2(-400, 310)); livesTMP.gameObject.AddComponent<HUD_Lives>();
        var waveTMP = HUDText(canvas.transform, "WaveText", "Wave 0/0", new Vector2(500, 310)); waveTMP.gameObject.AddComponent<HUD_WaveInfo>();

        // Speed button
        var spdObj = new GameObject("SpeedBtn"); spdObj.transform.SetParent(canvas.transform, false);
        spdObj.AddComponent<Button>(); var spdImg = spdObj.AddComponent<Image>(); spdImg.color = new Color(0.2f, 0.2f, 0.3f);
        var spdRect = spdObj.GetComponent<RectTransform>();
        spdRect.anchorMin = new Vector2(1, 1); spdRect.anchorMax = new Vector2(1, 1);
        spdRect.sizeDelta = new Vector2(80, 40); spdRect.anchoredPosition = new Vector2(-60, -30);
        var spdLabel = ChildText(spdObj.transform, "Label", "1x", 20, FontStyles.Bold, Color.white);
        spdObj.AddComponent<HUD_SpeedControl>();

        // Start wave button
        var swObj = new GameObject("StartWaveBtn"); swObj.transform.SetParent(canvas.transform, false);
        swObj.AddComponent<Button>(); var swImg = swObj.AddComponent<Image>(); swImg.color = new Color(0.2f, 0.5f, 0.2f);
        var swRect = swObj.GetComponent<RectTransform>();
        swRect.anchorMin = new Vector2(0.5f, 1); swRect.anchorMax = new Vector2(0.5f, 1);
        swRect.sizeDelta = new Vector2(180, 50); swRect.anchoredPosition = new Vector2(0, -40);
        var swLabel = ChildText(swObj.transform, "Label", "START WAVE", 24, FontStyles.Bold, Color.white);
        swObj.GetComponent<Button>().onClick.AddListener(() => LevelManager.Instance?.StartNextWave());

        // Build button (bottom-center)
        var buildObj = new GameObject("BuildBtn"); buildObj.transform.SetParent(canvas.transform, false);
        buildObj.AddComponent<Button>(); var buildImg = buildObj.AddComponent<Image>(); buildImg.color = new Color(0.2f, 0.4f, 0.8f);
        var buildRect = buildObj.GetComponent<RectTransform>();
        buildRect.anchorMin = new Vector2(0.5f, 0); buildRect.anchorMax = new Vector2(0.5f, 0);
        buildRect.sizeDelta = new Vector2(160, 50); buildRect.anchoredPosition = new Vector2(0, 30);
        var buildLabel = ChildText(buildObj.transform, "Label", "BUILD (B)", 20, FontStyles.Bold, Color.white);
        buildObj.GetComponent<Button>().onClick.AddListener(() =>
        {
            var panel = Object.FindObjectOfType<BuildMenuPanel>(true);
            if (panel != null) panel.Show();
        });

        // Pause button (top-right, "II" icon)
        var pauseObj = new GameObject("PauseBtn"); pauseObj.transform.SetParent(canvas.transform, false);
        pauseObj.AddComponent<Button>(); var pauseImg = pauseObj.AddComponent<Image>(); pauseImg.color = new Color(0.3f, 0.3f, 0.35f);
        var pauseRect = pauseObj.GetComponent<RectTransform>();
        pauseRect.anchorMin = new Vector2(1, 1); pauseRect.anchorMax = new Vector2(1, 1);
        pauseRect.sizeDelta = new Vector2(50, 40); pauseRect.anchoredPosition = new Vector2(-150, -30);
        var pauseLabel = ChildText(pauseObj.transform, "Label", "II", 20, FontStyles.Bold, Color.white);

        // Pause menu panel
        var pausePanel = CreatePauseMenuPanel(canvas.transform);
        pauseObj.GetComponent<Button>().onClick.AddListener(() =>
        {
            if (GameManager.Instance != null)
                GameManager.Instance.PauseGame();
            pausePanel.SetActive(true);
        });

        // Build menu panel
        CreateBuildMenuPanel(canvas.transform);
    }

    private static GameObject CreatePauseMenuPanel(Transform parent)
    {
        var root = new GameObject("PauseMenuPanel");
        root.transform.SetParent(parent, false);
        root.SetActive(false);

        // Semi-transparent overlay
        CreatePanel(root.transform, "Overlay", new Color(0, 0, 0, 0.7f));

        // Title
        var title = CreateText(root.transform, "Title", "PAUSED", 48, FontStyles.Bold, Color.white);
        title.rectTransform.anchoredPosition = new Vector2(0, 150);

        // Resume button
        CreateButton(root.transform, "ResumeBtn", "RESUME", new Vector2(0, 50), () =>
        {
            if (GameManager.Instance != null) GameManager.Instance.ResumeGame();
            root.SetActive(false);
        });

        // Restart button
        CreateButton(root.transform, "RestartBtn", "RESTART", new Vector2(0, -20), () =>
        {
            Time.timeScale = 1;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        });

        // Main Menu button
        CreateButton(root.transform, "MainMenuBtn", "MAIN MENU", new Vector2(0, -90), () =>
        {
            Time.timeScale = 1;
            SceneManager.LoadScene("MainMenu");
        });

        // Settings button
        CreateButton(root.transform, "SettingsBtn", "SETTINGS", new Vector2(0, -160), () =>
        {
            var sp = Object.FindObjectOfType<SettingsPanel>(true);
            if (sp != null) sp.Open();
        });

        return root;
    }

    private static void CreateBuildMenuPanel(Transform parent)
    {
        // Root (stays active so Startup runs at scene load)
        var root = new GameObject("BuildMenuPanel");
        root.transform.SetParent(parent, false);

        // Panel root (the visual content, initially hidden)
        var panelRoot = new GameObject("PanelRoot");
        panelRoot.transform.SetParent(root.transform, false);
        panelRoot.SetActive(false);

        // Semi-transparent overlay
        CreatePanel(panelRoot.transform, "Overlay", new Color(0, 0, 0, 0.6f));

        // Tower button container (GridLayoutGroup, 2 columns)
        var gridObj = new GameObject("TowerButtonContainer");
        gridObj.transform.SetParent(panelRoot.transform, false);
        var grid = gridObj.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(160, 50); grid.spacing = new Vector2(10, 10);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 2;
        grid.childAlignment = TextAnchor.MiddleCenter;
        var gridRect = gridObj.GetComponent<RectTransform>();
        gridRect.anchorMin = new Vector2(0.5f, 0.5f); gridRect.anchorMax = new Vector2(0.5f, 0.5f);
        gridRect.sizeDelta = new Vector2(340, 130); gridRect.anchoredPosition = new Vector2(0, 30);

        // Preview area
        var previewObj = new GameObject("PreviewArea");
        previewObj.transform.SetParent(panelRoot.transform, false);
        var previewRect = previewObj.AddComponent<RectTransform>();
        previewRect.anchorMin = new Vector2(0.5f, 0.5f); previewRect.anchorMax = new Vector2(0.5f, 0.5f);
        previewRect.sizeDelta = new Vector2(340, 100); previewRect.anchoredPosition = new Vector2(0, -60);

        // Tower icon
        var iconImg = new GameObject("TowerIcon"); iconImg.transform.SetParent(previewObj.transform, false);
        var iconImage = iconImg.AddComponent<Image>(); iconImage.color = Color.gray;
        var iconRect = iconImg.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0, 0.5f); iconRect.anchorMax = new Vector2(0, 0.5f);
        iconRect.sizeDelta = new Vector2(64, 64); iconRect.anchoredPosition = new Vector2(40, 0);

        // Tower name text
        var nameText = new GameObject("TowerNameText"); nameText.transform.SetParent(previewObj.transform, false);
        var nameTMP = nameText.AddComponent<TextMeshProUGUI>();
        nameTMP.text = "Select a tower"; nameTMP.fontSize = 20; nameTMP.fontStyle = FontStyles.Bold; nameTMP.color = Color.white;
        var nameRect = nameText.GetComponent<RectTransform>();
        nameRect.anchorMin = new Vector2(0, 1); nameRect.anchorMax = new Vector2(0, 1);
        nameRect.sizeDelta = new Vector2(260, 30); nameRect.anchoredPosition = new Vector2(120, -5);

        // Tower description text
        var descText = new GameObject("TowerDescriptionText"); descText.transform.SetParent(previewObj.transform, false);
        var descTMP = descText.AddComponent<TextMeshProUGUI>();
        descTMP.text = ""; descTMP.fontSize = 14; descTMP.color = new Color(0.8f, 0.8f, 0.8f);
        var descRect = descText.GetComponent<RectTransform>();
        descRect.anchorMin = new Vector2(0, 1); descRect.anchorMax = new Vector2(0, 1);
        descRect.sizeDelta = new Vector2(260, 30); descRect.anchoredPosition = new Vector2(120, -30);

        // Tower cost text
        var costText = new GameObject("TowerCostText"); costText.transform.SetParent(previewObj.transform, false);
        var costTMP = costText.AddComponent<TextMeshProUGUI>();
        costTMP.text = ""; costTMP.fontSize = 16; costTMP.color = Color.yellow;
        var costRect = costText.GetComponent<RectTransform>();
        costRect.anchorMin = new Vector2(0, 1); costRect.anchorMax = new Vector2(0, 1);
        costRect.sizeDelta = new Vector2(260, 30); costRect.anchoredPosition = new Vector2(120, -55);

        // Close button
        CreateButton(panelRoot.transform, "CloseBtn", "CLOSE", new Vector2(0, -160), () => panelRoot.SetActive(false));

        // Tower button template (for runtime instantiation)
        var btnTemplate = new GameObject("TowerBtnTemplate");
        btnTemplate.transform.SetParent(root.transform, false);
        btnTemplate.SetActive(false);
        btnTemplate.AddComponent<Button>();
        btnTemplate.AddComponent<Image>().color = new Color(0.25f, 0.4f, 0.7f);
        var btnLabelGO = new GameObject("Label"); btnLabelGO.transform.SetParent(btnTemplate.transform, false);
        var btnLabel = btnLabelGO.AddComponent<TextMeshProUGUI>();
        btnLabel.fontSize = 16; btnLabel.alignment = TextAlignmentOptions.Center; btnLabel.color = Color.white;
        var btnLabelRect = btnLabelGO.GetComponent<RectTransform>();
        btnLabelRect.anchorMin = Vector2.zero; btnLabelRect.anchorMax = Vector2.one; btnLabelRect.sizeDelta = Vector2.zero;

        // Add icon child to template (BuildMenuPanel.InitializeButtons looks for "Icon" child)
        var iconChild = new GameObject("Icon"); iconChild.transform.SetParent(btnTemplate.transform, false);
        var iconChildImg = iconChild.AddComponent<Image>();
        iconChildImg.color = Color.clear;
        var iconChildRect = iconChild.GetComponent<RectTransform>();
        iconChildRect.anchorMin = new Vector2(0, 0.5f); iconChildRect.anchorMax = new Vector2(0, 0.5f);
        iconChildRect.sizeDelta = new Vector2(24, 24); iconChildRect.anchoredPosition = new Vector2(20, 0);

        // BuildMenuPanel component
        var bmp = root.AddComponent<BuildMenuPanel>();
        var bmpSo = new SerializedObject(bmp);

        bmpSo.FindProperty("panelRoot").objectReferenceValue = panelRoot;
        bmpSo.FindProperty("towerButtonContainer").objectReferenceValue = gridObj.transform;
        bmpSo.FindProperty("towerButtonPrefab").objectReferenceValue = btnTemplate;
        bmpSo.FindProperty("towerNameText").objectReferenceValue = nameTMP;
        bmpSo.FindProperty("towerDescriptionText").objectReferenceValue = descTMP;
        bmpSo.FindProperty("towerCostText").objectReferenceValue = costTMP;
        bmpSo.FindProperty("towerIconImage").objectReferenceValue = iconImage;

        // Tower options
        var optionsArray = bmpSo.FindProperty("towerOptions");
        optionsArray.arraySize = 4;

        var towerTypes = new[] { "Arrow", "Cannon", "Magic", "Sniper" };
        var towerNames = new[] { "Arrow Tower", "Cannon Tower", "Magic Tower", "Sniper Tower" };
        var towerDescs = new[] { "Basic rapid-fire tower", "Area damage tower", "Slowing tower", "Long-range high-damage tower" };
        var towerCosts = new[] { 50, 80, 60, 120 };
        var towerPrefabPaths = new[]
        {
            "Assets/Art/Prefabs/Tower_Arrow.prefab",
            "Assets/Art/Prefabs/Tower_Cannon.prefab",
            "Assets/Art/Prefabs/Tower_Magic.prefab",
            "Assets/Art/Prefabs/Tower_Sniper.prefab"
        };

        for (int i = 0; i < 4; i++)
        {
            var elem = optionsArray.GetArrayElementAtIndex(i);
            elem.FindPropertyRelative("towerType").stringValue = towerTypes[i];
            elem.FindPropertyRelative("towerName").stringValue = towerNames[i];
            elem.FindPropertyRelative("description").stringValue = towerDescs[i];
            elem.FindPropertyRelative("cost").intValue = towerCosts[i];
            elem.FindPropertyRelative("towerPrefab").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>(towerPrefabPaths[i]);
        }

        bmpSo.ApplyModifiedProperties();
    }

    private static TextMeshProUGUI HUDText(Transform p, string n, string t, Vector2 pos)
    {
        var go = new GameObject(n); go.transform.SetParent(p, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = t; tmp.fontSize = 22; tmp.color = Color.white;
        var r = go.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(0, 1);
        r.sizeDelta = new Vector2(200, 40); r.anchoredPosition = pos;
        return tmp;
    }

    private static TextMeshProUGUI ChildText(Transform p, string n, string t, float sz, TMPro.FontStyles fs, Color c)
    {
        var go = new GameObject(n); go.transform.SetParent(p, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = t; tmp.fontSize = sz; tmp.fontStyle = fs; tmp.color = c; tmp.alignment = TextAlignmentOptions.Center;
        var r = go.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f); r.sizeDelta = new Vector2(200, 30);
        return tmp;
    }

    public static void AddToBuild()
    {
        var names = new[] { "MainMenu", "LevelSelect", "Level_1", "Level_2", "Level_3", "Level_4", "Level_5" };
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (var n in names) { string p = $"Assets/Scenes/{n}.unity"; if (File.Exists(p) && !list.Exists(s => s.path == p)) list.Add(new EditorBuildSettingsScene(p, true)); }
        EditorBuildSettings.scenes = list.ToArray();
    }

    private static Canvas CreateCanvas(string n)
    {
        var go = new GameObject(n); var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay;
        go.AddComponent<CanvasScaler>(); go.AddComponent<GraphicRaycaster>(); return c;
    }

    private static GameObject CreatePanel(Transform p, string n, Color c)
    {
        var go = new GameObject(n); go.transform.SetParent(p, false);
        var img = go.AddComponent<Image>(); img.color = c;
        var r = go.GetComponent<RectTransform>(); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.sizeDelta = Vector2.zero;
        return go;
    }

    private static TextMeshProUGUI CreateText(Transform p, string n, string t, float sz, TMPro.FontStyles fs, Color col)
    {
        var go = new GameObject(n); go.transform.SetParent(p, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = t; tmp.fontSize = sz; tmp.fontStyle = fs; tmp.alignment = TextAlignmentOptions.Center; tmp.color = col;
        var r = go.GetComponent<RectTransform>(); r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f); r.sizeDelta = new Vector2(600, 80);
        return tmp;
    }

    private static GameObject CreateButton(Transform p, string n, string lbl, Vector2 pos, UnityEngine.Events.UnityAction a)
    {
        var go = new GameObject(n); go.transform.SetParent(p, false);
        go.AddComponent<Button>(); var img = go.AddComponent<Image>(); img.color = new Color(0.2f, 0.4f, 0.8f);
        var tg = new GameObject("Label"); tg.transform.SetParent(go.transform, false);
        var tmp = tg.AddComponent<TextMeshProUGUI>();
        tmp.text = lbl; tmp.fontSize = 24; tmp.alignment = TextAlignmentOptions.Center; tmp.color = Color.white;
        var r = go.GetComponent<RectTransform>(); r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f); r.sizeDelta = new Vector2(260, 55); r.anchoredPosition = pos;
        var tr = tg.GetComponent<RectTransform>(); tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.sizeDelta = Vector2.zero;
        if (a != null) go.GetComponent<Button>().onClick.AddListener(a);
        return go;
    }

    private static Vector3[] Waypoints(int lvl) => lvl switch
    {
        1 => new[] { new Vector3(-18, 0, 0), new Vector3(-10, 0, 0), new Vector3(0, 0, 0), new Vector3(10, 0, 0), new Vector3(18, 0, 0) },
        2 => new[] { new Vector3(-18, 0, 0), new Vector3(-10, 0, -5), new Vector3(0, 0, 0), new Vector3(10, 0, 5), new Vector3(18, 0, 0) },
        3 => new[] { new Vector3(-18, 0, -8), new Vector3(-10, 0, -8), new Vector3(-10, 0, 8), new Vector3(0, 0, 8), new Vector3(0, 0, -8), new Vector3(10, 0, -8), new Vector3(10, 0, 8), new Vector3(18, 0, 8) },
        4 => new[] { new Vector3(-18, 0, 0), new Vector3(-12, 0, 0), new Vector3(-12, 0, 10), new Vector3(0, 0, 10), new Vector3(0, 0, -10), new Vector3(12, 0, -10), new Vector3(12, 0, 0), new Vector3(18, 0, 0) },
        5 => new[] { new Vector3(-18, 0, 0), new Vector3(-14, 0, 8), new Vector3(-8, 0, -8), new Vector3(0, 0, 8), new Vector3(0, 0, -8), new Vector3(8, 0, 8), new Vector3(14, 0, -8), new Vector3(18, 0, 0) },
        _ => new[] { Vector3.zero, Vector3.right * 10 }
    };

    private static void EnsureFolder(string p) { if (!AssetDatabase.IsValidFolder(p)) { var par = Path.GetDirectoryName(p).Replace("\\", "/"); AssetDatabase.CreateFolder(par, Path.GetFileName(p)); } }
}
