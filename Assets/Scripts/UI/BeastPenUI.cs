using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>B4 归庐异兽栏：初始 3 个栏位（可扩建到 5 个），每天共可喂 3 次并抚摸每只 1 次，喂食立刻产出，抚摸过的灵兽隔夜更可能留下产物。</summary>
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
            public Button petBtn;
            public Text petLabel;
            public Button collectBtn;
            public Text collectLabel;
            public Button removeBtn;
        }

        MapController map;
        Font font;
        RectTransform root;
        Text feedCountText;
        Text pickTitle;
        Button upgradeBtn;
        Text upgradeLabel;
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
            upgradeBtn = UIFactory.Button(panel, "UpgradeButton", "扩建栏位", new Vector2(224f, 34f), new Vector2(1f, 1f), new Vector2(-112f, -78f), font, 18, Palette.Ink, OnUpgrade, true);
            upgradeLabel = upgradeBtn.GetComponentInChildren<Text>();

            const float cw = 168f, ch = 392f, gap = 12f;
            float x0 = -2f * (cw + gap);
            float y = 62f;
            for (int i = 0; i < cards.Length; i++)
            {
                var c = new Card();
                var bg = UIFactory.Image(panel, "Slot" + i, PixelArt.Hud("slot"), new Color(1f, 1f, 1f, 0.6f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x0 + i * (cw + gap), y), new Vector2(cw, ch));
                bg.type = Image.Type.Sliced;
                var t = bg.transform;
                c.pic = UIFactory.Image(t, "Pic", null, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 138f), new Vector2(92f, 92f));
                c.pic.preserveAspect = true;
                c.nameText = UIFactory.Text(t, "Name", "", 21, Palette.Ink, TextAnchor.MiddleCenter,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 78f), new Vector2(156f, 26f), font, false, FontStyle.Bold);
                c.noteText = UIFactory.Text(t, "Note", "", 13, Palette.InkSoft, TextAnchor.UpperCenter,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 42f), new Vector2(152f, 62f), font, false, FontStyle.Normal, 1.05f);
                c.feedList = UIFactory.Text(t, "FeedList", "", 12, new Color(0.5f, 0.38f, 0.2f), TextAnchor.UpperCenter,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -12f), new Vector2(156f, 56f), font, false, FontStyle.Normal, 1.02f);
                c.feedBtn = UIFactory.Button(t, "Feed", "喂 食", new Vector2(142f, 34f), new Vector2(0.5f, 0.5f), new Vector2(0f, -64f), font, 20, Palette.Ink, OnFeed, true);
                c.feedLabel = c.feedBtn.GetComponentInChildren<Text>();
                c.petBtn = UIFactory.Button(t, "Pet", "抚 摸", new Vector2(142f, 28f), new Vector2(0.5f, 0.5f), new Vector2(0f, -100f), font, 15, Palette.InkSoft, null, false);
                c.petLabel = c.petBtn.GetComponentInChildren<Text>();
                c.collectBtn = UIFactory.Button(t, "Collect", "收 取", new Vector2(142f, 28f), new Vector2(0.5f, 0.5f), new Vector2(0f, -131f), font, 15, Palette.InkSoft, null, false);
                c.collectLabel = c.collectBtn.GetComponentInChildren<Text>();
                c.removeBtn = UIFactory.Button(t, "Remove", "移出栏位", new Vector2(142f, 26f), new Vector2(0.5f, 0.5f), new Vector2(0f, -161f), font, 14, Palette.InkSoft, null, false);
                int idx = i;
                c.feedBtn.onClick.RemoveAllListeners();
                c.feedBtn.onClick.AddListener(() => OnFeedIdx(idx));
                c.petBtn.onClick.RemoveAllListeners();
                c.petBtn.onClick.AddListener(() => OnPetIdx(idx));
                c.collectBtn.onClick.RemoveAllListeners();
                c.collectBtn.onClick.AddListener(() => OnCollectIdx(idx));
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
            UIFactory.Text(panel, "Foot", "喂食消耗 1 件吃食并立刻得产物（每日共 3 次）；每日可抚摸每只灵兽 1 次，被抚摸的灵兽睡醒后大概率（85%，否则 50%）留下 1 份产物待收取。", 16, Palette.InkSoft, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(48f, 22f), new Vector2(740f, 28f), font);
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

        void OnPetIdx(int slot)
        {
            if (BeastPenService.Pet(slot, out string msg))
            {
                Toast(msg);
                if (map != null) map.RequestSave();
            }
            else Toast(msg);
            Refresh();
        }

        void OnCollectIdx(int slot)
        {
            if (BeastPenService.Collect(slot, out string msg))
            {
                Toast(msg);
                if (map != null) map.RequestSave();
            }
            else Toast(msg);
            Refresh();
        }

        void OnUpgrade()
        {
            if (BeastPenService.TryUpgrade(out string msg))
            {
                Toast(msg);
                if (map != null) map.RequestSave();
            }
            else Toast(msg);
            Refresh();
        }

        void OnPick(int i)
        {
            if (i < 0 || i >= pickKeys.Count) return;
            string key = pickKeys[i];
            for (int s = 0; s < BeastPenService.UnlockedCount; s++)
                if (BeastPenService.BeastKeyAt(s) == key) { Toast("这只异兽已经在栏里了。"); return; }
            int slot = -1;
            for (int s = 0; s < BeastPenService.UnlockedCount; s++)
                if (string.IsNullOrEmpty(BeastPenService.BeastKeyAt(s))) { slot = s; break; }
            if (slot < 0)
            {
                Toast(BeastPenService.Upgraded ? "栏位已满，请先移出一只。" : "栏位已满，可在右上方扩建栏位（3 → 5 位）。");
                return;
            }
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
            if (upgradeBtn != null && upgradeLabel != null)
            {
                bool canUp = BeastPenService.CanUpgrade(out string upReason);
                upgradeBtn.interactable = canUp;
                upgradeLabel.text = BeastPenService.Upgraded
                    ? "已扩建 · 共 " + BeastPenService.MaxSlots + " 位"
                    : "扩建栏位（" + BeastPenService.UpgradeWoodCount + " 硬木 + " + BeastPenService.UpgradeCoinCost + " 文）";
            }
            for (int i = 0; i < cards.Length; i++)
            {
                var c = cards[i];
                if (!BeastPenService.IsSlotUnlocked(i))
                {
                    c.pic.enabled = false;
                    c.nameText.text = "未扩建栏位";
                    c.noteText.text = "在右上方点击「扩建栏位」，花费 " + BeastPenService.UpgradeWoodCount + " 硬木与 " + BeastPenService.UpgradeCoinCost + " 文即可多养两只。";
                    c.feedList.text = "";
                    c.feedBtn.gameObject.SetActive(false);
                    c.petBtn.gameObject.SetActive(false);
                    c.collectBtn.gameObject.SetActive(false);
                    c.removeBtn.gameObject.SetActive(false);
                    continue;
                }
                var def = BeastPenService.DefAt(i);
                if (def == null)
                {
                    c.pic.enabled = false;
                    c.nameText.text = "空栏位";
                    c.noteText.text = "收服异兽后，可在下方选择安置进这个栏位。";
                    c.feedList.text = "";
                    c.feedBtn.gameObject.SetActive(false);
                    c.petBtn.gameObject.SetActive(false);
                    c.collectBtn.gameObject.SetActive(false);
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
                c.petBtn.gameObject.SetActive(true);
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

                bool petted = BeastPenService.PettedToday(i);
                c.petLabel.text = petted ? "今日已抚摸" : "抚 摸";
                c.petBtn.interactable = !petted;

                string pending = BeastPenService.PendingProduct(i);
                if (!string.IsNullOrEmpty(pending))
                {
                    c.collectBtn.gameObject.SetActive(true);
                    var pdef = ItemDatabase.Find(pending);
                    string pn = pdef != null ? ItemDatabase.DisplayName(pdef) : pending;
                    c.collectLabel.text = "收取 " + pn + "×" + BeastPenService.PendingCount(i);
                    c.collectBtn.interactable = InventoryManager.CanAdd(pending, Mathf.Max(1, BeastPenService.PendingCount(i)));
                }
                else
                {
                    c.collectBtn.gameObject.SetActive(true);
                    c.collectLabel.text = "暂无隔夜产物";
                    c.collectBtn.interactable = false;
                }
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
                for (int s = 0; s < BeastPenService.UnlockedCount; s++) if (BeastPenService.BeastKeyAt(s) == key) placed = true;
                pickButtons[i].interactable = !placed;
            }
            if (caught.Count == 0)
                pickTitle.text = "还没有可安置的已收服异兽";
            else pickTitle.text = "最多同时养 " + BeastPenService.UnlockedCount + " 只 · 每天喂 " + BeastPenService.MaxFeedsPerDay + " 次 · 每日可抚摸";
        }
    }
}
