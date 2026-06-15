using UnityEngine;
using System.Collections.Generic;

namespace TowerDefense.Tower.Attack
{
    /// <summary>
    /// 链式闪电攻击 — 命中目标后弹射到附近敌人，每次弹射伤害递减。
    /// 修复: FindNextTarget 排除所有已命中目标，避免在 2 个敌人之间来回弹。
    /// </summary>
    [CreateAssetMenu(fileName = "ChainAttack", menuName = "Tower Defense/Strategy/Chain Attack")]
    public class ChainAttack : TowerAttackStrategy
    {
        [Header("弹射设置")]
        [SerializeField] private int maxChainCount = 5;
        [SerializeField] private float chainRange = 6f;
        [SerializeField] private float damageDecayPerChain = 0.8f; // 每次弹射伤害变为 80%
        [SerializeField] private LayerMask enemyLayer = -1;

        [Header("视觉效果")]
        [SerializeField] private GameObject lightningVFXPrefab;

        public override bool RequiresProjectile => false;

        public override void Execute(TowerController controller, Transform target, TowerConfig.TowerLevelStats stats)
        {
            if (target == null || controller.FirePoint == null) return;

            // 链式攻击：直接调用 ChainDamage 处理伤害 + 弹射
            // 不需要投射物（闪电瞬间命中）
            ChainDamage(controller, target, stats.damage, stats);
        }

        private void ChainDamage(TowerController controller, Transform firstTarget, int baseDamage, TowerConfig.TowerLevelStats stats)
        {
            Transform currentTarget = firstTarget;
            int currentDamage = baseDamage;
            Transform previousTarget = null;
            var counters = controller.ActiveCounters;

            // 记录本轮已命中目标(未命中过的优先弹射)，保证多样性
            var hitThisRound = new HashSet<Transform>();

            // 弹射次数 = 升级传入的 pierceCount（>0）或默认 maxChainCount
            int chainCount = (stats != null && stats.maxPierceCount > 0) ? stats.maxPierceCount : maxChainCount;

            for (int i = 0; i < chainCount; i++)
            {
                if (currentTarget == null) break;

                // 检查是否重复命中（只能在找下一目标时发生，说明场上无新敌人了）
                bool isRehit = hitThisRound.Contains(currentTarget);
                if (isRehit) Debug.Log($"[Chain] re-hit #{i}: {currentTarget.name} dmg={currentDamage} (no fresh targets)");

                // 记录本次命中（放在伤害前，给 FindNextTarget 排除用）
                hitThisRound.Add(currentTarget);

                // 应用 CounterAbility 效果
                var enemy = currentTarget.GetComponent<Enemy.EnemyBase>();
                if (enemy != null)
                {
                    if ((counters & Tower.CounterAbility.RevealStealth) != 0)
                        enemy.SetRevealed(true);
                    if ((counters & Tower.CounterAbility.ArmorPierce) != 0)
                        enemy.SetArmorPierce(true);
                    if ((counters & Tower.CounterAbility.AntiHeal) != 0)
                        enemy.SetAntiHeal(5f);

                    // 对当前目标造成伤害（含护甲乘数）
                    float mul = TowerController.GetArmorMultiplier(
                        controller.TowerAttackType,
                        enemy.Config != null ? enemy.Config.armorTypes : Enemy.ArmorType.None);
                    enemy.TakeDamage(Mathf.RoundToInt(currentDamage * mul));
                }

                // 播放闪电视觉效果（从上一个目标到当前目标）
                if (i == 0 && controller.FirePoint != null)
                {
                    // 首次：从炮塔到目标
                    DrawLightning(controller.FirePoint.position, currentTarget.position, 0.15f);
                }
                else if (previousTarget != null)
                {
                    // 弹射：从上一目标到当前目标
                    DrawLightning(previousTarget.position, currentTarget.position, 0.1f);
                }

                // 减少伤害
                currentDamage = Mathf.Max(1, Mathf.RoundToInt(currentDamage * damageDecayPerChain));

                // 寻找下一目标 — 优先找未命中过的，不够则回弹已命中但存活的
                previousTarget = currentTarget;
                currentTarget = FindNextTarget(currentTarget, chainRange, hitThisRound);
            }

            // 播放攻击音效
            var audioMgr = Audio.AudioManager.Instance;
            if (audioMgr != null && controller.AttackSound != null)
                audioMgr.PlaySFX(controller.AttackSound);
        }

        /// <summary>
        /// 寻找链式弹射的下一目标。
        /// 优先找尚未命中过的敌人；如果全部已命中但还有存活敌人，回弹最近存活者。
        /// 保证每次攻击固定打出 chainCount 段伤害。
        /// </summary>
        private Transform FindNextTarget(Transform current, float range, HashSet<Transform> alreadyHit)
        {
            Collider[] hits = Physics.OverlapSphere(current.position, range, enemyLayer);
            Transform freshTarget = null;
            Transform anyAliveTarget = null;
            float closestFresh = float.MaxValue;
            float closestAny = float.MaxValue;

            foreach (var col in hits)
            {
                if (col == null) continue;
                if (!col.CompareTag("Enemy") || !col.gameObject.activeInHierarchy) continue;
                if (col.transform == current) continue;

                var enemy = col.GetComponent<Enemy.EnemyBase>();
                if (enemy != null && enemy.IsDead) continue;

                float dist = Vector3.Distance(current.position, col.transform.position);

                // 回退：最近存活敌人
                if (dist < closestAny)
                {
                    closestAny = dist;
                    anyAliveTarget = col.transform;
                }

                // 优先：未命中过的敌人
                if (!alreadyHit.Contains(col.transform) && dist < closestFresh)
                {
                    closestFresh = dist;
                    freshTarget = col.transform;
                }
            }

            return freshTarget ?? anyAliveTarget;
        }

        private void DrawLightning(Vector3 from, Vector3 to, float duration)
        {
            if (lightningVFXPrefab != null)
            {
                var go = Object.Instantiate(lightningVFXPrefab, (from + to) / 2f, Quaternion.identity);
                go.transform.LookAt(to);
                Object.Destroy(go, duration);
            }
            else
            {
                // 回退：临时 LineRenderer
                var go = new GameObject("Lightning");
                go.transform.position = from;
                var lr = go.AddComponent<LineRenderer>();
                lr.positionCount = 2;
                lr.SetPosition(0, from);
                lr.SetPosition(1, to);
                lr.startWidth = 0.1f;
                lr.endWidth = 0.05f;
                lr.startColor = new Color(0.5f, 0.3f, 1f, 0.7f);
                lr.endColor = new Color(0.7f, 0.4f, 1f, 0.3f);
                var mat = new Material(Shader.Find("Sprites/Default"));
                mat.color = new Color(0.6f, 0.4f, 1f, 0.6f);
                lr.material = mat;
                Object.Destroy(go, duration);
            }
        }
    }
}
