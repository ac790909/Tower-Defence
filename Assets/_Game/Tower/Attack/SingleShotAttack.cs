using UnityEngine;
using TowerDefense.Enemy;

namespace TowerDefense.Tower.Attack
{
    /// <summary>
    /// 单点追踪攻击 — 生成一个追踪目标的投射物。
    /// 兼容现有 4 种炮塔的默认行为。
    /// 穿透伤害在发射时直接计算（不打消子弹视觉效果）。
    /// </summary>
    [CreateAssetMenu(fileName = "SingleShotAttack", menuName = "Tower Defense/Strategy/Single Shot Attack")]
    public class SingleShotAttack : TowerAttackStrategy
    {
        public override void Execute(TowerController controller, Transform target, TowerConfig.TowerLevelStats stats)
        {
            if (target == null || controller.FirePoint == null) return;

            // ── 穿透伤害：直接对主目标+路径上其他敌人造成伤害 ──
            if (stats.pierce && stats.maxPierceCount > 0)
            {
                // 先对主目标造成伤害
                var mainEnemy = target.GetComponent<EnemyBase>();
                if (mainEnemy != null && !mainEnemy.IsDead)
                {
                    ApplyDirectDamage(mainEnemy, stats.damage, controller);
                }

                // 扫描路径上其他敌人（穿透剩余次数）
                // 不过滤 Z 坐标——不同关卡路径在不同 Z 值
                int remainingPierce = stats.maxPierceCount - 1;
                var allEnemies = GameObject.FindGameObjectsWithTag("Enemy");
                foreach (var go in allEnemies)
                {
                    if (remainingPierce <= 0) break;
                    if (go == null || !go.activeInHierarchy) continue;
                    if (go.transform == target) continue;

                    var eb = go.GetComponent<EnemyBase>();
                    if (eb == null || eb.IsDead) continue;

                    ApplyDirectDamage(eb, stats.damage, controller);
                    remainingPierce--;
                }
            }

            // ── 创建视觉投射物（仅视觉效果，不携带伤害） ──
            GameObject projPrefab = controller.ProjectilePrefab;
            if (projPrefab == null) return;

            GameObject proj = Object.Instantiate(projPrefab, controller.FirePoint.position, controller.FirePoint.rotation);
            if (proj == null) return;

            proj.transform.position = controller.FirePoint.position;
            proj.transform.rotation = controller.FirePoint.rotation;

            var projectile = proj.GetComponent<Projectile.ProjectileBase>();
            if (projectile != null)
            {
                float sr = stats.splashDamage ? stats.splashRadius : 0f;
                float sa = stats.slowEffect ? stats.slowAmount : 0f;
                float sd = stats.slowEffect ? stats.slowDuration : 0f;
                projectile.Initialize(target, stats.damage, stats.projectileSpeed, controller.TowerAttackType, controller.ActiveCounters,
                    sr, sa, sd, stats.pierce ? stats.maxPierceCount : 0, stats.maxPierceCount);
            }

            // 播放攻击音效
            var audioMgr = Audio.AudioManager.Instance;
            if (audioMgr != null && controller.AttackSound != null)
                audioMgr.PlaySFX(controller.AttackSound);
        }

        private void ApplyDirectDamage(EnemyBase enemy, int baseDamage, TowerController controller)
        {
            // 应用 CounterAbility 效果
            var counters = controller.ActiveCounters;
            if ((counters & CounterAbility.RevealStealth) != 0)
                enemy.SetRevealed(true);
            if ((counters & CounterAbility.ArmorPierce) != 0)
                enemy.SetArmorPierce(true);
            if ((counters & CounterAbility.AntiHeal) != 0)
                enemy.SetAntiHeal(5f);

            // 护甲克制乘数
            float mul = TowerController.GetArmorMultiplier(controller.TowerAttackType,
                enemy.Config != null ? enemy.Config.armorTypes : ArmorType.None);
            int finalDamage = Mathf.RoundToInt(baseDamage * mul);
            enemy.TakeDamage(finalDamage);
        }
    }
}
