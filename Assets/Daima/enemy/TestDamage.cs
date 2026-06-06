using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TestDemege : MonoBehaviour
{
    private enemyHP enemyHP;
    [Header("∂‘µ–»Àµƒ…À∫¶")]
    public float damage = 1;
    void Start()
    {
        enemyHP = GetComponent<enemyHP>();
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            enemyHP.ChangeHP(-damage);
        }
    }
}
