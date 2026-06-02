using UnityEngine;
using TowerDefense.Level;

namespace TowerDefense.Tutorial
{
    [System.Serializable]
    public class TutorialStep
    {
        public string instructionText;
        public TutorialTriggerType triggerType;
        public string highlightTargetTag;
        public Vector3 arrowDirection = Vector3.down;
        public bool waitForAction = true;
        public float autoContinueDelay = -1f;
        public float displayTime = 3f;
        public bool completed = false;
    }
}
