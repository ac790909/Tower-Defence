using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Economy;
using TowerDefense.Enemy.Abilities;
using TowerDefense.UI;

namespace TowerDefense.Enemy
{
    public class EnemyBase : MonoBehaviour
    {
        // Config assigned at spawn via Initialize()
        public EnemyConfig Config { get; private set; }

        protected int currentHealth;
        protected float currentSpeed;
        protected float baseSpeed;
        protected List<Vector3> pathPoints;
        protected int currentWaypointIndex = 0;
        protected bool isDead = false;
        /// <summary>当前路径点列表（供能力组件读取）</summary>
        public List<Vector3> PathPoints => pathPoints;
        private float currentFlyHeight;

        // Slow effect state - support stacking from multiple towers
        private struct SlowEntry
        {
            public float amount;
            public float endTime;
        }
        private List<SlowEntry> activeSlows = new List<SlowEntry>();

        // Pool reference for recycling
        private EnemyPool poolReference;
        private string poolKey;

        // 能力组件缓存
        private List<IEnemyAbility> abilities = new List<IEnemyAbility>();

        public int CurrentHealth => currentHealth;
        public float CurrentSpeed => currentSpeed;
        public int CurrentWaypointIndex => currentWaypointIndex;
        public bool IsDead => isDead;

        // ── CounterAbility 标记（由投射物命中时设置） ──
        private bool hasArmorPierce;
        private float antiHealTimer;

        /// <summary>设置破甲标记（本帧内 ArmoredAbility 跳过减伤）</summary>
        public void SetArmorPierce(bool val) { hasArmorPierce = val; }
        /// <summary>检查破甲标记（由 ArmoredAbility 消费）</summary>
        public bool ConsumeArmorPierce() { bool v = hasArmorPierce; hasArmorPierce = false; return v; }

        /// <summary>设置禁疗（持续 duration 秒内无法被治疗）</summary>
        public void SetAntiHeal(float duration) { antiHealTimer = Mathf.Max(antiHealTimer, duration); }
        /// <summary>是否处于禁疗状态</summary>
        public bool IsAntiHealed => antiHealTimer > 0f;

        /// <summary>设置反隐显形（由 StealthAbility 具体实现，此处仅为标记）</summary>
        private float revealedTimer;
        public void SetRevealed(bool val) { revealedTimer = val ? 3f : 0f; }
        public bool IsRevealedOverride => revealedTimer > 0f;

        // 受击闪白用
        private Renderer[] cachedRenderers;
        private bool isFlashing;

        private void Awake()
        {
            // 自动收集自身及子对象上的所有能力组件
            abilities.Clear();
            var comps = GetComponentsInChildren<IEnemyAbility>(true);
            foreach (var c in comps)
            {
                if (c != null)
                    abilities.Add(c);
            }
            abilities.Sort((a, b) => a.Priority.CompareTo(b.Priority));
        }

        /// <summary>Initialize with BFS-generated path points (List of world positions).</summary>
        public virtual void Initialize(List<Vector3> pathPoints, EnemyConfig config)
        {
            if (pathPoints == null || pathPoints.Count == 0)
            {
                Debug.LogError($"EnemyBase.Initialize: pathPoints is null or empty for {gameObject.name}");
                EventBus.Publish(new EnemyKilledEvent { GoldReward = 0, Position = transform.position });
                Destroy(gameObject);
                return;
            }

            if (config == null)
            {
                Debug.LogError($"EnemyBase.Initialize: config is null for {gameObject.name}");
                EventBus.Publish(new EnemyKilledEvent { GoldReward = 0, Position = transform.position });
                Destroy(gameObject);
                return;
            }

            this.pathPoints = new List<Vector3>(pathPoints);
            Config = config;
            currentWaypointIndex = 0;
            isDead = false;
            activeSlows.Clear();

            // 从配置读取属性，不再需要 switch-case
            currentHealth = config.baseMaxHealth;
            currentSpeed = config.baseMoveSpeed;
            baseSpeed = config.baseMoveSpeed;

            // 飞行高度
            currentFlyHeight = config.isFlying ? config.flyHeight : 0f;
            if (config.isFlying)
                transform.position += Vector3.up * currentFlyHeight;

            // 缩放
            transform.localScale = config.modelScale;

            // 材质覆盖
            if (config.materialOverride != null)
            {
                var renderer = GetComponentInChildren<Renderer>();
                if (renderer != null)
                    renderer.material = config.materialOverride;
            }

            // 加载能力预制体（从 EnemyConfig 中引用）
            if (config.abilityPrefabs != null)
            {
                foreach (var abilityPrefab in config.abilityPrefabs)
                {
                    if (abilityPrefab != null)
                    {
                        var go = Instantiate(abilityPrefab, transform);
                        // 新实例化的能力组件也会被 GetComponentsInChildren 收集到
                    }
                }
            }

            // 重新收集能力（包含刚加载的预制体中的组件）
            abilities.Clear();
            var allComps = GetComponentsInChildren<IEnemyAbility>(true);
            foreach (var c in allComps)
            {
                if (c != null && !abilities.Contains(c))
                    abilities.Add(c);
            }
            abilities.Sort((a, b) => a.Priority.CompareTo(b.Priority));

            // 调用所有能力的 OnSpawn
            foreach (var ability in abilities)
                ability.OnSpawn(this);

            // 击杀奖励直接来自 EnemyConfig
            _goldReward = config.goldReward;

            // 自动添加血条
            if (gameObject.GetComponent<TowerDefense.UI.EnemyHealthBar>() == null)
                gameObject.AddComponent<TowerDefense.UI.EnemyHealthBar>();
        }

        // 内部持有的奖励值
        private int _goldReward;

        public void SetPoolReference(EnemyPool pool, string key)
        {
            poolReference = pool;
            poolKey = key;
        }

        /// <summary>Apply a slowdown effect. amount: 0.5 = half speed. duration in seconds.</summary>
        public void ApplySlow(float amount, float duration)
        {
            activeSlows.Add(new SlowEntry { amount = amount, endTime = Time.time + duration });
            RecalculateSlow();
        }

        private void RecalculateSlow()
        {
            activeSlows.RemoveAll(entry => Time.time >= entry.endTime);
            if (activeSlows.Count == 0)
            {
                currentSpeed = baseSpeed;
            }
            else
            {
                float minMultiplier = 1f;
                foreach (var entry in activeSlows)
                {
                    if (entry.amount < minMultiplier)
                        minMultiplier = entry.amount;
                }
                currentSpeed = baseSpeed * minMultiplier;
            }
        }

        /// <summary>治疗敌人（受禁疗影响）</summary>
        public virtual void Heal(int amount)
        {
            if (isDead) return;
            if (IsAntiHealed) return;
            currentHealth = Mathf.Min(currentHealth + amount, Config.baseMaxHealth);
        }

        /// <summary>设置波次数值缩放（在 Initialize 后调用）</summary>
        public virtual void SetScaling(float hpMultiplier, float speedMultiplier, float rewardMultiplier)
        {
            currentHealth = Mathf.RoundToInt(currentHealth * hpMultiplier);
            currentSpeed = currentSpeed * speedMultiplier;
            baseSpeed = currentSpeed;
            _goldReward = Mathf.RoundToInt(_goldReward * rewardMultiplier);
        }

        protected virtual void Update()
        {
            if (isDead) return;
            if (pathPoints == null || pathPoints.Count == 0) return;

            // 调用能力的 OnUpdate
            for (int i = 0; i < abilities.Count; i++)
                abilities[i].OnUpdate(this);

            // 递减反隐强制显形计时
            if (revealedTimer > 0f) revealedTimer -= Time.deltaTime;

            // 递减禁疗计时
            if (antiHealTimer > 0f) antiHealTimer -= Time.deltaTime;

            // Update active slows - remove expired entries and recalculate
            RecalculateSlow();

            if (currentWaypointIndex >= pathPoints.Count)
            {
                ReachBase();
                return;
            }

            Vector3 targetPos = pathPoints[currentWaypointIndex];
            // 飞行敌人将目标抬高到飞行高度，保持恒定高度沿 XZ 路径飞行
            if (Config != null && Config.isFlying)
                targetPos.y = currentFlyHeight;
            Vector3 direction = (targetPos - transform.position).normalized;
            transform.position = Vector3.MoveTowards(transform.position, targetPos, currentSpeed * Time.deltaTime);

            if (direction != Vector3.zero)
            {
                if (Config != null && Config.isFlying)
                {
                    transform.rotation = Quaternion.LookRotation(direction);
                }
                else
                {
                    Vector3 flatDir = new Vector3(direction.x, 0, direction.z);
                    if (flatDir != Vector3.zero)
                        transform.rotation = Quaternion.LookRotation(flatDir);
                }
            }

            if (Vector3.Distance(transform.position, targetPos) < 0.2f)
            {
                currentWaypointIndex++;
            }
        }

        public virtual void TakeDamage(int damage)
        {
            if (isDead) return;

            // 能力可修改伤害值
            int modifiedDamage = damage;
            for (int i = 0; i < abilities.Count; i++)
                abilities[i].OnTakeDamage(this, ref modifiedDamage);

            currentHealth -= modifiedDamage;
            // 受击闪白效果
            FlashDamage();
            if (currentHealth <= 0)
            {
                Die();
            }
        }

        /// <summary>受击闪白 + 小型受击粒子（不修改共享材质）</summary>
        private void FlashDamage()
        {
            if (isFlashing) return;
            if (cachedRenderers == null)
                cachedRenderers = GetComponentsInChildren<Renderer>(true);
            if (cachedRenderers.Length == 0) return;
            isFlashing = true;
            StartCoroutine(FlashCoroutine());

            // 受击粒子 — 白色小爆散（与死亡粒子配合形成双重反馈）
            SpawnHitSpark();
        }

        /// <summary>受击火花 — 2-3个白色小粒子瞬间爆散</summary>
        private void SpawnHitSpark()
        {
            var go = new GameObject("HitSpark");
            go.transform.position = transform.position + Vector3.up * 0.3f;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startColor = new Color(1f, 1f, 1f, 0.9f);
            main.startSize = 0.06f;
            main.startLifetime = 0.15f;
            main.maxParticles = 5;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = true;
            var emit = ps.emission;
            emit.enabled = true;
            emit.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)3) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.1f;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
            vel.y = new ParticleSystem.MinMaxCurve(1f, 2.5f);
            vel.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
            Destroy(go, 0.2f);
        }

        private IEnumerator FlashCoroutine()
        {
            // 使用 PropertyBlock 临时调亮（不创建材质实例）
            var blocks = new MaterialPropertyBlock[cachedRenderers.Length];
            for (int i = 0; i < cachedRenderers.Length; i++)
            {
                if (cachedRenderers[i] != null)
                {
                    blocks[i] = new MaterialPropertyBlock();
                    cachedRenderers[i].GetPropertyBlock(blocks[i]);
                    blocks[i].SetColor("_Color", Color.white);
                    cachedRenderers[i].SetPropertyBlock(blocks[i]);
                }
            }

            yield return new WaitForSeconds(0.08f);

            // 恢复原始颜色
            for (int i = 0; i < cachedRenderers.Length; i++)
            {
                if (cachedRenderers[i] != null && blocks[i] != null)
                {
                    cachedRenderers[i].GetPropertyBlock(blocks[i]);
                    // 清除 PropertyBlock 恢复原始材质颜色
                    cachedRenderers[i].SetPropertyBlock(null);
                }
            }
            isFlashing = false;
        }

        protected virtual void Die()
        {
            if (isDead) return;
            isDead = true;

            // 调用能力的 OnDeath
            for (int i = 0; i < abilities.Count; i++)
                abilities[i].OnDeath(this);

            if (EconomyManager.Instance != null)
                EconomyManager.Instance.EarnGold(_goldReward);
            EventBus.Publish(new EnemyKilledEvent { GoldReward = _goldReward, Position = transform.position });

            // 死亡特效 — 低多边形风格粒子爆散（按敌人类型区分颜色）
            SpawnDeathParticles();

            ReturnToPoolOrDestroy();
        }

        /// <summary>死亡粒子爆散 — 按敌人类型区分颜色和爆散形态</summary>
        private void SpawnDeathParticles()
        {
            Color color;
            int count;
            float size;
            float lifetime;
            float spread;  // 水平扩散幅度
            float upSpeed; // 上升速度

            if (Config == null)
            {
                color = new Color(0.7f, 0.3f, 0.1f); count = 8; size = 0.15f; lifetime = 0.4f; spread = 2f; upSpeed = 2f;
            }
            else switch (Config.archetype)
            {
                case EnemyArchetype.Basic:
                    color = new Color(0.6f, 0.4f, 0.2f); count = 6; size = 0.12f; lifetime = 0.3f; spread = 1.5f; upSpeed = 2f; break;
                case EnemyArchetype.Fast:
                    color = new Color(0.3f, 0.7f, 0.3f); count = 8; size = 0.08f; lifetime = 0.25f; spread = 3f; upSpeed = 3f; break;
                case EnemyArchetype.Heavy:
                case EnemyArchetype.Armored:
                    color = new Color(0.5f, 0.5f, 0.5f); count = 12; size = 0.2f; lifetime = 0.5f; spread = 1.5f; upSpeed = 1.5f; break;
                case EnemyArchetype.Flying:
                    color = new Color(0.3f, 0.5f, 0.8f); count = 10; size = 0.1f; lifetime = 0.35f; spread = 2.5f; upSpeed = -1f; break;
                case EnemyArchetype.Boss:
                    color = new Color(0.9f, 0.3f, 0.1f); count = 20; size = 0.25f; lifetime = 0.6f; spread = 3f; upSpeed = 3f; break;
                case EnemyArchetype.Stealth:
                    color = new Color(0.5f, 0.2f, 0.6f); count = 10; size = 0.1f; lifetime = 0.4f; spread = 2f; upSpeed = 1.5f; break;
                case EnemyArchetype.Healer:
                    color = new Color(0.2f, 0.8f, 0.4f); count = 8; size = 0.12f; lifetime = 0.35f; spread = 1.5f; upSpeed = 2.5f; break;
                default:
                    color = new Color(0.7f, 0.3f, 0.1f); count = 8; size = 0.15f; lifetime = 0.4f; spread = 2f; upSpeed = 2f; break;
            }

            // 外层：向外扩散粒子
            var outerGO = new GameObject("DeathParticles");
            outerGO.transform.position = transform.position + Vector3.up * 0.5f;
            var ps = outerGO.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startColor = new Color(color.r, color.g, color.b, 0.8f);
            main.startSize = size;
            main.startLifetime = lifetime;
            main.maxParticles = count + 4;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = true;
            var emit = ps.emission;
            emit.enabled = true;
            emit.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)count) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.3f;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-spread, spread);
            vel.y = new ParticleSystem.MinMaxCurve(upSpeed * 0.5f, upSpeed);
            vel.z = new ParticleSystem.MinMaxCurve(-spread, spread);
            var renderer = outerGO.GetComponent<ParticleSystemRenderer>();
            renderer.material = new Material(Shader.Find("Sprites/Default"));
            renderer.material.color = color;
            Destroy(outerGO, lifetime + 0.2f);

            // 内层：灼热核心（Boss/重甲额外小爆发）
            if (count >= 12)
            {
                var innerGO = new GameObject("DeathCore");
                innerGO.transform.position = transform.position + Vector3.up * 0.5f;
                var innerPs = innerGO.AddComponent<ParticleSystem>();
                var innerMain = innerPs.main;
                innerMain.startColor = new Color(1f, 1f, 1f, 0.9f);
                innerMain.startSize = size * 0.4f;
                innerMain.startLifetime = lifetime * 0.5f;
                innerMain.maxParticles = count / 2;
                innerMain.simulationSpace = ParticleSystemSimulationSpace.World;
                innerMain.playOnAwake = true;
                var innerEmit = innerPs.emission;
                innerEmit.enabled = true;
                innerEmit.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)(count / 2)) });
                var innerShape = innerPs.shape;
                innerShape.shapeType = ParticleSystemShapeType.Sphere;
                innerShape.radius = 0.1f;
                var innerVel = innerPs.velocityOverLifetime;
                innerVel.enabled = true;
                innerVel.x = new ParticleSystem.MinMaxCurve(-spread * 0.5f, spread * 0.5f);
                innerVel.y = new ParticleSystem.MinMaxCurve(upSpeed, upSpeed * 1.5f);
                innerVel.z = new ParticleSystem.MinMaxCurve(-spread * 0.5f, spread * 0.5f);
                var innerRenderer = innerGO.GetComponent<ParticleSystemRenderer>();
                innerRenderer.material = new Material(Shader.Find("Sprites/Default"));
                innerRenderer.material.color = Color.white;
                Destroy(innerGO, lifetime * 0.5f + 0.2f);
            }
        }

        protected virtual void ReachBase()
        {
            if (isDead) return;
            isDead = true;

            int dmg = Config != null ? Config.damageToBase : 1;
            if (EconomyManager.Instance != null)
                EconomyManager.Instance.LoseLife(dmg);
            EventBus.Publish(new EnemyReachedBaseEvent { Damage = dmg });

            ReturnToPoolOrDestroy();
        }

        private void ReturnToPoolOrDestroy()
        {
            if (poolReference != null && !string.IsNullOrEmpty(poolKey))
            {
                poolReference.Return(poolKey, gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
    }
}
