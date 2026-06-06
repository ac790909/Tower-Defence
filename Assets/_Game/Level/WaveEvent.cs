using UnityEngine;
using TowerDefense.Enemy;

namespace TowerDefense.Level
{
    /// <summary>
    /// 波次内事件 — 在波次进行中触发特殊效果（增援、Boss 登场、消息提示等）。
    /// 配置在 WaveConfig.events[] 数组中，由 LevelManager 在 SpawnWave 时监测触发。
    /// </summary>
    [System.Serializable]
    public class WaveEvent
    {
        [Header("基本信息")]
        public string eventName = "Reinforcements";

        [Header("触发条件")]
        public EventTrigger trigger = EventTrigger.TimeAfterWaveStart;
        [Tooltip("TimeAfterWaveStart: 秒数 | PercentageOfWaveDead: 0~1 | EnemyCountRemaining: 数量")]
        public float triggerValue = 5f;
        [System.NonSerialized]
        public bool triggered = false; // 运行时标记，防止重复触发

        [Header("事件动作")]
        public EventAction action = EventAction.SpawnReinforcements;

        [Header("增援参数")]
        public EnemyConfig[] reinforcementEnemies;
        public int[] reinforcementCounts;
        public float reinforcementInterval = 0.5f;
        public int[] reinforcementSpawnPoints;

        [Header("消息提示")]
        public string message = "Warning!";
        public Color messageColor = Color.red;
        public float messageDuration = 3f;
    }

    public enum EventTrigger
    {
        TimeAfterWaveStart,     // 波次开始后 X 秒
        PercentageOfWaveDead,   // 消灭 X% 敌人后（0~1）
        EnemyCountRemaining,    // 剩余 X 个敌人时
    }

    public enum EventAction
    {
        SpawnReinforcements,    // 生成增援
        MiniBoss,               // 召唤迷你 Boss
        MessageOnly,            // 只显示消息
        SpeedBoost,             // 所有敌人临时加速
        HealAll,                // 治疗所有存活敌人（恢复 20% HP）
    }
}
