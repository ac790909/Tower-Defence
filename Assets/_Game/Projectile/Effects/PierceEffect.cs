using UnityEngine;

namespace TowerDefense.Projectile.Effects
{
    /// <summary>
    /// 穿透效果 — 命中后继续追踪附近的下一个目标，直到穿透次数耗尽。
    /// </summary>
    public class PierceEffect : MonoBehaviour, IProjectileEffect
    {
        [SerializeField] private int maxPierce = 3;
        [SerializeField] private float searchRadius = 20f;
        [SerializeField] private LayerMask enemyLayer = -1;

        private int hitCount;
        private Transform currentTarget;

        public string DisplayName => $"穿透 ({maxPierce})";

        private void OnEnable()
        {
            hitCount = 0;
            currentTarget = null;
        }

        public void OnHit(HitContext context)
        {
            // 对当前目标造成伤害
            if (context.target != null)
            {
                var enemy = context.target.GetComponent<Enemy.EnemyBase>();
                if (enemy != null)
                    enemy.TakeDamage(context.damage);
            }

            hitCount++;
            if (hitCount >= maxPierce) return;

            // 搜索新目标
            Collider[] hits = Physics.OverlapSphere(context.hitPoint, searchRadius, context.enemyLayer);
            Transform newTarget = null;
            float closest = float.MaxValue;

            foreach (var col in hits)
            {
                if (col == null || col.gameObject == context.target) continue;
                if (!col.CompareTag("Enemy") || !col.gameObject.activeInHierarchy) continue;

                float dist = Vector3.Distance(context.hitPoint, col.transform.position);
                if (dist < closest)
                {
                    closest = dist;
                    newTarget = col.transform;
                }
            }

            currentTarget = newTarget;
        }

        /// <summary>
        /// 获取下一个追踪目标（供 ProjectileBase 调用）
        /// </summary>
        public Transform GetNextTarget() => hitCount >= maxPierce ? null : currentTarget;
    }
}
