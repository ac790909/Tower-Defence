using UnityEngine;

namespace TowerDefense.Tower.Attack
{
    /// <summary>
    /// 炮塔攻击策略基类 — 每个具体策略是一个 ScriptableObject 资产。
    /// 不同的攻击行为（单点、AoE、光束、增益等）通过子类实现。
    /// </summary>
    public abstract class TowerAttackStrategy : ScriptableObject
    {
        public string strategyName = "攻击策略";

        /// <summary>
        /// 是否需要投射物预制体（false 表示无投射物，如 Buff/Chain 策略）
        /// </summary>
        public virtual bool RequiresProjectile => true;

        /// <summary>
        /// 执行一次攻击
        /// </summary>
        /// <param name="controller">发起攻击的炮塔控制器</param>
        /// <param name="target">当前瞄准目标</param>
        /// <param name="stats">炮塔当前等级属性</param>
        public abstract void Execute(TowerController controller, Transform target, TowerConfig.TowerLevelStats stats);
    }
}
