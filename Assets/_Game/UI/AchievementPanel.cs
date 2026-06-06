using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TowerDefense.Core;
using TowerDefense.Economy;
using TowerDefense.Level;
using System.Collections.Generic;

namespace TowerDefense.UI
{
    /// <summary>
    /// 成就画廊面板。
    /// 纯代码构建，可从暂停菜单打开。
    /// </summary>
    public class AchievementPanel : MonoBehaviour
    {
        private GameObject panelRoot;
        private TextMeshProUGUI[] achievementLabels;
        private CanvasGroup group;

        // ─── 颜色主题 ───
        static readonly Color COL_PANEL = new Color(0.14f, 0.17f, 0.28f, 0.95f);
        static readonly Color COL_ACH_LOCKED = new Color(0.30f, 0.30f, 0.35f);
        static readonly Color COL_ACH_UNLOCKED = new Color(0.20f, 0.50f, 0.25f);
        static readonly Color COL_BUTTON = new Color(0.30f, 0.33f, 0.50f);
        static readonly Color COL_TITLE = Color.white;
        static readonly Color COL_LABEL = new Color(0.65f, 0.68f, 0.80f);

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            gameObject.SetActive(false); // 初始隐藏（兼容旧场景已保存数据）
        }

        /// <summary>
        /// 构建 UI（需手动调用一次）
        /// </summary>
        public void Build()
        {
            var root = GetComponent<RectTransform>();

            // ── 半透明背景（点击关闭） ──
            var bg = new GameObject("Overlay", typeof(Image));
            bg.transform.SetParent(root, false);
            bg.GetComponent<RectTransform>().anchorMin = Vector2.zero;
            bg.GetComponent<RectTransform>().anchorMax = Vector2.one;
            bg.GetComponent<RectTransform>().sizeDelta = Vector2.zero;
            bg.GetComponent<Image>().color = new Color(0, 0, 0, 0.6f);
            var bgBtn = bg.AddComponent<Button>();
            bgBtn.onClick.AddListener(() => Hide());

            // ── 主面板 ──
            panelRoot = new GameObject("PanelRoot", typeof(Image));
            panelRoot.transform.SetParent(root, false);
            var pr = panelRoot.GetComponent<RectTransform>();
            pr.anchorMin = new Vector2(0.15f, 0.05f);
            pr.anchorMax = new Vector2(0.85f, 0.95f);
            pr.sizeDelta = Vector2.zero;
            pr.anchoredPosition = Vector2.zero;
            panelRoot.GetComponent<Image>().color = COL_PANEL;

            // ── 关闭按钮 ──
            eBtnTxt("CloseBtn", panelRoot.transform, 0.88f, 0.89f, 0.97f, 0.96f,
                COL_BUTTON, "关闭", 16, Color.white, () => Hide());

            // ── 标题 ──
            eTxt("Title", panelRoot.transform, 0.03f, 0.88f, 0.70f, 0.97f,
                "成就", 30, FontStyles.Bold, COL_TITLE, TextAlignmentOptions.MidlineLeft);

            // ── 成就列表 ──
            eTxt("AchLabel", panelRoot.transform, 0.03f, 0.83f, 0.97f, 0.87f,
                "成就", 18, FontStyles.Bold, COL_LABEL, TextAlignmentOptions.MidlineLeft);

            float achY = 0.78f;
            float achH = 0.10f;
            float achGap = 0.005f;
            var achMgr = AchievementManager.Instance;
            int achCount = achMgr != null && achMgr.achievements != null ? achMgr.achievements.Length : 6;
            achievementLabels = new TextMeshProUGUI[achCount];

            for (int i = 0; i < achCount; i++)
            {
                float yb = achY - i * (achH + achGap);
                var bgAch = eImg("AchBg" + i, panelRoot.transform, 0.03f, yb, 0.97f, yb + achH, COL_ACH_LOCKED);
                achievementLabels[i] = eTxt("Ach" + i, bgAch.transform, 0.03f, 0, 0.97f, 1,
                    "...", 14, FontStyles.Normal, Color.white, TextAlignmentOptions.MidlineLeft);
                achievementLabels[i].raycastTarget = false;
            }

            // ── 底部提示 ──
            eTxt("Hint", panelRoot.transform, 0.03f, 0.02f, 0.97f, 0.06f,
                "完成关卡获得星星来解锁成就。",
                13, FontStyles.Normal, COL_LABEL, TextAlignmentOptions.MidlineLeft);

            RefreshAchievements();

            // ← 初始隐藏，避免场景编辑器遮挡 →
            gameObject.SetActive(false);
        }

        void RefreshAchievements()
        {
            var achMgr = AchievementManager.Instance;
            if (achMgr == null || achievementLabels == null) return;

            string[] defaultNames = {
                "No Damage Clear", "Kill 100 Enemies", "Kill 500 Enemies",
                "Three Star All", "Earn 1000 Gold", "Build All Towers"
            };

            for (int i = 0; i < achievementLabels.Length && i < defaultNames.Length; i++)
            {
                bool unlocked = false;
                string name = defaultNames[i];

                if (achMgr.achievements != null && i < achMgr.achievements.Length && achMgr.achievements[i] != null)
                {
                    var ach = achMgr.achievements[i];
                    name = ach.achievementName;
                    unlocked = ach.currentValue > 0;
                }

                achievementLabels[i].text = unlocked
                    ? $"<color=#AAFFAA>★</color> {name}"
                    : $"<color=#666666>☆</color> {name}";

                var bg = achievementLabels[i].transform.parent?.GetComponent<Image>();
                if (bg != null)
                    bg.color = unlocked ? COL_ACH_UNLOCKED : COL_ACH_LOCKED;
            }
        }

        public void Show()
        {
            gameObject.SetActive(true);
            RefreshAchievements();
            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;
        }

        public void Hide()
        {
            gameObject.SetActive(false);
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
        }

        // ─── Helpers ───

        Image eImg(string n, Transform p, float x1, float y1, float x2, float y2, Color c)
        {
            var g = new GameObject(n, typeof(Image));
            g.transform.SetParent(p, false);
            var r = g.GetComponent<RectTransform>();
            r.anchorMin = new Vector2(x1, y1);
            r.anchorMax = new Vector2(x2, y2);
            r.sizeDelta = Vector2.zero;
            r.anchoredPosition = Vector2.zero;
            g.GetComponent<Image>().color = c;
            return g.GetComponent<Image>();
        }

        TextMeshProUGUI eTxt(string n, Transform p, float x1, float y1, float x2, float y2,
            string t, int sz, FontStyles fs, Color c, TextAlignmentOptions a)
        {
            var g = new GameObject(n, typeof(TextMeshProUGUI));
            g.transform.SetParent(p, false);
            var r = g.GetComponent<RectTransform>();
            r.anchorMin = new Vector2(x1, y1);
            r.anchorMax = new Vector2(x2, y2);
            r.sizeDelta = Vector2.zero;
            r.anchoredPosition = Vector2.zero;
            var tmp = g.GetComponent<TextMeshProUGUI>();
            tmp.text = t;
            tmp.fontSize = sz;
            tmp.fontStyle = fs;
            tmp.color = c;
            tmp.alignment = a;
            tmp.raycastTarget = false;
            return tmp;
        }

        Button eBtnTxt(string n, Transform p, float x1, float y1, float x2, float y2,
            Color bgColor, string text, int fontSize, Color textColor,
            UnityEngine.Events.UnityAction cb)
        {
            var g = new GameObject(n, typeof(Image), typeof(Button));
            g.transform.SetParent(p, false);
            var r = g.GetComponent<RectTransform>();
            r.anchorMin = new Vector2(x1, y1);
            r.anchorMax = new Vector2(x2, y2);
            r.sizeDelta = Vector2.zero;
            r.anchoredPosition = Vector2.zero;
            g.GetComponent<Image>().color = bgColor;
            var btn = g.GetComponent<Button>();
            btn.onClick.AddListener(cb);

            var txt = new GameObject("Lbl", typeof(TextMeshProUGUI));
            txt.transform.SetParent(g.transform, false);
            var tr = txt.GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.sizeDelta = Vector2.zero;
            tr.anchoredPosition = Vector2.zero;
            var tmp = txt.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = textColor;
            tmp.alignment = TextAlignmentOptions.Midline;
            tmp.raycastTarget = false;
            return btn;
        }
    }
}
