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
            {
                Debug.Log($"[DamageEffect] dmg={context.damage} target={enemy.name} HP_before={enemy.CurrentHealth}");
                enemy.TakeDamage(context.damage);
                Debug.Log($"[DamageEffect] HP_after={enemy.CurrentHealth}");
            }
        }
    }
}
