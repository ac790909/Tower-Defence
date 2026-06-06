using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CannonBall : MonoBehaviour
{
    private Vector3 targetPos;
    private float damage;
    private float explosionRange;
    private float explosionDelay;
    private bool hasExploded = false;

    public void SetExplosionParams(Vector3 pos, float dmg, float range, float delay)
    {
        targetPos = pos;
        damage = dmg;
        explosionRange = range;
        explosionDelay = delay;
        StartCoroutine(ExplodeAfterDelay());
    }

    IEnumerator ExplodeAfterDelay()
    {
        // 简单的抛物线运动（可根据需要优化）
        float timer = 0;
        Vector3 startPos = transform.position;
        targetPos.y = startPos.y; // 保持同一高度

        while (timer < explosionDelay)
        {
            timer += Time.deltaTime;
            float t = timer / explosionDelay;
            // 抛物线插值
            transform.position = Vector3.Lerp(startPos, targetPos, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 2;
            yield return null;
        }

        Explode();
    }

    private void Explode()
    {
        if (hasExploded) return;
        hasExploded = true;

        // 检测爆炸范围内的所有敌人
        Collider[] colliders = Physics.OverlapSphere(transform.position, explosionRange, LayerMask.GetMask("Enemy"));
        foreach (var col in colliders)
        {
            enemyHP enemyHp = col.GetComponent<enemyHP>();
            if (enemyHp != null)
            {
                enemyHp.ChangeHP(-damage);
            }
        }

        // 可选：添加爆炸特效/音效
        Destroy(gameObject);
    }

    // 绘制爆炸范围Gizmos
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, explosionRange);
    }
}