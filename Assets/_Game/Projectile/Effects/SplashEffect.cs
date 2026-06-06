using UnityEngine;
using System.Collections.Generic;

namespace TowerDefense.Projectile.Effects
{
    /// <summary>
    /// 溅射伤害效果 — 在命中点周围造成范围伤害。
    /// </summary>
    public class SplashEffect : MonoBehaviour, IProjectileEffect
    {
        [SerializeField] private float radius = 3f;
        [SerializeField] private LayerMask enemyLayer = -1;

        public string DisplayName => $"溅射 ({radius}m)";

        public void OnHit(HitContext context)
        {
            Collider[] hits = Physics.OverlapSphere(context.hitPoint, radius, context.enemyLayer);
            HashSet<int> hitIds = new HashSet<int>();

            foreach (var col in hits)
            {
                if (col == null) continue;
                if (!col.CompareTag("Enemy")) continue;
                if (!hitIds.Add(col.gameObject.GetInstanceID())) continue;

                var enemy = col.GetComponent<Enemy.EnemyBase>();
                if (enemy != null)
                    enemy.TakeDamage(context.damage);
            }
        }
    }
}
