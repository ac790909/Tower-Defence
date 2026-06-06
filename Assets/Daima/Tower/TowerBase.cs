using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 塔类型枚举
public enum TowerType
{
    Archer,    // 弓箭手塔
    Cannon,    // 炮塔
    Laser      // 激光塔
}

// 塔的基础类，定义通用属性和方法
public abstract class TowerBase : MonoBehaviour
{
    [Header("基础属性")]
    public TowerType towerType;          // 塔类型
    public float attackRange = 5f;       // 攻击范围
    public float attackInterval = 1f;    // 攻击间隔
    public float baseDamage = 10f;       // 基础伤害

    protected Transform targetEnemy;     // 当前锁定的敌人
    protected float attackTimer;         // 攻击计时器
    protected LayerMask enemyLayer;      // 敌人图层（需在Inspector中设置为Enemy层）

    protected virtual void Awake()
    {
        enemyLayer = LayerMask.GetMask("Enemy"); // 确保敌人预制体的Layer设为Enemy
        attackTimer = attackInterval;
    }

    protected virtual void Update()
    {
        attackTimer += Time.deltaTime;

        // 优先寻找目标
        if (targetEnemy == null || !IsEnemyInRange(targetEnemy))
        {
            FindTarget();
        }

        // 目标存在且冷却完成则攻击
        if (targetEnemy != null && attackTimer >= attackInterval)
        {
            Attack();
            attackTimer = 0;
        }
    }

    // 寻找目标（子类可重写）
    protected virtual void FindTarget()
    {
        // 检测范围内所有敌人
        Collider[] colliders = Physics.OverlapSphere(transform.position, attackRange, enemyLayer);
        if (colliders.Length > 0)
        {
            // 默认选择第一个敌人
            targetEnemy = colliders[0].transform;
        }
        else
        {
            targetEnemy = null;
        }
    }

    // 攻击逻辑（子类实现）
    protected abstract void Attack();

    // 检查敌人是否在攻击范围内
    protected bool IsEnemyInRange(Transform enemy)
    {
        if (enemy == null) return false;
        return Vector3.Distance(transform.position, enemy.position) <= attackRange;
    }

    // 绘制攻击范围Gizmos
    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}