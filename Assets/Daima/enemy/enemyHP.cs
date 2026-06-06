using UnityEngine;

public class enemyHP : MonoBehaviour
{
    [Header("敌人基础血量")]
    public float maxHP = 100;
    public float currentHP;

    // 关键：防止重复死亡
    private bool isDead = false;

    void Start()
    {
        currentHP = maxHP;
        isDead = false;
    }

    // 受伤 / 加血
    public void ChangeHP(float value)
    {
        // 已经死了 → 不再接受任何伤害
        if (isDead) return;

        currentHP += value;

        // 血不能超过最大值
        currentHP = Mathf.Clamp(currentHP, 0, maxHP);

        // 死亡判断
        if (currentHP <= 0)
        {
            Die();
        }
    }

    // 死亡逻辑
    void Die()
    {
        isDead = true;

        // 停止移动（你原有脚本）
        enemyMove move = GetComponent<enemyMove>();
        if (move != null)
        {
            move.enabled = false;
        }

        // 销毁敌人（解决不消失问题！）
        Destroy(gameObject, 0.1f);
    }
}