using UnityEngine;
using UnityEditor;
using System.IO;
using TowerDefense.Tower;
using TowerDefense.Enemy;
using TowerDefense.Projectile;
using Object = UnityEngine.Object;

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
        Mat("Enemy_Basic_Mat", new Color(0.8f,0.1f,0.1f));
        Mat("Enemy_Fast_Mat", new Color(0.9f,0.9f,0.1f));
        Mat("Enemy_Heavy_Mat", new Color(0.5f,0.2f,0.2f));
        Mat("Enemy_Flying_Mat", new Color(0,0.8f,0.8f));
        Mat("Enemy_Boss_Mat", new Color(0.8f,0.1f,0.8f));
        Mat("Ground_Mat", new Color(0.3f,0.6f,0.2f));
        Mat("Projectile_Mat", Color.white);
        Mat("Base_Mat", new Color(0.8f,0.2f,0.2f));
    }

    public static void CreateTowerPrefabs()
    {
        var data = new[] {
            ("Tower_Arrow", "Tower_Arrow_Mat"), ("Tower_Cannon", "Tower_Cannon_Mat"),
            ("Tower_Magic", "Tower_Magic_Mat"), ("Tower_Sniper", "Tower_Sniper_Mat"),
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
            ri.GetComponent<Renderer>().material.color = new Color(0,1,0,0.15f);
            Object.DestroyImmediate(ri.GetComponent<SphereCollider>()); ri.SetActive(false);

            go.AddComponent<TowerBase>(); go.AddComponent<TowerAttack>();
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
        foreach (var type in new[] { "Arrow", "Cannon", "Magic", "Sniper" })
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Prefabs/Tower_{type}.prefab");
            var config = AssetDatabase.LoadAssetAtPath<TowerConfig>($"Assets/Configs/{type}TowerConfig.asset");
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

    public static void CreateProjectilePrefabs()
    {
        foreach (var type in new[] { "Arrow", "Cannon", "Magic", "Sniper" })
        {
            string p = $"Assets/Art/Prefabs/Projectile_{type}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(p) != null) continue;
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = $"Projectile_{type}"; go.transform.localScale = Vector3.one * 0.3f;
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Projectile_Mat.mat");
            if (mat != null) go.GetComponent<Renderer>().material = mat;
            go.AddComponent<ProjectileBase>();
            PrefabUtility.SaveAsPrefabAsset(go, p); Object.DestroyImmediate(go);
        }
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
}
