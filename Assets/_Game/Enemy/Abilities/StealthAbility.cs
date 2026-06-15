using UnityEngine;
using TowerDefense.Tower;

namespace TowerDefense.Enemy.Abilities
{
    /// <summary>
    /// 隐身能力 — 全程隐形(禁用Collider)，仅在具备反隐能力(RevealStealth)的炮塔
    /// 范围内才显形可被攻击。被反隐投射物命中后持续显形3秒。
    ///
    /// 注意: 本组件挂在能力预制体(Ability_Stealth)上，是敌人子对象。
    /// 操作敌人根对象的 renderers/colliders 需要从 owner 获取。
    /// </summary>
    public class StealthAbility : MonoBehaviour, IEnemyAbility
    {
        [SerializeField] private float revealRadius = 5f;
        [SerializeField] private float rehideDelay = 1.5f;
        [SerializeField] private LayerMask towerLayer = -1;

        private bool isRevealed;
        private float timeSinceLastSeen;
        private EnemyBase cachedOwner;

        public int Priority => 10;

        public void OnSpawn(EnemyBase owner)
        {
            cachedOwner = owner;
            isRevealed = false;
            timeSinceLastSeen = 0f;
            SetOwnerVisibility(false);
            SetOwnerCollidersActive(false);
        }

        public void OnUpdate(EnemyBase owner)
        {
            // 反隐命中强制显形覆盖
            if (owner.IsRevealedOverride)
            {
                SetOwnerVisibility(true);
                SetOwnerCollidersActive(true);
                timeSinceLastSeen = rehideDelay;
                return;
            }

            // 检查附近是否有具备反隐能力的炮塔
            Collider[] towers = Physics.OverlapSphere(owner.transform.position, revealRadius, towerLayer);
            bool hasRevealTower = false;
            foreach (var col in towers)
            {
                if (col == null || !col.CompareTag("Tower")) continue;
                var tb = col.GetComponent<TowerBase>();
                if (tb != null && (tb.ActiveCounters & CounterAbility.RevealStealth) != CounterAbility.None)
                {
                    hasRevealTower = true;
                    break;
                }
            }

            if (hasRevealTower)
            {
                if (!isRevealed)
                {
                    isRevealed = true;
                    SetOwnerVisibility(true);
                    SetOwnerCollidersActive(true);
                }
                timeSinceLastSeen = 0f;
            }
            else if (isRevealed)
            {
                timeSinceLastSeen += Time.deltaTime;
                if (timeSinceLastSeen >= rehideDelay)
                {
                    isRevealed = false;
                    SetOwnerVisibility(false);
                    SetOwnerCollidersActive(false);
                }
            }
            else
            {
                SetOwnerVisibility(false);
                SetOwnerCollidersActive(false);
            }
        }

        public void OnTakeDamage(EnemyBase owner, ref int damage)
        {
            // 不因单纯受伤显形
        }

        public void OnDeath(EnemyBase owner)
        {
            SetOwnerVisibility(true);
            SetOwnerCollidersActive(true);
        }

        private void SetOwnerVisibility(bool visible)
        {
            if (cachedOwner == null) return;
            var renderers = cachedOwner.GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers)
                if (r != null) r.enabled = visible;
        }

        private void SetOwnerCollidersActive(bool active)
        {
            if (cachedOwner == null) return;
            var colliders = cachedOwner.GetComponentsInChildren<Collider>(true);
            foreach (var c in colliders)
                if (c != null && !c.isTrigger)
                    c.enabled = active;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0, 0, 1, 0.2f);
            if (cachedOwner != null)
                Gizmos.DrawWireSphere(cachedOwner.transform.position, revealRadius);
        }
    }
}
