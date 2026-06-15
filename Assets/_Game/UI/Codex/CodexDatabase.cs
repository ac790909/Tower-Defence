using UnityEngine;
using TowerDefense.Tower;
using TowerDefense.Enemy;
using System.Collections.Generic;
using System.Text;

namespace TowerDefense.UI.Codex
{
    /// <summary>
    /// 图鉴数据库 — ScriptableObject，在场景生成时填充。
    /// </summary>
    [CreateAssetMenu(fileName = "CodexDatabase", menuName = "Tower Defense/UI/Codex Database")]
    public class CodexDatabase : ScriptableObject
    {
        public TowerConfig[] towerConfigs;
        public EnemyConfig[] enemyConfigs;

        public CodexEntry[] BuildTowerEntries()
        {
            if (towerConfigs == null) return new CodexEntry[0];
            var list = new List<CodexEntry>();
            foreach (var cfg in towerConfigs)
                if (cfg != null) list.Add(CodexEntry.FromTower(cfg));
            return list.ToArray();
        }

        public CodexEntry[] BuildEnemyEntries()
        {
            if (enemyConfigs == null) return new CodexEntry[0];
            var list = new List<CodexEntry>();
            foreach (var cfg in enemyConfigs)
                if (cfg != null) list.Add(CodexEntry.FromEnemy(cfg));
            return list.ToArray();
        }
    }

    /// <summary>图鉴条目数据结构</summary>
    [System.Serializable]
    public class CodexEntry
    {
        public string id;
        public string name;
        public string description;
        public string stats;
        public string counters;
        public EnemyArchetype archetype;
        public GameObject modelPrefab;
        public TowerConfig towerConfig;
        public EnemyConfig enemyConfig;
        public string towerType;

        public bool IsTower => towerConfig != null;
        public bool IsEnemy => enemyConfig != null;

        public static CodexEntry FromTower(TowerConfig cfg)
        {
            return new CodexEntry
            {
                id = cfg.towerType,
                name = cfg.towerName ?? cfg.towerType,
                description = cfg.description,
                towerType = cfg.towerType,
                towerConfig = cfg,
                modelPrefab = cfg.modelPrefab,
                stats = BuildTowerStats(cfg),
                counters = "| " + BuildTowerCounters(cfg),
            };
        }

        public static CodexEntry FromEnemy(EnemyConfig cfg)
        {
            // 构建护甲字符串（支持 Flags 多选）
            string armorStr = "";
            if (cfg.armorTypes == ArmorType.None) armorStr = "无";
            else
            {
                if ((cfg.armorTypes & ArmorType.Light) != 0) armorStr += "轻甲 ";
                if ((cfg.armorTypes & ArmorType.Heavy) != 0) armorStr += "重甲 ";
                if ((cfg.armorTypes & ArmorType.Fortified) != 0) armorStr += "城甲 ";
                if ((cfg.armorTypes & ArmorType.Shield) != 0) armorStr += "护盾 ";
                if ((cfg.armorTypes & ArmorType.Air) != 0) armorStr += "飞行 ";
                armorStr = armorStr.TrimEnd();
            }

            return new CodexEntry
            {
                id = cfg.enemyName,
                name = string.IsNullOrEmpty(cfg.displayName) ? cfg.enemyName : cfg.displayName,
                description = cfg.description,
                archetype = cfg.archetype,
                enemyConfig = cfg,
                modelPrefab = cfg.modelPrefab,
                stats = $"HP: {cfg.baseMaxHealth}  速度: {cfg.baseMoveSpeed:F1}\n" +
                        $"护甲: {armorStr}  {(cfg.isFlying ? "[飞行]" : "[地面]")}\n" +
                        $"奖励: {cfg.goldReward}G  伤害: {cfg.damageToBase}",
                counters = "",
            };
        }

        private static string BuildTowerStats(TowerConfig cfg)
        {
            var s = cfg.GetStats(1);
            if (s == null) return "";
            return $"伤害: {s.damage}  攻速: {s.fireRate:F1}/s  射程: {s.range:F1}m\n" +
                   $"{(s.splashDamage ? $"溅射: {s.splashRadius}m  " : "")}" +
                   $"{(s.slowEffect ? $"减速: {s.slowAmount * 100:F0}%  " : "")}" +
                   $"{(s.pierce ? $"穿透: {s.maxPierceCount}  " : "")}" +
                   $"{(cfg.canAttackAir ? "[对空]" : "[不对空]")}";
        }

        private static string BuildTowerCounters(TowerConfig cfg)
        {
            var sb = new System.Text.StringBuilder();
            if (cfg.canAttackAir) sb.Append("[对空] ");
            if (cfg.upgradeTree != null)
            {
                foreach (var lvl in cfg.upgradeTree)
                {
                    if (lvl.branches != null)
                    {
                        foreach (var b in lvl.branches)
                        {
                            if ((b.counterAbility & CounterAbility.RevealStealth) != 0) sb.Append("[反隐] ");
                            if ((b.counterAbility & CounterAbility.ArmorPierce) != 0) sb.Append("[破甲] ");
                            if ((b.counterAbility & CounterAbility.AntiHeal) != 0) sb.Append("[禁疗] ");
                            if ((b.counterAbility & CounterAbility.EnableAir) != 0) sb.Append("[解锁对空] ");
                        }
                    }
                }
            }
            return sb.ToString().TrimEnd();
        }
    }
}
