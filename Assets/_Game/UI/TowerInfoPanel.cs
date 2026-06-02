using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TowerDefense.Core;
using TowerDefense.Economy;
using TowerDefense.Level;
using TowerDefense.Tower;

namespace TowerDefense.UI
{
    public class TowerInfoPanel : MonoBehaviour
    {
        [Header("Panel")]
        [SerializeField] private GameObject panelRoot;

        [Header("Info")]
        [SerializeField] private TextMeshProUGUI towerNameText;
        [SerializeField] private TextMeshProUGUI towerLevelText;
        [SerializeField] private TextMeshProUGUI damageText;
        [SerializeField] private TextMeshProUGUI fireRateText;
        [SerializeField] private TextMeshProUGUI rangeText;

        [Header("Buttons")]
        [SerializeField] private Button upgradeButton;
        [SerializeField] private TextMeshProUGUI upgradeCostText;
        [SerializeField] private Button sellButton;
        [SerializeField] private TextMeshProUGUI sellRefundText;
        [SerializeField] private Button closeButton;

        private TowerBase selectedTower;
        private TowerUpgrade towerUpgrade;

        private void Start()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(Hide);
            if (sellButton != null)
                sellButton.onClick.AddListener(OnSell);
            if (upgradeButton != null)
                upgradeButton.onClick.AddListener(OnUpgrade);

            panelRoot.SetActive(false);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<TowerSelectedEvent>(OnTowerSelected);
            EventBus.Subscribe<TowerDeselectedEvent>(OnTowerDeselected);
            EventBus.Subscribe<GoldChangedEvent>(OnGoldChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<TowerSelectedEvent>(OnTowerSelected);
            EventBus.Unsubscribe<TowerDeselectedEvent>(OnTowerDeselected);
            EventBus.Unsubscribe<GoldChangedEvent>(OnGoldChanged);
        }

        private void OnTowerSelected(TowerSelectedEvent e)
        {
            selectedTower = e.Tower.GetComponent<TowerBase>();
            towerUpgrade = e.Tower.GetComponent<TowerUpgrade>();
            if (selectedTower != null)
            {
                ShowTowerInfo();
            }
        }

        private void OnTowerDeselected(TowerDeselectedEvent e)
        {
            Hide();
        }

        private void OnGoldChanged(GoldChangedEvent e)
        {
            if (panelRoot.activeSelf && selectedTower != null)
                RefreshButtons();
        }

        private void ShowTowerInfo()
        {
            if (selectedTower == null) return;

            var stats = selectedTower.GetCurrentStats();
            if (stats == null) return;

            if (towerNameText != null)
                towerNameText.text = selectedTower.Config != null ? selectedTower.Config.towerName : "Tower";
            if (towerLevelText != null)
                towerLevelText.text = $"Level {selectedTower.CurrentLevel}/{selectedTower.MaxLevel}";
            if (damageText != null)
                damageText.text = $"Damage: {stats.damage}";
            if (fireRateText != null)
                fireRateText.text = $"Fire Rate: {stats.fireRate:F1}/s";
            if (rangeText != null)
                rangeText.text = $"Range: {stats.range:F1}";

            RefreshButtons();
            panelRoot.SetActive(true);
        }

        private void RefreshButtons()
        {
            if (selectedTower == null) return;

            bool canUpgrade = selectedTower.CanUpgrade();
            if (upgradeButton != null)
            {
                upgradeButton.interactable = canUpgrade && EconomyManager.Instance.CanAfford(selectedTower.GetUpgradeCost());
            }
            if (upgradeCostText != null)
            {
                upgradeCostText.text = canUpgrade ? $"Upgrade\n{selectedTower.GetUpgradeCost()}G" : "Max Level";
            }

            if (sellRefundText != null)
            {
                sellRefundText.text = $"Sell\n+{selectedTower.GetSellRefund()}G";
            }
        }

        private void OnUpgrade()
        {
            if (towerUpgrade != null)
            {
                towerUpgrade.Upgrade();
                ShowTowerInfo();
                if (Tutorial.TutorialManager.Instance != null)
                    Tutorial.TutorialManager.Instance.OnActionCompleted(TowerDefense.Level.TutorialTriggerType.OnTowerUpgraded);
            }
            else
            {
                Debug.LogWarning("TowerInfoPanel.OnUpgrade: towerUpgrade is null, cannot upgrade tower.");
            }
        }

        private void OnSell()
        {
            if (towerUpgrade != null)
            {
                towerUpgrade.Sell();
                EventBus.Publish(new TowerDeselectedEvent { });
                Hide();
            }
        }

        public void Hide()
        {
            panelRoot.SetActive(false);
            selectedTower = null;
            towerUpgrade = null;
        }
    }
}
