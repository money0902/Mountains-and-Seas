using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>
    /// 背包面板（1280×760）：8 列格网 + 右侧详情栏 + 整理按钮。
    /// 左键：拿起 / 放下 / 合并 / 交换；右键：食用或使用；支持 24 / 32 / 40 格。
    /// 前 8 格与底部快捷栏是同一份数据（InventoryManager）。
    /// </summary>
    public class InventoryUI : MonoBehaviour
    {
        const float CellSize = 72f;
        const float CellGap = 8f;
        const int Cols = 8;
        const int MaxSlots = 40;

        class Cell
        {
            public RectTransform rt;
            public Image bg;
            public Image icon;
            public Text count;
            public Text label;
        }

        MapController map;
        Font font;
        RectTransform root;
        RectTransform panel;
        Text titleText;
        Text capText;
        Text coinText;

        readonly Cell[] cells = new Cell[MaxSlots];
        readonly List<SlotClickHandler> handlers = new List<SlotClickHandler>();

        // 详情栏
        Image detailIcon;
        Text detailName;
        Text detailCategory;
        Text detailDesc;
        Text detailMeta;
        Text heldText;

        int heldIndex = -1;
        int hoverIndex = -1;
        JournalUI.TabRefs tabs;

        public bool IsOpen => root != null && root.gameObject.activeSelf;

        // ------------------------------------------------------------ 构建
        public void Build(Transform parent)
        {
            font = AppFonts.UI;
            root = UIFactory.Rect(parent, "InventoryPanel", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            var dim = UIFactory.FullImage(root, "Dim", null, new Color(0.05f, 0.04f, 0.03f, 0.62f), raycast: true);
            dim.raycastTarget = true;

            var panelImg = UIFactory.CenterImage(root, "Panel", UIFactory.Sliced("UI/panel", new Vector4(12, 12, 12, 12)), Color.white, Vector2.zero, new Vector2(1280f, 760f), raycast: true);
            panelImg.type = Image.Type.Sliced;
            panel = panelImg.rectTransform;
            tabs = JournalUI.BuildTabs(panel, font, 1, OnTabSlot);

            // 标题
            titleText = UIFactory.Text(panel, "Title", "行 囊", 44, Palette.Ink, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(56f, -26f), new Vector2(220f, 56f), font, false, FontStyle.Bold);
            capText = UIFactory.Text(panel, "Capacity", "背包 0 / 24 格", 24, Palette.InkSoft, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(196f, -40f), new Vector2(360f, 36f), font);
            UIFactory.CenterImage(panel, "TitleDivider", PixelArt.UI("divider"), Palette.WithAlpha(Palette.Gold, 0.7f), new Vector2(0f, 280f), new Vector2(1160f, 4f));

            // 铜钱 + 关闭
            var coinIcon = UIFactory.Image(panel, "CoinIcon", PixelArt.Hud("icon_coin"), Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-156f, -32f), new Vector2(36f, 36f));
            coinIcon.raycastTarget = false;
            coinText = UIFactory.Text(panel, "CoinText", "500 文", 26, Palette.Ink, TextAnchor.MiddleRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-204f, -30f), new Vector2(170f, 40f), font, false, FontStyle.Bold);
            UIFactory.Button(panel, "CloseButton", "×", new Vector2(52f, 52f), new Vector2(1f, 1f), new Vector2(-56f, -36f), font, 32, Palette.Ink, Close, false);

            // 格网
            var grid = UIFactory.Rect(panel, "Grid", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(56f, -112f), new Vector2(640f, 400f));
            for (int i = 0; i < MaxSlots; i++)
            {
                int col = i % Cols, row = i / Cols;
                var c = new Cell();
                c.rt = UIFactory.Rect(grid, "Cell" + i, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(col * (CellSize + CellGap), -row * (CellSize + CellGap)), new Vector2(CellSize, CellSize));
                c.bg = c.rt.gameObject.AddComponent<Image>();
                c.bg.sprite = PixelArt.Hud("slot");
                c.bg.type = Image.Type.Sliced;
                c.bg.raycastTarget = true;

                var btn = c.rt.gameObject.AddComponent<Button>();
                btn.targetGraphic = c.bg;
                btn.transition = Selectable.Transition.ColorTint;
                var colors = btn.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1f, 0.95f, 0.84f, 1f);
                colors.pressedColor = new Color(0.82f, 0.76f, 0.66f, 1f);
                colors.selectedColor = Color.white;
                colors.fadeDuration = 0.05f;
                btn.colors = colors;

                var handler = c.rt.gameObject.AddComponent<SlotClickHandler>();
                handler.index = i;
                handler.onClick = OnCellClick;
                handler.onHover = OnCellHover;
                handlers.Add(handler);

                c.icon = UIFactory.Image(c.rt, "Icon", null, Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(52f, 52f));
                c.icon.preserveAspect = true;
                c.icon.raycastTarget = false;

                c.count = UIFactory.Text(c.rt, "Count", "", 20, Palette.Ink, TextAnchor.LowerRight,
                    new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(-6f, 4f), new Vector2(62f, 24f), font, shadow: false, style: FontStyle.Bold);
                c.label = UIFactory.Text(c.rt, "Quick", i < InventoryManager.HotbarSize ? (i + 1).ToString() : "", 15,
                    Palette.WithAlpha(Palette.InkLight, 0.85f), TextAnchor.UpperLeft,
                    new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(8f, -4f), new Vector2(30f, 20f), font);
                cells[i] = c;
            }

            // 整理按钮 + 操作提示
            UIFactory.Button(panel, "SortButton", "整 理", new Vector2(150f, 54f), new Vector2(0f, 0f), new Vector2(136f, 62f), font, 26, Palette.Ink, OnSort, false);
            UIFactory.Text(panel, "Hint", "左键 拿放 / 合并 / 交换\n右键 食用或使用　·　B / Esc 关闭", 20, Palette.InkSoft, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(312f, 30f), new Vector2(424f, 58f), font, lineSpacing: 1.1f);

            // 详情栏
            var side = UIFactory.Image(panel, "Detail", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -104f), new Vector2(500f, 610f), raycast: false);
            side.type = Image.Type.Sliced;

            var iconBg = UIFactory.Image(side.transform, "IconBg", UIFactory.Sliced("UI/slot", new Vector4(6, 6, 6, 6)), Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(108f, 108f));
            iconBg.type = Image.Type.Sliced;
            iconBg.raycastTarget = false;
            detailIcon = UIFactory.Image(iconBg.transform, "DetailIcon", null, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(82f, 82f));
            detailIcon.preserveAspect = true;
            detailIcon.raycastTarget = false;

            detailName = UIFactory.Text(side.transform, "DetailName", "", 36, Palette.GoldLight, TextAnchor.MiddleCenter,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -152f), new Vector2(-40f, 48f), font, false, FontStyle.Bold);
            detailCategory = UIFactory.Text(side.transform, "DetailCategory", "", 22, Palette.ParchmentLight, TextAnchor.MiddleCenter,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -202f), new Vector2(-40f, 32f), font);
            detailCategory.color = Palette.WithAlpha(Palette.ParchmentLight, 0.75f);
            detailDesc = UIFactory.Text(side.transform, "DetailDesc", "", 23, Palette.ParchmentLight, TextAnchor.UpperLeft,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(34f, -246f), new Vector2(-68f, 150f), font, lineSpacing: 1.25f);
            detailDesc.rectTransform.offsetMin = new Vector2(34f, 214f);
            detailDesc.rectTransform.offsetMax = new Vector2(-34f, -246f);

            detailMeta = UIFactory.Text(side.transform, "DetailMeta", "", 21, Palette.GoldLight, TextAnchor.LowerLeft,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 74f), new Vector2(-68f, 110f), font, lineSpacing: 1.22f);
            detailMeta.rectTransform.offsetMin = new Vector2(34f, 58f);
            detailMeta.rectTransform.offsetMax = new Vector2(-34f, 206f);

            heldText = UIFactory.Text(side.transform, "HeldText", "", 23, Palette.GoldLight, TextAnchor.MiddleCenter,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(-40f, 44f), font, false, FontStyle.Bold);

            root.gameObject.SetActive(false);
        }

        public void Bind(MapController controller)
        {
            map = controller;
        }

        void OnTabSlot(int slot)
        {
            if (slot == 1) return;
            if (map != null) map.OpenJournalFromInventory(slot);
        }

        // ------------------------------------------------------------ 开关
        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            if (root == null) return;
            heldIndex = -1;
            hoverIndex = -1;
            root.gameObject.SetActive(true);
            Refresh();
            if (map != null) map.OnPanelChanged();
        }

        public void Close()
        {
            if (root == null) return;
            heldIndex = -1;
            root.gameObject.SetActive(false);
            if (map != null) map.OnPanelChanged();
        }

        // ------------------------------------------------------------ 交互
        void OnCellClick(int index, int button)
        {
            if (index < 0 || index >= InventoryManager.Capacity) return;
            if (button == 1)
            {
                if (heldIndex >= 0) { heldIndex = -1; Refresh(); return; }
                var rslot = InventoryManager.GetSlot(index);
                if (rslot != null && !string.IsNullOrEmpty(rslot.id) && rslot.id.StartsWith("CRAFT_CHEST"))
                {
                    ChestManager.Open(rslot.id);
                    Close();
                    if (map != null) map.OpenChest();
                    return;
                }
                if (ShopService.UseItem(index, out string msg))
                {
                    if (map != null)
                    {
                        if (map.hud != null) map.hud.Toast(msg);
                        map.RequestSave();
                    }
                }
                else if (map != null && map.hud != null && !string.IsNullOrEmpty(msg))
                {
                    map.hud.Toast(msg);
                }
                Refresh();
                return;
            }

            // 左键
            if (heldIndex < 0)
            {
                if (InventoryManager.IsEmpty(index)) return;
                heldIndex = index;
            }
            else if (heldIndex == index)
            {
                heldIndex = -1;
            }
            else
            {
                InventoryManager.MoveOrSwap(heldIndex, index);
                heldIndex = -1;
            }
            Refresh();
        }

        void OnCellHover(int index)
        {
            hoverIndex = index;
            RefreshDetail();
        }

        void OnSort()
        {
            heldIndex = -1;
            hoverIndex = -1;
            InventoryManager.Sort();
            Refresh();
        }

        // ------------------------------------------------------------ 刷新
        public void Refresh()
        {
            if (root == null || !root.gameObject.activeSelf) return;
            int cap = InventoryManager.Capacity;
            int used = 0;
            for (int i = 0; i < cap; i++) if (!InventoryManager.IsEmpty(i)) used++;
            capText.text = "背包 " + used + " / " + cap + " 格";
            coinText.text = PlayerStats.Coins + " 文";

            for (int i = 0; i < MaxSlots; i++)
            {
                var c = cells[i];
                bool active = i < cap;
                c.rt.gameObject.SetActive(active);
                if (!active) continue;
                var slot = InventoryManager.GetSlot(i);
                bool empty = slot == null || string.IsNullOrEmpty(slot.id) || slot.count <= 0;
                bool sel = i == heldIndex;
                c.bg.sprite = PixelArt.Hud(sel ? "slot_sel" : "slot");
                c.icon.color = heldIndex >= 0 && !sel ? new Color(1f, 1f, 1f, 0.55f) : Color.white;
                if (empty)
                {
                    c.icon.enabled = false;
                    c.count.text = "";
                }
                else
                {
                    var sp = PixelArt.Item(slot.id);
                    c.icon.enabled = sp != null;
                    c.icon.sprite = sp;
                    c.count.text = slot.count > 1 ? slot.count.ToString() : "";
                }
            }
            RefreshDetail();
        }

        void RefreshDetail()
        {
            if (detailName == null) return;
            int idx = heldIndex >= 0 ? heldIndex : (hoverIndex >= 0 ? hoverIndex : -1);
            SlotData slot = (idx >= 0 && idx < InventoryManager.Capacity) ? InventoryManager.GetSlot(idx) : null;
            bool empty = slot == null || string.IsNullOrEmpty(slot.id) || slot.count <= 0;
            if (empty)
            {
                if (heldIndex >= 0 && hoverIndex >= 0 && hoverIndex != heldIndex)
                {
                    detailIcon.enabled = false;
                    detailName.text = "移到格子上";
                    detailCategory.text = "";
                    detailDesc.text = "左键：放到这个格子里（同类会合并，不同则交换）。\n再次点击手持的格子可放回原位。";
                    detailMeta.text = "";
                    heldText.text = DescribeHeld();
                    return;
                }
                detailIcon.enabled = false;
                bool anyItem = false;
                for (int i = 0; i < InventoryManager.Capacity; i++) if (!InventoryManager.IsEmpty(i)) { anyItem = true; break; }
                detailName.text = anyItem ? "查看详情" : "行囊空空";
                detailCategory.text = "";
                detailDesc.text = "把光标移到物品上查看详情。\n\n· 左键点一下拿起，再点另一格放下 / 合并 / 交换\n· 右键食用或使用消耗品\n· 前 8 格就是底部快捷栏（1–8 键 / 滚轮选择）";
                detailMeta.text = "";
                heldText.text = heldIndex >= 0 ? DescribeHeld() : "";
                return;
            }

            var def = ItemDatabase.Find(slot.id);
            if (def == null) return;
            detailIcon.enabled = true;
            detailIcon.sprite = PixelArt.Item(slot.id);
            detailName.text = ItemDatabase.FullName(slot.id) + (slot.count > 1 ? "  ×" + slot.count : "");
            detailCategory.text = def.CategoryName + (IsHotbar(idx) ? "　· 快捷栏第 " + (idx + 1) + " 格" : "");

            string desc = def.desc;
            if (def.IsTool && (def.id == "TOOL_AXE" || def.id == "TOOL_PICK"))
            {
                ToolKind k = def.id == "TOOL_AXE" ? ToolKind.Axe : ToolKind.Pick;
                desc += "\n当前：" + PlayerStats.ToolName(k) + "（每击伤害 " + PlayerStats.ToolDamage(k) + "）";
            }
            detailDesc.text = desc;

            var lines = new List<string>();
            if (def.price > 0) lines.Add("基价：" + def.price + " 文");
            if (def.usable)
            {
                if (def.fullRestore) lines.Add("食用：气血与体力回满");
                else if (BeastService.IsSpecialty(def.id))
                {
                    string bid = BeastService.SpecialtyBuffId(def.id);
                    string eat = def.energyRestore > 0 ? "气血与体力 +" + def.energyRestore : "";
                    if (!string.IsNullOrEmpty(bid))
                        eat += (eat.Length > 0 ? "；" : "") + "下场战斗·" + BeastService.SpecialtyBuffName(bid);
                    lines.Add("食用：" + eat);
                }
                else lines.Add("食用：气血 +" + def.energyRestore + " · 体力 +" + def.energyRestore);
            }
            if (GiftService.CanGift(def)) lines.Add("送礼：基础好感 +" + GiftService.BaseValue(def.id));
            if (def.IsTool || def.IsQuest) lines.Add("不可出售");
            else if (!def.CanSell || string.IsNullOrEmpty(def.sellTags)) lines.Add("无处收购");
            else
            {
                var shops = new List<string>();
                foreach (var tag in def.sellTags.Split(','))
                {
                    var part = tag.Trim();
                    if (part.Length == 0) continue;
                    int colon = part.IndexOf(':');
                    string key = colon >= 0 ? part.Substring(0, colon) : part;
                    if (key == "woodshop") key = "carpenter";
                    string factor = colon >= 0 ? part.Substring(colon + 1) : "1.0";
                    if (factor == "1.0") shops.Add(ShopCatalog.TitleOf(key));
                    else shops.Add(ShopCatalog.TitleOf(key) + "（" + factor + "×）");
                }
                lines.Add("收购：" + string.Join("、", shops));
            }
            detailMeta.text = string.Join("\n", lines);
            heldText.text = heldIndex >= 0 && hoverIndex != heldIndex ? DescribeHeld() : (heldIndex >= 0 ? DescribeHeld() : "");
        }

        static bool IsHotbar(int idx) => idx >= 0 && idx < InventoryManager.HotbarSize;

        string DescribeHeld()
        {
            var slot = InventoryManager.GetSlot(heldIndex);
            if (slot == null || string.IsNullOrEmpty(slot.id)) return "";
            var def = ItemDatabase.Find(slot.id);
            return "手持：" + (def != null ? ItemDatabase.FullName(slot.id) : slot.id) + " ×" + slot.count;
        }
    }
}
