using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TowerDefense.Core;

namespace TowerDefense.UI
{
    public class HUD_SpeedControl : MonoBehaviour
    {
        private TextMeshProUGUI speedLabel;
        private int currentSpeedIndex = 0;
        private string[] speedLabels = { "1x", "2x", "5x" };

        private void Start()
        {
            // Re-wire button (serialized lambdas don't survive scene save)
            var btn = GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(ToggleSpeed);
            }

            // Find the TMP label child
            var labelGO = transform.Find("Label");
            if (labelGO != null)
                speedLabel = labelGO.GetComponent<TextMeshProUGUI>();

            UpdateSpeedDisplay();
        }

        public void ToggleSpeed()
        {
            currentSpeedIndex = (currentSpeedIndex + 1) % speedLabels.Length;
            float speed = float.Parse(speedLabels[currentSpeedIndex].Replace("x", ""));
            GameManager.Instance?.SetGameSpeed(speed);
            UpdateSpeedDisplay();
        }

        private void UpdateSpeedDisplay()
        {
            if (speedLabel != null)
            {
                speedLabel.text = speedLabels[currentSpeedIndex];
                speedLabel.color = currentSpeedIndex switch
                {
                    0 => Color.white,
                    1 => Color.yellow,
                    _ => new Color(1f, 0.3f, 0.3f), // red = 5x
                };
            }
        }
    }
}
