using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LaserTower : TowerBase
{
    [Header("激光塔专属")]
    public LineRenderer laserLine;       // 激光线渲染器
    public float damageMultiplier = 0.5f;// 每秒伤害倍率（叠加）
    public float maxMultiplier = 5f;     // 最大伤害倍率
    public float resetTime = 2f;         // 切换目标后重置倍率的时间

    private float currentMultiplier = 1f;// 当前伤害倍率
    private float resetTimer;            // 重置计时器
    private Transform lastTarget;        // 上一个目标

    protected override void Awake()
    {
        base.Awake();
        if (laserLine != null)
        {
            laserLine.enabled = false;
        }
    }

    protected override void Update()
    {
        base.Update();

        // 处理激光显示和倍率重置
        if (targetEnemy != null)
        {
            // 目标变化时重置倍率
            if (lastTarget != targetEnemy)
            {
                currentMultiplier = 1f;
                resetTimer = resetTime;
                lastTarget = targetEnemy;
            }
            // 持续锁定目标时叠加倍率
            else if (resetTimer > 0)
            {
                resetTimer -= Time.deltaTime;
                currentMultiplier = Mathf.Min(currentMultiplier + damageMultiplier * Time.deltaTime, maxMultiplier);
            }

            // 显示激光
            if (laserLine != null)
            {
                laserLine.enabled = true;
                laserLine.SetPosition(0, transform.position + Vector3.up);
                laserLine.SetPosition(1, targetEnemy.position + Vector3.up);
            }
        }
        else
        {
            // 隐藏激光
            if (laserLine != null)
            {
                laserLine.enabled = false;
            }
            currentMultiplier = 1f;
            lastTarget = null;
        }
    }

    protected override void Attack()
    {
        if (targetEnemy == null) return;

        // 计算当前伤害（基础伤害 * 叠加倍率）
        float currentDamage = baseDamage * currentMultiplier;

        // 获取敌人血量组件并造成伤害
        enemyHP enemyHp = targetEnemy.GetComponent<enemyHP>();
        if (enemyHp != null)
        {
            enemyHp.ChangeHP(-currentDamage);
        }

        Debug.Log($"激光塔对{targetEnemy.name}造成{currentDamage}伤害（倍率：{currentMultiplier:F1}）");
    }

    protected override void OnDrawGizmosSelected()
    {
        base.OnDrawGizmosSelected();
        // 绘制激光线Gizmos
        if (targetEnemy != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(transform.position + Vector3.up, targetEnemy.position + Vector3.up);
        }
    }
}