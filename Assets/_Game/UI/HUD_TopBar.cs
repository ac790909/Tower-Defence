using UnityEngine;
using TMPro;
using TowerDefense.Core;
using TowerDefense.Level;

namespace TowerDefense.UI
{
    /// <summary>
    /// HUD 顶部状态栏 — 显示当前难度、特殊规则、无尽模式标识。
    /// 锚定在 Canvas 顶部全宽条，自动轮询更新。
    /// </summary>
    public class HUD_TopBar : MonoBehaviour
    {
        private TextMeshProUGUI label;

        private void Awake()
        {
            label = GetComponent<TextMeshProUGUI>();
            if (label == null)
                label = gameObject.AddComponent<TextMeshProUGUI>();
            label.fontSize = 14;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.raycastTarget = false;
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
            // 触发刷新
            Refresh();
        }

        private void Update()
        {
            // 每帧轮询刷新（可靠且简单）
            Refresh();
        }

        private string lastText = "";
        private void Refresh()
        {
            string text = BuildText();
            if (text != lastText)
            {
                lastText = text;
                label.text = text;
            }
        }

        private string BuildText()
        {
            string result = "";

            // 1. 难度
            var gm = GameManager.Instance;
            if (gm != null)
            {
                switch (gm.CurrentDifficulty)
                {
                    case GameDifficulty.Easy:
                        result += "<color=#40CC60>▼ EASY</color>";
                        break;
                    case GameDifficulty.Normal:
                        result += "<color=#4090F0>▶ NORMAL</color>";
                        break;
                    case GameDifficulty.Hard:
                        result += "<color=#E05050>▲ HARD</color>";
                        break;
                }
            }

            // 2. 无尽模式标识（监听 WaveChangedEvent 中 TotalWaves == int.MaxValue）
            // 通过 label 颜色变化间接识别
            if (IsEndless)
            {
                if (result.Length > 0) result += "  ";
                result += "<color=#FFDD44>∞ ENDLESS</color>";
            }

            return result.Length > 0 ? "  " + result : "";
        }

        private bool _cachedEndless = false;
        private bool IsEndless
        {
            get
            {
                var lm = LevelManager.Instance;
                if (lm == null) return _cachedEndless;
                // TotalWaves == int.MaxValue 是无尽模式标识
                if (lm.TotalWaves == int.MaxValue)
                    _cachedEndless = true;
                return _cachedEndless;
            }
        }
    }
}
