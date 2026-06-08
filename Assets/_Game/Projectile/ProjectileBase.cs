using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Audio;
using TowerDefense.Enemy;
using TowerDefense.Tower;
using TowerDefense.Projectile.Effects;

namespace TowerDefense.Projectile
{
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
        private PierceEffect pierceEffect;  // 特殊处理：穿透需要重新寻的目标

        private ProjectilePool poolReference;
        private string poolKey;

        [Header("VFX")]
        [SerializeField] private GameObject hitEffect;
        [SerializeField] private AudioClip hitSound;

        private void Awake()
        {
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
        /// 初始化方法（推荐使用）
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

            // 目标已死亡但对象仍在场景中（如 Demo 中 10s 后销毁）→ 停止追踪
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
            if (target == null) { ReturnOrDestroy(); return; }

            // 非穿透类投射物命中后立即隐藏（避免爆炸后 TrailRenderer 尾迹残留）
            if (pierceEffect == null)
            {
                var mr = GetComponent<MeshRenderer>();
                if (mr != null) mr.enabled = false;
                var tr = GetComponent<TrailRenderer>();
                if (tr != null)
                {
                    tr.Clear();   // 立即清除尾迹轨迹
                    tr.enabled = false;
                }
            }

            var enemy = target.GetComponent<EnemyBase>();

            // ── 应用 CounterAbility 效果 ──
            if (enemy != null)
            {
                if ((counters & Tower.CounterAbility.RevealStealth) != 0)
                    enemy.SetRevealed(true);
                if ((counters & Tower.CounterAbility.ArmorPierce) != 0)
                    enemy.SetArmorPierce(true);
                if ((counters & Tower.CounterAbility.AntiHeal) != 0)
                    enemy.SetAntiHeal(5f); // 禁疗 5 秒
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

            // 执行所有效果组件
            foreach (var effect in effects)
            {
                if (effect != null)
                    effect.OnHit(ctx);
            }

            // 播放命中特效/音效
            GameObject impactFX = null;
            if (hitEffect != null)
            {
                impactFX = Instantiate(hitEffect, transform.position, Quaternion.identity);
                // 加农炮爆炸特效放大，清晰展示溅射范围
                string projName = gameObject.name.Replace("(Clone)", "").Trim();
                if (projName.Contains("Cannon"))
                    impactFX.transform.localScale = Vector3.one * 1.2f;
            }
            else
            {
                string projName = gameObject.name.Replace("(Clone)", "").Trim();
                impactFX = SpawnHitEffect(projName, transform.position);
            }
            if (impactFX != null)
                Object.Destroy(impactFX, 2f);

            if (hitSound != null)
            {
                var audioMgr = Audio.AudioManager.Instance;
                if (audioMgr != null) audioMgr.PlaySFX(hitSound);
            }

            // 穿透效果：如果有下一目标则继续追踪
            if (pierceEffect != null)
            {
                Transform nextTarget = pierceEffect.GetNextTarget();
                if (nextTarget != null)
                {
                    target = nextTarget;
                    return; // 不返回池，继续飞行
                }
            }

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
            // 绘制第一个效果组件的范围（简化）
            if (effects != null && effects.Count > 0)
            {
                foreach (var e in effects)
                {
                    if (e is SplashEffect)
                    {
                        Gizmos.color = new Color(1, 0.5f, 0, 0.3f);
                        Gizmos.DrawWireSphere(transform.position, 3f);
                        break;
                    }
                }
            }
        }

        /// <summary>根据弹道名称生成对应的击中特效（小巧精致、不遮挡战场）</summary>
        private GameObject SpawnHitEffect(string projName, Vector3 pos)
        {
#if UNITY_EDITOR
            string path = null;
            float scale = 0.5f;
            if (projName.Contains("Arrow"))
            {
                // 小型发光爆散 + 碎片感
                path = "Assets/ErbGameArt/Fantasy effects pack/Prefabs/Glowing orbs.prefab";
                scale = 0.35f;
            }
            else if (projName.Contains("Cannon"))
            {
                // 范围爆炸
                path = "Assets/ErbGameArt/Fantasy effects pack/Prefabs/Fireball.prefab";
                scale = 0.4f;
            }
            else if (projName.Contains("Magic"))
            {
                // 奥术冲击
                path = "Assets/ErbGameArt/Fantasy effects pack/Prefabs/Dard magic shoot.prefab";
                scale = 0.4f;
            }
            else if (projName.Contains("Sniper"))
            {
                // 精准贯穿 — 小爆破 + 碎片飞散
                path = "Assets/ErbGameArt/Fantasy effects pack/Prefabs/Glowing orbs.prefab";
                scale = 0.25f;
            }
            else if (projName.Contains("Ice"))
            {
                // 冰晶碎裂
                path = "Assets/ErbGameArt/Fantasy effects pack/Prefabs/Ice arrow.prefab";
                scale = 0.4f;
            }
            if (path != null)
            {
                var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null)
                {
                    var go = Object.Instantiate(prefab, pos, Quaternion.identity);
                    go.transform.localScale = Vector3.one * scale;
                    var anim = go.GetComponent<Animation>();
                    if (anim != null) anim.wrapMode = WrapMode.Once;
                    return go;
                }
            }

            // 回退：代码生成简易粒子爆散
            return SpawnFallbackHitEffect(pos);
#else
            return SpawnFallbackHitEffect(pos);
#endif
        }

        /// <summary>回退击中特效 — 5 个快速飞散小粒子</summary>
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
            Object.Destroy(go, 0.5f);
            return go;
        }
    }
}
