using UnityEngine;

namespace TowerDefense.Tower.Attack
{
    /// <summary>
    /// 范围溅射攻击 — 向目标位置发射投射物，命中后造成范围伤害。
    /// 适用于炮兵/加农炮。
    /// </summary>
    [CreateAssetMenu(fileName = "AoeAttack", menuName = "Tower Defense/Strategy/AOE Attack")]
    public class AoeAttack : TowerAttackStrategy
    {
        // 溅射由投射物上的 SplashEffect 组件处理，此处不单独使用半径字段
        public override void Execute(TowerController controller, Transform target, TowerConfig.TowerLevelStats stats)
        {
            if (target == null || controller.FirePoint == null) return;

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

            var audioMgr = Audio.AudioManager.Instance;
            if (audioMgr != null && controller.AttackSound != null)
                audioMgr.PlaySFX(controller.AttackSound);
        }
    }
}
