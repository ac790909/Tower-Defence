using UnityEngine;
using TowerDefense.Core;
using TMPro;

namespace TowerDefense.UI
{
    public class HUD_WaveInfo : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI waveText;
        [SerializeField] private TextMeshProUGUI waveTitleText;
        [SerializeField] private GameObject waveAlertPanel;

        private void Awake()
        {
            if (waveText == null)
                waveText = GetComponent<TextMeshProUGUI>();
            if (waveText != null)
                waveText.text = "Wave 0/0";
        }

        private void Start()
        {
            UpdateDisplay(0, 0);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<WaveChangedEvent>(OnWaveChanged);
            EventBus.Subscribe<WaveStartedEvent>(OnWaveStarted);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<WaveChangedEvent>(OnWaveChanged);
            EventBus.Unsubscribe<WaveStartedEvent>(OnWaveStarted);
        }

        private void OnWaveChanged(WaveChangedEvent e)
        {
            UpdateDisplay(e.CurrentWave, e.TotalWaves);
        }

        private void OnWaveStarted(WaveStartedEvent e)
        {
            if (waveAlertPanel != null)
            {
                waveAlertPanel.SetActive(true);
                if (waveTitleText != null)
                    waveTitleText.text = $"Wave {e.WaveNumber}";
                CancelInvoke(nameof(HideWaveAlert));
                Invoke(nameof(HideWaveAlert), 2f);
            }
        }

        private void HideWaveAlert()
        {
            if (waveAlertPanel != null)
                waveAlertPanel.SetActive(false);
        }

        private void UpdateDisplay(int current, int total)
        {
            if (waveText != null)
                waveText.text = $"Wave {current}/{total}";
        }
    }
}
