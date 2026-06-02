using UnityEngine;
using UnityEngine.UI;
using TowerDefense.Core;

namespace TowerDefense.UI
{
    public class HUD_SpeedControl : MonoBehaviour
    {
        [SerializeField] private Button speedButton;
        [SerializeField] private Text speedText;
        [SerializeField] private string[] speedLabels = { "1x", "2x" };
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color fastColor = Color.yellow;

        private int currentSpeedIndex = 0;

        private void Start()
        {
            if (speedButton == null)
                speedButton = GetComponent<Button>();
            if (speedButton != null)
                speedButton.onClick.AddListener(ToggleSpeed);
            UpdateSpeedDisplay();
        }

        public void ToggleSpeed()
        {
            currentSpeedIndex = (currentSpeedIndex + 1) % speedLabels.Length;
            float speed = currentSpeedIndex == 0 ? 1f : 2f;
            GameManager.Instance?.SetGameSpeed(speed);
            UpdateSpeedDisplay();
        }

        private void UpdateSpeedDisplay()
        {
            if (speedText != null)
            {
                speedText.text = speedLabels[currentSpeedIndex];
                speedText.color = currentSpeedIndex == 0 ? normalColor : fastColor;
            }
        }
    }
}
