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

        public string DisplayName => $"减速 {slowAmount * 100:F0}%";

        public void OnHit(HitContext context)
        {
            if (context.target == null) return;
            float amt = context.slowAmount > 0f ? context.slowAmount : slowAmount;
            float dur = context.slowDuration > 0f ? context.slowDuration : duration;
            var enemy = context.target.GetComponent<Enemy.EnemyBase>();
            if (enemy != null)
            {
                enemy.ApplySlow(amt, dur);
                // 减速视觉 — 在敌人身上生成冰环粒子
                SpawnSlowEffect(context.target.transform, dur);
            }
        }

        /// <summary>在敌人身上生成冰环减速效果（粒子系统，无2D纹理）</summary>
        private void SpawnSlowEffect(Transform target, float dur)
        {
            var go = new GameObject("SlowDebuff");
            go.transform.SetParent(target);
            go.transform.localPosition = Vector3.up * 0.1f;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startColor = new Color(0.4f, 0.7f, 1f, 0.6f);
            main.startSize = 0.08f;
            main.startLifetime = dur;
            main.maxParticles = 20;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.playOnAwake = true;

            var emit = ps.emission;
            emit.enabled = true;
            emit.rateOverTime = 6f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.5f;
            shape.radiusThickness = 0.1f;
            shape.arc = 360f;

            Destroy(go, dur);
        }
    }
}
