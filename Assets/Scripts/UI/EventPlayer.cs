using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>
    /// 心事件 / 主线剧情播放器（运行时构建）：读取 Resources/Story 下的剧本。
    /// npc1~npc15 对应 15 位村民（0~14），立绘为 Resources/Art/Portraits/villagerN 的动漫立绘（可带表情差分 villagerN_expr）。
    /// 文游式演出：立绘始终居中放大为半身，下半身藏在对话框后面；主角不显示立绘（只显示名字牌）。
    /// 指令：@title / @bg / @show npcK [expr] / @hide / @name / @wait / @reward / @choice / @item / @flag /
    ///       @if flag|notflag|aff|item ... / @endif / @battle / @sfx / @shake / @checkpoint / @end。
    /// 文游 2.0：L 或滚轮上滚打开对话记录，A 自动播放，长按 Ctrl / 「快进」已读加速，文本速度跟随设置。
    /// </summary>
    public class EventPlayer : MonoBehaviour
    {
        enum EntryType { Dialogue, Title, Bg, Show, Hide, Name, Wait, Reward, Choice, End, Item, Flag, If, EndIf, Battle, Sfx, Shake, Checkpoint }

        class ChoiceOption
        {
            public string text = "";
            public int delta;
            public int target = -1; // -1 = 默认事件村民，-2 = 不加好感
            public string itemId = "";
            public int itemCount = 1;
            public string flag = "";
        }

        class Entry
        {
            public EntryType type;
            public string speaker = "";
            public string text = "";
            public string key = "";
            public string arg = "";
            public int intVal;
            public int jump = -1;
            public float seconds;
            public List<ChoiceOption> options;
        }

        class Portrait
        {
            public string key;
            public int index;
            public string expr = "neutral";
            public RectTransform root;
            public readonly List<Image> layers = new List<Image>();
        }

        struct BgLook
        {
            public Sprite sprite;
            public Color tint;
            public BgLook(Sprite s, Color c) { sprite = s; tint = c; }
        }

        // 文游式半身立绘：整张图高 1300，顶边贴在屏幕上方（距顶边 36），
        // 对话框顶边在 -165，因此人物只露出上半身（约到腰胯），下半身藏在对话框后面。
        const float AnimeHeight = 1300f;
        const float AnimeTopGap = 36f;
        const float TypeSpeed = 40f;
        const int MaxChoices = 4;

        static readonly char[] Separators = { ' ', '\t', '　' };
        // 非说话人立绘明显压暗，突出正在说话的一方
        static readonly Color DimColor = new Color(0.34f, 0.33f, 0.40f, 1f);

        RectTransform root;
        CanvasGroup group;
        Image bgBack;
        Image bgFront;
        Color bgBackTint = Color.white, bgFrontTint = Color.white;
        Button clickCatcher;
        RectTransform portraitsRoot;
        RectTransform dialoguePanel;
        RectTransform titleBg;
        Text titleText;
        Image speakerPlate;
        Text speakerText;
        Text bodyText;
        Text continueHint;
        Button skipButton, fastButton, logButton;
        RectTransform rewardBanner;
        Text rewardText;
        readonly List<Button> choiceBtns = new List<Button>();
        readonly List<Text> choiceTexts = new List<Text>();

        // 对话记录
        RectTransform logPanel;
        ScrollRect logScroll;
        RectTransform logContent;
        Text logText;

        // 章末回顾卡
        RectTransform summaryPanel;
        Text summaryTitle, summaryBody, summaryNext;
        Button summaryBtn;
        bool summaryClicked, summaryOpen;

        GameStateManager state;
        MapController map;
        readonly Dictionary<string, Portrait> portraits = new Dictionary<string, Portrait>();
        readonly Dictionary<string, string> names = new Dictionary<string, string>();
        readonly List<Entry> entries = new List<Entry>();
        readonly HashSet<string> grantedRewards = new HashSet<string>();
        readonly List<string> lineLog = new List<string>();

        bool advanceRequested, skipRequested, lineActive, lineRevealed, bound;
        bool readOnly, isReadScript, fastToggle, autoPlay, logOpen;
        float autoTimer, shakeUntil;
        int choicePicked = -1;
        int defaultAffinityTarget = -1;
        int checkpointIdx = -1;
        string currentSpeakerKey;

        public bool IsPlaying { get; private set; }

        public static EventPlayer Build(Transform parent)
        {
            var rt = UIFactory.Rect(parent, "EventPlayer", Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var player = rt.gameObject.AddComponent<EventPlayer>();
            player.root = rt;
            player.group = rt.gameObject.AddComponent<CanvasGroup>();
            player.group.alpha = 1f;

            player.bgBack = UIFactory.FullImage(rt, "BgBack", null, Color.white);
            player.bgFront = UIFactory.FullImage(rt, "BgFront", null, new Color(1f, 1f, 1f, 0f));

            var catcher = UIFactory.FullImage(rt, "ClickCatcher", null, new Color(0f, 0f, 0f, 0f), raycast: true);
            player.clickCatcher = catcher.gameObject.AddComponent<Button>();
            player.clickCatcher.transition = Selectable.Transition.None;

            player.portraitsRoot = UIFactory.Rect(rt, "Portraits", Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            player.portraitsRoot.offsetMin = Vector2.zero;
            player.portraitsRoot.offsetMax = Vector2.zero;

            player.titleBg = UIFactory.Rect(rt, "TitlePlate", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(56f, -34f), new Vector2(360f, 64f));
            var titleImg = player.titleBg.gameObject.AddComponent<Image>();
            titleImg.sprite = UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10));
            titleImg.type = Image.Type.Sliced;
            titleImg.raycastTarget = false;
            player.titleText = UIFactory.StretchText(player.titleBg, "TitleText", "", 34, Palette.GoldLight, TextAnchor.MiddleCenter,
                AppFonts.Story, new Vector4(24f, 4f, 24f, 4f), true);
            player.titleText.GetComponent<FontMarker>().story = true;
            player.titleBg.gameObject.SetActive(false);

            var panel = UIFactory.Image(rt, "DialoguePanel", UIFactory.Sliced("UI/panel_story", new Vector4(14, 14, 14, 14)),
                Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -330f), new Vector2(1600f, 330f));
            panel.type = Image.Type.Sliced;
            panel.raycastTarget = false;
            player.dialoguePanel = panel.rectTransform;

            player.speakerPlate = UIFactory.Image(panel.transform, "SpeakerPlate", UIFactory.Sliced("UI/name_plate", new Vector4(10, 10, 10, 10)),
                Color.white, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(80f, 4f), new Vector2(260f, 56f));
            player.speakerPlate.type = Image.Type.Sliced;
            player.speakerPlate.raycastTarget = false;
            player.speakerText = UIFactory.StretchText(player.speakerPlate.transform, "SpeakerText", "", 30, Palette.GoldLight,
                TextAnchor.MiddleCenter, AppFonts.UI, new Vector4(16f, 2f, 16f, 2f), false, FontStyle.Bold);
            player.speakerText.resizeTextForBestFit = true;
            player.speakerText.resizeTextMinSize = 18;
            player.speakerText.resizeTextMaxSize = 30;

            player.bodyText = UIFactory.StretchText(panel.transform, "BodyText", "", 36, Palette.Ink, TextAnchor.UpperLeft,
                AppFonts.Story, new Vector4(80f, 44f, 80f, 62f), false, FontStyle.Normal, 1.25f);
            player.bodyText.GetComponent<FontMarker>().story = true;

            player.continueHint = UIFactory.Text(panel.transform, "ContinueHint", "▼ 点击 / 空格 继续　A 自动　L 记录", 22, Palette.InkLight,
                TextAnchor.LowerRight, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-52f, 24f), new Vector2(620f, 36f), AppFonts.UI);
            player.continueHint.gameObject.SetActive(false);

            player.skipButton = UIFactory.Button(rt, "SkipButton", "跳过 »", new Vector2(170f, 52f), new Vector2(1f, 1f),
                new Vector2(-120f, -50f), AppFonts.UI, 26, Palette.Ink, null, false);
            player.fastButton = UIFactory.Button(rt, "FastButton", "快进 »", new Vector2(150f, 52f), new Vector2(1f, 1f),
                new Vector2(-296f, -50f), AppFonts.UI, 24, Palette.Ink, null, false);
            player.logButton = UIFactory.Button(rt, "LogButton", "记录 L", new Vector2(140f, 52f), new Vector2(1f, 1f),
                new Vector2(-464f, -50f), AppFonts.UI, 24, Palette.Ink, null, false);

            // 玩家选项（显示在对话框内，点击后结算好感并继续）
            for (int c = 0; c < MaxChoices; c++)
            {
                int ci = c;
                var cb = UIFactory.Button(rt, "Choice" + c, "", new Vector2(1180f, 58f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, -226f - c * 66f), AppFonts.UI, 27, Palette.Ink, () => { if (player.choicePicked < 0) player.choicePicked = ci; }, false);
                var lbl = cb.GetComponentInChildren<Text>();
                if (lbl != null)
                {
                    lbl.alignment = TextAnchor.MiddleLeft;
                    lbl.horizontalOverflow = HorizontalWrapMode.Wrap;
                    lbl.verticalOverflow = VerticalWrapMode.Truncate;
                    lbl.rectTransform.offsetMin = new Vector2(40f, 4f);
                    lbl.rectTransform.offsetMax = new Vector2(-40f, -4f);
                }
                cb.gameObject.SetActive(false);
                player.choiceBtns.Add(cb);
                player.choiceTexts.Add(lbl);
            }

            // 奖励横幅（获得新配方时弹出，点击后继续）
            player.rewardBanner = UIFactory.Rect(rt, "RewardBanner", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(760f, 128f));
            var rbImg = player.rewardBanner.gameObject.AddComponent<Image>();
            rbImg.sprite = UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10));
            rbImg.type = Image.Type.Sliced;
            rbImg.raycastTarget = false;
            player.rewardText = UIFactory.StretchText(player.rewardBanner, "RewardText", "", 34, Palette.GoldLight, TextAnchor.MiddleCenter,
                AppFonts.UI, new Vector4(30f, 10f, 30f, 10f), true, FontStyle.Bold);
            player.rewardBanner.gameObject.SetActive(false);

            BuildLogPanel(player);
            BuildSummaryPanel(player);

            rt.gameObject.SetActive(false);
            return player;
        }

        static void BuildLogPanel(EventPlayer player)
        {
            var lp = UIFactory.CenterRect(player.root, "LogPanel", Vector2.zero, new Vector2(1420f, 780f));
            var bg = lp.gameObject.AddComponent<Image>();
            bg.sprite = UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10));
            bg.type = Image.Type.Sliced;
            bg.color = new Color(1f, 1f, 1f, 0.96f);
            bg.raycastTarget = true;
            player.logPanel = lp;

            UIFactory.CenterText(lp, "LogTitle", "对 话 记 录　（L / Esc 关闭 · 滚轮翻阅）", 28, Palette.GoldLight, TextAnchor.MiddleCenter,
                new Vector2(0f, 344f), new Vector2(900f, 40f), AppFonts.UI, true, FontStyle.Bold);

            var viewport = UIFactory.CenterRect(lp, "LogViewport", new Vector2(0f, -14f), new Vector2(1320f, 620f));
            var vpImg = viewport.gameObject.AddComponent<Image>();
            vpImg.color = new Color(0f, 0f, 0f, 0.01f);
            vpImg.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();

            player.logContent = UIFactory.Rect(viewport, "Content", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 120f));
            var txt = player.logContent.gameObject.AddComponent<Text>();
            txt.font = AppFonts.UI;
            txt.fontSize = 25;
            txt.color = Palette.ParchmentLight;
            txt.alignment = TextAnchor.UpperLeft;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.lineSpacing = 1.35f;
            txt.supportRichText = true;
            txt.raycastTarget = false;
            txt.text = "";
            player.logText = txt;
            var fitter = player.logContent.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = lp.gameObject.AddComponent<ScrollRect>();
            sr.viewport = viewport;
            sr.content = player.logContent;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 55f;
            sr.inertia = false;
            player.logScroll = sr;

            lp.gameObject.SetActive(false);
        }

        static void BuildSummaryPanel(EventPlayer player)
        {
            var sp = UIFactory.Rect(player.root, "SummaryCard", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            sp.offsetMin = Vector2.zero;
            sp.offsetMax = Vector2.zero;
            UIFactory.FullImage(sp, "SumDim", null, new Color(0.05f, 0.04f, 0.03f, 0.80f), raycast: true);
            var box = UIFactory.CenterRect(sp, "SumBox", Vector2.zero, new Vector2(1040f, 660f));
            var bg = box.gameObject.AddComponent<Image>();
            bg.sprite = UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10));
            bg.type = Image.Type.Sliced;
            bg.raycastTarget = true;

            player.summaryTitle = UIFactory.CenterText(box, "SumTitle", "本章纪要", 42, Palette.GoldLight, TextAnchor.MiddleCenter,
                new Vector2(0f, 262f), new Vector2(900f, 56f), AppFonts.UI, true, FontStyle.Bold);
            var line = UIFactory.CenterImage(box, "SumLine", null, new Color(0.85f, 0.72f, 0.45f, 0.35f), new Vector2(0f, 218f), new Vector2(860f, 2f));
            line.raycastTarget = false;
            player.summaryBody = UIFactory.CenterText(box, "SumBody", "", 26, Palette.ParchmentLight, TextAnchor.UpperLeft,
                new Vector2(0f, 56f), new Vector2(880f, 300f), AppFonts.UI, false, FontStyle.Normal, 1.45f);
            player.summaryNext = UIFactory.CenterText(box, "SumNext", "", 24, Palette.GoldLight, TextAnchor.UpperCenter,
                new Vector2(0f, -168f), new Vector2(880f, 100f), AppFonts.UI, false, FontStyle.Normal, 1.35f);
            player.summaryBtn = UIFactory.Button(box, "SumOk", "继 续", new Vector2(260f, 66f), new Vector2(0.5f, 0.5f), new Vector2(0f, -258f),
                AppFonts.UI, 30, Palette.White, () => { player.summaryClicked = true; }, true, true);
            player.summaryPanel = sp;
            sp.gameObject.SetActive(false);
        }

        void Bind()
        {
            if (bound) return;
            bound = true;
            if (clickCatcher != null) clickCatcher.onClick.AddListener(() => { if (!logOpen && !summaryOpen) advanceRequested = true; });
            if (skipButton != null) skipButton.onClick.AddListener(() => skipRequested = true);
            if (fastButton != null) fastButton.onClick.AddListener(() => { fastToggle = !fastToggle; });
            if (logButton != null) logButton.onClick.AddListener(ToggleLog);
        }

        // ------------------------------------------------------------ 入口
        public IEnumerator Play(HeartEventDef def, MapController controller)
        {
            if (root == null || def == null) yield break;
            yield return PlayInternal("Story/HeartEvents/he_" + def.npcIndex + "_" + def.stage, def.title,
                def.rewardRecipe, def.npcIndex, controller, false);
        }

        /// <summary>播放任意剧本（主线章节等），resourcePath 相对 Resources，如 "Story/Main/ch_01_a"。</summary>
        public IEnumerator PlayMain(string resourcePath, MapController controller, int defaultAffinityTarget = -1)
        {
            if (root == null || string.IsNullOrEmpty(resourcePath)) yield break;
            yield return PlayInternal(resourcePath, "", "", defaultAffinityTarget, controller, false);
        }

        /// <summary>手札回看：只读播放，不写旗标、不发物品 / 配方、不改好感、不触发战斗。</summary>
        public IEnumerator PlayReadOnly(string resourcePath, string title, MapController controller)
        {
            if (root == null || string.IsNullOrEmpty(resourcePath)) yield break;
            yield return PlayInternal(resourcePath, string.IsNullOrEmpty(title) ? "回 看" : title, "", -1, controller, true);
        }

        static string SeenFlag(string resourcePath) => "evseen_" + (resourcePath ?? "").Replace("/", "_");

        IEnumerator PlayInternal(string resourcePath, string fallbackTitle, string fallbackReward, int affinityTarget, MapController controller, bool readOnlyMode)
        {
            state = GameStateManager.EnsureInstance();
            map = controller;
            defaultAffinityTarget = affinityTarget;
            readOnly = readOnlyMode;
            isReadScript = readOnly || InventoryManager.HasFlag(SeenFlag(resourcePath));
            Bind();

            IsPlaying = true;
            root.anchoredPosition = Vector2.zero;
            root.SetAsLastSibling();
            root.gameObject.SetActive(true);
            group.alpha = 0f;
            group.blocksRaycasts = true;
            advanceRequested = false;
            skipRequested = false;
            lineActive = false;
            lineRevealed = false;
            choicePicked = -1;
            currentSpeakerKey = null;
            checkpointIdx = -1;
            fastToggle = false;
            autoPlay = GameSettings.AutoPlay;
            logOpen = false;
            summaryOpen = false;
            autoTimer = 0f;
            shakeUntil = 0f;
            grantedRewards.Clear();
            lineLog.Clear();
            if (logPanel != null) logPanel.gameObject.SetActive(false);
            if (summaryPanel != null) summaryPanel.gameObject.SetActive(false);
            if (dialoguePanel != null) dialoguePanel.gameObject.SetActive(true);
            if (portraitsRoot != null) portraitsRoot.gameObject.SetActive(true);
            if (skipButton != null) skipButton.gameObject.SetActive(true);
            if (fastButton != null) fastButton.gameObject.SetActive(true);
            if (logButton != null) logButton.gameObject.SetActive(true);

            bgBackTint = Color.white; bgFrontTint = Color.white;
            if (bgBack != null) { bgBack.sprite = null; bgBack.color = Color.white; }
            if (bgFront != null) { bgFront.sprite = null; bgFront.color = new Color(1f, 1f, 1f, 0f); }
            if (titleBg != null) titleBg.gameObject.SetActive(false);
            if (continueHint != null) continueHint.gameObject.SetActive(false);
            if (rewardBanner != null) rewardBanner.gameObject.SetActive(false);
            for (int c = 0; c < choiceBtns.Count; c++) choiceBtns[c].gameObject.SetActive(false);
            ClearAllPortraits();
            portraits.Clear();

            names.Clear();
            names["player"] = string.IsNullOrWhiteSpace(state.nickname) ? "拾遗" : state.nickname.Trim();
            for (int n = 1; n <= VillagerService.Count; n++) names["npc" + n] = VillagerService.Get(n - 1).name;

            entries.Clear();
            var asset = Resources.Load<TextAsset>(resourcePath);
            if (asset != null)
            {
                Parse(asset.text);
            }
            else
            {
                Debug.LogWarning("[山海经录] 找不到剧本: Resources/" + resourcePath + ".txt");
                if (!string.IsNullOrEmpty(fallbackTitle))
                {
                    entries.Add(new Entry { type = EntryType.Title, text = fallbackTitle });
                    entries.Add(new Entry { type = EntryType.Dialogue, speaker = "旁白", text = "（这里本该有一段故事，可惜剧本暂时遗失了。）" });
                    if (!string.IsNullOrEmpty(fallbackReward))
                        entries.Add(new Entry { type = EntryType.Reward, key = fallbackReward });
                }
                entries.Add(new Entry { type = EntryType.End });
            }

            float t = 0f;
            while (t < 0.3f)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(t / 0.3f);
                yield return null;
            }
            group.alpha = 1f;

            bool ended = false;
            int i = 0;
            while (i < entries.Count && !ended)
            {
                if (skipRequested) break;
                var e = entries[i++];
                switch (e.type)
                {
                    case EntryType.Title:
                        if (!readOnly || string.IsNullOrEmpty(fallbackTitle)) ApplyTitle(e.text);
                        else ApplyTitle(fallbackTitle);
                        break;
                    case EntryType.Bg:
                        yield return ApplyBg(e.arg);
                        break;
                    case EntryType.Show:
                        DoShow(e.key, e.arg);
                        break;
                    case EntryType.Hide:
                        DoHide(e.key);
                        break;
                    case EntryType.Name:
                        ApplyName(e.key, e.text);
                        break;
                    case EntryType.Wait:
                        advanceRequested = false;
                        yield return WaitRealtime(e.seconds);
                        advanceRequested = false;
                        break;
                    case EntryType.Reward:
                        if (!readOnly && GrantReward(e.key))
                            yield return ShowReward(e.key);
                        break;
                    case EntryType.Item:
                        if (!readOnly) GrantItem(e.key, e.intVal);
                        break;
                    case EntryType.Flag:
                        if (!readOnly) InventoryManager.SetFlag(e.key);
                        break;
                    case EntryType.If:
                        if (!EvalCondition(e)) i = e.jump >= 0 ? e.jump + 1 : entries.Count;
                        break;
                    case EntryType.EndIf:
                        break;
                    case EntryType.Sfx:
                        if (!readOnly) AudioService.PlaySfx(e.key);
                        break;
                    case EntryType.Shake:
                        if (!readOnly) shakeUntil = Time.unscaledTime + 0.5f;
                        break;
                    case EntryType.Checkpoint:
                        checkpointIdx = i;
                        break;
                    case EntryType.Battle:
                        if (!readOnly)
                        {
                            yield return RunBattle(e);
                            if (battleLost)
                            {
                                battleLost = false;
                                if (checkpointIdx >= 0) i = checkpointIdx;
                            }
                        }
                        break;
                    case EntryType.Choice:
                        yield return RunChoice(e);
                        if (skipRequested) ended = true;
                        break;
                    case EntryType.End:
                        ended = true;
                        break;
                    case EntryType.Dialogue:
                        yield return PlayLine(e);
                        if (skipRequested) ended = true;
                        break;
                }
            }

            // 跳过或提前结束时，把剧本里尚未发放的配方奖励补发
            if (skipRequested && !readOnly)
            {
                for (int k = 0; k < entries.Count; k++)
                    if (entries[k].type == EntryType.Reward) GrantReward(entries[k].key);
                if (!string.IsNullOrEmpty(fallbackReward)) GrantReward(fallbackReward);
            }

            // 剧本播完（或跳过）记为已读，供下次 Ctrl 快进
            if (!readOnly && !string.IsNullOrEmpty(resourcePath)) InventoryManager.SetFlag(SeenFlag(resourcePath));

            if (logPanel != null) logPanel.gameObject.SetActive(false);
            logOpen = false;
            lineActive = false;
            choicePicked = -1;
            for (int c = 0; c < choiceBtns.Count; c++) choiceBtns[c].gameObject.SetActive(false);
            if (continueHint != null) continueHint.gameObject.SetActive(false);
            if (rewardBanner != null) rewardBanner.gameObject.SetActive(false);
            root.anchoredPosition = Vector2.zero;

            t = 0f;
            while (t < 0.3f)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = 1f - Mathf.Clamp01(t / 0.3f);
                yield return null;
            }
            group.alpha = 0f;
            ClearAllPortraits();
            portraits.Clear();
            root.gameObject.SetActive(false);
            IsPlaying = false;
        }

        // ------------------------------------------------------------ 章末回顾卡
        /// <summary>主线章末回顾卡：本章纪要 + 下一章预告 + 已收异兽 x/9；点击按钮后结束。</summary>
        public IEnumerator ShowSummaryCard(string title, string body, string nextLine, string buttonText = "继 续")
        {
            if (root == null) yield break;
            Bind();
            if (summaryTitle != null) summaryTitle.text = string.IsNullOrEmpty(title) ? "本章纪要" : title;
            if (summaryBody != null) summaryBody.text = body ?? "";
            if (summaryNext != null) summaryNext.text = nextLine ?? "";
            if (summaryBtn != null)
            {
                var lbl = summaryBtn.GetComponentInChildren<Text>();
                if (lbl != null) lbl.text = buttonText;
            }
            summaryClicked = false;
            summaryOpen = true;
            IsPlaying = true;
            advanceRequested = false;
            skipRequested = false;
            group.blocksRaycasts = true;
            root.SetAsLastSibling();
            root.gameObject.SetActive(true);

            if (dialoguePanel != null) dialoguePanel.gameObject.SetActive(false);
            if (titleBg != null) titleBg.gameObject.SetActive(false);
            if (portraitsRoot != null) portraitsRoot.gameObject.SetActive(false);
            if (skipButton != null) skipButton.gameObject.SetActive(false);
            if (fastButton != null) fastButton.gameObject.SetActive(false);
            if (logButton != null) logButton.gameObject.SetActive(false);
            if (continueHint != null) continueHint.gameObject.SetActive(false);
            if (logPanel != null) logPanel.gameObject.SetActive(false);
            if (summaryPanel != null) summaryPanel.gameObject.SetActive(true);

            float t = 0f;
            while (t < 0.25f)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(t / 0.25f);
                yield return null;
            }
            group.alpha = 1f;
            while (!summaryClicked && !skipRequested) yield return null;

            t = 0f;
            while (t < 0.2f)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = 1f - Mathf.Clamp01(t / 0.2f);
                yield return null;
            }
            group.alpha = 0f;
            if (summaryPanel != null) summaryPanel.gameObject.SetActive(false);
            if (dialoguePanel != null) dialoguePanel.gameObject.SetActive(true);
            if (portraitsRoot != null) portraitsRoot.gameObject.SetActive(true);
            if (skipButton != null) skipButton.gameObject.SetActive(true);
            if (fastButton != null) fastButton.gameObject.SetActive(true);
            if (logButton != null) logButton.gameObject.SetActive(true);
            summaryOpen = false;
            skipRequested = false;
            root.gameObject.SetActive(false);
            IsPlaying = false;
        }

        void ClearAllPortraits()
        {
            foreach (var kv in new List<KeyValuePair<string, Portrait>>(portraits))
                RemovePortrait(kv.Key);
        }

        // ------------------------------------------------------------ 解析剧本
        void Parse(string content)
        {
            entries.Clear();
            var lines = content.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            foreach (var raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#' || line[0] == '＃') continue;

                if (line[0] == '@' || line[0] == '＠')
                {
                    string body = line.Substring(1).Trim();
                    int sp = body.IndexOfAny(Separators);
                    string cmd = (sp < 0 ? body : body.Substring(0, sp)).ToLowerInvariant();
                    string rest = sp < 0 ? "" : body.Substring(sp + 1).Trim();

                    switch (cmd)
                    {
                        case "title":
                            entries.Add(new Entry { type = EntryType.Title, text = rest });
                            break;
                        case "bg":
                            entries.Add(new Entry { type = EntryType.Bg, arg = rest.ToLowerInvariant() });
                            break;
                        case "show":
                        {
                            var parts = SplitTokens(rest);
                            if (parts.Length == 0) { Warn(line); break; }
                            string key = parts[0].ToLowerInvariant();
                            if (key != "player" && !IsNpcKey(key)) { Warn(line); break; }
                            string second = parts.Length > 1 ? parts[1].ToLowerInvariant() : "";
                            string expr = IsExpression(second) ? second : "neutral";
                            entries.Add(new Entry { type = EntryType.Show, key = key, arg = expr });
                            break;
                        }
                        case "expr":
                        {
                            var parts = SplitTokens(rest);
                            if (parts.Length < 2) { Warn(line); break; }
                            string key = parts[0].ToLowerInvariant();
                            if (!IsNpcKey(key)) { Warn(line); break; }
                            string expr = parts[1].ToLowerInvariant();
                            if (!IsExpression(expr)) { Warn(line); break; }
                            entries.Add(new Entry { type = EntryType.Show, key = key, arg = expr });
                            break;
                        }
                        case "hide":
                        {
                            var parts = SplitTokens(rest);
                            entries.Add(new Entry { type = EntryType.Hide, key = parts.Length > 0 ? parts[0].ToLowerInvariant() : "" });
                            break;
                        }
                        case "name":
                        {
                            var parts = SplitTokens(rest);
                            if (parts.Length < 2) { Warn(line); break; }
                            string key = parts[0].ToLowerInvariant();
                            string display = rest.Substring(parts[0].Length).Trim();
                            if (display.Length == 0) { Warn(line); break; }
                            entries.Add(new Entry { type = EntryType.Name, key = key, text = display });
                            break;
                        }
                        case "wait":
                        {
                            if (float.TryParse(rest, NumberStyles.Float, CultureInfo.InvariantCulture, out float sec))
                                entries.Add(new Entry { type = EntryType.Wait, seconds = Mathf.Clamp(sec, 0f, 30f) });
                            else
                                Warn(line);
                            break;
                        }
                        case "reward":
                        {
                            var parts = SplitTokens(rest);
                            if (parts.Length == 0) { Warn(line); break; }
                            entries.Add(new Entry { type = EntryType.Reward, key = parts[0] });
                            break;
                        }
                        case "item":
                        {
                            var parts = SplitTokens(rest);
                            if (parts.Length == 0) { Warn(line); break; }
                            int n = 1;
                            if (parts.Length > 1) int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out n);
                            entries.Add(new Entry { type = EntryType.Item, key = parts[0], intVal = Mathf.Clamp(n, 1, 99) });
                            break;
                        }
                        case "flag":
                        {
                            var parts = SplitTokens(rest);
                            if (parts.Length == 0) { Warn(line); break; }
                            entries.Add(new Entry { type = EntryType.Flag, key = parts[0] });
                            break;
                        }
                        case "if":
                        {
                            var parts = SplitTokens(rest);
                            if (parts.Length == 0) { Warn(line); break; }
                            string cond = parts[0].ToLowerInvariant();
                            if (cond == "flag" || cond == "notflag")
                            {
                                if (parts.Length < 2) { Warn(line); break; }
                                entries.Add(new Entry { type = EntryType.If, key = cond, arg = parts[1] });
                            }
                            else if (cond == "aff" || cond == "item")
                            {
                                if (parts.Length < 4 || !int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int cmp))
                                { Warn(line); break; }
                                string op = parts[2];
                                if (op != ">=" && op != "<=" && op != ">" && op != "<" && op != "==") { Warn(line); break; }
                                entries.Add(new Entry { type = EntryType.If, key = cond, arg = parts[1].ToLowerInvariant(), text = op, intVal = cmp });
                            }
                            else Warn(line);
                            break;
                        }
                        case "endif":
                            entries.Add(new Entry { type = EntryType.EndIf });
                            break;
                        case "battle":
                        {
                            var parts = SplitTokens(rest);
                            if (parts.Length == 0) { Warn(line); break; }
                            entries.Add(new Entry { type = EntryType.Battle, key = parts[0] });
                            break;
                        }
                        case "sfx":
                        {
                            var parts = SplitTokens(rest);
                            if (parts.Length == 0) { Warn(line); break; }
                            entries.Add(new Entry { type = EntryType.Sfx, key = parts[0] });
                            break;
                        }
                        case "shake":
                            entries.Add(new Entry { type = EntryType.Shake });
                            break;
                        case "checkpoint":
                            entries.Add(new Entry { type = EntryType.Checkpoint });
                            break;
                        case "choice":
                        {
                            var opts = ParseChoices(rest);
                            if (opts.Count == 0) { Warn(line); break; }
                            if (opts.Count > MaxChoices)
                            {
                                Debug.LogWarning("[山海经录] @choice 选项超过 " + MaxChoices + " 个，已截断: " + line);
                                opts.RemoveRange(MaxChoices, opts.Count - MaxChoices);
                            }
                            entries.Add(new Entry { type = EntryType.Choice, options = opts });
                            break;
                        }
                        case "end":
                            entries.Add(new Entry { type = EntryType.End });
                            break;
                        default:
                            Warn(line);
                            break;
                    }
                    continue;
                }

                int idx = line.IndexOfAny(new[] { ':', '：' });
                string speaker, text;
                if (idx < 0)
                {
                    speaker = "旁白";
                    text = line;
                }
                else
                {
                    speaker = line.Substring(0, idx).Trim();
                    text = line.Substring(idx + 1).Trim();
                    if (speaker.Length == 0) speaker = "旁白";
                }
                if (text.Length == 0) continue;
                entries.Add(new Entry { type = EntryType.Dialogue, speaker = speaker, text = text });
            }

            // 匹配 @if / @endif 跳转位置
            var stack = new Stack<int>();
            for (int k = 0; k < entries.Count; k++)
            {
                if (entries[k].type == EntryType.If) stack.Push(k);
                else if (entries[k].type == EntryType.EndIf)
                {
                    if (stack.Count > 0)
                    {
                        int open = stack.Pop();
                        entries[open].jump = k;
                    }
                    else Debug.LogWarning("[山海经录] 剧本出现多余的 @endif");
                }
            }
            while (stack.Count > 0)
            {
                int open = stack.Pop();
                entries[open].jump = entries.Count;   // 没有配对 @endif：条件不成立时直接跳到末尾
                Debug.LogWarning("[山海经录] 剧本里的 @if 缺少配对的 @endif");
            }
        }

        bool EvalCondition(Entry e)
        {
            switch (e.key)
            {
                case "flag": return InventoryManager.HasFlag(e.arg);
                case "notflag": return !InventoryManager.HasFlag(e.arg);
                case "aff":
                {
                    int npc = NpcIndexOf(e.arg);
                    if (npc < 0) return false;
                    return Compare(VillagerService.Affinity(npc), e.text, e.intVal);
                }
                case "item": return Compare(InventoryManager.CountOf(e.arg), e.text, e.intVal);
            }
            return true;
        }

        static bool Compare(int value, string op, int rhs)
        {
            switch (op)
            {
                case ">=": return value >= rhs;
                case ">": return value > rhs;
                case "<=": return value <= rhs;
                case "<": return value < rhs;
                case "==": return value == rhs;
            }
            return false;
        }

        static int NpcIndexOf(string key)
        {
            if (string.IsNullOrEmpty(key)) return -1;
            key = key.Trim().ToLowerInvariant();
            if (key.StartsWith("npc"))
            {
                if (int.TryParse(key.Substring(3), out int n) && n >= 1 && n <= VillagerService.Count) return n - 1;
                return -1;
            }
            if (int.TryParse(key, out int n2))
            {
                if (n2 >= 1 && n2 <= VillagerService.Count) return n2 - 1;
                if (n2 >= 0 && n2 < VillagerService.Count) return n2;
            }
            return -1;
        }

        static string[] SplitTokens(string s) => s.Split(Separators, StringSplitOptions.RemoveEmptyEntries);

        static bool IsExpression(string s)
        {
            for (int i = 0; i < PixelArt.Expressions.Length; i++) if (PixelArt.Expressions[i] == s) return true;
            return false;
        }

        /// <summary>解析 @choice：选项以 | 分隔，末尾可带多个 {+5} / {npc2+4} / {item:ID} / {flag:NAME}。</summary>
        static List<ChoiceOption> ParseChoices(string rest)
        {
            var list = new List<ChoiceOption>();
            if (string.IsNullOrEmpty(rest)) return list;
            var parts = rest.Split('|');
            for (int i = 0; i < parts.Length; i++)
            {
                string seg = parts[i].Trim();
                if (seg.Length == 0) continue;
                var opt = new ChoiceOption { text = seg };
                while (opt.text.EndsWith("}"))
                {
                    int lb = opt.text.LastIndexOf('{');
                    if (lb < 0) break;
                    string spec = opt.text.Substring(lb + 1, opt.text.Length - lb - 2).Trim();
                    opt.text = opt.text.Substring(0, lb).Trim();
                    ApplyChoiceSpec(opt, spec);
                }
                if (opt.text.Length == 0) continue;
                list.Add(opt);
            }
            return list;
        }

        static void ApplyChoiceSpec(ChoiceOption opt, string spec)
        {
            if (string.IsNullOrEmpty(spec)) return;
            if (spec.StartsWith("item:", StringComparison.OrdinalIgnoreCase))
            {
                opt.itemId = spec.Substring(5).Trim();
                return;
            }
            if (spec.StartsWith("flag:", StringComparison.OrdinalIgnoreCase))
            {
                opt.flag = spec.Substring(5).Trim();
                return;
            }
            int sign = spec.IndexOfAny(new[] { '+', '-' });
            if (sign >= 0)
            {
                string prefix = spec.Substring(0, sign).Trim().ToLowerInvariant();
                if (int.TryParse(spec.Substring(sign), NumberStyles.Integer, CultureInfo.InvariantCulture, out int delta))
                    opt.delta = Mathf.Clamp(delta, -15, 15);
                if (prefix.StartsWith("npc") && int.TryParse(prefix.Substring(3), out int n) && n >= 1 && n <= VillagerService.Count)
                    opt.target = n - 1;
                else if (prefix == "player" || prefix == "none")
                    opt.target = -2;
            }
        }

        static bool IsNpcKey(string k)
        {
            if (k == null || !k.StartsWith("npc") || k.Length < 4) return false;
            if (!int.TryParse(k.Substring(3), out int n)) return false;
            return n >= 1 && n <= VillagerService.Count;
        }

        static void Warn(string line) => Debug.LogWarning("[山海经录] 心事件剧本格式有误，已跳过该行: " + line);

        // ------------------------------------------------------------ 奖励 / 物品 / 战斗
        bool GrantReward(string recipeKey)
        {
            if (string.IsNullOrEmpty(recipeKey)) return false;
            if (grantedRewards.Contains(recipeKey)) return false;
            grantedRewards.Add(recipeKey);
            string name = HeartEventService.LearnRecipe(recipeKey);
            if (map != null && map.hud != null)
                map.hud.Toast("学会新配方：" + name + "（可在 归庐灶台 / 手札·制作 制作）");
            AudioService.PlaySfx("sfx_craft");
            return true;
        }

        void GrantItem(string itemId, int count)
        {
            if (string.IsNullOrEmpty(itemId) || count <= 0) return;
            var def = ItemDatabase.Find(itemId);
            string nm = def != null ? ItemDatabase.DisplayName(def) : itemId;
            bool ok = InventoryManager.TryAdd(itemId, count);
            if (map != null && map.hud != null)
                map.hud.Toast(ok ? ("获得 " + nm + " ×" + count) : ("行囊已满，未能获得 " + nm));
            if (ok) AudioService.PlaySfx("sfx_pickup");
        }

        IEnumerator ShowReward(string recipeKey)
        {
            string name = HeartEventService.RecipeName(recipeKey);
            if (rewardBanner == null || rewardText == null) yield break;
            rewardText.text = "获得新配方\n「" + name + "」";
            rewardBanner.gameObject.SetActive(true);
            advanceRequested = false;
            float guard = 0f;
            while (!advanceRequested && !skipRequested && guard < 20f)
            {
                guard += Time.unscaledDeltaTime;
                yield return null;
            }
            advanceRequested = false;
            rewardBanner.gameObject.SetActive(false);
        }

        bool battleLost;

        IEnumerator RunBattle(Entry e)
        {
            if (map == null) yield break;
            bool? won = null;
            group.alpha = 0f;
            group.blocksRaycasts = false;
            map.StartStoryBattle(e.key, r => won = r);
            while (!won.HasValue) yield return null;
            group.alpha = 1f;
            group.blocksRaycasts = true;
            battleLost = !(won == true);
            if (battleLost && map != null && map.hud != null)
                map.hud.Toast(checkpointIdx >= 0 ? "此战落败……回到上回书再试一次。" : "此战落败，故事仍要继续。");
        }

        // ------------------------------------------------------------ 立绘
        string DisplayName(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";
            return names.TryGetValue(key, out var n) ? n : key;
        }

        Portrait CreatePortrait(string key, string expr)
        {
            var p = new Portrait { key = key, expr = string.IsNullOrEmpty(expr) ? "neutral" : expr };
            int index = int.Parse(key.Substring(3)) - 1;
            p.index = index;
            var sprite = PixelArt.VillagerPortrait(index, p.expr);
            float aspect = (sprite != null && sprite.rect.height > 0f) ? sprite.rect.width / sprite.rect.height : 0.667f;
            if (aspect <= 0f) aspect = 0.667f;
            float w = AnimeHeight * aspect;
            p.root = UIFactory.Rect(portraitsRoot, "Portrait_" + key, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -AnimeTopGap), new Vector2(w, AnimeHeight));
            var img = UIFactory.FullImage(p.root, "Anime", sprite, DimColor);
            img.raycastTarget = false;
            img.preserveAspect = true;
            p.layers.Add(img);
            return p;
        }

        void SetExpression(Portrait p, string expr)
        {
            if (p == null || string.IsNullOrEmpty(expr)) return;
            p.expr = expr;
            var sprite = PixelArt.VillagerPortrait(p.index, expr);
            if (p.layers.Count > 0 && p.layers[0] != null)
            {
                p.layers[0].sprite = sprite;
                if (p.root != null && sprite != null && sprite.rect.height > 0f)
                {
                    float aspect = sprite.rect.width / sprite.rect.height;
                    p.root.sizeDelta = new Vector2(AnimeHeight * aspect, AnimeHeight);
                }
            }
        }

        void RemovePortrait(string key)
        {
            if (string.IsNullOrEmpty(key) || !portraits.TryGetValue(key, out var p)) return;
            if (p.root != null) Destroy(p.root.gameObject);
            portraits.Remove(key);
        }

        void DoShow(string key, string expr)
        {
            // 主角不显示立绘；文游式舞台一次只站一位角色，新角色直接替换旧角色
            if (key == "player") return;
            if (portraits.TryGetValue(key, out var existing))
            {
                if (!string.IsNullOrEmpty(expr)) SetExpression(existing, expr);
                SetActiveSpeaker(currentSpeakerKey);
                return;
            }
            foreach (var k in new List<string>(portraits.Keys)) RemovePortrait(k);
            portraits[key] = CreatePortrait(key, string.IsNullOrEmpty(expr) ? "neutral" : expr);
            SetActiveSpeaker(currentSpeakerKey);
        }

        void DoHide(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                foreach (var k in new List<string>(portraits.Keys)) RemovePortrait(k);
            }
            else RemovePortrait(key);
            SetActiveSpeaker(currentSpeakerKey);
        }

        void SetActiveSpeaker(string activeKey)
        {
            currentSpeakerKey = activeKey;
            foreach (var kv in portraits)
            {
                var p = kv.Value;
                bool active = activeKey != null && kv.Key == activeKey;
                var c = active ? Color.white : DimColor;
                foreach (var img in p.layers) img.color = c;
                p.root.localScale = Vector3.one * (active ? 1.02f : 0.96f);
            }
        }

        // ------------------------------------------------------------ 指令执行
        void ApplyTitle(string text)
        {
            text = text ?? "";
            if (text.Length == 0)
            {
                titleBg.gameObject.SetActive(false);
                return;
            }
            titleBg.gameObject.SetActive(true);
            titleText.text = text;
            float w = Mathf.Clamp(96f + text.Length * 40f, 240f, 1100f);
            titleBg.sizeDelta = new Vector2(w, 64f);
        }

        void ApplyName(string key, string display)
        {
            if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(display)) return;
            names[key] = display;
        }

        static BgLook BgLookOf(string name)
        {
            switch (name)
            {
                case "night": return new BgLook(PixelArt.UI("story_bg_night"), Color.white);
                case "ink": return new BgLook(PixelArt.UI("story_bg_ink"), Color.white);
                case "paper": return new BgLook(PixelArt.UI("story_bg"), Color.white);
                case "dawn": return new BgLook(PixelArt.UI("story_bg"), new Color(1.0f, 0.80f, 0.62f, 1f));
                case "rain": return new BgLook(PixelArt.UI("story_bg_ink"), new Color(0.66f, 0.74f, 0.86f, 1f));
                case "snow": return new BgLook(PixelArt.UI("story_bg"), new Color(0.86f, 0.90f, 1.0f, 1f));
                case "cave": return new BgLook(PixelArt.UI("story_bg_night"), new Color(0.56f, 0.50f, 0.42f, 1f));
                case "city": return new BgLook(PixelArt.UI("story_bg"), new Color(0.98f, 0.84f, 0.64f, 1f));
                default:
                    Debug.LogWarning("[山海经录] 未知背景 @bg " + name + "，可选 paper / night / ink / dawn / rain / snow / cave / city，已按 paper 处理。");
                    return new BgLook(PixelArt.UI("story_bg"), Color.white);
            }
        }

        IEnumerator ApplyBg(string name)
        {
            var look = BgLookOf(name);
            var sprite = look.sprite;
            if (sprite == null) yield break;
            if (bgFront.sprite == null)
            {
                bgFront.sprite = sprite;
                bgFrontTint = look.tint;
                bgFront.color = look.tint;
                yield break;
            }
            if (bgFront.sprite == sprite && bgFrontTint == look.tint) yield break;

            bgBack.sprite = bgFront.sprite;
            bgBackTint = bgFrontTint;
            bgBack.color = bgBackTint;
            bgFront.sprite = sprite;
            bgFrontTint = look.tint;
            bgFront.color = new Color(look.tint.r, look.tint.g, look.tint.b, 0f);
            float t = 0f;
            while (t < 0.4f)
            {
                t += Time.unscaledDeltaTime;
                bgFront.color = new Color(look.tint.r, look.tint.g, look.tint.b, Mathf.Clamp01(t / 0.4f));
                yield return null;
            }
            bgFront.color = look.tint;
        }

        IEnumerator WaitRealtime(float seconds)
        {
            float t = 0f;
            while (t < seconds && !skipRequested)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        // ------------------------------------------------------------ 玩家选项
        IEnumerator RunChoice(Entry e)
        {
            advanceRequested = false;
            lineActive = false;
            choicePicked = -1;
            bodyText.text = "";
            speakerPlate.gameObject.SetActive(false);
            if (continueHint != null) continueHint.gameObject.SetActive(false);

            // 选项是玩家的回合，所有 NPC 立绘都压暗
            SetActiveSpeaker(null);

            int n = Mathf.Min(e.options.Count, choiceBtns.Count);
            for (int i = 0; i < choiceBtns.Count; i++)
            {
                bool show = i < n;
                choiceBtns[i].gameObject.SetActive(show);
                if (show && choiceTexts[i] != null) choiceTexts[i].text = e.options[i].text;
            }

            while (choicePicked < 0 && !skipRequested) yield return null;

            for (int i = 0; i < choiceBtns.Count; i++) choiceBtns[i].gameObject.SetActive(false);
            advanceRequested = false;
            if (skipRequested) yield break;

            var opt = e.options[Mathf.Clamp(choicePicked, 0, e.options.Count - 1)];
            lineLog.Add("▶ " + opt.text);
            int target = opt.target != -1 ? opt.target : defaultAffinityTarget;

            string fb = "";
            if (readOnly)
            {
                AudioService.PlaySfx("sfx_click", 0.7f);
                advanceRequested = false;
                yield return null;
                yield break;
            }

            if (!string.IsNullOrEmpty(opt.itemId))
            {
                string nm = ItemDatabase.DisplayName(opt.itemId);
                bool ok = InventoryManager.TryAdd(opt.itemId, Mathf.Max(1, opt.itemCount));
                if (map != null && map.hud != null)
                    map.hud.Toast(ok ? ("获得 " + nm + " ×" + Mathf.Max(1, opt.itemCount)) : ("行囊已满，未能获得 " + nm));
                fb += "（获得 " + nm + "）";
            }
            if (!string.IsNullOrEmpty(opt.flag)) InventoryManager.SetFlag(opt.flag);

            if (opt.delta != 0 && target >= 0 && target < VillagerService.Count)
            {
                int before = VillagerService.Affinity(target);
                VillagerService.AddAffinity(target, opt.delta);
                int real = VillagerService.Affinity(target) - before;
                string nm = VillagerService.Get(target).name;
                string sign = opt.delta > 0 ? "+" + opt.delta : opt.delta.ToString();
                fb = "（" + nm + " 好感 " + sign + (real != opt.delta ? "，实际 " + (real >= 0 ? "+" + real : real.ToString()) : "") + "）";
                if (map != null)
                {
                    string pop = real >= 0 ? "+" + real : real.ToString();
                    map.ShowNpcFloat(target, nm + " 好感 " + pop, real >= 0 ? new Color(0.55f, 0.88f, 0.58f, 1f) : new Color(0.94f, 0.46f, 0.38f, 1f));
                    map.RequestSave();
                }
                AudioService.PlaySfx(real >= 0 ? "sfx_heart_up" : "sfx_heart_down");
            }
            else if (opt.delta != 0)
            {
                fb = "（好感 " + (opt.delta > 0 ? "+" + opt.delta : opt.delta.ToString()) + "）";
            }

            bodyText.text = fb;
            AudioService.PlaySfx("sfx_click", 0.7f);
            advanceRequested = false;
            float t = 0f;
            while (t < 0.9f && !advanceRequested && !skipRequested)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            advanceRequested = false;
        }

        // ------------------------------------------------------------ 台词播放
        IEnumerator PlayLine(Entry e)
        {
            advanceRequested = false;

            string speakerKey = e.speaker.ToLowerInvariant();
            bool narration = e.speaker == "旁白" || speakerKey == "narrator" || speakerKey == "narrate";
            string activeKey = null;
            string shownSpeaker = "";

            if (narration)
            {
                speakerPlate.gameObject.SetActive(false);
            }
            else
            {
                string display = (speakerKey == "player" || IsNpcKey(speakerKey)) ? DisplayName(speakerKey) : e.speaker;
                shownSpeaker = display;
                speakerPlate.gameObject.SetActive(true);
                speakerText.text = display;
                float w = Mathf.Clamp(84f + display.Length * 34f, 180f, 440f);
                speakerPlate.rectTransform.sizeDelta = new Vector2(w, 56f);

                if (portraits.ContainsKey(speakerKey)) activeKey = speakerKey;
                else
                {
                    foreach (var kv in portraits)
                        if (DisplayName(kv.Key) == display) { activeKey = kv.Key; break; }
                }
            }
            SetActiveSpeaker(activeKey);

            string full = e.text;
            lineLog.Add(narration ? full : shownSpeaker + "：" + full);
            if (lineLog.Count > 300) lineLog.RemoveAt(0);
            if (logOpen) RefreshLog(true);

            bodyText.text = "";
            lineRevealed = false;
            lineActive = true;
            int shown = 0;
            float acc = 0f;
            autoTimer = 0f;

            while (true)
            {
                if (skipRequested)
                {
                    lineActive = false;
                    yield break;
                }

                bool fast = fastToggle || Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
                if (logOpen) fast = false;

                if (advanceRequested)
                {
                    advanceRequested = false;
                    if (!lineRevealed)
                    {
                        shown = full.Length;
                        bodyText.text = full;
                        lineRevealed = true;
                    }
                    else
                    {
                        lineActive = false;
                        yield break;
                    }
                }

                if (!lineRevealed)
                {
                    float mult = GameSettings.TextSpeedFactor * (fast ? (isReadScript ? 4f : 2f) : 1f);
                    acc += Time.unscaledDeltaTime * TypeSpeed * mult;
                    int target = Mathf.Min(full.Length, Mathf.FloorToInt(acc));
                    if (target != shown)
                    {
                        shown = target;
                        bodyText.text = full.Substring(0, shown);
                    }
                    if (shown >= full.Length) lineRevealed = true;
                }
                else
                {
                    bool autoOn = !logOpen && (autoPlay || (fast && isReadScript));
                    if (!autoOn) autoTimer = 0f;
                    else
                    {
                        float delay = (fast && isReadScript)
                            ? 0.10f
                            : Mathf.Max(0.5f, 1.5f / Mathf.Max(0.3f, GameSettings.TextSpeedFactor));
                        autoTimer += Time.unscaledDeltaTime;
                        if (autoTimer >= delay)
                        {
                            autoTimer = 0f;
                            lineActive = false;
                            yield break;
                        }
                    }
                }

                yield return null;
            }
        }

        // ------------------------------------------------------------ 对话记录
        void ToggleLog()
        {
            if (logOpen) CloseLog();
            else OpenLog();
        }

        void OpenLog()
        {
            if (logPanel == null || lineLog.Count == 0) return;
            logOpen = true;
            fastToggle = false;
            autoPlay = false;
            logPanel.SetAsLastSibling();
            logPanel.gameObject.SetActive(true);
            RefreshLog(true);
        }

        void CloseLog()
        {
            if (!logOpen) return;
            logOpen = false;
            if (logPanel != null) logPanel.gameObject.SetActive(false);
        }

        void RefreshLog(bool toBottom)
        {
            if (logText == null) return;
            logText.text = lineLog.Count == 0 ? "（还没有对话）" : string.Join("\n", lineLog);
            Canvas.ForceUpdateCanvases();
            if (logScroll != null) logScroll.verticalNormalizedPosition = toBottom ? 0f : 1f;
        }

        void Update()
        {
            if (root == null || !root.gameObject.activeInHierarchy) return;

            // 震动
            if (Time.unscaledTime < shakeUntil)
            {
                float k = (shakeUntil - Time.unscaledTime) * 46f;
                root.anchoredPosition = new Vector2(Mathf.Sin(Time.unscaledTime * 92f) * k, Mathf.Cos(Time.unscaledTime * 71f) * k);
            }
            else if (root.anchoredPosition != Vector2.zero)
            {
                root.anchoredPosition = Vector2.zero;
            }

            if (Input.GetKeyDown(KeyCode.L) && !summaryOpen && lineLog.Count > 0) ToggleLog();
            if (logOpen)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) CloseLog();
                return;
            }
            if (summaryOpen) return;

            if (Input.mouseScrollDelta.y > 0.1f && !lineActive && lineLog.Count > 0)
            {
                OpenLog();
                return;
            }

            if (Input.GetKeyDown(KeyCode.A))
            {
                autoPlay = !autoPlay;
                autoTimer = 0f;
            }

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                advanceRequested = true;

            if (fastButton != null)
            {
                var flabel = fastButton.GetComponentInChildren<Text>();
                if (flabel != null)
                {
                    bool fastNow = fastToggle || Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
                    string want = fastNow ? "快进 ●" : "快进 »";
                    if (flabel.text != want) flabel.text = want;
                }
            }

            if (continueHint != null)
            {
                bool show = lineActive && lineRevealed;
                if (continueHint.gameObject.activeSelf != show) continueHint.gameObject.SetActive(show);
                if (show)
                {
                    var c = Palette.InkLight;
                    c.a = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 2.6f));
                    continueHint.color = c;
                }
            }
        }
    }
}
