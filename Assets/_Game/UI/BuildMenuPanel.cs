using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TowerDefense.Core;
using TowerDefense.Economy;
using TowerDefense.Level;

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
        }

        public void Show()
        {
            panelRoot.SetActive(true);
            RefreshButtonStates();
            Tutorial.TutorialManager.Instance?.OnBuildMenuOpened();
        }

        public bool IsOpen()
        {
            return panelRoot != null && panelRoot.activeSelf;
        }

        public void Hide()
        {
            panelRoot.SetActive(false);
        }

        private void RefreshButtonStates()
        {
            for (int i = 0; i < buttonList.Count; i++)
            {
                var button = buttonList[i].GetComponent<Button>();
                if (button == null) continue;

                int optionIndex = buttonToOptionIndex[i];
                int cost = GetTowerCost(optionIndex);
                button.interactable = EconomyManager.Instance.CanAfford(cost);
            }
        }

        private int GetTowerCost(int index)
        {
            var costConfig = EconomyManager.Instance?.CostConfig;
            if (costConfig != null)
                return costConfig.GetTowerCost(towerOptions[index].towerType);
            return towerOptions[index].cost;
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
                towerCostText.text = $"Cost: {GetTowerCost(index)}G";
            if (towerIconImage != null && option.icon != null)
                towerIconImage.sprite = option.icon;
        }
    }
}
