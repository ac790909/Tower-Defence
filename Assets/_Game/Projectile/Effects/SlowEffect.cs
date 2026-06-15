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
            // 炮塔升级属性说了算：context.slowAmount=0 表示无减速，不再回退到组件字段
            float amt = context.slowAmount;
            float dur = context.slowDuration;
            if (amt <= 0f || dur <= 0f) return;

            var enemy = context.target.GetComponent<Enemy.EnemyBase>();
            if (enemy != null)
            {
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
