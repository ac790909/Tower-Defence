using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Economy;
using TowerDefense.Level;

namespace TowerDefense.Enemy
{
    public class EnemyBase : MonoBehaviour
    {
        [Header("Stats")]
        [SerializeField] protected float moveSpeed = 3f;
        [SerializeField] protected int maxHealth = 100;
        [SerializeField] protected int goldReward = 10;
        [SerializeField] protected int damageToBase = 1;
        [SerializeField] protected EnemyType enemyType = EnemyType.Basic;

        [Header("Visual")]
        [SerializeField] protected GameObject deathEffect;

        protected int currentHealth;
        protected float currentSpeed;
        protected float baseSpeed;
        protected Transform[] waypoints;
        protected int currentWaypointIndex = 0;
        protected bool isDead = false;

        // Slow effect state
        private float slowTimer = 0f;
        private float slowMultiplier = 1f;

        // Pool reference for recycling
        private EnemyPool poolReference;
        private string poolKey;

        public EnemyType Type => enemyType;

        public virtual void Initialize(Transform[] waypoints, EnemyType type)
        {
            if (waypoints == null || waypoints.Length == 0)
            {
                Debug.LogError($"EnemyBase.Initialize: waypoints is null or empty for {gameObject.name}");
                Destroy(gameObject);
                return;
            }

            this.waypoints = waypoints;
            this.enemyType = type;
            currentWaypointIndex = 0;
            isDead = false;
            currentHealth = maxHealth;
            slowTimer = 0f;
            slowMultiplier = 1f;

            // Read gold reward from CostConfig so pool-reused enemies get the correct value
            if (EconomyManager.Instance != null && EconomyManager.Instance.CostConfig != null)
                goldReward = EconomyManager.Instance.CostConfig.GetEnemyReward(type);
            else
                goldReward = 10; // fallback

            ApplyTypeModifiers();
            baseSpeed = currentSpeed;
        }

        public void SetPoolReference(EnemyPool pool, string key)
        {
            poolReference = pool;
            poolKey = key;
        }

        /// <summary>Apply a slowdown effect. amount: 0.5 = half speed. duration in seconds.</summary>
        public void ApplySlow(float amount, float duration)
        {
            slowMultiplier = Mathf.Min(slowMultiplier, amount);
            slowTimer = Mathf.Max(slowTimer, duration);
            currentSpeed = baseSpeed * slowMultiplier;
        }

        protected virtual void ApplyTypeModifiers()
        {
            switch (enemyType)
            {
                case EnemyType.Fast:
                    currentSpeed = moveSpeed * 2f;
                    currentHealth = maxHealth / 2;
                    break;
                case EnemyType.Heavy:
                    currentSpeed = moveSpeed * 0.5f;
                    currentHealth = maxHealth * 3;
                    gameObject.transform.localScale *= 1.5f;
                    break;
                case EnemyType.Flying:
                    currentSpeed = moveSpeed * 1.3f;
                    transform.position += Vector3.up * 3f;
                    break;
                case EnemyType.Boss:
                    currentSpeed = moveSpeed * 0.6f;
                    currentHealth = maxHealth * 10;
                    goldReward *= 10;
                    gameObject.transform.localScale *= 2.5f;
                    break;
                default:
                    currentSpeed = moveSpeed;
                    break;
            }
        }

        protected virtual void Update()
        {
            if (isDead || waypoints == null || waypoints.Length == 0) return;

            // Update slow timer
            if (slowTimer > 0)
            {
                slowTimer -= Time.deltaTime;
                if (slowTimer <= 0)
                {
                    slowMultiplier = 1f;
                    currentSpeed = baseSpeed;
                }
            }

            if (currentWaypointIndex >= waypoints.Length)
            {
                ReachBase();
                return;
            }

            Transform target = waypoints[currentWaypointIndex];
            Vector3 direction = (target.position - transform.position).normalized;
            transform.position = Vector3.MoveTowards(transform.position, target.position, currentSpeed * Time.deltaTime);

            if (direction != Vector3.zero)
                transform.rotation = Quaternion.LookRotation(direction);

            if (Vector3.Distance(transform.position, target.position) < 0.2f)
            {
                currentWaypointIndex++;
            }
        }

        public virtual void TakeDamage(int damage)
        {
            if (isDead) return;

            currentHealth -= damage;
            if (currentHealth <= 0)
            {
                Die();
            }
        }

        protected virtual void Die()
        {
            if (isDead) return;
            isDead = true;

            if (EconomyManager.Instance != null)
                EconomyManager.Instance.EarnGold(goldReward);
            EventBus.Publish(new EnemyKilledEvent { GoldReward = goldReward, Position = transform.position });

            if (deathEffect != null)
                Instantiate(deathEffect, transform.position, Quaternion.identity);

            ReturnToPoolOrDestroy();
        }

        protected virtual void ReachBase()
        {
            if (isDead) return;
            isDead = true;

            if (EconomyManager.Instance != null)
                EconomyManager.Instance.LoseLife(damageToBase);
            EventBus.Publish(new EnemyReachedBaseEvent { Damage = damageToBase });

            ReturnToPoolOrDestroy();
        }

        private void ReturnToPoolOrDestroy()
        {
            if (poolReference != null && !string.IsNullOrEmpty(poolKey))
            {
                transform.localScale = Vector3.one;
                poolReference.Return(poolKey, gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}
