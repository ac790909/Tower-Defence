using UnityEngine;
using UnityEngine.UI;
using TowerDefense.Camera;

namespace TowerDefense.UI
{
    /// <summary>
    /// 摄像机视角切换按钮 — 固定在 V 键，点击按钮也可切换。
    /// </summary>
    public class HUD_CameraToggle : MonoBehaviour
    {
        private Text label;
        private CameraController camCtrl;

        private void Awake()
        {
            label = transform.Find("Label")?.GetComponent<Text>();
            if (label == null) label = GetComponentInChildren<Text>();
        }

        private void Start()
        {
            camCtrl = FindObjectOfType<CameraController>();
            if (camCtrl == null)
            {
                enabled = false;
                return;
            }

            var btn = GetComponent<Button>();
            if (btn != null)
                btn.onClick.AddListener(Toggle);

            UpdateLabel();
        }

        private void Update()
        {
            // 按 V 键更新标签（CameraController 内部已处理逻辑）
            if (Input.GetKeyDown(KeyCode.V))
                UpdateLabel();
        }

        private void Toggle()
        {
            if (camCtrl != null)
                camCtrl.IsFree = !camCtrl.IsFree;
            UpdateLabel();
        }

        private void UpdateLabel()
        {
            if (label != null && camCtrl != null)
                label.text = camCtrl.IsFree ? "自" : "固";
        }
    }
}
