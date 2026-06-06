using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class NumUi : MonoBehaviour
{
    public TMP_Text numText;
    private void Update()
    {
        numText.text = "Enemy:" + enemyManager.Instance.currentEnemyNum + "/" + enemyManager.Instance.totalSpawnedEnemy + "|HP:"+BaseHP.Instance.baseHP;
    }
}
