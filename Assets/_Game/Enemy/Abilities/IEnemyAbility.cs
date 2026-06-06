namespace TowerDefense.Enemy.Abilities
{
    /// <summary>
    /// 敌人能力接口 — 实现此接口的组件可作为"插件"附加到敌人预制体上。
    /// 能力通过 EnemyConfig.abilityPrefabs 或直接附加在预制体上加载。
    /// </summary>
    public interface IEnemyAbility
    {
        /// <summary>
        /// 敌人生成/初始化时调用
        /// </summary>
        void OnSpawn(EnemyBase owner);

        /// <summary>
        /// 每帧更新
        /// </summary>
        void OnUpdate(EnemyBase owner);

        /// <summary>
        /// 受伤时调用（可修改伤害值）
        /// </summary>
        void OnTakeDamage(EnemyBase owner, ref int damage);

        /// <summary>
        /// 死亡时调用
        /// </summary>
        void OnDeath(EnemyBase owner);

        /// <summary>
        /// 执行顺序（小值先执行）
        /// </summary>
        int Priority { get; }
    }
}
