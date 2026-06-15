using UnityEngine;

namespace TowerDefense.Enemy.Abilities
{
    /// <summary>
    /// 治疗能力 — 每隔数秒治疗附近敌人。
    /// 被禁疗时隐藏 HealingAura 视觉特效。
    /// </summary>
    public class HealerAbility : MonoBehaviour, IEnemyAbility
    {
        [SerializeField] private float healRange = 5f;
        [SerializeField] private float healInterval = 2.5f;
        [SerializeField] private int healAmount = 15;
        [SerializeField] private LayerMask enemyLayer = -1;

        private float timer;
        private EnemyBase owner;
        private GameObject healingAura;

        public int Priority => 20;

        public void OnSpawn(EnemyBase owner)
        {
            this.owner = owner;
            timer = healInterval;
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
            // 被禁疗时隐藏光环+停止治疗
            if (owner.IsAntiHealed)
            {
                if (healingAura != null && healingAura.activeSelf)
                    healingAura.SetActive(false);
                return;
            }

            if (healingAura != null && !healingAura.activeSelf)
                healingAura.SetActive(true);

            timer -= Time.deltaTime;
            if (timer > 0f) return;

            timer = healInterval;

            Collider[] nearby = Physics.OverlapSphere(
                owner.transform.position, healRange, enemyLayer
            );

            foreach (var col in nearby)
            {
                if (col == null || col.gameObject == owner.gameObject) continue;
                if (!col.CompareTag("Enemy")) continue;

                var enemy = col.GetComponent<EnemyBase>();
                if (enemy != null && enemy.CurrentHealth < enemy.Config.baseMaxHealth)
                    enemy.Heal(healAmount);
            }
        }

        public void OnTakeDamage(EnemyBase owner, ref int damage) { }
        public void OnDeath(EnemyBase owner) { }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0, 1, 0, 0.2f);
            Gizmos.DrawWireSphere(transform.position, healRange);
        }
    }
}
