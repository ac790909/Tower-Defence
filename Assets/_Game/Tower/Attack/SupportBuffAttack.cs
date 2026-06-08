using UnityEngine;
using System.Collections.Generic;

namespace TowerDefense.Tower.Attack
{
    /// <summary>
    /// 增益辅助攻击 — 不攻击敌人，每隔数秒为范围内友方炮塔附加增益效果。
    /// 增益直接设置到 TowerController.BuffDamageMultiplier / BuffFireRateMultiplier。
    /// </summary>
    [CreateAssetMenu(fileName = "SupportBuffAttack", menuName = "塔防游戏/攻击策略/增益辅助")]
    public class SupportBuffAttack : TowerAttackStrategy
    {
        [Header("Buff 范围")]
        [SerializeField] private float buffRange = 6f;  // 默认（无升级数据时使用 stats.range）

        [Header("增益数值")]
        [SerializeField] private float damageMultiplier = 1.2f;
        [SerializeField] private float fireRateMultiplier = 1.15f;

        [Header("Buff 间隔")]
        [SerializeField] private float buffInterval = 1f;

        public override bool RequiresProjectile => false;

        // 记录当前受影响的炮塔，用于 Buff 过期清理
        private Dictionary<TowerController, float> buffedTowers = new Dictionary<TowerController, float>();

        public override void Execute(TowerController controller, Transform target, TowerConfig.TowerLevelStats stats)
        {
            if (controller == null) return;
            var inRange = ApplyBuffs(controller, stats);
            // 每次 buff 脉冲时绘制连接线
            DrawBuffLines(controller.transform.position, inRange);
        }

        private HashSet<TowerController> ApplyBuffs(TowerController self, TowerConfig.TowerLevelStats stats)
        {
            float now = Time.time;

            // 使用升级传入的 range（stats.range > 0 时覆盖预制体默认值）
            float effectiveRange = stats.range > 0f ? stats.range : buffRange;

            // 使用升级传入的增益倍率（splashRadius → damage, slowAmount → fireRate）
            float effectiveDmgMult = stats.splashRadius > 0f ? stats.splashRadius : damageMultiplier;
            float effectiveRateMult = stats.slowAmount > 0f ? stats.slowAmount : fireRateMultiplier;

            // 查找范围内的友方炮塔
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
                    // 新 Buff：直接设置 TowerController 上的倍率
                    targetController.BuffDamageMultiplier = effectiveDmgMult;
                    targetController.BuffFireRateMultiplier = effectiveRateMult;
                }
                buffedTowers[targetController] = now + buffInterval + 1f;
            }

            // 清理不在范围内的过期 Buff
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

            return inRange;
        }

        /// <summary>绘制 Buff 连接线 — 从增益塔到每个被增益的友方炮塔</summary>
        private void DrawBuffLines(Vector3 origin, HashSet<TowerController> targets)
        {
            if (targets == null || targets.Count == 0) return;
            foreach (var tc in targets)
            {
                if (tc == null) continue;
                var go = new GameObject("BuffLine");
                go.transform.position = origin;
                var lr = go.AddComponent<LineRenderer>();
                lr.positionCount = 2;
                lr.SetPosition(0, origin + Vector3.up * 0.5f);
                lr.SetPosition(1, tc.transform.position + Vector3.up * 1f);
                lr.startWidth = 0.06f;
                lr.endWidth = 0.02f;
                lr.startColor = new Color(1f, 0.9f, 0.3f, 0.7f);
                lr.endColor = new Color(1f, 0.7f, 0.1f, 0.3f);
                var mat = new Material(Shader.Find("Sprites/Default"));
                mat.color = new Color(1f, 0.9f, 0.3f, 0.6f);
                lr.material = mat;
                Object.Destroy(go, 0.3f);
            }
        }

        /// <summary>查询指定炮塔的伤害增益（供 UI 调用）</summary>
        public float GetDamageMultiplier(TowerController controller)
        {
            return controller != null ? controller.BuffDamageMultiplier : 1f;
        }

        /// <summary>查询指定炮塔的攻速增益</summary>
        public float GetFireRateMultiplier(TowerController controller)
        {
            return controller != null ? controller.BuffFireRateMultiplier : 1f;
        }
    }
}
