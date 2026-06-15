using UnityEngine;

namespace TowerDefense.Enemy.Abilities
{
    /// <summary>
    /// 自动回复能力 — 每秒恢复固定百分比的 HP。
    /// 被禁疗时隐藏 HealingAura 视觉特效。
    /// </summary>
    public class RegenerateAbility : MonoBehaviour, IEnemyAbility
    {
        [SerializeField] private float regenPercentPerSecond = 0.02f; // 每秒回复 2%

        public int Priority => 15;

        private EnemyBase owner;
        private GameObject healingAura;

        public void OnSpawn(EnemyBase owner)
        {
            this.owner = owner;
            // 查找子对象 HealingAura 用于视觉反馈
            foreach (Transform child in transform)
            {
                if (child.name == "HealingAura")
                {
                    healingAura = child.gameObject;
                    break;
                }
            }
        }

        public void OnUpdate(EnemyBase owner)
        {
            if (owner.IsAntiHealed)
            {
                if (healingAura != null && healingAura.activeSelf)
                    healingAura.SetActive(false);
                return;
            }

            if (healingAura != null && !healingAura.activeSelf)
                healingAura.SetActive(true);

            if (owner.CurrentHealth >= owner.Config.baseMaxHealth) return;
            int regenAmount = Mathf.Max(1, Mathf.RoundToInt(owner.Config.baseMaxHealth * regenPercentPerSecond * Time.deltaTime));
            owner.Heal(regenAmount);
        }

        public void OnTakeDamage(EnemyBase owner, ref int damage) { }
        public void OnDeath(EnemyBase owner) { }
    }
}
