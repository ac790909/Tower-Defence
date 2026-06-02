using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TowerDefense.Camera;
using TMPro;

namespace TowerDefense.Test
{
    /// <summary>
    /// 摄像机子系统测试组件。
    /// 挂载到场景中任意 GameObject 上运行，按 F7 启动测试。
    /// 主摄像机上必须挂载 CameraController。
    ///
    /// 测试项:
    ///   1. FocusOnPosition — 聚焦到指定坐标
    ///   2. WASD / 方向键平移
    ///   3. 鼠标中键拖拽平移
    ///   4. 滚轮缩放
    ///   5. ClampPosition 边界限制（自动验证）
    /// </summary>
    public class TestCamera : MonoBehaviour
    {
        [Header("Test Key")]
        public KeyCode testHotkey = KeyCode.F7;

        [Header("Test Parameters")]
        public Vector3 focusTestPosition = new Vector3(10f, 0f, 10f);
        public float focusTestDuration = 1f;

        [Header("Pan Test")]
        public float panTestDistance = 5f;

        [Header("Zoom Test")]
        public float zoomTestAmount = -0.5f;

        private CameraController camCtrl;
        private TextMeshProUGUI statusText;
        private string lastMessage = "Press F7 to start Camera Test";

        // Phase tracking for multi-step tests
        private bool isTestRunning = false;
        private int testPhase = 0;
        private string[] testPhases;
        private Coroutine testRoutine;

        // Reference positions for verification
        private Vector3 cameraStartPos;
        private Vector3 keyboardPanEndPos;
        private Vector3 dragEndPos;
        private float zoomStartY;

        private void Start()
        {
            CreateStatusUI();
        }

        private void CreateStatusUI()
        {
            var go = new GameObject("TestCamera_Status");
            go.transform.SetParent(transform);
            statusText = go.AddComponent<TextMeshProUGUI>();
            statusText.text = lastMessage;
            statusText.fontSize = 18;
            statusText.alignment = TextAlignmentOptions.TopLeft;
            statusText.color = Color.white;

            var rt = statusText.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(10, -10);
            rt.sizeDelta = new Vector2(700, 350);
        }

        private void Update()
        {
            if (Input.GetKeyDown(testHotkey) && !isTestRunning)
            {
                StartTest();
            }
        }

        private void Log(string msg)
        {
            lastMessage = msg;
            Debug.Log("[TestCamera] " + msg);
            if (statusText != null) statusText.text = msg;
        }

        // ───────── 启动全流程测试 ─────────

        private void StartTest()
        {
            camCtrl = FindObjectOfType<CameraController>();
            if (camCtrl == null)
            {
                Log("FAIL: No CameraController found in scene. Attach CameraController to the main camera.");
                return;
            }

            Log("=== Camera Test Started (F7) ===");
            isTestRunning = true;
            testPhase = 0;
            cameraStartPos = camCtrl.transform.position;

            testPhases = new string[]
            {
                "Phase 1/5: FocusOnPosition — camera will focus on (" + focusTestPosition.x + ", " + focusTestPosition.y + ", " + focusTestPosition.z + ")",
                "Phase 2/5: Keyboard Pan — press W/A/S/D or arrow keys now",
                "Phase 3/5: Middle Mouse Drag — hold middle mouse button and drag",
                "Phase 4/5: Scroll Zoom — use scroll wheel to zoom in/out",
                "Phase 5/5: ClampPosition — testing boundary clamping"
            };

            testRoutine = StartCoroutine(RunTestSequence());
        }

        private IEnumerator RunTestSequence()
        {
            // ─── Phase 1: FocusOnPosition ───
            testPhase = 1;
            Log(testPhases[0]);
            yield return StartCoroutine(TestFocusOnPosition());

            // ─── Phase 2: Keyboard Pan ───
            testPhase = 2;
            Log(testPhases[1]);
            yield return StartCoroutine(TestKeyboardPan());

            // ─── Phase 3: Middle Mouse Drag ───
            testPhase = 3;
            Log(testPhases[2]);
            yield return StartCoroutine(TestMiddleMouseDrag());

            // ─── Phase 4: Scroll Zoom ───
            testPhase = 4;
            Log(testPhases[3]);
            yield return StartCoroutine(TestScrollZoom());

            // ─── Phase 5: ClampPosition ───
            testPhase = 5;
            Log(testPhases[4]);
            yield return StartCoroutine(TestClampPosition());

            // ─── Summary ───
            Log("=== Camera Test Complete ===");
            Log("All tests executed. Check log for detailed results.");
            isTestRunning = false;
        }

        // ───────── Phase 1: FocusOnPosition ─────────

        private IEnumerator TestFocusOnPosition()
        {
            // Record position before focus
            Vector3 beforeFocus = camCtrl.transform.position;

            // Trigger focus
            camCtrl.FocusOnPosition(focusTestPosition, focusTestDuration);
            Log("FocusOnPosition(" + focusTestPosition + ", " + focusTestDuration + "s) called");

            // Wait for the smooth move to complete
            yield return new WaitForSeconds(focusTestDuration + 0.3f);

            // After focus, isFocusing should be false and camera should be near target
            Vector3 afterFocus = camCtrl.transform.position;
            float horizontalDist = Vector2.Distance(
                new Vector2(afterFocus.x, afterFocus.z),
                new Vector2(focusTestPosition.x, focusTestPosition.z)
            );

            // The focus target is offset by -forward * 10f, keeping same Y
            // So horizontal distance should be ~10 units from the target
            bool positionChanged = Vector3.Distance(beforeFocus, afterFocus) > 0.1f;

            if (positionChanged)
            {
                Log("PASS: FocusOnPosition moved camera from " + beforeFocus + " to " + afterFocus);
                Log("      Horizontal distance from target: " + horizontalDist.ToString("F2") + " units");
            }
            else
            {
                Log("WARN: FocusOnPosition did not move camera significantly. Check SmoothMoveTo coroutine.");
            }
        }

        // ───────── Phase 2: Keyboard Pan (WASD) ─────────

        private IEnumerator TestKeyboardPan()
        {
            Log("Press W/A/S/D or Arrow keys for 3 seconds to test panning...");

            // Record starting position
            Vector3 panStart = camCtrl.transform.position;
            float timeout = 4f;
            float elapsed = 0f;

            while (elapsed < timeout)
            {
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ||
                    Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ||
                    Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ||
                    Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
                {
                    // User is pressing keys — keep tracking
                }
                elapsed += Time.deltaTime;
                yield return null;
            }

            Vector3 panEnd = camCtrl.transform.position;
            float panDistance = Vector3.Distance(panStart, panEnd);

            if (panDistance > 0.5f)
            {
                keyboardPanEndPos = panEnd;
                Log("PASS: Keyboard pan moved camera by " + panDistance.ToString("F2") + " units");
                Log("      Start: " + panStart + "  End: " + panEnd);
            }
            else
            {
                keyboardPanEndPos = panStart;
                Log("WARN: Keyboard pan distance is small (" + panDistance.ToString("F2") + "). Ensure WASD/arrows were pressed.");
            }
        }

        // ───────── Phase 3: Middle Mouse Drag ─────────

        private IEnumerator TestMiddleMouseDrag()
        {
            Log("Hold middle mouse button and drag for 3 seconds to test drag pan...");

            Vector3 dragStart = camCtrl.transform.position;
            float timeout = 4f;
            float elapsed = 0f;
            bool dragDetected = false;

            while (elapsed < timeout)
            {
                // Check if middle mouse is being held
                if (Input.GetMouseButton(2))
                {
                    if (!dragDetected)
                    {
                        Log("Middle mouse drag detected");
                        dragDetected = true;
                    }
                }
                elapsed += Time.deltaTime;
                yield return null;
            }

            Vector3 dragEnd = camCtrl.transform.position;
            float dragDistance = Vector3.Distance(dragStart, dragEnd);

            if (dragDetected && dragDistance > 0.5f)
            {
                dragEndPos = dragEnd;
                Log("PASS: Middle mouse drag moved camera by " + dragDistance.ToString("F2") + " units");
                Log("      Start: " + dragStart + "  End: " + dragEnd);
            }
            else if (dragDetected)
            {
                dragEndPos = dragStart;
                Log("WARN: Middle mouse drag detected but camera moved only " + dragDistance.ToString("F2") + " units");
            }
            else
            {
                dragEndPos = dragStart;
                Log("WARN: No middle mouse drag detected. Hold middle button and drag next time.");
            }
        }

        // ───────── Phase 4: Scroll Zoom ─────────

        private IEnumerator TestScrollZoom()
        {
            Log("Use scroll wheel for 3 seconds to test zoom...");

            float startY = camCtrl.transform.position.y;
            float timeout = 4f;
            float elapsed = 0f;
            bool zoomDetected = false;

            while (elapsed < timeout)
            {
                float scroll = Input.GetAxis("Mouse ScrollWheel");
                if (Mathf.Abs(scroll) > 0.01f && !zoomDetected)
                {
                    Log("Scroll wheel input detected");
                    zoomDetected = true;
                }
                elapsed += Time.deltaTime;
                yield return null;
            }

            float endY = camCtrl.transform.position.y;
            float yDelta = endY - startY;

            if (zoomDetected && Mathf.Abs(yDelta) > 0.1f)
            {
                Log("PASS: Zoom changed camera Y from " + startY.ToString("F2") + " to " + endY.ToString("F2") + " (delta=" + yDelta.ToString("F2") + ")");
            }
            else if (zoomDetected)
            {
                Log("WARN: Scroll detected but Y changed only " + yDelta.ToString("F2") + ". Check zoomSpeed and minY/maxY.");
            }
            else
            {
                Log("WARN: No scroll wheel input detected. Use scroll wheel next time.");
            }

            // Verify we're still within zoom bounds
            CameraController controller = camCtrl;
            var minYField = typeof(CameraController).GetField("minY",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var maxYField = typeof(CameraController).GetField("maxY",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            if (minYField != null && maxYField != null)
            {
                float minY = (float)minYField.GetValue(controller);
                float maxY = (float)maxYField.GetValue(controller);
                bool yInBounds = endY >= minY - 0.01f && endY <= maxY + 0.01f;
                Log("Zoom bounds check: Y=" + endY.ToString("F2") + " in [" + minY + ", " + maxY + "] => " + (yInBounds ? "PASS" : "FAIL"));
            }
        }

        // ───────── Phase 5: ClampPosition 自动验证 ─────────

        private IEnumerator TestClampPosition()
        {
            Log("Testing ClampPosition boundary enforcement...");

            CameraController controller = camCtrl;
            var panLimitXField = typeof(CameraController).GetField("panLimitX",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var panLimitZField = typeof(CameraController).GetField("panLimitZ",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            if (panLimitXField == null || panLimitZField == null)
            {
                Log("FAIL: Cannot read panLimitX/panLimitZ fields via reflection.");
                yield break;
            }

            Vector2 limitX = (Vector2)panLimitXField.GetValue(controller);
            Vector2 limitZ = (Vector2)panLimitZField.GetValue(controller);

            Log("Detected limits: X[" + limitX.x + ", " + limitX.y + "], Z[" + limitZ.x + ", " + limitZ.y + "]");

            // --- Test 1: Teleport beyond X max ---
            Vector3 pos = camCtrl.transform.position;
            Vector3 beyondX = new Vector3(limitX.y + 50f, pos.y, pos.z);
            camCtrl.transform.position = beyondX;
            // Manually trigger ClampPosition via a frame
            yield return null;
            Vector3 clamped = camCtrl.transform.position;
            bool xMaxClamped = Mathf.Abs(clamped.x - limitX.y) < 0.01f;
            Log("Clamp X max: teleport to " + beyondX.x + " => clamped to " + clamped.x.ToString("F2") + " => " + (xMaxClamped ? "PASS" : "FAIL"));

            // --- Test 2: Teleport beyond X min ---
            Vector3 beyondXMin = new Vector3(limitX.x - 50f, pos.y, pos.z);
            camCtrl.transform.position = beyondXMin;
            yield return null;
            clamped = camCtrl.transform.position;
            bool xMinClamped = Mathf.Abs(clamped.x - limitX.x) < 0.01f;
            Log("Clamp X min: teleport to " + beyondXMin.x + " => clamped to " + clamped.x.ToString("F2") + " => " + (xMinClamped ? "PASS" : "FAIL"));

            // --- Test 3: Teleport beyond Z max ---
            Vector3 beyondZ = new Vector3(pos.x, pos.y, limitZ.y + 50f);
            camCtrl.transform.position = beyondZ;
            yield return null;
            clamped = camCtrl.transform.position;
            bool zMaxClamped = Mathf.Abs(clamped.z - limitZ.y) < 0.01f;
            Log("Clamp Z max: teleport to " + beyondZ.z + " => clamped to " + clamped.z.ToString("F2") + " => " + (zMaxClamped ? "PASS" : "FAIL"));

            // --- Test 4: Teleport beyond Z min ---
            Vector3 beyondZMin = new Vector3(pos.x, pos.y, limitZ.x - 50f);
            camCtrl.transform.position = beyondZMin;
            yield return null;
            clamped = camCtrl.transform.position;
            bool zMinClamped = Mathf.Abs(clamped.z - limitZ.x) < 0.01f;
            Log("Clamp Z min: teleport to " + beyondZMin.z + " => clamped to " + clamped.z.ToString("F2") + " => " + (zMinClamped ? "PASS" : "FAIL"));

            // --- Test 5: Position inside bounds should remain unchanged ---
            float midX = (limitX.x + limitX.y) * 0.5f;
            float midZ = (limitZ.x + limitZ.y) * 0.5f;
            Vector3 inside = new Vector3(midX, pos.y, midZ);
            camCtrl.transform.position = inside;
            yield return null;
            Vector3 afterInside = camCtrl.transform.position;
            bool insidePreserved = Vector3.Distance(inside, afterInside) < 0.01f;
            Log("Clamp inside bounds: " + inside + " preserved => " + (insidePreserved ? "PASS" : "FAIL"));

            // Summary
            int clampPasses = 0;
            int clampTotal = 5;
            if (xMaxClamped) clampPasses++;
            if (xMinClamped) clampPasses++;
            if (zMaxClamped) clampPasses++;
            if (zMinClamped) clampPasses++;
            if (insidePreserved) clampPasses++;

            Log("ClampPosition summary: " + clampPasses + "/" + clampTotal + " passed");
        }
    }
}
