using UnityEngine;

namespace TowerDefense.Enemy.Abilities
{
    /// <summary>
    /// 装甲能力 — 受伤时按百分比减免伤害。
    /// </summary>
    public class ArmoredAbility : MonoBehaviour, IEnemyAbility
    {
        [SerializeField] private float damageReductionPercent = 0.5f; // 50% 减伤
        [Range(0, 1)]
        [SerializeField] private float minDamagePercent = 0.1f; // 保底伤害比例

        public int Priority => 30;

        public void OnSpawn(EnemyBase owner) { }
        public void OnUpdate(EnemyBase owner) { }

        public void OnTakeDamage(EnemyBase owner, ref int damage)
        {
            // 破甲效果：跳过护甲减伤
            if (owner != null && owner.ConsumeArmorPierce())
            {
                Debug.Log($"[ARMOR] PIERCED: damage={damage} (no reduction)");
                return;
            }

            int original = damage;
            int reduced = Mathf.RoundToInt(original * (1f - damageReductionPercent));
            int min = Mathf.Max(1, Mathf.RoundToInt(original * minDamagePercent));
            damage = Mathf.Max(min, reduced);
            Debug.Log($"[ARMOR] REDUCED: {original}->{damage} ({damageReductionPercent*100}% reduction)");
        }

        public void OnDeath(EnemyBase owner) { }
    }
}
