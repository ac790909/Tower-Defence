using UnityEngine;
using TowerDefense.Tower;

namespace TowerDefense.Enemy.Abilities
{
    /// <summary>
    /// 隐身能力 — 全程隐形(禁用Collider)，仅在具备反隐能力(RevealStealth)的炮塔
    /// 范围内才显形可被攻击。被反隐投射物命中后持续显形3秒。
    /// </summary>
    public class StealthAbility : MonoBehaviour, IEnemyAbility
    {
        [SerializeField] private float revealRadius = 5f;
        [SerializeField] private float rehideDelay = 1.5f;
        [SerializeField] private LayerMask towerLayer = -1;

        private bool isRevealed;
        private float timeSinceLastSeen;
        private Renderer[] renderers;
        private Collider[] colliders;

        public int Priority => 10;

        private void Awake()
        {
            renderers = GetComponentsInChildren<Renderer>(true);
            colliders = GetComponentsInChildren<Collider>(true);
        }

        public void OnSpawn(EnemyBase owner)
        {
            isRevealed = false;
            timeSinceLastSeen = 0f;
            SetVisibility(false);
            SetCollidersActive(false);
        }

        public void OnUpdate(EnemyBase owner)
        {
            // 反隐命中强制显形覆盖
            if (owner.IsRevealedOverride)
            {
                SetVisibility(true);
                SetCollidersActive(true);
                timeSinceLastSeen = rehideDelay;
                return;
            }

            // 检查附近是否有具备反隐能力的炮塔
            Collider[] towers = Physics.OverlapSphere(owner.transform.position, revealRadius, towerLayer);
            bool hasRevealTower = false;
            foreach (var col in towers)
            {
                if (col == null || !col.CompareTag("Tower")) continue;
                var tc = col.GetComponent<TowerController>();
                if (tc != null && (tc.ActiveCounters & CounterAbility.RevealStealth) != CounterAbility.None)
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
                    SetVisibility(true);
                    SetCollidersActive(true);
                }
                timeSinceLastSeen = 0f;
            }
            else if (isRevealed)
            {
                timeSinceLastSeen += Time.deltaTime;
                if (timeSinceLastSeen >= rehideDelay)
                {
                    isRevealed = false;
                    SetVisibility(false);
                    SetCollidersActive(false);
                }
            }
            else
            {
                SetVisibility(false);
                SetCollidersActive(false);
            }
        }

        public void OnTakeDamage(EnemyBase owner, ref int damage)
        {
            // 不因单纯受伤显形
        }

        public void OnDeath(EnemyBase owner)
        {
            SetVisibility(true);
            SetCollidersActive(true);
        }

        private void SetVisibility(bool visible)
        {
            if (renderers == null) return;
            foreach (var r in renderers)
                if (r != null) r.enabled = visible;
        }

        private void SetCollidersActive(bool active)
        {
            if (colliders == null) return;
            foreach (var c in colliders)
                if (c != null && !c.isTrigger)
                    c.enabled = active;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0, 0, 1, 0.2f);
            Gizmos.DrawWireSphere(transform.position, revealRadius);
        }
    }
}
