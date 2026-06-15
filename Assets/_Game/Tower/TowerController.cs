using UnityEngine;
using TowerDefense.Tower.Targeting;
using TowerDefense.Enemy;

namespace TowerDefense.Tower
{
    /// <summary>
    /// 炮塔控制器 — 替代原来的 TowerAttack。
    /// 使用策略模式执行攻击，支持多种瞄准策略。
    /// </summary>
    public class TowerController : MonoBehaviour
    {
        [SerializeField] private TowerBase towerBase;
        [SerializeField] private LayerMask enemyLayer = (LayerMask)~0; // Everything

        private Transform currentTarget;
        private float fireCooldownTimer;
        private float lastBuffTime = -999f;  // 初始负值确保首次无条件触发
        private float forceFireTimer;        // 累积未开火时间，超时强制开火
        private TowerConfig towerConfig;
        private TowerConfig.TowerLevelStats currentStats;

        // ── Buff 系统（由 SupportBuffAttack 设置） ──
        public float BuffDamageMultiplier { get; set; } = 1f;
        public float BuffFireRateMultiplier { get; set; } = 1f;

        /// <summary>发射点位置（来自 TowerBase）</summary>
        public Transform FirePoint => towerBase != null ? towerBase.FirePoint : null;

        /// <summary>攻击音效（来自 TowerConfig）</summary>
        public AudioClip AttackSound => towerConfig != null ? towerConfig.attackSound : null;

        /// <summary>攻击类型（克制系统用）</summary>
        public AttackType TowerAttackType => towerConfig != null ? towerConfig.attackType : AttackType.Physical;

        /// <summary>炮塔当前激活的应对能力（来自 TowerBase）</summary>
        public Tower.CounterAbility ActiveCounters => towerBase != null ? towerBase.ActiveCounters : Tower.CounterAbility.None;

        /// <summary>投射物预制体（来自 TowerConfig）</summary>
        public GameObject ProjectilePrefab => towerConfig != null ? towerConfig.projectilePrefab : null;

        private void Start()
        {
            if (towerBase == null)
                towerBase = GetComponent<TowerBase>();

            if (towerBase == null)
            {
                Debug.LogError($"[TowerController:{name}] towerBase is null! Make sure TowerBase component is on the prefab.");
                enabled = false;
                return;
            }

            towerConfig = towerBase.Config;

            if (towerConfig == null)
            {
                // TowerBase.Initialize() 还没调用，Update() 中会延迟初始化
                return;
            }

            if (towerConfig.attackStrategy == null)
            {
                Debug.LogError($"[TowerController:{name}] towerConfig.attackStrategy is null for '{towerConfig.towerName}'! Run Tools → Assign Strategies to TowerConfigs.");
                enabled = false;
                return;
            }

            if (towerConfig.attackStrategy.RequiresProjectile && towerConfig.projectilePrefab == null)
            {
                Debug.LogError($"[TowerController:{name}] towerConfig.projectilePrefab is null for '{towerConfig.towerName}' (strategy needs one)! Run LinkTowerConfigs in the wizard.");
                enabled = false;
                return;
            }

            Debug.Log($"[TowerController:{name}] Initialized OK. strategy={towerConfig.attackStrategy.strategyName}, targetMode={towerConfig.targetingMode}" + (towerConfig.projectilePrefab != null ? $", proj={towerConfig.projectilePrefab.name}" : ", no projectile"));

            // 非投射物策略（增益塔）通过独立定时器周期性执行，不受 Update 目标搜索影响
            if (!towerConfig.attackStrategy.RequiresProjectile)
            {
                InvokeRepeating(nameof(BuffTick), 0.5f, 1f);
            }
        }

        private void BuffTick()
        {
            if (towerConfig == null || towerBase == null) return;
            currentStats = towerBase.GetCurrentStats();
            if (currentStats == null) return;

            towerConfig.attackStrategy.Execute(this, null, GetEffectiveStats(currentStats));
        }

        /// <summary>由 TowerBase.Initialize() 调用，确保 config 不会因脚本执行顺序而丢失</summary>
        public void OnConfigReady(TowerConfig config)
        {
            if (towerConfig != null) return; // 已初始化
            towerConfig = config;
            // 同时保证 towerBase 引用（Start() 可能还没执行）
            if (towerBase == null)
                towerBase = GetComponent<TowerBase>();
        }

        private void Update()
        {
            if (towerBase == null)
            {
                towerBase = GetComponent<TowerBase>();
                if (towerBase == null) return;
            }

            // 延迟初始化：TowerBase.Initialize() 可能在 Start() 之后调用
            if (towerConfig == null || currentStats == null)
            {
                towerConfig = towerBase.Config;
                if (towerConfig == null)
                {
                    // 如果从 towerBase 读取失败，直接通过组件获取
                    var fallback = GetComponent<TowerBase>();
                    if (fallback != null) towerConfig = fallback.Config;
                    if (towerConfig == null) return;
                }
                Debug.Log($"[TowerController:{name}] Delayed init OK. strategy={towerConfig.attackStrategy?.strategyName}");

                // 非投射物策略（增益塔）：设置独立定时器 + 首次 Execute
                if (towerConfig.attackStrategy != null && !towerConfig.attackStrategy.RequiresProjectile)
                {
                    var s = towerBase.GetCurrentStats();
                    if (s != null) towerConfig.attackStrategy.Execute(this, null, s);
                    // InvokeRepeating 需放在 Start 之后的 Update 延迟初始化中，因为 Start 时 towerConfig 还是 null
                    InvokeRepeating(nameof(BuffTick), 1f, 1f);
                }
            }

            currentStats = towerBase.GetCurrentStats();
            if (currentStats == null) return;

            fireCooldownTimer -= Time.deltaTime;

            // 计算有效对空能力：配置原生对空 + 升级解锁对空（CounterAbility.EnableAir）
            bool effectiveCanAttackAir = towerConfig.canAttackAir
                || (ActiveCounters & Tower.CounterAbility.EnableAir) != Tower.CounterAbility.None;

            // 使用配置的瞄准策略寻找目标（带入对空过滤）
            currentTarget = TargetSelector.FindTarget(
                transform.position,
                currentStats.range,
                enemyLayer,
                towerConfig.targetingMode,
                currentTarget,
                effectiveCanAttackAir
            );

            if (currentTarget == null)
            {
                // 不依赖敌人目标的策略（如增益塔）仍需定期执行（使用 Time.time 避免 Thread.Sleep 阻塞干扰计时）
                if (towerConfig.attackStrategy != null && !towerConfig.attackStrategy.RequiresProjectile)
                {
                    if (Time.time >= lastBuffTime)
                    {
                        var effectiveStats = GetEffectiveStats(currentStats);
                        towerConfig.attackStrategy.Execute(this, null, effectiveStats);
                        lastBuffTime = Time.time + 1f;
                    }
                }
                return;
            }

            RotateTowardsTarget();

            // 开火前置检查：炮塔朝向必须在目标 ±45° 以内，避免第一发仓促开火脱靶
            Vector3 toTarget = (currentTarget.position - transform.position).normalized;
            toTarget.y = 0f;
            bool facingTarget = Vector3.Angle(transform.forward, toTarget) < 45f;

            // 强制开火超时：有目标但长时间未开火（如旋转卡住），超过 1s 后绕过朝向检查
            if (!facingTarget)
                forceFireTimer += Time.deltaTime;
            else
                forceFireTimer = 0f;

            if (fireCooldownTimer <= 0f && (facingTarget || forceFireTimer >= 1f))
            {
                // 应用 Buff 倍率（由 SupportBuffAttack 设置）
                var effectiveStats = GetEffectiveStats(currentStats);
                towerConfig.attackStrategy.Execute(this, currentTarget, effectiveStats);
                fireCooldownTimer = 1f / effectiveStats.fireRate;

                // 低多边形风格炮口闪光（用代码粒子替代外部预制体2D纹理特效）
                if (towerBase.FirePoint != null)
                {
                    SpawnMuzzleFlash(towerBase.FirePoint.position, towerConfig.attackType);
                }
            }
        }

        private void RotateTowardsTarget()
        {
            Vector3 direction = (currentTarget.position - transform.position).normalized;
            direction.y = 0;
            if (direction != Vector3.zero)
            {
                Quaternion lookRotation = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.Slerp(
                    transform.rotation, lookRotation, Time.deltaTime * 20f
                );
            }
        }

        /// <summary>返回应用了 Buff 倍率后的有效属性副本（无 Buff 时返回原引用）</summary>
        private TowerConfig.TowerLevelStats GetEffectiveStats(TowerConfig.TowerLevelStats baseStats)
        {
            if (BuffDamageMultiplier <= 1f && BuffFireRateMultiplier <= 1f)
                return baseStats;

            // 创建轻量副本并应用倍率
            var copy = new TowerConfig.TowerLevelStats();
            copy.damage = Mathf.RoundToInt(baseStats.damage * BuffDamageMultiplier);
            copy.fireRate = baseStats.fireRate * BuffFireRateMultiplier;
            copy.range = baseStats.range;
            copy.projectileSpeed = baseStats.projectileSpeed;
            copy.splashDamage = baseStats.splashDamage;
            copy.splashRadius = baseStats.splashRadius;
            copy.slowEffect = baseStats.slowEffect;
            copy.slowAmount = baseStats.slowAmount;
            copy.slowDuration = baseStats.slowDuration;
            copy.pierce = baseStats.pierce;
            copy.maxPierceCount = baseStats.maxPierceCount;
            copy.modelScale = baseStats.modelScale;
            return copy;
        }

        /// <summary>
        /// 根据攻击类型和敌人护甲计算伤害乘数。
        /// 敌人有多层护甲时取最差乘数（惩罚叠加）。
        /// </summary>
        public static float GetArmorMultiplier(AttackType attack, ArmorType armor)
        {
            if (armor == ArmorType.None) return 1f;

            float lowest = 1f;
            var values = System.Enum.GetValues(typeof(ArmorType));
            foreach (ArmorType a in values)
            {
                if (a == ArmorType.None) continue;
                if ((armor & a) == a)
                {
                    float m = (attack, a) switch
                    {
                        (AttackType.Physical, ArmorType.Light) => 1.5f,
                        (AttackType.Physical, ArmorType.Heavy) => 0.5f,
                        (AttackType.Physical, ArmorType.Fortified) => 0.75f,
                        (AttackType.Physical, ArmorType.Shield) => 0.75f,
                        (AttackType.Physical, ArmorType.Air) => 1.0f,

                        (AttackType.Magic, ArmorType.Heavy) => 1.5f,
                        (AttackType.Magic, ArmorType.Shield) => 2.0f,
                        (AttackType.Magic, ArmorType.Light) => 1.0f,
                        (AttackType.Magic, ArmorType.Fortified) => 1.0f,
                        (AttackType.Magic, ArmorType.Air) => 1.0f,

                        (AttackType.Explosive, ArmorType.Light) => 2.0f,
                        (AttackType.Explosive, ArmorType.Heavy) => 0.75f,
                        (AttackType.Explosive, ArmorType.Fortified) => 0.5f,
                        (AttackType.Explosive, ArmorType.Shield) => 1.0f,
                        (AttackType.Explosive, ArmorType.Air) => 1.0f,

                        (AttackType.Frost, ArmorType.Heavy) => 0.5f,
                        (AttackType.Frost, ArmorType.Fortified) => 0.5f,
                        (AttackType.Frost, ArmorType.Shield) => 0.75f,
                        (AttackType.Frost, ArmorType.Light) => 1.0f,
                        (AttackType.Frost, ArmorType.Air) => 1.0f,

                        _ => 1f,
                    };
                    if (m < lowest) lowest = m;
                }
            }
            return lowest;
        }

        private void OnDrawGizmosSelected()
        {
            if (currentStats != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(transform.position, currentStats.range);
            }
        }

        /// <summary>低多边形风格炮口闪光（纯色代码粒子，无2D纹理）</summary>
        private void SpawnMuzzleFlash(Vector3 pos, AttackType type)
        {
            Color color = type switch
            {
                AttackType.Physical => new Color(1f, 0.75f, 0.2f),  // 金色
                AttackType.Explosive => new Color(1f, 0.4f, 0.1f),  // 橙红
                AttackType.Magic => new Color(0.6f, 0.3f, 1f),      // 紫色
                AttackType.Frost => new Color(0.4f, 0.7f, 1f),      // 冰蓝
                _ => new Color(1f, 1f, 1f),
            };

            var go = new GameObject("MuzzleFlash");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startColor = color;
            main.startSize = 0.06f;
            main.startLifetime = 0.1f;
            main.maxParticles = 5;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = true;
            var emit = ps.emission;
            emit.enabled = true;
            emit.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)4) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 20f;
            shape.radius = 0.05f;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
            vel.y = new ParticleSystem.MinMaxCurve(0.5f, 1.5f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
            Destroy(go, 0.2f);
        }
    }
}
