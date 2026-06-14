using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Audio;
using TowerDefense.Enemy;
using TowerDefense.Tower;
using TowerDefense.Projectile.Effects;

namespace TowerDefense.Projectile
{
    /// <summary>
    /// 投射物基类 — 飞行追踪 + 命中效果。
    ///
    /// 架构设计：
    /// - 对象池复用：Initialize() 重置所有视觉状态，OnDisable() 清理尾迹
    /// - 护甲克制：通过 TowerController.GetArmorMultiplier 计算
    /// - 效果组件：IProjectileEffect 自动收集，升级属性通过 HitContext 传入
    /// </summary>
    public class ProjectileBase : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private float lifetime = 5f;

        private Transform target;
        private int damage;
        private float speed;
        private AttackType attackType;
        private Tower.CounterAbility counters;

        // 效果参数 — 由攻击策略从 TowerLevelStats 传入（覆盖预制体默认值）
        private float splashRadius;
        private float slowAmount;
        private float slowDuration;

        // 效果组件缓存（自动收集）
        private List<IProjectileEffect> effects;
        private PierceEffect pierceEffect;

        // 非穿透模式：单目标追踪
        private bool hasHit;

        // 穿透模式：直线飞行 + OverlapSphere 检测
        private Vector3 flyDirection;
        private bool isPiercing;
        private System.Collections.Generic.HashSet<int> hitEnemyIds;

        // 命中检测半径
        private const float HIT_RADIUS = 0.6f;
        private const float OVERLAP_CHECK_INTERVAL = 0.1f;
        private float overlapTimer;

        [Header("VFX")]
        [SerializeField] private GameObject hitEffect;
        [SerializeField] private AudioClip hitSound;

        // 缓存的渲染器引用（初始化时获取）
        private MeshRenderer meshRenderer;
        private TrailRenderer trailRenderer;

        private void Awake()
        {
            // 缓存渲染器引用
            meshRenderer = GetComponent<MeshRenderer>();
            trailRenderer = GetComponent<TrailRenderer>();

            // 自动收集当前预制体上的所有效果组件
            effects = new List<IProjectileEffect>();
            var comps = GetComponents<IProjectileEffect>();
            foreach (var c in comps)
            {
                effects.Add(c);
                if (c is PierceEffect pe)
                    pierceEffect = pe;
            }
        }

        /// <summary>
        /// 由攻击策略调用，初始化投射物并重置所有状态
        /// </summary>
        public void Initialize(Transform target, int damage, float speed, AttackType attackType = AttackType.Physical, Tower.CounterAbility counters = Tower.CounterAbility.None,
            float splashRadius = 0f, float slowAmount = 0f, float slowDuration = 0f,
            int pierceCount = 0, int maxPierceCount = 0)
        {
            this.target = target;
            this.damage = damage;
            this.speed = speed;
            this.attackType = attackType;
            this.counters = counters;
            this.splashRadius = splashRadius;
            this.slowAmount = slowAmount;
            this.slowDuration = slowDuration;
            hasHit = false;
            isPiercing = false;
            hitEnemyIds = null;
            flyDirection = Vector3.zero;
            overlapTimer = 0f;

            // ── 根据炮塔属性设置穿透次数（0 = 不穿透） ──
            int finalPierce = pierceCount > 0 ? maxPierceCount : 0;
            if (pierceEffect != null)
            {
                pierceEffect.Init(finalPierce);
                if (finalPierce > 0)
                {
                    isPiercing = true;
                    hitEnemyIds = new System.Collections.Generic.HashSet<int>();
                    // 穿透弹：立即计算飞行方向（朝初始目标直线飞行）
                    if (target != null)
                        flyDirection = (target.position - transform.position).normalized;
                    else
                        flyDirection = transform.forward;
                }
            }

            // ── 重置视觉状态 ──
            if (meshRenderer != null) meshRenderer.enabled = true;
            if (trailRenderer != null) { trailRenderer.Clear(); trailRenderer.enabled = true; }

            StopAllCoroutines();
            StartCoroutine(AutoDestroy());
        }

        private IEnumerator AutoDestroy()
        {
            yield return new WaitForSeconds(lifetime);
            if (!hasHit) ReturnOrDestroy();
        }

        private void OnDisable()
        {
            // 对象池回收时清理尾迹 — 确保下次复用时不带旧轨迹
            if (trailRenderer != null)
                trailRenderer.Clear();
        }

        private void Update()
        {
            if (isPiercing)
                UpdatePiercing();
            else
                UpdateTracking();
        }

        /// <summary>非穿透模式：追踪目标，命中后停止</summary>
        private void UpdateTracking()
        {
            if (hasHit) return;

            if (target == null || !target.gameObject.activeInHierarchy || target.GetComponent<EnemyBase>()?.IsDead == true)
            {
                ReturnOrDestroy();
                return;
            }

            Vector3 direction = (target.position - transform.position).normalized;
            transform.position += direction * speed * Time.deltaTime;
            if (direction != Vector3.zero)
                transform.rotation = Quaternion.LookRotation(direction);

            if (Vector3.Distance(transform.position, target.position) < 0.5f)
                HitTarget();
        }

        /// <summary>穿透模式：直线飞行，OverlapSphere 检测路径上的敌人</summary>
        private void UpdatePiercing()
        {
            if (pierceEffect == null || pierceEffect.IsExhausted)
            {
                ReturnOrDestroy();
                return;
            }

            // 直线飞行
            transform.position += flyDirection * speed * Time.deltaTime;
            transform.rotation = Quaternion.LookRotation(flyDirection);

            // 间隔检测（避免同一帧多次命中同一目标）
            overlapTimer += Time.deltaTime;
            if (overlapTimer < OVERLAP_CHECK_INTERVAL) return;
            overlapTimer = 0f;

            Collider[] hits = Physics.OverlapSphere(transform.position, HIT_RADIUS);
            foreach (var col in hits)
            {
                if (col == null) continue;
                if (!col.CompareTag("Enemy")) continue;

                int id = col.gameObject.GetInstanceID();
                if (hitEnemyIds.Contains(id)) continue;

                var enemy = col.GetComponent<EnemyBase>();
                if (enemy == null || enemy.IsDead) continue;

                // 命中这个敌人
                hitEnemyIds.Add(id);
                target = enemy.transform; // 给 HitTarget 作为 context
                HitTargetPierce();
                return; // 每帧最多命中一个
            }
        }

        /// <summary>穿透命中 — 不销毁，只应用伤害+效果，继续飞行</summary>
        private void HitTargetPierce()
        {
            if (target == null) return;

            var enemy = target.GetComponent<EnemyBase>();
            ApplyHitEffects(enemy);
            bool canContinue = pierceEffect != null && !pierceEffect.IsExhausted;
            if (!canContinue)
                ReturnOrDestroy();
        }

        /// <summary>非穿透模式命中 — 停止追踪并销毁</summary>
        private void HitTarget()
        {
            if (hasHit) return;
            hasHit = true;

            if (target == null) { ReturnOrDestroy(); return; }

            var enemy = target.GetComponent<EnemyBase>();
            ApplyHitEffects(enemy);

            // 禁用渲染后销毁
            transform.position = new Vector3(0, -9999, 0);
            if (meshRenderer != null) meshRenderer.enabled = false;
            if (trailRenderer != null) { trailRenderer.Clear(); trailRenderer.enabled = false; }
            ReturnOrDestroy();
        }

        /// <summary>通用命中逻辑：CounterAbility + 伤害计算 + 效果组件 + 视觉</summary>
        private void ApplyHitEffects(EnemyBase enemy)
        {
            // ── 应用 CounterAbility 效果 ──
            if (enemy != null)
            {
                if ((counters & Tower.CounterAbility.RevealStealth) != 0)
                    enemy.SetRevealed(true);
                if ((counters & Tower.CounterAbility.ArmorPierce) != 0)
                    enemy.SetArmorPierce(true);
                if ((counters & Tower.CounterAbility.AntiHeal) != 0)
                    enemy.SetAntiHeal(5f);
            }

            // ── 护甲克制乘数 ──
            int finalDamage = damage;
            if (enemy?.Config != null)
            {
                float mul = TowerController.GetArmorMultiplier(attackType, enemy.Config.armorTypes);
                finalDamage = Mathf.RoundToInt(damage * mul);
            }

            var ctx = new HitContext
            {
                target = target != null ? target.gameObject : null,
                damage = finalDamage,
                projectileOwner = gameObject,
                hitPoint = transform.position,
                enemyLayer = -1,
                splashRadius = this.splashRadius,
                slowAmount = this.slowAmount,
                slowDuration = this.slowDuration,
            };

            // 执行所有效果组件（DamageEffect / SlowEffect / SplashEffect / PierceEffect）
            foreach (var effect in effects)
            {
                if (effect != null)
                    effect.OnHit(ctx);
            }

            // 穿透计数（在效果组件 OnHit 之后）
            if (isPiercing && pierceEffect != null)
                pierceEffect.RegisterHit();

            // 播放命中特效
            Transform hitEffectChild = transform.Find("HitEffect");
            if (hitEffectChild != null)
            {
                hitEffectChild.gameObject.SetActive(true);
                hitEffectChild.SetParent(null);
                Destroy(hitEffectChild.gameObject, 2f);
            }
            SpawnHitParticles(transform.position);

            if (hitSound != null)
            {
                var audioMgr = Audio.AudioManager.Instance;
                if (audioMgr != null) audioMgr.PlaySFX(hitSound);
            }
        }

        private void ReturnOrDestroy()
        {
            Destroy(gameObject);
        }

        /// <summary>根据弹道名称生成对应的击中特效</summary>
        /// <summary>生成低多边形风格命中粒子（轻量，与Kenney风格一致）</summary>
        private void SpawnHitParticles(Vector3 pos)
        {
            string projName = gameObject.name.Replace("(Clone)", "").Trim();

            Color color;
            int count;

            // 少量粒子即可，避免视觉噪音
            if (projName.Contains("Arrow"))
                { color = new Color(1f, 0.75f, 0.2f); count = 3; }
            else if (projName.Contains("Cannon"))
                { color = new Color(1f, 0.4f, 0.1f); count = 4; }
            else if (projName.Contains("Ice"))
                { color = new Color(0.4f, 0.7f, 1f); count = 3; }
            else if (projName.Contains("Magic"))
                { color = new Color(0.6f, 0.3f, 1f); count = 4; }
            else if (projName.Contains("Sniper"))
                { color = new Color(0.5f, 0.8f, 1f); count = 2; }
            else
                { color = new Color(0.7f, 0.7f, 0.7f); count = 3; }

            var go = new GameObject("HitParticles");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startColor = color;
            main.startSize = 0.08f;
            main.startLifetime = 0.2f;
            main.maxParticles = count + 2;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = true;
            var emit = ps.emission;
            emit.enabled = true;
            emit.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)count) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.1f;
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-1f, 1f);
            vel.y = new ParticleSystem.MinMaxCurve(0f, 2f);
            vel.z = new ParticleSystem.MinMaxCurve(-1f, 1f);
            Destroy(go, 0.3f);
        }
    }
}
