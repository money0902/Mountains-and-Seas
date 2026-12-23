using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>
    /// 序章剧情播放器：读取 Resources/Story/prologue.txt（或 GameBootstrap.storyResource 指定的文本）。
    /// 对话立绘：npc1~npc6 使用 Resources/Art/Portraits 下的动漫立绘（与地图上的像素小人一一对应）。
    /// 文游式演出：立绘始终居中放大为半身，下半身藏在对话框后面；主角不显示立绘（只显示名字牌）。
    /// 支持打字机、背景切换、标题、等待与跳过。格式说明见项目根目录《剧情格式说明.md》。
    /// 界面已烘焙在 Main 场景的 UI Canvas 下（StoryScreen 物体，默认隐藏）。
    /// </summary>
    public class StoryScreen : MonoBehaviour
    {
        enum EntryType { Dialogue, Title, Bg, Show, Hide, Name, Wait, Choice, End }

        class ChoiceOption
        {
            public string text = "";
            public int delta;
            public int target = -1; // -1 = 不加好感，>=0 = 村民下标
        }

        class Entry
        {
            public EntryType type;
            public string speaker = "";
            public string text = "";
            public string key = "";
            public string arg = "";
            public float seconds;
            public List<ChoiceOption> options;
        }

        class Portrait
        {
            public string key;
            public RectTransform root;
            public readonly List<Image> layers = new List<Image>();
        }

        const float TypeSpeed = 36f;

        // 文游式半身立绘：整张图高 1300，顶边贴在屏幕上方（距顶边 36），
        // 对话框顶边在 -165，因此人物只露出上半身（约到腰胯），下半身藏在对话框后面。
        const float AnimeHeight = 1300f;
        const float AnimeTopGap = 36f;

        const int MaxChoices = 4;

        static readonly char[] Separators = { ' ', '\t', '　' };
        static readonly Color DimColor = new Color(0.34f, 0.33f, 0.40f, 1f);

        [Header("界面引用（烘焙时已接好）")]
        [SerializeField] RectTransform root;
        [SerializeField] CanvasGroup group;
        [SerializeField] Image bgBack;
        [SerializeField] Image bgFront;
        [SerializeField] Button clickCatcher;
        [SerializeField] RectTransform portraitsRoot;
        [SerializeField] RectTransform titleBg;
        [SerializeField] Text titleText;
        [SerializeField] Image speakerPlate;
        [SerializeField] Text speakerText;
        [SerializeField] Text bodyText;
        [SerializeField] Text continueHint;
        [SerializeField] Button skipButton;

        GameStateManager state;
        readonly Dictionary<string, Portrait> portraits = new Dictionary<string, Portrait>();
        readonly Dictionary<string, string> names = new Dictionary<string, string>();
        readonly List<Entry> entries = new List<Entry>();

        bool advanceRequested, skipRequested, lineActive, lineRevealed;
        bool bound;
        int choicePicked = -1;
        string currentSpeakerKey;
        readonly List<Button> choiceBtns = new List<Button>();
        readonly List<Text> choiceTexts = new List<Text>();

        // ------------------------------------------------------------ 烘焙用：把整套界面搭出来
        public static StoryScreen Build(Transform canvas, Font uiFont, Font storyFont)
        {
            var rt = UIFactory.Rect(canvas, "StoryScreen", Vector2.zero, Vector2.one,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var screen = rt.gameObject.AddComponent<StoryScreen>();
            screen.root = rt;
            screen.group = rt.gameObject.AddComponent<CanvasGroup>();
            screen.group.alpha = 1f;

            screen.bgBack = UIFactory.FullImage(rt, "BgBack", null, Color.white);
            screen.bgFront = UIFactory.FullImage(rt, "BgFront", null, new Color(1f, 1f, 1f, 0f));

            // 全屏点击层：点哪里都能推进台词
            var catcher = UIFactory.FullImage(rt, "ClickCatcher", null, new Color(0f, 0f, 0f, 0f), raycast: true);
            screen.clickCatcher = catcher.gameObject.AddComponent<Button>();
            screen.clickCatcher.transition = Selectable.Transition.None;

            screen.portraitsRoot = UIFactory.Rect(rt, "Portraits", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            screen.portraitsRoot.offsetMin = Vector2.zero;
            screen.portraitsRoot.offsetMax = Vector2.zero;

            // 标题牌（左上）
            screen.titleBg = UIFactory.Rect(rt, "TitlePlate", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(56f, -34f), new Vector2(360f, 64f));
            var titleImg = screen.titleBg.gameObject.AddComponent<Image>();
            titleImg.sprite = UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10));
            titleImg.type = Image.Type.Sliced;
            titleImg.raycastTarget = false;
            screen.titleText = UIFactory.StretchText(screen.titleBg, "TitleText", "", 34, Palette.GoldLight, TextAnchor.MiddleCenter,
                storyFont, new Vector4(24f, 4f, 24f, 4f), true);
            screen.titleText.GetComponent<FontMarker>().story = true;
            screen.titleBg.gameObject.SetActive(false);

            // 对话框
            var panel = UIFactory.Image(rt, "DialoguePanel", UIFactory.Sliced("UI/panel_story", new Vector4(14, 14, 14, 14)),
                Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -330f), new Vector2(1600f, 330f));
            panel.type = Image.Type.Sliced;
            panel.raycastTarget = false;

            screen.speakerPlate = UIFactory.Image(panel.transform, "SpeakerPlate", UIFactory.Sliced("UI/name_plate", new Vector4(10, 10, 10, 10)),
                Color.white, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(80f, 4f), new Vector2(260f, 56f));
            screen.speakerPlate.type = Image.Type.Sliced;
            screen.speakerPlate.raycastTarget = false;
            screen.speakerText = UIFactory.StretchText(screen.speakerPlate.transform, "SpeakerText", "", 30, Palette.GoldLight,
                TextAnchor.MiddleCenter, uiFont, new Vector4(16f, 2f, 16f, 2f), false, FontStyle.Bold);
            screen.speakerText.resizeTextForBestFit = true;
            screen.speakerText.resizeTextMinSize = 18;
            screen.speakerText.resizeTextMaxSize = 30;

            screen.bodyText = UIFactory.StretchText(panel.transform, "BodyText", "", 36, Palette.Ink, TextAnchor.UpperLeft,
                storyFont, new Vector4(80f, 44f, 80f, 62f), false, FontStyle.Normal, 1.25f);
            screen.bodyText.GetComponent<FontMarker>().story = true;

            screen.continueHint = UIFactory.Text(panel.transform, "ContinueHint", "▼ 点击 / 空格 继续", 24, Palette.InkLight,
                TextAnchor.LowerRight, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-56f, 24f), new Vector2(360f, 36f), uiFont);
            screen.continueHint.gameObject.SetActive(false);

            // 跳过按钮（右上）
            screen.skipButton = UIFactory.Button(rt, "SkipButton", "跳过序章 »", new Vector2(210f, 52f), new Vector2(1f, 1f),
                new Vector2(-140f, -50f), uiFont, 26, Palette.Ink, null, false);
            return screen;
        }

        void Bind()
        {
            if (bound) return;
            bound = true;
            if (clickCatcher != null) clickCatcher.onClick.AddListener(() => advanceRequested = true);
            if (skipButton != null) skipButton.onClick.AddListener(() => skipRequested = true);
        }

        // ------------------------------------------------------------ 入口
        public IEnumerator Run(string resourcePath)
        {
            if (root == null) yield break;
            state = GameStateManager.EnsureInstance();
            Bind();

            root.gameObject.SetActive(true);
            group.alpha = 0f;
            advanceRequested = false;
            skipRequested = false;
            lineActive = false;
            choicePicked = -1;
            currentSpeakerKey = null;
            for (int c = 0; c < choiceBtns.Count; c++) if (choiceBtns[c] != null) choiceBtns[c].gameObject.SetActive(false);

            // 复位画面（场景里保存的是带界面的预览状态）
            if (bgBack != null)
            {
                bgBack.sprite = null;
                bgBack.color = Color.white;
            }
            if (bgFront != null)
            {
                bgFront.sprite = null;
                bgFront.color = new Color(1f, 1f, 1f, 0f);
            }
            if (titleBg != null) titleBg.gameObject.SetActive(false);
            if (continueHint != null) continueHint.gameObject.SetActive(false);
            ClearAllPortraits();
            portraits.Clear();

            names.Clear();
            names["player"] = string.IsNullOrWhiteSpace(state.nickname) ? "拾遗" : state.nickname.Trim();
            for (int n = 1; n <= 6; n++) names["npc" + n] = "NPC" + n;

            entries.Clear();
            var asset = Resources.Load<TextAsset>(resourcePath);
            if (asset == null)
            {
                Debug.LogWarning("[山海经录] 找不到剧情文件: Resources/" + resourcePath + ".txt，直接进入村庄。");
                state.hasCompletedPrologue = true;
                state.Save();
                root.gameObject.SetActive(false);
                yield break;
            }

            Parse(asset.text);

            // 淡入
            float t = 0f;
            while (t < 0.35f)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(t / 0.35f);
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
                        ApplyTitle(e.text);
                        break;
                    case EntryType.Bg:
                        yield return ApplyBg(e.arg);
                        break;
                    case EntryType.Show:
                        DoShow(e.key);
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

            // 收尾：标记序章完成并淡出
            lineActive = false;
            choicePicked = -1;
            for (int c = 0; c < choiceBtns.Count; c++) if (choiceBtns[c] != null) choiceBtns[c].gameObject.SetActive(false);
            if (continueHint != null) continueHint.gameObject.SetActive(false);
            state.hasCompletedPrologue = true;
            state.Save();

            t = 0f;
            while (t < 0.4f)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = 1f - Mathf.Clamp01(t / 0.4f);
                yield return null;
            }
            group.alpha = 0f;
            ClearAllPortraits();
            portraits.Clear();
            root.gameObject.SetActive(false);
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
                            string slot = parts.Length > 1 ? parts[1].ToLowerInvariant() : "left";
                            if (slot != "left" && slot != "center" && slot != "right") slot = "left";
                            entries.Add(new Entry { type = EntryType.Show, key = key, arg = slot });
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

                // 台词行：说话人: 文本（冒号可用英文 : 或中文 ：）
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
            Debug.Log("[山海经录] 序章剧本解析完成，共 " + entries.Count + " 条。");
        }

        static string[] SplitTokens(string s) => s.Split(Separators, StringSplitOptions.RemoveEmptyEntries);

        /// <summary>解析 @choice：选项以 | 分隔，末尾可带 {npc2+4} 表示对应村民好感变化；裸数字只做提示不加好感。</summary>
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
                int lb = seg.LastIndexOf('{');
                int rb = seg.LastIndexOf('}');
                if (lb >= 0 && rb > lb && rb == seg.Length - 1)
                {
                    string spec = seg.Substring(lb + 1, rb - lb - 1).Trim();
                    opt.text = seg.Substring(0, lb).Trim();
                    int sign = spec.IndexOfAny(new[] { '+', '-' });
                    if (sign >= 0)
                    {
                        string prefix = spec.Substring(0, sign).Trim().ToLowerInvariant();
                        if (int.TryParse(spec.Substring(sign), NumberStyles.Integer, CultureInfo.InvariantCulture, out int delta))
                            opt.delta = Mathf.Clamp(delta, -15, 15);
                        if (prefix.StartsWith("npc") && int.TryParse(prefix.Substring(3), out int n) && n >= 1 && n <= VillagerService.Count)
                            opt.target = n - 1;
                    }
                }
                if (opt.text.Length == 0) continue;
                list.Add(opt);
            }
            return list;
        }

        void EnsureChoiceUi()
        {
            if (choiceBtns.Count > 0 || root == null) return;
            for (int c = 0; c < MaxChoices; c++)
            {
                int ci = c;
                var cb = UIFactory.Button(root, "Choice" + c, "", new Vector2(1180f, 58f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, -226f - c * 66f), AppFonts.UI, 27, Palette.Ink, () => { if (choicePicked < 0) choicePicked = ci; }, false);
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
                choiceBtns.Add(cb);
                choiceTexts.Add(lbl);
            }
        }

        IEnumerator RunChoice(Entry e)
        {
            EnsureChoiceUi();
            advanceRequested = false;
            lineActive = false;
            choicePicked = -1;
            bodyText.text = "";
            if (speakerPlate != null) speakerPlate.gameObject.SetActive(false);
            if (continueHint != null) continueHint.gameObject.SetActive(false);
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
            string fb = "";
            if (opt.delta != 0 && opt.target >= 0 && opt.target < VillagerService.Count)
            {
                int before = VillagerService.Affinity(opt.target);
                VillagerService.AddAffinity(opt.target, opt.delta);
                int real = VillagerService.Affinity(opt.target) - before;
                string nm = VillagerService.Get(opt.target).name;
                string sign = opt.delta > 0 ? "+" + opt.delta : opt.delta.ToString();
                fb = "（" + nm + " 好感 " + sign + (real != opt.delta ? "，实际 " + (real >= 0 ? "+" + real : real.ToString()) : "") + "）";
                if (state != null) state.Save();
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

        static bool IsNpcKey(string k) => k != null && k.Length == 4 && k.StartsWith("npc") && k[3] >= '1' && k[3] <= '6';

        static void Warn(string line) => Debug.LogWarning("[山海经录] 剧情格式有误，已跳过该行: " + line);

        // ------------------------------------------------------------ 立绘
        string DisplayName(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";
            return names.TryGetValue(key, out var n) ? n : key;
        }

        Portrait CreatePortrait(string key)
        {
            // NPC 对话立绘：直接用动漫立绘（Resources/Art/Portraits/npcN）
            int index = int.Parse(key.Substring(3)) - 1;
            var sprite = Resources.Load<Sprite>("Art/Portraits/npc" + (index + 1));
            if (sprite == null) Debug.LogWarning("[山海经录] 找不到立绘: Resources/Art/Portraits/npc" + (index + 1));
            float aspect = (sprite != null && sprite.rect.height > 0f) ? sprite.rect.width / sprite.rect.height : 0.667f;
            if (aspect <= 0f) aspect = 0.667f;
            float w = AnimeHeight * aspect;
            var p = new Portrait { key = key };
            p.root = UIFactory.Rect(portraitsRoot, "Portrait_" + key, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -AnimeTopGap), new Vector2(w, AnimeHeight));
            var img = UIFactory.FullImage(p.root, "Anime", sprite, DimColor);
            img.raycastTarget = false;
            img.preserveAspect = true;
            p.layers.Add(img);
            return p;
        }

        void RemovePortrait(string key)
        {
            if (string.IsNullOrEmpty(key) || !portraits.TryGetValue(key, out var p)) return;
            if (p.root != null) Destroy(p.root.gameObject);
            portraits.Remove(key);
        }

        void DoShow(string key)
        {
            // 主角不显示立绘；文游式舞台一次只站一位角色，新角色直接替换旧角色（位置参数已弃用）
            if (key == "player" || portraits.ContainsKey(key)) return;
            foreach (var k in new List<string>(portraits.Keys)) RemovePortrait(k);
            portraits[key] = CreatePortrait(key);
            SetActiveSpeaker(currentSpeakerKey);
        }

        void DoHide(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                foreach (var k in new List<string>(portraits.Keys)) RemovePortrait(k);
            }
            else
            {
                RemovePortrait(key);
            }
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

        static Sprite BgSprite(string name)
        {
            switch (name)
            {
                case "night": return PixelArt.UI("story_bg_night");
                case "ink": return PixelArt.UI("story_bg_ink");
                case "paper": return PixelArt.UI("story_bg");
                default:
                    Debug.LogWarning("[山海经录] 未知背景 @bg " + name + "，可选 paper / night / ink，已按 paper 处理。");
                    return PixelArt.UI("story_bg");
            }
        }

        IEnumerator ApplyBg(string name)
        {
            var sprite = BgSprite(name);
            if (sprite == null) yield break;

            if (bgFront.sprite == null)
            {
                bgFront.sprite = sprite;
                bgFront.color = Color.white;
                yield break;
            }
            if (bgFront.sprite == sprite) yield break;

            bgBack.sprite = bgFront.sprite;
            bgBack.color = Color.white;
            bgFront.sprite = sprite;
            bgFront.color = new Color(1f, 1f, 1f, 0f);

            float t = 0f;
            while (t < 0.4f)
            {
                t += Time.unscaledDeltaTime;
                bgFront.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t / 0.4f));
                yield return null;
            }
            bgFront.color = Color.white;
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

        // ------------------------------------------------------------ 台词播放
        IEnumerator PlayLine(Entry e)
        {
            advanceRequested = false;

            string speakerKey = e.speaker.ToLowerInvariant();
            bool narration = e.speaker == "旁白" || speakerKey == "narrator" || speakerKey == "narrate";
            string activeKey = null;

            if (narration)
            {
                speakerPlate.gameObject.SetActive(false);
            }
            else
            {
                string display = (speakerKey == "player" || IsNpcKey(speakerKey)) ? DisplayName(speakerKey) : e.speaker;
                speakerPlate.gameObject.SetActive(true);
                speakerText.text = display;
                float w = Mathf.Clamp(84f + display.Length * 34f, 180f, 440f);
                speakerPlate.rectTransform.sizeDelta = new Vector2(w, 56f);

                if (portraits.ContainsKey(speakerKey))
                {
                    activeKey = speakerKey;
                }
                else
                {
                    foreach (var kv in portraits)
                    {
                        if (DisplayName(kv.Key) == display) { activeKey = kv.Key; break; }
                    }
                }
            }
            SetActiveSpeaker(activeKey);

            string full = e.text;
            bodyText.text = "";
            lineRevealed = false;
            lineActive = true;
            int shown = 0;
            float acc = 0f, autoTimer = 0f;

            while (true)
            {
                if (skipRequested)
                {
                    lineActive = false;
                    yield break;
                }

                bool fastHold = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
                if (fastHold && lineRevealed)
                {
                    lineActive = false;
                    yield break;
                }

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
                    acc += Time.unscaledDeltaTime * TypeSpeed * GameSettings.TextSpeedFactor * (fastHold ? 4f : 1f);
                    int target = Mathf.Min(full.Length, Mathf.FloorToInt(acc));
                    if (target != shown)
                    {
                        shown = target;
                        bodyText.text = full.Substring(0, shown);
                    }
                    if (shown >= full.Length) lineRevealed = true;
                }
                else if (GameSettings.AutoPlay)
                {
                    autoTimer += Time.unscaledDeltaTime;
                    if (autoTimer >= Mathf.Max(0.5f, 1.5f / Mathf.Max(0.3f, GameSettings.TextSpeedFactor)))
                    {
                        autoTimer = 0f;
                        lineActive = false;
                        yield break;
                    }
                }
                else autoTimer = 0f;

                yield return null;
            }
        }

        void Update()
        {
            if (root == null || !root.gameObject.activeInHierarchy) return;

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                advanceRequested = true;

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
