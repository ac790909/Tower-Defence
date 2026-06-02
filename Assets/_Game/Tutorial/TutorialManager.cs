using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Level;

namespace TowerDefense.Tutorial
{
    public class TutorialManager : MonoBehaviour
    {
        public static TutorialManager Instance { get; private set; }

        [Header("Settings")]
        [SerializeField] private GameObject tutorialOverlayPrefab;
        [SerializeField] private Canvas uiCanvas;

        [Header("State")]
        [SerializeField] private bool tutorialActive = false;

        private List<TutorialStep> steps = new List<TutorialStep>();
        private int currentStepIndex = -1;
        private GameObject overlayInstance;
        private TutorialOverlay overlay;

        public bool IsActive => tutorialActive;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<EnemyKilledEvent>(OnEnemyKilled);
            EventBus.Subscribe<WaveStartedEvent>(OnWaveStarted);
            EventBus.Subscribe<WaveCompletedEvent>(OnWaveCompleted);
            EventBus.Subscribe<TowerPlacedEvent>(OnTowerPlaced);
            EventBus.Subscribe<TowerUpgradedEvent>(OnTowerUpgraded);
            EventBus.Subscribe<GoldChangedEvent>(OnGoldChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EnemyKilledEvent>(OnEnemyKilled);
            EventBus.Unsubscribe<WaveStartedEvent>(OnWaveStarted);
            EventBus.Unsubscribe<WaveCompletedEvent>(OnWaveCompleted);
            EventBus.Unsubscribe<TowerPlacedEvent>(OnTowerPlaced);
            EventBus.Unsubscribe<TowerUpgradedEvent>(OnTowerUpgraded);
            EventBus.Unsubscribe<GoldChangedEvent>(OnGoldChanged);
        }

        public void StartTutorial(TutorialStepData[] stepData)
        {
            steps.Clear();
            foreach (var data in stepData)
            {
                steps.Add(new TutorialStep
                {
                    instructionText = data.instructionText,
                    triggerType = data.triggerType,
                    highlightTargetTag = data.highlightTargetTag,
                    arrowDirection = data.arrowDirection,
                    waitForAction = data.waitForAction,
                    autoContinueDelay = data.autoContinueDelay,
                    displayTime = data.displayTime
                });
            }

            tutorialActive = steps.Count > 0;

            if (tutorialOverlayPrefab != null && uiCanvas != null && overlayInstance == null)
            {
                overlayInstance = Instantiate(tutorialOverlayPrefab, uiCanvas.transform);
                overlay = overlayInstance.GetComponent<TutorialOverlay>();
            }

            currentStepIndex = -1;
            AdvanceStep();
        }

        public void AdvanceStep()
        {
            if (!tutorialActive) return;

            if (currentStepIndex >= 0 && currentStepIndex < steps.Count)
                steps[currentStepIndex].completed = true;

            currentStepIndex++;

            if (currentStepIndex >= steps.Count)
            {
                CompleteTutorial();
                return;
            }

            var step = steps[currentStepIndex];

            if (step.triggerType == TutorialTriggerType.OnStart)
            {
                ShowStep(step);
            }
            else
            {
                // Step will be triggered by event
            }
        }

        private void ShowStep(TutorialStep step)
        {
            if (overlay != null)
            {
                overlay.ShowInstruction(step.instructionText, step.arrowDirection, step.highlightTargetTag);
            }

            EventBus.Publish(new TutorialStepEvent { StepIndex = currentStepIndex });

            if (!step.waitForAction && step.autoContinueDelay > 0)
            {
                StartCoroutine(AutoAdvance(step.autoContinueDelay));
            }
        }

        private IEnumerator AutoAdvance(float delay)
        {
            yield return new WaitForSeconds(delay);
            AdvanceStep();
        }

        public void CompleteTutorial()
        {
            tutorialActive = false;
            if (overlay != null)
            {
                overlay.HideAll();
            }
            EventBus.Publish(new TutorialCompletedEvent());
        }

        public void OnActionCompleted()
        {
            if (!tutorialActive) return;
            var step = steps[currentStepIndex];
            if (step.waitForAction)
            {
                AdvanceStep();
            }
        }

        // Event handlers
        private void OnEnemyKilled(EnemyKilledEvent e)
        {
            CheckTrigger(TutorialTriggerType.OnFirstEnemyKilled);
        }

        private void OnWaveStarted(WaveStartedEvent e)
        {
            CheckTrigger(TutorialTriggerType.OnWaveStarted);
        }

        private void OnWaveCompleted(WaveCompletedEvent e)
        {
            CheckTrigger(TutorialTriggerType.OnWaveCompleted);
        }

        private void OnTowerPlaced(TowerPlacedEvent e)
        {
            CheckTrigger(TutorialTriggerType.OnTowerPlaced);
            OnActionCompleted();
        }

        private void OnTowerUpgraded(TowerUpgradedEvent e)
        {
            CheckTrigger(TutorialTriggerType.OnTowerUpgraded);
            OnActionCompleted();
        }

        private void OnGoldChanged(GoldChangedEvent e)
        {
            CheckTrigger(TutorialTriggerType.OnGoldReached);
        }

        private void CheckTrigger(TutorialTriggerType type)
        {
            if (!tutorialActive) return;
            if (currentStepIndex >= 0 && currentStepIndex < steps.Count)
            {
                var step = steps[currentStepIndex];
                if (step.triggerType == type && !step.completed)
                {
                    ShowStep(step);
                }
            }
        }

        public void OnBuildMenuOpened()
        {
            CheckTrigger(TutorialTriggerType.OnBuildMenuOpened);
            OnActionCompleted();
        }

        public void OnTowerSelected()
        {
            CheckTrigger(TutorialTriggerType.OnTowerSelected);
            OnActionCompleted();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
