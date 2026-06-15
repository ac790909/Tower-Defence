using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using TowerDefense.Economy;
using TowerDefense.Tower;
using TowerDefense.Level;
using TowerDefense.Enemy;
using TowerDefense.Core;

namespace TowerDefense.Editor
{
public static class ConfigGen
{
    private static string path = "Assets/Configs";
    private static string towerPath => path + "/Towers";

    public static void CreateAll()
    {
        CreateCostConfig();
        CreateAttackStrategies();   // 创建攻击策略 SO 资产（供 TowerConfig 引用）
        CreateTowerConfigs();       // 创建全部 7 种炮塔配置（含 Ice/Buff/Tesla）
        CreateEnemyConfigs();       // 先创建敌人配置
        CreateLevelConfigs();
        ClearAndRegenerateWaveConfigs(); // 清理旧波次配置并重新生成（序列化格式已变更）
        LinkWavesToLevels();
        AssignStrategiesToTowerConfigs(); // 为已存在的 TowerConfig 分配策略（安全重做）
        AssetDatabase.SaveAssets();
        Debug.Log("All configs created.");
    }

    /// <summary>
    /// 一键清理所有旧波次配置并重新生成（用于 EnemyGroup 序列化格式变更后的迁移）。
    /// </summary>
    public static void RegenerateAllWaveConfigs()
    {
        ClearAndRegenerateWaveConfigs();
        AssetDatabase.SaveAssets();
        Debug.Log("All wave configs regenerated.");
    }

    public static void MenuCreateAdvancedEnemyConfigs()
    {
        CreateAdvancedEnemyConfigs();
        AssetDatabase.SaveAssets();
        Debug.Log("Advanced enemy configs created.");
    }

    public static void ClearAndRegenerateWaveConfigs()
    {
        string wp = path + "/Waves";
        if (AssetDatabase.IsValidFolder(wp))
        {
            var guids = AssetDatabase.FindAssets("t:WaveConfig", new[] { wp });
            foreach (var guid in guids)
            {
                var assetPath = AssetDatabase.GUIDToAssetPath(guid);
                AssetDatabase.DeleteAsset(assetPath);
                Debug.Log($"[ConfigGen] Deleted old wave config: {assetPath}");
            }
        }
        CreateWaveConfigs();
    }

    public static void CreateCostConfig()
    {
        string ecoPath = path + "/Economy";
        EnsureFolder(ecoPath);
        var existing = AssetDatabase.LoadAssetAtPath<CostConfig>($"{ecoPath}/CostConfig.asset");
        if (existing != null) return;

        var c = ScriptableObject.CreateInstance<CostConfig>();
        c.sellRefundRate = 0.6f;
        c.levelCompletionBonus = 200;
        AssetDatabase.CreateAsset(c, $"{ecoPath}/CostConfig.asset");
        Debug.Log("Created CostConfig in Economy/");
    }

    /// <summary>
    /// 创建攻击策略 SO 资产（SingleShotAttack, AoeAttack, ChainAttack, SupportBuffAttack）。
    /// 供 TowerConfig 的 attackStrategy 字段引用。
    /// </summary>
    public static void CreateAttackStrategies()
    {
        string strategyPath = path + "/Strategies";
        EnsureFolder(strategyPath);

        // SingleShotAttack — 默认策略，兼容所有现有炮塔
        string ssPath = $"{strategyPath}/SingleShotAttack.asset";
        if (AssetDatabase.LoadAssetAtPath<TowerDefense.Tower.Attack.SingleShotAttack>(ssPath) == null)
        {
            var ss = ScriptableObject.CreateInstance<TowerDefense.Tower.Attack.SingleShotAttack>();
            ss.strategyName = "单点追踪";
            AssetDatabase.CreateAsset(ss, ssPath);
            Debug.Log($"Created SingleShotAttack strategy");
        }

        // ChainAttack — 链式闪电
        string chainPath = $"{strategyPath}/ChainAttack.asset";
        if (AssetDatabase.LoadAssetAtPath<TowerDefense.Tower.Attack.ChainAttack>(chainPath) == null)
        {
            var chain = ScriptableObject.CreateInstance<TowerDefense.Tower.Attack.ChainAttack>();
            chain.strategyName = "链式闪电";
            AssetDatabase.CreateAsset(chain, chainPath);
            Debug.Log($"Created ChainAttack strategy");
        }

        // SupportBuffAttack — 增益辅助
        string buffPath = $"{strategyPath}/SupportBuffAttack.asset";
        if (AssetDatabase.LoadAssetAtPath<TowerDefense.Tower.Attack.SupportBuffAttack>(buffPath) == null)
        {
            var buff = ScriptableObject.CreateInstance<TowerDefense.Tower.Attack.SupportBuffAttack>();
            buff.strategyName = "增益辅助";
            AssetDatabase.CreateAsset(buff, buffPath);
            Debug.Log($"Created SupportBuffAttack strategy");
        }
    }

    /// <summary>
    /// 为所有 TowerConfig 资产分配攻击策略、瞄准模式和投射物预制体引用。
    /// 可安全重复执行（覆盖现有引用）。
    /// </summary>
    public static void AssignStrategiesToTowerConfigs()
    {
        string strategyPath = path + "/Strategies";
        var singleShot = AssetDatabase.LoadAssetAtPath<TowerDefense.Tower.Attack.SingleShotAttack>(
            $"{strategyPath}/SingleShotAttack.asset"
        );

        if (singleShot == null)
        {
            Debug.LogWarning("[ConfigGen] SingleShotAttack not found, creating first...");
            CreateAttackStrategies();
            singleShot = AssetDatabase.LoadAssetAtPath<TowerDefense.Tower.Attack.SingleShotAttack>(
                $"{strategyPath}/SingleShotAttack.asset"
            );
            if (singleShot == null) return;
        }

        foreach (var type in new[] { "Arrow", "Cannon", "Magic", "Sniper" })
        {
            string p = $"{towerPath}/{type}TowerConfig.asset";
            var tc = AssetDatabase.LoadAssetAtPath<TowerConfig>(p);
            if (tc == null) continue;

            var so = new SerializedObject(tc);
            bool dirty = false;

            // 分配攻击策略
            var strategyProp = so.FindProperty("attackStrategy");
            if (strategyProp != null && strategyProp.objectReferenceValue == null)
            {
                strategyProp.objectReferenceValue = singleShot;
                dirty = true;
            }

            // 分配瞄准模式默认值
            var targetingProp = so.FindProperty("targetingMode");
            if (targetingProp != null && targetingProp.enumValueIndex == -1)
            {
                targetingProp.enumValueIndex = 0; // Nearest
                dirty = true;
            }

            // 分配投射物预制体引用
            var projProp = so.FindProperty("projectilePrefab");
            if (projProp != null && projProp.objectReferenceValue == null)
            {
                string projName = $"Projectile_{type}";
                var projPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Prefabs/{projName}.prefab");
                if (projPrefab != null)
                {
                    projProp.objectReferenceValue = projPrefab;
                    dirty = true;
                    Debug.Log($"  Linked projectile {projName} to {type}TowerConfig");
                }
                else
                {
                    Debug.LogWarning($"  Projectile prefab not found: Assets/Art/Prefabs/{projName}.prefab");
                }
            }

            if (dirty)
            {
                so.ApplyModifiedProperties();
                Debug.Log($"Assigned strategy + projectile to {type}TowerConfig");
            }
        }
    }

    /// <summary>
    /// 将所有位于 Configs/ 根目录的 TowerConfig 资产迁移到 Configs/Towers/ 子目录
    /// </summary>
    public static void ReorganizeTowerConfigs()
    {
        EnsureFolder(towerPath);
        string[] towerTypes = { "Arrow", "Cannon", "Magic", "Sniper", "Ice", "Buff", "Tesla" };

        foreach (var type in towerTypes)
        {
            string oldPath = $"{path}/{type}TowerConfig.asset";
            string newPath = $"{towerPath}/{type}TowerConfig.asset";

            var asset = AssetDatabase.LoadAssetAtPath<TowerConfig>(oldPath);
            if (asset != null && !AssetDatabase.LoadAssetAtPath<TowerConfig>(newPath))
            {
                AssetDatabase.MoveAsset(oldPath, newPath);
                Debug.Log($"Moved {oldPath} → {newPath}");
            }
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Tower configs reorganized.");
    }

    public static void ForceRecreateAllTowerConfigs()
    {
        EnsureFolder(towerPath);
        string[] towerTypes = { "Arrow", "Cannon", "Magic", "Sniper", "Ice", "Buff", "Tesla" };

        // 删除现有 TowerConfig 资产
        foreach (var type in towerTypes)
        {
            string p = $"{towerPath}/{type}TowerConfig.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TowerConfig>(p);
            if (existing != null)
            {
                AssetDatabase.DeleteAsset(p);
                Debug.Log($"Deleted {p}");
            }
            // 同时清理旧位置的
            string oldPath = $"{path}/{type}TowerConfig.asset";
            var oldExisting = AssetDatabase.LoadAssetAtPath<TowerConfig>(oldPath);
            if (oldExisting != null)
                AssetDatabase.DeleteAsset(oldPath);
        }

        AssetDatabase.Refresh();

        // 重新创建（所有 7 种塔包含完整分支升级）
        CreateTowerConfigs();
        AssignStrategiesToTowerConfigs();
        AssetDatabase.SaveAssets();
        Debug.Log("All TowerConfigs force-recreated.");
    }

    /// <summary>
    /// 创建一个 TowerConfig 资产并填充分支升级树。
    /// </summary>
    public static void CreateTowerConfigs()
    {
        EnsureFolder(path);
        EnsureFolder(towerPath);
        CreateAttackStrategies();
        var singleShot = AssetDatabase.LoadAssetAtPath<TowerDefense.Tower.Attack.SingleShotAttack>(
            $"{path}/Strategies/SingleShotAttack.asset");
        var chainAttack = AssetDatabase.LoadAssetAtPath<TowerDefense.Tower.Attack.ChainAttack>(
            $"{path}/Strategies/ChainAttack.asset");
        var buffAttack = AssetDatabase.LoadAssetAtPath<TowerDefense.Tower.Attack.SupportBuffAttack>(
            $"{path}/Strategies/SupportBuffAttack.asset");

        // ========== Arrow Tower ==========
        CreateTowerWithBranches("Arrow", "Arrow Tower", "Fast single-target", singleShot,
            new TowerBranchDef("速射", "攻速大幅提升", 80, new float[] { 25f, 1.8f, 8f, 25f, 0f, 0f, 0, 0f, 0f, 0f }),
            new TowerBranchDef("强弓", "伤害和射程提升", 80, new float[] { 37f, 1.5f, 10f, 25f, 0f, 0f, 0, 0f, 0f, 0f }),
            new TowerBranchDef("穿透箭", "极高攻速+穿透", 150, new float[] { 30f, 2.5f, 9f, 28f, 0f, 0f, 0, 0f, 0f, 3f }),
            new TowerBranchDef("狙击", "极高伤害+超远射程", 150, new float[] { 65f, 1.0f, 14f, 40f, 0f, 0f, 0, 0f, 0f, 0f }));

        // ========== Cannon Tower ==========
        CreateTowerWithBranches("Cannon", "Cannon Tower", "AOE splash damage", singleShot,
            new TowerBranchDef("爆破弹", "爆炸范围扩大", 100, new float[] { 50f, 0.5f, 7f, 15f, 1, 5f, 0, 0f, 0f, 0f }),
            new TowerBranchDef("速射炮", "装填速度加快", 100, new float[] { 40f, 0.9f, 8f, 15f, 1, 3f, 0, 0f, 0f, 0f }),
            new TowerBranchDef("燃烧弹", "溅射+灼烧减速", 180, new float[] { 70f, 0.7f, 8f, 15f, 1, 5f, 1, 0.4f, 3f, 0f }),
            new TowerBranchDef("加农炮", "伤害+范围最大化", 180, new float[] { 100f, 0.5f, 9f, 15f, 1, 6f, 0, 0f, 0f, 0f }));

        // ========== Magic Tower ==========
        CreateTowerWithBranches("Magic", "Magic Tower", "Chain lightning", chainAttack,
            new TowerBranchDef("闪电链", "弹射次数增加", 90, new float[] { 15f, 0.8f, 9f, 20f, 0, 0f, 0, 0f, 0f, 5f }),
            new TowerBranchDef("奥术冲击", "伤害大幅提升", 90, new float[] { 40f, 0.7f, 10f, 22f, 0, 0f, 0, 0f, 0f, 0f }),
            new TowerBranchDef("连锁闪电", "更多弹射+更高伤害", 170, new float[] { 35f, 0.8f, 10f, 20f, 0, 0f, 0, 0f, 0f, 8f }),
            new TowerBranchDef("秘法射线", "穿透伤害", 170, new float[] { 60f, 0.6f, 11f, 25f, 0, 0f, 0, 0f, 0f, 0f }));

        // ========== Sniper Tower ==========
        CreateTowerWithBranches("Sniper", "Sniper Tower", "Long-range pierce", singleShot,
            new TowerBranchDef("穿透弹", "穿透次数增加", 120, new float[] { 80f, 0.4f, 14f, 40f, 0, 0f, 1, 0f, 0f, 5f }),
            new TowerBranchDef("精准射击", "伤害+射程提升", 120, new float[] { 120f, 0.35f, 17f, 45f, 0, 0f, 0, 0f, 0f, 0f }),
            new TowerBranchDef("穿甲弹", "极高穿透+伤害", 220, new float[] { 150f, 0.4f, 15f, 45f, 0, 0f, 1, 0f, 0f, 8f }),
            new TowerBranchDef("瞄准镜", "超远射程+暴击", 220, new float[] { 200f, 0.3f, 22f, 50f, 0, 0f, 0, 0f, 0f, 0f }));

        // ========== Ice Tower ==========
        CreateTowerWithBranches("Ice", "Ice Tower", "Freezes enemies", singleShot,
            new TowerBranchDef("严寒", "减速效果增强", 70, new float[] { 5f, 0.8f, 8f, 20f, 0, 0f, 1, 0.9f, 3.5f, 0f }),
            new TowerBranchDef("冰刺", "伤害提升", 70, new float[] { 15f, 0.7f, 9f, 22f, 0, 0f, 1, 0.5f, 2f, 0f }),
            new TowerBranchDef("暴雪", "范围冰冻", 140, new float[] { 10f, 0.8f, 9f, 20f, 1, 4f, 1, 0.7f, 3f, 0f }),
            new TowerBranchDef("冰封", "极强减速+伤害", 140, new float[] { 25f, 0.6f, 10f, 22f, 0, 0f, 1, 0.95f, 4f, 0f }));

        // ========== Buff Tower ==========
        // splashRadius = 伤害倍率, slowAmount = 攻速倍率（用于无splash/slow的Buff塔承载增益数值）
        CreateTowerWithBranches("Buff", "Buff Tower", "Boosts nearby towers", buffAttack,
            new TowerBranchDef("强化", "增益效果增强", 100, new float[] { 0f, 1f, 7f, 0f, 0, 1.4f, 0, 1.2f, 0f, 0f }),
            new TowerBranchDef("范围", "增益范围扩大", 100, new float[] { 0f, 1f, 10f, 0f, 0, 1.2f, 0, 1.15f, 0f, 0f }),
            new TowerBranchDef("狂热", "极高攻速加成", 200, new float[] { 0f, 1f, 8f, 0f, 0, 1.2f, 0, 1.6f, 0f, 0f }),
            new TowerBranchDef("光辉", "全属性增益", 200, new float[] { 0f, 1f, 8f, 0f, 0, 1.35f, 0, 1.35f, 0f, 0f }));

        // ========== Tesla Tower ==========
        CreateTowerWithBranches("Tesla", "Tesla Tower", "Chain lightning", chainAttack,
            new TowerBranchDef("连锁", "弹射次数增加", 100, new float[] { 35f, 0.4f, 9f, 0f, 0, 0f, 0, 0f, 0f, 7f }),
            new TowerBranchDef("高压", "伤害大幅提升", 100, new float[] { 55f, 0.4f, 9f, 0f, 0, 0f, 0, 0f, 0f, 0f }),
            new TowerBranchDef("雷霆", "更多弹射+更高伤害", 200, new float[] { 60f, 0.5f, 10f, 0f, 0, 0f, 0, 0f, 0f, 10f }),
            new TowerBranchDef("高压电击", "极高伤害+弹射次数增加", 200, new float[] { 70f, 0.4f, 10f, 0f, 0, 0f, 0, 0f, 0f, 6f }));
    }

    /// <summary>
    /// 分支定义 — [伤害, 攻速, 射程, 弹速, splash, 溅射半径, slow, 减速量, 减速时长, 穿透次数]
    /// </summary>
    private struct TowerBranchDef
    {
        public string name, desc;
        public int cost;
        public float dmg, rate, range, spd;
        public bool splash; public float splashRadius;
        public bool slow; public float slowAmt, slowDur;
        public bool pierce; public int pierceCount;

        public TowerBranchDef(string name, string desc, int cost, float[] v)
        {
            this.name = name; this.desc = desc; this.cost = cost;
            dmg = v[0]; rate = v[1]; range = v[2]; spd = v[3];
            splash = v[4] > 0.5f; splashRadius = v[5];
            slow = v[6] > 0.5f; slowAmt = v[7]; slowDur = v[8];
            pierce = v[9] > 0.5f; pierceCount = (int)v[9];
        }
    }

    private static void CreateTowerWithBranches(string type, string name, string desc,
        TowerDefense.Tower.Attack.TowerAttackStrategy strategy,
        TowerBranchDef branch1_1, TowerBranchDef branch1_2,
        TowerBranchDef branch2_1, TowerBranchDef branch2_2)
    {
        string p = $"{towerPath}/{type}TowerConfig.asset";
        if (AssetDatabase.LoadAssetAtPath<TowerConfig>(p) != null) return;

        var tc = ScriptableObject.CreateInstance<TowerConfig>();
        tc.towerName = name; tc.towerType = type; tc.description = desc;
        tc.buildCost = type switch {
            "Arrow" => 50, "Cannon" => 80, "Magic" => 60, "Sniper" => 120,
            "Ice" => 70, "Buff" => 100, "Tesla" => 130, _ => 50
        };
        tc.attackStrategy = strategy;
        tc.targetingMode = TowerDefense.Tower.Targeting.TargetingMode.Nearest;

        // 链接投射物
        string projName = $"Projectile_{type}";
        tc.projectilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Prefabs/{projName}.prefab");
        // modelPrefab 留空 — Tower_Arrow.prefab 本身就包含完整渲染，不需要子模型
        // 注意：不要把 Tower_{type}.prefab 赋值到这里，它会触发 ApplyStats() → Instantiate → 无限递归
        tc.modelPrefab = null;

        // 升级树 — 2 次升级，每次 2 个分支
        tc.upgradeTree = new TowerConfig.UpgradeLevel[2];
        tc.upgradeTree[0] = new TowerConfig.UpgradeLevel
        {
            levelName = "Lv.1 → Lv.2",
            branches = new TowerConfig.UpgradeBranch[]
            {
                MakeBranch(branch1_1, 1.2f),
                MakeBranch(branch1_2, 1.5f)
            }
        };
        tc.upgradeTree[1] = new TowerConfig.UpgradeLevel
        {
            levelName = "Lv.2 → Lv.3",
            branches = new TowerConfig.UpgradeBranch[]
            {
                MakeBranch(branch2_1, 1.8f),
                MakeBranch(branch2_2, 2.0f)
            }
        };

        AssetDatabase.CreateAsset(tc, p);
        Debug.Log($"Created {type}TowerConfig with branching upgrades");
    }

    private static TowerConfig.UpgradeBranch MakeBranch(TowerBranchDef b, float scale)
    {
        return new TowerConfig.UpgradeBranch
        {
            branchName = b.name,
            description = b.desc,
            costOverride = b.cost,
            stats = new TowerConfig.TowerLevelStats
            {
                damage = Mathf.RoundToInt(b.dmg * (b.dmg > 0 ? 1f : 1f)),
                fireRate = b.rate,
                range = b.range,
                projectileSpeed = Mathf.Max(1, b.spd),
                splashDamage = b.splash,
                splashRadius = b.splashRadius,
                slowEffect = b.slow,
                slowAmount = b.slowAmt,
                slowDuration = b.slowDur,
                pierce = b.pierce,
                maxPierceCount = b.pierceCount,
                modelScale = scale
            }
        };
    }

    /// <summary>
    /// 创建 5 个 EnemyConfig 资产（Basic / Fast / Heavy / Flying / Boss）。
    /// 每个 Config 引用对应 Art 目录下的预制体。
    /// </summary>
    public static void CreateEnemyConfigs()
    {
        string enemyPath = path + "/Enemies";
        EnsureFolder(enemyPath);

        var configs = new (string name, EnemyArchetype arch, float speed, int hp, int reward, int dmgToBase, bool flying, float scale)[]
        {
            ("Enemy_Basic", EnemyArchetype.Basic, 3f, 100, 10, 1, false, 1f),
            ("Enemy_Fast", EnemyArchetype.Fast, 6f, 50, 15, 1, false, 1f),
            ("Enemy_Heavy", EnemyArchetype.Heavy, 1.5f, 300, 25, 1, false, 1.5f),
            ("Enemy_Flying", EnemyArchetype.Flying, 3.9f, 100, 20, 1, true, 1f),
            ("Enemy_Boss", EnemyArchetype.Boss, 1.8f, 1000, 150, 1, false, 2.5f),
        };

        foreach (var (name, arch, speed, hp, reward, dmg, flying, scale) in configs)
        {
            string p = $"{enemyPath}/{name}.asset";
            if (AssetDatabase.LoadAssetAtPath<EnemyConfig>(p) != null) continue;

            var ec = ScriptableObject.CreateInstance<EnemyConfig>();
            ec.enemyName = name;
            ec.archetype = arch;
            ec.baseMoveSpeed = speed;
            ec.baseMaxHealth = hp;
            ec.goldReward = reward;
            ec.damageToBase = dmg;
            ec.isFlying = flying;
            ec.flyHeight = 3f;
            ec.modelScale = Vector3.one * scale;

            // 引用对应预制体
            string prefabPath = $"Assets/Art/Prefabs/{name}.prefab";
            ec.modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (ec.modelPrefab == null)
                Debug.LogWarning($"[ConfigGen] Prefab not found: {prefabPath}");

            // 死亡特效
            string deathPrefabPath = "Assets/Art/Prefabs/Effects/Explosion.prefab";
            var deathPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(deathPrefabPath);
            if (deathPrefab != null)
                ec.deathEffectPrefab = deathPrefab;

            AssetDatabase.CreateAsset(ec, p);
            Debug.Log($"Created EnemyConfig: {p}");
        }
    }

    /// <summary>
    /// 创建 3 种新炮塔配置（IceTower / BuffTower / TeslaTower）。
    /// 使用新攻击策略和投射物预制体。
    /// </summary>
    public static void MenuRecreateAllTowerConfigs()
    {
        ForceRecreateAllTowerConfigs();
        AssetDatabase.SaveAssets();
        Debug.Log("All TowerConfigs recreated with branching upgrades.");
    }

    /// <summary>
    /// 创建高级敌人配置（Stealth / Healer / Armored / Regenerate 等）。
    /// 这些敌人使用基础敌人预制体 + 能力预制体的组合。
    /// </summary>
    public static void CreateAdvancedEnemyConfigs()
    {
        string enemyPath = path + "/Enemies";
        EnsureFolder(enemyPath);

        // 先确保能力预制体存在
        PrefabGen.CreateAbilityPrefabs();

        var advancedConfigs = new (string name, EnemyArchetype arch, float speed, int hp, int reward, string basePrefab, string[] abilities)[]
        {
            ("Enemy_Stealth", EnemyArchetype.Stealth, 3.5f, 80, 25, "Enemy_Basic",
                new[] { "Assets/Art/Prefabs/Abilities/Ability_Stealth.prefab" }),
            ("Enemy_Healer", EnemyArchetype.Healer, 2.8f, 120, 30, "Enemy_Basic",
                new[] { "Assets/Art/Prefabs/Abilities/Ability_Healer.prefab" }),
            ("Enemy_Armored", EnemyArchetype.Armored, 2.5f, 200, 30, "Enemy_Heavy",
                new[] { "Assets/Art/Prefabs/Abilities/Ability_Armored.prefab" }),
            ("Enemy_Regen", EnemyArchetype.Basic, 3f, 150, 20, "Enemy_Basic",
                new[] { "Assets/Art/Prefabs/Abilities/Ability_Regenerate.prefab" }),
        };

        foreach (var (name, arch, speed, hp, reward, basePrefabName, abilityPaths) in advancedConfigs)
        {
            string p = $"{enemyPath}/{name}.asset";
            if (AssetDatabase.LoadAssetAtPath<EnemyConfig>(p) != null) continue;

            var ec = ScriptableObject.CreateInstance<EnemyConfig>();
            ec.enemyName = name;
            ec.archetype = arch;
            ec.baseMoveSpeed = speed;
            ec.baseMaxHealth = hp;
            ec.goldReward = reward;
            ec.damageToBase = 1;
            ec.modelScale = Vector3.one;

            // 引用基础预制体
            string prefabPath = $"Assets/Art/Prefabs/{basePrefabName}.prefab";
            ec.modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (ec.modelPrefab == null)
                Debug.LogWarning($"[ConfigGen] Base prefab not found: {prefabPath}");

            // 引用能力预制体
            var abilityList = new System.Collections.Generic.List<GameObject>();
            foreach (var ap in abilityPaths)
            {
                var abilityPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ap);
                if (abilityPrefab != null)
                    abilityList.Add(abilityPrefab);
                else
                    Debug.LogWarning($"[ConfigGen] Ability prefab not found: {ap}");
            }
            if (abilityList.Count > 0)
                ec.abilityPrefabs = abilityList.ToArray();

            AssetDatabase.CreateAsset(ec, p);
            Debug.Log($"Created EnemyConfig: {p} with {abilityList.Count} abilities");
        }
    }

    /// <summary>
    /// 在 CreateAll 中包含高级敌人配置
    /// </summary>
    public static void CreateAllAdvanced()
    {
        CreateAdvancedEnemyConfigs();
        AssetDatabase.SaveAssets();
        Debug.Log("Advanced enemy configs created.");
    }

    public static void CreateLevelConfigs()
    {
        string levelPath = path + "/Levels";
        EnsureFolder(levelPath);
        var data = new[] {
            (1, "新兵训练营", "Learn the basics", 200, 20, new[]{"Arrow","Cannon"}, 3),
            (2, "空中威胁", "S-shaped path", 250, 20, new[]{"Arrow","Cannon","Magic"}, 5),
            (3, "钢铁防线", "Split path", 300, 20, new[]{"Arrow","Cannon","Magic","Sniper","Ice"}, 7),
            (4, "暗夜侵袭", "Winding + Boss", 350, 20, new[]{"Arrow","Cannon","Magic","Sniper","Ice","Buff"}, 8),
            (5, "终极试炼", "Final challenge", 400, 20, new[]{"Arrow","Cannon","Magic","Sniper","Ice","Buff","Tesla"}, 10),
            (6, "炮塔测试场", "炮塔逐个验证+升级能力测试", 9999, 99, new[]{"Arrow","Cannon","Magic","Sniper","Ice","Buff","Tesla"}, 5),
        };
        foreach (var (idx, name, desc, gold, lives, towers, waves) in data)
        {
            string p = $"{levelPath}/Level_{idx}_Config.asset";
            if (AssetDatabase.LoadAssetAtPath<LevelConfig>(p) != null) continue;
            var lc = ScriptableObject.CreateInstance<LevelConfig>();
           lc.levelName = name; lc.sceneName = $"Level_{idx}"; lc.description = desc;
            lc.levelIndex = idx;
           lc.startGold = gold; lc.baseLives = lives; lc.availableTowerTypes = towers;
            lc.previousLevelIndex = idx > 1 ? idx - 1 : -1;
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
            // Level 3: Forest — introduce Stealth + Healer
            (3,1,"Wave 1",50,3,"Basic","Fast","Basic", 7,0.8f),
            (3,2,"Wave 2",75,3,"Fast","Flying","Fast", 9,0.7f),
            (3,3,"Wave 3",100,4,"Basic","Fast","Heavy", 10,0.6f),
            (3,4,"Wave 4",125,4,"Fast","Stealth","Flying", 10,0.6f),
            (3,5,"Wave 5",150,4,"Heavy","Flying","Stealth", 12,0.5f),
            (3,6,"Wave 6",175,4,"Healer","Heavy","Flying", 14,0.5f),
            (3,7,"Wave 7",200,3,"Heavy","Flying","Boss", 12,0.4f),
            // Level 4: Snow Mountain — introduce Armored
            (4,1,"Wave 1",50,3,"Basic","Fast","Basic", 8,0.7f),
            (4,2,"Wave 2",75,3,"Fast","Stealth","Fast", 10,0.6f),
            (4,3,"Wave 3",100,4,"Basic","Healer","Heavy", 10,0.6f),
            (4,4,"Wave 4",125,4,"Fast","Armored","Flying", 12,0.5f),
            (4,5,"Wave 5",150,4,"Heavy","Armored","Stealth", 14,0.5f),
            (4,6,"Wave 6",175,4,"Flying","Healer","Heavy", 14,0.5f),
            (4,7,"Wave 7",200,4,"Armored","Stealth","Fast", 16,0.4f),
            (4,8,"Boss Wave",300,2,"Heavy","Boss","Basic", 6,0.4f),
            // Level 5: Volcano — all types including Regen
            (5,1,"Wave 1",50,3,"Fast","Basic","Fast", 8,0.7f),
            (5,2,"Wave 2",75,4,"Fast","Stealth","Basic", 10,0.6f),
            (5,3,"Wave 3",100,4,"Armored","Healer","Heavy", 10,0.6f),
            (5,4,"Wave 4",125,4,"Fast","Heavy","Flying", 12,0.5f),
            (5,5,"Wave 5",150,4,"Armored","Regen","Heavy", 12,0.5f),
            (5,6,"Wave 6",175,4,"Flying","Healer","Stealth", 14,0.5f),
            (5,7,"Wave 7",200,4,"Regen","Armored","Fast", 16,0.4f),
            (5,8,"Wave 8",225,4,"Stealth","Healer","Flying", 16,0.4f),
            (5,9,"Wave 9",250,3,"Armored","Regen","Boss", 14,0.3f),
            (5,10,"Boss Wave",400,2,"Boss","Heavy","Basic", 4,0.3f),
            // Level 6: 炮塔测试场 — 每种敌人2只，方便逐塔验证
            (6,1,"Test: Basic",100,1,"Basic","Basic","Basic", 3,1f),
            (6,2,"Test: Fast+Stealth",100,2,"Fast","Stealth","Fast", 3,1f),
            (6,3,"Test: Flying",100,1,"Flying","Flying","Flying", 3,1f),
            (6,4,"Test: Armored+Boss",200,2,"Armored","Boss","Armored", 2,1f),
            (6,5,"Test: Healer+Regen+Boss",200,3,"Healer","Regen","Boss", 2,1f),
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
                w.enemyGroups[i] = new EnemyGroup {
                    count = count,
                    spawnInterval = interval,
                    delayBeforeGroup = 1f,
                    enemyConfig = GetEnemyConfig(typeStr)  // 引用 EnemyConfig 资产
                };
            }
            AssetDatabase.CreateAsset(w, p);
        }
    }

    /// <summary>根据类型名称查找对应的 EnemyConfig 资产</summary>
    private static EnemyConfig GetEnemyConfig(string typeName)
    {
        string fullName = $"Enemy_{typeName}";
        string assetPath = $"{path}/Enemies/{fullName}.asset";
        var config = AssetDatabase.LoadAssetAtPath<EnemyConfig>(assetPath);
        if (config == null)
            Debug.LogWarning($"[ConfigGen] EnemyConfig not found at {assetPath}");
        return config;
    }

    public static void LinkWavesToLevels()
    {
        int[] counts = { 0, 3, 5, 7, 8, 10, 5 };
        for (int lvl = 1; lvl <= 6; lvl++)
        {
            var lc = AssetDatabase.LoadAssetAtPath<LevelConfig>($"{path}/Levels/Level_{lvl}_Config.asset");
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

    /// <summary>
    /// 更新现有 LevelConfig 的 availableTowerTypes 以包含新炮塔类型
    /// </summary>
    public static void FixLevelConfigTowerTypes()
    {
        var typesByLevel = new Dictionary<int, string[]> {
            { 1, new[]{"Arrow","Cannon"} },
            { 2, new[]{"Arrow","Cannon","Magic"} },
            { 3, new[]{"Arrow","Cannon","Magic","Sniper","Ice"} },
            { 4, new[]{"Arrow","Cannon","Magic","Sniper","Ice","Buff"} },
            { 5, new[]{"Arrow","Cannon","Magic","Sniper","Ice","Buff","Tesla"} },
            { 6, new[]{"Arrow","Cannon","Magic","Sniper","Ice","Buff","Tesla"} },
        };
        foreach (var kv in typesByLevel)
        {
            var lc = AssetDatabase.LoadAssetAtPath<LevelConfig>($"{path}/Levels/Level_{kv.Key}_Config.asset");
            if (lc == null) continue;
            var so = new SerializedObject(lc);
            var arr = so.FindProperty("availableTowerTypes");
            arr.arraySize = kv.Value.Length;
            for (int i = 0; i < kv.Value.Length; i++)
                arr.GetArrayElementAtIndex(i).stringValue = kv.Value[i];
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(lc);
            Debug.Log($"[ConfigGen] Fixed Level_{kv.Key} availableTowerTypes: {string.Join(", ", kv.Value)}");
        }
        AssetDatabase.SaveAssets();
    }

    /// <summary>
    /// 一键修复所有 EnemyGroup 的 enemyConfig 引用（当预制体或配置资产变更时调用）。
    /// </summary>
    public static void FixEnemyConfigReferences()
    {
        string wavePath = path + "/Waves";
        if (!AssetDatabase.IsValidFolder(wavePath)) return;
        var guids = AssetDatabase.FindAssets("t:WaveConfig", new[] { wavePath });
        int fixedCount = 0;
        foreach (var guid in guids)
        {
            var w = AssetDatabase.LoadAssetAtPath<WaveConfig>(AssetDatabase.GUIDToAssetPath(guid));
            if (w == null || w.enemyGroups == null) continue;
            bool dirty = false;
            for (int i = 0; i < w.enemyGroups.Length; i++)
            {
                if (w.enemyGroups[i].enemyConfig == null)
                {
                    // 尝试从名称推断
                    string nameHint = "Basic";
                    if (w.enemyGroups[i].enemyConfig == null)
                        nameHint = "Basic"; // 默认为 Basic
                    w.enemyGroups[i].enemyConfig = GetEnemyConfig(nameHint);
                    dirty = true;
                    fixedCount++;
                }
            }
            if (dirty) EditorUtility.SetDirty(w);
        }
        if (fixedCount > 0) AssetDatabase.SaveAssets();
        Debug.Log($"[ConfigGen] Fixed {fixedCount} enemy config references across wave assets.");
    }

    public static void CreateMazeConfigs()
    {
        string mazePath = "Assets/Configs/Mazes";
        string fullPath = System.IO.Path.Combine(Application.dataPath, "Configs/Mazes");
        System.IO.Directory.CreateDirectory(fullPath);
        AssetDatabase.Refresh();

        int[][,] mazes = new int[][,] {
            BlockTerrainGenerator.MAZE_1,
            BlockTerrainGenerator.MAZE_2,
            BlockTerrainGenerator.MAZE_3,
            BlockTerrainGenerator.MAZE_4,
            BlockTerrainGenerator.MAZE_5,
            BlockTerrainGenerator.MAZE_6,
        };

        // Each level: (spawnX, spawnY, destX, destY)
        var sd = new (int sx, int sy, int dx, int dy)[] {
            (0, 5, 14, 5), (0, 1, 14, 1), (0, 1, 14, 1),
            (0, 6, 14, 3), (0, 1, 14, 11), (0, 6, 14, 6),
        };

        for (int i = 0; i < mazes.Length; i++)
        {
            string assetPath = $"{mazePath}/Level_{i+1}_Maze.asset";
            var existing = AssetDatabase.LoadAssetAtPath<MazeConfig>(assetPath);
            if (existing != null)
                AssetDatabase.DeleteAsset(assetPath);

            var mc = ScriptableObject.CreateInstance<MazeConfig>();
            mc.rows = ConvertGridToStrings(mazes[i], 15, 13);
            mc.spawnPoints = new Vector2Int[] { new Vector2Int(sd[i].sx, sd[i].sy) };
            mc.destinations = new Vector2Int[] { new Vector2Int(sd[i].dx, sd[i].dy) };
            AssetDatabase.CreateAsset(mc, assetPath);
            Debug.Log($"Created {assetPath} spawn=({sd[i].sx},{sd[i].sy}) dest=({sd[i].dx},{sd[i].dy})");
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"All maze configs created in {mazePath}/");
    }

    private static string[] ConvertGridToStrings(int[,] grid, int w, int h)
    {
        string[] rows = new string[h];
        for (int z = 0; z < h; z++)
        {
            char[] chars = new char[w];
            for (int x = 0; x < w; x++)
                chars[x] = (grid[z, x] == 1) ? '1' : '0';
            rows[z] = new string(chars);
        }
        return rows;
    }


    // ─── 成就资产生成 ───

    [MenuItem("Tower Defense/Config/Generate Achievement Assets")]
    public static void MenuGenerateAchievements()
    {
        GenerateAchievementAssets();
        AssetDatabase.SaveAssets();
    }

    public static void GenerateAchievementAssets()
    {
        string achPath = "Assets/Configs/Achievements";
        EnsureFolder(achPath);

        var achievements = new System.ValueTuple<string, string, AchievementCondition, int>[]
        {
            ("No Damage Clear",   "无伤通关任意关卡",   AchievementCondition.CompleteLevelWithoutDamage, 1),
            ("Kill 100 Enemies",  "累计击杀 100 个敌人", AchievementCondition.KillTotalEnemies, 100),
            ("Kill 500 Enemies",  "累计击杀 500 个敌人", AchievementCondition.KillTotalEnemies, 500),
            ("Three Star Master", "全部关卡获得 3 星",   AchievementCondition.ThreeStarAllLevels, 1),
            ("Gold Hoarder",      "累计获得 5000 金币",  AchievementCondition.EarnTotalGold, 5000),
        };

        int count = 0;
        foreach (var item in achievements)
        {
            string safeName = item.Item1.Replace(" ", "");
            string assetPath = achPath + "/Achievement_" + safeName + ".asset";
            if (File.Exists(assetPath)) continue;

            var so = ScriptableObject.CreateInstance<AchievementConfig>();
            so.achievementName = item.Item1;
            so.description = item.Item2;
            so.condition = item.Item3;
            so.targetValue = item.Item4;
            so.currentValue = 0;
            AssetDatabase.CreateAsset(so, assetPath);
            count++;
        }
        Debug.Log($"Generated {count} achievement assets");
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
}
