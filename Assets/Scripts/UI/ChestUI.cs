using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>木箱箱笼面板：上方 16 格木箱，下方为行囊；点击一侧的整组物品移到另一侧。</summary>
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
        Text capText;
        Text infoText;
        readonly Cell[] chestCells = new Cell[ChestManager.Size];
        readonly Cell[] invCells = new Cell[GameStateManager.SlotCapacity];

        public bool IsOpen => root != null && root.gameObject.activeSelf;

        public void Build(Transform parent)
        {
            font = AppFonts.UI;
            root = UIFactory.Rect(parent, "ChestPanel", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            UIFactory.FullImage(root, "Dim", null, new Color(0.05f, 0.04f, 0.03f, 0.62f), raycast: true);

            var panelImg = UIFactory.CenterImage(root, "Panel", UIFactory.Sliced("UI/panel", new Vector4(12, 12, 12, 12)), Color.white, Vector2.zero, new Vector2(700f, 860f), raycast: true);
            panelImg.type = Image.Type.Sliced;
            var panel = panelImg.rectTransform;

            UIFactory.Text(panel, "Title", "木 箱", 42, Palette.Ink, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -22f), new Vector2(180f, 54f), font, false, FontStyle.Bold);
            capText = UIFactory.Text(panel, "Cap", "箱笼 0 / 16 格", 23, Palette.InkSoft, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(176f, -36f), new Vector2(320f, 34f), font);
            UIFactory.Button(panel, "CloseButton", "×", new Vector2(52f, 52f), new Vector2(1f, 1f), new Vector2(-48f, -30f), font, 32, Palette.Ink, Close, false);

            UIFactory.Text(panel, "ChestLabel", "箱 笼", 24, Palette.Ink, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(58f, -86f), new Vector2(200f, 32f), font, false, FontStyle.Bold);
            var cgrid = UIFactory.Rect(panel, "ChestGrid", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(58f, -122f), new Vector2(584f, 136f));
            for (int i = 0; i < ChestManager.Size; i++)
            {
                int col = i % Cols, row = i / Cols;
                chestCells[i] = MakeCell(cgrid, i, col, row, OnChestClick, OnChestHover);
            }

            UIFactory.CenterImage(panel, "Divider", PixelArt.UI("divider"), Palette.WithAlpha(Palette.Gold, 0.7f), new Vector2(0f, 135f), new Vector2(584f, 4f));
            UIFactory.Text(panel, "InvLabel", "行 囊", 24, Palette.Ink, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(58f, -290f), new Vector2(200f, 32f), font, false, FontStyle.Bold);
            UIFactory.Text(panel, "InvHint", "点击行囊里的物品 → 放进木箱", 20, Palette.InkSoft, TextAnchor.MiddleRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-58f, -294f), new Vector2(360f, 30f), font);
            var igrid = UIFactory.Rect(panel, "InvGrid", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(58f, -328f), new Vector2(584f, 352f));
            for (int i = 0; i < invCells.Length; i++)
            {
                int col = i % Cols, row = i / Cols;
                invCells[i] = MakeCell(igrid, i, col, row, OnInvClick, OnInvHover);
            }

            infoText = UIFactory.Text(panel, "Info", "点击箱内物品可取回行囊；箱子里的东西会随存档保存。", 20, Palette.InkSoft, TextAnchor.UpperLeft,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(58f, 46f), new Vector2(584f, 60f), font, false, FontStyle.Normal, 1.2f);
            UIFactory.CenterText(panel, "CloseHint", "Esc 关闭", 19, Palette.InkSoft, TextAnchor.MiddleRight, new Vector2(250f, -400f), new Vector2(160f, 28f), font);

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
            infoText.text = ItemDatabase.DisplayName(def) + "　·　" + def.CategoryName + "\n" + def.desc;
        }

        public void Refresh()
        {
            if (root == null || !root.gameObject.activeSelf) return;
            capText.text = "箱笼 " + ChestManager.UsedCount() + " / " + ChestManager.Size + " 格";
            for (int i = 0; i < chestCells.Length; i++)
                Fill(chestCells[i], ChestManager.GetSlot(i), true);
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
