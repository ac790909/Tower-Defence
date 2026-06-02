using UnityEngine;

namespace TowerDefense.Tower
{
    public class TowerRangeIndicator : MonoBehaviour
    {
        [SerializeField] private TowerBase towerBase;
        [SerializeField] private LineRenderer lineRenderer;
        [SerializeField] private int segments = 64;
        [SerializeField] private Color validColor = new Color(0, 1, 0, 0.3f);
        [SerializeField] private Color invalidColor = new Color(1, 0, 0, 0.3f);

        private Material lineMaterial;

        private void Start()
        {
            if (towerBase == null)
                towerBase = GetComponent<TowerBase>();
            if (lineRenderer == null)
                lineRenderer = GetComponent<LineRenderer>();
            if (lineRenderer == null)
                lineRenderer = gameObject.AddComponent<LineRenderer>();

            SetupLineRenderer();
        }

        private void SetupLineRenderer()
        {
            lineMaterial = new Material(Shader.Find("Sprites/Default"));
            lineRenderer.loop = true;
            lineRenderer.startWidth = 0.05f;
            lineRenderer.endWidth = 0.05f;
            lineRenderer.material = lineMaterial;
            lineRenderer.positionCount = segments;
        }

        public void ShowRange(float range, bool isValid)
        {
            Color color = isValid ? validColor : invalidColor;
            color.a = 0.3f;
            lineRenderer.startColor = color;
            lineRenderer.endColor = color;

            DrawCircle(range);
            lineRenderer.enabled = true;
        }

        public void HideRange()
        {
            if (lineRenderer != null)
                lineRenderer.enabled = false;
        }

        private void DrawCircle(float radius)
        {
            float angleStep = 360f / segments;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * angleStep * Mathf.Deg2Rad;
                Vector3 pos = transform.position + new Vector3(Mathf.Cos(angle) * radius, 0.1f, Mathf.Sin(angle) * radius);
                lineRenderer.SetPosition(i, pos);
            }
        }

        private void OnDestroy()
        {
            if (lineMaterial != null)
                Destroy(lineMaterial);
        }
    }
}
