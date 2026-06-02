using UnityEngine;

namespace TowerDefense.Tower
{
    [System.Serializable]
    public class TowerData
    {
        public string towerType;
        public int level;
        public int totalSpent;
        public Vector3 position;
        public Quaternion rotation;

        public TowerData() { }

        public TowerData(TowerBase tower)
        {
            towerType = tower.TowerType;
            level = tower.CurrentLevel;
            totalSpent = tower.TotalSpent;
            position = tower.transform.position;
            rotation = tower.transform.rotation;
        }
    }
}
