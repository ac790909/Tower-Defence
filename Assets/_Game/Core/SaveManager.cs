using System.Collections.Generic;
using System.IO;
using UnityEngine;
using TowerDefense.Tower;

namespace TowerDefense.Core
{
    public static class SaveManager
    {
        private static string SavePath => Path.Combine(Application.persistentDataPath, "save.json");

        [System.Serializable]
        public struct LevelStarEntry
        {
            public int levelIndex;
            public int stars;
        }

        [System.Serializable]
        public class SaveData
        {
            public int totalCrystal;
            public int lastCompletedLevel;
            public List<LevelStarEntry> levelStarEntries = new List<LevelStarEntry>();
            public List<TowerSaveData> towerLayouts = new List<TowerSaveData>();
            public float bgmVolume = 0.8f;
            public float sfxVolume = 0.8f;
            public bool muted = false;
            public int qualityLevel = 2;

            [System.Serializable]
            public class TowerSaveData
            {
                public string towerType;
                public int level;
                public int totalSpent;
                public float posX, posY, posZ;
                public float rotX, rotY, rotZ, rotW;
            }

            public static TowerSaveData FromTower(TowerBase tower)
            {
                return new TowerSaveData
                {
                    towerType = tower.TowerType,
                    level = tower.CurrentLevel,
                    totalSpent = tower.TotalSpent,
                    posX = tower.transform.position.x,
                    posY = tower.transform.position.y,
                    posZ = tower.transform.position.z,
                    rotX = tower.transform.rotation.x,
                    rotY = tower.transform.rotation.y,
                    rotZ = tower.transform.rotation.z,
                    rotW = tower.transform.rotation.w
                };
            }

            // Helper: get stars for a level, 0 if not found
            public int GetStars(int levelIndex)
            {
                foreach (var entry in levelStarEntries)
                {
                    if (entry.levelIndex == levelIndex)
                        return entry.stars;
                }
                return 0;
            }

            // Helper: set stars for a level (only if higher than current)
            public void SetStars(int levelIndex, int stars)
            {
                for (int i = 0; i < levelStarEntries.Count; i++)
                {
                    if (levelStarEntries[i].levelIndex == levelIndex)
                    {
                        if (stars > levelStarEntries[i].stars)
                            levelStarEntries[i] = new LevelStarEntry { levelIndex = levelIndex, stars = stars };
                        return;
                    }
                }
                levelStarEntries.Add(new LevelStarEntry { levelIndex = levelIndex, stars = stars });
            }
        }

        public static void Save(SaveData data)
        {
            try
            {
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(SavePath, json);
                Debug.Log($"Game saved to {SavePath}");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to save: {e.Message}");
            }
        }

        public static SaveData Load()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    string json = File.ReadAllText(SavePath);
                    SaveData data = JsonUtility.FromJson<SaveData>(json);
                    Debug.Log($"Game loaded from {SavePath}");
                    return data ?? new SaveData();
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Failed to load: {e.Message}");
            }

            return new SaveData();
        }

        public static void DeleteSave()
        {
            if (File.Exists(SavePath))
            {
                File.Delete(SavePath);
                Debug.Log("Save deleted");
            }
        }

        public static bool SaveExists()
        {
            return File.Exists(SavePath);
        }
    }
}
