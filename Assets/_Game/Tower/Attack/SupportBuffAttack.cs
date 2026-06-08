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

            // 查找范围内的友方炮塔（用 Tag 遍历代替 Physics.OverlapSphere，避免物理更新时序问题）
            HashSet<TowerController> inRange = new HashSet<TowerController>();
            var allTowers = GameObject.FindGameObjectsWithTag("Tower");
            foreach (var go in allTowers)
            {
                if (go == null || go == self.gameObject) continue;
                float dist = Vector3.Distance(self.transform.position, go.transform.position);
                if (dist > effectiveRange) continue;

                var targetController = go.GetComponent<TowerController>();
                if (targetController == null) continue;

                inRange.Add(targetController);

                if (!buffedTowers.ContainsKey(targetController))
                {
                    targetController.BuffDamageMultiplier = effectiveDmgMult;
                    targetController.BuffFireRateMultiplier = effectiveRateMult;

                    // 在被增益的友方塔上生成护盾特效
                    if (friendlyBuffPrefab != null)
                    {
                        var fx = Object.Instantiate(friendlyBuffPrefab, go.transform.position, Quaternion.identity, go.transform);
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
