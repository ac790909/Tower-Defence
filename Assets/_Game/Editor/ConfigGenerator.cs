using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using TowerDefense.Economy;
using TowerDefense.Tower;
using TowerDefense.Level;

public static class ConfigGen
{
    private static string path = "Assets/Configs";

    public static void CreateAll()
    {
        CreateCostConfig();
        CreateTowerConfigs();
        CreateLevelConfigs();
        CreateWaveConfigs();
        LinkWavesToLevels();
        AssetDatabase.SaveAssets();
        Debug.Log("All configs created.");
    }

    public static void CreateCostConfig()
    {
        EnsureFolder(path);
        var existing = AssetDatabase.LoadAssetAtPath<CostConfig>($"{path}/CostConfig.asset");
        if (existing != null) return;

        var c = ScriptableObject.CreateInstance<CostConfig>();
        c.arrowTowerCost = 50; c.cannonTowerCost = 80; c.magicTowerCost = 60; c.sniperTowerCost = 120;
        c.upgradeCosts = new int[] { 80, 150, 250 }; c.sellRefundRate = 0.6f;
        c.basicEnemyReward = 10; c.fastEnemyReward = 15; c.heavyEnemyReward = 25;
        c.flyingEnemyReward = 20; c.bossEnemyReward = 150;
        c.waveCompletionBonus = 50; c.levelCompletionBonus = 200;
        AssetDatabase.CreateAsset(c, $"{path}/CostConfig.asset");
        Debug.Log("Created CostConfig");
    }

    public static void CreateTowerConfigs()
    {
        EnsureFolder(path);
        var data = new[] {
            ("Arrow", "Arrow Tower", "Fast single-target", 25, 1.5f, 8f, 25f),
            ("Cannon", "Cannon Tower", "AOE splash damage", 50, 0.6f, 7f, 15f),
            ("Magic", "Magic Tower", "Slows enemies", 20, 0.8f, 9f, 20f),
            ("Sniper", "Sniper Tower", "Long-range pierce", 80, 0.4f, 14f, 40f),
        };
        foreach (var (type, name, desc, dmg, rate, range, speed) in data)
        {
            string p = $"{path}/{type}TowerConfig.asset";
            if (AssetDatabase.LoadAssetAtPath<TowerConfig>(p) != null) continue;
            var tc = ScriptableObject.CreateInstance<TowerConfig>();
            tc.towerName = name; tc.towerType = type; tc.description = desc;
            tc.levelStats = new TowerConfig.TowerLevelStats[3];
            for (int i = 0; i < 3; i++)
            {
                float m = 1f + i * 0.5f;
                tc.levelStats[i] = new TowerConfig.TowerLevelStats {
                    damage = Mathf.RoundToInt(dmg * m), fireRate = rate + i * 0.1f,
                    range = range + i * 1f, projectileSpeed = speed,
                    splashDamage = type == "Cannon", splashRadius = type == "Cannon" ? 3f : 0f,
                    slowEffect = type == "Magic", slowAmount = type == "Magic" ? 0.5f : 0f,
                    slowDuration = type == "Magic" ? 2f : 0f,
                    pierce = type == "Sniper", maxPierceCount = type == "Sniper" ? 2 + i : 0,
                    modelScale = 1f + i * 0.15f
                };
            }
            AssetDatabase.CreateAsset(tc, p);
            Debug.Log($"Created {type}TowerConfig");
        }
    }

    public static void CreateLevelConfigs()
    {
        EnsureFolder(path);
        var data = new[] {
            (1, "Grassland", "Learn the basics", 200, 20, new[]{"Arrow","Cannon"}, true, 3),
            (2, "Desert", "S-shaped path", 250, 20, new[]{"Arrow","Cannon","Magic"}, false, 5),
            (3, "Forest", "Split path", 300, 20, new[]{"Arrow","Cannon","Magic","Sniper"}, false, 7),
            (4, "Snow Mountain", "Winding + Boss", 350, 20, new[]{"Arrow","Cannon","Magic","Sniper"}, false, 8),
            (5, "Volcano", "Final challenge", 400, 20, new[]{"Arrow","Cannon","Magic","Sniper"}, false, 10),
        };
        foreach (var (idx, name, desc, gold, lives, towers, tut, waves) in data)
        {
            string p = $"{path}/Level_{idx}_Config.asset";
            if (AssetDatabase.LoadAssetAtPath<LevelConfig>(p) != null) continue;
            var lc = ScriptableObject.CreateInstance<LevelConfig>();
           lc.levelName = name; lc.sceneName = $"Level_{idx}"; lc.description = desc;
            lc.levelIndex = idx;
           lc.startGold = gold; lc.baseLives = lives; lc.availableTowerTypes = towers;
            lc.hasTutorial = tut; lc.previousLevelIndex = idx > 1 ? idx - 1 : -1;
            lc.starsOneLivesRemaining = 1; lc.starsTwoLivesRemaining = 10; lc.starsThreeLivesRemaining = 15;
            lc.waves = new WaveConfig[waves];
            AssetDatabase.CreateAsset(lc, p);
        }
    }

    public static void CreateWaveConfigs()
    {
        string wp = path + "/Waves"; EnsureFolder(wp);
        var data = new[] {
            // Level 1: Grassland — Basic with a few Fast
            (1,1,"Wave 1",50,3,"Basic","Basic","Basic", 5,1f),
            (1,2,"Wave 2",75,3,"Basic","Fast","Basic", 6,0.8f),
            (1,3,"Wave 3",100,4,"Basic","Fast","Heavy", 8,0.7f),
            // Level 2: Desert — introduce Flying
            (2,1,"Wave 1",50,3,"Basic","Fast","Basic", 6,0.8f),
            (2,2,"Wave 2",75,3,"Fast","Heavy","Fast", 8,0.7f),
            (2,3,"Wave 3",100,3,"Fast","Heavy","Heavy", 10,0.6f),
            (2,4,"Wave 4",125,4,"Fast","Heavy","Flying", 12,0.5f),
            (2,5,"Wave 5",150,3,"Fast","Flying","Heavy", 10,0.5f),
            // Level 3: Forest — mixed
            (3,1,"Wave 1",50,3,"Basic","Fast","Basic", 7,0.8f),
            (3,2,"Wave 2",75,3,"Fast","Flying","Fast", 9,0.7f),
            (3,3,"Wave 3",100,4,"Basic","Fast","Heavy", 10,0.6f),
            (3,4,"Wave 4",125,4,"Fast","Heavy","Flying", 10,0.6f),
            (3,5,"Wave 5",150,4,"Heavy","Flying","Fast", 12,0.5f),
            (3,6,"Wave 6",175,4,"Flying","Heavy","Flying", 14,0.5f),
            (3,7,"Wave 7",200,3,"Heavy","Flying","Boss", 12,0.4f),
            // Level 4: Snow Mountain — heavy + boss
            (4,1,"Wave 1",50,3,"Basic","Fast","Basic", 8,0.7f),
            (4,2,"Wave 2",75,3,"Fast","Flying","Fast", 10,0.6f),
            (4,3,"Wave 3",100,4,"Basic","Fast","Heavy", 10,0.6f),
            (4,4,"Wave 4",125,4,"Fast","Heavy","Flying", 12,0.5f),
            (4,5,"Wave 5",150,4,"Heavy","Flying","Heavy", 14,0.5f),
            (4,6,"Wave 6",175,4,"Flying","Heavy","Flying", 14,0.5f),
            (4,7,"Wave 7",200,4,"Heavy","Flying","Fast", 16,0.4f),
            (4,8,"Boss Wave",300,2,"Heavy","Boss","Basic", 6,0.4f),
            // Level 5: Volcano — all types
            (5,1,"Wave 1",50,3,"Fast","Basic","Fast", 8,0.7f),
            (5,2,"Wave 2",75,4,"Fast","Flying","Basic", 10,0.6f),
            (5,3,"Wave 3",100,4,"Basic","Fast","Heavy", 12,0.6f),
            (5,4,"Wave 4",125,4,"Fast","Heavy","Flying", 12,0.5f),
            (5,5,"Wave 5",150,4,"Heavy","Flying","Heavy", 14,0.5f),
            (5,6,"Wave 6",175,4,"Flying","Heavy","Fast", 14,0.5f),
            (5,7,"Wave 7",200,4,"Heavy","Flying","Fast", 16,0.4f),
            (5,8,"Wave 8",225,4,"Flying","Heavy","Fast", 16,0.4f),
            (5,9,"Wave 9",250,3,"Heavy","Flying","Boss", 14,0.3f),
            (5,10,"Boss Wave",400,2,"Boss","Heavy","Basic", 4,0.3f),
        };
        foreach (var (lvl, wnum, wname, bonus, groups, t0, t1, t2, count, interval) in data)
        {
            string p = $"{wp}/L{lvl}_Wave{wnum}.asset";
            if (AssetDatabase.LoadAssetAtPath<WaveConfig>(p) != null) continue;
            var w = ScriptableObject.CreateInstance<WaveConfig>();
            w.waveName = wname; w.waveBonus = bonus;
            w.enemyGroups = new EnemyGroup[groups];
            for (int i = 0; i < groups; i++)
            {
                var typeStr = i switch { 0 => t0, 1 => t1, 2 => t2, _ => "Basic" };
                var enemyType = ParseEnemyType(typeStr);
                w.enemyGroups[i] = new EnemyGroup {
                    count = count,
                    spawnInterval = interval,
                    delayBeforeGroup = 1f,
                    enemyType = enemyType,
                    enemyPrefab = GetEnemyPrefab(enemyType)
                };
            }
            AssetDatabase.CreateAsset(w, p);
        }
    }

    private static EnemyType ParseEnemyType(string t) => t switch
    {
        "Fast" => EnemyType.Fast,
        "Heavy" => EnemyType.Heavy,
        "Flying" => EnemyType.Flying,
        "Boss" => EnemyType.Boss,
        _ => EnemyType.Basic
    };

    private static GameObject GetEnemyPrefab(EnemyType type)
    {
        string prefabName = type switch
        {
            EnemyType.Fast => "Enemy_Fast",
            EnemyType.Heavy => "Enemy_Heavy",
            EnemyType.Flying => "Enemy_Flying",
            EnemyType.Boss => "Enemy_Boss",
            _ => "Enemy_Basic"
        };
        return AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Prefabs/{prefabName}.prefab");
    }

    public static void LinkWavesToLevels()
    {
        int[] counts = { 0, 3, 5, 7, 8, 10 };
        for (int lvl = 1; lvl <= 5; lvl++)
        {
            var lc = AssetDatabase.LoadAssetAtPath<LevelConfig>($"{path}/Level_{lvl}_Config.asset");
            if (lc == null) continue;
            var list = new List<WaveConfig>();
            for (int w = 1; w <= counts[lvl]; w++)
            {
                var wc = AssetDatabase.LoadAssetAtPath<WaveConfig>($"{path}/Waves/L{lvl}_Wave{w}.asset");
                if (wc != null) list.Add(wc);
            }
            if (list.Count > 0) { lc.waves = list.ToArray(); EditorUtility.SetDirty(lc); }
        }
    }

    public static void LinkEnemyPrefabs()
    {
        var wavePath = path + "/Waves";
        if (!AssetDatabase.IsValidFolder(wavePath)) return;
        var guids = AssetDatabase.FindAssets("t:WaveConfig", new[] { wavePath });
        foreach (var guid in guids)
        {
            var w = AssetDatabase.LoadAssetAtPath<WaveConfig>(AssetDatabase.GUIDToAssetPath(guid));
            if (w == null || w.enemyGroups == null) continue;
            bool dirty = false;
            for (int i = 0; i < w.enemyGroups.Length; i++)
            {
                var prefab = GetEnemyPrefab(w.enemyGroups[i].enemyType);
                if (prefab != null && w.enemyGroups[i].enemyPrefab != prefab)
                {
                    w.enemyGroups[i].enemyPrefab = prefab;
                    dirty = true;
                }
            }
            if (dirty) EditorUtility.SetDirty(w);
        }
    }

    private static void EnsureFolder(string p)
    {
        if (!AssetDatabase.IsValidFolder(p))
        {
            var parent = Path.GetDirectoryName(p).Replace("\\", "/");
            var name = Path.GetFileName(p);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
