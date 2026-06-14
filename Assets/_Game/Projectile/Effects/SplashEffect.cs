using UnityEngine;
using System.Collections.Generic;

namespace TowerDefense.Projectile.Effects
{
    /// <summary>
    /// 溅射伤害效果 — 在命中点周围造成范围伤害，并可选施加减速。
    /// 仅当升级树的 splashDamage=true 时激活（splashRadius>0 为半径）。
    /// </summary>
    public class SplashEffect : MonoBehaviour, IProjectileEffect
    {
        public string DisplayName => "溅射";

        public void OnHit(HitContext context)
        {
            // 仅当升级树明确启用溅射时才生效（splashDamage=true → splashRadius>0）
            if (context.splashRadius <= 0f) return;

            Collider[] hits = Physics.OverlapSphere(context.hitPoint, context.splashRadius, context.enemyLayer);
            HashSet<int> hitIds = new HashSet<int>();

            foreach (var col in hits)
            {
                if (col == null) continue;
                if (!col.CompareTag("Enemy")) continue;
                if (!hitIds.Add(col.gameObject.GetInstanceID())) continue;

                var enemy = col.GetComponent<Enemy.EnemyBase>();
                if (enemy == null) continue;

                // 溅射伤害
                enemy.TakeDamage(context.damage);

                // 溅射范围内所有敌人同样受到减速
                if (context.slowAmount > 0f && context.slowDuration > 0f)
                    enemy.ApplySlow(context.slowAmount, context.slowDuration);
            }
        }
    }
}
