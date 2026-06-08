using UnityEngine;

namespace TowerDefense.Tower.Attack
{
    /// <summary>
    /// 单点追踪攻击 — 生成一个追踪目标的投射物。
    /// 兼容现有 4 种炮塔的默认行为。
    /// </summary>
    [CreateAssetMenu(fileName = "SingleShotAttack", menuName = "塔防游戏/攻击策略/单点追踪")]
    public class SingleShotAttack : TowerAttackStrategy
    {
        public override void Execute(TowerController controller, Transform target, TowerConfig.TowerLevelStats stats)
        {
            if (target == null || controller.FirePoint == null) return;

            GameObject projPrefab = controller.ProjectilePrefab;
            if (projPrefab == null) return;

            // 从对象池获取或实例化
            GameObject proj = Projectile.ProjectilePool.Instance != null
                ? Projectile.ProjectilePool.Instance.Get(projPrefab.name)
                : null;

            if (proj == null)
                proj = Object.Instantiate(projPrefab, controller.FirePoint.position, controller.FirePoint.rotation);

            if (proj == null) return;

            proj.transform.position = controller.FirePoint.position;
            proj.transform.rotation = controller.FirePoint.rotation;

            var projectile = proj.GetComponent<Projectile.ProjectileBase>();
            if (projectile != null)
            {
                float sr = stats.splashDamage ? stats.splashRadius : 0f;
                float sa = stats.slowEffect ? stats.slowAmount : 0f;
                float sd = stats.slowEffect ? stats.slowDuration : 0f;
                projectile.Initialize(target, stats.damage, stats.projectileSpeed, controller.TowerAttackType, controller.ActiveCounters, sr, sa, sd);
            }

            // 播放攻击音效
            var audioMgr = Audio.AudioManager.Instance;
            if (audioMgr != null && controller.AttackSound != null)
                audioMgr.PlaySFX(controller.AttackSound);
        }
    }
}
