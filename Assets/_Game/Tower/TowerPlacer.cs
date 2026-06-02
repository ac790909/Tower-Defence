using UnityEngine;
using UnityEngine.EventSystems;
using TowerDefense.Core;
using TowerDefense.UI;
using TowerDefense.Level;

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

        private Vector3 rightClickStartPosition;

        public bool IsPlacing { get; private set; } = false;
        public string SelectedTowerType { get; private set; }

        private void Start()
        {
            cam = UnityEngine.Camera.main;
            levelManager = Level.LevelManager.Instance;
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

            previewTower.SetActive(false);
            previewPropertyBlock = new MaterialPropertyBlock();
            ApplyPreviewTint(Color.green);
            IsPlacing = true;
        }

        public void CancelPlacement()
        {
            if (previewTower != null)
                Destroy(previewTower);
            previewTower = null;
            IsPlacing = false;
            SelectedTowerType = null;
        }

        private void Update()
        {
            HandleKeyboardShortcuts();

            // Block clicks on UI elements
            bool pointerOverUI = InputService.IsPointerOverUI();

            if (!IsPlacing || previewTower == null)
            {
                // Handle ground click to deselect tower
                if (Input.GetMouseButtonDown(0) && !pointerOverUI)
                {
                    HandleGroundClick();
                }
                return;
            }

            UpdatePreviewPosition();

            if (Input.GetMouseButtonDown(0) && isValidPlacement && !pointerOverUI)
            {
                PlaceTower();
            }
            if (Input.GetMouseButtonDown(1))
            {
                rightClickStartPosition = Input.mousePosition;
            }
            if (Input.GetMouseButtonUp(1))
            {
                float dragDistance = Vector3.Distance(Input.mousePosition, rightClickStartPosition);
                if (dragDistance < 5f)
                {
                    CancelPlacement();
                }
            }
        }

        /// <summary>Handle keyboard shortcuts for build menu, tower selection, wave control.</summary>
        /// <remarks>
        /// TODO: Migrate game-wide shortcuts (Space, Tab, B) to InputService or a dedicated InputHandler.
        /// TowerPlacer should only own Escape (cancel placement) and 1-4 (tower quick-select).
        /// </remarks>
        private void HandleKeyboardShortcuts()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Paused)
                return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                // Close build menu if open
                var buildPanel = Object.FindObjectOfType<BuildMenuPanel>(true);
                if (buildPanel != null && buildPanel.IsOpen())
                {
                    buildPanel.Hide();
                    return;
                }
                if (IsPlacing) CancelPlacement();
                return;
            }

            // TODO: Move wave-start shortcut to InputService / GameManager
            if (Input.GetKeyDown(KeyCode.Space))
            {
                LevelManager.Instance?.StartNextWave();
                return;
            }

            // TODO: Move speed-toggle shortcut to InputService / GameManager
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                if (GameManager.Instance != null)
                    GameManager.Instance.ToggleSpeed();
                return;
            }

            // Toggle build menu on B
            if (Input.GetKeyDown(KeyCode.B))
            {
                var panel = Object.FindObjectOfType<BuildMenuPanel>(true);
                if (panel != null)
                {
                    if (panel.IsOpen())
                    {
                        panel.Hide();
                    }
                    else
                    {
                        if (IsPlacing) CancelPlacement();
                        panel.Show();
                    }
                }
                return;
            }

            // Tower quick-select: 1=Arrow, 2=Cannon, 3=Magic, 4=Sniper
            if (!IsPlacing && towerTypeNames != null && towerTypeNames.Length >= 4)
            {
                int index = -1;
                if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) index = 0;
                else if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) index = 1;
                else if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) index = 2;
                else if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) index = 3;

                if (index >= 0 && index < towerTypeNames.Length)
                {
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
                // If the player clicked a tower, let OnMouseDown handle selection
                if (hit.collider.CompareTag("Tower"))
                    return;

                // Clicked on ground — deselect any selected tower
                var towers = FindObjectsOfType<TowerBase>();
                foreach (var t in towers)
                {
                    if (t != null) t.Deselect();
                }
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
                snappedPos.y = hit.point.y;

                if (!previewTower.activeSelf)
                    previewTower.SetActive(true);

                previewTower.transform.position = snappedPos;

                isValidPlacement = IsValidPlacement(snappedPos);
                ApplyPreviewTint(isValidPlacement ? Color.green : Color.red);
            }
        }

        private bool IsValidPlacement(Vector3 position)
        {
            if (levelManager != null && !levelManager.IsInBuildArea(position))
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

            Collider[] colliders = Physics.OverlapSphere(position, radius, obstacleLayer);
            return colliders.Length == 0;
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

        private void PlaceTower()
        {
            int cost = Economy.EconomyManager.Instance.GetTowerCost(SelectedTowerType);
            if (!Economy.EconomyManager.Instance.SpendGold(cost)) return;

            Vector3 pos = previewTower.transform.position;
            Quaternion rot = previewTower.transform.rotation;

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

            EventBus.Publish(new TowerPlacedEvent { Tower = towerObj, Cost = cost });

            IsPlacing = false;
            SelectedTowerType = null;
        }
    }
}
