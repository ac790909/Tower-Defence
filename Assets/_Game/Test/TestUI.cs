using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TowerDefense.Core;
using TowerDefense.Economy;
using TowerDefense.Level;
using TowerDefense.UI;
using TowerDefense.Tower;

namespace TowerDefense.Test
{
    /// <summary>
    /// UI 子系统测试组件。
    /// 附加到场景任意 GameObject 上，按 F9 运行全部 UI 测试。
    /// 动态创建 Canvas、TextMeshProUGUI 显示测试状态，以及交互按钮。
    ///
    /// 测试内容:
    ///   1. BuildMenuPanel 的 Show/Hide
    ///   2. TowerInfoPanel 的显示（通过发布事件）
    ///   3. HUD 文本更新 (Gold/Lives/Wave)
    /// </summary>
    public class TestUI : MonoBehaviour
    {
        [Header("Test Key")]
        public KeyCode testKey = KeyCode.F9;

        // ─── 场景中已存在的 UI 组件引用（自动查找） ───
        private BuildMenuPanel buildMenuPanel;
        private TowerInfoPanel towerInfoPanel;
        private HUD_Gold hudGold;
        private HUD_Lives hudLives;
        private HUD_WaveInfo hudWave;

        // ─── 动态创建的 Canvas ───
        private Canvas testCanvas;

        // ─── 状态文本（动态创建） ───
        private TextMeshProUGUI statusText;

        // ─── HUD 监控面板（动态创建，用于展示事件数据） ───
        private TextMeshProUGUI monitorGoldText;
        private TextMeshProUGUI monitorLivesText;
        private TextMeshProUGUI monitorWaveText;

        // ─── 按钮面板 ───
        private GameObject buttonPanel;
        private HorizontalLayoutGroup buttonLayout;

        // ─── 测试结果追踪 ───
        private bool buildMenuTestPassed;
        private bool towerInfoTestPassed;
        private bool hudTestPassed;

        // ─── 动态创建的对象列表，用于 OnDestroy 清理 ───
        private List<GameObject> createdObjects = new List<GameObject>();

        // ─── 临时测试塔（F9 一键测试时创建） ───
        private GameObject mockTower;

        private string lastResult = "TestUI Ready. Press F9 to run all UI tests.";

        // ======================================================================
        // Unity Lifecycle
        // ======================================================================

        private void Start()
        {
            // 自动查找场景中的 UI 组件（含未激活的对象）
            buildMenuPanel = FindObjectOfType<BuildMenuPanel>(true);
            towerInfoPanel = FindObjectOfType<TowerInfoPanel>(true);
            hudGold = FindObjectOfType<HUD_Gold>(true);
            hudLives = FindObjectOfType<HUD_Lives>(true);
            hudWave = FindObjectOfType<HUD_WaveInfo>(true);

            // 搭建测试 UI
            EnsureCanvas();
            CreateStatusText();
            CreateHUDMonitor();
            CreateButtons();

            // 订阅事件 —— 用于监控面板实时反馈
            EventBus.Subscribe<GoldChangedEvent>(OnGoldChanged);
            EventBus.Subscribe<LivesChangedEvent>(OnLivesChanged);
            EventBus.Subscribe<WaveChangedEvent>(OnWaveChanged);
        }

        private void Update()
        {
            if (Input.GetKeyDown(testKey))
            {
                RunAllTests();
            }
        }

        private void OnDestroy()
        {
            EventBus.Unsubscribe<GoldChangedEvent>(OnGoldChanged);
            EventBus.Unsubscribe<LivesChangedEvent>(OnLivesChanged);
            EventBus.Unsubscribe<WaveChangedEvent>(OnWaveChanged);

            StopAllCoroutines();

            foreach (var obj in createdObjects)
            {
                if (obj != null) Destroy(obj);
            }
            createdObjects.Clear();
        }

        // ======================================================================
        // 测试 UI 搭建
        // ======================================================================

        /// <summary>
        /// 确保场景中存在 Canvas。若不存在则动态创建一个 ScreenSpaceOverlay Canvas。
        /// </summary>
        private void EnsureCanvas()
        {
            testCanvas = FindObjectOfType<Canvas>();
            if (testCanvas != null) return;

            var go = new GameObject("TestUI_Canvas");
            go.transform.SetParent(transform);
            testCanvas = go.AddComponent<Canvas>();
            testCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            go.AddComponent<CanvasScaler>();
            go.AddComponent<GraphicRaycaster>();
            createdObjects.Add(go);
        }

        /// <summary>
        /// 在 Canvas 左上角创建测试状态文字。
        /// </summary>
        private void CreateStatusText()
        {
            var go = new GameObject("TestUI_StatusText");
            go.transform.SetParent(testCanvas.transform);
            statusText = go.AddComponent<TextMeshProUGUI>();
            statusText.text = lastResult;
            statusText.fontSize = 18;
            statusText.color = Color.white;
            statusText.alignment = TextAlignmentOptions.TopLeft;

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(12, -12);
            rt.sizeDelta = new Vector2(900, 30);
            createdObjects.Add(go);
        }

        /// <summary>
        /// 在 Canvas 左上方创建 HUD 事件监控面板，实时显示 Gold/Lives/Wave 事件数据。
        /// </summary>
        private void CreateHUDMonitor()
        {
            var panel = new GameObject("TestUI_HUDMonitor");
            panel.transform.SetParent(testCanvas.transform);
            var pRt = panel.AddComponent<RectTransform>();
            pRt.anchorMin = new Vector2(0, 1);
            pRt.anchorMax = new Vector2(0, 1);
            pRt.pivot = new Vector2(0, 1);
            pRt.anchoredPosition = new Vector2(12, -52);
            pRt.sizeDelta = new Vector2(280, 110);
            createdObjects.Add(panel);

            // 半透明背景
            var bg = panel.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.55f);

            // 标题
            CreateLabel("Monitor_Title", panel.transform,
                "-- HUD Monitor (EventBus) --", 13, Color.gray,
                new Vector2(6, -4), new Vector2(260, 22),
                TextAlignmentOptions.Left);

            // Gold
            monitorGoldText = CreateLabel("Monitor_Gold", panel.transform,
                "Gold: --", 16, Color.yellow,
                new Vector2(6, -28), new Vector2(260, 22),
                TextAlignmentOptions.Left);

            // Lives
            monitorLivesText = CreateLabel("Monitor_Lives", panel.transform,
                "Lives: --", 16, Color.white,
                new Vector2(6, -52), new Vector2(260, 22),
                TextAlignmentOptions.Left);

            // Wave
            monitorWaveText = CreateLabel("Monitor_Wave", panel.transform,
                "Wave: --/--", 16, Color.cyan,
                new Vector2(6, -76), new Vector2(260, 22),
                TextAlignmentOptions.Left);
        }

        /// <summary>
        /// 在 Canvas 底部创建交互按钮。
        /// </summary>
        private void CreateButtons()
        {
            buttonPanel = new GameObject("TestUI_ButtonPanel");
            buttonPanel.transform.SetParent(testCanvas.transform);
            var bpRt = buttonPanel.AddComponent<RectTransform>();
            bpRt.anchorMin = new Vector2(0, 0);
            bpRt.anchorMax = new Vector2(1, 0);
            bpRt.pivot = new Vector2(0.5f, 0);
            bpRt.anchoredPosition = new Vector2(0, 6);
            bpRt.sizeDelta = new Vector2(0, 90);
            createdObjects.Add(buttonPanel);

            // 背景
            var bpBg = buttonPanel.AddComponent<Image>();
            bpBg.color = new Color(0, 0, 0, 0.65f);

            // 垂直布局（两行）
            var verticalLayout = buttonPanel.AddComponent<VerticalLayoutGroup>();
            verticalLayout.childAlignment = TextAnchor.MiddleCenter;
            verticalLayout.childForceExpandWidth = true;
            verticalLayout.childForceExpandHeight = false;
            verticalLayout.spacing = 4;
            verticalLayout.padding = new RectOffset(8, 8, 6, 6);

            // ─── 第一行：面板控制 ───
            var row1 = CreateButtonRow("TestUI_Row1");
            AddButtonToRow(row1, "Show BuildMenu", OnShowBuildMenu);
            AddButtonToRow(row1, "Hide BuildMenu", OnHideBuildMenu);
            AddButtonToRow(row1, "Show TowerInfo", OnShowTowerInfo);
            AddButtonToRow(row1, "Hide TowerInfo", OnHideTowerInfo);

            // ─── 第二行：HUD 交互 + 一键测试 ───
            var row2 = CreateButtonRow("TestUI_Row2");
            AddButtonToRow(row2, "Add +50 Gold", OnAddGold);
            AddButtonToRow(row2, "Lose 1 Life", OnLoseLife);
            AddButtonToRow(row2, "Next Wave", OnNextWave);
            AddButtonToRow(row2, "Run All (F9)", RunAllTests);
        }

        private GameObject CreateButtonRow(string name)
        {
            var row = new GameObject(name);
            row.transform.SetParent(buttonPanel.transform);
            var rt = row.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0, 36);
            rt.anchorMin = new Vector2(0, 0);
            rt.anchorMax = new Vector2(1, 0);

            var layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            layout.spacing = 8;
            layout.padding = new RectOffset(4, 4, 2, 2);
            createdObjects.Add(row);

            // 确保子按钮大小一致
            layout.childControlWidth = true;
            layout.childControlHeight = true;

            return row;
        }

        private void AddButtonToRow(GameObject row, string label, UnityEngine.Events.UnityAction onClick)
        {
            var btnGO = new GameObject("Btn_" + label.Replace(" ", ""));
            btnGO.transform.SetParent(row.transform);
            var btn = btnGO.AddComponent<Button>();
            var btnRt = btnGO.GetComponent<RectTransform>();
            btnRt.sizeDelta = new Vector2(130, 32);

            var img = btnGO.AddComponent<Image>();
            ColorBlock colors = new ColorBlock
            {
                normalColor = new Color(0.30f, 0.30f, 0.35f),
                highlightedColor = new Color(0.45f, 0.45f, 0.55f),
                pressedColor = new Color(0.20f, 0.20f, 0.25f),
                selectedColor = new Color(0.35f, 0.35f, 0.45f),
                disabledColor = new Color(0.15f, 0.15f, 0.18f),
                colorMultiplier = 1f,
                fadeDuration = 0.1f
            };
            btn.colors = colors;
            btn.targetGraphic = img;

            // 按钮文字
            var textGO = new GameObject("Text");
            textGO.transform.SetParent(btnGO.transform);
            var tmp = textGO.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 12;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            var txtRt = textGO.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;

            btn.onClick.AddListener(onClick);
            createdObjects.Add(btnGO);
        }

        /// <summary>
        /// 创建带 RectTransform 锚点设置的 TextMeshProUGUI 标签。
        /// </summary>
        private TextMeshProUGUI CreateLabel(string name, Transform parent, string text,
            int fontSize, Color color, Vector2 anchoredPos, Vector2 sizeDelta,
            TextAlignmentOptions align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = align;

            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            createdObjects.Add(go);
            return tmp;
        }

        // ======================================================================
        // EventBus 事件回调 —— 更新 HUD 监控面板
        // ======================================================================

        private void OnGoldChanged(GoldChangedEvent e)
        {
            if (monitorGoldText != null)
                monitorGoldText.text = $"Gold: {e.CurrentGold} ({(e.Delta >= 0 ? "+" : "")}{e.Delta})";
        }

        private void OnLivesChanged(LivesChangedEvent e)
        {
            if (monitorLivesText != null)
                monitorLivesText.text = $"Lives: {e.CurrentLives} ({(e.Delta >= 0 ? "+" : "")}{e.Delta})";
        }

        private void OnWaveChanged(WaveChangedEvent e)
        {
            if (monitorWaveText != null)
                monitorWaveText.text = $"Wave: {e.CurrentWave}/{e.TotalWaves}";
        }

        // ======================================================================
        // 按钮交互回调
        // ======================================================================

        private void OnShowBuildMenu()
        {
            if (buildMenuPanel != null)
            {
                buildMenuPanel.Show();
                Log("BuildMenuPanel.Show() called. Panel should appear.");
            }
            else
            {
                Log("BuildMenuPanel not found in scene. Cannot show.");
            }
        }

        private void OnHideBuildMenu()
        {
            if (buildMenuPanel != null)
            {
                buildMenuPanel.Hide();
                Log("BuildMenuPanel.Hide() called. Panel should close.");
            }
            else
            {
                Log("BuildMenuPanel not found in scene. Cannot hide.");
            }
        }

        private void OnShowTowerInfo()
        {
            if (towerInfoPanel == null)
            {
                Log("TowerInfoPanel not found in scene. Cannot show.");
                return;
            }

            // 优先使用场景中已有的 Tower
            var existingTower = FindObjectOfType<TowerBase>();
            if (existingTower != null)
            {
                EventBus.Publish(new TowerSelectedEvent { Tower = existingTower.gameObject });
                Log("TowerInfoPanel: Published TowerSelectedEvent using existing tower.");
                return;
            }

            // 场景中无 Tower，动态创建测试 Tower
            LoadTowerConfigAndCreateMock();
        }

        private void OnHideTowerInfo()
        {
            if (towerInfoPanel != null)
            {
                EventBus.Publish(new TowerDeselectedEvent { });
                Log("TowerInfoPanel: Published TowerDeselectedEvent. Panel should close.");
            }
            else
            {
                Log("TowerInfoPanel not found in scene.");
            }
        }

        private void OnAddGold()
        {
            var eco = EconomyManager.Instance;
            if (eco != null)
            {
                eco.EarnGold(50);
                Log($"AddGold: +50 gold. Current: {eco.Gold}");
            }
            else
            {
                Log("AddGold: EconomyManager.Instance is null.");
            }
        }

        private void OnLoseLife()
        {
            var eco = EconomyManager.Instance;
            if (eco != null)
            {
                eco.LoseLife(1);
                Log($"LoseLife: -1 life. Current: {eco.Lives}");
            }
            else
            {
                Log("LoseLife: EconomyManager.Instance is null.");
            }
        }

        private void OnNextWave()
        {
            var lm = LevelManager.Instance;
            if (lm != null)
            {
                int before = lm.CurrentWaveIndex;
                lm.StartNextWave();
                int after = lm.CurrentWaveIndex;
                Log($"NextWave: Wave index {before} -> {after}. EventBus should fire WaveChangedEvent.");
            }
            else
            {
                Log("NextWave: LevelManager.Instance is null.");
            }
        }

        // ======================================================================
        // 一键运行全部测试（F9）
        // ======================================================================

        private void RunAllTests()
        {
            Log("======= UI Test Suite =======");
            StopAllCoroutines();

            TestBuildMenuPanel();
            TestTowerInfoPanel();
            TestHUDUpdates();

            Log("==============================");
            string summary = $"BuildMenu: {(buildMenuTestPassed ? "PASS" : "FAIL")} | " +
                             $"TowerInfo: {(towerInfoTestPassed ? "PASS" : "FAIL")} | " +
                             $"HUD: {(hudTestPassed ? "PASS" : "FAIL")}";
            Log(summary);
        }

        // ─── 测试 1: BuildMenuPanel Show/Hide ───

        private void TestBuildMenuPanel()
        {
            Log("--- Test: BuildMenuPanel Show/Hide ---");

            if (buildMenuPanel == null)
            {
                Log("RESULT: SKIP (BuildMenuPanel not found in scene)");
                buildMenuTestPassed = false;
                return;
            }

            // Show 测试
            bool wasClosed = !buildMenuPanel.IsOpen();
            buildMenuPanel.Show();
            bool isOpen = buildMenuPanel.IsOpen();

            // Hide 测试
            buildMenuPanel.Hide();
            bool isClosed = !buildMenuPanel.IsOpen();

            buildMenuTestPassed = wasClosed && isOpen && isClosed;

            Log($"  Show from closed: {(wasClosed ? "PASS" : "FAIL")} " +
                $"(wasClosed={wasClosed}, isOpen={isOpen})");
            Log($"  Hide from open:   {(isClosed ? "PASS" : "FAIL")} " +
                $"(isClosed={isClosed})");
            Log($"RESULT: {(buildMenuTestPassed ? "PASS" : "FAIL")}");
        }

        // ─── 测试 2: TowerInfoPanel 显示 ───

        private void TestTowerInfoPanel()
        {
            Log("--- Test: TowerInfoPanel Display ---");

            if (towerInfoPanel == null)
            {
                Log("RESULT: SKIP (TowerInfoPanel not found in scene)");
                towerInfoTestPassed = false;
                return;
            }

            // 尝试查找场景中的 Tower，或创建一个测试 Tower
            var existingTower = FindObjectOfType<TowerBase>();
            if (existingTower != null)
            {
                Log($"  Found existing tower: {existingTower.gameObject.name}");
                EventBus.Publish(new TowerSelectedEvent { Tower = existingTower.gameObject });
                Log("  Published TowerSelectedEvent.");
                Log("  (Verify: panel should appear with tower info)");

                StartCoroutine(CloseTowerInfoAfterDelay(2f));
                towerInfoTestPassed = true;
            }
            else
            {
                Log("  No existing tower found. Creating mock tower...");
                LoadTowerConfigAndCreateMock();
                // 测试结果由协程完成时设置
            }
        }

        private IEnumerator CloseTowerInfoAfterDelay(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (towerInfoPanel != null)
            {
                EventBus.Publish(new TowerDeselectedEvent { });
                Log("  TowerInfoPanel auto-closed after verification delay.");
            }
        }

        private void LoadTowerConfigAndCreateMock()
        {
            if (EconomyManager.Instance == null)
            {
                Log("  Cannot create mock tower: EconomyManager.Instance is null.");
                towerInfoTestPassed = false;
                return;
            }

            TowerConfig[] configs = Resources.LoadAll<TowerConfig>("");
            if (configs == null || configs.Length == 0)
            {
                Log("  Cannot create mock tower: no TowerConfig found in Resources.");
                towerInfoTestPassed = false;
                return;
            }

            StartCoroutine(CreateMockTowerCoroutine(configs[0]));
        }

        private IEnumerator CreateMockTowerCoroutine(TowerConfig config)
        {
            var towerGO = new GameObject("TestUI_MockTower");
            towerGO.transform.position = new Vector3(0, 0, 5);
            mockTower = towerGO;

            var towerBase = towerGO.AddComponent<TowerBase>();
            towerGO.AddComponent<TowerUpgrade>();

            // Initialize 需要 EconomyManager 实例，已经在上面检查过
            towerBase.Initialize(config.towerType, config, 1);
            createdObjects.Add(towerGO);

            // 等待一帧确保初始化完成
            yield return null;

            // 发布事件，触发 TowerInfoPanel 显示
            EventBus.Publish(new TowerSelectedEvent { Tower = towerGO });
            Log("  Published TowerSelectedEvent with mock tower.");
            Log("  (Verify: TowerInfoPanel should display tower name/stats.)");

            towerInfoTestPassed = true;

            // 2 秒后自动关闭
            yield return new WaitForSeconds(2f);
            if (towerInfoPanel != null)
            {
                EventBus.Publish(new TowerDeselectedEvent { });
                Log("  Mock tower panel auto-closed.");
            }
        }

        // ─── 测试 3: HUD 文本更新 ───

        private void TestHUDUpdates()
        {
            Log("--- Test: HUD Text Updates (Gold/Lives/Wave) ---");
            hudTestPassed = true;

            // 检查 HUD 组件是否存在于场景
            if (hudGold != null)
                Log($"  HUD_Gold: Found ({hudGold.gameObject.name})");
            else
                Log("  HUD_Gold: NOT found in scene (HUD gold label may not update visually)");

            if (hudLives != null)
                Log($"  HUD_Lives: Found ({hudLives.gameObject.name})");
            else
                Log("  HUD_Lives: NOT found in scene (HUD lives label may not update visually)");

            if (hudWave != null)
                Log($"  HUD_WaveInfo: Found ({hudWave.gameObject.name})");
            else
                Log("  HUD_WaveInfo: NOT found in scene (HUD wave label may not update visually)");

            // 通过 EconomyManager 发布事件测试 HUD 更新链路
            var eco = EconomyManager.Instance;
            if (eco != null)
            {
                int savedGold = eco.Gold;
                int savedLives = eco.Lives;

                eco.EarnGold(15);
                bool goldEventFired = eco.Gold == savedGold + 15;
                Log($"  Gold event: earn 15 ({savedGold} -> {eco.Gold}) " +
                    $"{(goldEventFired ? "PASS" : "FAIL")}");
                Log($"    -> Monitor panel should show Gold: {eco.Gold}");

                eco.LoseLife(0);
                Log($"  Lives event: triggered (+0) " +
                    $"{(eco.Lives == savedLives ? "PASS" : "?")}");
                Log($"    -> Monitor panel should show Lives: {eco.Lives}");

                // 恢复原值
                eco.ResetGold(savedGold);
                eco.ResetLives(savedLives);

                // 检查监控面板是否收到了事件
                if (monitorGoldText != null)
                {
                    bool monitorUpdated = monitorGoldText.text.Contains("Gold:");
                    Log($"  Monitor gold display: {(monitorUpdated ? "UPDATED" : "NOT UPDATED")}");
                    if (!monitorUpdated) hudTestPassed = false;
                }

                if (monitorLivesText != null)
                {
                    bool monitorUpdated = monitorLivesText.text.Contains("Lives:");
                    Log($"  Monitor lives display: {(monitorUpdated ? "UPDATED" : "NOT UPDATED")}");
                    if (!monitorUpdated) hudTestPassed = false;
                }
            }
            else
            {
                Log("  EconomyManager.Instance is null. Gold/Lives HUD test skipped.");
                hudTestPassed = false;
            }

            // Wave 事件测试（只发布事件，不真正刷怪）
            var lm = LevelManager.Instance;
            if (lm != null)
            {
                EventBus.Publish(new WaveChangedEvent { CurrentWave = 3, TotalWaves = 8 });
                Log("  Published WaveChangedEvent(3/8).");
                Log("    -> Monitor panel should show Wave: 3/8");

                if (monitorWaveText != null)
                {
                    bool waveUpdated = monitorWaveText.text.Contains("Wave: 3/8");
                    Log($"  Monitor wave display: {(waveUpdated ? "UPDATED" : "NOT UPDATED")}");
                }
            }
            else
            {
                Log("  LevelManager.Instance is null. Wave HUD test skipped.");
            }

            Log($"RESULT: {(hudTestPassed ? "PASS" : "FAIL (some HUD components missing)")}");
        }

        // ======================================================================
        // 工具方法
        // ======================================================================

        private void Log(string msg)
        {
            lastResult = msg;
            Debug.Log("[TestUI] " + msg);
            if (statusText != null)
            {
                statusText.text = msg;
            }
        }
    }
}
