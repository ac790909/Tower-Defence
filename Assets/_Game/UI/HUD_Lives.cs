using UnityEngine;
using TowerDefense.Core;
using TMPro;

namespace TowerDefense.UI
{
    public class HUD_Lives : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI livesText;
        [SerializeField] private string prefix = "Lives: ";
        [SerializeField] private GameObject livesIcon;

        private void Awake()
        {
            if (livesText == null)
                livesText = GetComponent<TextMeshProUGUI>();
            if (livesText != null)
                livesText.text = "Lives: 20";
        }

        private void Start()
        {
            UpdateDisplay(Economy.EconomyManager.Instance?.Lives ?? 0);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<LivesChangedEvent>(OnLivesChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<LivesChangedEvent>(OnLivesChanged);
        }

        private void OnLivesChanged(LivesChangedEvent e)
        {
            UpdateDisplay(e.CurrentLives);
        }

        private void UpdateDisplay(int lives)
        {
            if (livesText != null)
            {
                livesText.text = $"{prefix}{lives}";
                livesText.color = lives <= 5 ? Color.red : Color.white;
            }
        }
    }
}
