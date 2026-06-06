using System.Collections;
using UnityEngine;
using TMPro;
using TowerDefense.Core;

namespace TowerDefense.UI
{
    /// <summary>
    /// 波次内事件消息弹出 — 监听 WaveMessageEvent 在屏幕中央显示大号文字。
    /// 带渐入渐出效果，根据 Duration 自动消失。
    /// </summary>
    public class HUD_WaveMessage : MonoBehaviour
    {
        private TextMeshProUGUI label;
        private CanvasGroup group;
        private Coroutine activeCoroutine;

        private void Awake()
        {
            label = GetComponent<TextMeshProUGUI>();
            if (label == null)
            {
                label = gameObject.AddComponent<TextMeshProUGUI>();
                label.fontSize = 36;
                label.fontStyle = FontStyles.Bold;
                label.alignment = TextAlignmentOptions.Midline;
                label.color = new Color(1f, 0.85f, 0.2f); // 金色
                label.raycastTarget = false;
            }

            group = GetComponent<CanvasGroup>();
            if (group == null)
                group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<WaveMessageEvent>(OnMessage);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<WaveMessageEvent>(OnMessage);
            if (activeCoroutine != null)
                StopCoroutine(activeCoroutine);
        }

        private void OnMessage(WaveMessageEvent e)
        {
            if (activeCoroutine != null)
                StopCoroutine(activeCoroutine);
            activeCoroutine = StartCoroutine(ShowMessage(e.Message, e.Duration));
        }

        private IEnumerator ShowMessage(string text, float duration)
        {
            label.text = text;
            group.alpha = 0f;

            // 渐入
            float fadeIn = 0.3f;
            float elapsed = 0f;
            while (elapsed < fadeIn)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(0f, 1f, elapsed / fadeIn);
                yield return null;
            }
            group.alpha = 1f;

            // 保持显示
            yield return new WaitForSecondsRealtime(duration);

            // 渐出
            float fadeOut = 0.5f;
            elapsed = 0f;
            while (elapsed < fadeOut)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(1f, 0f, elapsed / fadeOut);
                yield return null;
            }
            group.alpha = 0f;
            label.text = "";
        }
    }
}
