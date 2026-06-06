using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TowerDefense.Core;
using TowerDefense.Economy;
using TowerDefense.Level;
using TowerDefense.Tower;

namespace TowerDefense.UI
{
    public class BuildMenuPanel : MonoBehaviour
    {
        [Header("Panel Settings")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private Transform towerButtonContainer;
        [SerializeField] private GameObject towerButtonPrefab;

        [Header("Preview Info")]
        [SerializeField] private TextMeshProUGUI towerNameText;
        [SerializeField] private TextMeshProUGUI towerDescriptionText;
        [SerializeField] private TextMeshProUGUI towerCostText;
        [SerializeField] private Image towerIconImage;

        [System.Serializable]
        public struct TowerOption
        {
            public string towerType;
            public string towerName;
            public string description;
            public Sprite icon;
            public GameObject towerPrefab;
            public int cost;
        }

        [SerializeField] private TowerOption[] towerOptions;

        private Tower.TowerPlacer towerPlacer;
        private List<GameObject> buttonList = new List<GameObject>();
        private List<int> buttonToOptionIndex = new List<int>();

        private void Start()
        {
            towerPlacer = FindObjectOfType<Tower.TowerPlacer>();
            InitializeButtons();
            panelRoot.SetActive(false);

            Debug.Log($"[BuildMenu] Start() complete: {buttonList.Count} buttons created, Gold={EconomyManager.Instance?.Gold ?? -1}, EconomyExists={EconomyManager.Instance != null}");

            // Re-wire close button to use Hide() directly (backup for serialized onClick)
            var closeBtn = panelRoot?.transform.Find("CloseBtn")?.GetComponent<Button>();
            if (closeBtn != null)
            {
                closeBtn.onClick.RemoveAllListeners();
                closeBtn.onClick.AddListener(Hide);
            }
            else
            {
                Debug.LogWarning("[BuildMenu] Could not find CloseBtn under panelRoot — close may not work");
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<GoldChangedEvent>(OnGoldChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<GoldChangedEvent>(OnGoldChanged);
        }

        private void OnGoldChanged(GoldChangedEvent e)
        {
            if (panelRoot.activeSelf)
                RefreshButtonStates();
        }

        private void InitializeButtons()
        {
            // Clear existing buttons
            foreach (var btn in buttonList)
                Destroy(btn);
            buttonList.Clear();
            buttonToOptionIndex.Clear();

            // Get available tower types from current level config (filtering)
            var levelConfig = LevelManager.Instance?.CurrentLevelConfig;
            var availableTypes = levelConfig != null ? levelConfig.availableTowerTypes : null;

            Debug.Log($"BuildMenuPanel: {towerOptions.Length} tower options defined in scene, {availableTypes?.Length ?? 0} types allowed by level config");

            for (int i = 0; i < towerOptions.Length; i++)
            {
                var option = towerOptions[i];

                // Skip towers not available in this level
                if (availableTypes != null && availableTypes.Length > 0)
                {
                    bool allowed = false;
                    foreach (var t in availableTypes)
                    {
                        if (option.towerType == t) { allowed = true; break; }
                    }
                    if (!allowed) continue;
                }

                GameObject btnObj = Instantiate(towerButtonPrefab, towerButtonContainer);
                if (btnObj == null)
                {
                    Debug.LogError($"BuildMenuPanel: Failed to instantiate button at index {i} (towerButtonPrefab={(towerButtonPrefab != null ? towerButtonPrefab.name : "null")}, container={towerButtonContainer})");
                    continue;
                }
                btnObj.SetActive(true); // template is inactive; activate the clone
                int index = i;

                var button = btnObj.GetComponent<Button>();
                if (button != null)
                    button.onClick.AddListener(() => OnTowerSelected(option, index));

                var text = btnObj.GetComponentInChildren<TextMeshProUGUI>();
                if (text != null)
                    text.text = $"{option.towerName}\n{option.cost}G";

                var icon = btnObj.transform.Find("Icon")?.GetComponent<Image>();
                if (icon != null && option.icon != null)
                    icon.sprite = option.icon;

                buttonList.Add(btnObj);
                buttonToOptionIndex.Add(i);
            }

            // Apply affordability state immediately (buttons may be gray/affordable from frame 1)
            RefreshButtonStates();
        }

        private void Update()
        {
            // Allow Escape to close the build menu
            if (panelRoot != null && panelRoot.activeSelf && Input.GetKeyDown(KeyCode.Escape))
            {
                Hide();
            }
        }

        public void Show()
        {
            if (panelRoot == null) { Debug.LogError("BuildMenuPanel: panelRoot is null!"); return; }
            panelRoot.SetActive(true);
            RefreshButtonStates();
        }

        public bool IsOpen()
        {
            return panelRoot != null && panelRoot.activeSelf;
        }

        public void Hide()
        {
            if (panelRoot == null) { Debug.LogError("BuildMenuPanel: panelRoot is null!"); return; }
            panelRoot.SetActive(false);
        }

        private void RefreshButtonStates()
        {
            var eco = EconomyManager.Instance;
            if (eco == null)
            {
                Debug.LogWarning("[BuildMenu] RefreshButtonStates: EconomyManager.Instance is null!");
                return;
            }
            int gold = eco.Gold;
            for (int i = 0; i < buttonList.Count; i++)
            {
                var button = buttonList[i].GetComponent<Button>();
                if (button == null) continue;

                int optionIndex = buttonToOptionIndex[i];
                int cost = GetTowerCost(optionIndex);
                bool canAfford = gold >= cost;
                button.interactable = canAfford;

                // Update button text
                var text = buttonList[i].GetComponentInChildren<TextMeshProUGUI>();
                if (text != null)
                {
                    string towerName = towerOptions[optionIndex].towerName;
                    text.text = $"{towerName}\n{cost}G";
                }
            }
        }

        /// <summary>从 TowerConfig 读取建造成本</summary>
        private int GetTowerCost(int index)
        {
            if (index < 0 || index >= towerOptions.Length) return 50;
            var prefab = towerOptions[index].towerPrefab;
            if (prefab == null) return towerOptions[index].cost;
            var tb = prefab.GetComponent<TowerBase>();
            return tb != null && tb.Config != null ? tb.Config.buildCost : towerOptions[index].cost;
        }

        private void OnTowerSelected(TowerOption option, int index)
        {
            int cost = GetTowerCost(index);
            if (!EconomyManager.Instance.CanAfford(cost)) return;

            ShowTowerPreview(option, index);
            towerPlacer?.StartPlacement(option.towerType);
            Hide();
        }

        private void ShowTowerPreview(TowerOption option, int index)
        {
            if (towerNameText != null)
                towerNameText.text = option.towerName;
            if (towerDescriptionText != null)
                towerDescriptionText.text = option.description;
            if (towerCostText != null)
                towerCostText.text = $"价格: {GetTowerCost(index)}G";
            if (towerIconImage != null && option.icon != null)
                towerIconImage.sprite = option.icon;
        }
    }
}
