using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Wave
{
    [Header("波次详情")]
    public int enemyCount;
    public float spawnInterval;//一波内两只怪的生成间隔
    public float nextWaveDelay;//下一波间隔
}

