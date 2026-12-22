using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>村民聊天面板：左侧像素头像与好感，右侧对话记录 + 输入框，接入 AI（未配置时用本地台词）。</summary>
    public class ChatUI : MonoBehaviour
    {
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

        public bool IsOpen => root != null && root.gameObject.activeSelf;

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
            UIFactory.CenterText(card.transform, "NpcHint", "每日首次聊天 +6 好感\n手持礼物时按鼠标右键赠送\n每人每日 1 份 · 每 7 日 2 份", 18, Palette.WithAlpha(Palette.ParchmentLight, 0.78f),
                TextAnchor.MiddleCenter, new Vector2(0f, -248f), new Vector2(284f, 68f), font, false, FontStyle.Normal, 1.18f);

            // 右侧对话记录
            var logBg = UIFactory.CenterImage(panel, "LogBg", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white,
                new Vector2(168f, 134f), new Vector2(848f, 420f));
            logBg.type = Image.Type.Sliced;
            logBg.raycastTarget = false;
            logContent = UIFactory.CenterRect(logBg.transform, "LogContent", Vector2.zero, new Vector2(848f, 420f));
            logText = UIFactory.StretchText(logBg.transform, "LogText", "", 23, Palette.ParchmentLight, TextAnchor.LowerLeft, font,
                new Vector4(28f, 20f, 28f, 20f), false, FontStyle.Normal, 1.28f);

            // 快捷话题
            for (int i = 0; i < QuickTopics.Length; i++)
            {
                int qi = i;
                var b = UIFactory.Button(panel, "Quick" + i, QuickTopics[i], new Vector2(262f, 48f), new Vector2(0.5f, 0.5f),
                    new Vector2(168f - 284f + i * 284f, -118f), font, 20, Palette.Ink, () => SendText(quickBtns[qi].GetComponentInChildren<Text>().text), false);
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
            npcIndex = Mathf.Clamp(index, 0, VillagerService.Count - 1);
            busy = false;
            waitText.text = "";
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
                    while (h.Count > 24) h.RemoveAt(0);
                }
            }
            RefreshLog();
            if (map != null) map.OnPanelChanged();
        }

        public void Close()
        {
            if (root == null) return;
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
                if (lbl != null) lbl.text = topics[Mathf.Min(i, topics.Length - 1)];
            }
            int hearts = VillagerService.Hearts(npcIndex);
            for (int i = 0; i < 10; i++)
                heartImgs[i].sprite = PixelArt.Hud(i < hearts ? "heart_full" : "heart_empty");
            heartsText.text = "好感 " + VillagerService.Affinity(npcIndex) + " / " + VillagerService.MaxAffinity + " · " + hearts + " 心";
            statusText.text = VillagerService.TalkedToday(npcIndex) ? "今日已聊过" : "今日尚未聊 · 首次聊天 +6 好感";
            statusText.color = VillagerService.TalkedToday(npcIndex) ? Palette.WithAlpha(Palette.ParchmentLight, 0.75f) : Palette.GoldLight;

            // 第一次打开：给一句开场白
            var h = History;
            if (h.Count == 0)
            {
                var prof = VillagerService.Get(npcIndex);
                string greet = prof.low != null && prof.low.Length > 0 ? prof.low[0] : "……";
                h.Add(new ChatMsg { role = "assistant", content = greet });
            }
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
            var sb = new System.Text.StringBuilder();
            for (int i = start; i < h.Count; i++)
            {
                var m = h[i];
                if (m == null) continue;
                if (m.role == "user")
                    sb.Append("<color=#F7EBD0>").Append(PlayerName).Append("</color>：").Append(m.content).Append("\n");
                else if (m.content.StartsWith("（") && m.content.EndsWith("）"))
                    sb.Append("<color=#B9A98A>").Append(m.content).Append("</color>\n");
                else
                    sb.Append("<color=#F2D48E>").Append(p.name).Append("</color>：").Append(m.content).Append("\n");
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
            SendText(text);
        }

        void SendText(string text)
        {
            if (busy || npcIndex < 0 || string.IsNullOrEmpty(text)) return;
            var h = History;
            h.Add(new ChatMsg { role = "user", content = text });

            // 每日首次聊天加好感
            if (VillagerService.Talk(npcIndex, out int gained) && gained > 0)
            {
                h.Add(new ChatMsg { role = "assistant", content = "（好感 +" + gained + "）" });
                if (map != null) map.RequestSave();
            }
            RefreshNpc();
            RefreshLog();
            busy = true;
            busySince = Time.unscaledTime;
            SetSending(true);
            waitText.text = "正在思索……";
            StartCoroutine(SendRoutine(h.Count));
        }

        void SetSending(bool sending)
        {
            if (sendBtn != null) sendBtn.interactable = !sending;
        }

        IEnumerator SendRoutine(int historyCount)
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
            string reply = null;
            yield return AiChatService.Send(npcIndex, PlayerName, sendList, (text, fromAi) =>
            {
                reply = text;
                if (!fromAi) hintText.text = "当前为本地台词模式（未配置 AI 密钥）· Esc 关闭";
                else hintText.text = "由 AI 生成 · Enter 发送 · Esc 关闭";
            });
            busy = false;
            SetSending(false);
            waitText.text = "";
            if (string.IsNullOrWhiteSpace(reply)) reply = VillagerService.LocalReply(npcIndex, "");
            h.Add(new ChatMsg { role = "assistant", content = reply });
            // 对话过长时只保留最近 24 条
            while (h.Count > 24) h.RemoveAt(0);
            RefreshLog();
        }
    }
}
