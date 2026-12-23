using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>
    /// 异兽回合战斗界面（1920×1080 全屏面板，羊皮纸风）：
    /// 上方异兽立绘 / 名牌 / 血条 / 意图；中间一行「异兽栏」9 格（已收服的可助战，未收服的显示 ？）；
    /// 下方「挥击」普通攻击；右侧战斗日志；底部气血（红条）/ 护盾 / 灵力 / 结束回合 / 逃跑；
    /// 结算画面：掉落清单、铜钱、首次录名解锁异兽助战、气血保留。
    /// </summary>
    public class BattleUI : MonoBehaviour
    {
        MapController map;
        Font font;
        RectTransform root;
        RectTransform board;
        Image fadeCover;
        float fadeAlpha;

        // ---------- 敌人（最多 2 只：灌灌成对）
        class EnemyCard
        {
            public RectTransform rt;
            public Image bg, portraitBg, portrait, hpFill, angerFill, angerBg;
            public Button btn;
            public Text name, elem, hpText, intent, angerText, fx, targetMark;
            public bool portraitFallback;
        }
        readonly EnemyCard[] enemyCards = { new EnemyCard(), new EnemyCard() };

        static Sprite LoadBeastSprite(BeastDef def, out bool fallback)
        {
            fallback = false;
            if (def == null) return null;
            var sp = Resources.Load<Sprite>("Art/Beasts/" + def.key);
            if (sp == null && def.key == "jiuweihu_echo") sp = Resources.Load<Sprite>("Art/Beasts/jiuweihu");
            if (sp == null && def.mob) { sp = PixelArt.Prop("rock"); fallback = sp != null; }
            return sp;
        }

        static Color MobTint(string key)
        {
            switch (key)
            {
                case "mine_slime": return new Color(0.48f, 0.76f, 0.56f);
                case "mine_bat": return new Color(0.62f, 0.56f, 0.70f);
                case "mine_wisp": return new Color(0.96f, 0.72f, 0.42f);
                case "mine_rat": return new Color(0.66f, 0.58f, 0.48f);
                case "mine_spider": return new Color(0.42f, 0.44f, 0.52f);
                case "mine_golem": return new Color(0.58f, 0.52f, 0.44f);
                default: return Color.white;
            }
        }

        // ---------- 顶部五行提示 / 详情条
        Text fiveHint, detailText;

        // ---------- 异兽栏（9 格，按山海经顺序固定）
        class BeastSlot
        {
            public RectTransform rt;
            public Image bg, iconBg, mask;
            public Image portrait;
            public Image costOrb, elemBg;
            public Button btn;
            public Text cost, elem, name, skill, glyph, usedTag;
        }
        BeastSlot[] beastSlots;
        int selectedBeast = -1;
        Text beastHint;

        // ---------- 挥击
        Button normalBtn;
        Text normalLabel;

        // ---------- 底部栏
        Image playerHpFill;
        Text playerHpText, shieldText, lingText, beastCountText;
        Button endTurnBtn, fleeBtn;

        // ---------- 日志
        Text logText;

        // ---------- 结算
        RectTransform resultPanel;
        Image resultDim, resultPortraitBg, resultPortrait;
        Text resultTitle, resultCap, resultBody;
        Button resultBtn;

        bool built;
        bool fadeActive;
        bool storyMode;
        System.Action<bool> storyCallback;

        public bool IsOpen => root != null && root.gameObject.activeSelf;

        // ============================================================ 构建
        public void Build(Transform parent)
        {
            font = AppFonts.UI;
            root = UIFactory.Rect(parent, "BattlePanel", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            UIFactory.FullImage(root, "Dim", null, new Color(0.06f, 0.05f, 0.04f, 0.90f), raycast: true);

            board = UIFactory.CenterRect(root, "Board", Vector2.zero, new Vector2(1820f, 1020f));
            var boardBg = board.gameObject.AddComponent<Image>();
            boardBg.sprite = UIFactory.Sliced("UI/panel", new Vector4(12, 12, 12, 12));
            boardBg.type = Image.Type.Sliced;
            boardBg.raycastTarget = true;
            var B = board;

            // ---------- 五行提示（顶部）
            fiveHint = UIFactory.CenterText(B, "FiveHint",
                "五行相克：木→土→水→火→金→木（克 ×1.5 · 被克 ×0.75）　·　异兽助战每场每只限一次 · 挥击每回合一次　·　气血归零即败",
                19, Palette.InkSoft, TextAnchor.MiddleCenter, new Vector2(-175f, 476f), new Vector2(1380f, 30f), font);

            // ---------- 敌人卡 × 2（上方）
            for (int i = 0; i < enemyCards.Length; i++)
            {
                int idx = i;
                var ec = enemyCards[i];
                ec.rt = UIFactory.CenterRect(B, "Enemy" + i, new Vector2(-175f, 290f), new Vector2(440f, 330f));
                ec.bg = ec.rt.gameObject.AddComponent<Image>();
                ec.bg.sprite = UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10));
                ec.bg.type = Image.Type.Sliced;
                ec.bg.raycastTarget = true;
                ec.btn = ec.rt.gameObject.AddComponent<Button>();
                ec.btn.targetGraphic = ec.bg;
                ec.btn.transition = Selectable.Transition.None;
                ec.btn.onClick.AddListener(() => OnEnemyClicked(idx));

                ec.targetMark = UIFactory.CenterText(ec.rt, "TargetMark", "◆ 目 标 ◆", 20, Palette.GoldLight, TextAnchor.MiddleCenter,
                    new Vector2(0f, 144f), new Vector2(300f, 28f), font, true, FontStyle.Bold);

                ec.portraitBg = UIFactory.CenterImage(ec.rt, "PortraitBg", UIFactory.Sliced("UI/slot", new Vector4(6, 6, 6, 6)), Color.white,
                    new Vector2(-128f, 40f), new Vector2(160f, 160f));
                ec.portraitBg.type = Image.Type.Sliced;
                ec.portraitBg.raycastTarget = false;
                ec.portrait = UIFactory.CenterImage(ec.portraitBg.transform, "Portrait", null, Color.white, Vector2.zero, new Vector2(148f, 148f));
                ec.portrait.preserveAspect = true;
                ec.portrait.raycastTarget = false;

                ec.name = UIFactory.CenterText(ec.rt, "Name", "", 27, Palette.GoldLight, TextAnchor.MiddleLeft,
                    new Vector2(90f, 122f), new Vector2(280f, 36f), font, false, FontStyle.Bold);
                ec.elem = UIFactory.CenterText(ec.rt, "Elem", "", 19, Palette.ParchmentLight, TextAnchor.MiddleLeft,
                    new Vector2(90f, 98f), new Vector2(280f, 24f), font);

                var hpBg = UIFactory.CenterImage(ec.rt, "HpBg", PixelArt.Hud("bar_bg"), Color.white, new Vector2(90f, 64f), new Vector2(296f, 30f));
                hpBg.type = Image.Type.Sliced;
                hpBg.raycastTarget = false;
                ec.hpFill = UIFactory.CenterImage(hpBg.transform, "Fill", PixelArt.Hud("bar_fill"), new Color(0.86f, 0.42f, 0.32f, 1f), Vector2.zero, new Vector2(282f, 22f));
                ec.hpFill.raycastTarget = false;
                ec.hpText = UIFactory.CenterText(ec.rt, "HpText", "", 19, Palette.White, TextAnchor.MiddleCenter, new Vector2(90f, 64f), new Vector2(296f, 26f), font, true);

                ec.intent = UIFactory.CenterText(ec.rt, "Intent", "", 19, new Color(0.96f, 0.74f, 0.44f, 1f), TextAnchor.MiddleCenter,
                    new Vector2(90f, 20f), new Vector2(296f, 44f), font, false, FontStyle.Normal, 1.1f);

                ec.angerBg = UIFactory.CenterImage(ec.rt, "AngerBg", PixelArt.Hud("bar_bg"), Color.white, new Vector2(90f, -14f), new Vector2(296f, 14f));
                ec.angerBg.type = Image.Type.Sliced;
                ec.angerBg.raycastTarget = false;
                ec.angerFill = UIFactory.CenterImage(ec.angerBg.transform, "Fill", PixelArt.Hud("bar_fill"), new Color(0.93f, 0.46f, 0.28f, 1f), Vector2.zero, new Vector2(280f, 8f));
                ec.angerFill.raycastTarget = false;
                ec.angerText = UIFactory.CenterText(ec.rt, "AngerText", "", 15, new Color(0.95f, 0.66f, 0.42f, 1f), TextAnchor.MiddleCenter,
                    new Vector2(90f, -32f), new Vector2(296f, 20f), font);

                ec.fx = UIFactory.CenterText(ec.rt, "Fx", "", 18, Palette.ParchmentLight, TextAnchor.MiddleCenter,
                    new Vector2(0f, -116f), new Vector2(410f, 72f), font, false, FontStyle.Normal, 1.2f);

                ec.rt.gameObject.SetActive(false);
            }

            // ---------- 详情条
            var detailBg = UIFactory.CenterImage(B, "DetailBg", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white,
                new Vector2(-175f, 82f), new Vector2(1340f, 78f));
            detailBg.type = Image.Type.Sliced;
            detailBg.raycastTarget = false;
            detailText = UIFactory.StretchText(detailBg.transform, "Detail", "", 19, Palette.ParchmentLight, TextAnchor.MiddleLeft, font,
                new Vector4(20f, 4f, 20f, 4f), false, FontStyle.Normal, 1.12f);

            // ---------- 异兽栏：9 格，固定按山海经顺序
            int total = BeastService.All.Length;
            beastSlots = new BeastSlot[total];
            for (int i = 0; i < total; i++)
            {
                int idx = i;
                var s = new BeastSlot();
                s.rt = UIFactory.CenterRect(B, "Beast" + i, new Vector2(-175f + (i - (total - 1) * 0.5f) * 142f, -38f), new Vector2(130f, 152f));
                s.bg = s.rt.gameObject.AddComponent<Image>();
                s.bg.sprite = UIFactory.Sliced("UI/slot", new Vector4(6, 6, 6, 6));
                s.bg.type = Image.Type.Sliced;
                s.bg.raycastTarget = true;
                s.btn = s.rt.gameObject.AddComponent<Button>();
                s.btn.targetGraphic = s.bg;
                s.btn.transition = Selectable.Transition.None;
                s.btn.onClick.AddListener(() => OnBeastClicked(idx));

                s.iconBg = UIFactory.CenterImage(s.rt, "IconBg", UIFactory.Sliced("UI/slot_sel", new Vector4(6, 6, 6, 6)), new Color(1f, 1f, 1f, 0.5f),
                    new Vector2(0f, 28f), new Vector2(80f, 80f));
                s.iconBg.type = Image.Type.Sliced;
                s.iconBg.raycastTarget = false;
                s.portrait = UIFactory.CenterImage(s.iconBg.transform, "Portrait", null, Color.white, Vector2.zero, new Vector2(74f, 74f));
                s.portrait.preserveAspect = true;
                s.portrait.raycastTarget = false;
                s.glyph = UIFactory.CenterText(s.iconBg.transform, "Glyph", "？", 42, new Color(0.45f, 0.42f, 0.38f, 1f), TextAnchor.MiddleCenter,
                    Vector2.zero, new Vector2(74f, 74f), font, false, FontStyle.Bold);

                s.mask = UIFactory.CenterImage(s.iconBg.transform, "UsedMask", null, new Color(0.10f, 0.09f, 0.08f, 0.5f), Vector2.zero, new Vector2(80f, 80f));
                s.mask.raycastTarget = false;
                s.usedTag = UIFactory.CenterText(s.iconBg.transform, "UsedTag", "本场已用", 18, Palette.GoldLight, TextAnchor.MiddleCenter,
                    Vector2.zero, new Vector2(80f, 28f), font, true, FontStyle.Bold);

                s.costOrb = UIFactory.CenterImage(s.rt, "CostBg", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white, new Vector2(-42f, 60f), new Vector2(28f, 24f));
                s.costOrb.type = Image.Type.Sliced;
                s.costOrb.raycastTarget = false;
                s.cost = UIFactory.CenterText(s.costOrb.transform, "Cost", "", 16, Palette.White, TextAnchor.MiddleCenter,
                    new Vector2(0f, 0f), new Vector2(28f, 24f), font, false, FontStyle.Bold);
                s.elemBg = UIFactory.CenterImage(s.rt, "ElemBg", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white, new Vector2(42f, 60f), new Vector2(26f, 24f));
                s.elemBg.type = Image.Type.Sliced;
                s.elemBg.raycastTarget = false;
                s.elem = UIFactory.CenterText(s.elemBg.transform, "Elem", "", 15, Palette.GoldLight, TextAnchor.MiddleCenter,
                    new Vector2(0f, 0f), new Vector2(26f, 24f), font, false, FontStyle.Bold);

                s.name = UIFactory.CenterText(s.rt, "Name", "", 17, Palette.Ink, TextAnchor.MiddleCenter,
                    new Vector2(0f, -30f), new Vector2(124f, 24f), font, false, FontStyle.Bold);
                s.skill = UIFactory.CenterText(s.rt, "Skill", "", 13, Palette.InkSoft, TextAnchor.MiddleCenter,
                    new Vector2(0f, -54f), new Vector2(126f, 20f), font);

                beastSlots[i] = s;
            }
            beastHint = UIFactory.CenterText(B, "BeastHint",
                "", 17, Palette.InkSoft, TextAnchor.MiddleCenter, new Vector2(-175f, -138f), new Vector2(1340f, 26f), font);

            // ---------- 挥击（普通攻击：不耗灵力，每回合一次）
            normalBtn = UIFactory.Button(B, "NormalAttack", "挥 击", new Vector2(460f, 62f), new Vector2(0.5f, 0.5f), new Vector2(-175f, -196f),
                font, 24, Palette.White, OnNormalAttack, true, true);
            normalLabel = normalBtn.GetComponentInChildren<Text>();

            // ---------- 战斗提示
            UIFactory.CenterText(B, "BattleTip",
                "点击异兽栏选中、再点一次召唤助战（已收服且灵力足够；每只每场限一次）· 经文特品请在战斗外食用，下一场战斗开局生效",
                17, Palette.InkSoft, TextAnchor.MiddleCenter, new Vector2(-175f, -318f), new Vector2(1340f, 30f), font);

            // ---------- 底部栏
            var pHpBg = UIFactory.CenterImage(B, "PlayerHpBg", PixelArt.Hud("bar_bg"), Color.white, new Vector2(-655f, -452f), new Vector2(470f, 32f));
            pHpBg.type = Image.Type.Sliced;
            pHpBg.raycastTarget = false;
            playerHpFill = UIFactory.CenterImage(pHpBg.transform, "Fill", PixelArt.Hud("bar_fill"), new Color(0.80f, 0.30f, 0.26f, 1f), Vector2.zero, new Vector2(456f, 24f));
            playerHpFill.raycastTarget = false;
            playerHpText = UIFactory.CenterText(B, "PlayerHpText", "", 20, Palette.White, TextAnchor.MiddleCenter, new Vector2(-655f, -452f), new Vector2(470f, 28f), font, true);
            shieldText = UIFactory.CenterText(B, "ShieldText", "", 20, new Color(0.22f, 0.42f, 0.64f, 1f), TextAnchor.MiddleLeft, new Vector2(-352f, -452f), new Vector2(120f, 32f), font, false, FontStyle.Bold);
            lingText = UIFactory.CenterText(B, "LingText", "", 21, new Color(0.42f, 0.28f, 0.62f, 1f), TextAnchor.MiddleLeft, new Vector2(-230f, -452f), new Vector2(150f, 32f), font, false, FontStyle.Bold);
            beastCountText = UIFactory.CenterText(B, "BeastCountText", "", 18, new Color(0.30f, 0.26f, 0.22f, 0.95f), TextAnchor.MiddleCenter, new Vector2(-50f, -452f), new Vector2(170f, 32f), font, false, FontStyle.Bold);
            endTurnBtn = UIFactory.Button(B, "EndTurn", "结束回合", new Vector2(200f, 62f), new Vector2(0.5f, 0.5f), new Vector2(140f, -452f), font, 27, Palette.White, OnEndTurn, true, true);
            fleeBtn = UIFactory.Button(B, "Flee", "逃 跑", new Vector2(140f, 62f), new Vector2(0.5f, 0.5f), new Vector2(330f, -452f), font, 24, Palette.Ink, OnFlee, false, false);

            // ---------- 战斗日志（右侧整栏）
            var logBg = UIFactory.CenterImage(B, "LogBg", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white,
                new Vector2(727f, 0f), new Vector2(335f, 1000f));
            logBg.type = Image.Type.Sliced;
            logBg.raycastTarget = false;
            UIFactory.CenterText(logBg.transform, "LogTitle", "战 斗 记", 24, Palette.GoldLight, TextAnchor.MiddleCenter,
                new Vector2(0f, 464f), new Vector2(280f, 34f), font, false, FontStyle.Bold);
            var logLine = UIFactory.CenterImage(logBg.transform, "LogLine", UIFactory.Sliced("UI/divider", new Vector4(6, 6, 6, 6)), Color.white,
                new Vector2(0f, 444f), new Vector2(290f, 3f));
            logLine.raycastTarget = false;
            logText = UIFactory.StretchText(logBg.transform, "Log", "", 17, Palette.ParchmentLight, TextAnchor.LowerLeft, font,
                new Vector4(16f, 18f, 14f, 58f), false, FontStyle.Normal, 1.28f);

            // ---------- 入场黑屏（0.5 秒淡入）
            fadeCover = UIFactory.FullImage(root, "FadeCover", null, Color.black, raycast: true);
            fadeCover.gameObject.SetActive(false);

            root.gameObject.SetActive(false);
            built = true;
        }

        public void Bind(MapController controller) => map = controller;

        // ============================================================ 开关
        public void Open(string beastKey)
        {
            storyMode = false;
            storyCallback = null;
            OpenInternal(beastKey);
        }

        /// <summary>剧情内 @battle：结束后通过 onDone(是否胜利) 回传；败北或逃跑不扣钱、不回村。</summary>
        public void OpenStory(string beastKey, System.Action<bool> onDone)
        {
            storyCallback = onDone;
            storyMode = true;
            if (!OpenInternal(beastKey))
            {
                storyMode = false;
                var cb = storyCallback;
                storyCallback = null;
                cb?.Invoke(true);
            }
        }

        bool OpenInternal(string beastKey)
        {
            var def = BeastService.Get(beastKey);
            if (def == null || !built) return false;
            selectedBeast = -1;
            if (resultPanel != null) resultPanel.gameObject.SetActive(false);
            BattleManager.Begin(def);
            root.gameObject.SetActive(true);
            fadeCover.gameObject.SetActive(true);
            fadeCover.transform.SetAsLastSibling();
            fadeAlpha = 1f;
            fadeActive = true;
            ApplyFade();
            Refresh();
            return true;
        }

        public void Close()
        {
            if (root == null) return;
            fadeActive = false;
            root.gameObject.SetActive(false);
            if (resultPanel != null) resultPanel.gameObject.SetActive(false);
            BattleManager.Clear();
            var cb = storyCallback;
            storyMode = false;
            storyCallback = null;
            if (map != null) map.OnPanelChanged();
            if (cb != null) cb(false);
        }

        void Update()
        {
            if (!fadeActive || fadeCover == null) return;
            fadeAlpha -= Time.unscaledDeltaTime / 0.5f;
            if (fadeAlpha <= 0f)
            {
                fadeAlpha = 0f;
                fadeActive = false;
                fadeCover.gameObject.SetActive(false);
            }
            ApplyFade();
        }

        void ApplyFade()
        {
            var c = fadeCover.color;
            c.a = fadeAlpha;
            fadeCover.color = c;
            fadeCover.raycastTarget = fadeAlpha > 0.05f;
        }

        // ============================================================ 操作
        void OnEnemyClicked(int idx)
        {
            var st = BattleManager.Cur;
            if (st == null || st.phase != BattleManager.Phase.Player) return;
            if (idx < 0 || idx >= st.enemies.Count || !st.enemies[idx].Alive) return;
            BattleManager.SelectTarget(idx);
            Refresh();
        }

        void OnBeastClicked(int idx)
        {
            var st = BattleManager.Cur;
            if (st == null || st.phase != BattleManager.Phase.Player) return;
            if (idx < 0 || idx >= BeastService.All.Length) return;
            var def = BeastService.All[idx];
            if (!def.Caught)
            {
                selectedBeast = idx;
                if (map != null && map.hud != null) map.hud.Toast("尚未收服「" + def.name + "」，无法助战（战胜并录名后才可使用）。");
                Refresh();
                return;
            }
            if (st.BeastUsed(def.key))
            {
                selectedBeast = idx;
                if (map != null && map.hud != null) map.hud.Toast("「" + def.name + "」本场已经助战过了（每场限一次）。");
                Refresh();
                return;
            }
            if (selectedBeast != idx)
            {
                selectedBeast = idx;
                Refresh();
                return;
            }
            if (!BattleManager.UseBeast(def.key, out string reason))
            {
                if (map != null && map.hud != null && !string.IsNullOrEmpty(reason)) map.hud.Toast(reason);
                return;
            }
            selectedBeast = -1;
            Refresh();
        }

        void OnNormalAttack()
        {
            var st = BattleManager.Cur;
            if (st == null || st.phase != BattleManager.Phase.Player) return;
            if (!BattleManager.NormalAttack(out string reason))
            {
                if (map != null && map.hud != null && !string.IsNullOrEmpty(reason)) map.hud.Toast(reason);
                return;
            }
            selectedBeast = -1;
            Refresh();
        }

        void OnEndTurn()
        {
            var st = BattleManager.Cur;
            if (st == null || st.phase != BattleManager.Phase.Player) return;
            selectedBeast = -1;
            BattleManager.EndTurn();
            Refresh();
        }

        void OnFlee()
        {
            var st = BattleManager.Cur;
            if (st == null || st.phase != BattleManager.Phase.Player) return;
            if (BattleManager.TryFlee())
            {
                ToastFromLog();
                Close();
                return;
            }
            selectedBeast = -1;
            Refresh();
        }

        void ToastFromLog()
        {
            var st = BattleManager.Cur;
            if (map == null || map.hud == null || st == null || st.log.Count == 0) return;
            map.hud.Toast(Strip(st.log[st.log.Count - 1]));
        }

        static string Strip(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            var sb = new StringBuilder();
            bool inTag = false;
            foreach (var c in s)
            {
                if (c == '<') inTag = true;
                else if (c == '>') inTag = false;
                else if (!inTag) sb.Append(c);
            }
            return sb.ToString();
        }

        // ============================================================ 刷新
        void Refresh()
        {
            var st = BattleManager.Cur;
            if (st == null || !built) return;
            bool playerTurn = st.phase == BattleManager.Phase.Player;
            if (fiveHint != null)
                fiveHint.text = "五行相克：木→土→水→火→金→木（克 ×1.5 · 被克 ×0.75）　·　异兽助战每场每只限一次 · 挥击每回合一次　·　难度："
                    + GameSettings.BattleDifficultyName;

            // ---------- 敌人
            int aliveCount = 0;
            for (int i = 0; i < st.enemies.Count; i++) if (st.enemies[i].Alive) aliveCount++;
            int aliveSeen = 0;
            for (int i = 0; i < enemyCards.Length; i++)
            {
                var ec = enemyCards[i];
                bool show = i < st.enemies.Count;
                ec.rt.gameObject.SetActive(show);
                if (!show) continue;
                var e = st.enemies[i];
                var def = e.def;
                float x;
                if (st.enemies.Count <= 1) x = -175f;
                else
                {
                    // 存活者居中排开
                    if (!e.Alive) { ec.rt.gameObject.SetActive(false); continue; }
                    int k = aliveSeen++;
                    x = -175f + (k - (aliveCount - 1) * 0.5f) * 460f;
                }
                ec.rt.anchoredPosition = new Vector2(x, 290f);
                ec.bg.sprite = UIFactory.Sliced(st.target == i && aliveCount > 1 ? "UI/slot_sel" : "UI/panel_dark", new Vector4(10, 10, 10, 10));

                if (ec.portrait.sprite == null || ec.portrait.name != "P_" + def.key)
                {
                    bool missing;
                    var ps = LoadBeastSprite(def, out missing);
                    ec.portrait.sprite = ps;
                    ec.portrait.name = "P_" + def.key;
                    ec.portraitFallback = missing;
                }
                ec.portrait.color = !e.Alive ? new Color(0.45f, 0.45f, 0.45f, 0.8f)
                    : (ec.portraitFallback ? MobTint(def.key) : Color.white);

                ec.name.text = e.name;
                ec.elem.text = WuXingUtil.Colored(def.element)
                    + "　<color=#E8C060>弱" + WuXingUtil.Names[(int)WuXingUtil.CounterOf(def.element)] + "</color>"
                    + "　<color=#9A9A9A>抗" + WuXingUtil.Names[(int)WuXingUtil.BeatenBy(def.element)] + "</color>";

                ec.hpText.text = e.hp + " / " + e.maxHp;
                float ek = e.maxHp > 0 ? Mathf.Clamp01(e.hp / (float)e.maxHp) : 0f;
                ec.hpFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(0f, 282f * ek), 22f);

                ec.targetMark.gameObject.SetActive(st.target == i && aliveCount > 1 && playerTurn);

                if (!e.Alive)
                {
                    ec.intent.text = "已 倒 下";
                    ec.intent.color = new Color(0.75f, 0.7f, 0.62f, 0.8f);
                }
                else
                {
                    ec.intent.color = e.intent != null && e.intent.big ? new Color(0.98f, 0.5f, 0.4f, 1f) : new Color(0.96f, 0.74f, 0.44f, 1f);
                    ec.intent.text = "下一招 · " + IntentText(e);
                }

                bool boss = def.boss && BattleManager.AngerMaxOf(e) > 0;
                ec.angerBg.gameObject.SetActive(boss);
                ec.angerText.gameObject.SetActive(boss);
                if (boss)
                {
                    int amax = BattleManager.AngerMaxOf(e);
                    float ak = Mathf.Clamp01(e.anger / (float)amax);
                    ec.angerFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(0f, 280f * ak), 8f);
                    ec.angerText.text = "怒气 " + e.anger + " / " + amax + "　（满怒放「" + BattleManager.BigNameOf(e) + "」）"
                        + (def.key == "jiuweihu" ? " · 第 " + (e.phase == 3 ? "三" : e.phase == 2 ? "二" : "一") + " 阶段" : "");
                }

                ec.intent.rectTransform.anchoredPosition = new Vector2(90f, boss ? 24f : 34f);
                string fx = BattleManager.FxSummary(e.fx);
                if (e.dodge > 0) fx = (fx.Length > 0 ? fx + "　" : "") + "伏行闪避·" + e.dodgeTurns;
                ec.fx.text = fx.Length > 0 ? "状态：" + fx : "";
            }

            // ---------- 异兽栏
            int caughtCount = 0, usedCount = st.beastsUsed != null ? st.beastsUsed.Count : 0;
            for (int i = 0; i < beastSlots.Length; i++)
            {
                var s = beastSlots[i];
                var bdef = BeastService.All[i];
                var card = BeastService.CardOfBeast(bdef.key);
                bool caught = bdef.Caught;
                bool used = st.BeastUsed(bdef.key);
                bool enough = card != null && card.cost <= st.lingshi;
                if (caught) caughtCount++;
                bool sel = selectedBeast == i;

                s.bg.sprite = UIFactory.Sliced(sel ? "UI/slot_sel" : "UI/slot", new Vector4(6, 6, 6, 6));
                if (!caught) s.bg.color = new Color(0.62f, 0.59f, 0.54f, 1f);
                else if (used) s.bg.color = new Color(0.74f, 0.72f, 0.68f, 1f);
                else if (!playerTurn || !enough) s.bg.color = new Color(0.86f, 0.84f, 0.80f, 1f);
                else s.bg.color = Color.white;

                Sprite sp = caught ? Resources.Load<Sprite>("Art/Beasts/" + bdef.key) : null;
                s.portrait.sprite = sp;
                s.portrait.enabled = sp != null;
                s.portrait.color = used ? new Color(0.62f, 0.62f, 0.62f, 0.95f) : Color.white;
                s.glyph.gameObject.SetActive(sp == null);
                s.glyph.text = caught ? "兽" : "？";
                s.glyph.color = caught ? Palette.InkSoft : new Color(0.32f, 0.30f, 0.27f, 1f);

                s.mask.gameObject.SetActive(used);
                s.usedTag.gameObject.SetActive(used);

                s.costOrb.gameObject.SetActive(caught && card != null);
                if (caught && card != null)
                {
                    s.cost.text = card.cost.ToString();
                    s.cost.color = enough ? Palette.White : new Color(1f, 0.62f, 0.52f, 1f);
                }
                bool hasElem = caught && card != null && card.element != WuXing.None;
                s.elemBg.gameObject.SetActive(hasElem);
                s.elem.text = hasElem ? WuXingUtil.Names[(int)card.element] : "";
                s.elem.color = hasElem ? WuXingUtil.ColorOf(card.element) : Palette.GoldLight;

                s.name.text = caught ? bdef.name : "？？？";
                s.name.color = caught ? Palette.Ink : new Color(0.30f, 0.28f, 0.25f, 1f);
                s.skill.text = caught ? (card != null ? card.name : "") : "未收服 · 不可用";
                s.skill.color = caught ? Palette.InkSoft : new Color(0.55f, 0.36f, 0.30f, 1f);
            }
            beastHint.text = "异兽栏 · 已收服 " + caughtCount + " / " + BeastService.All.Length + " · 已助战 " + usedCount
                + " 只（每只每场限一次，耗灵力；未收服的不可使用）";

            // ---------- 详情条 / 我方状态
            string myFx = BattleManager.FxSummary(st.playerFx);
            int nDmg = BattleManager.NormalAttackDamageNow;
            if (selectedBeast >= 0 && selectedBeast < BeastService.All.Length)
            {
                var bdef = BeastService.All[selectedBeast];
                var card = BeastService.CardOfBeast(bdef.key);
                if (!bdef.Caught)
                {
                    detailText.text = "<color=#F2D48E>「？？？ · " + bdef.mountain + "」</color>　尚未收服——在场景中战胜并录名后，方可在此召唤助战（每场每只限一次，耗灵力）。";
                }
                else if (card != null)
                {
                    bool used = st.BeastUsed(bdef.key);
                    if (used)
                        detailText.text = "<color=#F2D48E>「异兽助战 · " + bdef.name + " · " + card.name + "」</color>　" + card.desc
                            + "　<color=#B8B4A8>（本场已助战过，每场限一次）</color>";
                    else
                        detailText.text = "<color=#F2D48E>「异兽助战 · " + bdef.name + " · " + card.name + "」</color>　" + WuXingUtil.Colored(card.element)
                            + "　耗 " + card.cost + " 灵力　｜　" + card.desc
                            + "　<color=#B8B4A8>（再点一次召唤助战，本场限一次）</color>";
                }
            }
            else
            {
                var statusSb = new StringBuilder();
                statusSb.Append("我方：气血 ").Append(st.playerHp).Append("/").Append(st.playerHpMax);
                if (st.shield > 0) statusSb.Append("　护盾 ").Append(st.shield);
                statusSb.Append("　灵力 ").Append(st.lingshi).Append("/").Append(BeastService.LingshiCap);
                statusSb.Append("　挥击：").Append(st.normalAttackUsed ? "本回合已用" : "可用（" + nDmg + " 伤害 · 不耗灵力）");
                if (myFx.Length > 0) statusSb.Append("　状态：").Append(myFx);
                detailText.text = statusSb.ToString();
            }

            // ---------- 挥击
            bool canNormal = playerTurn && !st.normalAttackUsed;
            normalBtn.interactable = canNormal;
            if (normalLabel != null)
            {
                normalLabel.text = playerTurn
                    ? (st.normalAttackUsed ? "本回合已挥击" : "挥 击　" + nDmg + " 伤害（每回合 1 次 · 不耗灵力）")
                    : "挥 击　" + nDmg + " 伤害";
                normalLabel.color = canNormal ? Palette.White : new Color(1f, 1f, 1f, 0.45f);
            }

            // ---------- 底部
            playerHpText.text = "气血 " + st.playerHp + " / " + st.playerHpMax;
            float pk = st.playerHpMax > 0 ? Mathf.Clamp01(st.playerHp / (float)st.playerHpMax) : 0f;
            playerHpFill.rectTransform.sizeDelta = new Vector2(Mathf.Max(0f, 456f * pk), 24f);
            shieldText.text = st.shield > 0 ? "护盾 " + st.shield : "";
            lingText.text = "灵力 " + st.lingshi + " / " + BeastService.LingshiCap;
            beastCountText.text = "异兽 " + usedCount + " / " + caughtCount;
            endTurnBtn.gameObject.SetActive(playerTurn);
            fleeBtn.gameObject.SetActive(playerTurn);

            // ---------- 日志（最近 6 条）
            int start = Mathf.Max(0, st.log.Count - 6);
            var sb = new StringBuilder();
            for (int i = start; i < st.log.Count; i++)
            {
                if (i > start) sb.Append("\n");
                sb.Append(st.log[i]);
            }
            logText.text = sb.ToString();

            // ---------- 结算
            if (st.phase == BattleManager.Phase.Won || st.phase == BattleManager.Phase.Lost)
                ShowResult(st);
        }

        static string IntentText(BattleManager.EnemyInst e)
        {
            var mv = e.intent;
            if (mv == null) return "…";
            var sb = new StringBuilder();
            sb.Append("「").Append(mv.name).Append("」");
            if (mv.dmg > 0) sb.Append(mv.hits > 1 ? " " + mv.dmg + "×" + mv.hits : " " + mv.dmg);
            if (mv.healSelf > 0) sb.Append(" 回复 ").Append(mv.healSelf);
            if (mv.selfDodgeTurns > 0) sb.Append(" 闪避");
            if (!string.IsNullOrEmpty(mv.hitStatus))
            {
                switch (mv.hitStatus)
                {
                    case "stun": sb.Append(" · 眩晕"); break;
                    case "charm": sb.Append(" · 魅惑"); break;
                    case "poison": sb.Append(" · 中毒"); break;
                    case "burnP": sb.Append(" · 灼烧"); break;
                    case "atkdown": sb.Append(" · 攻-2"); break;
                    case "hitdown": sb.Append(" · 命中-30%"); break;
                }
            }
            return sb.ToString();
        }

        // ============================================================ 结算
        void EnsureResultPanel()
        {
            if (resultPanel != null) return;
            resultPanel = UIFactory.Rect(root, "Result", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            resultPanel.offsetMin = Vector2.zero;
            resultPanel.offsetMax = Vector2.zero;
            resultDim = UIFactory.FullImage(resultPanel, "RDim", null, new Color(0.04f, 0.03f, 0.02f, 0.72f), raycast: true);

            var box = UIFactory.CenterRect(resultPanel, "RBox", Vector2.zero, new Vector2(920f, 700f));
            var bg = box.gameObject.AddComponent<Image>();
            bg.sprite = UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10));
            bg.type = Image.Type.Sliced;
            bg.raycastTarget = true;

            resultTitle = UIFactory.CenterText(box, "RTitle", "", 48, Palette.GoldLight, TextAnchor.MiddleCenter,
                new Vector2(0f, 290f), new Vector2(600f, 62f), font, true, FontStyle.Bold);

            resultPortraitBg = UIFactory.CenterImage(box, "RPortraitBg", UIFactory.Sliced("UI/slot", new Vector4(6, 6, 6, 6)), Color.white,
                new Vector2(0f, 186f), new Vector2(156f, 156f));
            resultPortraitBg.type = Image.Type.Sliced;
            resultPortraitBg.raycastTarget = false;
            resultPortrait = UIFactory.CenterImage(resultPortraitBg.transform, "RPortrait", null, Color.white, Vector2.zero, new Vector2(144f, 144f));
            resultPortrait.preserveAspect = true;
            resultPortrait.raycastTarget = false;

            resultCap = UIFactory.CenterText(box, "RCap", "", 34, new Color(0.96f, 0.80f, 0.46f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0f, 78f), new Vector2(860f, 46f), font, true, FontStyle.Bold);

            resultBody = UIFactory.CenterText(box, "RBody", "", 23, Palette.ParchmentLight, TextAnchor.UpperCenter,
                new Vector2(0f, -58f), new Vector2(840f, 200f), font, false, FontStyle.Normal, 1.4f);

            resultBtn = UIFactory.Button(box, "ROk", "离 开", new Vector2(280f, 68f), new Vector2(0.5f, 0.5f), new Vector2(0f, -288f),
                font, 30, Palette.White, OnResultOk, true, true);
        }

        void ShowResult(BattleManager.State st)
        {
            EnsureResultPanel();
            bool won = st.phase == BattleManager.Phase.Won;
            var def = st.Def;
            resultDim.color = won ? new Color(0.04f, 0.03f, 0.02f, 0.72f) : new Color(0.10f, 0.03f, 0.02f, 0.80f);
            resultTitle.text = won ? "战 胜" : "败 北";
            resultTitle.color = won ? Palette.GoldLight : new Color(0.92f, 0.56f, 0.46f, 1f);

            bool showPortrait = won;
            resultPortraitBg.gameObject.SetActive(showPortrait);
            resultCap.gameObject.SetActive(showPortrait);
            if (won)
            {
                bool missingPic;
                var sprite = LoadBeastSprite(def, out missingPic);
                resultPortrait.sprite = sprite;
                resultPortrait.enabled = sprite != null;
                resultPortrait.color = missingPic ? MobTint(def.key) : Color.white;
                resultCap.text = def.mob ? def.name + " · 已 击 退"
                    : (st.firstCatch ? "山海经录 · " + def.name + "之名已录" : def.name + " · 再 战 告 捷");
            }

            var sb = new StringBuilder();
            if (won)
            {
                sb.Append("<color=#E8C060>掉落</color>　");
                if (st.rewards.Count == 0) sb.Append("无");
                else
                {
                    for (int i = 0; i < st.rewards.Count; i++)
                    {
                        if (i > 0) sb.Append("、");
                        var r = st.rewards[i];
                        sb.Append(r.name).Append(" ×").Append(r.count);
                    }
                    bool anyLost = st.rewards.Exists(r => r.lost);
                    if (anyLost) sb.Append("　<color=#E06A5A>（行囊已满，部分未能放入）</color>");
                }
                sb.Append("\n<color=#E8C060>铜钱</color>　+").Append(st.coinsGained).Append(" 文");
                if (st.firstCatch && st.newSkillUnlocked)
                {
                    var card = BeastService.Card(st.newSkillKey);
                    string cn = card != null ? card.name : st.newSkillKey;
                    int cost = card != null ? card.cost : 2;
                    sb.Append("\n<color=#E8C060>异兽助战</color>　解锁「").Append(cn).Append("」：战斗中召唤「").Append(def.name)
                      .Append("」助战（耗 ").Append(cost).Append(" 灵力，每场限一次）。");
                }
                else if (st.firstCatch)
                {
                    sb.Append("\n<color=#E8C060>异兽</color>　已收录，可在手札 · 山海经页查看。");
                }
                sb.Append("\n气血保留：").Append(st.playerHp).Append(" / ").Append(st.playerHpMax)
                  .Append("　<color=#9A9A9A>（带入下一场；休息或进食可回复）</color>");
            }
            else if (storyMode)
            {
                sb.Append("你败下阵来……\n故事将退回上一处 checkpoint，可整装后再来。\n")
                  .Append("<color=#9A9A9A>气血仅余 ").Append(PlayerStats.Hp).Append(" / ").Append(st.playerHpMax)
                  .Append("；出战后可在归庐休息回满气血与体力，或食用食物回复。</color>");
            }
            else
            {
                int coins = PlayerStats.Coins;
                int after = Mathf.FloorToInt(coins * 0.9f);
                if (GameSettings.IsEasy)
                    sb.Append("昏迷中……你被路人抬回了招摇村。\n轻松难度：没有散失铜钱，气血耗尽而败。\n")
                      .Append("<color=#9A9A9A>醒来后气血仅余 ").Append(PlayerStats.Hp).Append(" / ").Append(st.playerHpMax)
                      .Append("；可在归庐休息回满气血与体力，或食用食物回复。</color>");
                else
                    sb.Append("昏迷中……你被路人抬回了招摇村。\n散失了一成铜钱（-").Append(coins - after).Append(" 文），气血耗尽而败。\n")
                      .Append("<color=#9A9A9A>醒来后气血仅余 ").Append(PlayerStats.Hp).Append(" / ").Append(st.playerHpMax)
                      .Append("；可在归庐休息回满气血与体力，或食用食物回复。</color>");
            }
            resultBody.text = sb.ToString();
            resultPanel.gameObject.SetActive(true);
            resultPanel.SetAsLastSibling();
        }

        void OnResultOk()
        {
            var st = BattleManager.Cur;
            bool won = st != null && st.phase == BattleManager.Phase.Won;
            string key = st != null ? st.Def.key : null;
            if (resultPanel != null) resultPanel.gameObject.SetActive(false);
            if (storyMode)
            {
                var cb = storyCallback;
                storyCallback = null;
                if (map != null)
                {
                    if (won) map.NotifyBeastCaught(key);
                    map.RequestSave();
                }
                Close();
                cb?.Invoke(won);
                return;
            }
            if (won)
            {
                if (map != null) map.NotifyBeastCaught(key);
                if (map != null) map.RequestSave();
                Close();
            }
            else
            {
                // 气血已在 Lose 中结算（普通 30% / 轻松 50%）；普通难度扣一成铜钱并送回招摇村
                if (!GameSettings.IsEasy) PlayerStats.Coins = Mathf.FloorToInt(PlayerStats.Coins * 0.9f);
                if (map != null)
                {
                    map.RequestSave();
                    Close();
                    map.OnBattleDefeat();
                }
                else Close();
            }
        }
    }
}
