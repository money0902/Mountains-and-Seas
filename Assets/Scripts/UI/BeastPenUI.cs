using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>B4 归庐异兽栏：3 个栏位安置已收服的异兽，每天共可喂 3 次，喂食立刻产出对应产物。</summary>
    public class BeastPenUI : MonoBehaviour
    {
        class Card
        {
            public Image pic;
            public Text nameText;
            public Text noteText;
            public Text feedList;
            public Button feedBtn;
            public Text feedLabel;
            public Button removeBtn;
        }

        MapController map;
        Font font;
        RectTransform root;
        Text feedCountText;
        Text pickTitle;
        readonly Card[] cards = new Card[GameStateManager.PenSlotCount];
        readonly List<Button> pickButtons = new List<Button>();
        readonly List<Text> pickLabels = new List<Text>();
        readonly List<string> pickKeys = new List<string>();

        public bool IsOpen => root != null && root.gameObject.activeSelf;

        public void Build(Transform parent)
        {
            font = AppFonts.UI;
            root = UIFactory.Rect(parent, "BeastPenPanel", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            UIFactory.FullImage(root, "Dim", null, new Color(0.05f, 0.04f, 0.03f, 0.62f), raycast: true);

            var panelImg = UIFactory.CenterImage(root, "Panel", UIFactory.Sliced("UI/panel", new Vector4(12, 12, 12, 12)), Color.white, Vector2.zero, new Vector2(960f, 740f), raycast: true);
            panelImg.type = Image.Type.Sliced;
            var panel = panelImg.rectTransform;

            UIFactory.Text(panel, "Title", "归 庐 · 异 兽 栏", 42, Palette.Ink, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -22f), new Vector2(400f, 54f), font, false, FontStyle.Bold);
            pickTitle = UIFactory.Text(panel, "Sub", "", 22, Palette.InkSoft, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(398f, -38f), new Vector2(360f, 32f), font);
            feedCountText = UIFactory.Text(panel, "FeedCount", "", 24, Palette.Ink, TextAnchor.MiddleRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-112f, -34f), new Vector2(260f, 34f), font, false, FontStyle.Bold);
            UIFactory.Button(panel, "CloseButton", "×", new Vector2(52f, 52f), new Vector2(1f, 1f), new Vector2(-48f, -30f), font, 32, Palette.Ink, Close, false);

            const float cw = 280f, ch = 412f, gap = 22f;
            float x0 = -(cw + gap);
            float y = 84f;
            for (int i = 0; i < cards.Length; i++)
            {
                var c = new Card();
                var bg = UIFactory.Image(panel, "Slot" + i, PixelArt.Hud("slot"), new Color(1f, 1f, 1f, 0.6f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x0 + i * (cw + gap), y), new Vector2(cw, ch));
                bg.type = Image.Type.Sliced;
                var t = bg.transform;
                c.pic = UIFactory.Image(t, "Pic", null, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 134f), new Vector2(132f, 132f));
                c.pic.preserveAspect = true;
                c.nameText = UIFactory.Text(t, "Name", "", 27, Palette.Ink, TextAnchor.MiddleCenter,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 49f), new Vector2(250f, 34f), font, false, FontStyle.Bold);
                c.noteText = UIFactory.Text(t, "Note", "", 18, Palette.InkSoft, TextAnchor.UpperCenter,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -1f), new Vector2(244f, 66f), font, false, FontStyle.Normal, 1.12f);
                c.feedList = UIFactory.Text(t, "FeedList", "", 16, new Color(0.5f, 0.38f, 0.2f), TextAnchor.UpperCenter,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(256f, 68f), font, false, FontStyle.Normal, 1.08f);
                c.feedBtn = UIFactory.Button(t, "Feed", "喂 食", new Vector2(160f, 46f), new Vector2(0.5f, 0.5f), new Vector2(0f, -131f), font, 24, Palette.Ink, OnFeed, true);
                c.feedLabel = c.feedBtn.GetComponentInChildren<Text>();
                c.removeBtn = UIFactory.Button(t, "Remove", "移出栏位", new Vector2(130f, 34f), new Vector2(0.5f, 0.5f), new Vector2(0f, -175f), font, 18, Palette.InkSoft, null, false);
                int idx = i;
                c.feedBtn.onClick.RemoveAllListeners();
                c.feedBtn.onClick.AddListener(() => OnFeedIdx(idx));
                c.removeBtn.onClick.RemoveAllListeners();
                c.removeBtn.onClick.AddListener(() => OnRemoveIdx(idx));
                cards[i] = c;
            }

            UIFactory.CenterImage(panel, "Divider", PixelArt.UI("divider"), Palette.WithAlpha(Palette.Gold, 0.7f), new Vector2(0f, -150f), new Vector2(840f, 4f));
            UIFactory.Text(panel, "PickTitle", "可安置的已收服异兽（点击放进空栏位）", 21, Palette.Ink, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(48f, 182f), new Vector2(600f, 30f), font, false, FontStyle.Bold);

            // 预建 9 个选择按钮（BeastPenService.Defs 数量）
            int n = BeastPenService.Defs.Length;
            const float bw = 92f, bh = 66f, bg2 = 8f;
            float total = n * bw + (n - 1) * bg2;
            float bx0 = -total * 0.5f + bw * 0.5f;
            for (int i = 0; i < n; i++)
            {
                var b = UIFactory.Button(panel, "Pick" + i, "", new Vector2(bw, bh), new Vector2(0.5f, 0f), new Vector2(bx0 + i * (bw + bg2), 100f), font, 19, Palette.Ink, null, false);
                int idx = i;
                b.onClick.RemoveAllListeners();
                b.onClick.AddListener(() => OnPick(idx));
                pickButtons.Add(b);
                pickLabels.Add(b.GetComponentInChildren<Text>());
            }
            UIFactory.Text(panel, "Foot", "喂食一次消耗 1 件吃食并立刻得到产物；每天共可喂 3 次，睡一觉后恢复。", 19, Palette.InkSoft, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(48f, 26f), new Vector2(700f, 28f), font);
            UIFactory.Text(panel, "CloseHint", "Esc 关闭", 19, Palette.InkSoft, TextAnchor.MiddleRight,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-48f, 26f), new Vector2(160f, 28f), font);

            root.gameObject.SetActive(false);
        }

        public void Bind(MapController controller) => map = controller;

        public void Open()
        {
            if (root == null) return;
            root.gameObject.SetActive(true);
            Refresh();
            if (map != null) map.OnPanelChanged();
        }

        public void Close()
        {
            if (root == null) return;
            root.gameObject.SetActive(false);
            if (map != null) map.OnPanelChanged();
        }

        void Toast(string msg)
        {
            if (map != null && map.hud != null) map.hud.Toast(msg);
        }

        void OnFeed() { }

        void OnFeedIdx(int slot)
        {
            if (BeastPenService.Feed(slot, out string msg))
            {
                Toast(msg);
                if (map != null) map.RequestSave();
            }
            else Toast(msg);
            Refresh();
        }

        void OnRemoveIdx(int slot)
        {
            if (BeastPenService.SetSlot(slot, "", out _))
            {
                if (map != null) map.RequestSave();
            }
            Refresh();
        }

        void OnPick(int i)
        {
            if (i < 0 || i >= pickKeys.Count) return;
            string key = pickKeys[i];
            for (int s = 0; s < GameStateManager.PenSlotCount; s++)
                if (BeastPenService.BeastKeyAt(s) == key) { Toast("这只异兽已经在栏里了。"); return; }
            int slot = -1;
            for (int s = 0; s < GameStateManager.PenSlotCount; s++)
                if (string.IsNullOrEmpty(BeastPenService.BeastKeyAt(s))) { slot = s; break; }
            if (slot < 0) { Toast("栏位已满，请先移出一只。"); return; }
            if (BeastPenService.SetSlot(slot, key, out string msg))
            {
                var b = BeastService.Get(key);
                Toast("已把「" + (b != null ? b.name : key) + "」安置进异兽栏。");
                if (map != null) map.RequestSave();
            }
            else Toast(msg);
            Refresh();
        }

        public void Refresh()
        {
            if (root == null || !root.gameObject.activeSelf) return;
            feedCountText.text = "今日已喂 " + BeastPenService.FeedCountToday + " / " + BeastPenService.MaxFeedsPerDay;
            for (int i = 0; i < cards.Length; i++)
            {
                var c = cards[i];
                var def = BeastPenService.DefAt(i);
                if (def == null)
                {
                    c.pic.enabled = false;
                    c.nameText.text = "空栏位";
                    c.noteText.text = "收服异兽后，可在下方选择安置进这个栏位。";
                    c.feedList.text = "";
                    c.feedBtn.gameObject.SetActive(false);
                    c.removeBtn.gameObject.SetActive(false);
                    continue;
                }
                var beast = BeastService.Get(def.key);
                c.pic.sprite = Resources.Load<Sprite>("Art/Beasts/" + def.key);
                c.pic.enabled = c.pic.sprite != null;
                c.nameText.text = beast != null ? beast.name : def.key;
                c.noteText.text = def.note;
                c.feedList.text = "吃食：" + BeastPenService.FeedListText(def);
                c.feedBtn.gameObject.SetActive(true);
                c.removeBtn.gameObject.SetActive(true);
                bool can = BeastPenService.CanFeed(i, out string reason);
                c.feedBtn.interactable = can;
                string feedId = BeastPenService.FirstFeedAvailable(def);
                if (can)
                {
                    c.feedLabel.text = "喂 食";
                    var fdef = ItemDatabase.Find(feedId);
                    c.feedList.text += "\n将喂：" + (fdef != null ? ItemDatabase.FullName(feedId) : feedId);
                }
                else if (BeastPenService.FeedLeft <= 0) c.feedLabel.text = "今日已喂满";
                else if (feedId == null) c.feedLabel.text = "没有吃食";
                else c.feedLabel.text = "行囊已满";
            }

            pickKeys.Clear();
            var caught = BeastPenService.CaughtBeasts();
            for (int i = 0; i < pickButtons.Count; i++)
            {
                bool on = i < caught.Count;
                pickButtons[i].gameObject.SetActive(on);
                if (!on) continue;
                string key = caught[i];
                pickKeys.Add(key);
                var beast = BeastService.Get(key);
                string nm = beast != null ? beast.name : key;
                pickLabels[i].text = nm;
                bool placed = false;
                for (int s = 0; s < GameStateManager.PenSlotCount; s++) if (BeastPenService.BeastKeyAt(s) == key) placed = true;
                pickButtons[i].interactable = !placed;
            }
            if (caught.Count == 0)
                pickTitle.text = "还没有可安置的已收服异兽";
            else pickTitle.text = "最多同时养 " + BeastPenService.SlotCount + " 只 · 每天喂 " + BeastPenService.MaxFeedsPerDay + " 次";
        }
    }
}
