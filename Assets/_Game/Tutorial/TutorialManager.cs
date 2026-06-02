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
        private Coroutine autoAdvanceRoutine;
        private bool isStepDisplayed = false;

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

            if (autoAdvanceRoutine != null)
            {
                StopCoroutine(autoAdvanceRoutine);
                autoAdvanceRoutine = null;
            }

            isStepDisplayed = false;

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

            isStepDisplayed = true;
            EventBus.Publish(new TutorialStepEvent { StepIndex = currentStepIndex });

            if (!step.waitForAction && step.autoContinueDelay > 0)
            {
                if (autoAdvanceRoutine != null)
                    StopCoroutine(autoAdvanceRoutine);
                autoAdvanceRoutine = StartCoroutine(AutoAdvance(step.autoContinueDelay));
            }
        }

        private IEnumerator AutoAdvance(float delay)
        {
            yield return new WaitForSeconds(delay);
            autoAdvanceRoutine = null;
            AdvanceStep();
        }

        public void CompleteTutorial()
        {
            if (autoAdvanceRoutine != null)
            {
                StopCoroutine(autoAdvanceRoutine);
                autoAdvanceRoutine = null;
            }
            tutorialActive = false;
            if (overlay != null)
            {
                overlay.HideAll();
            }
            EventBus.Publish(new TutorialCompletedEvent());
        }

        public void OnActionCompleted(TutorialTriggerType triggerType)
        {
            if (!tutorialActive) return;
            if (currentStepIndex < 0 || currentStepIndex >= steps.Count) return;
            var step = steps[currentStepIndex];
            if (step.waitForAction && step.triggerType == triggerType)
            {
                AdvanceStep();
            }
        }

        // Event handlers
        private void OnEnemyKilled(EnemyKilledEvent e)
        {
            CheckTrigger(TutorialTriggerType.OnFirstEnemyKilled);
            OnActionCompleted(TutorialTriggerType.OnFirstEnemyKilled);
        }

        private void OnWaveStarted(WaveStartedEvent e)
        {
            CheckTrigger(TutorialTriggerType.OnWaveStarted);
            OnActionCompleted(TutorialTriggerType.OnWaveStarted);
        }

        private void OnWaveCompleted(WaveCompletedEvent e)
        {
            CheckTrigger(TutorialTriggerType.OnWaveCompleted);
            OnActionCompleted(TutorialTriggerType.OnWaveCompleted);
        }

        private void OnTowerPlaced(TowerPlacedEvent e)
        {
            CheckTrigger(TutorialTriggerType.OnTowerPlaced);
            OnActionCompleted(TutorialTriggerType.OnTowerPlaced);
        }

        private void OnTowerUpgraded(TowerUpgradedEvent e)
        {
            CheckTrigger(TutorialTriggerType.OnTowerUpgraded);
            OnActionCompleted(TutorialTriggerType.OnTowerUpgraded);
        }

        private void OnGoldChanged(GoldChangedEvent e)
        {
            CheckTrigger(TutorialTriggerType.OnGoldReached);
            OnActionCompleted(TutorialTriggerType.OnGoldReached);
        }

        private void CheckTrigger(TutorialTriggerType type)
        {
            if (!tutorialActive) return;
            if (currentStepIndex >= 0 && currentStepIndex < steps.Count)
            {
                var step = steps[currentStepIndex];
                if (step.triggerType == type && !step.completed && !isStepDisplayed)
                {
                    isStepDisplayed = true;
                    ShowStep(step);
                }
            }
        }

        public void OnBuildMenuOpened()
        {
            CheckTrigger(TutorialTriggerType.OnBuildMenuOpened);
            OnActionCompleted(TutorialTriggerType.OnBuildMenuOpened);
        }

        public void OnTowerSelected()
        {
            CheckTrigger(TutorialTriggerType.OnTowerSelected);
            OnActionCompleted(TutorialTriggerType.OnTowerSelected);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
