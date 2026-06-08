using UnityEngine;
using System.Collections.Generic;

namespace TowerDefense.Tower.Attack
{
    /// <summary>
    /// 增益辅助攻击 — 不攻击敌人，每隔数秒为范围内友方炮塔附加增益效果。
    /// </summary>
    public class SupportBuffAttack : TowerAttackStrategy
    {
        [Header("Buff 范围")]
        [SerializeField] private float buffRange = 6f;

        [Header("增益数值")]
        [SerializeField] private float damageMultiplier = 1.2f;
        [SerializeField] private float fireRateMultiplier = 1.15f;

        [Header("Buff 间隔")]
        [SerializeField] private float buffInterval = 1f;

        [Header("视觉效果")]
        [Tooltip("被增益友方塔上的护盾特效")]
        [SerializeField] private GameObject friendlyBuffPrefab;
        [Tooltip("增益塔自身光环特效（低多边形优先）")]
        [SerializeField] private GameObject selfBuffPrefab;

        public override bool RequiresProjectile => false;

        private Dictionary<TowerController, float> buffedTowers = new Dictionary<TowerController, float>();
        private Dictionary<TowerController, GameObject> friendlyVisuals = new Dictionary<TowerController, GameObject>();
        private GameObject selfVisual;

        public override void Execute(TowerController controller, Transform target, TowerConfig.TowerLevelStats stats)
        {
            if (controller == null) return;

            // 增益塔自身光环（首次执行时创建）
            if (selfVisual == null && controller.transform != null)
                selfVisual = CreateSelfAura(controller.transform);

            ApplyBuffs(controller, stats);
        }

        private void ApplyBuffs(TowerController self, TowerConfig.TowerLevelStats stats)
        {
            float now = Time.time;

            float effectiveRange = stats.range > 0f ? stats.range : buffRange;
            float effectiveDmgMult = stats.splashRadius > 0f ? stats.splashRadius : damageMultiplier;
            float effectiveRateMult = stats.slowAmount > 0f ? stats.slowAmount : fireRateMultiplier;

            Collider[] hits = Physics.OverlapSphere(self.transform.position, effectiveRange);
            HashSet<TowerController> inRange = new HashSet<TowerController>();

            foreach (var col in hits)
            {
                if (col == null) continue;
                if (!col.CompareTag("Tower")) continue;
                if (col.gameObject == self.gameObject) continue;

                var targetController = col.GetComponent<TowerController>();
                if (targetController == null) continue;

                inRange.Add(targetController);

                if (!buffedTowers.ContainsKey(targetController))
                {
                    targetController.BuffDamageMultiplier = effectiveDmgMult;
                    targetController.BuffFireRateMultiplier = effectiveRateMult;

                    // 在被增益的友方塔上生成护盾特效
                    if (friendlyBuffPrefab != null)
                    {
                        var fx = Object.Instantiate(friendlyBuffPrefab, col.transform.position, Quaternion.identity, col.transform);
                        friendlyVisuals[targetController] = fx;
                    }
                }
                buffedTowers[targetController] = now + buffInterval + 1f;
            }

            // 清理过期 Buff
            List<TowerController> expired = new List<TowerController>();
            foreach (var kvp in buffedTowers)
                if (!inRange.Contains(kvp.Key) && kvp.Value < now)
                    expired.Add(kvp.Key);

            foreach (var tc in expired)
            {
                tc.BuffDamageMultiplier = 1f;
                tc.BuffFireRateMultiplier = 1f;
                buffedTowers.Remove(tc);

                if (friendlyVisuals.ContainsKey(tc))
                {
                    Object.Destroy(friendlyVisuals[tc]);
                    friendlyVisuals.Remove(tc);
                }
            }
        }

        /// <summary>增益塔自身低多边形光环（上升粒子）</summary>
        private GameObject CreateSelfAura(Transform parent)
        {
            var go = new GameObject("BuffSelfAura");
            go.transform.SetParent(parent);
            go.transform.localPosition = Vector3.zero;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startColor = new Color(1f, 0.85f, 0.2f, 0.5f);
            main.startSize = 0.08f;
            main.startLifetime = 1.2f;
            main.maxParticles = 10;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.playOnAwake = true;
            var emit = ps.emission;
            emit.enabled = true;
            emit.rateOverTime = 4f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.3f;
            shape.radiusThickness = 0.2f;
            return go;
        }

        public float GetDamageMultiplier(TowerController controller)
        {
            return controller != null ? controller.BuffDamageMultiplier : 1f;
        }

        public float GetFireRateMultiplier(TowerController controller)
        {
            return controller != null ? controller.BuffFireRateMultiplier : 1f;
        }
    }
}
