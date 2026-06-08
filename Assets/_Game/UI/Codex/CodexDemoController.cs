using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TowerDefense.Enemy;
using TowerDefense.Tower;

namespace TowerDefense.UI.Codex
{
    /// <summary>
    /// 图鉴演示 — 直线迷宫竞技场。
    /// 两侧是墙，中央是路径，炮塔建在墙上，敌人沿路行走。
    /// </summary>
    public class CodexDemoController : MonoBehaviour
    {
        public CodexDatabase database;

        private GameObject arenaRoot;
        private List<GameObject> spawnedEnemies = new List<GameObject>();
        private GameObject spawnedTower;
        private GameObject spawnedFriendTower;
        private CodexEntry currentEntry;
        private bool isPlaying;
        private Coroutine currentDemo;

        private const float CELL = 2f;
        private const float WALL_TOP_Y = 1.2f;

        private void EnsureArena()
        {
            if (arenaRoot != null) return;
            arenaRoot = new GameObject("DemoArena");

            // 竞技场中心在 (0, 0, 12)
            Vector3 center = new Vector3(0, 0, 12);

            // ── 地面 ──
            CreateBlock(arenaRoot.transform, "Ground",
                center + new Vector3(0, -0.1f, 0),
                new Vector3(12, 0.1f, 20), new Color(0.12f, 0.15f, 0.10f));

            // ── 中央路径（2格宽，沿 Z 轴） ──
            for (int z = -5; z <= 5; z++)
            {
                // 路径块 (x=0 为中心)
                CreateBlock(arenaRoot.transform, $"Path_{z}",
                    center + new Vector3(0, 0.01f, z * CELL + CELL * 0.5f),
                    new Vector3(CELL - 0.2f, 0.02f, CELL - 0.2f),
                    new Color(0.65f, 0.52f, 0.30f)); // 沙色
            }

            // ── 两侧墙体 ──
            // 左侧墙 (x = -CELL)
            for (int z = -5; z <= 5; z++)
                BuildWall(arenaRoot.transform, center.x - CELL, center.z + z * CELL + CELL * 0.5f);
            // 右侧墙 (x = CELL)
            for (int z = -5; z <= 5; z++)
                BuildWall(arenaRoot.transform, center.x + CELL, center.z + z * CELL + CELL * 0.5f);

            // ── 两端封墙 ──
            for (int x = -1; x <= 1; x++)
            {
                BuildWall(arenaRoot.transform, center.x + x * CELL, center.z - 6 * CELL);
                BuildWall(arenaRoot.transform, center.x + x * CELL, center.z + 6 * CELL);
            }

            // ── 出生点（左侧 z=-5） ──
            var sp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            sp.name = "DemoSpawn";
            sp.transform.SetParent(arenaRoot.transform);
            sp.transform.position = center + new Vector3(0, 0.1f, -5f);
            sp.transform.localScale = new Vector3(0.4f, 0.15f, 0.4f);
            sp.GetComponent<Renderer>().sharedMaterial.color = Color.red;
            Object.DestroyImmediate(sp.GetComponent<Collider>());

            // ── 终点（右侧 z=5） ──
            var tp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tp.name = "DemoTarget";
            tp.transform.SetParent(arenaRoot.transform);
            tp.transform.position = center + new Vector3(0, 0.1f, 5f);
            tp.transform.localScale = new Vector3(0.4f, 0.3f, 0.4f);
            tp.GetComponent<Renderer>().sharedMaterial.color = Color.green;
            Object.DestroyImmediate(tp.GetComponent<Collider>());

            arenaRoot.SetActive(false);
        }

        private void BuildWall(Transform parent, float wx, float wz)
        {
            // 基座
            CreateBlock(parent, "WBase", new Vector3(wx, 0.15f, wz),
                new Vector3(CELL, 0.3f, CELL), new Color(0.03f, 0.02f, 0.01f));
            // 墙身
            CreateBlock(parent, "WBody", new Vector3(wx, 0.65f, wz),
                new Vector3(CELL, 0.65f, CELL), new Color(0.65f, 0.28f, 0.08f));
            // 墙帽
            CreateBlock(parent, "WCap", new Vector3(wx, 1.075f, wz),
                new Vector3(CELL + 0.5f, 0.2f, CELL + 0.5f), new Color(0.90f, 0.78f, 0.50f));
            // 顶部草冠
            CreateBlock(parent, "WTop", new Vector3(wx, WALL_TOP_Y, wz),
                new Vector3(CELL - 0.3f, 0.1f, CELL - 0.3f), new Color(0.08f, 0.62f, 0.04f));
        }

        private GameObject CreateBlock(Transform parent, string name, Vector3 pos, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Standard")) { color = color };
            return go;
        }

        private UnityEngine.Camera mainCam;
        private Transform mainCamTransform;
        private Vector3 savedCamPos;
        private Quaternion savedCamRot;
        private float savedFov;
        private bool savedCamState;

        // 固定演示视角 — 从上方俯瞰竞技场（路径范围 z=3~23，中心 z=12）
        private static readonly Vector3 DEMO_CAM_POS = new Vector3(0, 12, -6);
        private static readonly Vector3 DEMO_CAM_LOOK = new Vector3(0, 1, 12);
        private static readonly float DEMO_CAM_FOV = 50f;

        // ── 公开接口 ──

        public void StartTowerDemo(CodexEntry entry)
        {
            // 停止任何正在运行的旧演示，清理残留对象
            if (isPlaying) StopDemo();
            SaveCameraState();
            currentEntry = entry;
            isPlaying = true;
            EnsureArena();
            arenaRoot.SetActive(true);
            currentDemo = StartCoroutine(DoTowerDemo(entry));
        }

        public void StartEnemyDemo(CodexEntry entry)
        {
            if (isPlaying) return;
            SaveCameraState();
            currentEntry = entry;
            isPlaying = true;
            EnsureArena();
            arenaRoot.SetActive(true);
            currentDemo = StartCoroutine(DoEnemyDemo(entry));
        }

        public void StopDemo()
        {
            if (currentDemo != null) StopCoroutine(currentDemo);
            RestoreCameraState();
            Cleanup();
            if (arenaRoot != null) arenaRoot.SetActive(false);
            isPlaying = false;
            currentEntry = null;
        }

        public bool IsPlaying => isPlaying;
        public System.Action OnDemoComplete;

        // ── 炮塔演示 ──
        private IEnumerator DoTowerDemo(CodexEntry entry)
        {
            yield return null;

            Vector3 center = new Vector3(0, 0, 12);

            // 炮塔建在左侧墙上，靠近终点（z=3f）
            if (entry.towerConfig != null && entry.towerConfig.modelPrefab != null)
            {
                Vector3 towerPos = center + new Vector3(-CELL, WALL_TOP_Y, 3f);
                spawnedTower = Instantiate(entry.towerConfig.modelPrefab, towerPos, Quaternion.identity);
                spawnedTower.tag = "Tower";

                var tb = spawnedTower.GetComponent<TowerBase>();
                if (tb != null)
                {
                    tb.Initialize(entry.towerType, entry.towerConfig);
                    tb.OnPlaced();
                }

                // 增益塔演示：在旁边生成一个友方炮塔来接受增益
                if (entry.towerType == "Buff")
                {
                    // 找箭塔模型作为被增益对象
                    var arrowCfg = FindTowerConfig("Arrow");
                    var arrowPrefab = arrowCfg != null ? arrowCfg.modelPrefab : null;
                    if (arrowPrefab != null)
                    {
                        Vector3 friendPos = center + new Vector3(CELL, WALL_TOP_Y, 1f);
                        var friend = Instantiate(arrowPrefab, friendPos, Quaternion.identity);
                        friend.tag = "Tower";
                        var friendTb = friend.GetComponent<TowerBase>();
                        if (friendTb != null)
                        {
                            friendTb.Initialize("Arrow", arrowCfg);
                            friendTb.OnPlaced();
                        }
                        spawnedFriendTower = friend;
                    }
                }
            }

            // 持续生成被克制敌人
            float timer = 0;
            int spawnCount = 0;
            int maxSpawns = 6;
            EnemyConfig weakCfg = FindWeakEnemyForTower(entry);

            while (spawnCount < maxSpawns && isPlaying)
            {
                timer += Time.deltaTime;
                if (timer >= 1.8f)
                {
                    timer = 0;
                    SpawnEnemy(weakCfg, center);
                    spawnCount++;
                }
                yield return null;
            }

            yield return new WaitForSeconds(5f);
            Cleanup();
            arenaRoot.SetActive(false);
            isPlaying = false;
            OnDemoComplete?.Invoke();
        }

        // ── 敌人演示 ──
        private IEnumerator DoEnemyDemo(CodexEntry entry)
        {
            yield return null;

            Vector3 center = new Vector3(0, 0, 12);
            float timer = 0;
            int count = 0;
            int maxCount = 3;

            while (count < maxCount && isPlaying)
            {
                timer += Time.deltaTime;
                if (timer >= 1.5f)
                {
                    timer = 0;
                    SpawnEnemy(entry.enemyConfig, center);
                    count++;
                }
                yield return null;
            }

            yield return new WaitForSeconds(4f);
            Cleanup();
            arenaRoot.SetActive(false);
            isPlaying = false;
            OnDemoComplete?.Invoke();
        }

        private void SpawnEnemy(EnemyConfig cfg, Vector3 center)
        {
            if (cfg == null) return;

            Vector3 spawnPos = center + new Vector3(0, 0.1f, -5f);
            Vector3 targetPos = center + new Vector3(0, 0.1f, 5f);

            GameObject go;
            if (cfg.modelPrefab != null)
                go = Instantiate(cfg.modelPrefab, spawnPos, Quaternion.identity);
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                go.transform.position = spawnPos;
                Object.DestroyImmediate(go.GetComponent<Collider>());
            }

            go.tag = "Enemy";
            // prefab 可能已包含 EnemyBase，不要重复添加
            var eb = go.GetComponent<EnemyBase>();
            if (eb == null) eb = go.AddComponent<EnemyBase>();
            var path = new List<Vector3> { spawnPos, targetPos };
            eb.Initialize(path, cfg);

            spawnedEnemies.Add(go);
            Destroy(go, 10f);
        }

        private EnemyConfig FindWeakEnemyForTower(CodexEntry tower)
        {
            if (database == null || database.enemyConfigs == null) return null;

            var cfg = tower.towerConfig;
            if (cfg == null) return FallbackEnemy();

            // 箭塔：演示对空
            if (cfg.canAttackAir)
                foreach (var c in database.enemyConfigs)
                    if (c != null && c.isFlying) return c;

            // 如果有 counterAbility 能力（禁疗/破甲/反隐），优先选能展示该能力的敌人
            var cs = tower.counters ?? "";
            if (cs.Contains("禁疗"))
            {
                foreach (var c in database.enemyConfigs)
                    if (c != null && (c.enemyName == "Enemy_Regen" || c.enemyName == "Enemy_Healer"))
                        return c;
            }
            if (cs.Contains("反隐"))
            {
                foreach (var c in database.enemyConfigs)
                    if (c != null && c.enemyName == "Enemy_Stealth")
                        return c;
            }

            // 根据攻击类型选择可以被展示的敌人（考虑塔能否杀死）
            EnemyConfig best = null;
            float bestMul = -1f;

            foreach (var c in database.enemyConfigs)
            {
                if (c == null) continue;

                // 演示炮塔等级1，无升阶能力（CounterAbility=None）。
                // 有伤害减免能力的敌人（ArmoredAbility）必须跳过，否则打不死。
                if (HasDamageReductionAbility(c))
                    continue;

                float mul = TowerController.GetArmorMultiplier(cfg.attackType, c.armorTypes);

                // 检查炮塔能否在合理时间内击杀此敌人
                var stats = cfg.GetStats(1);
                if (stats != null && stats.damage > 0)
                {
                    float expectedDamage = stats.damage * mul;
                    // 链式攻击（特斯拉）：算链击总伤害 = damage * (1 + 0.8 + 0.64 + ...) ≈ 5x
                    if (cfg.attackStrategy != null && !cfg.attackStrategy.RequiresProjectile
                        && cfg.attackStrategy.strategyName != null && cfg.attackStrategy.strategyName.Contains("链式"))
                    {
                        int chain = (stats.maxPierceCount > 0) ? stats.maxPierceCount : 5;
                        float chainTotal = 0f;
                        for (int i = 0; i < chain; i++)
                            chainTotal += Mathf.Pow(0.8f, i);
                        expectedDamage *= chainTotal;
                    }
                    // 如果预计伤害不足以击杀敌人，降低优先级
                    if (expectedDamage < c.baseMaxHealth * 0.6f)
                        mul *= 0.5f; // 大幅降低权重
                }

                if (mul > bestMul)
                {
                    bestMul = mul;
                    best = c;
                }
            }

            // 如果最佳目标仍然打不过，回退到 Basic
            if (best != null)
            {
                var stats = cfg.GetStats(1);
                if (stats != null && stats.damage > 0)
                {
                    float mul = TowerController.GetArmorMultiplier(cfg.attackType, best.armorTypes);
                    float dmgPerHit = stats.damage * mul;
                    // 链式攻击特殊计算
                    if (cfg.attackStrategy != null && !cfg.attackStrategy.RequiresProjectile
                        && cfg.attackStrategy.strategyName != null && cfg.attackStrategy.strategyName.Contains("链式"))
                    {
                        int chain = (stats.maxPierceCount > 0) ? stats.maxPierceCount : 5;
                        dmgPerHit = 0f;
                        for (int i = 0; i < chain; i++)
                            dmgPerHit += stats.damage * mul * Mathf.Pow(0.8f, i);
                    }
                    if (dmgPerHit < best.baseMaxHealth * 0.5f)
                        return FallbackEnemy();
                }
            }

            return best ?? FallbackEnemy();
        }

        /// <summary>检查敌人是否有伤害减免能力（装甲能力）</summary>
        private bool HasDamageReductionAbility(EnemyConfig cfg)
        {
            if (cfg.abilityPrefabs == null || cfg.abilityPrefabs.Length == 0) return false;
            // 检查能力预制体名称是否包含 "Armored"
            foreach (var prefab in cfg.abilityPrefabs)
            {
                if (prefab != null && prefab.name != null && prefab.name.Contains("Armored"))
                    return true;
            }
            return false;
        }

        private EnemyConfig FallbackEnemy()
        {
            if (database == null || database.enemyConfigs == null) return null;
            foreach (var c in database.enemyConfigs)
                if (c != null && c.enemyName == "Enemy_Basic") return c;
            return database.enemyConfigs.Length > 0 ? database.enemyConfigs[0] : null;
        }

        private void Cleanup()
        {
            foreach (var e in spawnedEnemies) if (e != null) Destroy(e);
            spawnedEnemies.Clear();
            if (spawnedTower != null) Destroy(spawnedTower);
            if (spawnedFriendTower != null) Destroy(spawnedFriendTower);
        }

        private TowerConfig FindTowerConfig(string type)
        {
            if (database == null || database.towerConfigs == null) return null;
            foreach (var c in database.towerConfigs)
                if (c != null && c.towerType == type) return c;
            return null;
        }

        private void SaveCameraState()
        {
            mainCam = UnityEngine.Camera.main;
            if (mainCam == null) { savedCamState = false; return; }
            mainCamTransform = mainCam.transform;
            savedCamPos = mainCamTransform.position;
            savedCamRot = mainCamTransform.rotation;
            savedFov = mainCam.fieldOfView;
            savedCamState = true;

            // 设置演示视角（透视，从上方俯瞰竞技场）
            mainCamTransform.position = DEMO_CAM_POS;
            mainCamTransform.LookAt(DEMO_CAM_LOOK);
            mainCam.fieldOfView = DEMO_CAM_FOV;
        }

        private void RestoreCameraState()
        {
            if (!savedCamState || mainCamTransform == null) return;
            mainCamTransform.position = savedCamPos;
            mainCamTransform.rotation = savedCamRot;
            if (mainCam != null) mainCam.fieldOfView = savedFov;
            savedCamState = false;
        }
    }
}
