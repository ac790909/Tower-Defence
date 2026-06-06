using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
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

namespace TowerDefense.Editor
{
public static class SceneGen
{
    public static void DeleteAndRegenerateAll()
    {
        // Delete old level scenes so they can be regenerated with latest maze data
        for (int i = 1; i <= 5; i++)
        {
            string path = $"Assets/Scenes/Level_{i}.unity";
            if (File.Exists(path))
            {
                AssetDatabase.DeleteAsset(path);
                Debug.Log($"Deleted {path}");
            }
        }
        // Also delete MainMenu and LevelSelect to get fresh copies
        string menuPath = "Assets/Scenes/MainMenu.unity";
        if (File.Exists(menuPath)) AssetDatabase.DeleteAsset(menuPath);
        string selPath = "Assets/Scenes/LevelSelect.unity";
        if (File.Exists(selPath)) AssetDatabase.DeleteAsset(selPath);

        AssetDatabase.Refresh();
        CreateAll();
        Debug.Log("All scenes regenerated.");
    }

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

        var title = CreateText(canvas.transform, "Title", "塔防战争", 52, FontStyles.Bold, Color.white);
        title.rectTransform.anchoredPosition = new Vector2(0, 120);
        var sub = CreateText(canvas.transform, "Subtitle", "一款 3D 塔防游戏", 22, FontStyles.Normal, new Color(0.7f, 0.7f, 0.7f));
        sub.rectTransform.anchoredPosition = new Vector2(0, 70);

        CreateButton(canvas.transform, "StartBtn", "开始游戏", new Vector2(0, -20), () => SceneManager.LoadScene("LevelSelect"));
        CreateButton(canvas.transform, "SettingsBtn", "设置", new Vector2(0, -90), null);
        CreateButton(canvas.transform, "QuitBtn", "退出", new Vector2(0, -160), () =>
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

        // ═══════ 烘焙 UI — 与 LevelSelectScreen.CacheUI() 通过 Find(name) 连线 ═══════

        // 颜色常量（与 LevelSelectScreen 保持一致）
        Color bg      = new Color(0.12f, 0.14f, 0.24f);
        Color bar     = new Color(0.20f, 0.22f, 0.35f);
        Color panel   = new Color(0.16f, 0.19f, 0.30f, 0.95f);
        Color btnNorm = new Color(0.22f, 0.26f, 0.40f);
        Color tagBg   = new Color(0.35f, 0.25f, 0.55f, 0.90f);

        // Background
        RectImg(canvas.transform, "Bg", 0, 0, 1, 1, bg);

        // Top bar
        RectImg(canvas.transform, "TopBar", 0, 0.90f, 1, 1, bar);

        // Back button
        RectBtn(canvas.transform, "BackBtn", 0.01f, 0.91f, 0.08f, 0.99f, new Color(0.30f, 0.33f, 0.50f));
        RectTxt(canvas.transform, "BackBtn/Lbl", 0, 0, 1, 1, "← 返回", 16, Color.white);

        // Title
        RectTxt(canvas.transform, "Title", 0.10f, 0.915f, 0.90f, 0.99f, "选择关卡", 36, Color.white);

        // Left panel — stage list
        RectImg(canvas.transform, "ListPanel", 0.015f, 0.015f, 0.30f, 0.885f, panel);

        // 5 stage buttons with pre-calculated positions
        float lx1 = 0.015f, lx2 = 0.30f;
        float ly1 = 0.015f, ly2 = 0.885f;
        float listH = ly2 - ly1;
        float slotH = listH / 5f;
        float btnH = slotH * 0.82f;
        float gapV = slotH * 0.18f;
        float yTop = ly2 - gapV / 2f;
        float xPad = 0.008f;

        for (int i = 0; i < 5; i++)
        {
            float yBot = yTop - btnH;
            var btnTr = RectBtn(canvas.transform, "B" + i, lx1 + xPad, yBot, lx2 - xPad, yTop, btnNorm);
            RectTxt(btnTr, "LvlName", 0.04f, 0, 0.55f, 1, "", 18, Color.white);
            yTop = yBot - gapV;
        }

        // Right panel — info
        float rx1 = 0.33f, rx2 = 0.985f;
        float ry1 = 0.015f, ry2 = 0.885f;
        RectImg(canvas.transform, "InfoPanel", rx1, ry1, rx2, ry2, panel);

        float pad = 0.025f;
        float ix1 = rx1 + pad, ix2 = rx2 - pad;
        float ty = ry2 - pad - 0.08f;

        RectTxt(canvas.transform, "InfoTitle", ix1, ty, ix2, ty + 0.08f, "", 44, Color.white);
        float dy = ty - 0.065f;
        RectTxt(canvas.transform, "InfoDesc", ix1, dy, ix2, dy + 0.055f, "", 20, new Color(0.65f, 0.68f, 0.80f));
        float ry = dy - 0.06f;
        RectImg(canvas.transform, "InfoRuleBg", ix1 - 0.005f, ry - 0.003f, ix1 + 0.155f, ry + 0.048f, new Color(0.35f, 0.25f, 0.55f, 0.70f));
        RectTxt(canvas.transform, "InfoRule", ix1, ry, ix1 + 0.15f, ry + 0.045f, "", 16, new Color(0.75f, 0.65f, 1f));
        float sy = ry - 0.08f;
        RectTxt(canvas.transform, "InfoStars", ix1, sy, ix2, sy + 0.065f, "", 26, new Color(1f, 0.85f, 0.15f));
        float dfy = sy - 0.065f;
        RectTxt(canvas.transform, "InfoDiff", ix1, dfy, ix2, dfy + 0.05f, "", 16, new Color(0.65f, 0.68f, 0.80f));

        // Difficulty selector
        float diffY = dfy - 0.085f;
        float diffLabelY = diffY + 0.035f;
        RectTxt(canvas.transform, "DiffLabel", ix1, diffY, ix1 + 0.12f, diffLabelY, "难度", 14, new Color(0.65f, 0.68f, 0.80f));

        float diffBtnW = 0.10f;
        float diffBtnH = 0.045f;
        float diffBtnY = diffY - 0.005f;
        float diffGap = 0.012f;
        Color[] diffColors = { new Color(0.25f, 0.70f, 0.35f), new Color(0.25f, 0.55f, 0.95f), new Color(0.85f, 0.30f, 0.30f) };
        string[] diffNames = { "EASY", "NORMAL", "HARD" };

        for (int i = 0; i < 3; i++)
        {
            float dx1 = ix1 + i * (diffBtnW + diffGap);
            float dx2 = dx1 + diffBtnW;
            var bgTr = RectImg(canvas.transform, "DiffBg" + i, dx1, diffBtnY, dx2, diffBtnY + diffBtnH, new Color(0.20f, 0.22f, 0.33f));
            var btnTr = RectBtn(canvas.transform, "DiffBtn" + i, dx1, diffBtnY, dx2, diffBtnY + diffBtnH, new Color(1, 1, 1, 0.01f));
            RectTxt(btnTr, "DiffLbl", 0, 0, 1, 1, diffNames[i], 15, diffColors[i]);
        }

        // Play button
        float playY = diffBtnY - 0.10f;
        float playW = 0.16f;
        float playH = 0.07f;
        float playCenter = (rx1 + rx2) / 2f;
        var playTr = RectBtn(canvas.transform, "PlayBtn", playCenter - playW / 2f, playY, playCenter + playW / 2f, playY + playH, new Color(0.20f, 0.55f, 0.25f));
        RectTxt(playTr, "PlayLbl", 0, 0, 1, 1, "▶  开始", 26, Color.white);

        // Lock overlay
        var lockGO = new GameObject("LockOverlay", typeof(RectTransform));
        lockGO.transform.SetParent(canvas.transform, false);
        var lockRt = lockGO.GetComponent<RectTransform>();
        lockRt.anchorMin = new Vector2(rx1, ry1);
        lockRt.anchorMax = new Vector2(rx2, ry2);
        lockRt.sizeDelta = Vector2.zero;
        lockRt.anchoredPosition = Vector2.zero;
        lockGO.SetActive(false);
        var lockBg = RectImg(lockGO.transform, "LockBg", 0, 0, 1, 1, new Color(0.06f, 0.08f, 0.15f, 0.85f));
        RectTxt(lockGO.transform, "LockTxt", 0.20f, 0.35f, 0.80f, 0.65f, "未解锁\n请先完成前一关", 24, new Color(0.45f, 0.45f, 0.50f));

        // LevelSelectScreen component (finds all UI by name in Start())
        canvas.gameObject.AddComponent<LevelSelectScreen>();

        // EventSystem
        if (Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem));
            es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        EditorSceneManager.SaveScene(scene, path);
        Debug.Log("LevelSelect scene created with baked UI.");
    }

    // ─── 烘焙 UI 辅助方法（anchor 定位） ───

    private static Transform RectImg(Transform p, string n, float x1, float y1, float x2, float y2, Color c)
    {
        var g = new GameObject(n, typeof(Image));
        g.transform.SetParent(p, false);
        var r = g.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(x1, y1);
        r.anchorMax = new Vector2(x2, y2);
        r.sizeDelta = Vector2.zero;
        r.anchoredPosition = Vector2.zero;
        g.GetComponent<Image>().color = c;
        return g.transform;
    }

    private static Transform RectBtn(Transform p, string n, float x1, float y1, float x2, float y2, Color c)
    {
        var g = new GameObject(n, typeof(Image), typeof(Button));
        g.transform.SetParent(p, false);
        var r = g.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(x1, y1);
        r.anchorMax = new Vector2(x2, y2);
        r.sizeDelta = Vector2.zero;
        r.anchoredPosition = Vector2.zero;
        g.GetComponent<Image>().color = c;
        return g.transform;
    }

    private static void RectTxt(Transform p, string n, float x1, float y1, float x2, float y2, string t, int sz, Color c)
    {
        var g = new GameObject(n, typeof(TextMeshProUGUI));
        g.transform.SetParent(p, false);
        var r = g.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(x1, y1);
        r.anchorMax = new Vector2(x2, y2);
        r.sizeDelta = Vector2.zero;
        r.anchoredPosition = Vector2.zero;
        var tmp = g.GetComponent<TextMeshProUGUI>();
        tmp.text = t;
        tmp.fontSize = sz;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = c;
        tmp.alignment = TextAlignmentOptions.Midline;
        tmp.raycastTarget = false;
    }

    public static void CreateLevel(int lvl)
    {
        EnsureFolder("Assets/Scenes");
        string path = $"Assets/Scenes/Level_{lvl}.unity";
        if (File.Exists(path)) return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        scene.name = $"Level_{lvl}";

        BlockTerrainGenerator.Generate(null, lvl);
        var terrainObj = GameObject.Find("Terrain");

        // ── 场景默认星空天空盒（LevelManager运行时覆盖）──
        var starSky = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/BOXOPHOBIC/Skybox Cubemap Extended/Demo/Materials/Skybox Cubemap Extended Night.mat");
        if (starSky != null)
        {
            starSky.SetFloat("_Exposure", 0.6f);
            starSky.SetFloat("_RotationSpeed", 0.5f);
            RenderSettings.skybox = starSky;
        }

        // ── 雾效（LevelManager.Start() 会管理）──
        RenderSettings.fog = false;

        // ── 环境光 ──
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 0.35f;

        // Create Base at destination (将被 LevelManager 替换为 Baker's house)
        Vector3 dest = BlockTerrainGenerator.DestinationPoint;
        var baseObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        baseObj.name = "Base"; baseObj.transform.position = dest + Vector3.up * 0.5f; baseObj.transform.localScale = new Vector3(3, 1, 3); baseObj.tag = "Base";
        var bmat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Base_Mat.mat");
        if (bmat != null) baseObj.GetComponent<Renderer>().material = bmat;

        // Spawn points and waypoints are auto-created by LevelManager at runtime from BlockTerrainGenerator

        var camGO = UnityEngine.Camera.main?.gameObject;
        if (camGO == null) { camGO = new GameObject("MainCamera"); camGO.AddComponent<UnityEngine.Camera>(); camGO.AddComponent<AudioListener>(); }
        camGO.tag = "MainCamera"; camGO.transform.position = new Vector3(0, 16, -18); camGO.transform.rotation = Quaternion.Euler(38, 0, 0);
        var camComp = camGO.GetComponent<UnityEngine.Camera>();
        camComp.clearFlags = CameraClearFlags.Skybox; // 天空盒背景
        camComp.fieldOfView = 55;
        camGO.AddComponent<CameraController>();

        var lightGO = GameObject.Find("Directional Light");
        if (lightGO == null) { lightGO = new GameObject("Directional Light"); lightGO.AddComponent<Light>().type = LightType.Directional; }
        lightGO.transform.rotation = Quaternion.Euler(10, -160, 0);
        var lightComp = lightGO.GetComponent<Light>();
        lightComp.intensity = 0.4f;
        lightComp.shadowStrength = 0.4f;
        lightComp.color = new Color(0.5f, 0.55f, 0.7f);

        var gmGO = new GameObject("GameManager");
        gmGO.AddComponent<GameManager>(); gmGO.AddComponent<PoolManager>();
        gmGO.AddComponent<GameBootstrap>();
        gmGO.AddComponent<TowerDefense.Core.AchievementManager>();

        // Enemy + Projectile pools
        var enemyPoolGO = new GameObject("EnemyPool");
        enemyPoolGO.AddComponent<TowerDefense.Enemy.EnemyPool>();
        var projPoolGO = new GameObject("ProjectilePool");
        projPoolGO.AddComponent<TowerDefense.Projectile.ProjectilePool>();

        // Populate GameBootstrap's enemyConfigs array for pool registration
        var gbSo = new SerializedObject(gmGO.GetComponent<GameBootstrap>());
        var enemyConfigsArray = gbSo.FindProperty("enemyConfigs");
        enemyConfigsArray.arraySize = 9;
        string[] enemyConfigNames = { "Enemy_Basic", "Enemy_Fast", "Enemy_Heavy", "Enemy_Flying", "Enemy_Boss",
            "Enemy_Stealth", "Enemy_Healer", "Enemy_Armored", "Enemy_Regen" };
        for (int ei = 0; ei < 9; ei++)
            enemyConfigsArray.GetArrayElementAtIndex(ei).objectReferenceValue = AssetDatabase.LoadAssetAtPath<EnemyConfig>($"Assets/Configs/Enemies/{enemyConfigNames[ei]}.asset");
        var projPrefabsArray = gbSo.FindProperty("projectilePrefabs");
        projPrefabsArray.arraySize = 5;
        string[] projNames = { "Projectile_Arrow", "Projectile_Cannon", "Projectile_Magic", "Projectile_Sniper", "Projectile_Ice" };
        for (int pi = 0; pi < 5; pi++)
            projPrefabsArray.GetArrayElementAtIndex(pi).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Prefabs/{projNames[pi]}.prefab");
        gbSo.ApplyModifiedProperties();

        var ecoGO = new GameObject("EconomyManager");
        var eco = ecoGO.AddComponent<EconomyManager>();

        var lmGO = new GameObject("LevelManager");
        var lm = lmGO.AddComponent<LevelManager>();
        var so = new SerializedObject(lm);
        so.FindProperty("enemySpawnPoint").objectReferenceValue = baseObj.transform; // fallback
        so.FindProperty("basePoint").objectReferenceValue = baseObj.transform;
        so.FindProperty("destinationPoint").objectReferenceValue = baseObj.transform;
        so.FindProperty("buildAreaCenter").vector3Value = Vector3.zero;
        so.FindProperty("buildAreaSize").vector3Value = new Vector3(28, 0, 22);
        so.FindProperty("gridCellSize").floatValue = 2f;
        var lc = AssetDatabase.LoadAssetAtPath<LevelConfig>($"Assets/Configs/Levels/Level_{lvl}_Config.asset");
        if (lc != null) so.FindProperty("levelConfig").objectReferenceValue = lc;
        // Link MazeConfig for designer-friendly editing
        var mc = AssetDatabase.LoadAssetAtPath<MazeConfig>($"Assets/Configs/Mazes/Level_{lvl}_Maze.asset");
        if (mc != null) so.FindProperty("mazeConfig").objectReferenceValue = mc;
        so.ApplyModifiedProperties();

        // TowerPlacer
        var tpGO = new GameObject("TowerPlacer");
        var tp = tpGO.AddComponent<TowerPlacer>();
        var tpSo = new SerializedObject(tp);
        tpSo.FindProperty("groundLayer").intValue = 1;
        tpSo.FindProperty("obstacleLayer").intValue = 1;

        var typeNames = tpSo.FindProperty("towerTypeNames");
        typeNames.arraySize = 7;
        typeNames.GetArrayElementAtIndex(0).stringValue = "Arrow";
        typeNames.GetArrayElementAtIndex(1).stringValue = "Cannon";
        typeNames.GetArrayElementAtIndex(2).stringValue = "Magic";
        typeNames.GetArrayElementAtIndex(3).stringValue = "Sniper";
        typeNames.GetArrayElementAtIndex(4).stringValue = "Ice";
        typeNames.GetArrayElementAtIndex(5).stringValue = "Buff";
        typeNames.GetArrayElementAtIndex(6).stringValue = "Tesla";

        var prefabs = tpSo.FindProperty("towerPrefabs");
        prefabs.arraySize = 7;
        prefabs.GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/Tower_Arrow.prefab");
        prefabs.GetArrayElementAtIndex(1).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/Tower_Cannon.prefab");
        prefabs.GetArrayElementAtIndex(2).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/Tower_Magic.prefab");
        prefabs.GetArrayElementAtIndex(3).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/Tower_Sniper.prefab");
        prefabs.GetArrayElementAtIndex(4).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/Tower_Ice.prefab");
        prefabs.GetArrayElementAtIndex(5).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/Tower_Buff.prefab");
        prefabs.GetArrayElementAtIndex(6).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/Tower_Tesla.prefab");

        var validMat = new Material(Shader.Find("Standard"));
        validMat.color = new Color(0, 1, 0, 0.5f);
        tpSo.FindProperty("validPlacementMaterial").objectReferenceValue = validMat;

        var invalidMat = new Material(Shader.Find("Standard"));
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

        // ═══════ 布局说明 ═══════
        // 分区从上到下：
        //   0～20:   TopBar (状态栏)
        //   20～28:  间隙
        //   28～56:  第一行状态 (Gold/Lives/Wave + Speed/Pause)
        //   56～96:  第二行 (START WAVE 按钮宽 160)
        //   96～116: 第三行 (WavePreview)
        // 中间区域:  WaveComplete / WaveMessage (临时弹出)
        // 右上角:    AchievementToast
        // 所有 y 坐标是相对于 Canvas 顶边的偏移 (px)

        // ═════ TOP BAR — 顶部状态栏（难度、规则、无尽标识）═════
        var topBarGO = new GameObject("TopBar"); topBarGO.transform.SetParent(canvas.transform, false);
        var topBarTMP = topBarGO.AddComponent<TextMeshProUGUI>();
        topBarTMP.text = ""; topBarTMP.fontSize = 14; topBarTMP.fontStyle = FontStyles.Bold;
        topBarTMP.alignment = TextAlignmentOptions.MidlineLeft; topBarTMP.color = Color.white;
        topBarTMP.raycastTarget = false;
        var topBarRect = topBarGO.GetComponent<RectTransform>();
        topBarRect.anchorMin = new Vector2(0, 1); topBarRect.anchorMax = new Vector2(1, 1);
        topBarRect.sizeDelta = new Vector2(0, 18); topBarRect.anchoredPosition = new Vector2(10, -9);
        topBarGO.AddComponent<HUD_TopBar>();

        // ═════ 第一行状态 — Gold / Lives / Wave + Speed/Pause ═════
        // y=-32 行高 28px
        float row1Y = -32f;
        float row1H = 28f;
        var goldTMP = HUDText(canvas.transform, "GoldText", "Gold: 0", new Vector2(100, row1Y)); goldTMP.fontSize = 20;
        goldTMP.rectTransform.sizeDelta = new Vector2(170, row1H); goldTMP.gameObject.AddComponent<HUD_Gold>();
        var livesTMP = HUDText(canvas.transform, "LivesText", "Lives: 20", new Vector2(280, row1Y)); livesTMP.fontSize = 20;
        livesTMP.rectTransform.sizeDelta = new Vector2(170, row1H); livesTMP.gameObject.AddComponent<HUD_Lives>();
        var waveTMP = HUDText(canvas.transform, "WaveText", "Wave 0/0", new Vector2(460, row1Y)); waveTMP.fontSize = 20;
        waveTMP.rectTransform.sizeDelta = new Vector2(150, row1H); waveTMP.gameObject.AddComponent<HUD_WaveInfo>();

        // Speed + Pause — 右上角，同样 row1Y 高度
        var spdObj = new GameObject("SpeedBtn"); spdObj.transform.SetParent(canvas.transform, false);
        spdObj.AddComponent<Button>(); var spdImg = spdObj.AddComponent<Image>(); spdImg.color = new Color(0.2f, 0.2f, 0.3f);
        var spdRect = spdObj.GetComponent<RectTransform>();
        spdRect.anchorMin = new Vector2(1, 1); spdRect.anchorMax = new Vector2(1, 1);
        spdRect.sizeDelta = new Vector2(55, row1H); spdRect.anchoredPosition = new Vector2(-160, row1Y);
        var spdLabel = ChildText(spdObj.transform, "Label", "1x", 16, FontStyles.Bold, Color.white);
        spdObj.AddComponent<HUD_SpeedControl>();

        var pauseObj = new GameObject("PauseBtn"); pauseObj.transform.SetParent(canvas.transform, false);
        pauseObj.AddComponent<Button>(); var pauseImg = pauseObj.AddComponent<Image>(); pauseImg.color = new Color(0.3f, 0.3f, 0.35f);
        var pauseRect = pauseObj.GetComponent<RectTransform>();
        pauseRect.anchorMin = new Vector2(1, 1); pauseRect.anchorMax = new Vector2(1, 1);
        pauseRect.sizeDelta = new Vector2(36, row1H); pauseRect.anchoredPosition = new Vector2(-16, row1Y);
        var pauseLabel = ChildText(pauseObj.transform, "Label", "II", 14, FontStyles.Bold, Color.white);

        // Camera toggle — 紧挨 Pause 左侧
        var camObj = new GameObject("CameraBtn"); camObj.transform.SetParent(canvas.transform, false);
        camObj.AddComponent<Button>(); var camImg = camObj.AddComponent<Image>(); camImg.color = new Color(0.25f, 0.35f, 0.45f);
        var camRect = camObj.GetComponent<RectTransform>();
        camRect.anchorMin = new Vector2(1, 1); camRect.anchorMax = new Vector2(1, 1);
        camRect.sizeDelta = new Vector2(36, row1H); camRect.anchoredPosition = new Vector2(-120, row1Y);
        var camLabel = ChildText(camObj.transform, "Label", "V", 14, FontStyles.Bold, Color.white);
        camLabel.GetComponent<RectTransform>().sizeDelta = new Vector2(36, row1H);
        camObj.AddComponent<HUD_CameraToggle>();

        // ═════ 第二行 — START WAVE 按钮 + WavePreview ═════
        // START WAVE: 从 y=-60 开始, 高 34, 顶边=-43
        var swObj = new GameObject("StartWaveBtn"); swObj.transform.SetParent(canvas.transform, false);
        swObj.AddComponent<Button>(); var swImg = swObj.AddComponent<Image>(); swImg.color = new Color(0.2f, 0.5f, 0.2f);
        var swRect = swObj.GetComponent<RectTransform>();
        swRect.anchorMin = new Vector2(0.5f, 1); swRect.anchorMax = new Vector2(0.5f, 1);
        swRect.sizeDelta = new Vector2(160, 34); swRect.anchoredPosition = new Vector2(0, -60);
        var swLabel = ChildText(swObj.transform, "Label", "开始波次", 20, FontStyles.Bold, Color.white);
        swObj.GetComponent<Button>().onClick.AddListener(() => LevelManager.Instance?.StartNextWave());

        // WavePreview: 在 START WAVE 下方, 间距 4px
        var wpGO = new GameObject("WavePreview"); wpGO.transform.SetParent(canvas.transform, false);
        var wpTMP = wpGO.AddComponent<TextMeshProUGUI>();
        wpTMP.text = ""; wpTMP.fontSize = 13; wpTMP.fontStyle = FontStyles.Normal;
        wpTMP.alignment = TextAlignmentOptions.Midline; wpTMP.color = new Color(0.75f, 0.75f, 0.85f);
        wpTMP.raycastTarget = false;
        var wpRect = wpGO.GetComponent<RectTransform>();
        wpRect.anchorMin = new Vector2(0.5f, 1); wpRect.anchorMax = new Vector2(0.5f, 1);
        wpRect.sizeDelta = new Vector2(400, 20); wpRect.anchoredPosition = new Vector2(0, -83);
        wpGO.AddComponent<HUD_WavePreview>();

        // ═════ WAVE MESSAGE — 波次内事件消息弹出（屏幕中央偏上）═════
        var msgGO = new GameObject("WaveMessage"); msgGO.transform.SetParent(canvas.transform, false);
        var msgTMP = msgGO.AddComponent<TextMeshProUGUI>();
        msgTMP.text = ""; msgTMP.fontSize = 36; msgTMP.fontStyle = FontStyles.Bold;
        msgTMP.alignment = TextAlignmentOptions.Midline; msgTMP.color = new Color(1f, 0.85f, 0.2f);
        msgTMP.raycastTarget = false;
        var msgRect = msgGO.GetComponent<RectTransform>();
        msgRect.anchorMin = new Vector2(0.5f, 0.5f); msgRect.anchorMax = new Vector2(0.5f, 0.5f);
        msgRect.sizeDelta = new Vector2(600, 70); msgRect.anchoredPosition = new Vector2(0, 60);
        msgGO.AddComponent<CanvasGroup>().alpha = 0f;
        msgGO.AddComponent<HUD_WaveMessage>();

        // ═════ WAVE COMPLETE — 波次结算通知（屏幕中央）═════
        var wcGO = new GameObject("WaveComplete"); wcGO.transform.SetParent(canvas.transform, false);
        var wcTMP = wcGO.AddComponent<TextMeshProUGUI>();
        wcTMP.text = ""; wcTMP.fontSize = 22; wcTMP.fontStyle = FontStyles.Bold;
        wcTMP.alignment = TextAlignmentOptions.Midline; wcTMP.color = new Color(0.7f, 0.9f, 0.7f);
        wcTMP.raycastTarget = false;
        var wcRect = wcGO.GetComponent<RectTransform>();
        wcRect.anchorMin = new Vector2(0.5f, 0.5f); wcRect.anchorMax = new Vector2(0.5f, 0.5f);
        wcRect.sizeDelta = new Vector2(500, 50); wcRect.anchoredPosition = new Vector2(0, -10);
        wcGO.AddComponent<CanvasGroup>().alpha = 0f;
        wcGO.AddComponent<HUD_WaveComplete>();

        // ═════ ACHIEVEMENT TOAST — 成就解锁弹出（右上角）═════
        var atGO = new GameObject("AchievementToast"); atGO.transform.SetParent(canvas.transform, false);
        var atTMP = atGO.AddComponent<TextMeshProUGUI>();
        atTMP.text = ""; atTMP.fontSize = 18; atTMP.fontStyle = FontStyles.Bold;
        atTMP.alignment = TextAlignmentOptions.MidlineRight; atTMP.color = new Color(1f, 0.85f, 0.2f);
        atTMP.raycastTarget = false;
        var atRect = atGO.GetComponent<RectTransform>();
        atRect.anchorMin = new Vector2(1, 1); atRect.anchorMax = new Vector2(1, 1);
        atRect.sizeDelta = new Vector2(380, 44); atRect.anchoredPosition = new Vector2(-16, -85);
        atGO.AddComponent<CanvasGroup>();
        atGO.AddComponent<HUD_AchievementToast>();

        // Bottom-center: BUILD button
        var buildObj = new GameObject("BuildBtn"); buildObj.transform.SetParent(canvas.transform, false);
        buildObj.AddComponent<Button>(); var buildImg = buildObj.AddComponent<Image>(); buildImg.color = new Color(0.2f, 0.4f, 0.8f);
        var buildRect = buildObj.GetComponent<RectTransform>();
        buildRect.anchorMin = new Vector2(0.5f, 0); buildRect.anchorMax = new Vector2(0.5f, 0);
        buildRect.sizeDelta = new Vector2(160, 50); buildRect.anchoredPosition = new Vector2(0, 30);
        var buildLabel = ChildText(buildObj.transform, "Label", "建造 (B)", 20, FontStyles.Bold, Color.white);
        buildObj.GetComponent<Button>().onClick.AddListener(() =>
        {
            var panel = Object.FindObjectOfType<BuildMenuPanel>(true);
            if (panel != null) panel.Show();
        });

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

        // ═════ ACHIEVEMENT PANEL — 成就画廊 ═════
        var achPanelGO = new GameObject("AchievementPanel");
        achPanelGO.transform.SetParent(canvas.transform, false);
        var achPanelRect = achPanelGO.AddComponent<RectTransform>();
        achPanelRect.anchorMin = Vector2.zero;
        achPanelRect.anchorMax = Vector2.one;
        achPanelRect.sizeDelta = Vector2.zero;
        var achPanel = achPanelGO.AddComponent<AchievementPanel>();
        achPanel.Build();
    }

    private static GameObject CreatePauseMenuPanel(Transform parent)
    {
        var root = new GameObject("PauseMenuPanel");
        root.transform.SetParent(parent, false);
        root.SetActive(false);

        // Semi-transparent overlay
        CreatePanel(root.transform, "Overlay", new Color(0, 0, 0, 0.7f));

        // Title
        var title = CreateText(root.transform, "Title", "已暂停", 48, FontStyles.Bold, Color.white);
        title.rectTransform.anchoredPosition = new Vector2(0, 150);

        // Resume button
        CreateButton(root.transform, "ResumeBtn", "继续", new Vector2(0, 50), () =>
        {
            if (GameManager.Instance != null) GameManager.Instance.ResumeGame();
            root.SetActive(false);
        });

        // Restart button
        CreateButton(root.transform, "RestartBtn", "重新开始", new Vector2(0, -20), () =>
        {
            Time.timeScale = 1;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        });

        // Main Menu button
        CreateButton(root.transform, "MainMenuBtn", "主菜单", new Vector2(0, -90), () =>
        {
            Time.timeScale = 1;
            SceneManager.LoadScene("MainMenu");
        });

        // Achievements button
        CreateButton(root.transform, "AchievementsBtn", "成就", new Vector2(0, -160), () =>
        {
            var ap = Object.FindObjectOfType<AchievementPanel>(true);
            if (ap != null) ap.Show();
        });

        // Settings button
        CreateButton(root.transform, "SettingsBtn", "设置", new Vector2(0, -230), () =>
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
        nameTMP.text = "选择炮塔"; nameTMP.fontSize = 20; nameTMP.fontStyle = FontStyles.Bold; nameTMP.color = Color.white;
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
        CreateButton(panelRoot.transform, "CloseBtn", "关闭", new Vector2(0, -160), () => panelRoot.SetActive(false));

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
        optionsArray.arraySize = 7;

        var towerTypes = new[] { "Arrow", "Cannon", "Magic", "Sniper", "Ice", "Buff", "Tesla" };
        var towerNames = new[] { "箭塔", "加农炮", "魔法塔", "狙击塔", "冰霜塔", "增益塔", "特斯拉塔" };
        var towerDescs = new[] {
            "精准速射，唯一先天对空炮塔。升级获得反隐或减速能力，是飞龙和隐身单位的天然克星。",
            "范围溅射伤害，集群克星。初始无法对空，升级可解锁对空或破甲能力。",
            "链式闪电，无视护甲。升级获得禁疗或反隐能力，重甲和治疗单位的克星。",
            "最远射程，单发伤害最高。升级获得破甲或斩杀能力，Boss和装甲单位的终结者。",
            "强力减速控场，让敌人寸步难行。无法对空，必须搭配其他炮塔应对飞龙。",
            "为友方炮塔提供攻速和伤害加成。自身零输出，必须搭配攻击型炮塔使用。",
            "连锁闪电，目标越多总伤越高。升级获得破甲或暴击能力，集群和护盾的克星。",
        };
        var towerCosts = new[] { 50, 80, 60, 120, 70, 100, 130 };
        var towerPrefabPaths = new[]
        {
            "Assets/Art/Prefabs/Tower_Arrow.prefab",
            "Assets/Art/Prefabs/Tower_Cannon.prefab",
            "Assets/Art/Prefabs/Tower_Magic.prefab",
            "Assets/Art/Prefabs/Tower_Sniper.prefab",
            "Assets/Art/Prefabs/Tower_Ice.prefab",
            "Assets/Art/Prefabs/Tower_Buff.prefab",
            "Assets/Art/Prefabs/Tower_Tesla.prefab"
        };

        for (int i = 0; i < 7; i++)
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


    /// <summary>
    /// 在迷宫周围添加环境装饰（树木、岩石、草丛）。
    /// </summary>
    private static void AddEnvironment(Transform terrainRoot)
    {
        // 加载预制体
        var treePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Nicrom/Shaders/Wind/Prefabs/LPW_Tree_C1_9m_01.prefab");
        var treeBPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Nicrom/Shaders/Wind/Prefabs/LPW_Tree_B1_9m_01.prefab");
        var rockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Nicrom/Shaders/Wind/Prefabs/LPW_Rock_Boulder_A1_01.prefab");
        var grassPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Nicrom/Shaders/Wind/Prefabs/LPW_Grass_B1_40cm_01.prefab");
        var flowerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Nicrom/Shaders/Wind/Prefabs/LPW_Flower_A1_H70cm_01.prefab");

        // 迷宫范围：x≈-15~15, z≈-13~13
        // 装饰放在外围 + 少量在内陆空白处
        var envRoot = new GameObject("Environment");
        envRoot.transform.SetParent(null); // 独立于 Terrain（Terrain 会被 LevelManager 销毁重建）

        var rng = new System.Random(42);

        // 树木 — 放在四个角落和边缘
        PlaceRandom(envRoot.transform, treePrefab, 4, rng, -18f, -15f, -16f, 16f, 1.2f, 1.5f);  // 左边缘
        PlaceRandom(envRoot.transform, treePrefab, 4, rng, 15f, 18f, -16f, 16f, 1.2f, 1.5f);   // 右边缘
        PlaceRandom(envRoot.transform, treeBPrefab, 3, rng, -18f, 18f, -18f, -14f, 1.0f, 1.3f); // 上边缘
        PlaceRandom(envRoot.transform, treeBPrefab, 3, rng, -18f, 18f, 14f, 18f, 1.0f, 1.3f);   // 下边缘

        // 岩石 — 散落
        PlaceRandom(envRoot.transform, rockPrefab, 6, rng, -16f, 16f, -15f, 15f, 0.8f, 1.2f);

        // 草丛 — 密集
        PlaceRandom(envRoot.transform, grassPrefab, 20, rng, -16f, 16f, -15f, 15f, 0.6f, 1.0f);

        // 花朵 — 点缀
        PlaceRandom(envRoot.transform, flowerPrefab, 8, rng, -16f, 16f, -15f, 15f, 0.8f, 1.0f);
    }

    private static void PlaceRandom(Transform parent, GameObject prefab, int count, System.Random rng,
        float xMin, float xMax, float zMin, float zMax, float scaleMin, float scaleMax)
    {
        if (prefab == null) return;
        for (int i = 0; i < count; i++)
        {
            float x = (float)(xMin + rng.NextDouble() * (xMax - xMin));
            float z = (float)(zMin + rng.NextDouble() * (zMax - zMin));
            float rot = (float)(rng.NextDouble() * 360f);
            float s = (float)(scaleMin + rng.NextDouble() * (scaleMax - scaleMin));

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            if (go == null) continue;
            go.transform.position = new Vector3(x, -0.4f, z);
            go.transform.rotation = Quaternion.Euler(0, rot, 0);
            go.transform.localScale = Vector3.one * s;

            // 移除碰撞器避免干扰炮塔放置检测
            var colliders = go.GetComponentsInChildren<Collider>();
            foreach (var col in colliders)
                Object.DestroyImmediate(col);
        }
    }

    /// <summary>
    /// 修复现有场景中的 TowerPlacer 数组（添加 Ice/Buff/Tesla 新炮塔）。
    /// </summary>
    public static void FixSceneTowerPlacer()
    {
        for (int lvl = 1; lvl <= 5; lvl++)
        {
            string path = $"Assets/Scenes/Level_{lvl}.unity";
            if (!File.Exists(path))
            {
                Debug.LogWarning($"[SceneGen] Scene not found: {path}");
                continue;
            }

            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var tp = Object.FindObjectOfType<TowerPlacer>();
            if (tp == null)
            {
                Debug.LogWarning($"[SceneGen] TowerPlacer not found in {path}");
                EditorSceneManager.SaveOpenScenes();
                continue;
            }

            var so = new SerializedObject(tp);
            var typeNames = so.FindProperty("towerTypeNames");
            var prefabs = so.FindProperty("towerPrefabs");

            // 检查是否已修复（数组长度 >= 7）
            if (typeNames.arraySize >= 7)
            {
                Debug.Log($"[SceneGen] {path} already has {typeNames.arraySize} tower types, skipping.");
                EditorSceneManager.SaveOpenScenes();
                continue;
            }

            // 扩展到 7
            int oldSize = typeNames.arraySize;
            typeNames.arraySize = 7;
            typeNames.GetArrayElementAtIndex(4).stringValue = "Ice";
            typeNames.GetArrayElementAtIndex(5).stringValue = "Buff";
            typeNames.GetArrayElementAtIndex(6).stringValue = "Tesla";

            prefabs.arraySize = 7;
            prefabs.GetArrayElementAtIndex(4).objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/Tower_Ice.prefab");
            prefabs.GetArrayElementAtIndex(5).objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/Tower_Buff.prefab");
            prefabs.GetArrayElementAtIndex(6).objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Prefabs/Tower_Tesla.prefab");

            so.ApplyModifiedProperties();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            Debug.Log($"[SceneGen] Fixed TowerPlacer in {path} (was {oldSize}, now 7)");
        }
        AssetDatabase.Refresh();
        Debug.Log("[SceneGen] All scenes fixed.");
    }

    /// <summary>
    /// 修复现有场景中的 BuildMenuPanel towerOptions 数组（添加 Ice/Buff/Tesla 新炮塔）。
    /// </summary>
    public static void FixSceneBuildMenu()
    {
        for (int lvl = 1; lvl <= 5; lvl++)
        {
            string path = $"Assets/Scenes/Level_{lvl}.unity";
            if (!File.Exists(path)) continue;

            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var bmp = Object.FindObjectOfType<BuildMenuPanel>();
            if (bmp == null)
            {
                Debug.LogWarning($"[SceneGen] BuildMenuPanel not found in {path}");
                EditorSceneManager.SaveOpenScenes();
                continue;
            }

            var so = new SerializedObject(bmp);
            var options = so.FindProperty("towerOptions");
            if (options.arraySize >= 7)
            {
                Debug.Log($"[SceneGen] BuildMenuPanel in {path} already has {options.arraySize} options, skipping.");
                EditorSceneManager.SaveOpenScenes();
                continue;
            }

            int oldSize = options.arraySize;
            options.arraySize = 7;

            var newTypes = new[] { "Ice", "Buff", "Tesla" };
            var newNames = new[] { "Ice Tower", "Buff Tower", "Tesla Tower" };
            var newDescs = new[] { "Freezing tower with slowing projectiles", "Support tower that buffs nearby allies", "Chain lightning tower that arcs between enemies" };
            var newCosts = new[] { 70, 100, 130 };
            var newPaths = new[] {
                "Assets/Art/Prefabs/Tower_Ice.prefab",
                "Assets/Art/Prefabs/Tower_Buff.prefab",
                "Assets/Art/Prefabs/Tower_Tesla.prefab"
            };

            for (int i = 0; i < 3; i++)
            {
                int idx = oldSize + i;
                var elem = options.GetArrayElementAtIndex(idx);
                elem.FindPropertyRelative("towerType").stringValue = newTypes[i];
                elem.FindPropertyRelative("towerName").stringValue = newNames[i];
                elem.FindPropertyRelative("description").stringValue = newDescs[i];
                elem.FindPropertyRelative("cost").intValue = newCosts[i];
                elem.FindPropertyRelative("towerPrefab").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<GameObject>(newPaths[i]);
            }

            so.ApplyModifiedProperties();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            Debug.Log($"[SceneGen] Fixed BuildMenuPanel in {path} (was {oldSize}, now {options.arraySize})");
        }
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.Refresh();
        Debug.Log("[SceneGen] All BuildMenuPanels fixed.");
    }

    private static void EnsureFolder(string p) { if (!AssetDatabase.IsValidFolder(p)) { var par = Path.GetDirectoryName(p).Replace("\\", "/"); AssetDatabase.CreateFolder(par, Path.GetFileName(p)); } }
}

}
