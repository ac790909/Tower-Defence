using System.Text;
using UnityEngine;
using TMPro;
using TowerDefense.Core;
using TowerDefense.Level;

namespace TowerDefense.UI
{
    /// <summary>
    /// 波次预览 — 在 StartWaveBtn 附近显示下一波的敌人概要。
    /// 波次活跃时隐藏，结束后重新显示。
    /// </summary>
    public class HUD_WavePreview : MonoBehaviour
    {
        private TextMeshProUGUI label;

        private void Awake()
        {
            label = GetComponent<TextMeshProUGUI>();
            if (label == null)
            {
                label = gameObject.AddComponent<TextMeshProUGUI>();
                label.fontSize = 14;
                label.fontStyle = FontStyles.Normal;
                label.alignment = TextAlignmentOptions.Midline;
                label.color = new Color(0.75f, 0.75f, 0.85f);
                label.raycastTarget = false;
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<WaveCompletedEvent>(OnWaveCompleted);
            EventBus.Subscribe<WaveChangedEvent>(OnWaveChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<WaveCompletedEvent>(OnWaveCompleted);
            EventBus.Unsubscribe<WaveChangedEvent>(OnWaveChanged);
        }

        private void OnWaveCompleted(WaveCompletedEvent e)
        {
            Refresh();
        }

        private void OnWaveChanged(WaveChangedEvent e)
        {
            // 仅在波次结束时刷新（TotalWaves 变化）
            Refresh();
        }

        private void Update()
        {
            // 定期刷新确保展示最新
            if (Time.frameCount % 30 == 0)
                Refresh();
        }

        private void Refresh()
        {
            var lm = LevelManager.Instance;
            if (lm == null || lm.CurrentLevelConfig == null) return;

            // 波次活跃中不显示预览
            int currentWave = lm.CurrentWaveIndex; // 0-based
            int totalWaves = lm.TotalWaves;

            // 通过私有字段无法直接判断 isWaveActive，用 CurrentWaveIndex + TotalWaves 判断
            // 如果当前波次索引 < 总波次 - 1，说明还有下一波
            int nextWaveIdx = currentWave + 1;
            if (nextWaveIdx >= totalWaves) return; // 没有下一波

            var waves = lm.CurrentLevelConfig.waves;
            if (waves == null || nextWaveIdx >= waves.Length) return;

            var wave = waves[nextWaveIdx];
            if (wave == null || wave.enemyGroups == null || wave.enemyGroups.Length == 0)
            {
                label.text = "";
                return;
            }

            // 构建预览文本
            var sb = new StringBuilder();
            sb.Append("下一波: ");
            for (int i = 0; i < wave.enemyGroups.Length && i < 4; i++)
            {
                var g = wave.enemyGroups[i];
                if (g.enemyConfig == null) continue;
                if (i > 0) sb.Append(" + ");
                string name = g.enemyConfig.displayName;
                if (string.IsNullOrEmpty(name)) name = g.enemyConfig.enemyName;
                sb.Append($"{g.count}x {name}");
            }
            if (wave.enemyGroups.Length > 4)
                sb.Append(" ...");

            label.text = sb.ToString();
        }
    }
}
