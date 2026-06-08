using UnityEngine;

namespace TowerDefense.UI.Codex
{
    public class CodexPreview : MonoBehaviour
    {
        public int rtWidth = 400;
        public int rtHeight = 400;

        private UnityEngine.Camera previewCam;
        private RenderTexture rt;
        private GameObject previewObject;
        private GameObject platformObject;
        private Vector3 previewCenter = new Vector3(0, -20, 0);
        private Quaternion camRotation;

        public void Initialize()
        {
            rt = new RenderTexture(rtWidth, rtHeight, 16, RenderTextureFormat.ARGB32);
            rt.Create();

            // 正交相机（固定宽高预览，由 ShowEntry 自动适配位置）
            var camGO = new GameObject("CodexPreviewCam");
            camGO.transform.SetParent(transform);
            camGO.transform.position = previewCenter + new Vector3(0, 0, -5);
            camGO.transform.LookAt(previewCenter);
            camRotation = camGO.transform.rotation;
            previewCam = camGO.AddComponent<UnityEngine.Camera>();
            previewCam.clearFlags = CameraClearFlags.SolidColor;
            previewCam.backgroundColor = new Color(0.08f, 0.08f, 0.15f, 1f);
            previewCam.orthographic = true;
            previewCam.orthographicSize = 3f;
            previewCam.targetTexture = rt;
            previewCam.cullingMask = 1 << 8;
            previewCam.nearClipPlane = 0.1f;
            previewCam.farClipPlane = 30f;

            // 主光：与相机同方向（降低强度避免场景主光叠加过曝）
            var lightGO = new GameObject("CodexPreviewLight");
            lightGO.transform.SetParent(transform);
            lightGO.transform.rotation = camRotation;
            var l = lightGO.AddComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 0.5f;
        }

        public RenderTexture RenderTexture => rt;

        public void ShowEntry(CodexEntry entry)
        {
            Cleanup();
            if (entry == null || entry.modelPrefab == null) return;

            var go = Instantiate(entry.modelPrefab, previewCenter, Quaternion.identity);
            SetLayerRecursive(go, 8);

            // 原始缩放公式
            float scale = 1.5f;
            if (entry.IsEnemy && entry.enemyConfig != null)
            {
                float s = entry.enemyConfig.modelScale.magnitude;
                scale = s > 2f ? 2.5f / s : 1.5f;
                scale = Mathf.Clamp(scale, 0.8f, 2.5f);
            }
            go.transform.localScale = Vector3.one * scale;
            go.transform.rotation = Quaternion.Euler(0, 180, 0);
            previewObject = go;

            // ── 测量包围盒，适配相机 ──
            Bounds totalBounds = new Bounds(go.transform.position, Vector3.zero);
            bool hasBounds = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (!hasBounds) { totalBounds = r.bounds; hasBounds = true; }
                else totalBounds.Encapsulate(r.bounds);
            }

            float footY = previewCenter.y;
            if (hasBounds)
            {
                float modelHeight = totalBounds.size.y;
                float margin = 1.5f;

                // 设置正交尺寸：模型高度 + 边距
                previewCam.orthographicSize = Mathf.Max(modelHeight * 0.5f + margin, 0.5f);

                // 垂直居中：模型包围盒中心对齐 previewCenter
                float centerOffset = previewCenter.y - totalBounds.center.y;
                go.transform.position += new Vector3(0, centerOffset, 0);
                footY = totalBounds.min.y + centerOffset;
            }

            // 底座（飞行敌人不显示）
            if (entry.IsEnemy && entry.enemyConfig != null && !entry.enemyConfig.isFlying)
            {
                platformObject = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                platformObject.transform.position = new Vector3(previewCenter.x, footY - 0.05f, previewCenter.z);
                platformObject.transform.localScale = new Vector3(2f, 0.05f, 2f);
                SetLayerRecursive(platformObject, 8);
                DestroyImmediate(platformObject.GetComponent<Collider>());
                platformObject.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("Standard")) { color = new Color(0.15f, 0.15f, 0.2f) };
            }
        }

        private void Cleanup()
        {
            if (previewObject != null) Destroy(previewObject);
            if (platformObject != null) Destroy(platformObject);
            previewObject = null;
            platformObject = null;
        }

        private void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
                SetLayerRecursive(child.gameObject, layer);
        }

        private void OnDestroy()
        {
            Cleanup();
            if (rt != null) { rt.Release(); Destroy(rt); }
        }
    }
}
