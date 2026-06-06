using UnityEngine;
using UnityEditor;

namespace TowerDefense.Editor
{
public class TowerDefenseSetupWizard : EditorWindow
{
    private int tab = 0;
    private readonly string[] tabs = { "⚡ 快速搭建", "🔧 维护修复", "❓ 帮助" };
    private Vector2 scrollPos;

    [MenuItem("Tower Defense/Setup Wizard %#T")]
    public static void ShowWindow()
    {
        var win = GetWindow<TowerDefenseSetupWizard>("TD Setup");
        win.minSize = new Vector2(380, 500);
    }

    private void OnGUI()
    {
        // ── 顶栏标题 ──
        var titleStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 18,
            alignment = TextAnchor.MiddleCenter,
            normal = { textColor = new Color(0.2f, 0.6f, 1f) }
        };
        GUILayout.Space(12);
        GUILayout.Label("🏰 Tower Defense 项目管理", titleStyle);
        GUILayout.Space(4);
        EditorGUI.DrawRect(EditorGUILayout.GetControlRect(false, 1), new Color(0.3f, 0.6f, 1f, 0.3f));
        GUILayout.Space(10);

        // ── 标签切换 ──
        var toolbarStyle = new GUIStyle(EditorStyles.toolbarButton)
        {
            fontSize = 13,
            fixedHeight = 32
        };
        tab = GUILayout.Toolbar(tab, tabs, toolbarStyle);
        GUILayout.Space(12);
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        switch (tab)
        {
            case 0: DrawQuickSetup(); break;
            case 1: DrawMaintenance(); break;
            case 2: DrawHelp(); break;
        }

        EditorGUILayout.EndScrollView();
    }

    // ──────────────────── 标签 0：快速搭建 ────────────────────

    private void DrawQuickSetup()
    {
        DrawSectionHeader("从零搭建项目 — 按顺序点击即可");

        DrawStepCard("1", "创建所有预制体", "生成塔、敌人、投射物的预制体并链接配置",
            () => { PrefabGen.All(); PrefabGen.LinkTowerConfigs(); }, Color.cyan);

        DrawStepCard("2", "创建所有配置资产", "生成 CostConfig / TowerConfig / EnemyConfig / 波次配置等",
            () => ConfigGen.CreateAll(), Color.cyan);

        DrawStepCard("3", "创建所有场景 + HUD", "生成 MainMenu / LevelSelect / 5 个关卡场景",
            () => SceneGen.CreateAll(), Color.cyan);

        GUILayout.Space(16);
        DrawDivider();
        GUILayout.Space(10);

        // ── 一键全自动 ──
        GUI.color = new Color(0.1f, 0.8f, 0.3f);
        if (GUILayout.Button("🚀 一键全自动创建 (1+2+3)", GUILayout.Height(48)))
        {
            PrefabGen.All(); PrefabGen.LinkTowerConfigs();
            ConfigGen.CreateAll();
            SceneGen.CreateAll();
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("=== 全自动创建完成! ===");
            EditorUtility.DisplayDialog("完成", "所有内容已创建!\n打开 Assets/Scenes/MainMenu 开始测试。", "OK");
        }
        GUI.color = Color.white;
    }

    // ──────────────────── 标签 1：维护修复 ────────────────────

    private void DrawMaintenance()
    {
        DrawSectionHeader("日常维护 — 代码变更后修复资产引用");

        DrawBox("📦 配置资产", () =>
        {
            DrawBtn("重建所有 TowerConfig（分支升级）", ConfigGen.ForceRecreateAllTowerConfigs);
            DrawBtn("重新生成波次配置", () => { ConfigGen.ClearAndRegenerateWaveConfigs(); AssetDatabase.SaveAssets(); });
            DrawBtn("分配攻击策略到 TowerConfig", ConfigGen.AssignStrategiesToTowerConfigs);
            DrawBtn("生成迷宫配置", ConfigGen.CreateMazeConfigs);
            DrawBtn("创建高级敌人配置", ConfigGen.MenuCreateAdvancedEnemyConfigs);
        });

        GUILayout.Space(8);

        DrawBox("🎨 预制体", () =>
        {
            DrawBtn("修复炮塔预制体（添加 TowerController）", PrefabGen.FixTowerPrefabs);
            DrawBtn("创建能力预制体", PrefabGen.CreateAbilityPrefabs);
            DrawBtn("重新链接投射物效果组件", PrefabGen.RelinkProjectileEffects);
            DrawBtn("链接 TowerConfig 到预制体", PrefabGen.LinkTowerConfigs);
            DrawBtn("修复炮塔射程指示器材质（粉色椭圆修复）", PrefabGen.FixAllRangeIndicatorMaterials);
            DrawBtn("修复中文文字显示（Import NotoSansSC）", PrefabGen.CreateChineseTMPFont);
        });

        GUILayout.Space(8);

        DrawBox("🗺️ 场景与迷宫", () =>
        {
            DrawBtn("修复场景 TowerPlacer（添加强化塔）", SceneGen.FixSceneTowerPlacer);
            DrawBtn("修复场景 BuildMenu（添加强化塔）", SceneGen.FixSceneBuildMenu);
            DrawBtn("重新生成所有场景", SceneGen.DeleteAndRegenerateAll);
            DrawBtn("重建迷宫 + 场景", () => { ConfigGen.CreateMazeConfigs(); SceneGen.DeleteAndRegenerateAll(); });
        });

        GUILayout.Space(8);

        DrawBox("🔗 引用修复", () =>
        {
            DrawBtn("补齐所有 WaveConfig enemyConfig 引用", ConfigGen.FixEnemyConfigReferences);
            DrawBtn("更新 LevelConfig 炮塔类型列表（添加 Ice/Buff/Tesla）", ConfigGen.FixLevelConfigTowerTypes);
        });

        GUILayout.Space(12);
        DrawDivider();
        GUILayout.Space(8);

        if (GUILayout.Button("✅ 验证所有预制体完整性", GUILayout.Height(26)))
            PrefabGen.ValidateAll();
    }

    // ──────────────────── 标签 2：帮助 ────────────────────

    private void DrawHelp()
    {
        DrawSectionHeader("快速指南");

        EditorGUILayout.HelpBox(
            "🏗️ 首次搭建项目\n" +
            "  ⚡ 快速搭建 → 一键全自动创建\n" +
            "  然后打开 Assets/Scenes/MainMenu 按 Play ▶\n\n" +
            "🔧 修改代码后\n" +
            "  🔧 维护修复 → 按需点击修复按钮\n\n" +
            "🎯 自定义炮塔分支升级\n" +
            "  打开 Configs/Towers/ 下的 TowerConfig.asset\n" +
            "  展开 upgradeTree，把某级 branches 的 Size 改为 2\n" +
            "  填写第二个分支的名称和属性\n\n" +
            "⌨️ 游戏内快捷键\n" +
            "  1-4 = 选择炮塔     B = 建造\n" +
            "  Right-click = 取消   Space = 下一波\n" +
            "  Tab = 切换速度（1x→2x→4x）",
            MessageType.Info);

        GUILayout.Space(12);
        if (GUILayout.Button("✅ 验证所有预制体", GUILayout.Height(26)))
            PrefabGen.ValidateAll();
    }

    // ──────────────────── UI 辅助方法 ────────────────────

    private void DrawSectionHeader(string text)
    {
        var style = new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 13,
            normal = { textColor = new Color(0.8f, 0.9f, 1f) }
        };
        GUILayout.Label(text, style);
        GUILayout.Space(10);
    }

    private void DrawDivider()
    {
        EditorGUI.DrawRect(EditorGUILayout.GetControlRect(false, 1), new Color(0.5f, 0.5f, 0.5f, 0.3f));
    }

    private void DrawBox(string title, System.Action content)
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);

        var titleStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 13,
            normal = { textColor = new Color(0.6f, 0.8f, 1f) }
        };
        GUILayout.Label(title, titleStyle);
        GUILayout.Space(4);

        content();

        GUILayout.Space(2);
        EditorGUILayout.EndVertical();
    }

    private void DrawBtn(string label, System.Action action)
    {
        if (GUILayout.Button(label, GUILayout.Height(24)))
            action();
    }

    private void DrawStepCard(string step, string title, string desc, System.Action action, Color accent)
    {
        // 背景
        var bgColor = new Color(accent.r * 0.15f, accent.g * 0.15f, accent.b * 0.15f, 0.2f);
        var rect = EditorGUILayout.BeginVertical();
        EditorGUI.DrawRect(new Rect(rect.x - 2, rect.y, rect.width + 4, 1000), bgColor);
        GUILayout.Space(4);

        // 标题行
        GUILayout.BeginHorizontal();
        var stepStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 20,
            normal = { textColor = accent }
        };
        GUILayout.Label(step, stepStyle, GUILayout.Width(30));

        var titleStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 13,
            normal = { textColor = Color.white }
        };
        GUILayout.Label(title, titleStyle);
        GUILayout.EndHorizontal();

        // 描述
        var descStyle = new GUIStyle(EditorStyles.miniLabel)
        {
            normal = { textColor = new Color(0.7f, 0.7f, 0.8f) },
            fontSize = 11
        };
        GUILayout.Label(desc, descStyle);
        GUILayout.Space(4);

        // 按钮
        GUI.color = accent * 0.8f + Color.white * 0.2f;
        if (GUILayout.Button($"▶ 执行：{title}", GUILayout.Height(26)))
            action();
        GUI.color = Color.white;
        GUILayout.Space(4);

        EditorGUILayout.EndVertical();
        GUILayout.Space(6);
        }
}

}
