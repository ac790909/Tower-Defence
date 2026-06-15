using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using TowerDefense.Tower;
using UnityEditor.SceneManagement;
using TowerDefense.Enemy;
using TowerDefense.UI.Codex;
using TMPro;
using System.IO;

namespace TowerDefense.Editor
{
    /// <summary>
    /// 生成图鉴场景 + 数据库资产。
    /// </summary>
    public static class CodexSceneGen
    {
        [MenuItem("Tower Defense/Codex/1. Generate Database")]
        public static void CreateDatabase()
        {
            string path = "Assets/Configs/CodexDatabase.asset";
            var existing = AssetDatabase.LoadAssetAtPath<CodexDatabase>(path);
            if (existing != null)
            {
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.Refresh();
            }

            var db = ScriptableObject.CreateInstance<CodexDatabase>();

            // 加载所有塔
            var towerGuids = AssetDatabase.FindAssets("t:TowerDefense.Tower.TowerConfig");
            var towerList = new System.Collections.Generic.List<TowerConfig>();
            foreach (var g in towerGuids)
            {
                var cfg = AssetDatabase.LoadAssetAtPath<TowerConfig>(AssetDatabase.GUIDToAssetPath(g));
                if (cfg != null) towerList.Add(cfg);
            }
            db.towerConfigs = towerList.ToArray();

            // 加载所有敌人
            var enemyGuids = AssetDatabase.FindAssets("t:TowerDefense.Enemy.EnemyConfig");
            var enemyList = new System.Collections.Generic.List<EnemyConfig>();
            foreach (var g in enemyGuids)
            {
                var cfg = AssetDatabase.LoadAssetAtPath<EnemyConfig>(AssetDatabase.GUIDToAssetPath(g));
                if (cfg != null) enemyList.Add(cfg);
            }
            db.enemyConfigs = enemyList.ToArray();

            AssetDatabase.CreateAsset(db, path);
            AssetDatabase.SaveAssets();
            Debug.Log($"Codex database created: {db.towerConfigs.Length} towers, {db.enemyConfigs.Length} enemies");
        }

        /// <summary>确保"PreviewLayer"（Layer 8）存在，用于 3D 预览相机</summary>
        private static void EnsurePreviewLayer()
        {
            const int TARGET_LAYER = 8;
            string existing = LayerMask.LayerToName(TARGET_LAYER);
            if (!string.IsNullOrEmpty(existing)) return; // 已存在

            // 通过 TagManager 添加层
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");
            if (layers == null || layers.arraySize <= TARGET_LAYER) return;

            var layerProp = layers.GetArrayElementAtIndex(TARGET_LAYER);
            if (string.IsNullOrEmpty(layerProp.stringValue))
            {
                layerProp.stringValue = "PreviewLayer";
                tagManager.ApplyModifiedProperties();
                Debug.Log("Created Layer 8: PreviewLayer");
            }
        }

        [MenuItem("Tower Defense/Codex/2. Generate Scene")]
        public static void CreateCodexScene()
        {
            EnsurePreviewLayer(); // 必须先确保 Layer 8 存在

            EnsureFolder("Assets/Scenes");
            string path = "Assets/Scenes/Codex.unity";

            // 先确保数据库存在
            var db = AssetDatabase.LoadAssetAtPath<CodexDatabase>("Assets/Configs/CodexDatabase.asset");
            if (db == null) CreateDatabase();
            db = AssetDatabase.LoadAssetAtPath<CodexDatabase>("Assets/Configs/CodexDatabase.asset");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            scene.name = "Codex";

            // ── 简化天空盒 ──
            var starSky = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/BOXOPHOBIC/Skybox Cubemap Extended/Demo/Materials/Skybox Cubemap Extended Night.mat");
            if (starSky != null)
            {
                starSky.SetFloat("_Exposure", 0.6f);
                starSky.SetFloat("_RotationSpeed", 0.5f);
                RenderSettings.skybox = starSky;
            }
            RenderSettings.fog = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 0.35f;

            // ── 摄像机 ──
            var camGO = UnityEngine.Camera.main?.gameObject;
            if (camGO == null) { camGO = new GameObject("MainCamera"); camGO.AddComponent<UnityEngine.Camera>(); camGO.AddComponent<AudioListener>(); }
            camGO.tag = "MainCamera";
            // 摄像机从终点方向看向起点（从 +Z 看回 -Z）
            camGO.transform.position = new Vector3(0, 6, 22);
            camGO.transform.LookAt(new Vector3(0, 0, 7));
            var camComp = camGO.GetComponent<UnityEngine.Camera>();
            camComp.clearFlags = CameraClearFlags.Skybox;
            camComp.fieldOfView = 50;

            // ── 灯光 ──
            var lightGO = GameObject.Find("Directional Light");
            if (lightGO == null) { lightGO = new GameObject("Directional Light"); lightGO.AddComponent<Light>().type = LightType.Directional; }
            lightGO.transform.rotation = Quaternion.Euler(20, 180, 0);
            var lightComp = lightGO.GetComponent<Light>();
            lightComp.intensity = 0.8f;
            lightComp.shadowStrength = 0.2f;
            lightComp.color = new Color(0.8f, 0.8f, 0.9f);

            // ── 简单地面 ──
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Ground";
            ground.transform.position = new Vector3(0, -0.1f, 12);
            ground.transform.localScale = new Vector3(20, 0.1f, 20);
            var gr = ground.GetComponent<Renderer>();
            gr.sharedMaterial = new Material(Shader.Find("Standard"));
            gr.sharedMaterial.color = new Color(0.08f, 0.10f, 0.08f);

            // ── 必要系统 ──
            // 只有 EnemyPool + ProjectilePool 供演示用
            new GameObject("EnemyPool").AddComponent<TowerDefense.Enemy.EnemyPool>();
            new GameObject("ProjectilePool").AddComponent<TowerDefense.Projectile.ProjectilePool>();

            // ── EventSystem ──
            if (Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var esGO = new GameObject("EventSystem");
                esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
                esGO.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }

            // ── 图鉴面板（自包含 Canvas） ──
            var codexGO = new GameObject("CodexPanel");
            var codexCanvas = codexGO.AddComponent<Canvas>();
            codexCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            codexCanvas.sortingOrder = 99;
            codexGO.AddComponent<CanvasScaler>();
            codexGO.AddComponent<GraphicRaycaster>();
            var codexPanel = codexGO.AddComponent<CodexPanel>();
            var cSo = new SerializedObject(codexPanel);
            cSo.FindProperty("database").objectReferenceValue = db;
            cSo.ApplyModifiedProperties();

            // 自动打开图鉴
            System.Type aoType = System.Type.GetType("TowerDefense.UI.Codex.CodexAutoOpener, Game.Runtime");
            if (aoType != null) codexGO.AddComponent(aoType);

            // ── 保存 ──
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log($"Codex scene created at {path}");
        }

        [MenuItem("Tower Defense/Codex/3. Generate All")]
        public static void CreateAll()
        {
            CreateDatabase();
            CreateCodexScene();
        }

        private static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                string parent = Path.GetDirectoryName(path);
                string folder = Path.GetFileName(path);
                if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
                AssetDatabase.CreateFolder(parent, folder);
            }
        }
    }

}
