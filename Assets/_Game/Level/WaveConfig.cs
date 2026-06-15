using UnityEngine;
using TowerDefense.Enemy;

namespace TowerDefense.Level
{
    [CreateAssetMenu(fileName = "WaveConfig", menuName = "Tower Defense/Config/Wave Config")]
    public class WaveConfig : ScriptableObject
    {
        [Header("波次信息")]
        public string waveName = "Wave 1";
        public int waveBonus = 50;

        [Header("敌人生成组")]
        public EnemyGroup[] enemyGroups;

        [Header("波次内事件")]
        public WaveEvent[] events;
    }

    [System.Serializable]
    public class EnemyGroup
    {
        public EnemyConfig enemyConfig;          // 敌人配置（数据驱动，不再需要 enemyPrefab + enemyType）
        public int count = 3;
        public float spawnInterval = 0.8f;
        public float delayBeforeGroup = 1f;
        public int spawnPointIndex = 0;          // which entrance to spawn from
    }
}
