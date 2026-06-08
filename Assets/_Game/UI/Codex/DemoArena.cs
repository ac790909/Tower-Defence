using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TowerDefense.Enemy;
using TowerDefense.Tower;

namespace TowerDefense.UI.Codex
{
    /// <summary>
    /// 图鉴演示竞技场场景管理器。
    /// 场景预构建好后，此脚本负责生成炮塔/敌人 + 控制相机。
    /// </summary>
    public class DemoArena : MonoBehaviour
    {
        [Header("Config")]
        [SerializeField] private CodexDatabase database;

        [Header("References")]
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private Transform targetPoint;
        [SerializeField] private Transform towerPoint;
        [SerializeField] private Transform friendTowerPoint;
        [SerializeField] private UnityEngine.Camera arenaCamera;

        private GameObject spawnedTower;
        private GameObject spawnedFriendTower;
        private List<GameObject> spawnedEnemies = new List<GameObject>();
        private bool isPlaying;
        private System.Action onComplete;
        private Coroutine demoCoroutine;

        private const float CELL = 2f;
        private const float WALL_TOP_Y = 1.2f;

        private void Start()
        {
            var entry = DemoEntry.PendingEntry;
            if (entry != null)
            {
                StartDemo(entry);
            }
        }

        public void StartDemo(CodexEntry entry)
        {
            if (entry == null) return;

            if (entry.IsTower)
                demoCoroutine = StartCoroutine(DoTowerDemo(entry));
            else if (entry.IsEnemy)
                demoCoroutine = StartCoroutine(DoEnemyDemo(entry));
        }

        private IEnumerator DoTowerDemo(CodexEntry entry)
        {
            yield return null;
            isPlaying = true;

            if (entry.towerConfig != null && entry.towerConfig.modelPrefab != null && towerPoint != null)
            {
                spawnedTower = Instantiate(entry.towerConfig.modelPrefab, towerPoint.position, towerPoint.rotation);
                spawnedTower.tag = "Tower";

                var tb = spawnedTower.GetComponent<TowerBase>();
                if (tb != null)
                {
                    tb.Initialize(entry.towerType, entry.towerConfig);
                    tb.OnPlaced();
                }

                if (entry.towerType == "Buff" && friendTowerPoint != null)
                {
                    var arrowCfg = FindTowerConfig("Arrow");
                    var arrowPrefab = arrowCfg != null ? arrowCfg.modelPrefab : null;
                    if (arrowPrefab != null)
                    {
                        var friend = Instantiate(arrowPrefab, friendTowerPoint.position, friendTowerPoint.rotation);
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

            float timer = 0;
            int spawnCount = 0;
            int maxSpawns = 6;
            EnemyConfig weakCfg = FindWeakEnemyForTower(entry);

            Vector3 center = new Vector3(0, 0, 12);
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
            EndDemo();
        }

        private IEnumerator DoEnemyDemo(CodexEntry entry)
        {
            yield return null;
            isPlaying = true;

            float timer = 0;
            int count = 0;
            int maxCount = 3;
            Vector3 center = new Vector3(0, 0, 12);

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
            EndDemo();
        }

        private void SpawnEnemy(EnemyConfig cfg, Vector3 center)
        {
            if (cfg == null) return;

            Vector3 spawnPos = spawnPoint != null ? spawnPoint.position : center + new Vector3(0, 0.1f, -5f);
            Vector3 targetPos = targetPoint != null ? targetPoint.position : center + new Vector3(0, 0.1f, 5f);

            GameObject go;
            if (cfg.modelPrefab != null)
                go = Instantiate(cfg.modelPrefab, spawnPos, Quaternion.identity);
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                go.transform.position = spawnPos;
                DestroyImmediate(go.GetComponent<Collider>());
            }

            go.tag = "Enemy";
            var eb = go.GetComponent<EnemyBase>();
            if (eb == null) eb = go.AddComponent<EnemyBase>();
            var path = new List<Vector3> { spawnPos, targetPos };
            eb.Initialize(path, cfg);

            spawnedEnemies.Add(go);
            Destroy(go, 10f);
        }

        private void EndDemo()
        {
            isPlaying = false;
            foreach (var e in spawnedEnemies) { if (e != null) Destroy(e); }
            spawnedEnemies.Clear();
            if (spawnedTower != null) Destroy(spawnedTower);
            if (spawnedFriendTower != null) Destroy(spawnedFriendTower);

            // 返回来源场景（MainMenu 或 Codex 测试场景）
            string returnScene = DemoEntry.ReturnSceneName;
            DemoEntry.PendingEntry = null;
            UnityEngine.SceneManagement.SceneManager.LoadScene(returnScene);
        }

        public void SetOnComplete(System.Action callback) { onComplete = callback; }

        private EnemyConfig FindWeakEnemyForTower(CodexEntry tower)
        {
            if (database == null || database.enemyConfigs == null) return null;
            var cfg = tower.towerConfig;
            if (cfg == null) return FallbackEnemy();

            if (cfg.canAttackAir)
                foreach (var c in database.enemyConfigs)
                    if (c != null && c.isFlying) return c;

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

            EnemyConfig best = null;
            float bestMul = -1f;
            foreach (var c in database.enemyConfigs)
            {
                if (c == null) continue;
                if (HasDamageReductionAbility(c)) continue;

                float mul = TowerController.GetArmorMultiplier(cfg.attackType, c.armorTypes);
                var stats = cfg.GetStats(1);
                if (stats != null && stats.damage > 0)
                {
                    float expectedDamage = stats.damage * mul;
                    if (cfg.attackStrategy != null && !cfg.attackStrategy.RequiresProjectile
                        && cfg.attackStrategy.strategyName != null && cfg.attackStrategy.strategyName.Contains("链式"))
                    {
                        int chain = (stats.maxPierceCount > 0) ? stats.maxPierceCount : 5;
                        float chainTotal = 0f;
                        for (int i = 0; i < chain; i++)
                            chainTotal += Mathf.Pow(0.8f, i);
                        expectedDamage *= chainTotal;
                    }
                    if (expectedDamage < c.baseMaxHealth * 0.6f)
                        mul *= 0.5f;
                }
                if (mul > bestMul) { bestMul = mul; best = c; }
            }

            if (best != null)
            {
                var stats = cfg.GetStats(1);
                if (stats != null && stats.damage > 0)
                {
                    float mul = TowerController.GetArmorMultiplier(cfg.attackType, best.armorTypes);
                    float dmg = stats.damage * mul;
                    if (cfg.attackStrategy != null && !cfg.attackStrategy.RequiresProjectile
                        && cfg.attackStrategy.strategyName != null && cfg.attackStrategy.strategyName.Contains("链式"))
                    {
                        int chain = (stats.maxPierceCount > 0) ? stats.maxPierceCount : 5;
                        dmg = 0f;
                        for (int i = 0; i < chain; i++)
                            dmg += stats.damage * mul * Mathf.Pow(0.8f, i);
                    }
                    if (dmg < best.baseMaxHealth * 0.5f)
                        return FallbackEnemy();
                }
            }
            return best ?? FallbackEnemy();
        }

        private bool HasDamageReductionAbility(EnemyConfig cfg)
        {
            if (cfg.abilityPrefabs == null || cfg.abilityPrefabs.Length == 0) return false;
            foreach (var prefab in cfg.abilityPrefabs)
                if (prefab != null && prefab.name != null && prefab.name.Contains("Armored"))
                    return true;
            return false;
        }

        private EnemyConfig FallbackEnemy()
        {
            if (database == null || database.enemyConfigs == null) return null;
            foreach (var c in database.enemyConfigs)
                if (c != null && c.enemyName == "Enemy_Basic") return c;
            return database.enemyConfigs.Length > 0 ? database.enemyConfigs[0] : null;
        }

        private TowerConfig FindTowerConfig(string type)
        {
            if (database == null || database.towerConfigs == null) return null;
            foreach (var c in database.towerConfigs)
                if (c != null && c.towerType == type) return c;
            return null;
        }
    }

    /// <summary>跨场景传递演示条目</summary>
    public static class DemoEntry
    {
        public static CodexEntry PendingEntry { get; set; }
        public static string ReturnSceneName { get; set; } = "MainMenu";
        public static bool ShouldOpenCodexOnReturn { get; set; }
    }
}
