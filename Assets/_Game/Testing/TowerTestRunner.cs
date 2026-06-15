using UnityEngine;
using System.Collections;
using TowerDefense.Core;
using TowerDefense.Level;
using TowerDefense.Economy;
using TowerDefense.Tower;

namespace TowerDefense.Testing
{
    /// <summary>
    /// 单塔测试运行器 — 放塔、升级、手动控制波次、验证行为
    /// </summary>
    public class TowerTestRunner : MonoBehaviour
    {
        [Header("测试目标")]
        public string targetTowerType = "Arrow";

        private TowerPlacer towerPlacer;
        private LevelManager levelManager;
        private GameManager gameManager;
        private GameObject placedTower;

        private void Start()
        {
            StartCoroutine(RunTest());
        }

        private IEnumerator RunTest()
        {
            yield return new WaitForSeconds(1.5f);

            // 获取引用
            towerPlacer = FindObjectOfType<TowerPlacer>();
            levelManager = FindObjectOfType<LevelManager>();
            gameManager = GameManager.Instance;

            if (towerPlacer == null || levelManager == null)
            {
                Debug.LogError("[Test] Missing managers!");
                yield break;
            }

            // 1. 清理旧塔
            CleanOldTowers();
            yield return new WaitForSeconds(0.3f);

            // 2. 放目标塔
            placedTower = PlaceTower(targetTowerType, new Vector3(0f, 1.25f, 0f));
            if (placedTower == null)
            {
                Debug.LogError("[Test] Failed to place tower!");
                yield break;
            }

            var towerBase = placedTower.GetComponent<TowerBase>();
            LogTowerStatus("初始", towerBase);

            // 3. 停掉自动波次
            StopAutoWave();

            // 4. Wave 1: 测试 Lv.1
            Debug.Log("=== Wave 1: Lv.1 ===");
            levelManager.StartNextWave();
            yield return new WaitForSeconds(8f);
            LogWaveResult(1, towerBase);

            // 5. 升级到 Lv.2
            UpgradeTower(0);
            LogTowerStatus("Lv.2", towerBase);

            // 6. Wave 2: 测试 Lv.2
            if (!levelManager.AllWavesComplete)
            {
                yield return new WaitForSeconds(2f);
                Debug.Log("=== Wave 2: Lv.2 ===");
                levelManager.StartNextWave();
                yield return new WaitForSeconds(8f);
                LogWaveResult(2, towerBase);
            }

            // 7. 升级到 Lv.3
            UpgradeTower(0);
            LogTowerStatus("Lv.3", towerBase);

            // 8. Wave 3: 测试 Lv.3
            if (!levelManager.AllWavesComplete)
            {
                yield return new WaitForSeconds(2f);
                Debug.Log("=== Wave 3: Lv.3 ===");
                levelManager.StartNextWave();
                yield return new WaitForSeconds(8f);
                LogWaveResult(3, towerBase);
            }

            Debug.Log("=== 测试完成 ===");
        }

        private void CleanOldTowers()
        {
            var old = GameObject.FindGameObjectsWithTag("Tower");
            foreach (var t in old) Destroy(t);
        }

        private GameObject PlaceTower(string type, Vector3 pos)
        {
            var typeNames = towerPlacer.GetType()
                .GetField("towerTypeNames", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .GetValue(towerPlacer) as string[];

            int idx = -1;
            for (int i = 0; i < typeNames.Length; i++)
                if (typeNames[i] == type) { idx = i; break; }

            if (idx < 0) return null;

            var previewField = towerPlacer.GetType()
                .GetField("previewTower", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var validField = towerPlacer.GetType()
                .GetField("isValidPlacement", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

            towerPlacer.StartPlacement(type);
            var preview = previewField.GetValue(towerPlacer) as GameObject;
            if (preview != null) preview.transform.position = pos;
            validField.SetValue(towerPlacer, true);
            towerPlacer.ConfirmPlacement();

            // 找刚放的塔
            var towers = GameObject.FindGameObjectsWithTag("Tower");
            foreach (var t in towers)
            {
                var tb = t.GetComponent<TowerBase>();
                if (tb != null && tb.TowerType == type && Vector3.Distance(t.transform.position, pos) < 0.5f)
                    return t;
            }
            return null;
        }

        private void StopAutoWave()
        {
            var field = levelManager.GetType()
                .GetField("firstWaveAutoScheduled", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (field != null) field.SetValue(levelManager, false);
        }

        private void UpgradeTower(int branch)
        {
            if (placedTower == null) return;
            var upg = placedTower.GetComponent<TowerUpgrade>();
            var tb = placedTower.GetComponent<TowerBase>();
            if (upg != null && tb != null && tb.CanUpgrade())
                upg.Upgrade(branch);
        }

        private void LogTowerStatus(string label, TowerBase tb)
        {
            var s = tb.GetCurrentStats();
            Debug.Log($"[Test] {label}: Lv.{tb.CurrentLevel}/{tb.MaxLevel} dmg={s.damage} rate={s.fireRate} range={s.range} counters={tb.ActiveCounters}");
        }

        private void LogWaveResult(int waveNum, TowerBase tb)
        {
            var eco = EconomyManager.Instance;
            int enemies = GameObject.FindGameObjectsWithTag("Enemy").Length;
            Debug.Log($"[Test] Wave {waveNum} done. Gold={eco.Gold} Lives={eco.Lives} RemainingEnemies={enemies}");
        }
    }
}
