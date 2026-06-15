using System.Collections;
using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Level;
using TowerDefense.Economy;
using TowerDefense.Tower;

public class TowerTestHelper : MonoBehaviour
{
    public string towerType = "Cannon";
    private TowerPlacer tp;
    private LevelManager lm;
    private GameManager gm;
    private GameObject tower;

    private void Start()
    {
        StartCoroutine(DoTest());
    }

    private IEnumerator DoTest()
    {
        yield return new WaitForSeconds(2f);

        tp = FindObjectOfType<TowerPlacer>();
        lm = FindObjectOfType<LevelManager>();
        gm = GameManager.Instance;

        // Block auto wave
        var f = lm.GetType().GetField("firstWaveAutoScheduled",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        if (f != null) f.SetValue(lm, false);

        // Place tower
        var typeNames = tp.GetType().GetField("towerTypeNames",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(tp) as string[];
        int idx = -1;
        for (int i = 0; i < typeNames.Length; i++)
            if (typeNames[i] == towerType) { idx = i; break; }

        tp.StartPlacement(towerType);
        var preview = (tp.GetType().GetField("previewTower",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(tp) as GameObject);
        if (preview != null) preview.transform.position = new Vector3(0f, 1.25f, 2f);
        tp.GetType().GetField("isValidPlacement",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(tp, true);
        tp.ConfirmPlacement();

        yield return new WaitForSeconds(0.5f);

        // Find our tower
        var towers = GameObject.FindGameObjectsWithTag("Tower");
        foreach (var t in towers)
        {
            var tb = t.GetComponent<TowerBase>();
            if (tb != null && tb.TowerType == towerType) { tower = t; break; }
        }

        LogStatus("初始");
        yield return new WaitForSeconds(0.5f);

        // === Wave 1: Lv.1 ===
        LogAndStartWave("Wave 1 (Lv.1)");
        yield return WaitForWaveEnd();
        gm.PauseGame();
        LogStatus("Lv.1 done");

        // === Upgrade to Lv.2 ===
        UpgradeTower(0);
        yield return new WaitForSeconds(0.5f);

        // === Wave 2: Lv.2 ===
        gm.ResumeGame();
        LogAndStartWave("Wave 2 (Lv.2)");
        yield return WaitForWaveEnd();
        gm.PauseGame();
        LogStatus("Lv.2 done");

        // === Upgrade to Lv.3 ===
        UpgradeTower(0);
        yield return new WaitForSeconds(0.5f);

        // === Wave 3: Lv.3 ===
        gm.ResumeGame();
        LogAndStartWave("Wave 3 (Lv.3)");
        yield return WaitForWaveEnd();
        gm.PauseGame();
        LogStatus("Lv.3 done");

        Debug.Log("=== " + towerType + " 测试完成 ===");
    }

    private IEnumerator WaitForWaveEnd()
    {
        while (true)
        {
            var es = GameObject.FindGameObjectsWithTag("Enemy");
            if (es.Length == 0 && !lm.AllWavesComplete) break;
            // Check if wave index changed (wave ended)
            yield return new WaitForSeconds(0.5f);
        }
        // Extra small wait to ensure last enemy's death registers
        yield return new WaitForSeconds(0.3f);
    }

    private void LogAndStartWave(string label)
    {
        var tb = tower.GetComponent<TowerBase>();
        var s = tb.GetCurrentStats();
        Debug.Log($"=== {label} ===");
        Debug.Log($"[Test] Lv.{tb.CurrentLevel}: dmg={s.damage} splash={s.splashDamage} radius={s.splashRadius} counters={tb.ActiveCounters}");
        lm.StartNextWave();
    }

    private void UpgradeTower(int branch)
    {
        var upg = tower.GetComponent<TowerUpgrade>();
        if (upg != null && upg.CanUpgradeToBranch(branch))
        {
            upg.Upgrade(branch);
            var tb = tower.GetComponent<TowerBase>();
            var s = tb.GetCurrentStats();
            Debug.Log($"[Test] Upgraded to Lv.{tb.CurrentLevel}: dmg={s.damage} counters={tb.ActiveCounters}");
        }
    }

    private void LogStatus(string label)
    {
        if (tower == null) return;
        var tb = tower.GetComponent<TowerBase>();
        var s = tb.GetCurrentStats();
        var eco = EconomyManager.Instance;
        Debug.Log($"[Test] {label}: Lv.{tb.CurrentLevel} dmg={s.damage} Gold={eco.Gold} Lives={eco.Lives}");
    }
}
