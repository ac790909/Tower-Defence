using UnityEngine;
using System.Collections.Generic;

namespace TowerDefense.Tower.Attack
{
    public class SupportBuffAttack : TowerAttackStrategy
    {
        [Header("Buff 范围")]
        [SerializeField] private float buffRange = 6f;

        [Header("增益数值")]
        [SerializeField] private float damageMultiplier = 1.2f;
        [SerializeField] private float fireRateMultiplier = 1.15f;

        [Header("Buff 间隔")]
        [SerializeField] private float buffInterval = 1f;

        public override bool RequiresProjectile => false;

        private Dictionary<TowerController, float> buffedTowers = new Dictionary<TowerController, float>();

        public override void Execute(TowerController controller, Transform target, TowerConfig.TowerLevelStats stats)
        {
            if (controller == null) return;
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
                }
                buffedTowers[targetController] = now + buffInterval + 1f;
            }

            List<TowerController> expired = new List<TowerController>();
            foreach (var kvp in buffedTowers)
            {
                if (!inRange.Contains(kvp.Key) && kvp.Value < now)
                    expired.Add(kvp.Key);
            }
            foreach (var tc in expired)
            {
                tc.BuffDamageMultiplier = 1f;
                tc.BuffFireRateMultiplier = 1f;
                buffedTowers.Remove(tc);
            }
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
