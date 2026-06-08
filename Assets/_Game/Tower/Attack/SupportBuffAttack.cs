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

        // 记录当前受影响的炮塔，用于 Buff 过期清理 + 护盾特效
        private Dictionary<TowerController, float> buffedTowers = new Dictionary<TowerController, float>();
        private Dictionary<TowerController, GameObject> buffedVisuals = new Dictionary<TowerController, GameObject>();

        public override void Execute(TowerController controller, Transform target, TowerConfig.TowerLevelStats stats)
        {
            if (controller == null) return;
            var inRange = ApplyBuffs(controller, stats);
            // 每次 buff 脉冲时绘制连接线（持续更久确保可见）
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
                    // 新 Buff：设置倍率
                    targetController.BuffDamageMultiplier = effectiveDmgMult;
                    targetController.BuffFireRateMultiplier = effectiveRateMult;

                    // 在被增益的友方塔上生成护盾环绕特效
                    var shield = CreateBuffShield(col.transform);
                    if (shield != null)
                        buffedVisuals[targetController] = shield;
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

                // 清理护盾特效
                if (buffedVisuals.ContainsKey(tc))
                {
                    Object.Destroy(buffedVisuals[tc]);
                    buffedVisuals.Remove(tc);
                }
            }

            return inRange;
        }

        /// <summary>在被增益塔上生成低多边形护盾环绕效果（无2D纹理）</summary>
        private GameObject CreateBuffShield(Transform targetTower)
        {
            var go = new GameObject("BuffShield");
            go.transform.SetParent(targetTower);
            go.transform.localPosition = Vector3.zero;

            // 快速旋转的粒子环
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startColor = new Color(1f, 0.85f, 0.3f, 0.6f);
            main.startSize = 0.15f;
            main.startLifetime = 1.5f;
            main.maxParticles = 12;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.playOnAwake = true;
            var emit = ps.emission;
            emit.enabled = true;
            emit.rateOverTime = 8f;
            emit.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)8) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.6f;
            shape.arc = 360f;
            shape.radiusThickness = 0.1f;
            return go;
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
                lr.startWidth = 0.08f;
                lr.endWidth = 0.04f;
                lr.startColor = new Color(1f, 0.9f, 0.3f, 0.8f);
                lr.endColor = new Color(1f, 0.7f, 0.1f, 0.4f);
                var mat = new Material(Shader.Find("Sprites/Default"));
                mat.color = new Color(1f, 0.9f, 0.3f, 0.7f);
                lr.material = mat;
                Object.Destroy(go, 1.2f);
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
