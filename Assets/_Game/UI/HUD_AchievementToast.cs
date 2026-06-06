using System.Collections;
using UnityEngine;
using TMPro;
using TowerDefense.Core;

namespace TowerDefense.UI
{
    /// <summary>
    /// 成就解锁弹出提示 — 屏幕右上角滑入显示 "🏆 Achievement Unlocked: XXX"
    /// </summary>
    public class HUD_AchievementToast : MonoBehaviour
    {
        private TextMeshProUGUI label;
        private CanvasGroup group;
        private RectTransform rect;
        private Coroutine activeCoroutine;

        // Slide animation offset
        private float hiddenX = 350f;
        private float visibleX = -20f;

        private void Awake()
        {
            label = GetComponent<TextMeshProUGUI>();
            if (label == null)
            {
                label = gameObject.AddComponent<TextMeshProUGUI>();
                label.fontSize = 18;
                label.fontStyle = FontStyles.Bold;
                label.alignment = TextAlignmentOptions.MidlineRight;
                label.color = new Color(1f, 0.85f, 0.2f);
                label.raycastTarget = false;
            }

            group = GetComponent<CanvasGroup>();
            if (group == null)
                group = gameObject.AddComponent<CanvasGroup>();

            rect = GetComponent<RectTransform>();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<AchievementUnlockedEvent>(OnAchievementUnlocked);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<AchievementUnlockedEvent>(OnAchievementUnlocked);
            if (activeCoroutine != null)
                StopCoroutine(activeCoroutine);
        }

        private void OnAchievementUnlocked(AchievementUnlockedEvent e)
        {
            if (activeCoroutine != null)
                StopCoroutine(activeCoroutine);
            activeCoroutine = StartCoroutine(ShowToast(e.Name));
        }

        private IEnumerator ShowToast(string achievementName)
        {
            label.text = $"<color=#FFDD44>★ 成就解锁:</color>  {achievementName}";
            group.alpha = 1f;

            // 初始位置（右侧隐藏）
            Vector2 startPos = new Vector2(hiddenX, rect.anchoredPosition.y);
            Vector2 endPos = new Vector2(visibleX, rect.anchoredPosition.y);
            rect.anchoredPosition = startPos;

            // 滑入
            float slideIn = 0.4f;
            float elapsed = 0f;
            while (elapsed < slideIn)
            {
                elapsed += Time.unscaledDeltaTime;
                rect.anchoredPosition = Vector2.Lerp(startPos, endPos, elapsed / slideIn);
                yield return null;
            }
            rect.anchoredPosition = endPos;

            // 保持 4 秒
            yield return new WaitForSecondsRealtime(4f);

            // 淡出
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

            // 复位位置
            rect.anchoredPosition = startPos;
        }
    }
}
