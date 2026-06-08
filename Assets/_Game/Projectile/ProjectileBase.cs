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
            float splashRadius = 0f, float slowAmount = 0f, float slowDuration = 0f)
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

            // ── 重置视觉状态（对象池复用后恢复） ──
            if (meshRenderer != null) meshRenderer.enabled = true;
            if (trailRenderer != null) { trailRenderer.Clear(); trailRenderer.enabled = true; }

            poolReference = ProjectilePool.Instance;
            if (poolReference != null)
                poolKey = gameObject.name;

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

            // 播放命中特效
            if (hitEffect != null)
            {
                var fx = Instantiate(hitEffect, transform.position, Quaternion.identity);
                string projName = gameObject.name.Replace("(Clone)", "").Trim();
                if (projName.Contains("Cannon"))
                    fx.transform.localScale = Vector3.one * 1.2f;
                Destroy(fx, 2f);
            }
            else
            {
                string projName = gameObject.name.Replace("(Clone)", "").Trim();
                var fx = SpawnHitEffect(projName, transform.position);
                if (fx != null) Destroy(fx, 2f);
            }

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
        private GameObject SpawnHitEffect(string projName, Vector3 pos)
        {
#if UNITY_EDITOR
            string path = null;
            float scale = 0.5f;
            if (projName.Contains("Arrow"))
            {
                path = "Assets/ErbGameArt/Fantasy effects pack/Prefabs/Glowing orbs.prefab";
                scale = 0.35f;
            }
            else if (projName.Contains("Cannon"))
            {
                path = "Assets/ErbGameArt/Fantasy effects pack/Prefabs/Fireball.prefab";
                scale = 0.4f;
            }
            else if (projName.Contains("Magic"))
            {
                path = "Assets/ErbGameArt/Fantasy effects pack/Prefabs/Dard magic shoot.prefab";
                scale = 0.4f;
            }
            else if (projName.Contains("Sniper"))
            {
                path = "Assets/ErbGameArt/Fantasy effects pack/Prefabs/Glowing orbs.prefab";
                scale = 0.25f;
            }
            else if (projName.Contains("Ice"))
            {
                path = "Assets/ErbGameArt/Fantasy effects pack/Prefabs/Ice arrow.prefab";
                scale = 0.4f;
            }
            if (path != null)
            {
                var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null)
                {
                    var go = Instantiate(prefab, pos, Quaternion.identity);
                    go.transform.localScale = Vector3.one * scale;
                    var anim = go.GetComponent<Animation>();
                    if (anim != null) anim.wrapMode = WrapMode.Once;
                    return go;
                }
            }
#endif
            return SpawnFallbackHitEffect(pos);
        }

        private GameObject SpawnFallbackHitEffect(Vector3 pos)
        {
            var go = new GameObject("HitSpark");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startColor = new Color(1f, 0.95f, 0.7f, 0.9f);
            main.startSize = 0.08f;
            main.startLifetime = 0.25f;
            main.maxParticles = 6;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emit = ps.emission;
            emit.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 5) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.1f;
            Destroy(go, 0.5f);
            return go;
        }
    }
}
