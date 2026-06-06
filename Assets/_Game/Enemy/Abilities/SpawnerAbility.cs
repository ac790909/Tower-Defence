using UnityEngine;

namespace TowerDefense.Enemy.Abilities
{
    /// <summary>
    /// 死亡分裂能力 — 死亡时生成多个小型子敌人。
    /// 子敌人类型由 splitterEnemyConfig 指定，数量由 spawnCount 决定。
    /// </summary>
    public class SpawnerAbility : MonoBehaviour, IEnemyAbility
    {
        [SerializeField] private EnemyConfig splitterEnemyConfig;
        [SerializeField] private int spawnCount = 3;
        [SerializeField] private float scatterRadius = 1.5f;

        public int Priority => 40;

        private EnemyBase owner;

        public void OnSpawn(EnemyBase owner)
        {
            this.owner = owner;
        }

        public void OnUpdate(EnemyBase owner) { }
        public void OnTakeDamage(EnemyBase owner, ref int damage) { }

        public void OnDeath(EnemyBase owner)
        {
            if (splitterEnemyConfig == null || splitterEnemyConfig.modelPrefab == null) return;

            for (int i = 0; i < spawnCount; i++)
            {
                // 在死亡点周围随机偏移
                Vector3 offset = Random.insideUnitSphere * scatterRadius;
                offset.y = 0f;

                GameObject childObj = EnemyPool.Instance != null
                    ? EnemyPool.Instance.Get(splitterEnemyConfig.enemyName)
                    : Object.Instantiate(splitterEnemyConfig.modelPrefab);

                if (childObj == null) continue;

                childObj.transform.position = owner.transform.position + offset;
                childObj.tag = "Enemy";

                var childEnemy = childObj.GetComponent<EnemyBase>();
                if (childEnemy != null)
                {
                    // 子敌人走父敌人剩余路径的后面部分
                    // 简化：让子敌人自己通过 PathManager 获取路径
                    childEnemy.Initialize(owner.PathPoints, splitterEnemyConfig);
                    childEnemy.SetPoolReference(EnemyPool.Instance, splitterEnemyConfig.enemyName);
                }
            }
        }
    }
}
