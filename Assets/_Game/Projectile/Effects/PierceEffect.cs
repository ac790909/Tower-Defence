using UnityEngine;

namespace TowerDefense.Projectile.Effects
{
    /// <summary>
    /// 穿透效果 — 直线穿透，命中后不改变方向继续飞行，直到穿透次数耗尽。
    /// 实际命中检测由 ProjectileBase 每帧用 OverlapSphere 完成。
    /// </summary>
    public class PierceEffect : MonoBehaviour, IProjectileEffect
    {
        private int maxPierce = 3;
        private int hitCount;

        public string DisplayName => $"穿透 ({maxPierce})";

        private void OnEnable()
        {
            hitCount = 0;
        }

        /// <summary>由 ProjectileBase 在发射时调用，根据炮塔属性设置穿透次数</summary>
        public void Init(int maxPierceCount) { maxPierce = maxPierceCount; OnEnable(); }

        /// <summary>IProjectileEffect 兼容 — 实际穿透由 ProjectileBase 直接处理</summary>
        public void OnHit(HitContext context) { }

        public int HitCount => hitCount;
        public int MaxPierce => maxPierce;
        public bool IsExhausted => hitCount >= maxPierce;

        /// <summary>增加命中计数，返回 true 如果还可继续穿透</summary>
        public bool RegisterHit()
        {
            hitCount++;
            return hitCount < maxPierce;
        }
    }
}
