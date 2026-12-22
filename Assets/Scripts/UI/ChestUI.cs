using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>木箱箱笼面板：上方箱格（普通木箱 16 格 / 雕花木箱 24 格），下方为行囊；点击一侧的整组物品移到另一侧。</summary>
    public class ChestUI : MonoBehaviour
    {
        const float CellSize = 64f;
        const float Gap = 8f;
        const int Cols = 8;

        class Cell
        {
            public RectTransform rt;
            public Image bg;
            public Image icon;
            public Text count;
        }

        MapController map;
        Font font;
        RectTransform root;
        Text titleText;
        Text capText;
        Text infoText;
        readonly Cell[] chestCells = new Cell[ChestManager.BigSize];
        readonly Cell[] invCells = new Cell[GameStateManager.SlotCapacity];

        public bool IsOpen => root != null && root.gameObject.activeSelf;

        public void Build(Transform parent)
        {
            font = AppFonts.UI;
            root = UIFactory.Rect(parent, "ChestPanel", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            UIFactory.FullImage(root, "Dim", null, new Color(0.05f, 0.04f, 0.03f, 0.62f), raycast: true);

            var panelImg = UIFactory.CenterImage(root, "Panel", UIFactory.Sliced("UI/panel", new Vector4(12, 12, 12, 12)), Color.white, Vector2.zero, new Vector2(700f, 880f), raycast: true);
            panelImg.type = Image.Type.Sliced;
            var panel = panelImg.rectTransform;

            titleText = UIFactory.Text(panel, "Title", "木 箱", 42, Palette.Ink, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -22f), new Vector2(290f, 54f), font, false, FontStyle.Bold);
            capText = UIFactory.Text(panel, "Cap", "箱笼 #0 · 0 / 16 格", 22, Palette.InkSoft, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(348f, -36f), new Vector2(280f, 34f), font);
            UIFactory.Button(panel, "CloseButton", "×", new Vector2(52f, 52f), new Vector2(1f, 1f), new Vector2(-48f, -30f), font, 32, Palette.Ink, Close, false);

            UIFactory.Text(panel, "ChestLabel", "箱 笼", 24, Palette.Ink, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(58f, -82f), new Vector2(200f, 32f), font, false, FontStyle.Bold);
            var cgrid = UIFactory.Rect(panel, "ChestGrid", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(58f, -116f), new Vector2(584f, 208f));
            for (int i = 0; i < ChestManager.BigSize; i++)
            {
                int col = i % Cols, row = i / Cols;
                chestCells[i] = MakeCell(cgrid, i, col, row, OnChestClick, OnChestHover);
            }

            UIFactory.CenterImage(panel, "Divider", PixelArt.UI("divider"), Palette.WithAlpha(Palette.Gold, 0.7f), new Vector2(0f, 88f), new Vector2(584f, 4f));
            UIFactory.Text(panel, "InvLabel", "行 囊", 24, Palette.Ink, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(58f, -390f), new Vector2(200f, 32f), font, false, FontStyle.Bold);
            UIFactory.Text(panel, "InvHint", "点击行囊里的物品 → 放进木箱", 20, Palette.InkSoft, TextAnchor.MiddleRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-58f, -394f), new Vector2(360f, 30f), font);
            var igrid = UIFactory.Rect(panel, "InvGrid", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(58f, -424f), new Vector2(584f, 352f));
            for (int i = 0; i < invCells.Length; i++)
            {
                int col = i % Cols, row = i / Cols;
                invCells[i] = MakeCell(igrid, i, col, row, OnInvClick, OnInvHover);
            }

            infoText = UIFactory.Text(panel, "Info", "点击箱内物品可取回行囊；箱子里的东西会随存档保存。", 20, Palette.InkSoft, TextAnchor.UpperLeft,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(58f, 44f), new Vector2(470f, 56f), font, false, FontStyle.Normal, 1.2f);
            UIFactory.Text(panel, "CloseHint", "Esc 关闭", 19, Palette.InkSoft, TextAnchor.MiddleRight,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-58f, 44f), new Vector2(150f, 28f), font);

            root.gameObject.SetActive(false);
        }

        Cell MakeCell(Transform parent, int i, int col, int row, System.Action<int, int> onClick, System.Action<int> onHover)
        {
            var c = new Cell();
            c.rt = UIFactory.Rect(parent, "Cell" + i, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(col * (CellSize + Gap), -row * (CellSize + Gap)), new Vector2(CellSize, CellSize));
            c.bg = c.rt.gameObject.AddComponent<Image>();
            c.bg.sprite = PixelArt.Hud("slot");
            c.bg.type = Image.Type.Sliced;
            c.bg.raycastTarget = true;
            var h = c.rt.gameObject.AddComponent<SlotClickHandler>();
            h.index = i; h.onClick = onClick; h.onHover = onHover;
            c.icon = UIFactory.Image(c.rt, "Icon", null, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(46f, 46f));
            c.icon.preserveAspect = true;
            c.icon.raycastTarget = false;
            c.count = UIFactory.Text(c.rt, "Count", "", 19, Palette.Ink, TextAnchor.LowerRight,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(-6f, 3f), new Vector2(56f, 22f), font, false, FontStyle.Bold);
            return c;
        }

        public void Bind(MapController controller) => map = controller;

        public void Open()
        {
            if (root == null) return;
            root.gameObject.SetActive(true);
            if (titleText != null) titleText.text = ChestManager.IsBig(ChestManager.ActiveId) ? "雕 花 木 箱" : "木 箱";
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

        void OnChestClick(int i, int button)
        {
            if (ChestManager.IsEmpty(i)) return;
            if (!ChestManager.MoveToInventory(i)) { Toast("行囊已满，放不下这一组。"); return; }
            if (map != null) map.RequestSave();
            Refresh();
        }

        void OnInvClick(int i, int button)
        {
            if (InventoryManager.IsEmpty(i)) return;
            if (!ChestManager.MoveFromInventory(i)) { Toast("木箱已经放满了。"); return; }
            if (map != null) map.RequestSave();
            Refresh();
        }

        void OnChestHover(int i)
        {
            if (i < 0) { ResetInfo(); return; }
            var s = ChestManager.GetSlot(i);
            if (s == null || string.IsNullOrEmpty(s.id)) { ResetInfo(); return; }
            ShowInfo(s.id);
        }

        void OnInvHover(int i)
        {
            if (i < 0 || i >= InventoryManager.Capacity) { ResetInfo(); return; }
            var s = InventoryManager.GetSlot(i);
            if (s == null || string.IsNullOrEmpty(s.id)) { ResetInfo(); return; }
            ShowInfo(s.id);
        }

        void ResetInfo()
        {
            if (infoText != null) infoText.text = "点击箱内物品可取回行囊；箱子里的东西会随存档保存。";
        }

        void ShowInfo(string id)
        {
            var def = ItemDatabase.Find(id);
            if (def == null) return;
            infoText.text = ItemDatabase.FullName(id) + "　·　" + def.CategoryName + "\n" + def.desc;
        }

        public void Refresh()
        {
            if (root == null || !root.gameObject.activeSelf) return;
            int cap = ChestManager.ActiveCapacity;
            capText.text = "箱笼 #" + ChestManager.NumberOf(ChestManager.ActiveId) + " · " + ChestManager.UsedCount() + " / " + cap + " 格";
            for (int i = 0; i < chestCells.Length; i++)
            {
                bool active = i < cap;
                chestCells[i].rt.gameObject.SetActive(active);
                if (active) Fill(chestCells[i], ChestManager.GetSlot(i), true);
            }
            for (int i = 0; i < invCells.Length; i++)
            {
                bool active = i < InventoryManager.Capacity;
                invCells[i].rt.gameObject.SetActive(active);
                if (active) Fill(invCells[i], InventoryManager.GetSlot(i), false);
            }
            ResetInfo();
        }

        void Fill(Cell c, SlotData s, bool chest)
        {
            bool empty = s == null || string.IsNullOrEmpty(s.id) || s.count <= 0;
            if (empty)
            {
                c.icon.enabled = false;
                c.count.text = "";
                c.bg.sprite = PixelArt.Hud("slot");
                return;
            }
            var sp = PixelArt.Item(s.id);
            c.icon.enabled = sp != null;
            c.icon.sprite = sp;
            c.count.text = s.count > 1 ? s.count.ToString() : "";
            c.bg.sprite = PixelArt.Hud("slot");
        }
    }
}
