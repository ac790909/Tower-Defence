using UnityEngine;

namespace TowerDefense.Enemy.Abilities
{
    /// <summary>
    /// 自动回复能力 — 每秒恢复固定百分比的 HP。
    /// </summary>
    public class RegenerateAbility : MonoBehaviour, IEnemyAbility
    {
        [SerializeField] private float regenPercentPerSecond = 0.02f; // 每秒回复 2%

        public int Priority => 15;

        private EnemyBase owner;

        public void OnSpawn(EnemyBase owner)
        {
            this.owner = owner;
        }

        public void OnUpdate(EnemyBase owner)
        {
            if (owner.CurrentHealth >= owner.Config.baseMaxHealth) return;
            int regenAmount = Mathf.Max(1, Mathf.RoundToInt(owner.Config.baseMaxHealth * regenPercentPerSecond * Time.deltaTime));
            owner.Heal(regenAmount);
        }

        public void OnTakeDamage(EnemyBase owner, ref int damage) { }
        public void OnDeath(EnemyBase owner) { }
    }
}
