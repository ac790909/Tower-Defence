using UnityEngine;
using TowerDefense.Core;
using TMPro;

namespace TowerDefense.UI
{
    public class HUD_WaveInfo : MonoBehaviour
    {
        private TextMeshProUGUI waveText;

        private void Awake()
        {
            if (waveText == null)
                waveText = GetComponent<TextMeshProUGUI>();
            if (waveText != null)
                waveText.text = "波次 0/0";
        }

        private void OnEnable()
        {
            EventBus.Subscribe<WaveChangedEvent>(OnWaveChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<WaveChangedEvent>(OnWaveChanged);
        }

        private void OnWaveChanged(WaveChangedEvent e)
        {
            if (waveText != null)
                waveText.text = $"波次 {e.CurrentWave}/{e.TotalWaves}";
        }
    }
}
