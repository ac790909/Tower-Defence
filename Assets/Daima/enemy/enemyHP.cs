using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class enemyHP : MonoBehaviour
{
    [Header("最大生命值")]
    public float maxHealth = 100;

    [Header("当前生命值")]
    public float currentHealth;
    private void Awake()
    {
        currentHealth = maxHealth;
    }
    public void ChangeHP(float count)
    {
        currentHealth += count;

        Debug.Log(
            gameObject.name +
            "受到伤害：" +
            count +
            " 当前血量：" +
            currentHealth);

        if (currentHealth <= 0)
        {
            Die();
        }
    }
    private void Die()
    {
        Debug.Log(gameObject.name + "死亡");

        Destroy(gameObject);
    }
}
