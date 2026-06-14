using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using TowerDefense.Core;
using TowerDefense.Economy;
using TowerDefense.Tower;

namespace TowerDefense.UI
{
    public class TowerInfoPanel : MonoBehaviour
    {
        [Header("字体（留空自动查找中文字体）")]
        [SerializeField] private TMP_FontAsset uiFont;
        private TMP_FontAsset actualFont; // 实际使用的字体（过滤掉纯拉丁字体）

        private GameObject panelRoot;
        private TextMeshProUGUI titleText;
        private TextMeshProUGUI descText;
        private TextMeshProUGUI counterText;
        private TextMeshProUGUI statsText;
        private TextMeshProUGUI sellRefundText;

        private GameObject upgradeArea;       // 升级按钮区域
        private List<GameObject> branchButtons = new List<GameObject>();

        private GameObject selectedTower;
        private TowerBase towerBase;
        private TowerUpgrade towerUpgrade;

        private static TowerInfoPanel instance;

        // 确定是纯拉丁字体（不含中文字形）的名称片段（小写匹配）
        private static readonly string[] LatinOnlyFontNames = new[] {
            "liberation", "anton", "arial", "times new", "courier", "comic sans",
            "georgia", "impact", "verdana", "tahoma", "trebuchet", "palatino",
            "garamond", "helvetica", "futura", "century", "gill sans", "optima"
        };

        private void Awake()
        {
            if (instance != null && instance != this)
                Destroy(instance.gameObject);
            instance = this;

            // 自动查找项目中可用的 TMP 字体 — 优先选支持中文的
            if (uiFont == null)
            {
                uiFont = FindBestTMPFont();
            }
            actualFont = uiFont;
        }

        /// <summary>查找最适合的 TMP 字体：优先支持中文，跳过纯拉丁字体和残缺字体</summary>
        private static TMP_FontAsset FindBestTMPFont()
        {
            // 1) 在 Editor 中搜索所有 TMP_FontAsset
            TMP_FontAsset best = null;
#if UNITY_EDITOR
            var guids = UnityEditor.AssetDatabase.FindAssets("t:TMP_FontAsset");
            foreach (var guid in guids)
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                var candidate = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
                if (candidate == null) continue;
                if (!IsValidFont(candidate)) continue; // 跳过无 atlas 的残缺字体

                int score = ScoreFont(candidate);
                if (score == -2) continue; // 明确是纯拉丁，跳过
                if (score >= 1) return candidate; // 找到 CJK 字体，立即返回
                if (best == null) best = candidate;
            }
#endif
            // 2) 运行时搜索
            if (best == null)
            {
                var fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
                foreach (var f in fonts)
                {
                    if (!IsValidFont(f)) continue; // 跳过无 atlas 的残缺字体
                    int score = ScoreFont(f);
                    if (score == -2) continue;
                    if (score >= 1) return f;
                    if (best == null) best = f;
                }
            }
            return best;
        }

        /// <summary>检查字体资产是否有效（atlas 纹理存在）</summary>
        private static bool IsValidFont(TMP_FontAsset font)
        {
            if (font == null) return false;
            // atlasTexture 为空说明 atlas 未生成（自动创建失败）
            if (font.atlasTexture == null) return false;
            return true;
        }

        /// <summary>
        /// 给字体评分：-2=纯拉丁(跳过), 0=未知(可用), 1+=支持中文
        /// </summary>
        private static int ScoreFont(TMP_FontAsset font)
        {
            if (font == null) return -2;
            string name = font.name.ToLowerInvariant();

            // 纯拉丁字体 → 跳过
            foreach (var latin in LatinOnlyFontNames)
                if (name.Contains(latin)) return -2;

            // CJK 关键词 → 加分
            if (name.Contains("noto") || name.Contains("cjk") ||
                name.Contains("yahei") || name.Contains("simsun") ||
                name.Contains("simhei") || name.Contains("fangsong") ||
                name.Contains("kaiti") || name.Contains("song") ||
                name.Contains("hei") || name.Contains("ming") ||
                name.Contains("chinese") || name.Contains("cn") ||
                name.Contains("sc"))
                return 1;

            return 0;
        }

        /// <summary>延迟初始化 — 在需要显示时创建 UI</summary>
        private void EnsureUI()
        {
            if (panelRoot != null) return;

            var canvas = GameObject.Find("GameHUD")?.GetComponent<Canvas>();
            if (canvas == null) canvas = FindObjectOfType<Canvas>();
            if (canvas == null) return;

            // ── 根面板 ──
            panelRoot = new GameObject("TowerInfoPanel");
            panelRoot.transform.SetParent(canvas.transform, false);
            var rootRT = panelRoot.AddComponent<RectTransform>();
            rootRT.anchorMin = new Vector2(0.5f, 0);
            rootRT.anchorMax = new Vector2(0.5f, 0);
            rootRT.pivot = new Vector2(0.5f, 0);
            rootRT.sizeDelta = new Vector2(400, 350);
            rootRT.anchoredPosition = new Vector2(0, 70);

            var bg = panelRoot.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.08f, 0.12f, 0.93f);

            // ── 标题 ──
            titleText = MakeLabel(panelRoot, "Title", "", 20, FontStyles.Bold, TextAlignmentOptions.Center,
                new Color(0.9f, 0.9f, 1f), 0, -18, 400, 32);

            // ── 描述 ──
            descText = MakeLabel(panelRoot, "Desc", "", 13, FontStyles.Normal, TextAlignmentOptions.Center,
                new Color(0.65f, 0.68f, 0.85f), 0, -40, 390, 28);

            // ── 克制标签 ──
            counterText = MakeLabel(panelRoot, "Counters", "", 13, FontStyles.Normal, TextAlignmentOptions.Center,
                new Color(0.5f, 0.8f, 0.5f), 0, -58, 390, 20);

            // ── 属性 ──
            statsText = MakeLabel(panelRoot, "Stats", "", 15, FontStyles.Normal, TextAlignmentOptions.TopLeft,
                new Color(0.8f, 0.8f, 0.9f), 14, -78, 370, 130);

            // ── 升级区域（底部，动态填充） ──
            upgradeArea = new GameObject("UpgradeArea");
            upgradeArea.transform.SetParent(panelRoot.transform, false);
            var uaRT = upgradeArea.AddComponent<RectTransform>();
            uaRT.anchorMin = new Vector2(0, 0);
            uaRT.anchorMax = new Vector2(1, 0);
            uaRT.sizeDelta = new Vector2(-16, 60);
            uaRT.anchoredPosition = new Vector2(0, 48);

            // ── 出售按钮 ──
            var sellGO = new GameObject("SellBtn");
            sellGO.transform.SetParent(panelRoot.transform, false);
            var sellRT = sellGO.AddComponent<RectTransform>();
            sellRT.anchorMin = new Vector2(0.5f, 0);
            sellRT.anchorMax = new Vector2(0.5f, 0);
            sellRT.sizeDelta = new Vector2(140, 40);
            sellRT.anchoredPosition = new Vector2(0, 8);
            var sellBtn = sellGO.AddComponent<Button>();
            sellGO.AddComponent<Image>().color = new Color(0.5f, 0.25f, 0.1f);
            sellRefundText = MakeLabel(sellGO, "Label", "出售", 15, FontStyles.Normal, TextAlignmentOptions.Center,
                Color.white, 0, 0, 140, 40);
            sellBtn.onClick.AddListener(() => { towerUpgrade?.Sell(); Hide(); });

            // ── 关闭按钮（右上角 ×） ──
            var closeGO = new GameObject("CloseBtn");
            closeGO.transform.SetParent(panelRoot.transform, false);
            var closeRT = closeGO.AddComponent<RectTransform>();
            closeRT.anchorMin = new Vector2(1, 1);
            closeRT.anchorMax = new Vector2(1, 1);
            closeRT.sizeDelta = new Vector2(32, 32);
            closeRT.anchoredPosition = new Vector2(-6, -6);
            var closeBtn = closeGO.AddComponent<Button>();
            closeGO.AddComponent<Image>().color = new Color(0.3f, 0.3f, 0.35f);
            MakeLabel(closeGO, "Label", "✕", 16, FontStyles.Normal, TextAlignmentOptions.Center,
                Color.white, 0, 0, 32, 32);
            closeBtn.onClick.AddListener(Hide);

            panelRoot.SetActive(false);
        }

        private TextMeshProUGUI MakeLabel(GameObject parent, string name, string text, int fontSize,
            FontStyles style, TextAlignmentOptions align, Color color, float x, float y, float w, float h)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.alignment = align;
            tmp.color = color;
            if (actualFont != null) tmp.font = actualFont;
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return tmp;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<TowerSelectedEvent>(OnTowerSelected);
            EventBus.Subscribe<TowerDeselectedEvent>(OnTowerDeselected);
            EventBus.Subscribe<GoldChangedEvent>(OnGoldChanged);
            EventBus.Subscribe<TowerUpgradedEvent>(OnTowerUpgraded);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<TowerSelectedEvent>(OnTowerSelected);
            EventBus.Unsubscribe<TowerDeselectedEvent>(OnTowerDeselected);
            EventBus.Unsubscribe<GoldChangedEvent>(OnGoldChanged);
            EventBus.Unsubscribe<TowerUpgradedEvent>(OnTowerUpgraded);
        }

        private void OnTowerSelected(TowerSelectedEvent e)
        {
            if (e.Tower == null) return;

            // 隐藏上一个选中炮塔的射程指示器（防止取消升级后残留粉色椭圆）
            if (towerBase != null && towerBase.gameObject != e.Tower)
                towerBase.ShowRange(false);

            EnsureUI();
            if (panelRoot == null) return;

            selectedTower = e.Tower;
            towerBase = selectedTower.GetComponent<TowerBase>();
            towerUpgrade = selectedTower.GetComponent<TowerUpgrade>();
            if (towerBase == null || towerUpgrade == null) { Hide(); return; }
            RefreshDisplay();
            panelRoot.SetActive(true);
        }

        private void OnTowerDeselected(TowerDeselectedEvent e) { Hide(); }
        private void OnGoldChanged(GoldChangedEvent e) { if (panelRoot != null && panelRoot.activeSelf) RefreshDisplay(); }
        private void OnTowerUpgraded(TowerUpgradedEvent e) { if (e.Tower == selectedTower && panelRoot != null && panelRoot.activeSelf) RefreshDisplay(); }

        private void RefreshDisplay()
        {
            if (towerBase == null || towerBase.Config == null) return;
            var config = towerBase.Config;
            var stats = towerBase.GetCurrentStats();
            int level = towerBase.CurrentLevel;
            int maxLevel = towerBase.MaxLevel;

            titleText.text = $"{config.towerName}  Lv.{level}/{maxLevel}";

            // 描述
            descText.text = config.description;

            // 克制标签
            var sb = new System.Text.StringBuilder();
            var c = towerBase.ActiveCounters;
            if (config.canAttackAir || (c & TowerDefense.Tower.CounterAbility.EnableAir) != 0)
                sb.Append("[对空] ");
            if ((c & TowerDefense.Tower.CounterAbility.RevealStealth) != 0) sb.Append("[反隐] ");
            if ((c & TowerDefense.Tower.CounterAbility.ArmorPierce) != 0) sb.Append("[破甲] ");
            if ((c & TowerDefense.Tower.CounterAbility.AntiHeal) != 0) sb.Append("[禁疗] ");
            counterText.text = sb.Length > 0 ? sb.ToString() : "";

            // 属性文本
            if (stats != null)
            {
                statsText.text = $"伤害: {stats.damage}   攻速: {stats.fireRate:F2}/s   射程: {stats.range:F1}m";
                if (stats.splashDamage) statsText.text += $"\n溅射: {stats.splashRadius}m";
                if (stats.slowEffect) statsText.text += $"  减速: {stats.slowAmount * 100:F0}%/{stats.slowDuration}s";
                if (stats.pierce) statsText.text += $"  穿透: {stats.maxPierceCount}";
            }
            else
            {
                statsText.text = "";
            }

            // 构建升级分支按钮
            ClearBranchButtons();
            var branches = towerBase.GetUpgradeOptions();
            bool hasBranches = branches != null && branches.Length > 0;
            int gold = EconomyManager.Instance?.Gold ?? 0;

            if (hasBranches)
            {
                float areaWidth = 400 - 16;
                float btnCount = branches.Length;
                float btnSpacing = 6;
                float btnWidth = Mathf.Min((areaWidth - btnSpacing * (btnCount - 1)) / btnCount, 180);
                float totalWidth = btnCount * btnWidth + (btnCount - 1) * btnSpacing;
                float startX = -totalWidth / 2 + btnWidth / 2;

                for (int i = 0; i < branches.Length; i++)
                {
                    int idx = i;
                    var branch = branches[i];
                    int cost = towerBase.GetBranchUpgradeCost(i);
                    bool canAfford = gold >= cost;

                    var btnGO = new GameObject($"Branch_{i}");
                    btnGO.transform.SetParent(upgradeArea.transform, false);
                    var btnRT = btnGO.AddComponent<RectTransform>();
                    btnRT.anchoredPosition = new Vector2(startX + i * (btnWidth + btnSpacing), 0);
                    btnRT.sizeDelta = new Vector2(btnWidth, 46);

                    var btn = btnGO.AddComponent<Button>();
                    var img = btnGO.AddComponent<Image>();
                    img.color = canAfford ? new Color(0.2f, 0.45f, 0.8f) : new Color(0.3f, 0.3f, 0.35f);
                    btn.interactable = canAfford;

                    // 分支名 + 花费 + 描述
                    MakeLabel(btnGO, "Label",
                        $"{branch.branchName}\n{cost}G\n<size=10>{branch.description}</size>",
                        12, FontStyles.Normal, TextAlignmentOptions.Center,
                        canAfford ? Color.white : new Color(0.6f, 0.6f, 0.6f),
                        0, 0, btnWidth + 20, 56);

                    // 悬停显示描述（Tooltip 简化：直接加到 Label 中）
                    btn.onClick.AddListener(() =>
                    {
                        if (towerUpgrade != null && towerUpgrade.CanUpgradeToBranch(idx))
                            towerUpgrade.Upgrade(idx);
                    });

                    branchButtons.Add(btnGO);
                }
            }
            else if (towerBase.CanUpgrade())
            {
                // 单升级按钮
                int cost = towerBase.GetUpgradeCost();
                bool canAfford = towerUpgrade != null && towerUpgrade.CanUpgrade();

                var btnGO = new GameObject("LinearUpgrade");
                btnGO.transform.SetParent(upgradeArea.transform, false);
                var btnRT = btnGO.AddComponent<RectTransform>();
                btnRT.anchoredPosition = Vector2.zero;
                btnRT.sizeDelta = new Vector2(180, 46);

                var btn = btnGO.AddComponent<Button>();
                var img = btnGO.AddComponent<Image>();
                img.color = canAfford ? new Color(0.2f, 0.45f, 0.8f) : new Color(0.3f, 0.3f, 0.35f);
                btn.interactable = canAfford;

                MakeLabel(btnGO, "Label",
                    $"升级\n{cost}G",
                    14, FontStyles.Normal, TextAlignmentOptions.Center,
                    canAfford ? Color.white : new Color(0.6f, 0.6f, 0.6f),
                    0, 0, 180, 46);

                btn.onClick.AddListener(() => { towerUpgrade?.Upgrade(); });
                branchButtons.Add(btnGO);
            }
            else
            {
                // 满级显示
                var btnGO = new GameObject("MaxLevel");
                btnGO.transform.SetParent(upgradeArea.transform, false);
                var btnRT = btnGO.AddComponent<RectTransform>();
                btnRT.anchoredPosition = Vector2.zero;
                btnRT.sizeDelta = new Vector2(180, 46);

                btnGO.AddComponent<Image>().color = new Color(0.3f, 0.3f, 0.3f);
                MakeLabel(btnGO, "Label", "已满级", 16, FontStyles.Bold, TextAlignmentOptions.Center,
                    new Color(0.6f, 0.6f, 0.6f), 0, 0, 180, 46);
                branchButtons.Add(btnGO);
            }

            int refund = towerUpgrade != null ? towerUpgrade.GetSellRefund() : 0;
            sellRefundText.text = $"出售  +{refund}G";
        }

        private void ClearBranchButtons()
        {
            foreach (var obj in branchButtons)
                Destroy(obj);
            branchButtons.Clear();
        }

        public void Hide()
        {
            if (towerBase != null)
                towerBase.ShowRange(false);
            selectedTower = null;
            towerBase = null;
            towerUpgrade = null;
            if (panelRoot != null)
                panelRoot.SetActive(false);
        }
    }
}
