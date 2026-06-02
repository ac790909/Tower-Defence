using UnityEngine;
using TowerDefense.Core;

namespace TowerDefense.Level
{
    [CreateAssetMenu(fileName = "LevelConfig", menuName = "Tower Defense/Level Config")]
    public class LevelConfig : ScriptableObject
    {
        [Header("Basic Info")]
        public string levelName = "New Level";
        public int levelIndex = 1;
        public string sceneName;
        public string description;
        public Sprite previewImage;

        [Header("Game Settings")]
        public int startGold = 200;
        public int baseLives = 20;

        [Header("Level Unlock")]
        public int requiredStarsToUnlock;
        public int previousLevelIndex;

        [Header("Towers Available")]
        public string[] availableTowerTypes = { "Arrow", "Cannon", "Magic", "Sniper" };

        [Header("Wave Configurations")]
        public WaveConfig[] waves;

        [Header("Tutorial")]
        public bool hasTutorial;
        public TutorialStepData[] tutorialSteps;

        [Header("Star Ratings")]
        public int starsOneLivesRemaining = 1;
        public int starsTwoLivesRemaining = 10;
        public int starsThreeLivesRemaining = 15;
    }

    [System.Serializable]
    public class TutorialStepData
    {
        public string instructionText;
        public TutorialTriggerType triggerType;
        public string highlightTargetTag;
        public Vector3 arrowDirection = Vector3.down;
        public bool waitForAction = true;
        public float autoContinueDelay = -1f;
        public float displayTime = 3f;
    }

    public enum TutorialTriggerType
    {
        OnStart,
        OnFirstEnemySpawned,
        OnFirstEnemyKilled,
        OnGoldReached,
        OnWaveStarted,
        OnWaveCompleted,
        OnTowerPlaced,
        OnTowerUpgraded,
        OnBuildMenuOpened,
        OnTowerSelected,
        OnCustom
    }
}
