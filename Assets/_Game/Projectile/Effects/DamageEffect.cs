using UnityEngine;

namespace TowerDefense.Projectile.Effects
{
    /// <summary>
    /// 基础伤害效果 — 对命中目标造成伤害。
    /// </summary>
    public class DamageEffect : MonoBehaviour, IProjectileEffect
    {
        public string DisplayName => "基础伤害";

        public void OnHit(HitContext context)
        {
            if (context.target == null) return;
            var enemy = context.target.GetComponent<Enemy.EnemyBase>();
            if (enemy != null)
                enemy.TakeDamage(context.damage);
        }
    }
}
