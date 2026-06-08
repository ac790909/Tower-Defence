using UnityEngine;

namespace TowerDefense.Projectile.Effects
{
    /// <summary>
    /// 减速效果 — 命中后降低敌人移动速度 + 冰环视觉反馈。
    /// </summary>
    public class SlowEffect : MonoBehaviour, IProjectileEffect
    {
        [SerializeField] private float slowAmount = 0.5f;   // 预制体默认值（无升级数据时使用）
        [SerializeField] private float duration = 2f;

        public string DisplayName => $"减速 {slowAmount * 100:F0}%";

        public void OnHit(HitContext context)
        {
            if (context.target == null) return;
            // 使用升级传入的值（context.slowAmount > 0 时覆盖预制体默认值）
            float amt = context.slowAmount > 0f ? context.slowAmount : slowAmount;
            float dur = context.slowDuration > 0f ? context.slowDuration : duration;
            var enemy = context.target.GetComponent<Enemy.EnemyBase>();
            if (enemy != null)
            {
                enemy.ApplySlow(amt, dur);
                // 减速视觉 — 冰环
                SpawnSlowRing(context.hitPoint, duration);
            }
        }

        /// <summary>生成冰霜减速光环（平贴地面）</summary>
        private void SpawnSlowRing(Vector3 pos, float dur)
        {
            var go = new GameObject("SlowRing");
            go.transform.position = new Vector3(pos.x, pos.y + 0.05f, pos.z);
            var lr = go.AddComponent<LineRenderer>();
            lr.loop = true;
            lr.startWidth = 0.06f;
            lr.endWidth = 0.03f;
            lr.positionCount = 16;
            float radius = 0.4f;
            for (int i = 0; i < 16; i++)
            {
                float angle = i * Mathf.PI * 2f / 16;
                lr.SetPosition(i, new Vector3(Mathf.Sin(angle) * radius, 0, Mathf.Cos(angle) * radius));
            }
            lr.startColor = new Color(0.5f, 0.8f, 1f, 0.6f);
            lr.endColor = new Color(0.3f, 0.6f, 1f, 0.2f);
            var mat = new Material(Shader.Find("Sprites/Default"));
            mat.color = new Color(0.5f, 0.8f, 1f, 0.5f);
            lr.material = mat;
            Object.Destroy(go, dur);
        }
    }
}
