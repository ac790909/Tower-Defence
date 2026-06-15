using UnityEngine;
using UnityEditor;
using System.IO;
using TowerDefense.Tower;
using TowerDefense.Projectile;
using TowerDefense.Projectile.Effects;

namespace TowerDefense.Editor
{
    /// <summary>
    /// 从 Kenney Tower Defense Kit + Quaternius 模型导入并生成预制体。
    /// 运行方式：塔防游戏/资源/导入Kenney模型包
    /// </summary>
    public static class ModelImporter
    {
        private const string KENNEY_SRC = "Assets/Art/Kenney/TDKit";
        private const string PREFAB_DIR = "Assets/Art/Prefabs";
        private const string MODEL_DIR = "Assets/Art/Models";
        private const string MAT_DIR = "Assets/Art/Materials";

        // ── Kenney 武器 → 投射物映射 ──
        private struct WeaponMap
        {
            public string weaponFBX;    // 武器模型名（不含 fbx）
            public string ammoFBX;      // 弹药模型名
            public string prefabName;   // 输出预制体名
            public float scale;         // 缩放
        }

        private static readonly WeaponMap[] Projectiles =
        {
            new WeaponMap { weaponFBX = "weapon-ammo-arrow",      ammoFBX = "weapon-ammo-arrow",      prefabName = "Projectile_Arrow",   scale = 1.0f },
            new WeaponMap { weaponFBX = "weapon-ammo-cannonball", ammoFBX = "weapon-ammo-cannonball", prefabName = "Projectile_Cannon",  scale = 0.8f },
            new WeaponMap { weaponFBX = "weapon-ammo-boulder",    ammoFBX = "weapon-ammo-boulder",    prefabName = "Projectile_Magic",   scale = 1.0f },
            new WeaponMap { weaponFBX = "weapon-ammo-bullet",     ammoFBX = "weapon-ammo-bullet",     prefabName = "Projectile_Sniper",  scale = 0.7f },
            new WeaponMap { weaponFBX = "weapon-ammo-boulder",    ammoFBX = "weapon-ammo-boulder",    prefabName = "Projectile_Ice",     scale = 0.9f },
        };

        // ── 炮塔组合方案 ──
        private struct TowerCombo
        {
            public string prefabName;
            public string shape;     // round / square
            public string bottom;
            public string middle;
            public string top;
            public string roof;
            public string weapon;
            public string build;
            public bool useCrystals;
            public float scale;
        }

        private static readonly TowerCombo[] Towers =
        {
            new TowerCombo { prefabName = "Tower_Arrow",  shape = "square", bottom = "bottom-a", middle = "middle-a", roof = "roof-b",   weapon = "weapon-ballista",  scale = 0.8f },
            new TowerCombo { prefabName = "Tower_Cannon", shape = "round",  bottom = "bottom-b", middle = "middle-b", roof = "roof-c",   weapon = "weapon-cannon",    scale = 0.9f },
            new TowerCombo { prefabName = "Tower_Magic",  shape = "round",  bottom = "bottom-c", middle = "middle-c", top = "top-b",    useCrystals = true,  weapon = "weapon-catapult", scale = 0.8f },
            new TowerCombo { prefabName = "Tower_Sniper", shape = "square", bottom = "bottom-c", middle = "middle-c", roof = "roof-a",   weapon = "weapon-turret",    scale = 0.8f },
            new TowerCombo { prefabName = "Tower_Ice",    shape = "round",  bottom = "bottom-a", middle = "middle-a", roof = "roof-a",   useCrystals = true,  scale = 0.8f },
            new TowerCombo { prefabName = "Tower_Buff",   shape = "square", bottom = "bottom-b", middle = "middle-b", roof = "roof-b",   weapon = "weapon-turret",    scale = 0.8f },
            new TowerCombo { prefabName = "Tower_Tesla",  shape = "round",  bottom = "bottom-c", middle = "build-f",  top = "top-c",     useCrystals = true,  scale = 0.9f },
        };

        // ── 敌人映射（使用 Quaternius 或 Kenney UFO 临时） ──
        private struct EnemyMap
        {
            public string prefabName;
            public string modelName;
            public float scale;
        }

        private static readonly EnemyMap[] Enemies =
        {
            new EnemyMap { prefabName = "Enemy_Basic",   modelName = "enemy-ufo-a", scale = 0.6f },
            new EnemyMap { prefabName = "Enemy_Fast",    modelName = "enemy-ufo-b", scale = 0.5f },
            new EnemyMap { prefabName = "Enemy_Heavy",   modelName = "enemy-ufo-c", scale = 0.8f },
            new EnemyMap { prefabName = "Enemy_Flying",  modelName = "enemy-ufo-d", scale = 0.7f },
            new EnemyMap { prefabName = "Enemy_Boss",    modelName = "enemy-ufo-c", scale = 1.2f },
            new EnemyMap { prefabName = "Enemy_Stealth", modelName = "enemy-ufo-a", scale = 0.55f },
            new EnemyMap { prefabName = "Enemy_Healer",  modelName = "enemy-ufo-b", scale = 0.55f },
            new EnemyMap { prefabName = "Enemy_Armored", modelName = "enemy-ufo-c", scale = 0.85f },
            new EnemyMap { prefabName = "Enemy_Regen",   modelName = "enemy-ufo-b", scale = 0.6f },
        };

        // ── 敌人武器映射 ──
        private struct EnemyWeaponMap
        {
            public string enemyName;
            public string weaponName;
            public float offsetY;
        }

        private static readonly EnemyWeaponMap[] EnemyWeapons =
        {
            new EnemyWeaponMap { enemyName = "enemy-ufo-a", weaponName = "enemy-ufo-a-weapon", offsetY = 0.3f },
            new EnemyWeaponMap { enemyName = "enemy-ufo-b", weaponName = "enemy-ufo-b-weapon", offsetY = 0.3f },
            new EnemyWeaponMap { enemyName = "enemy-ufo-c", weaponName = "enemy-ufo-c-weapon", offsetY = 0.4f },
            new EnemyWeaponMap { enemyName = "enemy-ufo-d", weaponName = "enemy-ufo-d-weapon", offsetY = 0.3f },
        };

        // ──────────────────────────────────────────────
        // 入口
        // ──────────────────────────────────────────────

        [MenuItem("Tower Defense/Assets/Import Kenney Model Pack")]
        public static void ImportAll()
        {
            if (!Directory.Exists(KENNEY_SRC))
            {
                EditorUtility.DisplayDialog("错误", $"未找到 Kenney 模型包，请先将压缩包解压到:\n{KENNEY_SRC}\n然后重试。", "确定");
                return;
            }

            AssetDatabase.StartAssetEditing();
            try
            {
                EnsureFolders();
                CopyFBXFiles();
                AssetDatabase.StopAssetEditing();
                AssetDatabase.Refresh();

                AssetDatabase.StartAssetEditing();
                var mat = CreateKenneyMaterial();
                CreateProjectilePrefabs(mat);
                CreateTowerPrefabs(mat);
                CreateEnemyPrefabs(mat);
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                AssetDatabase.Refresh();
            }

            Debug.Log("[ModelImporter] All Kenney assets imported successfully!");
        }

        // ──────────────────────────────────────────────
        // 文件夹
        // ──────────────────────────────────────────────

        private static void EnsureFolders()
        {
            foreach (var dir in new[] { MODEL_DIR, PREFAB_DIR, MAT_DIR,
                $"{MODEL_DIR}/Towers", $"{MODEL_DIR}/Enemies", $"{MODEL_DIR}/Projectiles" })
            {
                if (!AssetDatabase.IsValidFolder(dir))
                {
                    string parent = Path.GetDirectoryName(dir).Replace("\\", "/");
                    string name = Path.GetFileName(dir);
                    if (AssetDatabase.IsValidFolder(parent))
                        AssetDatabase.CreateFolder(parent, name);
                }
            }
        }

        // ──────────────────────────────────────────────
        // 复制 FBX 到项目
        // ──────────────────────────────────────────────

        private static void CopyFBXFiles()
        {
            string srcFBX = $"{KENNEY_SRC}/Models/FBX format";
            if (!Directory.Exists(srcFBX)) return;

            // 只复制需要的文件
            var needed = new System.Collections.Generic.HashSet<string>();
            foreach (var t in Towers)
            {
                needed.Add($"tower-{t.shape}-{t.bottom}");
                needed.Add($"tower-{t.shape}-{t.middle}");
                if (!string.IsNullOrEmpty(t.top)) needed.Add($"tower-{t.shape}-{t.top}");
                if (!string.IsNullOrEmpty(t.roof)) needed.Add($"tower-{t.shape}-{t.roof}");
                if (!string.IsNullOrEmpty(t.build)) needed.Add($"tower-{t.shape}-{t.build}");
                if (!string.IsNullOrEmpty(t.weapon)) needed.Add(t.weapon);
                if (t.useCrystals) needed.Add($"tower-{t.shape}-crystals");
            }
            foreach (var p in Projectiles)
            {
                needed.Add(p.ammoFBX);
            }
            foreach (var e in Enemies)
            {
                needed.Add(e.modelName);
            }
            foreach (var w in EnemyWeapons)
            {
                needed.Add(w.weaponName);
            }

            foreach (var f in Directory.GetFiles(srcFBX, "*.fbx"))
            {
                string name = Path.GetFileNameWithoutExtension(f);
                if (!needed.Contains(name)) continue;

                string targetDir = $"{MODEL_DIR}/Towers";
                if (name.StartsWith("enemy-")) targetDir = $"{MODEL_DIR}/Enemies";
                else if (name.StartsWith("weapon-ammo-")) targetDir = $"{MODEL_DIR}/Projectiles";

                string target = $"{targetDir}/{name}.fbx";
                File.Copy(f, target, true);
            }

            // 复制纹理
            string texSrc = $"{KENNEY_SRC}/Models/FBX format/Textures";
            if (Directory.Exists(texSrc))
            {
                foreach (var t in Directory.GetFiles(texSrc))
                {
                    string target = $"{MAT_DIR}/{Path.GetFileName(t)}";
                    File.Copy(t, target, true);
                }
            }
        }

        // ──────────────────────────────────────────────
        // 材质
        // ──────────────────────────────────────────────

        private static Material CreateKenneyMaterial()
        {
            string texPath = $"{MAT_DIR}/colormap.png";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            string matPath = $"{MAT_DIR}/Kenney_Mat.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard"));
                mat.name = "Kenney_Mat";
                AssetDatabase.CreateAsset(mat, matPath);
            }
            if (tex != null) mat.mainTexture = tex;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ──────────────────────────────────────────────
        // 投射物预制体
        // ──────────────────────────────────────────────

        private static void CreateProjectilePrefabs(Material mat)
        {
            foreach (var p in Projectiles)
            {
                string modelPath = $"{MODEL_DIR}/Projectiles/{p.ammoFBX}.fbx";
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                if (model == null) { Debug.LogWarning($"[ModelImporter] Missing model: {modelPath}"); continue; }

                var go = Object.Instantiate(model);
                go.name = p.prefabName;
                go.transform.localScale = Vector3.one * p.scale;

                // 材质
                var renderers = go.GetComponentsInChildren<Renderer>();
                foreach (var r in renderers)
                {
                    r.sharedMaterial = mat;
                    // 根据类型着色
                    if (p.prefabName.Contains("Arrow")) r.sharedMaterial.color = new Color(0.6f, 0.4f, 0.2f);
                    else if (p.prefabName.Contains("Cannon")) r.sharedMaterial.color = new Color(0.3f, 0.3f, 0.3f);
                    else if (p.prefabName.Contains("Magic")) r.sharedMaterial.color = new Color(0.5f, 0.2f, 0.9f);
                    else if (p.prefabName.Contains("Sniper")) r.sharedMaterial.color = new Color(0.8f, 0.7f, 0.1f);
                    else if (p.prefabName.Contains("Ice")) r.sharedMaterial.color = new Color(0.6f, 0.9f, 1f);
                }

                // 添加 ProjectileBase
                var pb = go.GetComponent<ProjectileBase>();
                if (pb == null) pb = go.AddComponent<ProjectileBase>();

                // 添加效果组件
                if (p.prefabName.Contains("Cannon")) { go.AddComponent<SplashEffect>(); }
                if (p.prefabName.Contains("Magic")) { go.AddComponent<SplashEffect>(); }
                if (p.prefabName.Contains("Arrow")) { go.AddComponent<PierceEffect>(); }
                if (p.prefabName.Contains("Sniper")) { go.AddComponent<PierceEffect>(); }
                if (p.prefabName.Contains("Ice")) { go.AddComponent<SlowEffect>(); }

                SavePrefab(go, p.prefabName);
                Object.DestroyImmediate(go);
            }
        }

        // ──────────────────────────────────────────────
        // 炮塔预制体（组合式）
        // ──────────────────────────────────────────────

        private static void CreateTowerPrefabs(Material mat)
        {
            foreach (var t in Towers)
            {
                var root = new GameObject(t.prefabName);
                root.transform.localScale = Vector3.one * t.scale;

                // 底座
                AttachPart(root, $"tower-{t.shape}-{t.bottom}", mat);

                // 中部
                AttachPart(root, $"tower-{t.shape}-{t.middle}", mat);

                // 顶部/屋顶
                if (!string.IsNullOrEmpty(t.top))
                    AttachPart(root, $"tower-{t.shape}-{t.top}", mat);
                if (!string.IsNullOrEmpty(t.roof))
                    AttachPart(root, $"tower-{t.shape}-{t.roof}", mat);
                if (!string.IsNullOrEmpty(t.build))
                    AttachPart(root, $"tower-{t.shape}-{t.build}", mat);

                // 水晶装饰
                if (t.useCrystals)
                    AttachPart(root, $"tower-{t.shape}-crystals", mat);

                // 武器
                GameObject weaponObj = null;
                if (!string.IsNullOrEmpty(t.weapon))
                {
                    weaponObj = AttachPart(root, t.weapon, mat);
                }

                // 射程指示器
                var ri = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ri.name = "RangeIndicator";
                ri.transform.SetParent(root.transform, false);
                ri.transform.localPosition = Vector3.zero;
                ri.transform.localScale = new Vector3(0.2f, 0.05f, 0.2f);
                Object.DestroyImmediate(ri.GetComponent<Collider>());
                var riMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/RangeIndicator_Mat.mat");
                if (riMat != null) ri.GetComponent<Renderer>().material = riMat;
                ri.SetActive(false);

                // 发射点（在武器位置）
                var fp = new GameObject("FirePoint");
                fp.transform.SetParent(root.transform, false);
                fp.transform.localPosition = weaponObj != null
                    ? weaponObj.transform.localPosition + Vector3.up * 0.5f + Vector3.forward * 0.3f
                    : new Vector3(0, 1.5f, 0.5f);

                // 添加组件
                var tb = root.AddComponent<TowerBase>();
                var tc = root.AddComponent<TowerController>();
                var tu = root.AddComponent<TowerUpgrade>();

                SavePrefab(root, t.prefabName);
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject AttachPart(GameObject root, string modelName, Material mat)
        {
            string modelPath = $"{MODEL_DIR}/Towers/{modelName}.fbx";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model == null) { Debug.LogWarning($"[ModelImporter] Missing part: {modelPath}"); return null; }

            var go = Object.Instantiate(model, root.transform, false);
            go.name = modelName;
            var r = go.GetComponentInChildren<Renderer>(true);
            if (r != null) r.sharedMaterial = mat;
            return go;
        }

        // ──────────────────────────────────────────────
        // 敌人预制体
        // ──────────────────────────────────────────────

        private static void CreateEnemyPrefabs(Material mat)
        {
            var colors = new System.Collections.Generic.Dictionary<string, Color>
            {
                ["Enemy_Basic"]   = new Color(0.8f, 0.2f, 0.2f),
                ["Enemy_Fast"]    = new Color(0.9f, 0.8f, 0.1f),
                ["Enemy_Heavy"]   = new Color(0.5f, 0.3f, 0.3f),
                ["Enemy_Flying"]  = new Color(0.1f, 0.7f, 0.8f),
                ["Enemy_Boss"]    = new Color(0.8f, 0.1f, 0.8f),
                ["Enemy_Stealth"] = new Color(0.2f, 0.2f, 0.25f),
                ["Enemy_Healer"]  = new Color(0.2f, 0.7f, 0.3f),
                ["Enemy_Armored"] = new Color(0.5f, 0.5f, 0.5f),
                ["Enemy_Regen"]   = new Color(0.1f, 0.6f, 0.4f),
            };

            foreach (var e in Enemies)
            {
                string modelPath = $"{MODEL_DIR}/Enemies/{e.modelName}.fbx";
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                if (model == null) { Debug.LogWarning($"[ModelImporter] Missing enemy: {modelPath}"); continue; }

                var go = Object.Instantiate(model);
                go.name = e.prefabName;
                go.transform.localScale = Vector3.one * e.scale;

                // 附加武器子模型
                foreach (var w in EnemyWeapons)
                {
                    if (e.modelName != w.enemyName) continue;
                    string wpPath = $"{MODEL_DIR}/Enemies/{w.weaponName}.fbx";
                    var wpModel = AssetDatabase.LoadAssetAtPath<GameObject>(wpPath);
                    if (wpModel != null)
                    {
                        var wp = Object.Instantiate(wpModel, go.transform, false);
                        wp.transform.localPosition = new Vector3(0, w.offsetY, 0.5f);
                    }
                }

                // 材质/颜色
                var renderers = go.GetComponentsInChildren<Renderer>();
                Color col;
                if (!colors.TryGetValue(e.prefabName, out col))
                    col = new Color(0.8f, 0.2f, 0.2f);

                foreach (var r in renderers)
                {
                    r.sharedMaterial = Object.Instantiate(mat);
                    r.sharedMaterial.color = col;
                }

                // 添加 EnemyBase
                var eb = go.GetComponent<Enemy.EnemyBase>();
                if (eb == null) eb = go.AddComponent<Enemy.EnemyBase>();

                SavePrefab(go, e.prefabName);
                Object.DestroyImmediate(go);
            }
        }

        // ──────────────────────────────────────────────
        // 工具
        // ──────────────────────────────────────────────

        private static void SavePrefab(GameObject go, string name)
        {
            string path = $"{PREFAB_DIR}/{name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null)
            {
                PrefabUtility.SaveAsPrefabAsset(go, path, out bool success);
                if (success) Debug.Log($"[ModelImporter] Updated prefab: {name}");
            }
            else
            {
                PrefabUtility.SaveAsPrefabAsset(go, path, out bool success);
                if (success) Debug.Log($"[ModelImporter] Created prefab: {name}");
            }
        }

        [MenuItem("Tower Defense/Assets/Cleanup Temp Models")]
        public static void CleanupModelCopies()
        {
            foreach (var dir in new[] { $"{MODEL_DIR}/Towers", $"{MODEL_DIR}/Enemies", $"{MODEL_DIR}/Projectiles" })
            {
                if (AssetDatabase.IsValidFolder(dir))
                    AssetDatabase.DeleteAsset(dir);
            }
            Debug.Log("[ModelImporter] Temp models cleaned up.");
        }
    }
}
