using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Audio;

namespace TowerDefense.Tower
{
    public class TowerAttack : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TowerBase towerBase;

        [Header("Settings")]
        [SerializeField] private LayerMask enemyLayer = -1;

        private float fireCooldown = 0f;
        private Transform currentTarget;
        private TowerConfig.TowerLevelStats stats;

        private void Start()
        {
            if (towerBase == null)
                towerBase = GetComponent<TowerBase>();

            var stats = towerBase?.GetCurrentStats();
            if (stats != null)
                fireCooldown = 1f / stats.fireRate;
        }

        private void Update()
        {
            if (towerBase == null) return;

            stats = towerBase.GetCurrentStats();
            if (stats == null) return;

            fireCooldown -= Time.deltaTime;

            FindTarget();

            if (currentTarget != null)
            {
                RotateTowardsTarget();

                if (fireCooldown <= 0f)
                {
                    Fire();
                    fireCooldown = 1f / stats.fireRate;
                }
            }
        }

        private void FindTarget()
        {
            if (currentTarget != null && IsTargetInRange(currentTarget))
                return;

            currentTarget = null;
            float range = stats != null ? stats.range : 8f;

            Collider[] colliders = Physics.OverlapSphere(transform.position, range, enemyLayer);
            float closestDistance = float.MaxValue;

            foreach (var col in colliders)
            {
                if (col.CompareTag("Enemy"))
                {
                    float distance = Vector3.Distance(transform.position, col.transform.position);
                    if (distance < closestDistance)
                    {
                        closestDistance = distance;
                        currentTarget = col.transform;
                    }
                }
            }
        }

        private bool IsTargetInRange(Transform target)
        {
            if (target == null) return false;
            float range = stats != null ? stats.range : 8f;
            return Vector3.Distance(transform.position, target.position) <= range;
        }

        private void RotateTowardsTarget()
        {
            Vector3 direction = (currentTarget.position - transform.position).normalized;
            direction.y = 0;
            if (direction != Vector3.zero)
            {
                Quaternion lookRotation = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * 10f);
            }
        }

        private void Fire()
        {
            if (currentTarget == null || stats == null) return;
            if (towerBase.FirePoint == null) return;

            GameObject projPrefab = towerBase.Config != null ? towerBase.Config.projectilePrefab : null;
            if (projPrefab == null) return;

            GameObject proj = Projectile.ProjectilePool.Instance != null
                ? Projectile.ProjectilePool.Instance.Get(projPrefab.name)
                : Instantiate(projPrefab, towerBase.FirePoint.position, Quaternion.identity);

            if (proj == null)
                proj = Instantiate(projPrefab, towerBase.FirePoint.position, Quaternion.identity);

            proj.transform.position = towerBase.FirePoint.position;
            proj.transform.rotation = towerBase.FirePoint.rotation;

            var projectile = proj.GetComponent<Projectile.ProjectileBase>();
            if (projectile != null)
            {
                projectile.Initialize(
                    currentTarget,
                    stats.damage,
                    stats.projectileSpeed,
                    stats.splashDamage,
                    stats.splashRadius,
                    stats.slowEffect,
                    stats.slowAmount,
                    stats.slowDuration,
                    stats.pierce,
                    stats.maxPierceCount
                );
            }

            // Play attack sound
            var audioMgr = Audio.AudioManager.Instance;
            if (audioMgr != null && towerBase.Config != null && towerBase.Config.attackSound != null)
                audioMgr.PlaySFX(towerBase.Config.attackSound);
        }

        private void OnDrawGizmosSelected()
        {
            if (stats != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(transform.position, stats.range);
            }
        }
    }
}
