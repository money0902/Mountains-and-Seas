using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>村民聊天面板：左侧像素头像与好感，右侧对话记录 + 输入框，接入 AI（未配置时用本地台词）。</summary>
    public class ChatUI : MonoBehaviour
    {
        [Serializable] class ChatEntry
        {
            public int npc;
            public string role;
            public string content;
            public string mood;
        }

        [Serializable] class ChatStore { public List<ChatEntry> entries = new List<ChatEntry>(); }

        MapController map;
        Font font;
        RectTransform root;
        RectTransform panel;

        int npcIndex = -1;
        bool busy;
        float busySince;

        Text titleText;
        Text nameText;
        Text identityText;
        Image avatar;
        Text heartsText;
        Text statusText;
        readonly Image[] heartImgs = new Image[10];
        RectTransform logContent;
        Text logText;
        InputField input;
        Button sendBtn;
        Text sendLabel;
        Text hintText;
        Text waitText;
        Button romanceBtn;
        Text romanceLabel;

        static readonly string[] QuickTopics =
        {
            "最近村里如何？", "你认识云笺吗？", "有什么想对我说的？"
        };

        static readonly string[] QuickTopicsAhe =
        {
            "村里有什么要帮忙的？", "异兽的事", "公告栏怎么用？"
        };

        readonly List<Button> quickBtns = new List<Button>();

        static readonly Dictionary<int, List<ChatMsg>> Histories = new Dictionary<int, List<ChatMsg>>();
        static bool loaded;
        const int MaxHistoryPerNpc = 30;

        public bool IsOpen => root != null && root.gameObject.activeSelf;

        static string HistoryPath => SaveSlots.ChatPathOf(SaveSlots.CurrentSlot);

        /// <summary>切换存档槽 / 重新开始后清掉内存里的聊天缓存。</summary>
        public static void ResetCache()
        {
            Histories.Clear();
            loaded = false;
        }

        static void EnsureLoaded()
        {
            if (loaded) return;
            loaded = true;
            Histories.Clear();
            try
            {
                if (!File.Exists(HistoryPath)) return;
                var store = JsonUtility.FromJson<ChatStore>(File.ReadAllText(HistoryPath, Encoding.UTF8));
                if (store == null || store.entries == null) return;
                foreach (var e in store.entries)
                {
                    if (e == null || string.IsNullOrEmpty(e.content)) continue;
                    int npc = Mathf.Clamp(e.npc, 0, VillagerService.Count - 1);
                    if (!Histories.TryGetValue(npc, out var list))
                    {
                        list = new List<ChatMsg>();
                        Histories[npc] = list;
                    }
                    list.Add(new ChatMsg { role = e.role == "user" ? "user" : "assistant", content = e.content, mood = e.mood ?? "" });
                }
                foreach (var kv in Histories)
                {
                    var l = kv.Value;
                    while (l.Count > MaxHistoryPerNpc) l.RemoveAt(0);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[山海经录] 读取聊天记录失败: " + e.Message);
            }
        }

        static void SaveHistories()
        {
            try
            {
                var store = new ChatStore();
                foreach (var kv in Histories)
                {
                    var l = kv.Value;
                    if (l == null) continue;
                    for (int i = 0; i < l.Count; i++)
                    {
                        var m = l[i];
                        if (m == null || string.IsNullOrEmpty(m.content)) continue;
                        store.entries.Add(new ChatEntry { npc = kv.Key, role = m.role, content = m.content, mood = m.mood ?? "" });
                    }
                }
                File.WriteAllText(HistoryPath, JsonUtility.ToJson(store), Encoding.UTF8);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[山海经录] 保存聊天记录失败: " + e.Message);
            }
        }

        // ------------------------------------------------------------ 构建
        public void Build(Transform parent)
        {
            font = AppFonts.UI;
            root = UIFactory.Rect(parent, "ChatPanel", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            UIFactory.FullImage(root, "Dim", null, new Color(0.05f, 0.04f, 0.03f, 0.62f), raycast: true);

            var panelImg = UIFactory.CenterImage(root, "Panel", UIFactory.Sliced("UI/panel", new Vector4(12, 12, 12, 12)), Color.white,
                Vector2.zero, new Vector2(1240f, 760f), raycast: true);
            panelImg.type = Image.Type.Sliced;
            panel = panelImg.rectTransform;

            titleText = UIFactory.Text(panel, "Title", "聊 天", 40, Palette.Ink, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -22f), new Vector2(620f, 50f), font, false, FontStyle.Bold);
            UIFactory.CenterImage(panel, "TitleDivider", PixelArt.UI("divider"), Palette.WithAlpha(Palette.Gold, 0.7f), new Vector2(0f, 326f), new Vector2(1140f, 4f));
            UIFactory.Button(panel, "CloseButton", "×", new Vector2(52f, 52f), new Vector2(1f, 1f), new Vector2(-54f, -34f), font, 32, Palette.Ink, Close, false);

            // 左侧名帖
            var card = UIFactory.CenterImage(panel, "NpcCard", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white,
                new Vector2(-432f, -34f), new Vector2(300f, 604f));
            card.type = Image.Type.Sliced;
            card.raycastTarget = false;
            var slotBg = UIFactory.CenterImage(card.transform, "AvatarBg", PixelArt.Hud("slot"), Color.white, new Vector2(0f, 118f), new Vector2(236f, 336f));
            slotBg.type = Image.Type.Sliced;
            slotBg.raycastTarget = false;
            avatar = UIFactory.CenterImage(card.transform, "Avatar", null, Color.white, new Vector2(0f, 118f), new Vector2(224f, 328f));
            avatar.preserveAspect = true;
            avatar.raycastTarget = false;
            nameText = UIFactory.CenterText(card.transform, "Name", "", 34, Palette.GoldLight, TextAnchor.MiddleCenter, new Vector2(0f, -78f), new Vector2(270f, 42f), font, false, FontStyle.Bold);
            identityText = UIFactory.CenterText(card.transform, "Identity", "", 20, Palette.ParchmentLight, TextAnchor.MiddleCenter, new Vector2(0f, -110f), new Vector2(270f, 26f), font);
            for (int i = 0; i < 10; i++)
            {
                var img = UIFactory.CenterImage(card.transform, "Heart" + i, PixelArt.Hud("heart_empty"), Color.white,
                    new Vector2(-108f + i * 24f, -142f), new Vector2(24f, 22f));
                img.raycastTarget = false;
                heartImgs[i] = img;
            }
            heartsText = UIFactory.CenterText(card.transform, "Hearts", "", 20, Palette.ParchmentLight, TextAnchor.MiddleCenter, new Vector2(0f, -168f), new Vector2(290f, 26f), font);
            statusText = UIFactory.CenterText(card.transform, "Status", "", 19, Palette.GoldLight, TextAnchor.MiddleCenter, new Vector2(0f, -196f), new Vector2(292f, 26f), font);
            UIFactory.CenterText(card.transform, "NpcHint", "每日首聊 +6 好感 · 真诚/冒犯影响好感\n右键送礼 · 每日 1 份 · 每 7 日 2 份", 16, Palette.WithAlpha(Palette.ParchmentLight, 0.78f),
                TextAnchor.MiddleCenter, new Vector2(0f, -237f), new Vector2(284f, 42f), font, false, FontStyle.Normal, 1.15f);
            // 恋爱结婚入口（仅可恋爱 NPC 显示：表白 / 求婚 / 成亲）
            romanceBtn = UIFactory.Button(card.transform, "RomanceButton", "表 白", new Vector2(252f, 42f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -280f), font, 21, Palette.White, OnRomanceClick, true, true);
            romanceLabel = romanceBtn.GetComponentInChildren<Text>();
            romanceBtn.gameObject.SetActive(false);

            // 右侧对话记录
            var logBg = UIFactory.CenterImage(panel, "LogBg", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white,
                new Vector2(168f, 134f), new Vector2(848f, 420f));
            logBg.type = Image.Type.Sliced;
            logBg.raycastTarget = false;
            logContent = UIFactory.CenterRect(logBg.transform, "LogContent", Vector2.zero, new Vector2(848f, 420f));
            logText = UIFactory.StretchText(logBg.transform, "LogText", "", 23, Palette.ParchmentLight, TextAnchor.LowerLeft, font,
                new Vector4(28f, 20f, 28f, 20f), false, FontStyle.Normal, 1.28f);

            // 快捷话题（不参与好感判定）
            for (int i = 0; i < QuickTopics.Length; i++)
            {
                int qi = i;
                var b = UIFactory.Button(panel, "Quick" + i, QuickTopics[i], new Vector2(262f, 48f), new Vector2(0.5f, 0.5f),
                    new Vector2(168f - 284f + i * 284f, -118f), font, 20, Palette.Ink, () => SendText(quickBtns[qi].GetComponentInChildren<Text>().text, true), false);
                quickBtns.Add(b);
            }

            // 输入行
            input = UIFactory.Input(panel, "ChatInput", "", "想说点什么……（最多 80 字）", new Vector2(660f, 58f), new Vector2(0.5f, 0.5f), new Vector2(70f, -182f), font, 23);
            input.characterLimit = 80;
            input.lineType = InputField.LineType.SingleLine;
            sendBtn = UIFactory.Button(panel, "SendButton", "发 送", new Vector2(164f, 58f), new Vector2(0.5f, 0.5f), new Vector2(498f, -182f), font, 26, Palette.White, OnSend, true, true);
            hintText = UIFactory.CenterText(panel, "Hint", "Enter 发送 · 点击输入框后可打字 · Esc 关闭", 19, Palette.InkSoft, TextAnchor.MiddleCenter,
                new Vector2(40f, -232f), new Vector2(800f, 28f), font);
            waitText = UIFactory.CenterText(panel, "Wait", "", 20, Palette.Gold, TextAnchor.MiddleRight, new Vector2(168f, -90f), new Vector2(360f, 28f), font);

            root.gameObject.SetActive(false);
        }

        public void Bind(MapController controller)
        {
            map = controller;
        }

        // ------------------------------------------------------------ 开关
        public void Open(int index)
        {
            EnsureLoaded();
            npcIndex = Mathf.Clamp(index, 0, VillagerService.Count - 1);
            busy = false;
            waitText.text = "";
            hintText.text = "Enter 发送 · 点击输入框后可打字 · Esc 关闭";
            if (root == null) return;
            root.gameObject.SetActive(true);
            input.text = "";
            RefreshNpc();
            // 村长阿禾：交谈时自动结算村长托付里已办妥的阶段
            if (npcIndex == 0)
            {
                var msgs = VillageQuestService.OnTalkToAhe(map, out bool changed);
                if (msgs != null && msgs.Count > 0)
                {
                    var h = History;
                    foreach (var m in msgs) h.Add(new ChatMsg { role = "assistant", content = m });
                    RefreshNpc();
                    while (h.Count > MaxHistoryPerNpc) h.RemoveAt(0);
                }
            }
            // v0.8：每日一次邻里传闻 / 节日次日余韵 / 生日开场白
            {
                var h = History;
                if (VillagerService.IsBirthdayToday(npcIndex))
                {
                    string bdFlag = "bd_greet_" + VillagerService.Today + "_" + npcIndex;
                    if (!InventoryManager.HasFlag(bdFlag))
                    {
                        InventoryManager.SetFlag(bdFlag);
                        string bdName = VillagerService.Get(npcIndex).name;
                        h.Add(new ChatMsg { role = "assistant", content = "（今天是我生辰呢……难得你还来看我。" + bdName + "笑着招呼你坐下。）" });
                        if (map != null) map.RequestSave();
                    }
                }
                string intro = VillageLifeService.ChatIntro(npcIndex);
                if (!string.IsNullOrEmpty(intro))
                {
                    h.Add(new ChatMsg { role = "assistant", content = intro });
                    if (map != null) map.RequestSave();
                }
                while (h.Count > MaxHistoryPerNpc) h.RemoveAt(0);
            }
            RefreshLog();
            SaveHistories();
            if (map != null) map.OnPanelChanged();
        }

        public void Close()
        {
            if (root == null) return;
            SaveHistories();
            input.DeactivateInputField();
            root.gameObject.SetActive(false);
            if (map != null) map.OnPanelChanged();
        }

        List<ChatMsg> History
        {
            get
            {
                if (!Histories.TryGetValue(npcIndex, out var h))
                {
                    h = new List<ChatMsg>();
                    Histories[npcIndex] = h;
                }
                return h;
            }
        }

        void RefreshNpc()
        {
            var p = VillagerService.Get(npcIndex);
            titleText.text = "与 " + p.name + " 闲谈";
            nameText.text = p.name;
            identityText.text = p.identity;
            avatar.sprite = PixelArt.VillagerPortrait(npcIndex);
            avatar.enabled = avatar.sprite != null;
            var topics = npcIndex == 0 ? QuickTopicsAhe : QuickTopics;
            for (int i = 0; i < quickBtns.Count; i++)
            {
                var lbl = quickBtns[i].GetComponentInChildren<Text>();
                if (lbl == null) continue;
                lbl.text = (i == 0 && VillagerService.IsBirthdayToday(npcIndex)) ? "祝你生辰快乐！" : topics[Mathf.Min(i, topics.Length - 1)];
            }
            int hearts = VillagerService.Hearts(npcIndex);
            for (int i = 0; i < 10; i++)
                heartImgs[i].sprite = PixelArt.Hud(i < hearts ? "heart_full" : "heart_empty");
            heartsText.text = "好感 " + VillagerService.Affinity(npcIndex) + " / " + VillagerService.MaxAffinity + " · " + hearts + " 心";
            statusText.text = VillagerService.TalkedToday(npcIndex) ? "今日已聊过" : "今日尚未聊 · 首次聊天 +6 好感";
            statusText.color = VillagerService.TalkedToday(npcIndex) ? Palette.WithAlpha(Palette.ParchmentLight, 0.75f) : Palette.GoldLight;
            string romanceStage = RomanceService.StageName(npcIndex);
            if (!string.IsNullOrEmpty(romanceStage))
                statusText.text = romanceStage == "恋人" ? p.name + "的心上人 · 恋人" : p.name + " · " + romanceStage;
            if (romanceBtn != null)
            {
                bool showRomance = RomanceService.IsRomanceable(npcIndex);
                romanceBtn.gameObject.SetActive(showRomance);
                if (showRomance)
                {
                    bool married = RomanceService.IsMarried(npcIndex);
                    romanceLabel.text = RomanceService.ActionLabel(npcIndex);
                    romanceBtn.interactable = !married;
                    romanceLabel.color = married ? Palette.WithAlpha(Palette.White, 0.65f) : Palette.White;
                    statusText.color = married ? new Color(1f, 0.62f, 0.68f) : (RomanceService.IsLover(npcIndex) ? new Color(1f, 0.55f, 0.62f) : statusText.color);
                }
            }

            // 第一次打开：给一句开场白
            var h = History;
            if (h.Count == 0)
            {
                string greet;
                if (RomanceService.IsMarried(npcIndex)) greet = "回来啦？今天的花我都给你留着呢。";
                else
                {
                    var prof = VillagerService.Get(npcIndex);
                    greet = prof.low != null && prof.low.Length > 0 ? prof.low[0] : "……";
                }
                h.Add(new ChatMsg { role = "assistant", content = greet });
            }
        }

        // ------------------------------------------------------------ 恋爱结婚（阿满）
        void OnRomanceClick()
        {
            if (busy || !RomanceService.IsRomanceable(npcIndex)) return;
            int stage = RomanceService.Stage(npcIndex);
            if (stage >= 3) return;
            string reason;
            bool ok = stage == 0 ? RomanceService.CanConfess(npcIndex, out reason)
                    : stage == 1 ? RomanceService.CanPropose(npcIndex, out reason)
                    : RomanceService.CanMarry(npcIndex, out reason);
            var h = History;
            if (!ok)
            {
                h.Add(new ChatMsg { role = "assistant", content = "（" + reason + "）", mood = "neutral" });
                AudioService.PlaySfx("sfx_error", 0.7f);
                hintText.text = reason + " · Esc 关闭";
                while (h.Count > MaxHistoryPerNpc) h.RemoveAt(0);
                RefreshLog();
                SaveHistories();
                return;
            }
            string p = VillagerService.Get(npcIndex).name;
            string userLine, reply, note;
            if (stage == 0)
            {
                RomanceService.Confess(npcIndex);
                userLine = p + "，我喜欢你，想一直陪在你身边。";
                reply = "（" + p + "脸一下子红了，把手里最艳的那枝花塞进你怀里）……那，这枝只给你。往后也每天都来，好不好？";
                note = "（好感 +" + RomanceService.LoverBonus + " · 你与" + p + "成为了恋人）";
            }
            else if (stage == 1)
            {
                RomanceService.Propose(npcIndex);
                userLine = p + "，收下这株" + ItemDatabase.FullName(RomanceService.ProposeItem) + "——往后余生，我们一起过，好吗？";
                reply = "（" + p + "小心地把瑶草捧在手心，眼睛亮晶晶的）嗯！我答应你！等挑个好日子，我们就成亲！";
                note = "（好感 +" + RomanceService.EngagedBonus + " · 已与" + p + "订婚）";
            }
            else
            {
                RomanceService.Marry(npcIndex);
                userLine = p + "，就今天吧——我们成亲。";
                reply = "（红绸挂上花摊，村里人都来道贺。" + p + "笑着挽住你的手）从今往后，你的衣裳我都给你熏上花香。回家啦，当家的！";
                note = "（全村同贺 · 你与" + p + "成亲了 · 婚后每日首聊额外 +" + RomanceService.MarriedDailyBonus + " 好感）";
            }
            if (map != null)
            {
                h.Add(new ChatMsg { role = "user", content = userLine });
                h.Add(new ChatMsg { role = "assistant", content = reply, mood = "like" });
                h.Add(new ChatMsg { role = "assistant", content = note, mood = "like" });
                while (h.Count > MaxHistoryPerNpc) h.RemoveAt(0);
                map.RequestSave();
                if (stage == 0) map.ShowNpcFloat(npcIndex, "好感 +" + RomanceService.LoverBonus, new Color(0.31f, 0.72f, 0.48f));
                else if (stage == 1) map.ShowNpcFloat(npcIndex, "好感 +" + RomanceService.EngagedBonus, new Color(0.31f, 0.72f, 0.48f));
                else
                {
                    if (map.hud != null) map.hud.Toast("红绸挂起，全村同贺——你与" + p + "成亲了！");
                    if (map.player != null)
                    {
                        Vector3 fp = map.player.transform.position + Vector3.up * 0.6f;
                        FxService.Debris(fp, new Color(0.95f, 0.35f, 0.4f), 12, 1.1f);
                        FxService.Debris(fp, new Color(1f, 0.84f, 0.4f), 12, 1.1f);
                    }
                }
            }
            AudioService.PlaySfx(stage == 2 ? "sfx_fest" : "sfx_gift", 0.85f);
            hintText.text = (stage == 0 ? "表白成功" : stage == 1 ? "求婚成功 · 瑶草 -1" : "成亲之喜") + " · Enter 发送 · Esc 关闭";
            RefreshNpc();
            RefreshLog();
            SaveHistories();
        }

        void RefreshLog()
        {
            var p = VillagerService.Get(npcIndex);
            var h = History;
            int start = h.Count;
            int usedH = 0;
            for (int i = h.Count - 1; i >= 0; i--)
            {
                var m = h[i];
                if (m == null || string.IsNullOrEmpty(m.content)) continue;
                string who = m.role == "user" ? PlayerName : p.name;
                int w = who.Length * 24 + 24;
                foreach (char ch in m.content) w += ch < 128 ? 12 : 24;
                int lines = Mathf.Max(1, Mathf.CeilToInt(w / 780f));
                int hpx = lines * 37;
                if (usedH + hpx > 340 && start < h.Count) break;
                usedH += hpx;
                start = i;
            }
            var sb = new StringBuilder();
            for (int i = start; i < h.Count; i++)
            {
                var m = h[i];
                if (m == null) continue;
                if (m.role == "user")
                    sb.Append("<color=#F7EBD0>").Append(PlayerName).Append("</color>：").Append(m.content).Append("\n");
                else if (m.content.StartsWith("（") && m.content.EndsWith("）"))
                {
                    string col = m.mood == "like" ? "#7ED6A5" : (m.mood == "dislike" ? "#E88A7E" : "#B9A98A");
                    sb.Append("<color=").Append(col).Append(">").Append(m.content).Append("</color>\n");
                }
                else
                {
                    string col = m.mood == "like" ? "#FFE7A8" : (m.mood == "dislike" ? "#E8B7AE" : "#F2D48E");
                    sb.Append("<color=").Append(col).Append(">").Append(p.name).Append("</color>：").Append(m.content).Append("\n");
                }
            }
            logText.text = sb.ToString();
        }

        string PlayerName
        {
            get
            {
                var s = GameStateManager.EnsureInstance();
                return string.IsNullOrWhiteSpace(s.nickname) ? "录师" : s.nickname;
            }
        }

        // ------------------------------------------------------------ 发送
        void Update()
        {
            if (!IsOpen) return;
            if (busy && Time.unscaledTime - busySince > 42f)
            {
                busy = false;
                SetSending(false);
                waitText.text = "";
                History.Add(new ChatMsg { role = "assistant", content = "（对方似乎走神了，没听清你的话。）" });
                RefreshLog();
                SaveHistories();
            }
            if (busy) return;
            bool enter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            if (enter && (input.isFocused || input.text.Length > 0)) OnSend();
        }

        void OnSend()
        {
            if (busy) return;
            string text = (input.text ?? "").Trim();
            if (text.Length == 0) { waitText.text = "先说点什么吧。"; return; }
            input.text = "";
            input.DeactivateInputField();
            SendText(text, false);
        }

        void SendText(string text, bool isQuick = false)
        {
            if (busy || npcIndex < 0 || string.IsNullOrEmpty(text)) return;
            var h = History;
            string prevUser = "";
            for (int i = h.Count - 1; i >= 0; i--)
                if (h[i] != null && h[i].role == "user") { prevUser = h[i].content; break; }
            bool repeat = !isQuick && AiMoodService.IsRepeat(prevUser, text);
            h.Add(new ChatMsg { role = "user", content = text });

            // 每日首次聊天加好感
            if (VillagerService.Talk(npcIndex, out int gained) && gained > 0)
            {
                h.Add(new ChatMsg { role = "assistant", content = "（好感 +" + gained + "）", mood = "like" });
                if (map != null) map.RequestSave();
            }
            // 生日当天在对话里送祝福：每日一次 +BirthdayBlessGain 好感
            if (VillagerService.TryBirthdayBless(npcIndex, text, out int blessGain))
            {
                string bname = VillagerService.Get(npcIndex).name;
                h.Add(new ChatMsg { role = "assistant", content = "（" + bname + "生辰祝福 · 好感 +" + blessGain + "）", mood = "like" });
                if (map != null)
                {
                    map.RequestSave();
                    map.ShowNpcFloat(npcIndex, "+" + blessGain + " 好感（生辰祝福）", new Color(0.95f, 0.62f, 0.30f));
                }
                AudioService.PlaySfx("sfx_gift", 0.8f);
            }
            RefreshNpc();
            RefreshLog();
            SaveHistories();
            busy = true;
            busySince = Time.unscaledTime;
            SetSending(true);
            bool allowAi = AiMoodService.CanCallAi(npcIndex);
            waitText.text = allowAi ? "正在思索……" : "对方想了想……";
            StartCoroutine(SendRoutine(text, isQuick, repeat, allowAi));
        }

        void SetSending(bool sending)
        {
            if (sendBtn != null) sendBtn.interactable = !sending;
        }

        IEnumerator SendRoutine(string userText, bool isQuick, bool repeat, bool allowAi)
        {
            var h = History;
            // 只把对话内容发给 AI（不含系统提示行）
            var sendList = new List<ChatMsg>();
            foreach (var m in h)
            {
                if (m == null) continue;
                if (m.content != null && m.content.StartsWith("（") && m.content.EndsWith("）")) continue;
                sendList.Add(m);
            }
            AiChatResult res = null;
            bool fromAi = false;
            yield return AiChatService.Send(npcIndex, PlayerName, sendList, (r, ai) => { res = r; fromAi = ai; }, allowAi);
            if (fromAi) AiMoodService.MarkAiCall(npcIndex);
            busy = false;
            SetSending(false);
            waitText.text = "";
            if (res == null || string.IsNullOrWhiteSpace(res.reply))
                res = new AiChatResult { reply = VillagerService.LocalReply(npcIndex, userText), mood = "neutral" };
            h.Add(new ChatMsg { role = "assistant", content = res.reply, mood = res.mood });

            int delta = AiMoodService.Settle(npcIndex, userText, res.mood, res.delta, fromAi, isQuick, repeat);
            if (delta != 0)
            {
                h.Add(new ChatMsg { role = "assistant", content = "（" + VillagerService.MoodLabel(npcIndex, delta) + "）", mood = delta > 0 ? "like" : "dislike" });
                AudioService.PlaySfx(delta > 0 ? "sfx_gift" : "sfx_error", 0.8f);
                if (map != null)
                    map.ShowNpcFloat(npcIndex, (delta > 0 ? "+" : "") + delta + " 好感",
                        delta > 0 ? new Color(0.31f, 0.72f, 0.48f) : new Color(0.78f, 0.30f, 0.27f));
            }
            else if (fromAi && res.mood == "dislike")
            {
                h.Add(new ChatMsg { role = "assistant", content = "（" + VillagerService.Get(npcIndex).name + "似乎不太高兴）", mood = "dislike" });
            }

            string tip = fromAi ? "由 AI 生成" : (allowAi ? "本地台词" : "今日 AI 次数已满 · 本地台词");
            string dTip = delta > 0 ? " · 好感 +" + delta : (delta < 0 ? " · 好感 " + delta : "");
            hintText.text = tip + dTip + " · Enter 发送 · Esc 关闭";
            while (h.Count > MaxHistoryPerNpc) h.RemoveAt(0);
            RefreshNpc();
            RefreshLog();
            SaveHistories();
            if (delta != 0 && map != null) map.RequestSave();
        }
    }
}
