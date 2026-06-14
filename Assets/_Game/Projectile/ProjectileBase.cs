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

        private ProjectilePool poolReference;
        private string poolKey;

        // 防止同一投射物命中两次
        private bool hasHit;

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
            // 直接实例化的投射物不使用对象池（避免池化复用导致的 Update 行为异常）
            poolReference = null;
            poolKey = null;

            // ── 根据炮塔属性设置穿透次数（0 = 不穿透） ──
            int finalPierce = pierceCount > 0 ? maxPierceCount : 0;
            if (pierceEffect != null)
                pierceEffect.Init(finalPierce);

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
            if (hasHit) return;

            if (target == null || !target.gameObject.activeInHierarchy)
            {
                // 目标已销毁 → 如果有穿透则找下一目标，否则销毁
                if (pierceEffect != null && pierceEffect.GetNextTarget() != null)
                {
                    target = pierceEffect.GetNextTarget();
                    return;
                }
                ReturnOrDestroy();
                return;
            }

            // 目标已死亡（但对象仍在场景中等待销毁）→ 停止追踪
            var targetEnemy = target.GetComponent<EnemyBase>();
            if (targetEnemy != null && targetEnemy.IsDead)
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
            if (hasHit) return;
            hasHit = true;

            if (target == null) { ReturnOrDestroy(); return; }

            var enemy = target.GetComponent<EnemyBase>();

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

            // 执行所有效果组件（溅射/减速/穿透等）
            foreach (var effect in effects)
            {
                if (effect != null)
                    effect.OnHit(ctx);
            }

            // 播放命中特效 — 激活预制体自带的 HitEffect 子粒子
            Transform hitEffectChild = transform.Find("HitEffect");
            if (hitEffectChild != null)
            {
                hitEffectChild.gameObject.SetActive(true);
                hitEffectChild.SetParent(null);
                Destroy(hitEffectChild.gameObject, 2f);
            }
            // 低多边形风格命中粒子（平色，无2D纹理）
            SpawnHitParticles(transform.position);

            if (hitSound != null)
            {
                var audioMgr = Audio.AudioManager.Instance;
                if (audioMgr != null) audioMgr.PlaySFX(hitSound);
            }

            // 穿透效果：如果有下一目标则继续飞行（不返回池）
            if (pierceEffect != null)
            {
                Transform nextTarget = pierceEffect.GetNextTarget();
                if (nextTarget != null)
                {
                    target = nextTarget;
                    hasHit = false; // 允许继续命中下一目标
                    return;
                }
            }

            // 非穿透子弹：禁用渲染 + 回池（与穿透弹走相同路径，避免特殊处理导致的不一致）
            if (pierceEffect == null)
            {
                transform.position = new Vector3(0, -9999, 0);
                if (meshRenderer != null) meshRenderer.enabled = false;
                if (trailRenderer != null)
                {
                    trailRenderer.Clear();
                    trailRenderer.enabled = false;
                }
            }

            ReturnOrDestroy();
        }

        private void ReturnOrDestroy()
        {
            // 穿透弹仍使用对象池（需要保持投射物状态）
            if (poolReference != null && !string.IsNullOrEmpty(poolKey))
                poolReference.Return(poolKey, gameObject);
            else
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
