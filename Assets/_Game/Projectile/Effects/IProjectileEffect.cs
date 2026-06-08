using UnityEngine;

namespace TowerDefense.Projectile.Effects
{
    /// <summary>
    /// 投射物命中时的上下文数据
    /// </summary>
    public struct HitContext
    {
        public GameObject target;
        public int damage;
        public GameObject projectileOwner;
        public Vector3 hitPoint;
        public LayerMask enemyLayer;

        // 升级属性 — 由 ProjectileBase 从 TowerLevelStats 传入（覆盖预制体默认值）
        public float splashRadius;
        public float slowAmount;
        public float slowDuration;
    }

    /// <summary>
    /// 投射物命中效果接口 — 所有效果组件实现此接口。
    /// 投射物预制体可附加多个效果组件实现组合效果。
    /// </summary>
    public interface IProjectileEffect
    {
        /// <summary>
        /// 命中目标时的处理
        /// </summary>
        void OnHit(HitContext context);

        /// <summary>
        /// 显示名称
        /// </summary>
        string DisplayName { get; }
    }
}
