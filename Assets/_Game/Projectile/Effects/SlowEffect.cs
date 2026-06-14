using UnityEngine;

namespace TowerDefense.Projectile.Effects
{
    /// <summary>
    /// 减速效果 — 命中后降低敌人移动速度 + 冰环粒子特效。
    /// </summary>
    public class SlowEffect : MonoBehaviour, IProjectileEffect
    {
        [SerializeField] private float slowAmount = 0.5f;
        [SerializeField] private float duration = 2f;

        [SerializeField] private GameObject slowVfxPrefab;

        public string DisplayName => $"减速 {slowAmount * 100:F0}%";

        public void OnHit(HitContext context)
        {
            if (context.target == null) return;
            float amt = context.slowAmount > 0f ? context.slowAmount : slowAmount;
            float dur = context.slowDuration > 0f ? context.slowDuration : duration;
            var enemy = context.target.GetComponent<Enemy.EnemyBase>();
            if (enemy != null)
            {
                Debug.Log($"[SlowEffect] slow={amt} dur={dur} target={enemy.name} HP={enemy.CurrentHealth}");
                enemy.ApplySlow(amt, dur);
                // 减速视觉 — 在敌人身上生成光环特效（可选，无预制体时只应用逻辑减速）
                if (slowVfxPrefab != null)
                {
                    var vfx = Object.Instantiate(slowVfxPrefab, context.target.transform.position, Quaternion.identity, context.target.transform);
                    Object.Destroy(vfx, dur);
                }
            }
        }
    }
}
