using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>A4 临川公告栏：每天贴出 2–3 张委托（固定种子），交付行囊里的物品换铜钱与委托人好感。</summary>
    public class QuestBoardUI : MonoBehaviour
    {
        class Row
        {
            public GameObject go;
            public Image icon;
            public Text title;
            public Text desc;
            public Text reward;
            public Text state;
            public Button btn;
            public Text btnLabel;
        }

        MapController map;
        Font font;
        RectTransform root;
        RectTransform rowsRoot;
        Text lockedText;
        readonly Row[] rows = new Row[4];
        readonly List<QuestDef> list = new List<QuestDef>();

        public bool IsOpen => root != null && root.gameObject.activeSelf;

        public void Build(Transform parent)
        {
            font = AppFonts.UI;
            root = UIFactory.Rect(parent, "QuestBoardPanel", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            UIFactory.FullImage(root, "Dim", null, new Color(0.05f, 0.04f, 0.03f, 0.62f), raycast: true);

            var panelImg = UIFactory.CenterImage(root, "Panel", UIFactory.Sliced("UI/panel", new Vector4(12, 12, 12, 12)), Color.white, Vector2.zero, new Vector2(900f, 760f), raycast: true);
            panelImg.type = Image.Type.Sliced;
            var panel = panelImg.rectTransform;

            UIFactory.Text(panel, "Title", "公 告 栏", 42, Palette.Ink, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -22f), new Vector2(260f, 54f), font, false, FontStyle.Bold);
            UIFactory.Text(panel, "Sub", "临川市 · 街心小广场 · 每日委托（每日清晨换新）", 22, Palette.InkSoft, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(250f, -38f), new Vector2(520f, 32f), font);
            UIFactory.Button(panel, "CloseButton", "×", new Vector2(52f, 52f), new Vector2(1f, 1f), new Vector2(-48f, -30f), font, 32, Palette.Ink, Close, false);

            lockedText = UIFactory.Text(panel, "Locked", "公告栏还没有开放。\n\n等招摇村村长阿禾把公告栏的规矩讲给你听之后，这里每天清晨都会贴出新的委托。", 26, Palette.InkSoft,
                TextAnchor.MiddleCenter, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(700f, 260f), font, false, FontStyle.Normal, 1.35f);

            rowsRoot = UIFactory.Rect(panel, "Rows", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rowsRoot.offsetMin = new Vector2(44f, 64f);
            rowsRoot.offsetMax = new Vector2(-44f, -96f);

            for (int i = 0; i < rows.Length; i++)
            {
                var r = new Row();
                var bg = UIFactory.Image(rowsRoot, "Row" + i, PixelArt.Hud("slot"), new Color(1f, 1f, 1f, 0.55f),
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -i * 170f), new Vector2(0f, 156f));
                bg.type = Image.Type.Sliced;
                r.go = bg.gameObject;
                r.icon = UIFactory.CenterImage(bg.transform, "Icon", null, Color.white, new Vector2(-352f, 0f), new Vector2(80f, 80f));
                r.icon.preserveAspect = true;
                r.title = UIFactory.Text(bg.transform, "Title", "", 28, Palette.Ink, TextAnchor.MiddleLeft,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(116f, -16f), new Vector2(420f, 38f), font, false, FontStyle.Bold);
                r.desc = UIFactory.Text(bg.transform, "Desc", "", 20, Palette.InkSoft, TextAnchor.UpperLeft,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(116f, -56f), new Vector2(470f, 56f), font, false, FontStyle.Normal, 1.15f);
                r.reward = UIFactory.Text(bg.transform, "Reward", "", 21, new Color(0.62f, 0.42f, 0.12f), TextAnchor.MiddleLeft,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(116f, -116f), new Vector2(470f, 30f), font, false, FontStyle.Bold);
                r.state = UIFactory.Text(bg.transform, "State", "", 20, Palette.InkSoft, TextAnchor.MiddleCenter,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-118f, 27f), new Vector2(170f, 30f), font);
                r.btn = UIFactory.Button(bg.transform, "Submit", "交 付", new Vector2(150f, 54f), new Vector2(1f, 0.5f), new Vector2(-104f, -22f), font, 25, Palette.Ink, OnSubmit, true);
                r.btnLabel = r.btn.GetComponentInChildren<Text>();
                rows[i] = r;
            }

            UIFactory.Text(panel, "Foot", "交付后扣除行囊里的对应物品，酬金与好感当场结算。", 19, Palette.InkSoft, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(48f, 24f), new Vector2(620f, 28f), font);
            UIFactory.Text(panel, "CloseHint", "Esc 关闭", 19, Palette.InkSoft, TextAnchor.MiddleRight,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-48f, 24f), new Vector2(160f, 28f), font);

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

        void OnSubmit()
        {
            if (map == null || SubmitIndex < 0 || SubmitIndex >= list.Count) return;
            var q = list[SubmitIndex];
            if (QuestBoardService.TrySubmit(q, out string msg))
            {
                Toast(msg);
                AudioService.PlaySfx("sfx_coin");
                map.RequestSave();
            }
            else Toast(msg);
            Refresh();
        }

        int SubmitIndex = -1;

        public void Refresh()
        {
            if (root == null || !root.gameObject.activeSelf) return;
            bool unlocked = QuestBoardService.IsUnlocked;
            lockedText.gameObject.SetActive(!unlocked);
            rowsRoot.gameObject.SetActive(unlocked);
            if (!unlocked) return;

            list.Clear();
            list.AddRange(QuestBoardService.QuestsForDay(SeasonWeatherService.Day));
            for (int i = 0; i < rows.Length; i++)
            {
                var r = rows[i];
                if (i >= list.Count) { r.go.SetActive(false); continue; }
                r.go.SetActive(true);
                var q = list[i];
                var idef = ItemDatabase.Find(q.itemId);
                r.icon.sprite = PixelArt.Item(q.itemId);
                r.icon.enabled = r.icon.sprite != null;
                r.title.text = (idef != null ? ItemDatabase.DisplayName(idef) : q.itemId) + " ×" + q.count;
                var prof = VillagerService.Get(Mathf.Clamp(q.giver, 0, VillagerService.Count - 1));
                r.desc.text = "委托人：" + prof.name + "　——　" + q.flavor;
                r.reward.text = "酬谢：" + q.rewardCoins + " 文　·　" + prof.name + "好感 +" + q.rewardAffinity;
                bool done = QuestBoardService.IsDone(q.id);
                bool can = QuestBoardService.CanSubmit(q, out string reason);
                if (done)
                {
                    r.state.text = "已交付";
                    r.btnLabel.text = "已完成";
                }
                else
                {
                    int have = InventoryManager.CountOf(q.itemId);
                    r.state.text = "已有 " + Mathf.Min(have, q.count) + " / " + q.count;
                    r.btnLabel.text = can ? "交 付" : "未 齐";
                }
                r.btn.interactable = can;
                r.btn.onClick.RemoveAllListeners();
                int idx = i;
                r.btn.onClick.AddListener(() => { SubmitIndex = idx; OnSubmit(); });
            }
        }
    }
}
