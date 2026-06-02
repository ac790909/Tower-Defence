using UnityEngine;

namespace TowerDefense.Tower
{
    [CreateAssetMenu(fileName = "TowerConfig", menuName = "Tower Defense/Tower Config")]
    public class TowerConfig : ScriptableObject
    {
        [Header("Basic Info")]
        public string towerName = "Tower";
        public string towerType = "Arrow";
        public string description;
        public GameObject modelPrefab;

        [Header("Level Stats")]
        public TowerLevelStats[] levelStats;

        [Header("Attack")]
        public GameObject projectilePrefab;
        public AudioClip attackSound;
        public AudioClip upgradeSound;

        [System.Serializable]
        public class TowerLevelStats
        {
            public int damage = 20;
            public float fireRate = 1f;
            public float range = 8f;
            public float projectileSpeed = 20f;
            public bool splashDamage = false;
            public float splashRadius = 3f;
            public bool slowEffect = false;
            public float slowAmount = 0.5f;
            public float slowDuration = 2f;
            public bool pierce = false;
            public int maxPierceCount = 0;
            public Material levelMaterial;
            public float modelScale = 1f;
        }

        public TowerLevelStats GetStats(int level)
        {
            if (levelStats == null || levelStats.Length == 0)
            {
                Debug.LogError($"TowerConfig '{towerName}': levelStats is null or empty!");
                return null;
            }
            int index = Mathf.Clamp(level - 1, 0, levelStats.Length - 1);
            return levelStats[index];
        }

        public int MaxLevel => levelStats != null ? levelStats.Length : 0;
    }
}
