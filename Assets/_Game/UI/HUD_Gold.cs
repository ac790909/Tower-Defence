using System.Collections;
using UnityEngine;
using TowerDefense.Core;
using TMPro;

namespace TowerDefense.UI
{
    public class HUD_Gold : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI goldText;
        [SerializeField] private string prefix = "Gold: ";
        [SerializeField] private float animationDuration = 0.3f;

        private int displayGold = 0;
        private Coroutine goldAnimation;

        private void Awake()
        {
            if (goldText == null)
                goldText = GetComponent<TextMeshProUGUI>();
            if (goldText != null)
                goldText.text = "Gold: 0";
        }

        private void Start()
        {
            UpdateDisplay(Economy.EconomyManager.Instance?.Gold ?? 0);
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
            // Stop any in-progress animation before starting a new one
            if (goldAnimation != null)
                StopCoroutine(goldAnimation);
            goldAnimation = StartCoroutine(AnimateGoldChange(e.CurrentGold));
        }

        private IEnumerator AnimateGoldChange(int targetGold)
        {
            int startGold = displayGold;
            float elapsed = 0f;
            while (elapsed < animationDuration)
            {
                displayGold = Mathf.RoundToInt(Mathf.Lerp(startGold, targetGold, elapsed / animationDuration));
                UpdateDisplay(displayGold);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            displayGold = targetGold;
            UpdateDisplay(displayGold);
            goldAnimation = null;
        }

        private void UpdateDisplay(int amount)
        {
            if (goldText != null)
                goldText.text = $"{prefix}{amount}";
        }
    }
}
