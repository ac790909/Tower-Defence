using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TowerDefense.Core;
using TowerDefense.UI;
using TowerDefense.Level;
using TowerDefense.Economy;
using TowerDefense.Tower;

namespace TowerDefense.Tower
{
    public class TowerPlacer : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private LayerMask groundLayer;
        [SerializeField] private LayerMask obstacleLayer;
        [SerializeField] private float maxPlaceDistance = 100f;
        [SerializeField] private Material validPlacementMaterial;
        [SerializeField] private Material invalidPlacementMaterial;

        [Header("References")]
        [SerializeField] private GameObject[] towerPrefabs;
        [SerializeField] private string[] towerTypeNames;

        private GameObject previewTower;
        private bool isValidPlacement = false;
        private MaterialPropertyBlock previewPropertyBlock;
        private static readonly int ColorProperty = Shader.PropertyToID("_Color");
        private Level.LevelManager levelManager;
        private UnityEngine.Camera cam;

        // Build area + grid cell highlights
        private GameObject buildAreaVisual;
        private GameObject gridCellVisual;
        private Material gridCellMat;
        private Color validColor = new Color(0, 1, 0, 0.3f);
        private Color invalidColor = new Color(1, 0, 0, 0.3f);
        [System.NonSerialized] private Color buildAreaColor = new Color(0, 0, 0, 0);

        // Tower selection panel (bottom-right)
        private GameObject towerPanel;

        public bool IsPlacing { get; private set; } = false;
        public string SelectedTowerType { get; private set; }

        private void Start()
        {
            cam = UnityEngine.Camera.main;
            levelManager = Level.LevelManager.Instance;
            CreateBuildAreaVisual();
            CreateGridCellVisual();
            CreateTowerSelectionPanel();
            Debug.Log($"TowerPlacer started: {towerPrefabs?.Length ?? 0} tower prefabs, {towerTypeNames?.Length ?? 0} type names, groundLayer={groundLayer.value}");
        }

        private void CreateBuildAreaVisual()
        {
            if (levelManager == null) return;
            buildAreaVisual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            buildAreaVisual.name = "BuildAreaHighlight";
            buildAreaVisual.transform.position = levelManager.BuildAreaCenter + Vector3.down * 0.12f;
            buildAreaVisual.transform.localScale = new Vector3(
                levelManager.BuildAreaSize.x,
                0.05f,
                levelManager.BuildAreaSize.z
            );
            Object.DestroyImmediate(buildAreaVisual.GetComponent<BoxCollider>());
            var renderer = buildAreaVisual.GetComponent<Renderer>();
            var mat = new Material(Shader.Find("Standard"));
            mat.color = buildAreaColor;
            mat.renderQueue = 3000;
            renderer.material = mat;
        }

        private void CreateGridCellVisual()
        {
            gridCellVisual = new GameObject("GridCellHighlight");
            var lr = gridCellVisual.AddComponent<LineRenderer>();
            lr.loop = true;
            lr.startWidth = 0.08f;
            lr.endWidth = 0.08f;
            lr.positionCount = 5;
            lr.useWorldSpace = true;
            gridCellMat = new Material(Shader.Find("Sprites/Default"));
            gridCellMat.color = validColor;
            lr.material = gridCellMat;
            gridCellVisual.SetActive(false);
        }

        private void CreateTowerSelectionPanel()
        {
            var canvas = GameObject.Find("GameHUD")?.GetComponent<Canvas>();
            if (canvas == null) canvas = FindObjectOfType<Canvas>();
            if (canvas == null) return;

            // Which towers are available?
            var levelConfig = LevelManager.Instance?.CurrentLevelConfig;
            var availableTypes = levelConfig != null ? levelConfig.availableTowerTypes : null;
            var activeIndices = new System.Collections.Generic.List<int>();
            for (int i = 0; i < (towerTypeNames?.Length ?? 0); i++)
            {
                if (availableTypes != null && availableTypes.Length > 0)
                {
                    bool found = false;
                    foreach (var t in availableTypes)
                        if (towerTypeNames[i] == t) { found = true; break; }
                    if (!found) continue;
                }
                activeIndices.Add(i);
            }

            // Build text
            string text = "炮塔\n";
            for (int si = 0; si < activeIndices.Count; si++)
            {
                int typeIdx = activeIndices[si];
                int cost = GetTowerBuildCost(typeIdx);
                text += $"[{typeIdx+1}] {towerTypeNames[typeIdx]}  {cost}G\n";
            }
            text = text.TrimEnd('\n');

            // Background panel (Image only, no TMP on same GO)
            var bgGO = new GameObject("TowerSelBG");
            bgGO.transform.SetParent(canvas.transform, false);
            var bgRT = bgGO.AddComponent<RectTransform>();
            bgRT.anchorMin = new Vector2(1, 0);
            bgRT.anchorMax = new Vector2(1, 0);
            bgRT.pivot = new Vector2(1, 0);
            bgRT.sizeDelta = new Vector2(210, 30 + activeIndices.Count * 26);
            bgRT.anchoredPosition = new Vector2(-10, 10);
            bgGO.AddComponent<Image>().color = new Color(0, 0, 0, 0.8f);

            // Text (following same pattern as HUDText in SceneGenerator)
            towerPanel = new GameObject("TowerSelectionText");
            towerPanel.transform.SetParent(canvas.transform, false);
            var tmp = towerPanel.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = 18;
            tmp.alignment = TextAlignmentOptions.TopLeft;
            tmp.color = Color.white;
            var r = towerPanel.GetComponent<RectTransform>();
            r.anchorMin = new Vector2(1, 0);
            r.anchorMax = new Vector2(1, 0);
            r.pivot = new Vector2(1, 0);
            r.sizeDelta = new Vector2(200, 24 + activeIndices.Count * 26);
            r.anchoredPosition = new Vector2(-15, 17);

            towerPanel.SetActive(true);
        }

        public void StartPlacement(string towerType)
        {
            if (IsPlacing) CancelPlacement();

            SelectedTowerType = towerType;
            int index = System.Array.IndexOf(towerTypeNames, towerType);
            if (index < 0 || index >= towerPrefabs.Length) return;

            previewTower = Instantiate(towerPrefabs[index]);
            Collider col = previewTower.GetComponent<Collider>();
            if (col != null) col.enabled = false;

            // Disable TowerController so preview tower doesn't shoot
            var controller = previewTower.GetComponent<TowerController>();
            if (controller != null) controller.enabled = false;

            previewTower.SetActive(false);
            previewPropertyBlock = new MaterialPropertyBlock();
            ApplyPreviewTint(Color.green);
            IsPlacing = true;
            if (gridCellVisual != null) gridCellVisual.SetActive(true);
            Debug.Log($"1={towerType} — move mouse, press B to build, Right-click to cancel");
        }

        public void CancelPlacement()
        {
            if (previewTower != null)
                Destroy(previewTower);
            previewTower = null;
            IsPlacing = false;
            SelectedTowerType = null;
            if (gridCellVisual != null) gridCellVisual.SetActive(false);
        }

        public void ConfirmPlacement()
        {
            if (!IsPlacing || !isValidPlacement || previewTower == null) return;
            int cost = GetTowerBuildCost(System.Array.IndexOf(towerTypeNames, SelectedTowerType));
            if (!Economy.EconomyManager.Instance.SpendGold(cost)) return;

            Vector3 pos = previewTower.transform.position;
            Quaternion rot = Quaternion.identity;

            Destroy(previewTower);

            int index = System.Array.IndexOf(towerTypeNames, SelectedTowerType);
            GameObject towerObj = Instantiate(towerPrefabs[index], pos, rot);
            towerObj.tag = "Tower";

            var towerBase = towerObj.GetComponent<TowerBase>();
            if (towerBase != null)
            {
                towerBase.Initialize(SelectedTowerType, towerBase.Config);
                towerBase.OnPlaced();
            }

            Debug.Log($"BUILT {SelectedTowerType} at ({pos.x:F1}, {pos.z:F1})");

            // 通知成就系统（追踪 BuildAllTowerTypes）
            var achMgr = Core.AchievementManager.Instance;
            if (achMgr != null) achMgr.OnTowerBuilt(SelectedTowerType);

            IsPlacing = false;
            SelectedTowerType = null;
            if (gridCellVisual != null) gridCellVisual.SetActive(false);
        }

        private void Update()
        {
            HandleKeyboardShortcuts();

            bool pointerOverUI = InputService.IsPointerOverUI();

            if (!IsPlacing || previewTower == null)
            {
                if (Input.GetMouseButtonDown(0) && !pointerOverUI)
                    HandleGroundClick();
                return;
            }

            UpdatePreviewPosition();
            if (!pointerOverUI)
                UpdateGridHighlight();

            if (Input.GetMouseButtonDown(1))
                CancelPlacement();
        }

        private void HandleKeyboardShortcuts()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused)
                return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (IsPlacing) CancelPlacement();
                return;
            }

            if (Input.GetKeyDown(KeyCode.Space))
            {
                LevelManager.Instance?.StartNextWave();
                return;
            }

            if (Input.GetKeyDown(KeyCode.Tab))
            {
                if (GameManager.Instance != null)
                    GameManager.Instance.ToggleSpeed();
                return;
            }

            if (Input.GetKeyDown(KeyCode.B))
            {
                if (IsPlacing) ConfirmPlacement();
                return;
            }

            if (towerTypeNames != null && towerTypeNames.Length >= 7)
            {
                int index = -1;
                if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) index = 0;
                else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) index = 1;
                else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) index = 2;
                else if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) index = 3;
                else if (Input.GetKeyDown(KeyCode.Alpha5) || Input.GetKeyDown(KeyCode.Keypad5)) index = 4;
                else if (Input.GetKeyDown(KeyCode.Alpha6) || Input.GetKeyDown(KeyCode.Keypad6)) index = 5;
                else if (Input.GetKeyDown(KeyCode.Alpha7) || Input.GetKeyDown(KeyCode.Keypad7)) index = 6;

                if (index >= 0 && index < towerTypeNames.Length)
                {
                    var levelConfig = LevelManager.Instance?.CurrentLevelConfig;
                    var availableTypes = levelConfig != null ? levelConfig.availableTowerTypes : null;
                    if (availableTypes != null && availableTypes.Length > 0)
                    {
                        bool allowed = false;
                        foreach (var t in availableTypes)
                            if (towerTypeNames[index] == t) { allowed = true; break; }
                        if (!allowed) return;
                    }
                    StartPlacement(towerTypeNames[index]);
                }
            }
        }

        private void HandleGroundClick()
        {
            if (cam == null) return;
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, maxPlaceDistance, groundLayer))
            {
                if (hit.collider.CompareTag("Tower"))
                    return;
                var towers = FindObjectsOfType<TowerBase>();
                foreach (var t in towers)
                    if (t != null) t.Deselect();
            }
        }

        private void UpdatePreviewPosition()
        {
            if (cam == null) return;
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, maxPlaceDistance, groundLayer))
            {
                Vector3 snappedPos = levelManager != null
                    ? levelManager.SnapToGrid(hit.point)
                    : hit.point;
                // Get actual terrain height from raycast hit (supports block terrain)
                snappedPos.y = hit.point.y;

                if (!previewTower.activeSelf)
                    previewTower.SetActive(true);

                previewTower.transform.position = snappedPos;
                previewTower.transform.rotation = Quaternion.identity;

                bool canAfford = EconomyManager.Instance != null &&
                    EconomyManager.Instance.Gold >= GetTowerBuildCost(System.Array.IndexOf(towerTypeNames, SelectedTowerType));

                isValidPlacement = IsValidPlacement(snappedPos) && canAfford;
                ApplyPreviewTint(isValidPlacement ? Color.green : Color.red);
            }
        }

        private bool IsValidPlacement(Vector3 position)
        {
            if (levelManager != null && !levelManager.IsInBuildArea(position))
                return false;

            // Only allow building on high ground (wall tops), not in ground corridors
            if (position.y < 0.8f)
                return false;

            // Check placement surface is flat (for block terrain support)
            if (!IsOnFlatSurface(position))
                return false;

            float radius = 1f;
            if (previewTower != null)
            {
                var tb = previewTower.GetComponent<TowerBase>();
                if (tb != null && tb.Config != null)
                {
                    var stats = tb.Config.GetStats(1);
                    if (stats != null)
                        radius = stats.modelScale;
                }
            }

            // 检测炮塔碰撞：用 OverlapSphere 找"Tower"标签对象，但用格子距离防止相邻格被点击碰撞体阻挡
            Collider[] colliders = Physics.OverlapSphere(position, radius);
            foreach (var col in colliders)
            {
                if (col == null) continue;
                if (!col.CompareTag("Tower")) continue;
                // 排除预览炮塔自身
                if (previewTower != null && col.gameObject == previewTower) continue;

                // 检查实际格子中心距离：CELL=2m，1.5m 阈值允许相邻但禁止同一格
                float gridDist = Vector3.Distance(position, col.transform.position);
                if (gridDist < 1.5f)
                    return false;
            }
            return true;
        }

        /// <summary>Check 5 points around the position to ensure the surface is flat enough for tower placement.</summary>
        private bool IsOnFlatSurface(Vector3 position)
        {
            float sampleDist = 0.8f;
            Vector3[] samplePoints = new Vector3[] {
                position,
                position + new Vector3(sampleDist, 0, 0),
                position - new Vector3(sampleDist, 0, 0),
                position + new Vector3(0, 0, sampleDist),
                position - new Vector3(0, 0, sampleDist)
            };

            float[] heights = new float[5];
            for (int i = 0; i < 5; i++)
            {
                Ray ray = new Ray(samplePoints[i] + Vector3.up * 10, Vector3.down);
                if (Physics.Raycast(ray, out RaycastHit hit, 20f, groundLayer))
                    heights[i] = hit.point.y;
                else
                    return false;
            }

            float maxH = Mathf.Max(heights);
            float minH = Mathf.Min(heights);
            return (maxH - minH) <= 0.15f;
        }

        private void UpdateGridHighlight()
        {
            if (gridCellVisual == null) return;
            if (!IsPlacing || previewTower == null)
            {
                gridCellVisual.SetActive(false);
                return;
            }
            Vector3 pos = previewTower.transform.position;
            float cellSize = levelManager != null ? levelManager.GridCellSize : 2f;
            float half = cellSize / 2f;
            float y = pos.y - 0.01f; // follow terrain surface
            var lr = gridCellVisual.GetComponent<LineRenderer>();
            if (lr != null)
            {
                lr.SetPosition(0, new Vector3(pos.x - half, y, pos.z - half));
                lr.SetPosition(1, new Vector3(pos.x + half, y, pos.z - half));
                lr.SetPosition(2, new Vector3(pos.x + half, y, pos.z + half));
                lr.SetPosition(3, new Vector3(pos.x - half, y, pos.z + half));
                lr.SetPosition(4, new Vector3(pos.x - half, y, pos.z - half));
                bool canAfford = EconomyManager.Instance != null &&
                    EconomyManager.Instance.Gold >= GetTowerBuildCost(System.Array.IndexOf(towerTypeNames, SelectedTowerType));
                lr.startColor = isValidPlacement && canAfford ? validColor : invalidColor;
                lr.endColor = isValidPlacement && canAfford ? validColor : invalidColor;
            }
            gridCellVisual.SetActive(true);
        }

        private void ApplyPreviewTint(Color color)
        {
            if (previewTower == null || previewPropertyBlock == null) return;
            var renderers = previewTower.GetComponentsInChildren<Renderer>();
            foreach (var r in renderers)
            {
                previewPropertyBlock.SetColor(ColorProperty, color);
                r.SetPropertyBlock(previewPropertyBlock);
            }
        }

        /// <summary>从预制体的 TowerConfig 读取建造成本</summary>
        private int GetTowerBuildCost(int index)
        {
            if (index < 0 || index >= towerPrefabs.Length) return 50;
            var tb = towerPrefabs[index]?.GetComponent<TowerBase>();
            return tb != null && tb.Config != null ? tb.Config.buildCost : 50;
        }
    }
}
