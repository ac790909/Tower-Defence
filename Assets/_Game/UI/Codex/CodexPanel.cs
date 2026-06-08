using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections.Generic;

namespace TowerDefense.UI.Codex
{
    public class CodexPanel : MonoBehaviour
    {
        [SerializeField] private CodexDatabase database;

        private CodexEntry[] towerEntries;
        private CodexEntry[] enemyEntries;
        private CodexEntry currentEntry;
        private bool isShowingTowers = true;
        private GameObject panelRoot;
        private CodexDemoController demo;
        private CodexPreview preview;

        private TextMeshProUGUI titleText;
        private TextMeshProUGUI nameText;
        private TextMeshProUGUI descText;
        private TextMeshProUGUI statsText;
        private TextMeshProUGUI countersText;
        private RawImage previewImage;
        private Button attackBtn;
        private Transform listContent;
        private Button towerTabBtn;
        private Button enemyTabBtn;

        private List<GameObject> entryButtons = new List<GameObject>();
        private TMP_FontAsset font;

        private void Awake()
        {
            // 不查找字体，直接用 TMPro 默认
            demo = GetComponent<CodexDemoController>();
            if (demo == null) demo = FindObjectOfType<CodexDemoController>();
        }

        public void Show()
        {
            if (panelRoot == null) BuildUI();
            LoadEntries();
            panelRoot.SetActive(true);
            ShowTab(true);
        }

        public void Hide() { if (panelRoot != null) panelRoot.SetActive(false); }
        public bool IsVisible => panelRoot != null && panelRoot.activeSelf;

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1))
            {
                if (demo != null && demo.IsPlaying) { demo.StopDemo(); if (!IsVisible) Show(); return; }
                if (IsVisible) Hide(); else Show();
            }
        }

        private void LoadEntries()
        {
            if (database != null) { towerEntries = database.BuildTowerEntries(); enemyEntries = database.BuildEnemyEntries(); }
            else { towerEntries = new CodexEntry[0]; enemyEntries = new CodexEntry[0]; }
        }

        private void BuildUI()
        {
            var canvas = GetComponent<Canvas>();
            if (canvas == null)
            {
                canvas = gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                gameObject.AddComponent<CanvasScaler>();
                gameObject.AddComponent<GraphicRaycaster>();
                canvas.sortingOrder = 99;
            }

            panelRoot = new GameObject("CodexPanelUI");
            panelRoot.transform.SetParent(transform, false);
            var rootRT = panelRoot.AddComponent<RectTransform>();
            rootRT.anchorMin = Vector2.zero; rootRT.anchorMax = Vector2.one; rootRT.sizeDelta = Vector2.zero;
            panelRoot.AddComponent<Image>().color = new Color(0.06f, 0.06f, 0.15f, 0.95f);

            // 关闭按钮（在 VFX_Codex 场景中返回主菜单）
            CreateButton(panelRoot.transform, "CloseBtn", "X", 22,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -30), new Vector2(50, 50),
                new Color(0.3f, 0.3f, 0.4f), OnCloseButton);

            // 标题
            titleText = MakeLabel(panelRoot.transform, "Title", "图鉴", 24, FontStyles.Bold, Color.white,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -22), new Vector2(300, 36));

            // ── 左侧参数 ──
            float lx = 0.02f, lw = 0.30f;
            float ly1 = 0.06f, ly2 = 0.88f;
            float ty1 = ly2 + 0.02f, th = 0.055f, tw = lw / 2f;

            // 标签
            towerTabBtn = CreateButton(panelRoot.transform, "TowerTab", "炮塔", 16,
                new Vector2(lx, ty1), new Vector2(lx + tw, ty1 + th),
                new Color(0.25f, 0.35f, 0.55f), () => ShowTab(true));
            enemyTabBtn = CreateButton(panelRoot.transform, "EnemyTab", "敌人", 16,
                new Vector2(lx + tw, ty1), new Vector2(lx + 2 * tw, ty1 + th),
                new Color(0.35f, 0.25f, 0.45f), () => ShowTab(false));

            // 列表面板
            listContent = MakePanel(panelRoot.transform, "ListPanel",
                new Vector2(lx, ly1), new Vector2(lx + lw, ly2),
                new Color(0.1f, 0.1f, 0.2f, 0.7f));

            // ── 右侧 ──
            float rx = lx + lw + 0.02f, rw = 0.66f, rx2 = rx + rw;
            float iy1 = ly1, iy2 = ly2;
            float ph = 0.574f, py1 = iy2 - ph;

            // 预览
            var pp = MakePanel(panelRoot.transform, "PreviewPanel",
                new Vector2(rx, py1), new Vector2(rx2, iy2),
                new Color(0.05f, 0.05f, 0.12f, 0.9f));
            var pi = new GameObject("PreviewImage").AddComponent<RawImage>();
            pi.transform.SetParent(pp, false);
            var pir = pi.GetComponent<RectTransform>();
            pir.anchorMin = Vector2.zero; pir.anchorMax = Vector2.one; pir.sizeDelta = Vector2.zero;
            previewImage = pi;

            // 详情
            var ip = MakePanel(panelRoot.transform, "InfoPanel",
                new Vector2(rx, iy1), new Vector2(rx2, py1 - 0.01f),
                new Color(0.08f, 0.08f, 0.15f, 0.85f));

            nameText = MakeLabel(ip, "Name", "", 20, FontStyles.Bold, new Color(0.9f, 0.9f, 1f),
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(15, -8), new Vector2(-30, 24));
            descText = MakeLabel(ip, "Desc", "", 12, FontStyles.Normal, new Color(0.65f, 0.68f, 0.85f),
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(15, -36), new Vector2(-30, 28));
            countersText = MakeLabel(ip, "Counters", "", 12, FontStyles.Normal, new Color(0.5f, 0.8f, 0.5f),
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(15, -64), new Vector2(-30, 28));
            statsText = MakeLabel(ip, "Stats", "", 13, FontStyles.Normal, new Color(0.8f, 0.8f, 0.9f),
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(15, -96), new Vector2(-30, 65));

            // 演示按钮
            float by = iy1 + 0.02f, bh = 0.08f, bw = 0.30f;
            attackBtn = CreateButton(ip, "AttackDemo", "Attack Show", 14,
                new Vector2(rx + 0.01f, by), new Vector2(rx + bw, by + bh),
                new Color(0.2f, 0.45f, 0.7f), OnAttackDemo);

            panelRoot.SetActive(false);
        }

        public void ShowTab(bool showTowers)
        {
            isShowingTowers = showTowers;
            var entries = showTowers ? towerEntries : enemyEntries;

            if (towerTabBtn != null) towerTabBtn.GetComponent<Image>().color = showTowers
                ? new Color(0.35f, 0.5f, 0.75f) : new Color(0.25f, 0.35f, 0.55f);
            if (enemyTabBtn != null) enemyTabBtn.GetComponent<Image>().color = !showTowers
                ? new Color(0.55f, 0.35f, 0.65f) : new Color(0.35f, 0.25f, 0.45f);

            foreach (var b in entryButtons) Destroy(b);
            entryButtons.Clear();
            ClearDetail();

            if (entries == null || entries.Length == 0) return;

            // 计算位置
            float ly1 = 0.06f, ly2 = 0.88f;
            int total = entries.Length;
            float ph = ly2 - ly1;
            float sh = ph / total;
            float bh = sh * 0.82f;
            float gap = sh * 0.18f;
            float yt = ly2 - gap / 2f;

            for (int i = 0; i < total; i++)
            {
                int idx = i;
                var entry = entries[i];
                float yb = yt - bh;

                var btnGO = new GameObject("E" + i, typeof(Image), typeof(Button));
                btnGO.transform.SetParent(listContent, false);
                var brt = btnGO.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(0.02f, yb);
                brt.anchorMax = new Vector2(0.98f, yt);
                brt.sizeDelta = Vector2.zero;
                brt.anchoredPosition = Vector2.zero;

                var img = btnGO.GetComponent<Image>();
                img.color = new Color(0.2f, 0.22f, 0.32f);
                var btn = btnGO.GetComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(() => SelectEntry(idx));

                var tg = new GameObject("Label", typeof(TextMeshProUGUI));
                tg.transform.SetParent(btnGO.transform, false);
                var tr = tg.GetComponent<RectTransform>();
                tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one;
                tr.sizeDelta = Vector2.zero; tr.anchoredPosition = Vector2.zero;

                var tmp = tg.GetComponent<TextMeshProUGUI>();
                tmp.text = entry.name;
                tmp.fontSize = 15;
                tmp.fontStyle = FontStyles.Bold;
                tmp.color = new Color(0.85f, 0.85f, 0.95f);
                tmp.alignment = TextAlignmentOptions.MidlineLeft;
                tmp.margin = new Vector4(10, 0, 0, 0);
                tmp.raycastTarget = false;

                entryButtons.Add(btnGO);
                yt = yb - gap;
            }

            if (entries.Length > 0) SelectEntry(0);
        }

        private void SelectEntry(int index)
        {
            var entries = isShowingTowers ? towerEntries : enemyEntries;
            if (entries == null || index < 0 || index >= entries.Length) return;
            currentEntry = entries[index];

            for (int i = 0; i < entryButtons.Count; i++)
            {
                var img = entryButtons[i].GetComponent<Image>();
                if (img != null) img.color = (i == index) ? new Color(0.4f, 0.5f, 0.7f) : new Color(0.2f, 0.22f, 0.32f);
            }

            UpdateDetail(currentEntry);

            if (previewImage != null)
            {
                if (preview == null)
                {
                    var pgo = new GameObject("CodexPreview");
                    pgo.transform.SetParent(transform);
                    preview = pgo.AddComponent<CodexPreview>();
                    preview.Initialize();
                }
                preview.ShowEntry(currentEntry);
                if (preview.RenderTexture != null) previewImage.texture = preview.RenderTexture;
            }
        }

        private void UpdateDetail(CodexEntry entry)
        {
            if (entry == null) return;
            if (nameText != null) nameText.text = entry.name;
            if (descText != null) descText.text = entry.description;
            if (statsText != null) statsText.text = entry.stats;
            if (countersText != null) countersText.text = entry.counters;
            if (attackBtn != null) attackBtn.gameObject.SetActive(entry.IsTower);
        }

        private void ClearDetail()
        {
            if (nameText != null) nameText.text = "";
            if (descText != null) descText.text = "";
            if (statsText != null) statsText.text = "";
            if (countersText != null) countersText.text = "";
            if (attackBtn != null) attackBtn.gameObject.SetActive(false);
            if (previewImage != null) previewImage.texture = null;
        }

        private void OnCloseButton()
        {
            // 如果在独立图鉴场景（VFX_Codex），返回主菜单
            if (FindObjectOfType<TowerDefense.UI.MainMenu>() == null)
                UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
            else
                Hide();
        }

        private void EnsureDemo()
        {
            if (demo == null) { var dg = new GameObject("CodexDemo"); demo = dg.AddComponent<CodexDemoController>(); demo.database = database; }
        }

        private void OnAttackDemo()
        {
            if (currentEntry == null || !currentEntry.IsTower) return;
            EnsureDemo();
            Hide();
            demo.OnDemoComplete = () => { if (!IsVisible) Show(); };
            demo.StartTowerDemo(currentEntry);
        }

        // ── UI 辅助 ──
        private TextMeshProUGUI MakeLabel(Transform parent, string n, string t, int sz, FontStyles fs, Color c,
            Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 sd)
        {
            var g = new GameObject(n, typeof(TextMeshProUGUI));
            g.transform.SetParent(parent, false);
            var tmp = g.GetComponent<TextMeshProUGUI>();
            tmp.text = t; tmp.fontSize = sz; tmp.fontStyle = fs; tmp.color = c; tmp.alignment = TextAlignmentOptions.TopLeft;
            var r = g.GetComponent<RectTransform>(); r.anchorMin = aMin; r.anchorMax = aMax; r.anchoredPosition = pos; r.sizeDelta = sd;
            return tmp;
        }

        private Transform MakePanel(Transform p, string n, Vector2 aMin, Vector2 aMax, Color c)
        {
            var g = new GameObject(n, typeof(Image));
            g.transform.SetParent(p, false);
            var r = g.GetComponent<RectTransform>(); r.anchorMin = aMin; r.anchorMax = aMax; r.sizeDelta = Vector2.zero; r.anchoredPosition = Vector2.zero;
            g.GetComponent<Image>().color = c;
            return g.transform;
        }

        private Button CreateButton(Transform p, string n, string lbl, int sz, Vector2 aMin, Vector2 aMax,
            Vector2 pos, Vector2 sd, Color c, UnityEngine.Events.UnityAction onClick)
        {
            var g = new GameObject(n, typeof(Image), typeof(Button));
            g.transform.SetParent(p, false);
            var r = g.GetComponent<RectTransform>(); r.anchorMin = aMin; r.anchorMax = aMax; r.anchoredPosition = pos; r.sizeDelta = sd;
            g.GetComponent<Image>().color = c;
            var btn = g.GetComponent<Button>(); btn.onClick.AddListener(onClick);
            var tmp = new GameObject("Label", typeof(TextMeshProUGUI));
            tmp.transform.SetParent(g.transform, false);
            var tr = tmp.GetComponent<RectTransform>(); tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.sizeDelta = Vector2.zero;
            var t = tmp.GetComponent<TextMeshProUGUI>();
            t.text = lbl; t.fontSize = sz; t.fontStyle = FontStyles.Bold; t.color = Color.white; t.alignment = TextAlignmentOptions.Center;
            return btn;
        }

        private Button CreateButton(Transform p, string n, string lbl, int sz, Vector2 aMin, Vector2 aMax,
            Color c, UnityEngine.Events.UnityAction onClick)
        {
            var g = new GameObject(n, typeof(Image), typeof(Button));
            g.transform.SetParent(p, false);
            var r = g.GetComponent<RectTransform>(); r.anchorMin = aMin; r.anchorMax = aMax; r.sizeDelta = Vector2.zero; r.anchoredPosition = Vector2.zero;
            g.GetComponent<Image>().color = c;
            var btn = g.GetComponent<Button>(); btn.onClick.AddListener(onClick);
            var tmp = new GameObject("Label", typeof(TextMeshProUGUI));
            tmp.transform.SetParent(g.transform, false);
            var tr = tmp.GetComponent<RectTransform>(); tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.sizeDelta = Vector2.zero;
            var t = tmp.GetComponent<TextMeshProUGUI>();
            t.text = lbl; t.fontSize = sz; t.fontStyle = FontStyles.Bold; t.color = Color.white; t.alignment = TextAlignmentOptions.Center;
            return btn;
        }
    }
}
