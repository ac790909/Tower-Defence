using UnityEngine;

namespace TowerDefense.Enemy.Abilities
{
    /// <summary>
    /// 隐身能力 — 敌人进入炮塔范围时才显形，脱离范围一段时间后重新隐形。
    /// 受反隐（RevealStealth）命中后强制显形 3 秒。
    /// 隐身状态禁用 Collider → 无法被炮塔锁定。
    /// </summary>
    public class StealthAbility : MonoBehaviour, IEnemyAbility
    {
        [SerializeField] private float revealRadius = 8f;
        [SerializeField] private float rehideDelay = 1.5f;
        [SerializeField] private LayerMask towerLayer = -1;

        private bool isRevealed = false;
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
            // 反隐强制显形覆盖
            if (owner.IsRevealedOverride)
            {
                SetVisibility(true);
                SetCollidersActive(true);
                return;
            }

            Collider[] towers = Physics.OverlapSphere(
                owner.transform.position, revealRadius, towerLayer
            );

            if (towers.Length > 0)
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
        }

        public void OnTakeDamage(EnemyBase owner, ref int damage)
        {
            // 受伤时立即显形
            if (!isRevealed)
            {
                isRevealed = true;
                SetVisibility(true);
                SetCollidersActive(true);
                timeSinceLastSeen = rehideDelay; // 短暂延迟后重新隐身
            }
        }

        public void OnDeath(EnemyBase owner)
        {
            SetVisibility(true); // 死亡时确保可见（播放死亡特效）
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
