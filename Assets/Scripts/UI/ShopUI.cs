using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>
    /// 商店面板（1440×800）：购买 / 出售 / 服务 三个页签 + 结算提示。
    /// 打开时由 MapController.OpenShop 传入 ShopDef；博古斋的商品来自回流柜（每次休息后刷新 3 件）。
    /// </summary>
    public class ShopUI : MonoBehaviour
    {
        const float PanelW = 1440f;
        const float PanelH = 800f;
        const float RowW = 748f;
        const float RowH = 68f;
        const float RowStep = 74f;
        const int GoodsPerPage = 6;
        const float SellCell = 64f;
        const float SellGap = 6f;

        class SellSlot
        {
            public RectTransform rt;
            public Image bg;
            public Image icon;
            public Text count;
        }

        class ServiceRow
        {
            public string title;
            public string desc;
            public string button;
            public Action action;
            public bool enabled = true;
        }

        MapController map;
        Font font;
        RectTransform root;
        RectTransform panel;

        Text titleText;
        Text greetingText;
        Text coinText;
        Text statusText;

        Button[] tabButtons;
        Text[] tabLabels;
        GameObject[] pages;

        // 购买
        RectTransform buyList;
        Text buyIcon;   // 占位不用
        Image buyIconImg;
        Text buyName;
        Text buyCategory;
        Text buyDesc;
        Text buyPrice;
        Text buyOwned;
        Text qtyText;
        Text totalText;
        Button minusBtn, plusBtn, plus5Btn, confirmBtn;
        readonly List<GameObject> buyRows = new List<GameObject>();

        // 出售
        RectTransform sellGrid;
        readonly SellSlot[] sellCells = new SellSlot[InventoryManager.HotbarSize * 5];
        RectTransform sellCard;
        Image sellIcon;
        Text sellName;
        Text sellCategory;
        Text sellDesc;
        Text sellPrice;
        Text sellHint;
        Button sellOneBtn, sellAllBtn;

        // 服务
        RectTransform serviceList;
        readonly List<GameObject> serviceRows = new List<GameObject>();

        // 状态
        ShopDef shop;
        int tab;
        List<ShopGoods> goods = new List<ShopGoods>();
        int selectedGoods = -1;
        int goodsPage = 0;
        Text goodsPageText;
        Button goodsPrev, goodsNext;
        int buyQty = 1;
        int sellSlot = -1;
        int sellHover = -1;

        public bool IsOpen => root != null && root.gameObject.activeSelf;

        // ------------------------------------------------------------ 构建
        public void Build(Transform parent)
        {
            font = AppFonts.UI;
            root = UIFactory.Rect(parent, "ShopPanel", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            var dim = UIFactory.FullImage(root, "Dim", null, new Color(0.05f, 0.04f, 0.03f, 0.62f), raycast: true);
            dim.raycastTarget = true;

            var panelImg = UIFactory.CenterImage(root, "Panel", UIFactory.Sliced("UI/panel", new Vector4(12, 12, 12, 12)), Color.white, Vector2.zero, new Vector2(PanelW, PanelH), raycast: true);
            panelImg.type = Image.Type.Sliced;
            panel = panelImg.rectTransform;

            // 标题 / 招呼语 / 铜钱 / 关闭
            titleText = UIFactory.Text(panel, "Title", "商店", 42, Palette.Ink, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -20f), new Vector2(520f, 54f), font, false, FontStyle.Bold);
            greetingText = UIFactory.Text(panel, "Greeting", "", 22, Palette.InkSoft, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(48f, -76f), new Vector2(-460f, 32f), font);

            var coinIcon = UIFactory.Image(panel, "CoinIcon", PixelArt.Hud("icon_coin"), Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-152f, -28f), new Vector2(38f, 38f));
            coinIcon.raycastTarget = false;
            coinText = UIFactory.Text(panel, "CoinText", "500 文", 28, Palette.Ink, TextAnchor.MiddleRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-200f, -26f), new Vector2(200f, 42f), font, false, FontStyle.Bold);
            UIFactory.Button(panel, "CloseButton", "×", new Vector2(52f, 52f), new Vector2(1f, 1f), new Vector2(-54f, -34f), font, 32, Palette.Ink, Close, false);

            // 页签
            string[] tabNames = { "购 买", "出 售", "服 务" };
            tabButtons = new Button[3];
            tabLabels = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                tabButtons[i] = UIFactory.Button(panel, "Tab" + i, tabNames[i], new Vector2(150f, 50f), new Vector2(0f, 1f),
                    new Vector2(123f + i * 164f, -152f), font, 26, Palette.Ink, () => SwitchTab(idx), false);
                tabLabels[i] = tabButtons[i].GetComponentInChildren<Text>();
            }

            // 页内容区
            string[] pageNames = { "BuyPage", "SellPage", "ServicePage" };
            pages = new GameObject[3];
            for (int i = 0; i < 3; i++)
            {
                var p = UIFactory.Rect(panel, pageNames[i], Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                p.offsetMin = new Vector2(40f, 78f);
                p.offsetMax = new Vector2(-40f, -186f);
                pages[i] = p.gameObject;
            }

            BuildBuyPage(pages[0].transform);
            BuildSellPage(pages[1].transform);
            BuildServicePage(pages[2].transform);

            statusText = UIFactory.Text(panel, "Status", "", 24, Palette.InkSoft, TextAnchor.MiddleCenter,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(-80f, 42f), font, false, FontStyle.Bold);

            root.gameObject.SetActive(false);
        }

        void BuildBuyPage(Transform page)
        {
            buyList = UIFactory.Rect(page, "GoodsList", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 0f), new Vector2(-600f, 0f));
            buyList.offsetMin = new Vector2(0f, 0f);
            buyList.offsetMax = new Vector2(-600f, 0f);
            goodsPrev = UIFactory.Button(buyList, "GoodsPrev", "‹", new Vector2(64f, 40f), new Vector2(0f, 1f), new Vector2(40f, -486f), font, 28, Palette.Ink, () =>
            {
                if (goodsPage > 0) { goodsPage--; selectedGoods = goodsPage * GoodsPerPage; buyQty = 1; RefreshBuy(); }
            }, false);
            goodsPageText = UIFactory.Text(buyList, "GoodsPage", "", 22, Palette.Ink, TextAnchor.MiddleCenter,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(84f, -466f), new Vector2(150f, 40f), font);
            goodsNext = UIFactory.Button(buyList, "GoodsNext", "›", new Vector2(64f, 40f), new Vector2(0f, 1f), new Vector2(250f, -486f), font, 28, Palette.Ink, () =>
            {
                if ((goodsPage + 1) * GoodsPerPage < goods.Count) { goodsPage++; selectedGoods = goodsPage * GoodsPerPage; buyQty = 1; RefreshBuy(); }
            }, false);

            // 右侧商品卡
            var card = UIFactory.Image(page, "BuyCard", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white,
                new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(0f, 0f), new Vector2(560f, 0f), raycast: false);
            card.type = Image.Type.Sliced;
            var crt = card.rectTransform;
            crt.offsetMin = new Vector2(-560f, 0f);
            crt.offsetMax = new Vector2(0f, 0f);

            var iconBg = UIFactory.Image(card.transform, "IconBg", UIFactory.Sliced("UI/slot", new Vector4(6, 6, 6, 6)), Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(92f, 92f));
            iconBg.type = Image.Type.Sliced;
            iconBg.raycastTarget = false;
            buyIconImg = UIFactory.Image(iconBg.transform, "Icon", null, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(72f, 72f));
            buyIconImg.preserveAspect = true;
            buyIconImg.raycastTarget = false;

            buyName = UIFactory.Text(card.transform, "Name", "", 34, Palette.GoldLight, TextAnchor.MiddleCenter,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -108f), new Vector2(-40f, 42f), font, false, FontStyle.Bold);
            buyCategory = UIFactory.Text(card.transform, "Category", "", 21, Palette.ParchmentLight, TextAnchor.MiddleCenter,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -148f), new Vector2(-40f, 26f), font);
            buyCategory.color = Palette.WithAlpha(Palette.ParchmentLight, 0.7f);
            buyDesc = UIFactory.Text(card.transform, "Desc", "", 21, Palette.ParchmentLight, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(34f, -174f), new Vector2(-68f, 92f), font, lineSpacing: 1.2f);
            buyPrice = UIFactory.Text(card.transform, "Price", "", 25, Palette.GoldLight, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(34f, -272f), new Vector2(-68f, 30f), font, false, FontStyle.Bold);
            buyOwned = UIFactory.Text(card.transform, "Owned", "", 21, Palette.ParchmentLight, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(34f, -300f), new Vector2(-68f, 28f), font);
            buyOwned.color = Palette.WithAlpha(Palette.ParchmentLight, 0.75f);

            // 数量步进器
            minusBtn = UIFactory.Button(card.transform, "Minus", "−", new Vector2(56f, 50f), new Vector2(0f, 1f), new Vector2(62f, -358f), font, 32, Palette.Ink, () => ChangeQty(-1), false);
            qtyText = UIFactory.Text(card.transform, "Qty", "1", 30, Palette.ParchmentLight, TextAnchor.MiddleCenter,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(152f, -358f), new Vector2(100f, 50f), font, false, FontStyle.Bold);
            plusBtn = UIFactory.Button(card.transform, "Plus", "+", new Vector2(56f, 50f), new Vector2(0f, 1f), new Vector2(242f, -358f), font, 32, Palette.Ink, () => ChangeQty(1), false);
            plus5Btn = UIFactory.Button(card.transform, "Plus5", "+5", new Vector2(64f, 50f), new Vector2(0f, 1f), new Vector2(322f, -358f), font, 26, Palette.Ink, () => ChangeQty(5), false);

            totalText = UIFactory.Text(card.transform, "Total", "合计 0 文", 29, Palette.GoldLight, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(34f, -388f), new Vector2(-68f, 38f), font, false, FontStyle.Bold);

            confirmBtn = UIFactory.Button(card.transform, "Confirm", "确认购买", new Vector2(300f, 60f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), font, 28, Palette.White, OnConfirmBuy, true, true);
        }

        void BuildSellPage(Transform page)
        {
            sellGrid = UIFactory.Rect(page, "SellGrid", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(600f, 420f));
            for (int i = 0; i < sellCells.Length; i++)
            {
                int col = i % 8, row = i / 8;
                var c = new SellSlot();
                c.rt = UIFactory.Rect(sellGrid, "Cell" + i, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(col * (SellCell + SellGap), -row * (SellCell + SellGap)), new Vector2(SellCell, SellCell));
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
                colors.fadeDuration = 0.05f;
                btn.colors = colors;

                var handler = c.rt.gameObject.AddComponent<SlotClickHandler>();
                handler.index = i;
                handler.onClick = OnSellCellClick;
                handler.onHover = OnSellCellHover;

                c.icon = UIFactory.Image(c.rt, "Icon", null, Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(46f, 46f));
                c.icon.preserveAspect = true;
                c.icon.raycastTarget = false;
                c.count = UIFactory.Text(c.rt, "Count", "", 18, Palette.Ink, TextAnchor.LowerRight,
                    new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(-5f, 3f), new Vector2(56f, 22f), font, shadow: false, style: FontStyle.Bold);
                sellCells[i] = c;
            }

            var tip = UIFactory.Text(page, "SellTip", "点击左侧背包里的物品，查看本店收购价。本店不收的东西会灰显。", 22, Palette.InkSoft, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -392f), new Vector2(600f, 60f), font);
            tip.lineSpacing = 1.2f;

            // 右侧收购卡
            var card = UIFactory.Image(page, "SellCard", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white,
                new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(0f, 0f), new Vector2(560f, 0f), raycast: false);
            card.type = Image.Type.Sliced;
            sellCard = card.rectTransform;
            sellCard.offsetMin = new Vector2(-560f, 0f);
            sellCard.offsetMax = new Vector2(0f, 0f);

            var iconBg = UIFactory.Image(card.transform, "IconBg", UIFactory.Sliced("UI/slot", new Vector4(6, 6, 6, 6)), Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(92f, 92f));
            iconBg.type = Image.Type.Sliced;
            iconBg.raycastTarget = false;
            sellIcon = UIFactory.Image(iconBg.transform, "Icon", null, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(72f, 72f));
            sellIcon.preserveAspect = true;
            sellIcon.raycastTarget = false;

            sellName = UIFactory.Text(card.transform, "Name", "", 34, Palette.GoldLight, TextAnchor.MiddleCenter,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -108f), new Vector2(-40f, 42f), font, false, FontStyle.Bold);
            sellCategory = UIFactory.Text(card.transform, "Category", "", 21, Palette.ParchmentLight, TextAnchor.MiddleCenter,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -148f), new Vector2(-40f, 26f), font);
            sellCategory.color = Palette.WithAlpha(Palette.ParchmentLight, 0.7f);
            sellDesc = UIFactory.Text(card.transform, "Desc", "", 23, Palette.ParchmentLight, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(34f, -178f), new Vector2(-68f, 88f), font, lineSpacing: 1.2f);
            sellPrice = UIFactory.Text(card.transform, "Price", "", 28, Palette.GoldLight, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(34f, -268f), new Vector2(-68f, 78f), font, false, FontStyle.Bold);
            sellPrice.lineSpacing = 1.22f;
            sellHint = UIFactory.Text(card.transform, "Hint", "", 21, Palette.ParchmentLight, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(34f, -348f), new Vector2(-68f, 30f), font);
            sellHint.color = Palette.WithAlpha(Palette.ParchmentLight, 0.7f);

            sellOneBtn = UIFactory.Button(card.transform, "SellOne", "卖 1 个", new Vector2(224f, 58f), new Vector2(0.5f, 0f), new Vector2(-128f, 44f), font, 27, Palette.Ink, () => DoSell(1), false);
            sellAllBtn = UIFactory.Button(card.transform, "SellAll", "全部卖出", new Vector2(224f, 58f), new Vector2(0.5f, 0f), new Vector2(128f, 44f), font, 27, Palette.White, () => DoSell(-1), true, true);
        }

        void BuildServicePage(Transform page)
        {
            serviceList = UIFactory.Rect(page, "ServiceList", Vector2.zero, Vector2.one, new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
            serviceList.offsetMin = Vector2.zero;
            serviceList.offsetMax = Vector2.zero;
        }

        public void Bind(MapController controller)
        {
            map = controller;
        }

        // ------------------------------------------------------------ 开关
        public void Open(ShopDef def)
        {
            if (root == null || def == null) return;
            shop = def;
            tab = 0;
            sellSlot = -1;
            sellHover = -1;
            SetStatus("", false);
            LoadGoods();
            goodsPage = 0;
            selectedGoods = goods.Count > 0 ? 0 : -1;
            buyQty = 1;
            root.gameObject.SetActive(true);
            Refresh();
            if (map != null) map.OnPanelChanged();
        }

        public void Close()
        {
            if (root == null) return;
            root.gameObject.SetActive(false);
            shop = null;
            if (map != null) map.OnPanelChanged();
        }

        void LoadGoods()
        {
            goods = new List<ShopGoods>();
            if (shop == null) return;
            if (shop.id == "curio") goods.AddRange(ShopService.GetCurioGoods());
            else if (shop.goods != null) goods.AddRange(shop.goods);
        }

        void SwitchTab(int t)
        {
            tab = t;
            SetStatus("", false);
            Refresh();
        }

        void Refresh()
        {
            if (root == null || !root.gameObject.activeSelf || shop == null) return;
            titleText.text = shop.title;
            greetingText.text = shop.greeting ?? "";
            coinText.text = PlayerStats.Coins + " 文";

            for (int i = 0; i < 3; i++)
            {
                bool active = i == tab;
                var img = tabButtons[i].GetComponent<Image>();
                img.sprite = UIFactory.Sliced(active ? "UI/btn_primary" : "UI/btn", new Vector4(10, 10, 10, 10));
                img.color = Color.white;
                tabLabels[i].color = active ? Palette.White : Palette.Ink;
                pages[i].SetActive(active);
            }
            // 没有服务的店隐藏「服务」页签
            bool hasService = shop.services != null && shop.services.Count > 0;
            tabButtons[2].gameObject.SetActive(hasService);
            if (!hasService && tab == 2) { tab = 0; }

            if (tab == 0) RefreshBuy();
            else if (tab == 1) RefreshSell();
            else RefreshService();
        }

        // ------------------------------------------------------------ 购买页
        void RefreshBuy()
        {
            for (int i = 0; i < buyRows.Count; i++) Destroy(buyRows[i]);
            buyRows.Clear();

            int pageCount = Mathf.Max(1, Mathf.CeilToInt(goods.Count / (float)GoodsPerPage));
            goodsPage = Mathf.Clamp(goodsPage, 0, pageCount - 1);
            if (goodsPageText != null) goodsPageText.text = (goodsPage + 1) + " / " + pageCount;
            if (goodsPrev != null) goodsPrev.interactable = goodsPage > 0;
            if (goodsNext != null) goodsNext.interactable = goodsPage < pageCount - 1;
            int rowStart = goodsPage * GoodsPerPage;
            for (int i = 0; i < GoodsPerPage && rowStart + i < goods.Count; i++)
            {
                int gi = rowStart + i;
                var g = goods[gi];
                var def = ItemDatabase.Find(g.itemId);
                if (def == null) continue;
                int idx = gi;
                var rowRt = UIFactory.Rect(buyList, "Row" + i, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(0f, -i * RowStep), new Vector2(RowW, RowH));
                var bg = rowRt.gameObject.AddComponent<Image>();
                bg.sprite = UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10));
                bg.type = Image.Type.Sliced;
                bg.raycastTarget = true;
                bg.color = gi == selectedGoods ? new Color(1f, 0.86f, 0.62f, 1f) : Color.white;
                var btn = rowRt.gameObject.AddComponent<Button>();
                btn.targetGraphic = bg;
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => { selectedGoods = idx; buyQty = 1; SetStatus("", false); RefreshBuy(); });

                var icon = UIFactory.Image(rowRt, "Icon", PixelArt.Item(g.itemId), Color.white,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(48f, 48f));
                icon.preserveAspect = true;
                icon.raycastTarget = false;

                UIFactory.Text(rowRt, "Name", ItemDatabase.DisplayName(def), 26, Palette.ParchmentLight, TextAnchor.MiddleLeft,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(72f, 0f), new Vector2(360f, 40f), font, false, FontStyle.Bold);
                UIFactory.Text(rowRt, "Price", g.price + " 文", 26, Palette.GoldLight, TextAnchor.MiddleRight,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-150f, 0f), new Vector2(150f, 40f), font, false, FontStyle.Bold);
                string owned = "持有 " + InventoryManager.CountOf(g.itemId);
                if (g.limitedOne) owned += "　限购 1";
                int left0 = ShopService.Remaining(shop.id, g);
                if (left0 >= 0) owned = left0 > 0 ? "今日余 " + left0 : "明日再来";
                UIFactory.Text(rowRt, "Owned", owned, 19, Palette.WithAlpha(Palette.ParchmentLight, 0.75f), TextAnchor.MiddleRight,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(140f, 34f), font);

                buyRows.Add(rowRt.gameObject);
            }

            if (goods.Count == 0)
            {
                var empty = UIFactory.Rect(buyList, "Empty", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(RowW, 100f));
                UIFactory.StretchText(empty, "EmptyText", "回流柜暂时空着，休息后会有新的东西漏出来。", 24, Palette.InkSoft, TextAnchor.MiddleLeft, font, new Vector4(8f, 0f, 8f, 0f));
                buyRows.Add(empty.gameObject);
            }

            // 右侧卡片
            bool has = selectedGoods >= 0 && selectedGoods < goods.Count;
            var g2 = has ? goods[selectedGoods] : null;
            var def2 = g2 != null ? ItemDatabase.Find(g2.itemId) : null;
            if (def2 == null)
            {
                buyIconImg.enabled = false;
                buyName.text = "—";
                buyCategory.text = "";
                buyDesc.text = "";
                buyPrice.text = "";
                buyOwned.text = "";
                qtyText.text = "0";
                totalText.text = "";
                confirmBtn.interactable = false;
                return;
            }
            buyIconImg.enabled = true;
            buyIconImg.sprite = PixelArt.Item(g2.itemId);
            buyName.text = ItemDatabase.DisplayName(def2);
            buyCategory.text = def2.CategoryName;
            buyDesc.text = def2.desc;
            buyPrice.text = "单价 " + g2.price + " 文";
            int leftNow = ShopService.Remaining(shop.id, g2);
            string limitLine = g2.limitedOne ? "　·　每件限购 1 件" : (leftNow >= 0 ? (leftNow > 0 ? "　·　今日限购 6，余 " + leftNow + " 份" : "　·　今日已售罄，明日再来") : "");
            buyOwned.text = "背包持有 " + InventoryManager.CountOf(g2.itemId) + " 件" + limitLine;
            int max = g2.limitedOne ? 1 : (leftNow >= 0 ? Mathf.Max(1, leftNow) : 99);
            buyQty = Mathf.Clamp(buyQty, 1, max);
            qtyText.text = buyQty.ToString();
            totalText.text = "合计 " + (buyQty * g2.price) + " 文";
            bool can = PlayerStats.Coins >= buyQty * g2.price && InventoryManager.CanAdd(g2.itemId, buyQty) && (leftNow < 0 || leftNow >= buyQty);
            confirmBtn.interactable = can;
        }

        void ChangeQty(int delta)
        {
            if (selectedGoods < 0 || selectedGoods >= goods.Count) return;
            var g = goods[selectedGoods];
            if (g.limitedOne) { buyQty = 1; RefreshBuy(); return; }
            int left = ShopService.Remaining(shop.id, g);
            int max = left >= 0 ? Mathf.Max(1, left) : 99;
            buyQty = Mathf.Clamp(buyQty + delta, 1, max);
            RefreshBuy();
        }

        void OnConfirmBuy()
        {
            if (selectedGoods < 0 || selectedGoods >= goods.Count) return;
            var g = goods[selectedGoods];
            bool ok = ShopService.Buy(shop, g, buyQty, out string msg);
            if (ok)
            {
                if (shop.id == "curio")
                {
                    LoadGoods();
                    selectedGoods = goods.Count > 0 ? Mathf.Min(selectedGoods, goods.Count - 1) : -1;
                    buyQty = 1;
                }
                if (map != null) map.RequestSave();
            }
            SetStatus(msg, !ok);
            Refresh();
        }

        // ------------------------------------------------------------ 出售页
        void RefreshSell()
        {
            int cap = InventoryManager.Capacity;
            for (int i = 0; i < sellCells.Length; i++)
            {
                var c = sellCells[i];
                bool active = i < cap;
                c.rt.gameObject.SetActive(active);
                if (!active) continue;
                var slot = InventoryManager.GetSlot(i);
                bool empty = slot == null || string.IsNullOrEmpty(slot.id) || slot.count <= 0;
                c.bg.sprite = PixelArt.Hud(i == sellSlot ? "slot_sel" : "slot");
                if (empty)
                {
                    c.icon.enabled = false;
                    c.count.text = "";
                    continue;
                }
                var sp = PixelArt.Item(slot.id);
                int price = ShopService.SellPrice(slot.id, shop.id);
                c.icon.enabled = sp != null;
                c.icon.sprite = sp;
                c.icon.color = price > 0 ? Color.white : new Color(1f, 1f, 1f, 0.35f);
                c.count.text = slot.count > 1 ? slot.count.ToString() : "";
            }
            RefreshSellCard();
        }

        void OnSellCellClick(int index, int button)
        {
            if (index < 0 || index >= InventoryManager.Capacity) return;
            if (!InventoryManager.IsEmpty(index))
            {
                sellSlot = index;
                SetStatus("", false);
            }
            RefreshSell();
        }

        void OnSellCellHover(int index)
        {
            sellHover = index;
            RefreshSellCard();
        }

        void RefreshSellCard()
        {
            int idx = sellSlot >= 0 ? sellSlot : sellHover;
            var slot = (idx >= 0 && idx < InventoryManager.Capacity) ? InventoryManager.GetSlot(idx) : null;
            bool empty = slot == null || string.IsNullOrEmpty(slot.id) || slot.count <= 0;
            if (empty)
            {
                sellIcon.enabled = false;
                sellName.text = "选择要出售的物品";
                sellCategory.text = "";
                sellDesc.text = "点击左侧背包格查看收购价。";
                sellPrice.text = "";
                sellHint.text = "";
                sellOneBtn.interactable = false;
                sellAllBtn.interactable = false;
                return;
            }
            var def = ItemDatabase.Find(slot.id);
            if (def == null) return;
            int price = ShopService.SellPrice(slot.id, shop.id);
            sellIcon.enabled = true;
            sellIcon.sprite = PixelArt.Item(slot.id);
            sellIcon.color = price > 0 ? Color.white : new Color(1f, 1f, 1f, 0.4f);
            sellName.text = ItemDatabase.FullName(slot.id) + "  ×" + slot.count;
            sellCategory.text = def.CategoryName;
            sellDesc.text = def.desc;
            if (price > 0)
            {
                sellPrice.text = "收购价：" + price + " 文 / 件\n全部卖出可得 " + (price * slot.count) + " 文";
                sellPrice.color = Palette.GoldLight;
                sellHint.text = "本店按基价 " + (price == def.price ? "1.0×" : ((float)price / Mathf.Max(1, def.price)).ToString("0.0") + "×") + " 收购";
            }
            else
            {
                sellPrice.text = def.CanSell ? "本店不收此物" : (def.IsTool || def.IsQuest ? "不可出售" : "无处收购");
                sellPrice.color = Palette.WithAlpha(Palette.ParchmentLight, 0.7f);
                sellHint.text = "";
            }
            bool canSell = price > 0 && idx == sellSlot;
            sellOneBtn.interactable = canSell;
            sellAllBtn.interactable = canSell;
        }

        void DoSell(int count)
        {
            if (sellSlot < 0) return;
            int n = count < 0 ? InventoryManager.CountOf(GetSlotId(sellSlot)) : count;
            bool ok = ShopService.Sell(shop.id, sellSlot, Mathf.Max(1, n), out string msg);
            if (ok)
            {
                if (InventoryManager.IsEmpty(sellSlot)) sellSlot = -1;
                if (map != null) map.RequestSave();
            }
            SetStatus(msg, !ok);
            if (tab == 1) RefreshSell(); else Refresh();
            coinText.text = PlayerStats.Coins + " 文";
        }

        static string GetSlotId(int idx)
        {
            var s = InventoryManager.GetSlot(idx);
            return s != null ? s.id : "";
        }

        // ------------------------------------------------------------ 服务页
        void BuildServiceRows()
        {
            for (int i = 0; i < serviceRows.Count; i++) Destroy(serviceRows[i]);
            serviceRows.Clear();
            var rows = new List<ServiceRow>();
            if (shop == null) return;

            // 背包扩容
            if (HasService(ShopFacility.Backpack))
            {
                ShopService.NextBackpackUpgrade(out int from, out int to, out int cost);
                if (cost > 0)
                    rows.Add(new ServiceRow { title = "背包扩容　" + from + " → " + to + " 格", desc = "在拾穗杂货购入，立即生效，旧物品位置不变。当前 " + InventoryManager.Capacity + " 格。", button = "扩容（" + cost + " 文）", action = () => DoService(ShopService.TryUpgradeBackpack) });
                else
                    rows.Add(new ServiceRow { title = "背包扩容", desc = "已是最大容量 40 格。", button = "已满", enabled = false });
            }

            // 工具升级
            if (HasService(ShopFacility.ToolUpgrade))
            {
                foreach (var kind in new[] { ToolKind.Axe, ToolKind.Pick })
                {
                    int tier = PlayerStats.ToolTier(kind);
                    string cur = PlayerStats.ToolName(kind);
                    if (tier >= 3)
                    {
                        rows.Add(new ServiceRow { title = "升级" + (kind == ToolKind.Axe ? "斧" : "镐") + "　" + cur + "（已满级）", desc = "每击伤害 " + PlayerStats.ToolDamage(kind) + "，已是最高等级。", button = "已满级", enabled = false });
                        continue;
                    }
                    string next = PlayerStats.TierNames[tier + 1] + (kind == ToolKind.Axe ? "斧" : "镐");
                    int cost = PlayerStats.UpgradeCost(tier);
                    PlayerStats.GetUpgradeMaterials(tier, out string matA, out int cntA, out string matB, out int cntB);
                    string matText = MatName(matA) + " ×" + cntA + (string.IsNullOrEmpty(matB) ? "" : " + " + MatName(matB) + " ×" + cntB);
                    bool can = ShopService.CanUpgradeTool(kind, out string reason, out _, out _, out _, out _, out _);
                    var k = kind;
                    rows.Add(new ServiceRow
                    {
                        title = "升级工具　" + cur + " → " + next,
                        desc = "每击伤害 " + PlayerStats.ToolDamage(kind) + " → " + PlayerStats.ToolDamageByTier[tier + 1] + "　·　" + cost + " 文 + " + matText + (can ? "" : "　（" + reason + "）"),
                        button = "升级（" + cost + " 文）",
                        enabled = can,
                        action = () => DoService((OutAction)((out string m) => ShopService.TryUpgradeTool(k, out m)))
                    });
                }
            }

            // 熔炼
            if (HasService(ShopFacility.Smelt))
            {
                for (int i = 0; i < ShopService.SmeltRecipes.Length; i++)
                {
                    int idx = i;
                    var r = ShopService.SmeltRecipes[i];
                    var parts = new List<string>();
                    for (int k = 0; k < r.inputs.Length; k++) parts.Add(MatName(r.inputs[k]) + " ×" + r.counts[k]);
                    bool can = ShopService.CanSmelt(i, out string reason);
                    rows.Add(new ServiceRow
                    {
                        title = "熔炼　" + string.Join(" + ", parts) + " → " + r.outName + " ×1",
                        desc = "手工费 " + r.fee + " 文" + (can ? "" : "　（" + reason + "）"),
                        button = "熔炼（" + r.fee + " 文）",
                        enabled = can,
                        action = () => DoService((OutAction)((out string m) => ShopService.TrySmelt(idx, out m)))
                    });
                }
            }

            // 切开玉璞
            if (HasService(ShopFacility.CrackGeode))
            {
                int held = InventoryManager.CountOf("MIN_GEODE");
                bool can = held > 0 && PlayerStats.Coins >= 30;
                rows.Add(new ServiceRow
                {
                    title = "切开玉璞　（持有 " + held + " 个）",
                    desc = "30 文 / 个。随机开出矿石、玉石、玉膏，小概率得古物与五色玉英。",
                    button = "切开（30 文）",
                    enabled = can,
                    action = () => DoService(ShopService.TryCrackGeode)
                });
            }

            float rowH = 66f, step = 70f;
            for (int i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                var rt = UIFactory.Rect(serviceList, "Service" + i, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                    new Vector2(0f, -i * step), new Vector2(0f, rowH));
                rt.offsetMin = new Vector2(0f, -(i + 1) * step + (step - rowH));
                rt.offsetMax = new Vector2(0f, -i * step);
                var bg = rt.gameObject.AddComponent<Image>();
                bg.sprite = UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10));
                bg.type = Image.Type.Sliced;
                bg.raycastTarget = false;

                UIFactory.Text(rt, "Title", r.title, 25, Palette.GoldLight, TextAnchor.MiddleLeft,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 11f), new Vector2(700f, 32f), font, false, FontStyle.Bold);
                UIFactory.Text(rt, "Desc", r.desc, 19, Palette.ParchmentLight, TextAnchor.MiddleLeft,
                    new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, -14f), new Vector2(-260f, 28f), font);

                var btn = UIFactory.Button(rt, "Action", r.button, new Vector2(200f, 48f), new Vector2(1f, 0.5f), new Vector2(-112f, 0f),
                    font, 23, Palette.Ink, r.action, false);
                btn.interactable = r.enabled;
                serviceRows.Add(rt.gameObject);
            }
        }

        void RefreshService()
        {
            BuildServiceRows();
        }

        bool HasService(ShopFacility s) => shop != null && shop.services != null && shop.services.Contains(s);

        string MatName(string id)
        {
            var d = ItemDatabase.Find(id);
            return d != null ? d.name : id;
        }

        void DoService(OutAction action)
        {
            bool ok = action(out string msg);
            if (ok && map != null) map.RequestSave();
            SetStatus(msg, !ok);
            Refresh();
        }

        delegate bool OutAction(out string msg);

        // ------------------------------------------------------------ 状态文字
        void SetStatus(string msg, bool error)
        {
            if (statusText == null) return;
            statusText.text = msg ?? "";
            statusText.color = error ? Palette.Vermilion : Palette.InkSoft;
        }
    }
}
