using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TowerDefense.Tutorial
{
    public class TutorialOverlay : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject overlayPanel;
        [SerializeField] private Image highlightMask;
        [SerializeField] private Image arrowImage;
        [SerializeField] private TextMeshProUGUI instructionText;
        [SerializeField] private CanvasGroup textGroup;
        [SerializeField] private CanvasGroup overlayGroup;

        [Header("Settings")]
        [SerializeField] private float fadeTime = 0.3f;
        [SerializeField] private Color overlayColor = new Color(0, 0, 0, 0.5f);

        private Coroutine currentFade;
        private Coroutine pulseArrowRoutine;

        private void Start()
        {
            if (overlayPanel != null) overlayPanel.SetActive(false);
            if (arrowImage != null) arrowImage.gameObject.SetActive(false);
            if (textGroup != null) textGroup.alpha = 0;
            if (overlayGroup != null) overlayGroup.alpha = 0;
        }

        public void ShowInstruction(string text, Vector3 arrowDirection, string highlightTag)
        {
            gameObject.SetActive(true);

            if (overlayPanel != null)
            {
                overlayPanel.SetActive(true);
                if (currentFade != null)
                    StopCoroutine(currentFade);
                currentFade = StartCoroutine(FadeIn());
            }

            if (instructionText != null)
            {
                instructionText.text = text;
            }

            if (arrowImage != null)
            {
                arrowImage.gameObject.SetActive(true);
                arrowImage.rectTransform.rotation = Quaternion.LookRotation(Vector3.forward, arrowDirection);
                StopPulseArrow();
                pulseArrowRoutine = StartCoroutine(PulseArrow());
            }

            if (!string.IsNullOrEmpty(highlightTag))
            {
                HighlightTarget(highlightTag);
            }
        }

        private void StopPulseArrow()
        {
            if (pulseArrowRoutine != null)
            {
                StopCoroutine(pulseArrowRoutine);
                pulseArrowRoutine = null;
            }
        }

        private IEnumerator FadeIn()
        {
            if (overlayGroup != null)
            {
                float elapsed = 0f;
                while (elapsed < fadeTime)
                {
                    overlayGroup.alpha = Mathf.Lerp(0, 1, elapsed / fadeTime);
                    elapsed += Time.deltaTime;
                    yield return null;
                }
                overlayGroup.alpha = 1;
            }

            if (textGroup != null)
            {
                float elapsed = 0f;
                while (elapsed < fadeTime)
                {
                    textGroup.alpha = Mathf.Lerp(0, 1, elapsed / fadeTime);
                    elapsed += Time.deltaTime;
                    yield return null;
                }
                textGroup.alpha = 1;
            }

            currentFade = null;
        }

        private IEnumerator PulseArrow()
        {
            if (arrowImage == null) yield break;

            while (true)
            {
                float pulse = Mathf.Sin(Time.time * 4f) * 0.3f + 0.7f;
                if (arrowImage != null)
                    arrowImage.rectTransform.localScale = Vector3.one * pulse;
                yield return null;
            }
        }

        private void HighlightTarget(string tag)
        {
            GameObject target = GameObject.FindGameObjectWithTag(tag);
            if (target == null)
            {
                Debug.LogWarning($"[TutorialOverlay] HighlightTarget: no GameObject found with tag \"{tag}\"");
                return;
            }

            if (highlightMask == null)
            {
                Debug.LogWarning("[TutorialOverlay] HighlightTarget: highlightMask is not assigned");
                return;
            }

            RectTransform targetRect = target.GetComponent<RectTransform>();
            if (targetRect == null)
            {
                Debug.LogWarning($"[TutorialOverlay] HighlightTarget: target \"{target.name}\" (tag: {tag}) has no RectTransform, 3D object highlighting is not supported.");
                return;
            }

            highlightMask.rectTransform.position = targetRect.position;
            highlightMask.rectTransform.sizeDelta = targetRect.sizeDelta * 1.2f;
            highlightMask.gameObject.SetActive(true);
        }

        public void HideInstruction()
        {
            StopPulseArrow();
            if (arrowImage != null)
                arrowImage.gameObject.SetActive(false);
            if (instructionText != null)
                instructionText.text = "";
            if (highlightMask != null)
                highlightMask.gameObject.SetActive(false);
        }

        public void HideAll()
        {
            StopPulseArrow();
            HideInstruction();
            if (overlayPanel != null)
                StartCoroutine(FadeOutAndHide());
            else
                gameObject.SetActive(false);
        }

        private IEnumerator FadeOutAndHide()
        {
            if (overlayGroup != null)
            {
                float elapsed = 0f;
                while (elapsed < fadeTime)
                {
                    overlayGroup.alpha = Mathf.Lerp(1, 0, elapsed / fadeTime);
                    elapsed += Time.deltaTime;
                    yield return null;
                }
                overlayGroup.alpha = 0;
            }

            if (overlayPanel != null)
                overlayPanel.SetActive(false);
            gameObject.SetActive(false);
        }
    }
}
