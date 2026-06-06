using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ArcherTower : TowerBase
{
    [Header("弓箭手专属")]
    public GameObject arrowPrefab;       // 箭预制体
    public Transform firePoint;          // 发射点
    public bool canAttackFlying = true;  // 能否攻击飞行敌人

    protected override void FindTarget()
    {
        Collider[] colliders = Physics.OverlapSphere(transform.position, attackRange, enemyLayer);
        if (colliders.Length > 0)
        {
            // 优先筛选飞行敌人（如果敌人有Flying标签）
            foreach (var col in colliders)
            {
                if (canAttackFlying && col.CompareTag("FlyingEnemy"))
                {
                    targetEnemy = col.transform;
                    return;
                }
            }
            // 没有飞行敌人则选普通敌人
            targetEnemy = colliders[0].transform;
        }
        else
        {
            targetEnemy = null;
        }
    }

    protected override void Attack()
    {
        if (arrowPrefab == null || firePoint == null || targetEnemy == null) return;

        // 生成箭并朝向敌人
        GameObject arrow = Instantiate(arrowPrefab, firePoint.position, Quaternion.identity);
        Arrow arrowScript = arrow.GetComponent<Arrow>();
        if (arrowScript != null)
        {
            arrowScript.SetTarget(targetEnemy, baseDamage);
        }

        // 简单的朝向敌人
        Vector3 dir = targetEnemy.position - transform.position;
        dir.y = 0; // 保持水平朝向
        transform.rotation = Quaternion.LookRotation(dir);
    }
}