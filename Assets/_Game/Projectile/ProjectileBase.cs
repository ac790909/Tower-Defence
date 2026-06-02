using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Audio;

namespace TowerDefense.Projectile
{
    public class ProjectileBase : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private float lifetime = 5f;

        private Transform target;
        private int damage;
        private float speed;
        private bool splashDamage;
        private float splashRadius;
        private bool slowEffect;
        private float slowAmount;
        private float slowDuration;
        private bool pierce;
        private int maxPierceCount;
        private int hitCount = 0;

        private ProjectilePool poolReference;
        private string poolKey;

        [Header("VFX")]
        [SerializeField] private GameObject hitEffect;
        [SerializeField] private AudioClip hitSound;

        public void Initialize(
            Transform target,
            int damage,
            float speed,
            bool splashDamage = false,
            float splashRadius = 3f,
            bool slowEffect = false,
            float slowAmount = 0.5f,
            float slowDuration = 2f,
            bool pierce = false,
            int maxPierceCount = 0)
        {
            this.target = target;
            this.damage = damage;
            this.speed = speed;
            this.splashDamage = splashDamage;
            this.splashRadius = splashRadius;
            this.slowEffect = slowEffect;
            this.slowAmount = slowAmount;
            this.slowDuration = slowDuration;
            this.pierce = pierce;
            this.maxPierceCount = maxPierceCount;
            this.hitCount = 0;

            poolReference = ProjectilePool.Instance;
            if (poolReference != null)
                poolKey = gameObject.name;

            StopAllCoroutines();
            StartCoroutine(AutoDestroy());
        }

        private IEnumerator AutoDestroy()
        {
            yield return new WaitForSeconds(lifetime);
            ReturnOrDestroy();
        }

        private void Update()
        {
            if (target == null)
            {
                ReturnOrDestroy();
                return;
            }

            Vector3 direction = (target.position - transform.position).normalized;
            transform.position += direction * speed * Time.deltaTime;

            if (direction != Vector3.zero)
                transform.rotation = Quaternion.LookRotation(direction);

            if (Vector3.Distance(transform.position, target.position) < 0.5f)
            {
                HitTarget();
            }
        }

        private void HitTarget()
        {
            if (splashDamage)
                DoSplashDamage();
            else
                DealDamage(target.gameObject);

            // Play hit sound
            if (hitSound != null)
            {
                var audioMgr = Audio.AudioManager.Instance;
                if (audioMgr != null) audioMgr.PlaySFX(hitSound);
            }

            if (hitEffect != null)
                Instantiate(hitEffect, transform.position, Quaternion.identity);

            if (pierce && hitCount < maxPierceCount)
            {
                hitCount++;
                FindNewTarget();
            }
            else
            {
                ReturnOrDestroy();
            }
        }

        private void DealDamage(GameObject enemyObj)
        {
            if (enemyObj == null) return;
            var enemy = enemyObj.GetComponent<Enemy.EnemyBase>();
            if (enemy != null)
            {
                enemy.TakeDamage(damage);
                // Apply slow effect if configured
                if (slowEffect)
                    enemy.ApplySlow(slowAmount, slowDuration);
            }
        }

        private void DoSplashDamage()
        {
            Collider[] colliders = Physics.OverlapSphere(transform.position, splashRadius);
            HashSet<int> hitInstanceIds = new HashSet<int>();
            foreach (var col in colliders)
            {
                if (col == null) continue;
                if (!col.CompareTag("Enemy")) continue;
                GameObject enemyObj = col.gameObject;
                int instanceId = enemyObj.GetInstanceID();
                if (!hitInstanceIds.Add(instanceId)) continue;
                var enemy = col.GetComponent<Enemy.EnemyBase>();
                if (enemy != null)
                {
                    enemy.TakeDamage(damage);
                    if (slowEffect)
                        enemy.ApplySlow(slowAmount, slowDuration);
                }
            }
        }

        private void FindNewTarget()
        {
            Collider[] colliders = Physics.OverlapSphere(transform.position, 20f);
            float closest = float.MaxValue;
            Transform newTarget = null;

            foreach (var col in colliders)
            {
                if (col == null) continue;
                if (col.CompareTag("Enemy") && col.transform != target)
                {
                    float dist = Vector3.Distance(transform.position, col.transform.position);
                    if (dist < closest)
                    {
                        closest = dist;
                        newTarget = col.transform;
                    }
                }
            }

            target = newTarget;
            if (target == null)
                ReturnOrDestroy();
        }

        private void ReturnOrDestroy()
        {
            if (poolReference != null && !string.IsNullOrEmpty(poolKey))
                poolReference.Return(poolKey, gameObject);
            else
                Destroy(gameObject);
        }

        private void OnDrawGizmosSelected()
        {
            if (splashDamage)
            {
                Gizmos.color = new Color(1, 0.5f, 0, 0.3f);
                Gizmos.DrawWireSphere(transform.position, splashRadius);
            }
        }
    }
}
