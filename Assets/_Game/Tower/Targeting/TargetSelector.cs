using UnityEngine;
using TowerDefense.Enemy;

namespace TowerDefense.Tower.Targeting
{
    /// <summary>
    /// 炮塔瞄准模式枚举
    /// </summary>
    public enum TargetingMode
    {
        Nearest,    // 距离炮塔最近（默认）
        Furthest,   // 距离路径终点最近（First）
        Strongest,  // HP 最高
        Weakest,    // HP 最低
        Fastest,    // 移动速度最快
        Last        // 距离路径起点最近
    }

    /// <summary>
    /// 瞄准策略选择器 — 根据 TargetingMode 寻找最优目标。
    /// 使用 OverlapSphereNonAlloc 实现零 GC 分配。
    /// </summary>
    public static class TargetSelector
    {
        private static readonly Collider[] candidates = new Collider[1024];

        public static Transform FindTarget(
            Vector3 towerPos,
            float range,
            LayerMask enemyLayer,
            TargetingMode mode,
            Transform previousTarget,
            bool canAttackAir = true)
        {
            int count = Physics.OverlapSphereNonAlloc(
                towerPos, range, candidates, enemyLayer
            );

            Transform best = null;
            bool useBetter;

            for (int i = 0; i < count; i++)
            {
                var col = candidates[i];
                if (col == null) continue;
                if (!col.CompareTag("Enemy") || !col.gameObject.activeInHierarchy)
                    continue;

                // 对空过滤：不能对空的炮塔跳过飞行敌人
                if (!canAttackAir)
                {
                    var enemy = col.GetComponent<EnemyBase>();
                    if (enemy?.Config != null && enemy.Config.isFlying)
                        continue;
                }

                if (best == null)
                {
                    best = col.transform;
                    continue;
                }

                switch (mode)
                {
                    case TargetingMode.Nearest:
                        useBetter = DistSq(col.transform, towerPos) < DistSq(best, towerPos);
                        break;
                    case TargetingMode.Furthest:
                        useBetter = GetWaypointIndex(col.transform) > GetWaypointIndex(best);
                        break;
                    case TargetingMode.Strongest:
                        useBetter = GetHealth(col.transform) > GetHealth(best);
                        break;
                    case TargetingMode.Weakest:
                        useBetter = GetHealth(col.transform) < GetHealth(best);
                        break;
                    case TargetingMode.Fastest:
                        useBetter = GetSpeed(col.transform) > GetSpeed(best);
                        break;
                    case TargetingMode.Last:
                        useBetter = GetWaypointIndex(col.transform) < GetWaypointIndex(best);
                        break;
                    default:
                        useBetter = false;
                        break;
                }

                if (useBetter)
                    best = col.transform;
            }

            return best;
        }

        private static float DistSq(Transform t, Vector3 origin)
            => Vector3.SqrMagnitude(t.position - origin);

        private static int GetWaypointIndex(Transform t)
        {
            var enemy = t.GetComponent<Enemy.EnemyBase>();
            return enemy != null ? enemy.CurrentWaypointIndex : 0;
        }

        private static int GetHealth(Transform t)
        {
            var enemy = t.GetComponent<Enemy.EnemyBase>();
            return enemy != null ? enemy.CurrentHealth : 0;
        }

        private static float GetSpeed(Transform t)
        {
            var enemy = t.GetComponent<Enemy.EnemyBase>();
            return enemy != null ? enemy.CurrentSpeed : 0;
        }
    }
}
