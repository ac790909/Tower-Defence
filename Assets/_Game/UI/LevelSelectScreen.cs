using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using TowerDefense.Core;

namespace TowerDefense.UI
{
    /// <summary>
    /// 关卡选择界面 — 场景烘焙模式，所有 UI 在 SceneGenerator 中预建。
    /// Start() 只做连线（Find → 缓存 → 注册回调）。
    /// </summary>
    public class LevelSelectScreen : MonoBehaviour
    {
        [System.Serializable]
        public class LevelInfo
        {
            public string levelName = "Level";
            public string sceneName = "Level_1";
            public string description = "";
        }
        [SerializeField] private LevelInfo[] levels;

        private int selIdx = -1;
        private GameDifficulty diff = GameDifficulty.Normal;
        private Dictionary<int, int> stars = new Dictionary<int, int>();
        private Image[] btnBgs;
        private TextMeshProUGUI[] btnLabels;
        private TextMeshProUGUI infoTitle, infoDesc, infoRule, infoStars, infoDiff;
        private Button playBtn;
        private Image[] diffBtnBgs;
        private GameObject lockOverlay;
        private Canvas canvas;

        void Start()
        {
            if (levels == null || levels.Length == 0)
                levels = new LevelInfo[] {
                    new LevelInfo{levelName="新兵训练营", sceneName="Level_1", description="Tutorial - basic towers"},
                    new LevelInfo{levelName="空中威胁",   sceneName="Level_2", description="S-shaped path, new towers"},
                    new LevelInfo{levelName="钢铁防线",   sceneName="Level_3", description="Armored enemies"},
                    new LevelInfo{levelName="暗夜侵袭",   sceneName="Level_4", description="Night Fog"},
                    new LevelInfo{levelName="终极试炼",   sceneName="Level_5", description="Boss Rush"},
                    new LevelInfo{levelName="炮塔测试场", sceneName="Level_6", description="Tower testing ground"},
                };

            canvas = GetComponent<Canvas>();
            if (canvas == null) canvas = GetComponentInParent<Canvas>();

            LoadStars();
            CacheUI();
        }

        void CacheUI()
        {
            // Find all pre-built UI in the scene by name
            var root = transform;

            // Back button
            FindAndWireBtn("BackBtn", () => SceneManager.LoadScene("MainMenu"));

            // Difficulty buttons
            string[] diffNames = { "EASY", "NORMAL", "HARD" };
            GameDifficulty[] diffVals = { GameDifficulty.Easy, GameDifficulty.Normal, GameDifficulty.Hard };
            diffBtnBgs = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                int ix = i;
                var bg = root.Find("DiffBg" + i)?.GetComponent<Image>();
                diffBtnBgs[i] = bg;
                FindAndWireBtn("DiffBtn" + i, () => {
                    diff = diffVals[ix];
                    if (GameManager.Instance) GameManager.Instance.SetDifficulty(diffVals[ix]);
                    UpdateInfo();
                    RefreshDiffButtons();
                });
            }

            // Level buttons (B0-B4)
            btnBgs = new Image[levels.Length];
            btnLabels = new TextMeshProUGUI[levels.Length];
            for (int i = 0; i < levels.Length; i++)
            {
                int ci = i;
                var btnTr = root.Find("B" + i);
                if (btnTr == null) continue;
                btnBgs[i] = btnTr.GetComponent<Image>();
                btnLabels[i] = btnTr.Find("LvlName")?.GetComponent<TextMeshProUGUI>();
                // 设置关卡名称
                if (btnLabels[i] != null)
                    btnLabels[i].text = IsUnlocked(i) ? levels[i].levelName : "[LOCKED]";
                var btn = btnTr.GetComponent<Button>();
                if (btn != null)
                    btn.onClick.AddListener(() => Select(ci));
            }

            // Info panel elements
            infoTitle = root.Find("InfoTitle")?.GetComponent<TextMeshProUGUI>();
            infoDesc = root.Find("InfoDesc")?.GetComponent<TextMeshProUGUI>();
            infoRule = root.Find("InfoRule")?.GetComponent<TextMeshProUGUI>();
            infoStars = root.Find("InfoStars")?.GetComponent<TextMeshProUGUI>();
            infoDiff = root.Find("InfoDiff")?.GetComponent<TextMeshProUGUI>();

            // Play button
            playBtn = root.Find("PlayBtn")?.GetComponent<Button>();
            if (playBtn != null)
                playBtn.onClick.AddListener(() => {
                    if (selIdx >= 0 && selIdx < levels.Length)
                        SceneManager.LoadScene(levels[selIdx].sceneName);
                });

            // Lock overlay
            lockOverlay = root.Find("LockOverlay")?.gameObject;

            // Initial state
            Select(0);
            RefreshDiffButtons();
        }

        void FindAndWireBtn(string name, UnityEngine.Events.UnityAction action)
        {
            var tr = transform.Find(name);
            if (tr == null) return;
            var btn = tr.GetComponent<Button>();
            if (btn != null) btn.onClick.AddListener(action);
        }

        void Select(int i)
        {
            selIdx = i;
            for (int j = 0; j < btnBgs.Length; j++)
            {
                if (btnBgs[j] == null) continue;
                btnBgs[j].color = (j == i) ? new Color(0.45f, 0.55f, 0.8f) : new Color(0.22f, 0.26f, 0.40f);
                if (j < btnLabels.Length && btnLabels[j] != null)
                {
                    bool ok = IsUnlocked(j);
                    btnLabels[j].color = ok ? Color.white : new Color(0.50f, 0.50f, 0.55f);
                }
            }
            UpdateInfo();
        }

        void RefreshDiffButtons()
        {
            for (int i = 0; i < 3; i++)
            {
                if (diffBtnBgs[i] != null)
                    diffBtnBgs[i].color = (i == (int)diff)
                        ? new Color(0.30f, 0.33f, 0.55f)
                        : new Color(0.20f, 0.22f, 0.33f);
            }
        }

        void UpdateInfo()
        {
            if (selIdx < 0) return;
            bool ok = IsUnlocked(selIdx);
            int st = stars.GetValueOrDefault(selIdx, 0);
            string rl = selIdx switch { 0 => "TUTORIAL", 2 => "ARMORED", 3 => "NIGHT FOG", 4 => "BOSS RUSH", 5 => "TEST GROUND", _ => "" };
            var lv = levels[selIdx];
            if (infoTitle != null) infoTitle.text = ok ? lv.levelName : "";
            if (infoDesc != null) infoDesc.text = ok ? lv.description : "";
            if (infoRule != null) { infoRule.text = (ok && rl.Length > 0) ? rl : ""; infoRule.gameObject.SetActive(ok && rl.Length > 0); }
            var ruleBg = transform.Find("InfoRuleBg");
            if (ruleBg) ruleBg.gameObject.SetActive(ok && rl.Length > 0);
            if (infoStars != null)
            {
                if (ok) { string ss = ""; for (int ii = 0; ii < 3; ii++) ss += ii < st ? "★ " : "☆ "; infoStars.text = st > 0 ? "最佳:  " + ss.TrimEnd() : "尚未完成"; infoStars.gameObject.SetActive(true); }
                else infoStars.gameObject.SetActive(false);
            }
            if (infoDiff != null) infoDiff.text = ok ? diff switch {
                GameDifficulty.Easy => "▼  简单  -  敌人伤害降低，额外启动金币",
                GameDifficulty.Hard => "▲  困难  -  敌人更强，资源减少",
                _ => "▶  普通  -  标准平衡挑战"
            } : "";
            if (lockOverlay != null) lockOverlay.SetActive(!ok);
            if (playBtn != null) {
                playBtn.interactable = ok;
                playBtn.GetComponent<Image>().color = ok ? new Color(0.20f, 0.55f, 0.25f) : new Color(0.15f, 0.18f, 0.22f);
            }
        }

        bool IsUnlocked(int i) => i == 0 || stars.GetValueOrDefault(i - 1, 0) >= 1;
        void LoadStars()
        {
            var save = SaveManager.Load();
            for (int i = 0; i < (levels?.Length ?? 0); i++)
                stars[i] = save.GetStars(i);
        }

        void OnEnable()  { EventBus.Subscribe<LevelCompletedEvent>(OnDone); }
        void OnDisable() { EventBus.Unsubscribe<LevelCompletedEvent>(OnDone); }
        void OnDone(LevelCompletedEvent e)
        {
            var save = SaveManager.Load();
            save.SetStars(e.LevelIndex, e.Stars);
            SaveManager.Save(save);
            if (stars.ContainsKey(e.LevelIndex))
            {
                if (e.Stars > stars[e.LevelIndex])
                    stars[e.LevelIndex] = e.Stars;
            }
            else
            {
                stars[e.LevelIndex] = e.Stars;
            }
        }
    }
}
