using UnityEngine;
using UnityEditor;
using System.IO;
using TMPro;
using TowerDefense.Tower;
using TowerDefense.Enemy;
using TowerDefense.Enemy.Abilities;
using TowerDefense.Projectile;
using TowerDefense.Projectile.Effects;
using Object = UnityEngine.Object;

namespace TowerDefense.Editor
{
public static class PrefabGen
{
    public static void All()
    {
        EnsureFolders(); CreateMaterials();
        CreateTowerPrefabs(); CreateEnemyPrefabs();
        CreateProjectilePrefabs();
        Debug.Log("All prefabs ready.");
    }

    private static void EnsureFolders()
    {
        foreach (var p in new[] { "Assets/Art/Prefabs", "Assets/Art/Materials" })
            if (!AssetDatabase.IsValidFolder(p))
                AssetDatabase.CreateFolder(Path.GetDirectoryName(p).Replace("\\", "/"), Path.GetFileName(p));
    }

    private static Material Mat(string n, Color c)
    {
        string p = $"Assets/Art/Materials/{n}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m != null) return m;
        m = new Material(Shader.Find("Standard")) { color = c, name = n };
        AssetDatabase.CreateAsset(m, p);
        return m;
    }

    public static void CreateMaterials()
    {
        Mat("Tower_Arrow_Mat", new Color(0,0.447f,0.737f));
        Mat("Tower_Cannon_Mat", new Color(0.8f,0.4f,0));
        Mat("Tower_Magic_Mat", new Color(0.6f,0,1f));
        Mat("Tower_Sniper_Mat", new Color(0,0.8f,0));
        Mat("Tower_Ice_Mat", new Color(0.4f,0.8f,1f));
        Mat("Tower_Buff_Mat", new Color(0.2f,0.9f,0.3f));
        Mat("Tower_Tesla_Mat", new Color(0.9f,0.9f,0.2f));
        Mat("Enemy_Basic_Mat", new Color(0.8f,0.1f,0.1f));
        Mat("Enemy_Fast_Mat", new Color(0.9f,0.9f,0.1f));
        Mat("Enemy_Heavy_Mat", new Color(0.5f,0.2f,0.2f));
        Mat("Enemy_Flying_Mat", new Color(0,0.8f,0.8f));
        Mat("Enemy_Boss_Mat", new Color(0.8f,0.1f,0.8f));
        Mat("Ground_Mat", new Color(0.3f,0.6f,0.2f));
        Mat("Projectile_Mat", Color.white);
        Mat("Projectile_Ice_Mat", new Color(0.4f,0.8f,1f));
        Mat("Base_Mat", new Color(0.8f,0.2f,0.2f));

        // 射程指示器：显式设为 Transparent 模式以支持 alpha
        {
            string p = "Assets/Art/Materials/RangeIndicator_Mat.mat";
            var rim = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (rim == null)
            {
                rim = new Material(Shader.Find("Standard")) { name = "RangeIndicator_Mat" };
                rim.color = new Color(0, 1f, 0, 0.12f);
                rim.SetFloat("_Mode", 2);
                rim.EnableKeyword("_ALPHABLEND_ON");
                rim.renderQueue = 3000;
                AssetDatabase.CreateAsset(rim, p);
            }
        }
    }

    /// <summary>
    /// 修复现存炮塔预制体：移除 Missing 脚本 → 添加 TowerController → 修复射程指示器材质 → 保存。
    /// 不会变更 GUID，场景引用不会断。
    /// </summary>
    public static void FixTowerPrefabs()
    {
        var data = new[] {
            ("Tower_Arrow", "Tower_Arrow_Mat"), ("Tower_Cannon", "Tower_Cannon_Mat"),
            ("Tower_Magic", "Tower_Magic_Mat"), ("Tower_Sniper", "Tower_Sniper_Mat"),
        };
        foreach (var (name, matName) in data)
        {
            string p = $"Assets/Art/Prefabs/{name}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            if (prefab == null) continue;

            // 检查是否已有 TowerController
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            bool changed = false;

            if (inst.GetComponent<TowerController>() == null)
            {
                // 移除所有 Missing 脚本（旧的 TowerAttack）
                int removed = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(inst);
                if (removed > 0)
                {
                    Debug.Log($"[{name}] Removed {removed} missing script(s).");
                    changed = true;
                }

                inst.AddComponent<TowerController>();
                Debug.Log($"[{name}] Added TowerController.");
                changed = true;
            }

            // 修复射程指示器材质
            if (FixRangeIndicatorMaterial(inst))
                changed = true;

            if (changed)
            {
                PrefabUtility.SaveAsPrefabAsset(inst, p);
            }
            Object.DestroyImmediate(inst);
        }
        Debug.Log("Tower prefab fix complete.");
    }

    /// <summary>修复单个预制体中射程指示器的材质（使用专用 Material 资产替代 ephemeral 实例）</summary>
    private static bool FixRangeIndicatorMaterial(GameObject inst)
    {
        var ri = inst.transform.Find("RangeIndicator");
        if (ri == null) return false;
        var renderer = ri.GetComponent<Renderer>();
        if (renderer == null) return false;

        var riMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/RangeIndicator_Mat.mat");
        if (riMat == null) return false;

        if (renderer.sharedMaterial != riMat)
        {
            renderer.sharedMaterial = riMat;
            return true;
        }
        return false;
    }

    [MenuItem("Tower Defense/Fix Range Indicator Materials")]
    public static void FixAllRangeIndicatorMaterials()
    {
        var prefabNames = new[] { "Tower_Arrow", "Tower_Cannon", "Tower_Magic", "Tower_Sniper",
            "Tower_Ice", "Tower_Buff", "Tower_Tesla" };
        int fixedCount = 0;
        foreach (var name in prefabNames)
        {
            string p = $"Assets/Art/Prefabs/{name}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            if (prefab == null) continue;

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            if (FixRangeIndicatorMaterial(inst))
            {
                PrefabUtility.SaveAsPrefabAsset(inst, p);
                fixedCount++;
                Debug.Log($"[{name}] Range indicator material fixed.");
            }
            Object.DestroyImmediate(inst);
        }
        Debug.Log($"Fixed {fixedCount} prefab range indicator material(s).");
    }

    public static void CreateTowerPrefabs()
    {
        // 优先原地修复现有预制体（不改 GUID）
        FixTowerPrefabs();

        // 再处理还不存在的（包括新增类型）
        var data = new[] {
            ("Tower_Arrow", "Tower_Arrow_Mat"),
            ("Tower_Cannon", "Tower_Cannon_Mat"),
            ("Tower_Magic", "Tower_Magic_Mat"),
            ("Tower_Sniper", "Tower_Sniper_Mat"),
            ("Tower_Ice", "Tower_Ice_Mat"),
            ("Tower_Buff", "Tower_Buff_Mat"),
            ("Tower_Tesla", "Tower_Tesla_Mat"),
        };
        foreach (var (name, matName) in data)
        {
            string p = $"Assets/Art/Prefabs/{name}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(p) != null) continue;

            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name; go.transform.localScale = new Vector3(0.8f, 1.2f, 0.8f);
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Art/Materials/{matName}.mat");
            if (mat != null) go.GetComponent<Renderer>().material = mat;

            Object.DestroyImmediate(go.GetComponent<CapsuleCollider>());

            var fp = new GameObject("FirePoint"); fp.transform.SetParent(go.transform);
            fp.transform.localPosition = new Vector3(0, 1.5f, 0);

            var ri = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ri.name = "RangeIndicator"; ri.transform.SetParent(go.transform);
            ri.transform.localPosition = Vector3.zero; ri.transform.localScale = Vector3.one * 16;
            var riMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/RangeIndicator_Mat.mat");
            if (riMat != null) ri.GetComponent<Renderer>().sharedMaterial = riMat;
            Object.DestroyImmediate(ri.GetComponent<SphereCollider>()); ri.SetActive(false);

            go.AddComponent<TowerBase>(); go.AddComponent<TowerController>();
            go.AddComponent<TowerUpgrade>();

            var so = new SerializedObject(go.GetComponent<TowerBase>());
            so.FindProperty("firePoint").objectReferenceValue = fp.transform;
            so.FindProperty("rangeIndicator").objectReferenceValue = ri;
            so.ApplyModifiedProperties();

            PrefabUtility.SaveAsPrefabAsset(go, p);
            Object.DestroyImmediate(go);
        }
    }

    public static void LinkTowerConfigs()
    {
        foreach (var type in new[] { "Arrow", "Cannon", "Magic", "Sniper", "Ice", "Buff", "Tesla" })
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Prefabs/Tower_{type}.prefab");
            // 优先读 Towers/ 子目录，然后回退到根目录
            var config = AssetDatabase.LoadAssetAtPath<TowerConfig>($"Assets/Configs/Towers/{type}TowerConfig.asset");
            if (config == null)
                config = AssetDatabase.LoadAssetAtPath<TowerConfig>($"Assets/Configs/{type}TowerConfig.asset");
            if (prefab == null || config == null) continue;

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            var tb = inst.GetComponent<TowerBase>();
            if (tb != null)
            {
                var so = new SerializedObject(tb);
                so.FindProperty("towerConfig").objectReferenceValue = config;
                so.FindProperty("towerType").stringValue = type;
                so.ApplyModifiedProperties();
            }
            PrefabUtility.SaveAsPrefabAsset(inst, $"Assets/Art/Prefabs/Tower_{type}.prefab");
            Object.DestroyImmediate(inst);

            // Link projectile prefab to TowerConfig
            var projPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Prefabs/Projectile_{type}.prefab");
            if (projPrefab != null)
            {
                var configSo = new SerializedObject(config);
                configSo.FindProperty("projectilePrefab").objectReferenceValue = projPrefab;
                configSo.ApplyModifiedProperties();
            }

            Debug.Log($"Linked {type}TowerConfig + projectile");
        }
    }

    public static void CreateEnemyPrefabs()
    {
        var data = new[] {
            ("Enemy_Basic","Enemy_Basic_Mat",1f), ("Enemy_Fast","Enemy_Fast_Mat",0.8f),
            ("Enemy_Heavy","Enemy_Heavy_Mat",1.5f), ("Enemy_Flying","Enemy_Flying_Mat",1f),
            ("Enemy_Boss","Enemy_Boss_Mat",2.5f),
        };
        foreach (var (name, matName, scale) in data)
        {
            string p = $"Assets/Art/Prefabs/{name}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(p) != null) continue;
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = name; go.transform.localScale = Vector3.one * scale; go.tag = "Enemy";
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Art/Materials/{matName}.mat");
            if (mat != null) go.GetComponent<Renderer>().material = mat;
            go.AddComponent<EnemyBase>();
            PrefabUtility.SaveAsPrefabAsset(go, p); Object.DestroyImmediate(go);
        }
    }

    /// <summary>
    /// 创建能力预制体 — 这些是独立的 GameObject，
    /// 运行时通过 EnemyConfig.abilityPrefabs 附加到敌人实例上。
    /// </summary>
    public static void CreateAbilityPrefabs()
    {
        string abilityPath = "Assets/Art/Prefabs/Abilities";
        if (!AssetDatabase.IsValidFolder("Assets/Art/Prefabs"))
            AssetDatabase.CreateFolder("Assets/Art", "Prefabs");
        if (!AssetDatabase.IsValidFolder(abilityPath))
        {
            var parent = "Assets/Art/Prefabs";
            AssetDatabase.CreateFolder(parent, "Abilities");
        }

        var abilities = new (string name, System.Type componentType)[]
        {
            ("Ability_Stealth", typeof(StealthAbility)),
            ("Ability_Healer", typeof(HealerAbility)),
            ("Ability_Armored", typeof(ArmoredAbility)),
            ("Ability_Spawner", typeof(SpawnerAbility)),
            ("Ability_Regenerate", typeof(RegenerateAbility)),
        };

        foreach (var (name, compType) in abilities)
        {
            string p = $"{abilityPath}/{name}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(p) != null) continue;

            var go = new GameObject(name);
            go.AddComponent(compType);
            PrefabUtility.SaveAsPrefabAsset(go, p);
            Object.DestroyImmediate(go);
            Debug.Log($"Created ability prefab: {p}");
        }
    }

    public static void CreateProjectilePrefabs()
    {
        // 现有 + 新炮塔的投射物
        foreach (var type in new[] { "Arrow", "Cannon", "Magic", "Sniper", "Ice" })
        {
            string p = $"Assets/Art/Prefabs/Projectile_{type}.prefab";
            var existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            GameObject go;

            if (existingPrefab != null)
            {
                // 更新已有预制体：确保效果组件齐全
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(existingPrefab);
                AddEffectsToProjectile(inst, type);
                PrefabUtility.SaveAsPrefabAsset(inst, p);
                Object.DestroyImmediate(inst);
                continue;
            }

            go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = $"Projectile_{type}"; go.transform.localScale = Vector3.one * 0.3f;

            // Ice 使用专属材质，其余使用默认白色
            string matName = type == "Ice" ? "Projectile_Ice_Mat" : "Projectile_Mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Art/Materials/{matName}.mat");
            if (mat != null) go.GetComponent<Renderer>().material = mat;
            go.AddComponent<ProjectileBase>();
            AddEffectsToProjectile(go, type);
            PrefabUtility.SaveAsPrefabAsset(go, p);
            Object.DestroyImmediate(go);
        }
    }

    /// <summary>
    /// 为投射物预制体添加效果组件
    /// </summary>
    private static void AddEffectsToProjectile(GameObject go, string type)
    {
        switch (type)
        {
            case "Arrow":
                if (go.GetComponent<DamageEffect>() == null)
                    go.AddComponent<DamageEffect>();
                if (go.GetComponent<SlowEffect>() == null)
                    go.AddComponent<SlowEffect>();
                break;
            case "Cannon":
                if (go.GetComponent<DamageEffect>() == null)
                    go.AddComponent<DamageEffect>();
                if (go.GetComponent<SplashEffect>() == null)
                    go.AddComponent<SplashEffect>();
                break;
            case "Magic":
                if (go.GetComponent<DamageEffect>() == null)
                    go.AddComponent<DamageEffect>();
                if (go.GetComponent<SlowEffect>() == null)
                    go.AddComponent<SlowEffect>();
                break;
            case "Sniper":
                if (go.GetComponent<DamageEffect>() == null)
                    go.AddComponent<DamageEffect>();
                if (go.GetComponent<PierceEffect>() == null)
                    go.AddComponent<PierceEffect>();
                break;
            case "Ice":
                if (go.GetComponent<DamageEffect>() == null)
                    go.AddComponent<DamageEffect>();
                if (go.GetComponent<SlowEffect>() == null)
                {
                    var slow = go.AddComponent<SlowEffect>();
                    // 高减速 80% 会被塔属性覆盖，这里仅提供默认组件
                }
                break;
        }
    }

    /// <summary>重新链接所有投射物预制体的效果组件（可安全重复执行）</summary>
    public static void RelinkProjectileEffects()
    {
        foreach (var type in new[] { "Arrow", "Cannon", "Magic", "Sniper", "Ice" })
        {
            string p = $"Assets/Art/Prefabs/Projectile_{type}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            if (prefab == null) continue;

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            AddEffectsToProjectile(inst, type);
            PrefabUtility.SaveAsPrefabAsset(inst, p);
            Object.DestroyImmediate(inst);
        }
        Debug.Log("Projectile effects re-linked.");
    }

    public static void RecreateAllProjectilePrefabs()
    {
        // Force delete and recreate all projectile prefabs
        foreach (var type in new[] { "Arrow", "Cannon", "Magic", "Sniper", "Ice" })
        {
            string p = $"Assets/Art/Prefabs/Projectile_{type}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            if (existing != null)
                AssetDatabase.DeleteAsset(p);
        }
        CreateProjectilePrefabs();
    }

    public static void ValidateAll()
    {
        var files = new[] {
            "Tower_Arrow","Tower_Cannon","Tower_Magic","Tower_Sniper",
            "Enemy_Basic","Enemy_Fast","Enemy_Heavy","Enemy_Flying","Enemy_Boss",
            "Projectile_Arrow","Projectile_Cannon","Projectile_Magic","Projectile_Sniper",
        };
        int ok = 0;
        foreach (var f in files)
            if (AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Prefabs/{f}.prefab") != null) ok++;
        Debug.Log($"Prefabs: {ok}/{files.Length} OK");
    }

    // ════════════════════════════════════════════
    //  TMP 中文字体创建
    // ════════════════════════════════════════════

    /// <summary>从 Windows 系统复制中文字体文件到项目并创建 TMP Font Asset</summary>
    [MenuItem("Tower Defense/Fix Chinese Font")]
    public static void CreateChineseTMPFont()
    {
        // 0) 确保目标目录存在
        string fontDir = "Assets/Art/Fonts";
        if (!AssetDatabase.IsValidFolder("Assets/Art"))
            AssetDatabase.CreateFolder("Assets", "Art");
        if (!AssetDatabase.IsValidFolder(fontDir))
            AssetDatabase.CreateFolder("Assets/Art", "Fonts");

        // 1) 检查是否已有 TMP 字体资产（要求 atlas 纹理有效）
        var sdfGuids = AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { fontDir });
        if (sdfGuids.Length > 0)
        {
            var sdfPath = AssetDatabase.GUIDToAssetPath(sdfGuids[0]);
            var existingFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(sdfPath);
            if (existingFont != null && existingFont.atlasTexture != null)
            {
                Debug.Log($"[Font] TMP 字体资产已存在且有效: {sdfPath}");
                EditorUtility.DisplayDialog("完成", $"中文字体已存在：{sdfPath}\n无需重复创建。", "OK");
                return;
            }
            // 残缺资产（无 atlas）→ 删除重建
            Debug.LogWarning($"[Font] 发现残缺字体资产（无 atlas），删除: {sdfPath}");
            AssetDatabase.DeleteAsset(sdfPath);
            AssetDatabase.Refresh();
        }

        // 2) 在系统字体目录中查找中文字体文件
        // 注意：.ttf（TrueType）优先于 .ttc（Collection），
        // 因为 TMP Font Asset Creator 对 .ttc 保存时有已知 bug
        var fontFolder = System.Environment.GetFolderPath(System.Environment.SpecialFolder.Fonts);
        var fontCandidates = new (string fileName, string displayName)[]
        {
            ("simhei.ttf","SimHei"),            // .ttf 单字体，TMP 兼容最好
            ("deng.ttf",  "DengXian"),          // .ttf 单字体
            ("msyh.ttc",  "Microsoft YaHei"),   // .ttc（Font Asset Creator 可用，但需手动保存）
            ("msyhbd.ttc","Microsoft YaHei Bold"),
            ("simsun.ttc","SimSun"),
        };

        string srcPath = null;
        string fontFile = null;
        string displayName = "ChineseFont";
        foreach (var (fn, dn) in fontCandidates)
        {
            var p = Path.Combine(fontFolder, fn);
            if (File.Exists(p)) { srcPath = p; fontFile = fn; displayName = dn; break; }
        }

        if (srcPath == null)
        {
            Debug.LogError("[Font] 未找到支持中文的系统字体文件。请从 Unity Asset Store 导入 NotoSansSC SDF。");
            EditorUtility.DisplayDialog("字体创建失败",
                "未找到支持中文的系统字体（Microsoft YaHei 等）。\n" +
                "请从 Unity Asset Store 导入 NotoSansSC SDF\n" +
                "或手动创建：Window → TextMeshPro → Font Asset Creator → 选 Microsoft YaHei → Generate", "OK");
            return;
        }

        Debug.Log($"[Font] 找到系统字体文件: {srcPath}");

        // 3) 检查项目是否已有对应的 Unity Font 文件，没有则复制
        string targetPath = $"{fontDir}/{fontFile}";
        if (AssetDatabase.LoadAssetAtPath<Font>(targetPath) == null)
        {
            try { File.Copy(srcPath, targetPath, true); }
            catch (System.Exception ex)
            {
                Debug.LogError($"[Font] 无法复制字体文件: {ex.Message}");
                EditorUtility.DisplayDialog("字体创建失败", $"无法复制字体文件：{ex.Message}", "OK");
                return;
            }
            AssetDatabase.ImportAsset(targetPath);
            Debug.Log($"[Font] 已复制到项目: {targetPath}");
        }
        else
        {
            Debug.Log($"[Font] 字体文件已在项目中: {targetPath}");
        }

        // 4) 加载为 Unity Font 并创建 TMP Font Asset
        string fontAssetName = fontFile.Replace(".ttc", "").Replace(".ttf", "");
        bool isTtc = fontFile.EndsWith(".ttc", System.StringComparison.OrdinalIgnoreCase);
        var unityFont = AssetDatabase.LoadAssetAtPath<Font>(targetPath);
        if (unityFont == null)
        {
            Debug.LogError("[Font] 加载导入的字体文件失败");
            EditorUtility.DisplayDialog("字体创建失败",
                "Unity 无法处理该字体文件。\n" +
                "请手动创建：Window → TextMeshPro → Font Asset Creator", "OK");
            return;
        }

        try
        {
            // .ttf 单字体文件：直接用 CreateFontAsset 可以正常工作
            // .ttc 多字体合集：需要先设 Font Importer 的特定面索引再处理
            if (isTtc)
            {
                // 通过 SerializedObject 设置字体导入器的面索引
                var importer = AssetImporter.GetAtPath(targetPath);
                if (importer != null)
                {
                    var so = new SerializedObject(importer);
                    var fontNames = so.FindProperty("m_FontNames");
                    if (fontNames != null && fontNames.arraySize > 0)
                    {
                        so.FindProperty("m_FaceIndex").intValue = 0;
                        so.ApplyModifiedProperties();
                        importer.SaveAndReimport();
                        Debug.Log($"[Font] 设置 .ttc 面索引为 0（默认 face）并重新导入");
                    }
                }
                // 重新加载
                unityFont = AssetDatabase.LoadAssetAtPath<Font>(targetPath);
            }

            var tmpFont = TMP_FontAsset.CreateFontAsset(unityFont);

            // 验证 atlas 是否成功生成
            bool valid = tmpFont != null && tmpFont.atlasTexture != null;

            if (valid)
            {
                string sdfPath = $"{fontDir}/{fontAssetName} SDF.asset";
                tmpFont.name = $"{fontAssetName} SDF";
                // 如果 atlas 是 RenderTexture，需要先将其保存为 Texture2D 资产
                AssetDatabase.CreateAsset(tmpFont, sdfPath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log($"[Font] 中文字体资产已创建: {sdfPath}");
                EditorUtility.DisplayDialog("完成",
                    $"已创建中文字体：{fontAssetName} SDF\n" +
                    "TowerInfoPanel 将自动检测并使用。\n" +
                    "如果游戏内仍显示方块，请重启场景。", "OK");
            }
            else
            {
                // 清理残缺资产
                if (tmpFont != null)
                {
                    string brokenPath = $"{fontDir}/{fontAssetName} SDF.asset";
                    AssetDatabase.DeleteAsset(brokenPath);
                    Object.DestroyImmediate(tmpFont);
                }

                string extHint = isTtc
                    ? $".ttc 多字体文件兼容问题。\n" +
                      $"请在 Project 中选中 {fontFile}\n" +
                      "Inspector → Character Set = Unicode → Apply\n" +
                      "然后 Window → TextMeshPro → Font Asset Creator\n" +
                      "Generate → 另存到 Assets/Art/Fonts/ 即可"
                    : $"请在 Project 中选中 {fontFile}\n" +
                      "Window → TextMeshPro → Font Asset Creator\n" +
                      "Generate → 保存即可";

                Debug.LogWarning($"[Font] 自动创建 atlas 失败（{fontFile} 格式问题）。{extHint}");
                EditorUtility.DisplayDialog("需要手动操作", extHint +
                    "\n\n或从 Unity Asset Store 导入 NotoSansSC SDF（推荐，即开即用）。\n" +
                    "（当前已自动跳过残缺字体，游戏可正常运行，仅中文显示 □）",
                    "知道了");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[Font] 创建字体时出错: {ex.Message}");
            EditorUtility.DisplayDialog("提示",
                $"字体文件已复制到 Assets/Art/Fonts/，但创建时出错：{ex.Message}\n" +
                "请在 Project 中选中该字体文件，手动创建 TMP Font Asset。", "OK");
        }
    }
}

}
