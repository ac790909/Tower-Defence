using UnityEngine;
using UnityEditor;
using TowerDefense.Level;
using TowerDefense.Enemy;

public static class CreateAllTestWaves
{
    private const string WaveDir = "Assets/Configs/Waves";

    // ── 敌人 Config 加载 ──
    private static EnemyConfig LoadEnemy(string name)
        => AssetDatabase.LoadAssetAtPath<EnemyConfig>($"Assets/Configs/Enemies/Enemy_{name}.asset");

    // ── 单组波次创建助手 ──
    private static WaveConfig MakeWave(string waveName, (string enemy, int count, float interval)[] groups)
    {
        var w = ScriptableObject.CreateInstance<WaveConfig>();
        w.waveName = waveName;
        w.waveBonus = 50;
        w.enemyGroups = new EnemyGroup[groups.Length];
        for (int i = 0; i < groups.Length; i++)
        {
            var (enemy, count, interval) = groups[i];
            w.enemyGroups[i] = new EnemyGroup
            {
                enemyConfig = LoadEnemy(enemy),
                count = count,
                spawnInterval = interval,
                delayBeforeGroup = i == 0 ? 1f : 0f, // 第1组延迟1s启动，后续紧跟
                spawnPointIndex = 0
            };
        }
        return w;
    }

    // ── 删除旧资产 ──
    private static void DeleteOld(string prefix)
    {
        foreach (var s in new[] { $"{prefix}Wave1", $"{prefix}Wave2", $"{prefix}Wave3" })
        {
            string p = $"{WaveDir}/{s}.asset";
            AssetDatabase.DeleteAsset(p);
        }
    }

    // ── 单个波次资产保存 ──
    private static void SaveWave(WaveConfig w, string assetName)
        => AssetDatabase.CreateAsset(w, $"{WaveDir}/{assetName}.asset");

    // ════════════════════════════════════════
    //  箭塔 (Arrow) — SingleShotAttack
    // ════════════════════════════════════════
    private static void CreateArrowWaves()
    {
        DeleteOld("L6_Arrow");
        SaveWave(MakeWave("[Arrow Lv.1] Basic x5", new[] { ("Basic", 5, 0.3f) }), "L6_ArrowWave1");
        SaveWave(MakeWave("[Arrow Lv.2] Stealth x3", new[] { ("Stealth", 3, 0.5f) }), "L6_ArrowWave2");
        SaveWave(MakeWave("[Arrow Lv.3] Pierce: Fast x6", new[] { ("Fast", 6, 0.2f) }), "L6_ArrowWave3");
        Debug.Log("  Arrow: 3 waves created");
    }

    // ════════════════════════════════════════
    //  冰霜塔 (Ice) — SingleShotAttack, Frost
    // ════════════════════════════════════════
    private static void CreateIceWaves()
    {
        DeleteOld("L6_Ice");
        SaveWave(MakeWave("[Ice Lv.1] Heavy x3", new[] { ("Heavy", 3, 0.5f) }), "L6_IceWave1");
        SaveWave(MakeWave("[Ice Lv.2] Heavy x3", new[] { ("Heavy", 3, 0.5f) }), "L6_IceWave2");
        SaveWave(MakeWave("[Ice Lv.3] Armored x3", new[] { ("Armored", 3, 0.5f) }), "L6_IceWave3");
        Debug.Log("  Ice: 3 waves created");
    }

    // ════════════════════════════════════════
    //  魔法塔 (Magic) — ChainAttack, Magic
    // ════════════════════════════════════════
    private static void CreateMagicWaves()
    {
        DeleteOld("L6_Magic");
        SaveWave(MakeWave("[Magic Lv.1] Basic x6", new[] { ("Basic", 6, 0.3f) }), "L6_MagicWave1");
        SaveWave(MakeWave("[Magic Lv.2] AntiHeal: Regen x2+Heavy x1",
            new[] { ("Regen", 2, 0.5f), ("Heavy", 1, 0f) }), "L6_MagicWave2");
        SaveWave(MakeWave("[Magic Lv.3] Reveal: Stealth x2+Basic x2",
            new[] { ("Stealth", 2, 0.5f), ("Basic", 2, 0f) }), "L6_MagicWave3");
        Debug.Log("  Magic: 3 waves created");
    }

    // ════════════════════════════════════════
    //  狙击塔 (Sniper) — SingleShotAttack, Physical
    // ════════════════════════════════════════
    private static void CreateSniperWaves()
    {
        DeleteOld("L6_Sniper");
        SaveWave(MakeWave("[Sniper Lv.1] Heavy x4", new[] { ("Heavy", 4, 0.5f) }), "L6_SniperWave1");
        SaveWave(MakeWave("[Sniper Lv.2] Pierce: Armored x2+Fast x2",
            new[] { ("Armored", 2, 0.5f), ("Fast", 2, 0f) }), "L6_SniperWave2");
        SaveWave(MakeWave("[Sniper Lv.3] SuperPierce: Basic x8",
            new[] { ("Basic", 8, 0.2f) }), "L6_SniperWave3");
        Debug.Log("  Sniper: 3 waves created");
    }

    // ════════════════════════════════════════
    //  特斯拉 (Tesla) — ChainAttack, Magic
    // ════════════════════════════════════════
    private static void CreateTeslaWaves()
    {
        DeleteOld("L6_Tesla");
        SaveWave(MakeWave("[Tesla Lv.1] Basic x6", new[] { ("Basic", 6, 0.3f) }), "L6_TeslaWave1");
        SaveWave(MakeWave("[Tesla Lv.2] Armored x3", new[] { ("Armored", 3, 0.5f) }), "L6_TeslaWave2");
        SaveWave(MakeWave("[Tesla Lv.3] Basic x8", new[] { ("Basic", 8, 0.2f) }), "L6_TeslaWave3");
        Debug.Log("  Tesla: 3 waves created");
    }

    // ════════════════════════════════════════
    //  增益塔 (Buff) — SupportBuffAttack（辅助）
    // ════════════════════════════════════════
    private static void CreateBuffWaves()
    {
        DeleteOld("L6_Buff");
        SaveWave(MakeWave("[Buff Lv.1] Basic x3+Fast x3",
            new[] { ("Basic", 3, 0.3f), ("Fast", 3, 0f) }), "L6_BuffWave1");
        SaveWave(MakeWave("[Buff Lv.2] Fast x5", new[] { ("Fast", 5, 0.3f) }), "L6_BuffWave2");
        SaveWave(MakeWave("[Buff Lv.3] Basic x8", new[] { ("Basic", 8, 0.2f) }), "L6_BuffWave3");
        Debug.Log("  Buff: 3 waves created");
    }

    // ── 保留的加农炮波次 ──
    private static void CreateCannonWaves()
    {
        foreach (var s in new[] { "L6_CannonWave1", "L6_CannonWave2", "L6_CannonWave3", "L6_CannonFullTest" })
        {
            string p = $"{WaveDir}/{s}.asset";
            AssetDatabase.DeleteAsset(p);
        }

        var heavy = LoadEnemy("Heavy");
        var armored = LoadEnemy("Armored");
        var flying = LoadEnemy("Flying");

        var w1 = MakeWave("[Cannon Lv.1] Heavy x6", new[] { ("Heavy", 6, 0.2f) });
        SaveWave(w1, "L6_CannonWave1");

        var w2 = MakeWave("[Cannon Lv.2] Armored x3", new[] { ("Armored", 3, 0.3f) });
        SaveWave(w2, "L6_CannonWave2");

        var w3 = MakeWave("[Cannon Lv.3] Flying x5", new[] { ("Flying", 5, 0.2f) });
        SaveWave(w3, "L6_CannonWave3");
        Debug.Log("  Cannon: 3 waves re-created");
    }

    // ════════════════════════════════════════
    //  菜单入口
    // ════════════════════════════════════════

    [MenuItem("Tower Defense/Waves/Create All Test Waves")]
    public static void CreateAll()
    {
        Debug.Log("=== Creating all test waves ===");
        CreateArrowWaves();
        CreateIceWaves();
        CreateMagicWaves();
        CreateSniperWaves();
        CreateTeslaWaves();
        CreateBuffWaves();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("=== Done! 18 wave assets created. Use Tower Defense/Waves/Link [Tower] to Level 6 to link. ===");
    }

    [MenuItem("Tower Defense/Waves/Create Cannon Test Waves")]
    public static void CreateCannonOnly()
    {
        CreateCannonWaves();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Cannon waves re-created.");
    }

    // ════════════════════════════════════════
    //  链接到 Level_6（一键全链接）
    // ════════════════════════════════════════

    private static void LinkTowerToLevel6(string tower, string[] waves)
    {
        string levelPath = "Assets/Configs/Levels/Level_6_Config.asset";
        var lc = AssetDatabase.LoadAssetAtPath<LevelConfig>(levelPath);
        if (lc == null) { Debug.LogError($"Level config not found at {levelPath}"); return; }

        var list = new System.Collections.Generic.List<WaveConfig>();
        foreach (var w in waves)
        {
            var wc = AssetDatabase.LoadAssetAtPath<WaveConfig>($"{WaveDir}/{w}.asset");
            if (wc != null) list.Add(wc);
            else Debug.LogWarning($"Wave not found: {w}");
        }

        if (list.Count == 0) { Debug.LogError("No waves found!"); return; }

        var so = new SerializedObject(lc);
        var arr = so.FindProperty("waves");
        arr.arraySize = list.Count;
        for (int i = 0; i < list.Count; i++)
            arr.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(lc);
        AssetDatabase.SaveAssets();
        Debug.Log($"Linked {list.Count} waves ({tower}) to Level_6");
    }

    [MenuItem("Tower Defense/Waves/Link Cannon to Level 6")]
    public static void LinkCannon() => LinkTowerToLevel6("Cannon", new[] { "L6_CannonWave1", "L6_CannonWave2", "L6_CannonWave3" });

    [MenuItem("Tower Defense/Waves/Link Arrow to Level 6")]
    public static void LinkArrow() => LinkTowerToLevel6("Arrow", new[] { "L6_ArrowWave1", "L6_ArrowWave2", "L6_ArrowWave3" });

    [MenuItem("Tower Defense/Waves/Link Ice to Level 6")]
    public static void LinkIce() => LinkTowerToLevel6("Ice", new[] { "L6_IceWave1", "L6_IceWave2", "L6_IceWave3" });

    [MenuItem("Tower Defense/Waves/Link Magic to Level 6")]
    public static void LinkMagic() => LinkTowerToLevel6("Magic", new[] { "L6_MagicWave1", "L6_MagicWave2", "L6_MagicWave3" });

    [MenuItem("Tower Defense/Waves/Link Sniper to Level 6")]
    public static void LinkSniper() => LinkTowerToLevel6("Sniper", new[] { "L6_SniperWave1", "L6_SniperWave2", "L6_SniperWave3" });

    [MenuItem("Tower Defense/Waves/Link Tesla to Level 6")]
    public static void LinkTesla() => LinkTowerToLevel6("Tesla", new[] { "L6_TeslaWave1", "L6_TeslaWave2", "L6_TeslaWave3" });

    [MenuItem("Tower Defense/Waves/Link Buff to Level 6")]
    public static void LinkBuff() => LinkTowerToLevel6("Buff", new[] { "L6_BuffWave1", "L6_BuffWave2", "L6_BuffWave3" });
}
