using UnityEngine;

namespace TowerDefense.Enemy
{
    /// <summary>
    /// 护甲类型（Flag 枚举，可多选）
    /// </summary>
    [System.Flags]
    public enum ArmorType
    {
        None      = 0,
        Light     = 1 << 0,  // 轻甲：被物理/爆炸克制
        Heavy     = 1 << 1,  // 重甲：抵抗物理，弱魔法
        Fortified = 1 << 2,  // 城甲：抵抗爆炸，弱真伤
        Shield    = 1 << 3,  // 护盾：受魔法克制
        Air       = 1 << 4,  // 飞行
    }

    /// <summary>
    /// <summary>
    /// 敌人类型标签 — 用于逻辑分类和波次奖励覆盖
    /// </summary>
    public enum EnemyArchetype
    {
        Basic,
        Fast,
        Heavy,
        Flying,
        Boss,
        Stealth,
        Healer,
        Armored,
        Swarm
    }

    /// <summary>
    /// 数据驱动的敌人配置 ScriptableObject。
    /// 所有敌人属性在此定义，EnemyBase 运行时只读此配置。
    /// 添加新敌人类型只需创建 .asset + 预制体，无需修改 C# 代码。
    /// </summary>
    [CreateAssetMenu(fileName = "NewEnemyConfig", menuName = "Tower Defense/Enemy/Enemy Config")]
    public class EnemyConfig : ScriptableObject
    {
        [Header("基础标识")]
        public string enemyName = "Basic";
        public string displayName = "";
        public EnemyArchetype archetype = EnemyArchetype.Basic;
        public string description = "";

        [Header("核心属性")]
        public float baseMoveSpeed = 3f;
        public int baseMaxHealth = 100;
        public int goldReward = 10;
        public int damageToBase = 1;

        [Header("模型与特效")]
        public GameObject modelPrefab;
        public GameObject deathEffectPrefab;
        public Vector3 modelScale = Vector3.one;
        public Material materialOverride;

        [Header("飞行设置")]
        public bool isFlying = false;
        public float flyHeight = 3f;

        [Header("护甲系统")]
        [Tooltip("敌人拥有的护甲类型（可多选），影响炮塔伤害乘数")]
        public ArmorType armorTypes = ArmorType.Light;

        /// <summary>
        /// 可选特殊能力预制体 — 运行时作为子组件附加到敌人实例。
        /// 能力组件需实现 IEnemyAbility 接口。
        /// </summary>
        public GameObject[] abilityPrefabs;
    }
}
