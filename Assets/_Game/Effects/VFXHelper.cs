using UnityEngine;

namespace TowerDefense.Effects
{
    /// <summary>
    /// 通用的特效工具类 — 在指定位置播放一次性的 VFX 预制体。
    /// </summary>
    public static class VFXHelper
    {
        /// <summary>加载并播放一个特效（自动销毁）</summary>
        public static void Play(string assetPath, Vector3 position, float duration = 2f, float scale = 1f)
        {
#if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab != null)
            {
                var go = Object.Instantiate(prefab, position, Quaternion.identity);
                go.transform.localScale = Vector3.one * scale;
                Object.Destroy(go, duration);
            }
#endif
        }

        /// <summary>在炮塔位置播放升级/建造特效</summary>
        public static void PlayAtTower(GameObject tower, string assetPath, float yOffset = 0f, float duration = 2f, float scale = 1f)
        {
            Vector3 pos = tower.transform.position + Vector3.up * yOffset;
            Play(assetPath, pos, duration, scale);
        }
    }
}
