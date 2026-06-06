using UnityEngine;
using UnityEngine.UI;

namespace TowerDefense.UI
{
    /// <summary>
    /// 敌人血条 — ScreenSpace UI，挂在 GameHUD Canvas 上。
    /// 每帧将敌人头顶坐标投射到屏幕位置。
    /// 颜色：绿色 >60% → 黄色 30-60% → 红色 <30%
    /// </summary>
    public class EnemyHealthBar : MonoBehaviour
    {
        [SerializeField] private Vector2 barSize = new Vector2(60, 8);
        [SerializeField] private float verticalOffset = 3f;

        private Enemy.EnemyBase enemy;
        private RectTransform barRT;
        private Image fillImage;
        private Canvas hudCanvas;

        private void Awake()
        {
            enemy = GetComponent<Enemy.EnemyBase>();
        }

        private void OnEnable()
        {
            if (enemy == null) enemy = GetComponent<Enemy.EnemyBase>();
            BuildBar();
        }

        private void OnDisable()
        {
            if (barRT != null)
                DestroyImmediate(barRT.gameObject);
            barRT = null;
            fillImage = null;
        }

        private void BuildBar()
        {
            if (barRT != null) return;

            hudCanvas = GameObject.Find("GameHUD")?.GetComponent<Canvas>();
            if (hudCanvas == null) return;

            var go = new GameObject("HP_Bar", typeof(Image));
            go.transform.SetParent(hudCanvas.transform, false);
            barRT = go.GetComponent<RectTransform>();
            barRT.sizeDelta = barSize;
            barRT.pivot = new Vector2(0.5f, 0.5f);
            barRT.anchorMin = Vector2.zero;
            barRT.anchorMax = Vector2.zero;

            var bg = go.GetComponent<Image>();
            bg.color = new Color(0.12f, 0.12f, 0.12f, 0.85f);
            bg.type = Image.Type.Filled;
            bg.fillMethod = Image.FillMethod.Horizontal;
            bg.fillOrigin = 0;
            bg.fillAmount = 1f;
            bg.raycastTarget = false;
            fillImage = bg;
        }

        private void LateUpdate()
        {
            if (enemy == null || enemy.IsDead)
            {
                if (barRT != null)
                    DestroyImmediate(barRT.gameObject);
                barRT = null;
                fillImage = null;
                return;
            }

            if (barRT == null || fillImage == null || hudCanvas == null)
                return;

            // 敌人头顶世界坐标 → 屏幕坐标
            Vector3 headPos = enemy.transform.position + Vector3.up * verticalOffset;
            Vector3 screenPos = UnityEngine.Camera.main.WorldToScreenPoint(headPos);

            // 在摄像机后方时隐藏
            if (screenPos.z < 0)
            {
                barRT.gameObject.SetActive(false);
                return;
            }
            barRT.gameObject.SetActive(true);

            // 设置屏幕位置
            barRT.position = screenPos;

            // 更新血量
            if (enemy.Config != null)
            {
                float pct = Mathf.Clamp01((float)enemy.CurrentHealth / enemy.Config.baseMaxHealth);
                fillImage.fillAmount = pct;
                fillImage.color = pct > 0.6f ? Color.green :
                                  pct > 0.3f ? new Color(1f, 0.8f, 0f) :
                                  Color.red;
            }
        }
    }
}
