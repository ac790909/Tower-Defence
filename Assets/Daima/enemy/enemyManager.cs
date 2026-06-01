using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class enemyManager : MonoBehaviour
{
    public static enemyManager Instance;

    public int totalSpawnedEnemy;
    public int currentEnemyNum;
    private void Awake()
    {
        Instance = this;
    }
}
