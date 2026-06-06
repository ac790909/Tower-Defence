using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Arrow : MonoBehaviour
{
    private Transform target;
    private float damage;
    public float speed = 20f;

    public void SetTarget(Transform enemy, float damageValue)
    {
        target = enemy;
        damage = damageValue;
    }

    private void Update()
    {
        if (target == null)
        {
            Destroy(gameObject);
            return;
        }

        // 向目标移动
        Vector3 dir = target.position - transform.position;
        transform.Translate(dir.normalized * speed * Time.deltaTime, Space.World);

        // 到达目标后造成伤害
        if (dir.magnitude < 0.1f)
        {
            enemyHP enemyHp = target.GetComponent<enemyHP>();
            if (enemyHp != null)
            {
                enemyHp.ChangeHP(-damage);
            }
            Destroy(gameObject);
        }
    }
}