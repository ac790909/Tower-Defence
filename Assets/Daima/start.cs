using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class start : MonoBehaviour
{
    [Header("敌人预制体")]
    public GameObject enemyPrefab; // 敌人的预制件
    [Header("生成参数")]
    public float spawnInterval = 2f; // 每2秒出一个怪

    public pathManager pathManager;
    public List<Wave> waves;

    private int currentWave = 0;
    private int currentWaveSpawnedCount = 0;  //当前波敌人总数
    private int maxEnemyCount = 0;
    private float timer = 0f;
    private bool waitingNextWave = false;

    void Start()
    {
        if (waves.Count > 0)
        {
            currentWaveSpawnedCount = waves[0].enemyCount;
            foreach( Wave wave in waves)
            {
                maxEnemyCount += wave.enemyCount;
                enemyManager.Instance.totalSpawnedEnemy+= wave.enemyCount;
            }
            
        }
    }
    void Update()
    {
        if (waitingNextWave || currentWave >= waves.Count)
            return;

        timer += Time.deltaTime;
        Wave wave = waves[currentWave];
        if (currentWaveSpawnedCount > 0)
        {
            if (timer >= spawnInterval)
            {
                currentWaveSpawnedCount--;
                SpawnEnemy();
                timer = 0f;
                enemyManager.Instance.currentEnemyNum++;
            }
        }
        else
        {
            StartCoroutine(NextWave());
        }
    }

    void SpawnEnemy()
    {
        GameObject enemy =Instantiate(enemyPrefab,transform.position, Quaternion.identity);

        enemyMove move =enemy.GetComponent<enemyMove>();

        move.waypoints = pathManager.wayPoints;
        move.Init();
    }
    IEnumerator NextWave()
    {
        waitingNextWave = true;

        yield return new WaitForSeconds(waves[currentWave].nextWaveDelay);

        currentWave++;
        if (currentWave < waves.Count)
        {
            currentWaveSpawnedCount = waves[currentWave].enemyCount;
        }
        waitingNextWave = false;
    }
}
