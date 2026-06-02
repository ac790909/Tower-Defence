using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using TowerDefense.Core;
using TowerDefense.Tutorial;
using TowerDefense.Level;

namespace TowerDefense.Test
{
    /// <summary>
    /// Tutorial 子系统测试工具。
    /// 创建独立的 TutorialManager 和 Canvas 进行隔离测试，
    /// 验证教程步骤的初始化、触发、自动前进和完成逻辑。
    ///
    /// 按 F10 运行全部四项测试，结果输出到 Console 和屏幕。
    /// </summary>
    public class TestTutorial : MonoBehaviour
    {
        public KeyCode testKey = KeyCode.F10;

        private TutorialManager tutorialManager;
        private Canvas testCanvas;
        private GameObject testOverlayPrefab;
        private bool tutorialCompletedEventFired;
        private List<string> testLogs = new List<string>();
        private int passedCount;
        private int failedCount;

        private void Update()
        {
            if (Input.GetKeyDown(testKey))
            {
                StartCoroutine(RunAllTutorialTests());
            }
        }

        private void OnGUI()
        {
            int y = 10;
            foreach (var log in testLogs)
            {
                GUI.Label(new Rect(10, y, Screen.width - 20, 20), log);
                y += 20;
            }
        }

        // ───────── 测试入口 ─────────

        private IEnumerator RunAllTutorialTests()
        {
            testLogs.Clear();
            passedCount = 0;
            failedCount = 0;
            Log("========== Tutorial Subsystem Test ==========");

            yield return StartCoroutine(Test_InitializeStepList());
            yield return StartCoroutine(Test_OnStartAutoDisplay());
            yield return StartCoroutine(Test_OnTowerPlacedTrigger());
            yield return StartCoroutine(Test_AutoAdvanceAndComplete());

            Log($"========== Result: {passedCount} passed, {failedCount} failed ==========");
        }

        // ───────── 测试 1：步骤列表初始化 ─────────

        /// <summary>
        /// 验证 TutorialManager.StartTutorial 正确初始化步骤列表、
        /// 标记教程为活跃、并将当前步骤索引设为 0。
        /// </summary>
        private IEnumerator Test_InitializeStepList()
        {
            Log("--- Test 1: Initialize step list ---");
            SetupTestEnvironment();

            var stepData = new TutorialStepData[]
            {
                new TutorialStepData
                {
                    instructionText = "Welcome to the game",
                    triggerType = TutorialTriggerType.OnStart
                },
                new TutorialStepData
                {
                    instructionText = "Place your first tower",
                    triggerType = TutorialTriggerType.OnTowerPlaced
                }
            };
            tutorialManager.StartTutorial(stepData);

            int stepCount = GetPrivateField<List<TutorialStep>>(tutorialManager, "steps").Count;
            int currentIdx = GetPrivateField<int>(tutorialManager, "currentStepIndex");
            bool active = GetPrivateField<bool>(tutorialManager, "tutorialActive");

            Assert(stepCount == 2, $"Steps initialized: expected 2, got {stepCount}");
            Assert(currentIdx == 0, $"Step index after StartTutorial: expected 0, got {currentIdx}");
            Assert(active == true, "Tutorial is active after StartTutorial");

            CleanupTestEnvironment();
            yield break;
        }

        // ───────── 测试 2：OnStart 类型步骤自动显示 ─────────

        /// <summary>
        /// 验证 triggerType = OnStart 的步骤在 AdvanceStep 后自动调用 ShowStep,
        /// 而非 OnStart 步骤（如 OnTowerPlaced）不会自动显示。
        /// </summary>
        private IEnumerator Test_OnStartAutoDisplay()
        {
            Log("--- Test 2: OnStart auto-display ---");
            SetupTestEnvironment();

            var stepData = new TutorialStepData[]
            {
                new TutorialStepData
                {
                    instructionText = "Welcome",
                    triggerType = TutorialTriggerType.OnStart
                },
                new TutorialStepData
                {
                    instructionText = "Place a tower",
                    triggerType = TutorialTriggerType.OnTowerPlaced
                }
            };
            tutorialManager.StartTutorial(stepData);

            // Step 0 is OnStart — should be displayed immediately
            bool displayed = GetPrivateField<bool>(tutorialManager, "isStepDisplayed");
            Assert(displayed == true, "OnStart step auto-displayed immediately after StartTutorial");

            // Move to step 1 (OnTowerPlaced) — should NOT auto-display
            tutorialManager.AdvanceStep();
            displayed = GetPrivateField<bool>(tutorialManager, "isStepDisplayed");
            int idx = GetPrivateField<int>(tutorialManager, "currentStepIndex");
            Assert(displayed == false, "OnTowerPlaced step NOT auto-displayed (waits for external event)");
            Assert(idx == 1, $"Advanced to step index 1, got {idx}");

            CleanupTestEnvironment();
            yield break;
        }

        // ───────── 测试 3：OnTowerPlaced 事件触发步骤 ─────────

        /// <summary>
        /// 验证发布 TowerPlacedEvent 后，等待该事件的步骤被正确触发显示，
        /// 且 completed 标记保持 false（waitForAction 默认 true）。
        /// </summary>
        private IEnumerator Test_OnTowerPlacedTrigger()
        {
            Log("--- Test 3: OnTowerPlaced event trigger ---");
            SetupTestEnvironment();

            var stepData = new TutorialStepData[]
            {
                new TutorialStepData
                {
                    instructionText = "Welcome",
                    triggerType = TutorialTriggerType.OnStart
                },
                new TutorialStepData
                {
                    instructionText = "Place a tower",
                    triggerType = TutorialTriggerType.OnTowerPlaced
                }
            };
            tutorialManager.StartTutorial(stepData);

            // Advance past the OnStart step so step 1 becomes current
            tutorialManager.AdvanceStep();
            bool displayed = GetPrivateField<bool>(tutorialManager, "isStepDisplayed");
            Assert(displayed == false, "Step not displayed before TowerPlacedEvent fires");

            // Publish the event that should trigger step 1
            EventBus.Publish(new TowerPlacedEvent { Tower = null, Cost = 50 });

            displayed = GetPrivateField<bool>(tutorialManager, "isStepDisplayed");
            var steps = GetPrivateField<List<TutorialStep>>(tutorialManager, "steps");
            Assert(displayed == true, "Step displayed after TowerPlacedEvent published");
            Assert(steps[1].completed == false, "Step remains incomplete (waitForAction=true, needs explicit advance)");

            CleanupTestEnvironment();
            yield break;
        }

        // ───────── 测试 4：步骤自动前进和完成 ─────────

        /// <summary>
        /// 验证 waitForAction = false 且 autoContinueDelay > 0 的步骤
        /// 在延时后自动前进，所有步骤完成后触发 TutorialCompletedEvent。
        /// </summary>
        private IEnumerator Test_AutoAdvanceAndComplete()
        {
            Log("--- Test 4: Auto-advance and complete ---");
            SetupTestEnvironment();

            // Subscribe to the completion event to verify it fires
            tutorialCompletedEventFired = false;
            EventBus.Subscribe<TutorialCompletedEvent>(OnTutorialCompleted);

            // Two OnStart steps that auto-advance after a short delay
            var stepData = new TutorialStepData[]
            {
                new TutorialStepData
                {
                    instructionText = "Step 1 of 2",
                    triggerType = TutorialTriggerType.OnStart,
                    waitForAction = false,
                    autoContinueDelay = 0.1f
                },
                new TutorialStepData
                {
                    instructionText = "Step 2 of 2",
                    triggerType = TutorialTriggerType.OnStart,
                    waitForAction = false,
                    autoContinueDelay = 0.1f
                }
            };
            tutorialManager.StartTutorial(stepData);

            // Wait long enough for both auto-advance delays to finish
            yield return new WaitForSeconds(0.5f);

            var steps = GetPrivateField<List<TutorialStep>>(tutorialManager, "steps");
            bool active = GetPrivateField<bool>(tutorialManager, "tutorialActive");
            int idx = GetPrivateField<int>(tutorialManager, "currentStepIndex");

            Assert(steps[0].completed == true, "Step 0 auto-completed after delay");
            Assert(steps[1].completed == true, "Step 1 auto-completed after delay");
            Assert(active == false, "Tutorial marked inactive after all steps consumed");
            Assert(idx >= 2, $"Current index {idx} >= steps.Count(2) — all steps processed");
            Assert(tutorialCompletedEventFired, "TutorialCompletedEvent was published");

            EventBus.Unsubscribe<TutorialCompletedEvent>(OnTutorialCompleted);
            CleanupTestEnvironment();
            yield break;
        }

        private void OnTutorialCompleted(TutorialCompletedEvent e)
        {
            tutorialCompletedEventFired = true;
        }

        // ───────── 测试基础设施 ─────────

        /// <summary>
        /// 创建隔离的测试环境：Canvas、假 Overlay 预制体、TutorialManager。
        /// 移除场景中已有的 TutorialManager 以免单例冲突。
        /// </summary>
        private void SetupTestEnvironment()
        {
            RemoveExistingTutorialManager();

            // Create Canvas for UI hierarchy
            var canvasGo = new GameObject("TestCanvas");
            testCanvas = canvasGo.AddComponent<Canvas>();
            testCanvas.renderMode = RenderMode.ScreenSpaceOverlay;

            // Create a dummy overlay GameObject (no actual prefab required)
            testOverlayPrefab = new GameObject("TestOverlayPrefab");
            testOverlayPrefab.AddComponent<TutorialOverlay>();
            testOverlayPrefab.SetActive(false);

            // Create TutorialManager — Awake() sets the singleton
            var mgrGo = new GameObject("TestTutorialManager");
            tutorialManager = mgrGo.AddComponent<TutorialManager>();

            // Inject private [SerializeField] fields via reflection
            SetPrivateField(tutorialManager, "tutorialOverlayPrefab", testOverlayPrefab);
            SetPrivateField(tutorialManager, "uiCanvas", testCanvas);
        }

        /// <summary>
        /// 销毁测试环境中的所有临时对象。
        /// </summary>
        private void CleanupTestEnvironment()
        {
            if (tutorialManager != null)
                DestroyImmediate(tutorialManager.gameObject);
            if (testCanvas != null)
                DestroyImmediate(testCanvas.gameObject);
            if (testOverlayPrefab != null)
                DestroyImmediate(testOverlayPrefab);

            tutorialManager = null;
            testCanvas = null;
            testOverlayPrefab = null;
        }

        /// <summary>
        /// 移除场景中已有的 TutorialManager 并清除静态单例，
        /// 避免测试用 TutorialManager 被 Awake 自毁。
        /// </summary>
        private void RemoveExistingTutorialManager()
        {
            var existingMgr = FindObjectOfType<TutorialManager>();
            if (existingMgr != null)
            {
                DestroyImmediate(existingMgr.gameObject);
            }

            // Force-clear the static singleton backing field
            var instanceProp = typeof(TutorialManager).GetProperty("Instance",
                BindingFlags.Static | BindingFlags.Public);
            var setMethod = instanceProp?.GetSetMethod(true);
            setMethod?.Invoke(null, new object[] { null });
        }

        // ───────── 反射辅助 ─────────

        private T GetPrivateField<T>(object obj, string fieldName)
        {
            var field = obj.GetType().GetField(fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null)
            {
                Debug.LogError($"[TestTutorial] Reflection: field \"{fieldName}\" not found on {obj.GetType().Name}");
                return default;
            }
            return (T)field.GetValue(obj);
        }

        private void SetPrivateField(object obj, string fieldName, object value)
        {
            var field = obj.GetType().GetField(fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null)
            {
                Debug.LogError($"[TestTutorial] Reflection: field \"{fieldName}\" not found on {obj.GetType().Name}");
                return;
            }
            field.SetValue(obj, value);
        }

        // ───────── 断言与日志 ─────────

        private void Assert(bool condition, string message)
        {
            if (condition)
            {
                passedCount++;
                Log($"  PASS: {message}");
            }
            else
            {
                failedCount++;
                Log($"  FAIL: {message}");
            }
        }

        private void Log(string msg)
        {
            testLogs.Add(msg);
            Debug.Log("[TestTutorial] " + msg);
        }
    }
}
