using UnityEngine;
using System.Collections.Generic;

namespace TowerDefense.Projectile.Effects
{
    /// <summary>
    /// 溅射伤害效果 — 在命中点周围造成范围伤害。
    /// </summary>
    public class SplashEffect : MonoBehaviour, IProjectileEffect
    {
        [SerializeField] private float radius = 3f;  // 预制体默认值（无升级数据时使用）

        public string DisplayName => $"溅射 ({radius}m)";

        public void OnHit(HitContext context)
        {
            // 使用升级传入的 radius（context.splashRadius > 0 时覆盖预制体默认值）
            float finalRadius = context.splashRadius > 0f ? context.splashRadius : radius;
            Collider[] hits = Physics.OverlapSphere(context.hitPoint, finalRadius, context.enemyLayer);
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
