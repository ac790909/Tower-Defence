using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense.Enemy
{
    /// <summary>
    /// 敌人配置数据库 — 通过名称或 Archetype 查找 EnemyConfig。
    /// 作为全局查找表使用，由 GameBootstrap 或 ConfigGenerator 填充。
    /// </summary>
    [CreateAssetMenu(fileName = "EnemyDatabase", menuName = "Tower Defense/Enemy/Enemy Database")]
    public class EnemyDatabase : ScriptableObject
    {
        private static EnemyDatabase _instance;
        public static EnemyDatabase Instance => _instance;

        [SerializeField] private EnemyConfig[] entries;

        private Dictionary<EnemyArchetype, EnemyConfig> archetypeCache;
        private Dictionary<string, EnemyConfig> nameCache;

        public EnemyConfig[] Entries => entries;

        private void OnEnable()
        {
            if (_instance == null) _instance = this;
            BuildCache();
        }

        /// <summary>
        /// 运行时或编辑器初始化时设置实例引用
        /// </summary>
        public static void SetInstance(EnemyDatabase db)
        {
            _instance = db;
        }

        public void BuildCache()
        {
            archetypeCache = new Dictionary<EnemyArchetype, EnemyConfig>();
            nameCache = new Dictionary<string, EnemyConfig>();

            if (entries == null) return;

            foreach (var entry in entries)
            {
                if (entry != null)
                {
                    if (!archetypeCache.ContainsKey(entry.archetype))
                        archetypeCache[entry.archetype] = entry;
                    if (!nameCache.ContainsKey(entry.enemyName))
                        nameCache[entry.enemyName] = entry;
                }
            }
        }

        public EnemyConfig GetByArchetype(EnemyArchetype archetype)
            => archetypeCache != null && archetypeCache.TryGetValue(archetype, out var config) ? config : null;

        public EnemyConfig GetByName(string name)
            => nameCache != null && nameCache.TryGetValue(name, out var config) ? config : null;

#if UNITY_EDITOR
        public void EditorSetEntries(EnemyConfig[] newEntries)
        {
            entries = newEntries;
            BuildCache();
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }
}
