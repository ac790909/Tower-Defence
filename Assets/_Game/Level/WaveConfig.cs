using UnityEngine;

namespace TowerDefense.Level
{
    [CreateAssetMenu(fileName = "WaveConfig", menuName = "Tower Defense/Wave Config")]
    public class WaveConfig : ScriptableObject
    {
        [Header("Wave Info")]
        public string waveName = "Wave 1";
        public int waveBonus = 50;

        [Header("Enemy Groups (spawned sequentially)")]
        public EnemyGroup[] enemyGroups;
    }

    [System.Serializable]
    public class EnemyGroup
    {
        public GameObject enemyPrefab;
        public int count = 3;
        public float spawnInterval = 0.8f;
        public float delayBeforeGroup = 1f;
        public EnemyType enemyType = EnemyType.Basic;
    }

    public enum EnemyType
    {
        Basic,
        Fast,
        Heavy,
        Flying,
        Boss
    }
}
