using System.Collections;
using UnityEngine;
using TMPro;
using TowerDefense.Core;
using TowerDefense.Economy;

namespace TowerDefense.UI
{
    /// <summary>
    /// 波次完成结算通知 — 显示利息、被动收入、波次奖励明细。
    /// 显示 3 秒后自动消失。
    /// </summary>
    public class HUD_WaveComplete : MonoBehaviour
    {
        private TextMeshProUGUI label;
        private CanvasGroup group;
        private Coroutine activeCoroutine;
        private float displayTimer = 0f;

        private void Awake()
        {
            label = GetComponent<TextMeshProUGUI>();
            if (label == null)
            {
                label = gameObject.AddComponent<TextMeshProUGUI>();
                label.fontSize = 22;
                label.fontStyle = FontStyles.Bold;
                label.alignment = TextAlignmentOptions.Midline;
                label.color = new Color(0.7f, 0.9f, 0.7f);
                label.raycastTarget = false;
            }

            group = GetComponent<CanvasGroup>();
            if (group == null)
                group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<WaveCompletedEvent>(OnWaveComplete);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<WaveCompletedEvent>(OnWaveComplete);
            if (activeCoroutine != null)
                StopCoroutine(activeCoroutine);
        }

        private void OnWaveComplete(WaveCompletedEvent e)
        {
            if (activeCoroutine != null)
                StopCoroutine(activeCoroutine);
            activeCoroutine = StartCoroutine(ShowCompletion(e.WaveNumber));
        }

        private IEnumerator ShowCompletion(int waveNumber)
        {
            var eco = EconomyManager.Instance;
            int interest = eco != null ? eco.LastInterestEarned : 0;
            int passive = eco != null ? eco.LastPassiveIncome : 0;
            int bonus = eco != null ? eco.LastWaveBonus : 0;

            // 构建消息
            string msg = $"<color=#FFFFFF>第 {waveNumber} 波完成！</color>\n";
            string details = "";
            if (interest > 0) details += $"利息 +{interest}   ";
            if (passive > 0) details += $"被动 +{passive}   ";
            if (bonus > 0) details += $"奖金 +{bonus}";
            if (details.Length > 0)
                msg += $"<color=#AAFFAA>{details}</color>";

            label.text = msg;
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

            // 保持 3 秒
            yield return new WaitForSecondsRealtime(3f);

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
