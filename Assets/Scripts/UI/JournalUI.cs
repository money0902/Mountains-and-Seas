using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>
    /// 星露谷式手札：顶部标签栏（个人 / 背包 / 地图 / 物品收藏 / 山海经 / 好感 / 制作 / 章节 / 日历 / 鱼谱，共 10 个标签）。
    /// 背包由 InventoryUI 承载，其余九页在这里；两处共用同一排标签。
    /// </summary>
    public class JournalUI : MonoBehaviour
    {
        public const int TabProfile = 0, TabMap = 1, TabBook = 2, TabBeasts = 3, TabVillagers = 4, TabCraft = 5, TabChapters = 6,
            TabCalendar = 7, TabFish = 8;
        public const int TabCount = 9;

        public static readonly string[] TabNames = { "个 人", "背 包", "地 图", "物品收藏", "山海经", "好 感", "制 作", "章 节", "日 历", "鱼 谱" };

        public class TabRefs
        {
            public RectTransform root;
            public Button[] buttons = new Button[10];
            public Text[] labels = new Text[10];
        }

        class AreaInfo
        {
            public string id, name, ground, desc;
            public float halfW, halfH;
            public string[] pois;   // 名称, x, y, 名称, x, y ...
        }

        static readonly AreaInfo[] Areas =
        {
            new AreaInfo { id = "village", name = "招摇村", ground = "village_ground", halfW = 48f, halfH = 28f,
                desc = "南山经开篇的第一座村子。广场、麦田、药田与东边的林缘采伐点都在这里；西北高台上是归墟古井。",
                pois = new[] { "归墟古井", "-33", "20", "麦田", "-38", "-2", "药田", "26", "8", "林缘", "30", "-20", "广场", "0", "0" } },
            new AreaInfo { id = "forest", name = "青丘林", ground = "forest_ground", halfW = 44f, halfH = 28f,
                desc = "青丘山下的密林。中央石圈遗迹、东北古树空地、西北清池、东南迷谷林、南溪石滩与西南狐祠。",
                pois = new[] { "石圈遗迹", "0", "0.9", "古树空地", "20", "14.6", "清池", "-24", "18.2", "迷谷林", "22", "-14", "南溪石滩", "0", "-20", "狐祠", "-26", "-12" } },
            new AreaInfo { id = "farm", name = "青禾农场", ground = "farm_ground", halfW = 48f, halfH = 30f,
                desc = "归庐与待垦农田。北坡林地、西南竹塘、南侧乡道通往临川市；归庐书桌可翻回招摇村。",
                pois = new[] { "归庐", "-34", "19", "待垦农田", "16", "1", "竹塘", "-41.8", "-17", "北坡林地", "0", "24", "公交站", "10", "-25" } },
            new AreaInfo { id = "city", name = "临川市", ground = "city_ground", halfW = 56f, halfH = 32f,
                desc = "东门老街与街心广场。六家店铺分列主街南北：杂货、回春堂、博古斋、铁匠铺、食肆、木工坊。",
                pois = new[] { "牌坊", "-52", "0", "东门老街", "0", "0", "街心广场", "20", "1", "食肆", "12", "-10", "博古斋", "30", "6", "铁匠铺", "-16", "-10" } },
            new AreaInfo { id = "lili", name = "丽麂水泽", ground = "lili_ground", halfW = 36f, halfH = 26f,
                desc = "《南山经》：丽麂之水出焉，西流注于海，其中多育沛。水泽处处育沛，赤鱬游于清波，旋龟栖于泽畔。",
                pois = new[] { "丽麂之水", "-6", "24", "育泽", "6", "19", "玄龟泽", "46", "12", "西泽", "-28", "-14" } },
            new AreaInfo { id = "tangting", name = "堂庭山道", ground = "tangting_ground", halfW = 36f, halfH = 26f,
                desc = "《南山经》：堂庭之山，多棪木，多白猿，多水玉，多黄金。山道蜿蜒，白猿栖于林，鹿蜀鸣于谷。",
                pois = new[] { "堂庭山", "2", "14", "猿栖谷", "10", "6", "棪木坡", "-18", "6", "玉矿点", "30", "6" } },
        };

        MapController map;
        Font font;
        RectTransform root;
        RectTransform panel;
        readonly GameObject[] pages = new GameObject[TabCount];
        TabRefs tabs;
        int currentTab = TabProfile;
        Text headerInfo;

        // ---------- 章节页（南山卷 9 章 + 心事件回看）
        class ChapterCard { public Image bg; public Text head; public Text name; public Text status; public Button introBtn, outroBtn; }
        readonly ChapterCard[] chapterCards = new ChapterCard[VillageQuestService.LastStage];
        class HeRow { public Button btn; public Text label; public int npc; }
        readonly HeRow[] heRows = new HeRow[VillagerService.Count];
        Text chapterHint;

        // ---------- 个人页
        readonly Image[] previewLayers = new Image[3];
        Text profName, profSub;
        readonly List<Text> profValues = new List<Text>();

        // ---------- 地图页
        Image mapImage;
        RectTransform mapImageRt;
        Text mapAreaName, mapAreaInfo, mapHintText;
        Button[] areaButtons;
        Text[] areaLabels;
        string viewingArea = "village";

        // ---------- 山海经页
        const int BookCols = 8, BookRows = 5, BookPageSize = BookCols * BookRows;
        class BookCell { public RectTransform rt; public Image bg; public Image icon; public Text mark; public Text label; }
        readonly BookCell[] bookCells = new BookCell[BookPageSize];
        readonly List<ItemDef> bookList = new List<ItemDef>();
        int bookFilter = 0, bookPage = 0, bookSelected = -1;
        Text bookCount, bookPageText, bookName, bookCat, bookDesc, bookMeta, bookSource;
        Image bookIcon;
        Button[] filterButtons;
        Text[] filterLabels;

        // ---------- 山海经页（异兽与经文特品）
        class BeastCell { public Image bg; public Image icon; public Text mark; public Text label; }
        readonly BeastCell[] beastCells = new BeastCell[BeastService.Total];
        int selectedBeast = 0;
        bool specialSelected;
        int selectedSpecial = 0;
        readonly Text[] specialLabels = new Text[BeastService.SpecialtyIds.Length];
        Image beastPortrait;
        Text beastName, beastMountain, beastQuote, beastLoc, beastStatus, beastDrops, beastProgress;

        // ---------- 好感页
        class VillagerCard { public Image bg; public Text name; }
        readonly VillagerCard[] villagerCards = new VillagerCard[15];
        readonly Image[] vHearts = new Image[10];
        int selectedVillager = 0;
        Image vAvatar;
        Text vName, vIdentity, vAff, vStatus, vPersona, vGift, vWhere, vBirth, vHeartEvent;

        // ---------- 制作页
        class RecipeRow { public Image bg; public Image icon; public Text name; public Text note; }
        const int CraftPageSize = 6;
        readonly RecipeRow[] recipeRows = new RecipeRow[CraftPageSize];
        readonly int[] recipeRowIndex = new int[CraftPageSize];
        int selectedRecipe = 0, craftPage = 0;
        Image craftIcon;
        Text craftName, craftNote, craftMats, craftStatus, craftHint, craftPageText;
        Button craftBtn, craftPrevBtn, craftNextBtn;

        // ---------- 章节页
        // （静态内容 + 回看按钮）

        // ---------- 日历页
        class CalCell { public Image bg; public Text day; public Text today; public Text birth; public Text fest; }
        readonly CalCell[] calCells = new CalCell[28];
        Text calTitle, calSub, calInfo;

        // ---------- 鱼谱页
        class FishCard { public Image bg; public Image icon; public Text mark; public Text name; public Text sub; }
        readonly FishCard[] fishCards = new FishCard[FishingService.All.Length];
        int selectedFish = 0;
        Text fishProgress, fishDetailName, fishDetailSub, fishDetailDesc, fishDetailMeta, fishDetailMark;
        Image fishDetailIcon;

        public bool IsOpen => root != null && root.gameObject.activeSelf;
        public int CurrentTab => currentTab;

        // ============================================================ 公共标签栏
        public static TabRefs BuildTabs(Transform panel, Font font, int activeSlot, Action<int> onClick)
        {
            var refs = new TabRefs();
            refs.root = UIFactory.Rect(panel, "Tabs", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0f),
                new Vector2(0f, 4f), new Vector2(1060f, 46f));
            for (int i = 0; i < TabNames.Length; i++)
            {
                int slot = i;
                bool active = i == activeSlot;
                var b = UIFactory.Button(refs.root, "Tab" + i, TabNames[i], new Vector2(102f, 46f), new Vector2(0f, 0.5f),
                    new Vector2(55f + i * 106f, 23f), font, 20, active ? Palette.White : Palette.Ink,
                    () => onClick?.Invoke(slot), active, active);
                refs.buttons[i] = b;
                refs.labels[i] = b.GetComponentInChildren<Text>(true);
            }
            return refs;
        }

        public static void SetTabsActive(TabRefs refs, int activeSlot)
        {
            if (refs == null) return;
            for (int i = 0; i < refs.buttons.Length; i++)
            {
                bool active = i == activeSlot;
                if (refs.buttons[i] != null)
                {
                    var img = refs.buttons[i].GetComponent<Image>();
                    if (img != null) img.sprite = UIFactory.Sliced(active ? "UI/btn_primary" : "UI/btn", new Vector4(10, 10, 10, 10));
                }
                if (refs.labels[i] != null)
                {
                    refs.labels[i].color = active ? Palette.White : Palette.Ink;
                    refs.labels[i].fontStyle = FontStyle.Bold;
                }
            }
        }

        static int TabToSlot(int tab) => tab == TabProfile ? 0 : tab + 1;

        void OnTabClicked(int slot)
        {
            if (slot == 1)
            {
                if (map != null) map.OpenInventoryFromJournal();
                return;
            }
            ShowPage(slot == 0 ? TabProfile : slot - 1);
        }

        // ============================================================ 构建
        public void Build(Transform parent)
        {
            font = AppFonts.UI;
            root = UIFactory.Rect(parent, "JournalPanel", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            UIFactory.FullImage(root, "Dim", null, new Color(0.05f, 0.04f, 0.03f, 0.62f), raycast: true);

            var panelImg = UIFactory.CenterImage(root, "Panel", UIFactory.Sliced("UI/panel", new Vector4(12, 12, 12, 12)), Color.white,
                Vector2.zero, new Vector2(1360f, 820f), raycast: true);
            panelImg.type = Image.Type.Sliced;
            panel = panelImg.rectTransform;

            UIFactory.Text(panel, "Title", "手 札", 42, Palette.Ink, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(52f, -22f), new Vector2(190f, 54f), font, false, FontStyle.Bold);
            headerInfo = UIFactory.Text(panel, "HeaderInfo", "", 23, Palette.InkSoft, TextAnchor.MiddleRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-124f, -36f), new Vector2(780f, 34f), font);
            UIFactory.Button(panel, "CloseButton", "×", new Vector2(52f, 52f), new Vector2(1f, 1f), new Vector2(-50f, -30f), font, 32, Palette.Ink, Close, false);
            UIFactory.CenterImage(panel, "TitleDivider", PixelArt.UI("divider"), Palette.WithAlpha(Palette.Gold, 0.7f), new Vector2(0f, 336f), new Vector2(1240f, 4f));
            tabs = BuildTabs(panel, font, 0, OnTabClicked);

            BuildProfilePage();
            BuildMapPage();
            BuildBookPage();
            BuildBeastsPage();
            BuildVillagersPage();
            BuildCraftPage();
            BuildChaptersPage();
            BuildCalendarPage();
            BuildFishPage();

            root.gameObject.SetActive(false);
        }

        public void Bind(MapController controller) => map = controller;

        // ------------------------------------------------------------ 开关
        public void Open(int tab)
        {
            if (root == null) return;
            root.gameObject.SetActive(true);
            ShowPage(tab);
            if (map != null) map.OnPanelChanged();
        }

        public void Close()
        {
            if (root == null) return;
            root.gameObject.SetActive(false);
            if (map != null)
            {
                map.SetLastJournalTab(currentTab);
                map.OnPanelChanged();
            }
        }

        void ShowPage(int tab)
        {
            currentTab = Mathf.Clamp(tab, 0, TabCount - 1);
            for (int i = 0; i < TabCount; i++) if (pages[i] != null) pages[i].SetActive(i == currentTab);
            SetTabsActive(tabs, TabToSlot(currentTab));
            if (map != null) map.SetLastJournalTab(currentTab);
            RefreshHeader();
            switch (currentTab)
            {
                case TabProfile: RefreshProfile(); break;
                case TabMap: RefreshMap(); break;
                case TabBook: RefreshBook(); break;
                case TabBeasts: RefreshBeasts(); break;
                case TabVillagers: RefreshVillagers(); break;
                case TabCraft: RefreshCraft(); break;
                case TabChapters: RefreshChapters(); break;
                case TabCalendar: RefreshCalendar(); break;
                case TabFish: RefreshFish(); break;
            }
        }

        void RefreshHeader()
        {
            if (headerInfo == null) return;
            string area = map != null ? (map.CurrentRoom != null ? map.CurrentRoom.title : map.mapTitle) : "";
            headerInfo.text = SeasonWeatherService.DateWeatherText + "　·　" + area + "　·　" + PlayerStats.Coins + " 文";
        }

        GameObject MakePage(int tab)
        {
            var p = UIFactory.Rect(panel, "Page_" + tab, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            p.offsetMin = Vector2.zero;
            p.offsetMax = Vector2.zero;
            pages[tab] = p.gameObject;
            return p.gameObject;
        }

        // ============================================================ 个人页
        Text AddStatRow(Transform parent, float y, string label)
        {
            UIFactory.Text(parent, "L_" + label, label, 22, Palette.WithAlpha(Palette.ParchmentLight, 0.7f), TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, y), new Vector2(220f, 34f), font);
            var v = UIFactory.Text(parent, "V_" + label, "", 22, Palette.ParchmentLight, TextAnchor.MiddleRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, y), new Vector2(500f, 34f), font, false, FontStyle.Bold);
            profValues.Add(v);
            return v;
        }

        void BuildProfilePage()
        {
            var page = MakePage(TabProfile);
            var left = UIFactory.CenterImage(page.transform, "CharCard", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white,
                new Vector2(-420f, -36f), new Vector2(430f, 610f));
            left.type = Image.Type.Sliced;
            left.raycastTarget = false;
            UIFactory.CenterText(left.transform, "CardTag", "录 师 名 帖", 24, Palette.WithAlpha(Palette.ParchmentLight, 0.7f), TextAnchor.MiddleCenter,
                new Vector2(0f, 262f), new Vector2(360f, 34f), font);
            var stage = UIFactory.CenterImage(left.transform, "Stage", UIFactory.Sliced("UI/slot", new Vector4(6, 6, 6, 6)), new Color(1f, 0.97f, 0.9f, 1f),
                new Vector2(0f, 76f), new Vector2(236f, 300f));
            stage.type = Image.Type.Sliced;
            stage.raycastTarget = false;
            for (int i = 0; i < 3; i++)
            {
                previewLayers[i] = UIFactory.CenterImage(left.transform, "Preview" + i, null, Color.white, new Vector2(0f, 80f), new Vector2(160f, 240f));
                previewLayers[i].preserveAspect = true;
                previewLayers[i].raycastTarget = false;
            }
            profName = UIFactory.CenterText(left.transform, "Name", "", 38, Palette.GoldLight, TextAnchor.MiddleCenter, new Vector2(0f, -122f), new Vector2(380f, 50f), font, false, FontStyle.Bold);
            profSub = UIFactory.CenterText(left.transform, "Sub", "", 22, Palette.ParchmentLight, TextAnchor.MiddleCenter, new Vector2(0f, -166f), new Vector2(380f, 32f), font);
            UIFactory.CenterText(left.transform, "Motto", "\"山与海皆由墨写成，\n凡被写下的名字，都会在此间活着。\"", 20, Palette.WithAlpha(Palette.ParchmentLight, 0.78f),
                TextAnchor.MiddleCenter, new Vector2(0f, -248f), new Vector2(390f, 76f), font, false, FontStyle.Italic, 1.3f);

            var right = UIFactory.CenterImage(page.transform, "StatsCard", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white,
                new Vector2(232f, -36f), new Vector2(770f, 610f));
            right.type = Image.Type.Sliced;
            right.raycastTarget = false;
            string[] labels = { "名号", "身份", "所在", "时日", "天时", "铜钱", "气血", "体力", "行囊", "工具", "山海经图鉴", "图鉴·异兽", "鱼谱", "菜谱", "乡邻" };
            for (int i = 0; i < labels.Length; i++) AddStatRow(right.transform, -6f - i * 38f, labels[i]);
        }

        void RefreshProfile()
        {
            var s = GameStateManager.EnsureInstance();
            s.EnsureDefaults();
            int dir = 0;
            var body = PixelArt.Body(s.gender, s.skin, dir, 0);
            var outfit = PixelArt.Outfit(s.gender, s.outfitColor, dir, 0);
            var hair = PixelArt.Hair(s.hairStyle, s.hairColor, dir);
            SetPreview(previewLayers[0], body, 300f);
            SetPreview(previewLayers[1], outfit, 300f);
            SetPreview(previewLayers[2], hair, 300f);
            profName.text = string.IsNullOrWhiteSpace(s.nickname) ? "拾遗" : s.nickname;
            profSub.text = "山海经录 · 录师　（" + (s.gender == 0 ? "男" : "女") + "）";

            int cap = InventoryManager.Capacity, used = 0;
            for (int i = 0; i < cap; i++) if (!InventoryManager.IsEmpty(i)) used++;
            int discovered = 0, total = 0;
            var items = ItemDatabase.Get().items;
            foreach (var it in items)
            {
                if (it == null) continue;
                total++;
                if (InventoryManager.HasFlag("col_" + it.id)) discovered++;
            }
            int met = 0, aff = 0, talked = 0;
            for (int i = 0; i < VillagerService.Count; i++)
            {
                int a = VillagerService.Affinity(i);
                if (a > 0 || VillagerService.TalkedToday(i)) met++;
                aff += a;
                if (VillagerService.TalkedToday(i)) talked++;
            }
            string area = map != null ? (map.CurrentRoom != null ? map.CurrentRoom.title : map.mapTitle) : "—";
            string[] vals =
            {
                profName.text,
                "录师 · 拾遗人",
                area,
                SeasonWeatherService.DateText,
                SeasonWeatherService.WeatherNameNow + "　·　本季第 " + SeasonWeatherService.WeekOfSeason + " 周",
                PlayerStats.Coins + " 文",
                PlayerStats.Hp + " / " + PlayerStats.MaxHp,
                PlayerStats.Energy + " / " + PlayerStats.MaxEnergy,
                used + " / " + cap + " 格",
                PlayerStats.ToolName(ToolKind.Axe) + " · " + PlayerStats.ToolName(ToolKind.Pick) + " · 锄头",
                "已录 " + discovered + " / " + total + " 件　·　第 " + s.day + " 天",
                BeastService.CaughtCount + " / " + BeastService.Total + " 只",
                FishingService.CaughtKinds() + " / " + FishingService.All.Length + " 种" + (FishingService.RodUpgraded ? " · 竿已升级" : ""),
                KitchenService.UnlockedCount() + " / " + KitchenService.Recipes.Length + " 道",
                "已识 " + met + " / " + VillagerService.Count + " 人　·　今日已聊 " + talked + " 人",
            };
            for (int i = 0; i < profValues.Count && i < vals.Length; i++) profValues[i].text = vals[i];
        }

        static void SetPreview(Image img, Sprite sp, float maxH)
        {
            if (img == null) return;
            img.sprite = sp;
            img.enabled = sp != null;
            if (sp == null) return;
            float h = Mathf.Max(24f, sp.rect.height);
            float w = Mathf.Max(16f, sp.rect.width);
            float k = maxH / h;
            img.rectTransform.sizeDelta = new Vector2(w * k, h * k);
        }

        // ============================================================ 地图页
        void BuildMapPage()
        {
            var page = MakePage(TabMap);
            var frame = UIFactory.CenterImage(page.transform, "MapFrame", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white,
                new Vector2(-130f, -34f), new Vector2(960f, 650f));
            frame.type = Image.Type.Sliced;
            frame.raycastTarget = false;
            mapImage = UIFactory.CenterImage(frame.transform, "MapImage", null, new Color(0.93f, 0.93f, 0.88f, 1f), new Vector2(0f, 0f), new Vector2(900f, 560f));
            mapImage.preserveAspect = true;
            mapImage.raycastTarget = false;
            mapImageRt = mapImage.rectTransform;

            mapAreaName = UIFactory.CenterText(page.transform, "AreaName", "", 38, Palette.Ink, TextAnchor.MiddleCenter, new Vector2(530f, 260f), new Vector2(240f, 46f), font, false, FontStyle.Bold);
            mapAreaInfo = UIFactory.CenterText(page.transform, "AreaInfo", "", 20, Palette.InkSoft, TextAnchor.UpperLeft, new Vector2(530f, -160f), new Vector2(244f, 160f), font, false, FontStyle.Normal, 1.3f);
            mapHintText = UIFactory.CenterText(page.transform, "MapHint", "", 17, Palette.InkSoft, TextAnchor.UpperLeft,
                new Vector2(530f, -310f), new Vector2(244f, 90f), font, false, FontStyle.Normal, 1.25f);

            areaButtons = new Button[Areas.Length];
            areaLabels = new Text[Areas.Length];
            for (int i = 0; i < Areas.Length; i++)
            {
                int idx = i;
                var b = UIFactory.Button(page.transform, "Area" + i, Areas[i].name, new Vector2(244f, 48f), new Vector2(0.5f, 0.5f),
                    new Vector2(530f, 206f - i * 50f), font, 23, Palette.Ink, () => OnAreaClicked(idx), false);
                areaButtons[i] = b;
                areaLabels[i] = b.GetComponentInChildren<Text>(true);
            }
        }

        void OnAreaClicked(int idx)
        {
            string id = Areas[idx].id;
            bool unlocked = id == (map != null ? map.mapId : "") || InventoryManager.HasFlag("visited_" + id);
            if (!unlocked) return;
            viewingArea = id;
            RefreshMap();
        }

        static AreaInfo FindArea(string id)
        {
            for (int i = 0; i < Areas.Length; i++) if (Areas[i].id == id) return Areas[i];
            return Areas[0];
        }

        void RefreshMap()
        {
            if (mapImage == null) return;
            if (string.IsNullOrEmpty(viewingArea)) viewingArea = map != null ? map.mapId : "village";
            var area = FindArea(viewingArea);
            bool unlocked = area.id == (map != null ? map.mapId : "") || InventoryManager.HasFlag("visited_" + area.id);
            var ground = PixelArt.Ground(area.ground);
            mapImage.sprite = ground;
            float w = 900f, h = 560f;
            if (ground != null)
            {
                float aspect = (float)ground.rect.width / Mathf.Max(1f, ground.rect.height);
                h = w / aspect;
                if (h > 570f) { h = 570f; w = h * aspect; }
            }
            mapImageRt.sizeDelta = new Vector2(w, h);
            mapImage.color = unlocked ? Color.white : new Color(0.35f, 0.33f, 0.30f, 1f);

            // 清除旧标记（除 MapImage 自身的子物体按名字清理）
            for (int i = mapImageRt.childCount - 1; i >= 0; i--) Destroy(mapImageRt.GetChild(i).gameObject);
            if (!unlocked)
            {
                UIFactory.CenterText(mapImageRt, "Locked", "未 至\n尚未到过这里", 40, Palette.ParchmentLight, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(500f, 140f), font, true, FontStyle.Bold);
            }
            else
            {
                for (int i = 0; i + 2 < area.pois.Length; i += 3)
                {
                    string pname = area.pois[i];
                    float px = float.Parse(area.pois[i + 1]), py = float.Parse(area.pois[i + 2]);
                    Vector2 pos = new Vector2(px / area.halfW * (w * 0.5f), py / area.halfH * (h * 0.5f));
                    var dot = UIFactory.CenterImage(mapImageRt, "Poi" + i, PixelArt.Hud("marker_poi"), Color.white, pos, new Vector2(20f, 20f));
                    dot.raycastTarget = false;
                    UIFactory.CenterText(mapImageRt, "PoiLabel" + i, pname, 18, Palette.ParchmentLight, TextAnchor.MiddleCenter,
                        pos + new Vector2(0f, 22f), new Vector2(200f, 26f), font, shadow: true, style: FontStyle.Bold);
                }
                var anchor = AnchorService.Find(area.id);
                if (anchor != null)
                {
                    Vector2 apos = new Vector2(anchor.pos.x / area.halfW * (w * 0.5f), anchor.pos.y / area.halfH * (h * 0.5f));
                    var adot = UIFactory.CenterImage(mapImageRt, "AnchorMark", PixelArt.Hud("marker_poi"), new Color(1f, 0.72f, 0.28f, 1f), apos, new Vector2(24f, 24f));
                    adot.raycastTarget = false;
                    UIFactory.CenterText(mapImageRt, "AnchorLabel", anchor.name, 18, new Color(1f, 0.86f, 0.5f, 1f), TextAnchor.MiddleCenter,
                        apos + new Vector2(0f, -24f), new Vector2(220f, 26f), font, shadow: true, style: FontStyle.Bold);
                }
                if (map != null && map.player != null && area.id == map.mapId && map.CurrentRoom == null)
                {
                    Vector2 wp = map.player.transform.position;
                    float u = Mathf.InverseLerp(map.cameraBoundsMin.x, map.cameraBoundsMax.x, wp.x);
                    float v = Mathf.InverseLerp(map.cameraBoundsMin.y, map.cameraBoundsMax.y, wp.y);
                    Vector2 pos = new Vector2((u - 0.5f) * w, (v - 0.5f) * h);
                    var mark = UIFactory.CenterImage(mapImageRt, "PlayerMark", PixelArt.Hud("marker_player"), Color.white, pos, new Vector2(32f, 32f));
                    mark.raycastTarget = false;
                }
            }

            mapAreaName.text = area.name;
            bool here = map != null && area.id == map.mapId;
            mapAreaInfo.text = (here ? "【当前所在】\n" : (unlocked ? "【已到过】\n" : "【未至】\n")) + area.desc;
            string hint = "点上方按钮切换已到过的区域\n红色圆点为当前所在\n金色圆点为地标 · 暖黄圆点为驿站锚点";
            if (unlocked && area.id == "tangting")
            {
                var elevs = MineManager.UnlockedElevators();
                string elevText = elevs.Count == 0 ? "未解锁（第 5 层）" : string.Join("/", System.Array.ConvertAll(elevs.ToArray(), x => "第" + x + "层"));
                hint = "矿洞电梯：" + elevText + "\n矿洞宝箱：每 5 层 1 只（每日重置）\n红=当前 · 金=地标 · 暖黄=锚点";
            }
            mapHintText.text = hint;

            for (int i = 0; i < Areas.Length; i++)
            {
                bool au = Areas[i].id == (map != null ? map.mapId : "") || InventoryManager.HasFlag("visited_" + Areas[i].id);
                bool sel = Areas[i].id == area.id;
                areaButtons[i].interactable = au;
                areaLabels[i].text = au ? Areas[i].name : "？？？";
                var img = areaButtons[i].GetComponent<Image>();
                if (img != null) img.sprite = UIFactory.Sliced(sel ? "UI/btn_primary" : "UI/btn", new Vector4(10, 10, 10, 10));
                areaLabels[i].color = sel ? Palette.White : (au ? Palette.Ink : Palette.WithAlpha(Palette.InkLight, 0.6f));
            }
        }

        // ============================================================ 山海经页
        void BuildBookPage()
        {
            var page = MakePage(TabBook);
            string[] fnames = { "全 部", "材料矿物", "食材作物", "古物奇珍", "工具其他" };
            filterButtons = new Button[fnames.Length];
            filterLabels = new Text[fnames.Length];
            float[] fwidths = { 104f, 132f, 132f, 132f, 132f };
            float fx = -620f;
            for (int i = 0; i < fnames.Length; i++)
            {
                int idx = i;
                float fw = fwidths[i];
                var b = UIFactory.Button(page.transform, "Filter" + i, fnames[i], new Vector2(fw, 42f), new Vector2(0.5f, 0.5f),
                    new Vector2(fx + fw * 0.5f, 294f), font, 21, Palette.Ink, () => { bookFilter = idx; bookPage = 0; bookSelected = -1; RefreshBook(); }, false);
                fx += fw + 8f;
                filterButtons[i] = b;
                filterLabels[i] = b.GetComponentInChildren<Text>(true);
            }
            bookCount = UIFactory.CenterText(page.transform, "BookCount", "", 22, Palette.InkSoft, TextAnchor.MiddleCenter, new Vector2(-300f, -336f), new Vector2(600f, 32f), font);

            for (int i = 0; i < BookPageSize; i++)
            {
                int col = i % BookCols, row = i / BookCols;
                var c = new BookCell();
                c.rt = UIFactory.Rect(page.transform, "BookCell" + i, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(54f + col * 82f, -158f - row * 82f), new Vector2(68f, 68f));
                c.bg = c.rt.gameObject.AddComponent<Image>();
                c.bg.sprite = PixelArt.Hud("slot");
                c.bg.type = Image.Type.Sliced;
                c.bg.raycastTarget = true;
                int idx = i;
                var h = c.rt.gameObject.AddComponent<SlotClickHandler>();
                h.index = i;
                h.onClick = (k, btn) => { int gi = bookPage * BookPageSize + idx; if (gi < bookList.Count) { bookSelected = gi; RefreshBook(); } };
                c.icon = UIFactory.Image(c.rt, "Icon", null, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 11f), new Vector2(38f, 38f));
                c.icon.preserveAspect = true;
                c.icon.raycastTarget = false;
                c.mark = UIFactory.CenterText(c.rt, "Mark", "?", 26, Palette.WithAlpha(Palette.InkLight, 0.65f), TextAnchor.MiddleCenter, new Vector2(0f, 11f), new Vector2(40f, 40f), font, false, FontStyle.Bold);
                c.label = UIFactory.CenterText(c.rt, "Label", "", 13, Palette.Ink, TextAnchor.MiddleCenter, new Vector2(0f, -19f), new Vector2(80f, 22f), font);
                c.label.horizontalOverflow = HorizontalWrapMode.Overflow;
                bookCells[i] = c;
            }
            UIFactory.Button(page.transform, "PrevPage", "‹ 上一页", new Vector2(130f, 44f), new Vector2(0.5f, 0.5f), new Vector2(-500f, -270f), font, 22, Palette.Ink, () => { if (bookPage > 0) { bookPage--; bookSelected = -1; RefreshBook(); } }, false);
            UIFactory.Button(page.transform, "NextPage", "下一页 ›", new Vector2(130f, 44f), new Vector2(0.5f, 0.5f), new Vector2(-140f, -270f), font, 22, Palette.Ink, () => { if ((bookPage + 1) * BookPageSize < bookList.Count) { bookPage++; bookSelected = -1; RefreshBook(); } }, false);
            bookPageText = UIFactory.CenterText(page.transform, "PageText", "", 22, Palette.Ink, TextAnchor.MiddleCenter, new Vector2(-320f, -270f), new Vector2(180f, 34f), font);

            var detail = UIFactory.CenterImage(page.transform, "BookDetail", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white,
                new Vector2(360f, -22f), new Vector2(540f, 606f));
            detail.type = Image.Type.Sliced;
            detail.raycastTarget = false;
            var ibg = UIFactory.CenterImage(detail.transform, "IconBg", UIFactory.Sliced("UI/slot", new Vector4(6, 6, 6, 6)), Color.white, new Vector2(0f, 212f), new Vector2(108f, 108f));
            ibg.type = Image.Type.Sliced;
            ibg.raycastTarget = false;
            bookIcon = UIFactory.CenterImage(ibg.transform, "Icon", null, Color.white, Vector2.zero, new Vector2(82f, 82f));
            bookIcon.preserveAspect = true;
            bookIcon.raycastTarget = false;
            bookName = UIFactory.CenterText(detail.transform, "Name", "", 34, Palette.GoldLight, TextAnchor.MiddleCenter, new Vector2(0f, 128f), new Vector2(480f, 46f), font, false, FontStyle.Bold);
            bookCat = UIFactory.CenterText(detail.transform, "Cat", "", 22, Palette.WithAlpha(Palette.ParchmentLight, 0.75f), TextAnchor.MiddleCenter, new Vector2(0f, 88f), new Vector2(480f, 26f), font);
            bookSource = UIFactory.CenterText(detail.transform, "Source", "", 18, new Color(0.92f, 0.78f, 0.46f, 1f), TextAnchor.MiddleCenter, new Vector2(0f, 28f), new Vector2(480f, 76f), font, false, FontStyle.Italic, 1.15f);
            bookDesc = UIFactory.CenterText(detail.transform, "Desc", "", 21, Palette.ParchmentLight, TextAnchor.UpperLeft, new Vector2(0f, -6f), new Vector2(460f, 150f), font, false, FontStyle.Normal, 1.3f);
            bookMeta = UIFactory.CenterText(detail.transform, "Meta", "", 20, Palette.GoldLight, TextAnchor.LowerLeft, new Vector2(0f, -226f), new Vector2(460f, 136f), font, false, FontStyle.Normal, 1.3f);
        }

        void SetBookSource(ItemDef def)
        {
            bool has = def != null && def.HasShanhaiSource;
            bookSource.gameObject.SetActive(has);
            bookSource.text = has ? def.shanhaiSource + "\n「" + def.shanhaiQuote + "」" : "";
            bookDesc.rectTransform.anchoredPosition = new Vector2(0f, has ? -84f : -6f);
            bookDesc.rectTransform.sizeDelta = new Vector2(460f, has ? 136f : 150f);
        }

        bool BookFilterMatch(ItemDef d)
        {
            switch (bookFilter)
            {
                case 1: return d.category == ItemCategory.Material || d.category == ItemCategory.Mineral;
                case 2: return d.category == ItemCategory.Forage || d.category == ItemCategory.Seed || d.category == ItemCategory.Crop || d.category == ItemCategory.Fish || d.category == ItemCategory.Consumable || d.category == ItemCategory.Dish;
                case 3: return d.category == ItemCategory.Curio;
                case 4: return d.category == ItemCategory.Tool || d.category == ItemCategory.Weapon || d.category == ItemCategory.Quest;
            }
            return true;
        }

        void RefreshBook()
        {
            if (bookCells[0] == null) return;
            var items = ItemDatabase.Get().items;
            int total = 0, discovered = 0;
            bookList.Clear();
            foreach (var it in items)
            {
                if (it == null) continue;
                total++;
                if (InventoryManager.HasFlag("col_" + it.id)) discovered++;
                if (BookFilterMatch(it)) bookList.Add(it);
            }
            int pageCount = Mathf.Max(1, Mathf.CeilToInt(bookList.Count / (float)BookPageSize));
            bookPage = Mathf.Clamp(bookPage, 0, pageCount - 1);
            for (int f = 0; f < filterButtons.Length; f++)
            {
                bool sel = f == bookFilter;
                var img = filterButtons[f].GetComponent<Image>();
                if (img != null) img.sprite = UIFactory.Sliced(sel ? "UI/btn_primary" : "UI/btn", new Vector4(10, 10, 10, 10));
                filterLabels[f].color = sel ? Palette.White : Palette.Ink;
            }
            for (int i = 0; i < BookPageSize; i++)
            {
                int gi = bookPage * BookPageSize + i;
                var c = bookCells[i];
                bool has = gi < bookList.Count;
                c.rt.gameObject.SetActive(has);
                if (!has) continue;
                var d = bookList[gi];
                bool known = InventoryManager.HasFlag("col_" + d.id);
                c.bg.sprite = PixelArt.Hud(gi == bookSelected ? "slot_sel" : "slot");
                if (known)
                {
                    c.icon.enabled = true;
                    c.icon.sprite = PixelArt.Item(d.id);
                    c.mark.text = "";
                    c.label.text = ItemDatabase.DisplayName(d);
                    c.label.color = Palette.Ink;
                }
                else
                {
                    c.icon.enabled = false;
                    c.mark.text = "?";
                    c.label.text = "？？？";
                    c.label.color = Palette.WithAlpha(Palette.InkLight, 0.7f);
                }
            }
            bookCount.text = "已录 " + discovered + " / " + total + " 件";
            bookPageText.text = (bookPage + 1) + " / " + pageCount;

            if (bookSelected < 0 || bookSelected >= bookList.Count)
            {
                bookIcon.enabled = false;
                bookName.text = "物品收藏";
                bookCat.text = "已收录 " + discovered + " 件";
                bookDesc.text = "凡入过行囊的东西，都会被古册记下一笔。\n\n点击左侧条目查看详情；未发现的条目会显示为「？？？」。\n\n继续采集、种植、交易与收藏，把散落的名字一一录回。";
                bookMeta.text = "";
                SetBookSource(null);
                return;
            }
            var def = bookList[bookSelected];
            bool k2 = InventoryManager.HasFlag("col_" + def.id);
            if (!k2)
            {
                bookIcon.enabled = false;
                bookName.text = "？？？";
                bookCat.text = "尚未收录";
                bookDesc.text = "还没有得到过这件东西。\n获得一次后，它就会被《山海经录》记下。";
                bookMeta.text = "";
                SetBookSource(null);
                return;
            }
            bookIcon.enabled = true;
            bookIcon.sprite = PixelArt.Item(def.id);
            bookName.text = ItemDatabase.DisplayName(def);
            bookCat.text = def.CategoryName + (def.phase == ItemPhase.Farming ? "　·　田亩" : "");
            bookDesc.text = def.desc;
            SetBookSource(def);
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
            if (def.category == ItemCategory.Seed) lines.Add("用法：在农场翻松的田块上播种");
            if (def.IsTool) lines.Add("工具：不可出售");
            if (BeastService.IsSpecialty(def.id)) lines.Add("特品：只能出售 / 送礼 / 食用，不用于战斗");
            bookMeta.text = string.Join("\n", lines);
        }

        // ============================================================ 山海经页（异兽与经文特品）
        void BuildBeastsPage()
        {
            var page = MakePage(TabBeasts);
            beastProgress = UIFactory.CenterText(page.transform, "Progress", "", 23, Palette.InkSoft, TextAnchor.MiddleLeft,
                new Vector2(-325f, 300f), new Vector2(760f, 34f), font, false, FontStyle.Bold);

            // 异兽格 3×3
            int n = BeastService.Total;
            for (int i = 0; i < n; i++)
            {
                int col = i % 3, row = i / 3;
                int idx = i;
                var card = UIFactory.CenterImage(page.transform, "BeastCard" + i, UIFactory.Sliced("UI/slot", new Vector4(6, 6, 6, 6)), Color.white,
                    new Vector2(-550f + col * 180f, 206f - row * 162f), new Vector2(152f, 152f), raycast: true);
                card.type = Image.Type.Sliced;
                var btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = card;
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => { specialSelected = false; selectedBeast = idx; RefreshBeasts(); });
                var icon = UIFactory.CenterImage(card.transform, "Portrait", null, Color.white, new Vector2(0f, 10f), new Vector2(104f, 104f));
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                var mark = UIFactory.CenterText(card.transform, "Mark", "?", 40, Palette.WithAlpha(Palette.InkLight, 0.6f), TextAnchor.MiddleCenter,
                    new Vector2(0f, 10f), new Vector2(104f, 104f), font, false, FontStyle.Bold);
                var label = UIFactory.CenterText(card.transform, "Label", "", 19, Palette.Ink, TextAnchor.MiddleCenter,
                    new Vector2(0f, -56f), new Vector2(146f, 26f), font, false, FontStyle.Bold);
                beastCells[i] = new BeastCell { bg = card, icon = icon, mark = mark, label = label };
            }

            // 经文特品栏（左侧底部，只读说明：只能出售 / 送礼 / 食用）
            var specialBg = UIFactory.CenterImage(page.transform, "SpecialCard", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white,
                new Vector2(-330f, -290f), new Vector2(690f, 184f));
            specialBg.type = Image.Type.Sliced;
            specialBg.raycastTarget = false;
            UIFactory.CenterText(specialBg.transform, "SpTitle", "经 文 特 品　·　只可出售 / 送礼 / 食用", 19, Palette.GoldLight, TextAnchor.MiddleCenter,
                new Vector2(0f, 70f), new Vector2(640f, 26f), font, false, FontStyle.Bold);
            for (int i = 0; i < BeastService.SpecialtyIds.Length; i++)
            {
                int idx = i;
                var rowRt = UIFactory.CenterRect(specialBg.transform, "SpRow" + i, new Vector2(0f, 40f - i * 25f), new Vector2(660f, 24f));
                var rowImg = rowRt.gameObject.AddComponent<Image>();
                rowImg.color = new Color(0f, 0f, 0f, 0f);
                rowImg.raycastTarget = true;
                var rowBtn = rowRt.gameObject.AddComponent<Button>();
                rowBtn.targetGraphic = rowImg;
                rowBtn.transition = Selectable.Transition.None;
                rowBtn.onClick.AddListener(() => { specialSelected = true; selectedSpecial = idx; RefreshBeasts(); });
                specialLabels[i] = UIFactory.StretchText(rowRt, "Text", "", 16, Palette.ParchmentLight, TextAnchor.MiddleLeft, font, new Vector4(10f, 0f, 8f, 0f));
            }

            // 右侧详情（异兽 / 经文特品共用）
            var detail = UIFactory.CenterImage(page.transform, "BeastDetail", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white,
                new Vector2(360f, -22f), new Vector2(540f, 606f));
            detail.type = Image.Type.Sliced;
            detail.raycastTarget = false;
            var pbg = UIFactory.CenterImage(detail.transform, "PortraitBg", UIFactory.Sliced("UI/slot", new Vector4(6, 6, 6, 6)), Color.white, new Vector2(0f, 206f), new Vector2(180f, 180f));
            pbg.type = Image.Type.Sliced;
            pbg.raycastTarget = false;
            beastPortrait = UIFactory.CenterImage(pbg.transform, "Portrait", null, Color.white, Vector2.zero, new Vector2(160f, 160f));
            beastPortrait.preserveAspect = true;
            beastPortrait.raycastTarget = false;
            beastName = UIFactory.CenterText(detail.transform, "Name", "", 36, Palette.GoldLight, TextAnchor.MiddleCenter, new Vector2(0f, 92f), new Vector2(480f, 46f), font, false, FontStyle.Bold);
            beastMountain = UIFactory.CenterText(detail.transform, "Mountain", "", 21, Palette.WithAlpha(Palette.ParchmentLight, 0.8f), TextAnchor.MiddleCenter, new Vector2(0f, 54f), new Vector2(484f, 28f), font);
            beastQuote = UIFactory.CenterText(detail.transform, "Quote", "", 20, new Color(0.9f, 0.76f, 0.44f, 1f), TextAnchor.UpperLeft, new Vector2(0f, -20f), new Vector2(468f, 92f), font, false, FontStyle.Italic, 1.3f);
            beastLoc = UIFactory.CenterText(detail.transform, "Loc", "", 19, Palette.ParchmentLight, TextAnchor.UpperLeft, new Vector2(0f, -104f), new Vector2(468f, 50f), font, false, FontStyle.Normal, 1.25f);
            beastDrops = UIFactory.CenterText(detail.transform, "Drops", "", 19, Palette.ParchmentLight, TextAnchor.UpperLeft, new Vector2(0f, -172f), new Vector2(468f, 86f), font, false, FontStyle.Normal, 1.25f);
            beastStatus = UIFactory.CenterText(detail.transform, "Status", "", 22, Palette.GoldLight, TextAnchor.MiddleCenter, new Vector2(0f, -236f), new Vector2(480f, 30f), font);
        }

        static string SpecialtyLoc(string id)
        {
            switch (id)
            {
                case "FRG_ZHUYU": return "招摇村药田旁、青丘林古树空地采集点（祝余）";
                case "FRG_MIGU": return "青丘林 · 迷谷林采集（迷谷树概率掉落）";
                case "MAT_YPEI": return "丽麂水泽、青丘林清池东岸、青禾农场竹塘东岸采集点";
                case "MAT_CASSIA": return "招摇村药田东侧桂树采集（桂枝）";
                case "MAT_GUANYU": return "战胜灌灌（青丘林古树空地）掉落";
            }
            return "";
        }

        void RefreshBeasts()
        {
            if (beastCells[0] == null) return;
            var all = BeastService.All;
            selectedBeast = Mathf.Clamp(selectedBeast, 0, all.Length - 1);
            for (int i = 0; i < all.Length; i++)
            {
                var def = all[i];
                bool caught = def.Caught;
                bool sel = !specialSelected && i == selectedBeast;
                var c = beastCells[i];
                c.bg.sprite = UIFactory.Sliced(sel ? "UI/slot_sel" : "UI/slot", new Vector4(6, 6, 6, 6));
                if (caught)
                {
                    c.icon.enabled = true;
                    c.icon.sprite = Resources.Load<Sprite>("Art/Beasts/" + def.key);
                    c.mark.text = "";
                    c.label.text = def.name;
                    c.label.color = Palette.Ink;
                }
                else
                {
                    c.icon.enabled = false;
                    c.mark.text = "?";
                    c.label.text = "？？？";
                    c.label.color = Palette.WithAlpha(Palette.InkLight, 0.7f);
                }
            }
            beastProgress.text = "山海经 · 已录 " + BeastService.CaughtCount + " / 共 " + BeastService.Total + " 兽　·　可助战 " + BeastService.CaughtCount + " 只（每只每场一次，耗灵力）";

            for (int i = 0; i < specialLabels.Length; i++)
            {
                string id = BeastService.SpecialtyIds[i];
                var idef = ItemDatabase.Find(id);
                string nm = idef != null ? ItemDatabase.DisplayName(idef) : id;
                bool have = InventoryManager.HasFlag("col_" + id) || InventoryManager.CountOf(id) > 0;
                bool sel = specialSelected && selectedSpecial == i;
                var lbl = specialLabels[i];
                lbl.text = (sel ? "▸ " : "　") + nm + "　「" + (have ? BeastService.QuoteOfItem(id) : "？？？") + "」　"
                    + (have ? BeastService.SpecialtyEffectShort(id) : "<color=#9A968C>未获取</color>");
                lbl.color = sel ? Palette.GoldLight : (have ? Palette.ParchmentLight : Palette.WithAlpha(Palette.ParchmentLight, 0.55f));
                lbl.fontStyle = sel ? FontStyle.Bold : FontStyle.Normal;
            }

            if (specialSelected) { RefreshSpecialDetail(); return; }

            var def2 = all[selectedBeast];
            var portrait = Resources.Load<Sprite>("Art/Beasts/" + def2.key);
            beastPortrait.enabled = def2.Caught && portrait != null;
            beastPortrait.sprite = portrait;
            bool apocryphal = def2.key == "shanjing" || def2.key == "mojing";
            beastName.text = def2.Caught ? def2.name : "？？？";
            beastMountain.text = (apocryphal ? "《山海经录》 · " : "《南山经》 · ") + def2.mountain
                + (def2.boss ? "　·　BOSS" : (def2.elite ? "　·　精英" : ""));
            beastQuote.text = def2.Caught ? "「" + def2.quote + "」" : "尚未在此间遇见它。";
            beastLoc.text = "出没：" + def2.locText;
            var card = BeastService.CardOfBeast(def2.key);
            string cardLine = "";
            if (card != null)
            {
                if (!def2.Caught) cardLine = "\n异兽助战「" + card.name + "」：首次战胜并录名后解锁（耗 " + card.cost + " 灵力，每场限一次）";
                else cardLine = "\n异兽助战「" + card.name + "」：已解锁（耗 " + card.cost + " 灵力，每场限一次）";
            }
            beastDrops.text = "掉落与录名：" + def2.dropsText + cardLine;
            beastStatus.text = def2.Caught ? (def2.repeatable ? "已录名 · 可再战切磋" : "已录名 · 战斗中点异兽栏可助战") : "未录名 · 靠近按 F 对战，首次战胜即录名";
            beastStatus.color = def2.Caught ? Palette.GoldLight : new Color(0.92f, 0.6f, 0.5f, 1f);
        }

        void RefreshSpecialDetail()
        {
            string id = BeastService.SpecialtyIds[Mathf.Clamp(selectedSpecial, 0, BeastService.SpecialtyIds.Length - 1)];
            var idef = ItemDatabase.Find(id);
            bool have = InventoryManager.HasFlag("col_" + id) || InventoryManager.CountOf(id) > 0;
            string buffId = BeastService.SpecialtyBuffId(id);
            bool pending = !string.IsNullOrEmpty(buffId) && PlayerStats.HasPendingBuff(buffId);
            var sp = PixelArt.Item(id);
            beastPortrait.sprite = sp;
            beastPortrait.enabled = sp != null;
            beastName.text = idef != null ? ItemDatabase.DisplayName(idef) : id;
            beastMountain.text = (idef != null && idef.HasShanhaiSource ? idef.shanhaiSource : "") + "　·　经文特品";
            beastQuote.text = idef != null ? "「" + idef.shanhaiQuote + "」" : "";
            beastLoc.text = "获取：" + SpecialtyLoc(id) + "\n行囊拥有 ×" + InventoryManager.CountOf(id) + (have ? "" : "　（尚未获得）");
            int baseGift = GiftService.BaseValue(id);
            int basePrice = idef != null ? idef.price : 0;
            beastDrops.text = "食用效果：" + BeastService.SpecialtyEffectText(id)
                + "\n只能出售、送礼或食用，不能带入战斗当道具卡。\n可出售（基价 " + basePrice + " 文）· 可送礼（基础好感 +" + baseGift + "）";
            if (pending)
            {
                beastStatus.text = "已食用 · 下一场战斗生效中：" + BeastService.SpecialtyBuffName(buffId);
                beastStatus.color = Palette.GoldLight;
            }
            else
            {
                beastStatus.text = "在行囊 / 快捷栏中食用，战斗外使用，不占异兽栏";
                beastStatus.color = Palette.WithAlpha(Palette.ParchmentLight, 0.75f);
            }
        }

        // ============================================================ 好感页
        void BuildVillagersPage()
        {
            var page = MakePage(TabVillagers);
            for (int i = 0; i < 15; i++)
            {
                int col = i % 5, row = i / 5;
                int idx = i;
                var card = UIFactory.CenterImage(page.transform, "VCard" + i, UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white,
                    new Vector2(-620f + col * 140f + 66f, 200f - row * 116f - 52f), new Vector2(132f, 106f), raycast: true);
                card.type = Image.Type.Sliced;
                var btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = card;
                btn.onClick.AddListener(() => { selectedVillager = idx; RefreshVillagers(); });
                var av = UIFactory.CenterImage(card.transform, "Avatar", PixelArt.Npc(i, 0), Color.white, new Vector2(0f, 22f), new Vector2(44f, 62f));
                av.preserveAspect = true;
                av.raycastTarget = false;
                var nm = UIFactory.CenterText(card.transform, "Name", VillagerService.Get(i).name, 19, Palette.ParchmentLight, TextAnchor.MiddleCenter,
                    new Vector2(0f, -34f), new Vector2(126f, 28f), font, false, FontStyle.Bold);
                nm.horizontalOverflow = HorizontalWrapMode.Overflow;
                villagerCards[i] = new VillagerCard { bg = card, name = nm };
            }

            var detail = UIFactory.CenterImage(page.transform, "VillagerDetail", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white,
                new Vector2(350f, -34f), new Vector2(550f, 660f));
            detail.type = Image.Type.Sliced;
            detail.raycastTarget = false;
            var abg = UIFactory.CenterImage(detail.transform, "AvatarBg", UIFactory.Sliced("UI/slot", new Vector4(6, 6, 6, 6)), Color.white, new Vector2(0f, 234f), new Vector2(124f, 160f));
            abg.type = Image.Type.Sliced;
            abg.raycastTarget = false;
            vAvatar = UIFactory.CenterImage(abg.transform, "Avatar", null, Color.white, Vector2.zero, new Vector2(108f, 150f));
            vAvatar.preserveAspect = true;
            vAvatar.raycastTarget = false;
            vName = UIFactory.CenterText(detail.transform, "Name", "", 28, Palette.GoldLight, TextAnchor.MiddleCenter, new Vector2(0f, 124f), new Vector2(480f, 36f), font, false, FontStyle.Bold);
            vIdentity = UIFactory.CenterText(detail.transform, "Identity", "", 19, Palette.WithAlpha(Palette.ParchmentLight, 0.78f), TextAnchor.MiddleCenter, new Vector2(0f, 96f), new Vector2(480f, 24f), font);
            for (int i = 0; i < 10; i++)
            {
                var img = UIFactory.CenterImage(detail.transform, "Heart" + i, PixelArt.Hud("heart_empty"), Color.white, new Vector2(-108f + i * 24f, 68f), new Vector2(24f, 22f));
                img.raycastTarget = false;
                vHearts[i] = img;
            }
            vAff = UIFactory.CenterText(detail.transform, "Aff", "", 20, Palette.ParchmentLight, TextAnchor.MiddleCenter, new Vector2(0f, 40f), new Vector2(490f, 26f), font);
            vStatus = UIFactory.CenterText(detail.transform, "Status", "", 19, Palette.GoldLight, TextAnchor.MiddleCenter, new Vector2(0f, 12f), new Vector2(500f, 24f), font);
            vPersona = UIFactory.CenterText(detail.transform, "Persona", "", 16, Palette.ParchmentLight, TextAnchor.MiddleCenter, new Vector2(0f, -45f), new Vector2(514f, 74f), font, false, FontStyle.Normal, 1.12f);
            vWhere = UIFactory.CenterText(detail.transform, "Where", "", 15, Palette.ParchmentLight, TextAnchor.MiddleCenter, new Vector2(0f, -122f), new Vector2(520f, 84f), font, false, FontStyle.Normal, 1.18f);
            vBirth = UIFactory.CenterText(detail.transform, "Birth", "", 17, Palette.WithAlpha(Palette.ParchmentLight, 0.88f), TextAnchor.MiddleCenter, new Vector2(0f, -172f), new Vector2(500f, 22f), font);
            vHeartEvent = UIFactory.CenterText(detail.transform, "HeartEvent", "", 16, new Color(0.86f, 0.90f, 0.72f, 1f), TextAnchor.MiddleCenter, new Vector2(0f, -224f), new Vector2(514f, 96f), font, false, FontStyle.Normal, 1.15f);
            vGift = UIFactory.CenterText(detail.transform, "GiftInfo", "", 15, new Color(0.92f, 0.78f, 0.46f, 1f), TextAnchor.MiddleCenter, new Vector2(0f, -293f), new Vector2(514f, 46f), font, false, FontStyle.Normal, 1.12f);
            UIFactory.CenterText(page.transform, "Hint", "靠近村民按 F 交谈；手持礼物按鼠标右键赠送（每人每日 1 次、每 7 日 2 份；投其所好翻倍，厌恶 -4；生辰 ×3）· 行程随时段变化", 19, Palette.InkSoft, TextAnchor.MiddleCenter,
                new Vector2(0f, -386f), new Vector2(1300f, 30f), font);
        }

        void RefreshVillagers()
        {
            if (villagerCards[0] == null) return;
            for (int i = 0; i < 15; i++)
            {
                bool sel = i == selectedVillager;
                villagerCards[i].bg.sprite = UIFactory.Sliced(sel ? "UI/slot_sel" : "UI/panel_dark", new Vector4(sel ? 6 : 10, sel ? 6 : 10, sel ? 6 : 10, sel ? 6 : 10));
                villagerCards[i].bg.color = sel ? Color.white : new Color(0.92f, 0.92f, 0.92f, 1f);
                villagerCards[i].name.color = sel ? Palette.Ink : Palette.ParchmentLight;
            }
            var p = VillagerService.Get(selectedVillager);
            vAvatar.sprite = PixelArt.VillagerPortrait(selectedVillager);
            vName.text = p.name;
            vIdentity.text = p.identity;
            int hearts = VillagerService.Hearts(selectedVillager);
            for (int i = 0; i < 10; i++) vHearts[i].sprite = PixelArt.Hud(i < hearts ? "heart_full" : "heart_empty");
            vAff.text = "好感 " + VillagerService.Affinity(selectedVillager) + " / " + VillagerService.MaxAffinity + " · " + hearts + " 心";
            bool talked = VillagerService.TalkedToday(selectedVillager);
            bool canGift = VillagerService.CanGiftToday(selectedVillager, out string _);
            vStatus.text = (talked ? "今日已聊过 · 明日再来" : "今日尚未聊 · 首次聊天 +6") + "　·　" + (canGift ? "今日可送礼" : "今日已送过礼");
            vStatus.color = (talked && !canGift) ? Palette.WithAlpha(Palette.ParchmentLight, 0.75f) : Palette.GoldLight;
            vPersona.text = p.persona;
            vWhere.text = "此刻：" + ScheduleService.WhereText(selectedVillager)
                + "\n" + HouseService.HouseLine(selectedVillager)
                + "\n" + HouseService.RelationsLine(selectedVillager);
            bool bday = VillagerService.IsBirthdayToday(selectedVillager);
            vBirth.text = "生辰：" + VillagerService.BirthdayText(selectedVillager) + (bday ? "　·　今日（送礼好感 ×3）" : "");
            vBirth.color = bday ? new Color(0.98f, 0.78f, 0.40f, 1f) : Palette.WithAlpha(Palette.ParchmentLight, 0.88f);
            var sb = new StringBuilder();
            sb.Append("送礼：今日 ").Append(VillagerService.GiftedToday(selectedVillager) ? "1" : "0").Append(" / 1 · 本周 ")
              .Append(VillagerService.GiftsThisWeek(selectedVillager)).Append(" / 2");
            sb.Append("\n最爱：");
            if (p.loved != null)
                for (int i = 0; i < p.loved.Length; i++)
                {
                    if (i > 0) sb.Append("、");
                    sb.Append(ItemDatabase.DisplayName(p.loved[i]));
                }
            sb.Append("　讨厌：").Append(ItemDatabase.DisplayName(p.disliked));
            vGift.text = sb.ToString();

            // 心事件进度
            int seen = HeartEventService.SeenCount(selectedVillager);
            var hsb = new StringBuilder();
            hsb.Append("心事件 ").Append(seen).Append(" / 4（2 / 4 / 6 / 8 心各一段）");
            var seenTitles = new List<string>();
            HeartEventDef nextDef = null;
            int nextStage = 0;
            for (int k = 0; k < HeartEventService.StageValues.Length; k++)
            {
                int st = HeartEventService.StageValues[k];
                var ed = HeartEventService.EventOf(selectedVillager, st);
                if (ed == null) continue;
                if (HeartEventService.IsSeen(selectedVillager, st)) seenTitles.Add(ed.title);
                else if (nextDef == null) { nextDef = ed; nextStage = st; }
            }
            if (seenTitles.Count > 0) hsb.Append("\n已看：").Append(string.Join("、", seenTitles.ToArray()));
            if (nextDef != null)
            {
                bool affOk = VillagerService.Affinity(selectedVillager) >= nextStage * VillagerService.PerHeart
                    && (nextStage <= 2 || HeartEventService.IsSeen(selectedVillager, nextStage - 2));
                hsb.Append("\n下一段「").Append(nextDef.title).Append("」：");
                if (affOk) hsb.Append("可触发 · ").Append(HeartEventService.DescribeTrigger(nextDef));
                else hsb.Append("需好感达到 ").Append(nextStage * VillagerService.PerHeart).Append("（").Append(nextStage).Append(" 心）");
                if (!string.IsNullOrEmpty(nextDef.rewardRecipe))
                    hsb.Append(" → 奖励配方「").Append(HeartEventService.RecipeName(nextDef.rewardRecipe)).Append("」");
            }
            else hsb.Append("\n四段心事件都已看过。");
            vHeartEvent.text = hsb.ToString();
        }

        // ============================================================ 制作页
        void BuildCraftPage()
        {
            var page = MakePage(TabCraft);
            craftHint = UIFactory.CenterText(page.transform, "CraftHint", "", 19, Palette.InkSoft, TextAnchor.MiddleCenter,
                new Vector2(-360f, 298f), new Vector2(600f, 28f), font);
            for (int i = 0; i < CraftPageSize; i++)
            {
                var row = UIFactory.CenterImage(page.transform, "Recipe" + i, UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white,
                    new Vector2(-360f, 190f - i * 90f), new Vector2(540f, 84f), raycast: true);
                row.type = Image.Type.Sliced;
                var btn = row.gameObject.AddComponent<Button>();
                btn.targetGraphic = row;
                int slot = i;
                btn.onClick.AddListener(() => { selectedRecipe = recipeRowIndex[slot]; RefreshCraft(); });
                var ic = UIFactory.CenterImage(row.transform, "Icon", null, Color.white, new Vector2(-216f, 0f), new Vector2(54f, 54f));
                ic.preserveAspect = true;
                ic.raycastTarget = false;
                var nm = UIFactory.Text(row.transform, "Name", "", 24, Palette.GoldLight, TextAnchor.MiddleLeft,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(116f, 17f), new Vector2(400f, 30f), font, false, FontStyle.Bold);
                var nt = UIFactory.Text(row.transform, "Note", "", 15, Palette.WithAlpha(Palette.ParchmentLight, 0.78f), TextAnchor.UpperLeft,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(116f, -15f), new Vector2(412f, 44f), font, false, FontStyle.Normal, 1.1f);
                recipeRows[i] = new RecipeRow { bg = row, icon = ic, name = nm, note = nt };
            }
            craftPrevBtn = UIFactory.Button(page.transform, "CraftPrev", "‹ 上一页", new Vector2(130f, 38f), new Vector2(0.5f, 0.5f), new Vector2(-550f, -366f), font, 20, Palette.Ink, () => TurnCraftPage(-1), false);
            craftNextBtn = UIFactory.Button(page.transform, "CraftNext", "下一页 ›", new Vector2(130f, 38f), new Vector2(0.5f, 0.5f), new Vector2(-170f, -366f), font, 20, Palette.Ink, () => TurnCraftPage(1), false);
            craftPageText = UIFactory.CenterText(page.transform, "CraftPageText", "", 20, Palette.Ink, TextAnchor.MiddleCenter, new Vector2(-360f, -366f), new Vector2(160f, 30f), font);

            var detail = UIFactory.CenterImage(page.transform, "CraftDetail", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white,
                new Vector2(290f, -22f), new Vector2(600f, 606f));
            detail.type = Image.Type.Sliced;
            detail.raycastTarget = false;
            var ibg = UIFactory.CenterImage(detail.transform, "IconBg", UIFactory.Sliced("UI/slot", new Vector4(6, 6, 6, 6)), Color.white, new Vector2(0f, 214f), new Vector2(108f, 108f));
            ibg.type = Image.Type.Sliced;
            ibg.raycastTarget = false;
            craftIcon = UIFactory.CenterImage(ibg.transform, "Icon", null, Color.white, Vector2.zero, new Vector2(82f, 82f));
            craftIcon.preserveAspect = true;
            craftIcon.raycastTarget = false;
            craftName = UIFactory.CenterText(detail.transform, "Name", "", 35, Palette.GoldLight, TextAnchor.MiddleCenter, new Vector2(0f, 134f), new Vector2(520f, 46f), font, false, FontStyle.Bold);
            craftNote = UIFactory.CenterText(detail.transform, "Note", "", 21, Palette.ParchmentLight, TextAnchor.MiddleCenter, new Vector2(0f, 88f), new Vector2(520f, 56f), font, false, FontStyle.Normal, 1.2f);
            UIFactory.CenterText(detail.transform, "MatsLabel", "所 需 材 料", 22, Palette.GoldLight, TextAnchor.MiddleCenter, new Vector2(0f, 36f), new Vector2(300f, 30f), font, false, FontStyle.Bold);
            craftMats = UIFactory.CenterText(detail.transform, "Mats", "", 24, Palette.ParchmentLight, TextAnchor.UpperLeft, new Vector2(0f, -50f), new Vector2(460f, 120f), font, false, FontStyle.Normal, 1.4f);
            craftStatus = UIFactory.CenterText(detail.transform, "Status", "", 21, Palette.GoldLight, TextAnchor.MiddleCenter, new Vector2(0f, -156f), new Vector2(520f, 30f), font);
            craftBtn = UIFactory.Button(detail.transform, "CraftButton", "制 作", new Vector2(280f, 62f), new Vector2(0.5f, 0.5f), new Vector2(0f, -222f), font, 30, Palette.White, OnCraft, true, true);
        }

        void OnCraft()
        {
            var r = CraftingService.Recipes[Mathf.Clamp(selectedRecipe, 0, CraftingService.Recipes.Length - 1)];
            if (CraftingService.TryCraft(r, out string msg))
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
            RefreshCraft();
        }

        void TurnCraftPage(int delta)
        {
            var recipes = CraftingService.Recipes;
            var vis = new List<int>();
            for (int i = 0; i < recipes.Length; i++) if (CraftingService.IsUnlocked(recipes[i])) vis.Add(i);
            if (vis.Count == 0) return;
            int pageCount = Mathf.Max(1, Mathf.CeilToInt(vis.Count / (float)CraftPageSize));
            int np = Mathf.Clamp(craftPage + delta, 0, pageCount - 1);
            if (np == craftPage) return;
            craftPage = np;
            selectedRecipe = vis[Mathf.Min(craftPage * CraftPageSize, vis.Count - 1)];
            RefreshCraft();
        }

        void RefreshCraft()
        {
            if (recipeRows[0] == null) return;
            var recipes = CraftingService.Recipes;
            selectedRecipe = Mathf.Clamp(selectedRecipe, 0, recipes.Length - 1);
            // 只列出已学会的配方，每页 CraftPageSize 条
            var vis = new List<int>();
            for (int i = 0; i < recipes.Length; i++) if (CraftingService.IsUnlocked(recipes[i])) vis.Add(i);
            if (vis.Count == 0)
            {
                for (int i = 0; i < recipeRows.Length; i++) recipeRows[i].bg.gameObject.SetActive(false);
                if (craftHint != null) craftHint.text = "尚未学会任何制作配方";
                craftPageText.text = "";
                craftPrevBtn.interactable = false;
                craftNextBtn.interactable = false;
                return;
            }
            if (!vis.Contains(selectedRecipe)) selectedRecipe = vis[0];
            int pageCount = Mathf.Max(1, Mathf.CeilToInt(vis.Count / (float)CraftPageSize));
            craftPage = Mathf.Clamp(vis.IndexOf(selectedRecipe) / CraftPageSize, 0, pageCount - 1);
            for (int i = 0; i < recipeRows.Length; i++)
            {
                int pos = craftPage * CraftPageSize + i;
                bool show = pos < vis.Count;
                if (recipeRows[i].bg.gameObject.activeSelf != show) recipeRows[i].bg.gameObject.SetActive(show);
                if (!show) continue;
                int rIdx = vis[pos];
                var rr = recipes[rIdx];
                recipeRowIndex[i] = rIdx;
                bool sel = rIdx == selectedRecipe;
                recipeRows[i].bg.sprite = UIFactory.Sliced(sel ? "UI/btn_primary" : "UI/panel_dark", new Vector4(10, 10, 10, 10));
                recipeRows[i].icon.sprite = PixelArt.Item(rr.outId);
                recipeRows[i].name.text = CraftingService.OutName(rr);
                recipeRows[i].note.text = rr.note;
                recipeRows[i].name.color = sel ? Palette.White : Palette.GoldLight;
                recipeRows[i].note.color = sel ? Palette.WithAlpha(Palette.White, 0.85f) : Palette.WithAlpha(Palette.ParchmentLight, 0.78f);
            }
            if (craftHint != null)
                craftHint.text = "已学会制作 " + vis.Count + " / " + recipes.Length + " · 其余配方在村民 8 心事件中习得";
            craftPageText.text = (craftPage + 1) + " / " + pageCount;
            craftPrevBtn.interactable = craftPage > 0;
            craftNextBtn.interactable = craftPage < pageCount - 1;
            var r = recipes[selectedRecipe];
            craftIcon.sprite = PixelArt.Item(r.outId);
            craftName.text = CraftingService.OutName(r) + (r.outCount > 1 ? " ×" + r.outCount : "");
            craftNote.text = r.note;
            var lines = new List<string>();
            for (int i = 0; i < r.inputIds.Length; i++)
            {
                var def = ItemDatabase.Find(r.inputIds[i]);
                string nm = def != null ? ItemDatabase.DisplayName(def) : r.inputIds[i];
                int have = InventoryManager.CountOf(r.inputIds[i]);
                bool enough = have >= r.inputCounts[i];
                lines.Add((enough ? "<color=#F2D48E>" : "<color=#E98A76>") + nm + "</color>　持有 " + have + " / 需要 " + r.inputCounts[i]);
            }
            craftMats.text = string.Join("\n", lines);
            bool can = CraftingService.CanCraft(r, out string reason);
            craftBtn.interactable = can;
            craftStatus.text = can ? "材料齐备，可以制作。" : reason;
            craftStatus.color = can ? Palette.GoldLight : new Color(0.92f, 0.6f, 0.5f, 1f);
        }

        // ============================================================ 日历页
        void BuildCalendarPage()
        {
            var page = MakePage(TabCalendar);
            calTitle = UIFactory.CenterText(page.transform, "CalTitle", "", 34, new Color(0.42f, 0.25f, 0.10f, 1f), TextAnchor.MiddleCenter, new Vector2(-330f, 288f), new Vector2(700f, 44f), font, false, FontStyle.Bold);
            calSub = UIFactory.CenterText(page.transform, "CalSub", "", 20, Palette.InkSoft, TextAnchor.MiddleCenter, new Vector2(-330f, 252f), new Vector2(700f, 28f), font);

            string[] week = { "周一", "周二", "周三", "周四", "周五", "周六", "周日" };
            const float cellW = 92f, cellH = 90f, gapX = 6f, gapY = 6f;
            float left = -330f - (7f * cellW + 6f * gapX) * 0.5f;
            const float topRowY = 146f;
            for (int c = 0; c < 7; c++)
            {
                float cx = left + cellW * 0.5f + c * (cellW + gapX);
                UIFactory.CenterText(page.transform, "Week" + c, week[c], 18, Palette.InkSoft, TextAnchor.MiddleCenter, new Vector2(cx, 214f), new Vector2(90f, 24f), font);
            }
            for (int i = 0; i < 28; i++)
            {
                int col = i % 7, row = i / 7;
                float cx = left + cellW * 0.5f + col * (cellW + gapX);
                float cy = topRowY - row * (cellH + gapY);
                var cell = new CalCell();
                var rt = UIFactory.CenterRect(page.transform, "CalCell" + i, new Vector2(cx, cy), new Vector2(cellW, cellH));
                cell.bg = rt.gameObject.AddComponent<Image>();
                cell.bg.sprite = PixelArt.Hud("slot");
                cell.bg.type = Image.Type.Sliced;
                cell.bg.raycastTarget = false;
                cell.day = UIFactory.CenterText(rt, "Day", "", 21, Palette.Ink, TextAnchor.MiddleLeft, new Vector2(-26f, 26f), new Vector2(36f, 26f), font, false, FontStyle.Bold);
                cell.today = UIFactory.CenterText(rt, "Today", "", 14, Palette.Vermilion, TextAnchor.MiddleCenter, new Vector2(22f, 26f), new Vector2(48f, 22f), font, false, FontStyle.Bold);
                cell.birth = UIFactory.CenterText(rt, "Birth", "", 15, new Color(0.55f, 0.30f, 0.10f), TextAnchor.MiddleCenter, new Vector2(0f, 2f), new Vector2(88f, 22f), font, false, FontStyle.Normal);
                cell.birth.horizontalOverflow = HorizontalWrapMode.Overflow;
                cell.fest = UIFactory.CenterText(rt, "Fest", "", 14, Palette.Vermilion, TextAnchor.MiddleCenter, new Vector2(0f, -23f), new Vector2(90f, 22f), font, false, FontStyle.Bold);
                cell.fest.horizontalOverflow = HorizontalWrapMode.Overflow;
                calCells[i] = cell;
            }
            UIFactory.CenterText(page.transform, "CalLegend", "褐字 = 乡邻生辰（送礼 ×3） · 朱红 = 临川祭典（每季 14 日） · 红框 = 今日", 18, Palette.InkSoft, TextAnchor.MiddleCenter,
                new Vector2(-330f, -228f), new Vector2(720f, 28f), font);

            var infoBg = UIFactory.CenterImage(page.transform, "CalInfoCard", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white,
                new Vector2(390f, -30f), new Vector2(540f, 640f));
            infoBg.type = Image.Type.Sliced;
            infoBg.raycastTarget = false;
            UIFactory.CenterText(infoBg.transform, "InfoTitle", "四 时 日 历", 30, Palette.GoldLight, TextAnchor.MiddleCenter, new Vector2(0f, 284f), new Vector2(460f, 40f), font, false, FontStyle.Bold);
            calInfo = UIFactory.CenterText(infoBg.transform, "CalInfo", "", 20, Palette.ParchmentLight, TextAnchor.UpperLeft, new Vector2(0f, -20f), new Vector2(486f, 560f), font, false, FontStyle.Normal, 1.12f);
        }

        void RefreshCalendar()
        {
            if (calCells[0] == null) return;
            int year = SeasonWeatherService.Year;
            int sea = SeasonWeatherService.SeasonIndex;
            int todayDos = SeasonWeatherService.DayOfSeason;
            int seasonStartCum = SeasonWeatherService.Day - todayDos + 1;
            calTitle.text = "第 " + year + " 年 · " + SeasonWeatherService.SeasonName + " 季 日 历";
            calSub.text = "今日 " + SeasonWeatherService.DateWeatherText + " · " + CalendarUtil.TodayWeekdayName + "　·　" + TimeService.ClockText + " " + TimeService.PhaseName;

            for (int i = 0; i < 28; i++)
            {
                int d = i + 1;
                int cum = seasonStartCum + d - 1;
                var c = calCells[i];
                string names = "";
                for (int v = 0; v < VillagerService.Count; v++)
                    if (VillagerService.IsBirthdayOn(v, cum))
                        names += (names.Length > 0 ? "、" : "") + VillagerService.Get(v).name;
                var fest = FestivalService.ForDay(cum);
                bool isToday = d == todayDos;
                bool isPast = d < todayDos;
                c.bg.sprite = PixelArt.Hud(isToday ? "slot_sel" : "slot");
                c.day.text = d.ToString();
                c.day.color = isToday ? Palette.Vermilion : (isPast ? Palette.WithAlpha(Palette.InkLight, 0.55f) : Palette.Ink);
                c.day.fontStyle = isToday ? FontStyle.Bold : FontStyle.Normal;
                c.today.text = isToday ? "今日" : "";
                c.birth.text = names;
                c.birth.color = isPast ? new Color(0.55f, 0.30f, 0.10f, 0.45f) : new Color(0.55f, 0.30f, 0.10f, 1f);
                c.fest.text = fest != null ? fest.name.Replace(" · ", "·") : "";
                c.fest.color = isPast ? new Color(0.72f, 0.22f, 0.16f, 0.5f) : Palette.Vermilion;
            }

            var sb = new StringBuilder();
            sb.Append("<color=#F2D48E>【今日店铺】</color>\n");
            string restShops = ScheduleService.RestShopsTodayText();
            if (string.IsNullOrEmpty(restShops))
                sb.Append("今日临川市各铺照常开张。\n");
            else
                sb.Append("今日休市：<color=#F2C46A>").Append(restShops).Append("</color>\n（店主各自休假串门；雨雪天照常开铺）\n");
            sb.Append("\n<color=#F2D48E>【门口小托付】</color>\n");
            sb.Append(VillageLifeService.ErrandSummaryLine());
            sb.Append(VillageLifeService.ErrandDoneToday ? "　<color=#A8C68A>（已办妥）</color>\n" : "\n");
            sb.Append("\n<color=#F2D48E>【街头传闻】</color>\n").Append(VillageLifeService.TodayRumorText()).Append("\n");
            sb.Append("\n<color=#F2D48E>【本季生辰】</color>\n");
            bool anyB = false;
            for (int d = 1; d <= 28; d++)
            {
                int cum = seasonStartCum + d - 1;
                string names = "";
                for (int v = 0; v < VillagerService.Count; v++)
                    if (VillagerService.IsBirthdayOn(v, cum))
                        names += (names.Length > 0 ? "、" : "") + VillagerService.Get(v).name;
                if (names.Length == 0) continue;
                anyB = true;
                sb.Append(SeasonWeatherService.SeasonName).Append(" ").Append(d).Append(" 日　").Append(names);
                if (d == todayDos) sb.Append("　<color=#F2C46A>今日 · 送礼 ×3</color>");
                else if (d < todayDos) sb.Append("　<color=#9A968C>已过</color>");
                else sb.Append("　<color=#A8C68A>").Append(d - todayDos).Append(" 天后</color>");
                sb.Append("\n");
            }
            if (!anyB) sb.Append("本季没有乡邻生辰。\n");

            sb.Append("\n<color=#F2D48E>【本季祭典】</color>\n");
            var f = FestivalService.FindBySeason(sea);
            if (f == null) sb.Append("本季没有祭典。\n");
            else
            {
                sb.Append(SeasonWeatherService.SeasonName).Append(" ").Append(f.dayOfSeason).Append(" 日　").Append(f.name).Append("\n临川市街心小广场 9:00–17:00\n");
                if (f.dayOfSeason == todayDos) sb.Append("<color=#F2C46A>就在今日！</color>");
                else if (f.dayOfSeason < todayDos) sb.Append("<color=#9A968C>本季祭典已过。</color>");
                else sb.Append("还有 <color=#F2C46A>").Append(f.dayOfSeason - todayDos).Append("</color> 天。");
                sb.Append("\n");
            }

            sb.Append("\n<color=#F2D48E>【换季】</color>\n");
            int nextSea = (sea + 1) % SeasonWeatherService.SeasonsPerYear;
            int daysLeft = SeasonWeatherService.DaysPerSeason - todayDos;
            if (daysLeft <= 0)
                sb.Append("<color=#E06A5A>明日换季（").Append(SeasonWeatherService.SeasonNames[nextSea]).Append("季）：非本季作物将枯萎，请提前收好。</color>\n");
            else
                sb.Append("距离换季还有 <color=#F2C46A>").Append(daysLeft).Append("</color> 天（").Append(SeasonWeatherService.SeasonNames[nextSea]).Append("季）")
                  .Append(daysLeft == 1 ? "　·　明日换季，请收好不适宜的作物。" : "。").Append("\n");

            sb.Append("\n<color=#F2D48E>【明日提示】</color>\n");
            string tb = VillagerService.TomorrowBirthdayNames();
            var tf = FestivalService.Tomorrow;
            if (string.IsNullOrEmpty(tb) && tf == null) sb.Append("明日没有特别的安排。");
            else
            {
                if (!string.IsNullOrEmpty(tb)) sb.Append("明日是 ").Append(tb).Append(" 的生辰，记得备好礼物。");
                if (tf != null) sb.Append((string.IsNullOrEmpty(tb) ? "" : "\n") + "明日祭典：" + tf.name + "（街心小广场 9:00–17:00）");
            }
            calInfo.text = sb.ToString();
        }

        // ============================================================ 鱼谱页
        static string FishSpotNames(FishDef f)
        {
            string s = "";
            if (f.spots == null) return s;
            for (int i = 0; i < f.spots.Length; i++)
            {
                string t = f.spots[i];
                string n = t == "farm" ? "青禾农场·竹塘" : t == "forest" ? "青丘林·清池" : t == "lili" ? "丽麂水泽" : t;
                s += (s.Length > 0 ? "、" : "") + n;
            }
            return s;
        }

        static string FishSeasonNames(FishDef f)
        {
            if (f.seasons == null || f.seasons.Length == 0) return "四季皆可";
            string s = "";
            for (int i = 0; i < f.seasons.Length; i++)
                s += (s.Length > 0 ? "、" : "") + SeasonWeatherService.SeasonNames[Mathf.Clamp(f.seasons[i], 0, 3)];
            return s + "季";
        }

        static string FishWeatherNames(FishDef f)
        {
            if (f.weathers == null || f.weathers.Length == 0) return "任意天气";
            string s = "";
            for (int i = 0; i < f.weathers.Length; i++)
            {
                string w = f.weathers[i];
                string n = w == "sunny" ? "晴" : w == "rain" ? "雨" : w == "wind" ? "风" : w == "snow" ? "雪" : w;
                s += (s.Length > 0 ? "、" : "") + n;
            }
            return s;
        }

        static string FishClockOf(int m)
        {
            m = ((m % 1440) + 1440) % 1440;
            return (m / 60).ToString("00") + ":" + (m % 60).ToString("00");
        }

        static string FishZoneWord(float z)
        {
            if (z >= 0.15f) return "容易（判定区宽）";
            if (z >= 0.11f) return "普通";
            if (z >= 0.09f) return "稍难";
            return "很难（判定区很窄）";
        }

        void BuildFishPage()
        {
            var page = MakePage(TabFish);
            fishProgress = UIFactory.CenterText(page.transform, "Progress", "", 23, Palette.InkSoft, TextAnchor.MiddleCenter,
                new Vector2(-330f, 300f), new Vector2(700f, 34f), font, false, FontStyle.Bold);

            var all = FishingService.All;
            for (int i = 0; i < all.Length; i++)
            {
                int col = i % 3, row = i / 3;
                int idx = i;
                var card = UIFactory.CenterImage(page.transform, "FishCard" + i, UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white,
                    new Vector2(-330f + (col - 1) * 232f, 200f - row * 134f), new Vector2(220f, 124f), raycast: true);
                card.type = Image.Type.Sliced;
                var btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = card;
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => { selectedFish = idx; RefreshFish(); });
                var ic = UIFactory.CenterImage(card.transform, "Icon", null, Color.white, new Vector2(-68f, 0f), new Vector2(62f, 62f));
                ic.preserveAspect = true;
                ic.raycastTarget = false;
                var mk = UIFactory.CenterText(card.transform, "Mark", "?", 30, Palette.WithAlpha(Palette.InkLight, 0.6f), TextAnchor.MiddleCenter, new Vector2(-68f, 0f), new Vector2(60f, 60f), font, false, FontStyle.Bold);
                var nm = UIFactory.CenterText(card.transform, "Name", "", 21, Palette.ParchmentLight, TextAnchor.MiddleLeft, new Vector2(30f, 24f), new Vector2(150f, 30f), font, false, FontStyle.Bold);
                nm.horizontalOverflow = HorizontalWrapMode.Overflow;
                var sb = UIFactory.CenterText(card.transform, "Sub", "", 16, Palette.WithAlpha(Palette.ParchmentLight, 0.72f), TextAnchor.MiddleLeft, new Vector2(30f, -8f), new Vector2(150f, 24f), font);
                fishCards[i] = new FishCard { bg = card, icon = ic, mark = mk, name = nm, sub = sb };
            }

            var detail = UIFactory.CenterImage(page.transform, "FishDetail", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white,
                new Vector2(390f, -22f), new Vector2(540f, 606f));
            detail.type = Image.Type.Sliced;
            detail.raycastTarget = false;
            var ibg = UIFactory.CenterImage(detail.transform, "IconBg", UIFactory.Sliced("UI/slot", new Vector4(6, 6, 6, 6)), Color.white, new Vector2(0f, 214f), new Vector2(112f, 112f));
            ibg.type = Image.Type.Sliced;
            ibg.raycastTarget = false;
            fishDetailIcon = UIFactory.CenterImage(ibg.transform, "Icon", null, Color.white, Vector2.zero, new Vector2(86f, 86f));
            fishDetailIcon.preserveAspect = true;
            fishDetailIcon.raycastTarget = false;
            fishDetailMark = UIFactory.CenterText(ibg.transform, "Mark", "?", 52, Palette.WithAlpha(Palette.InkLight, 0.6f), TextAnchor.MiddleCenter, Vector2.zero, new Vector2(90f, 90f), font, false, FontStyle.Bold);
            fishDetailName = UIFactory.CenterText(detail.transform, "Name", "", 34, Palette.GoldLight, TextAnchor.MiddleCenter, new Vector2(0f, 130f), new Vector2(480f, 46f), font, false, FontStyle.Bold);
            fishDetailSub = UIFactory.CenterText(detail.transform, "Sub", "", 20, Palette.WithAlpha(Palette.ParchmentLight, 0.78f), TextAnchor.MiddleCenter, new Vector2(0f, 88f), new Vector2(500f, 28f), font);
            fishDetailDesc = UIFactory.CenterText(detail.transform, "Desc", "", 20, Palette.ParchmentLight, TextAnchor.UpperLeft, new Vector2(0f, -8f), new Vector2(486f, 176f), font, false, FontStyle.Normal, 1.28f);
            fishDetailMeta = UIFactory.CenterText(detail.transform, "Meta", "", 20, new Color(0.92f, 0.78f, 0.46f, 1f), TextAnchor.UpperLeft, new Vector2(0f, -196f), new Vector2(486f, 150f), font, false, FontStyle.Normal, 1.35f);
        }

        void RefreshFish()
        {
            if (fishCards[0] == null) return;
            var all = FishingService.All;
            selectedFish = Mathf.Clamp(selectedFish, 0, all.Length - 1);
            int caught = 0;
            for (int i = 0; i < all.Length; i++)
            {
                var f = all[i];
                bool known = FishingService.HasCaught(f.id) || InventoryManager.HasFlag("col_" + f.id);
                if (known) caught++;
                bool sel = i == selectedFish;
                var c = fishCards[i];
                c.bg.sprite = UIFactory.Sliced(sel ? "UI/slot_sel" : "UI/panel_dark", new Vector4(sel ? 6 : 10, sel ? 6 : 10, sel ? 6 : 10, sel ? 6 : 10));
                c.bg.color = sel ? Color.white : new Color(0.92f, 0.92f, 0.92f, 1f);
                if (known)
                {
                    c.icon.enabled = true;
                    c.icon.sprite = PixelArt.Item(f.id);
                    c.mark.text = "";
                    c.name.text = ItemDatabase.FullName(f.id);
                    c.name.color = sel ? Palette.Ink : Palette.ParchmentLight;
                    c.sub.text = "已收录";
                    c.sub.color = sel ? Palette.InkSoft : Palette.WithAlpha(Palette.ParchmentLight, 0.72f);
                }
                else
                {
                    c.icon.enabled = false;
                    c.mark.text = "?";
                    c.name.text = "？？？";
                    c.name.color = sel ? Palette.InkSoft : Palette.WithAlpha(Palette.ParchmentLight, 0.6f);
                    c.sub.text = "尚未钓到";
                    c.sub.color = sel ? Palette.InkSoft : Palette.WithAlpha(Palette.ParchmentLight, 0.72f);
                }
            }
            fishProgress.text = "鱼 谱 · 已 钓 " + caught + " / " + all.Length + " 种　·　在水边按 F 垂钓";

            var d = all[selectedFish];
            var def = ItemDatabase.Find(d.id);
            bool k = FishingService.HasCaught(d.id) || InventoryManager.HasFlag("col_" + d.id);
            var sp = PixelArt.Item(d.id);
            fishDetailIcon.sprite = sp;
            fishDetailIcon.enabled = k && sp != null;
            fishDetailMark.text = k ? "" : "?";
            fishDetailName.text = k ? ItemDatabase.FullName(d.id) : "？？？";
            fishDetailSub.text = k ? "可卖 " + (def != null ? def.price : 0) + " 文" : "尚未收录";
            fishDetailDesc.text = k
                ? (def != null ? def.desc : "") + "\n\n钓点：" + FishSpotNames(d) + "\n钓法心得：" + d.hint
                : "还没钓到这种鱼。\n\n钓点：" + FishSpotNames(d) + "\n线索：" + d.hint;
            var sb = new StringBuilder();
            sb.Append("季节：").Append(FishSeasonNames(d)).Append("\n");
            sb.Append("天气：").Append(FishWeatherNames(d)).Append("\n");
            sb.Append("时段：").Append((d.startMin <= 0 && d.endMin >= 1440) ? "全天" : FishClockOf(d.startMin) + "–" + FishClockOf(d.endMin)).Append("\n");
            sb.Append("难度：").Append(FishZoneWord(d.zoneHalf));
            fishDetailMeta.text = sb.ToString();
        }

        // ============================================================ 章节页
        void BuildChaptersPage()
        {
            var page = MakePage(TabChapters);

            // 左栏：序章 + 南山卷九章（每章可回看「上 / 下」）
            var card = UIFactory.CenterImage(page.transform, "ChapterCard", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white,
                new Vector2(-360f, 232f), new Vector2(620f, 146f));
            card.type = Image.Type.Sliced;
            card.raycastTarget = false;
            var badge = UIFactory.CenterImage(card.transform, "NoBg", UIFactory.Sliced("UI/slot", new Vector4(6, 6, 6, 6)), Color.white, new Vector2(-230f, 0f), new Vector2(110f, 74f));
            badge.type = Image.Type.Sliced;
            badge.raycastTarget = false;
            UIFactory.CenterText(badge.transform, "No", "序 章", 22, Palette.Ink, TextAnchor.MiddleCenter, new Vector2(0f, 10f), new Vector2(100f, 30f), font, false, FontStyle.Bold);
            UIFactory.CenterText(badge.transform, "NoSub", "PROLOGUE", 12, Palette.InkSoft, TextAnchor.MiddleCenter, new Vector2(0f, -14f), new Vector2(100f, 18f), font);
            UIFactory.CenterText(card.transform, "Name", "坠入山海", 27, Palette.GoldLight, TextAnchor.MiddleLeft, new Vector2(-56f, 46f), new Vector2(236f, 36f), font, false, FontStyle.Bold);
            UIFactory.CenterText(card.transform, "Desc", "雨夜旧书铺，翻开无字古册，\n坠入《山海经录》的招摇村。\n书灵云笺引你成为录师，\n把散落的名字一一录回。", 15, Palette.ParchmentLight, TextAnchor.UpperLeft,
                new Vector2(0f, -20f), new Vector2(330f, 88f), font, false, FontStyle.Normal, 1.1f);
            UIFactory.Button(card.transform, "ReplayButton", "回 看", new Vector2(110f, 46f), new Vector2(0.5f, 0.5f), new Vector2(234f, 0f), font, 22, Palette.White, () =>
            {
                if (map != null) map.ReplayPrologue();
            }, true, true);

            for (int i = 0; i < chapterCards.Length; i++)
            {
                int idx = i;
                int col = i % 3, row = i / 3;
                var ch = new ChapterCard();
                var bg = UIFactory.CenterImage(page.transform, "ChCard" + i, UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white,
                    new Vector2(-566f + col * 212f, 70f - row * 92f), new Vector2(204f, 84f));
                bg.type = Image.Type.Sliced;
                bg.raycastTarget = false;
                ch.bg = bg;
                ch.head = UIFactory.CenterText(bg.transform, "Head", "", 16, Palette.GoldLight, TextAnchor.MiddleLeft,
                    new Vector2(-40f, 26f), new Vector2(110f, 22f), font, false, FontStyle.Bold);
                ch.status = UIFactory.CenterText(bg.transform, "Status", "", 15, Palette.GoldLight, TextAnchor.MiddleRight,
                    new Vector2(24f, 26f), new Vector2(130f, 22f), font, false, FontStyle.Bold);
                ch.name = UIFactory.CenterText(bg.transform, "Name", "", 16, Palette.ParchmentLight, TextAnchor.MiddleLeft,
                    new Vector2(2f, 2f), new Vector2(184f, 24f), font, false, FontStyle.Bold);
                ch.introBtn = UIFactory.Button(bg.transform, "Intro", "上", new Vector2(44f, 26f), new Vector2(0.5f, 0.5f), new Vector2(-38f, -24f),
                    font, 15, Palette.White, () => ReplayChapter(idx + 1, false), true, false);
                ch.outroBtn = UIFactory.Button(bg.transform, "Outro", "下", new Vector2(44f, 26f), new Vector2(0.5f, 0.5f), new Vector2(12f, -24f),
                    font, 15, Palette.White, () => ReplayChapter(idx + 1, true), true, false);
                chapterCards[i] = ch;
            }

            chapterHint = UIFactory.CenterText(page.transform, "ChapterHint", "", 18, Palette.InkSoft, TextAnchor.UpperLeft,
                new Vector2(-360f, -206f), new Vector2(620f, 76f), font, false, FontStyle.Normal, 1.25f);

            // 右栏：心事件回看（15 位村民，已看的可回看）
            UIFactory.CenterText(page.transform, "HeTitle", "心 事 回 看　（已看过的心事件可重看）", 22, Palette.GoldLight, TextAnchor.MiddleLeft,
                new Vector2(340f, 292f), new Vector2(560f, 30f), font, false, FontStyle.Bold);
            for (int n = 0; n < heRows.Length; n++)
            {
                int npc = n;
                var row = new HeRow { npc = n };
                row.btn = UIFactory.Button(page.transform, "He" + n, "", new Vector2(560f, 32f), new Vector2(0.5f, 0.5f),
                    new Vector2(340f, 258f - n * 36f), font, 18, Palette.White, () => ReplayLatestHeart(npc), false, false);
                var lbl = row.btn.GetComponentInChildren<Text>();
                if (lbl != null)
                {
                    lbl.alignment = TextAnchor.MiddleLeft;
                    lbl.rectTransform.offsetMin = new Vector2(20f, 0f);
                    lbl.rectTransform.offsetMax = new Vector2(-20f, 0f);
                }
                row.label = lbl;
                heRows[n] = row;
            }
            RefreshChapters();
        }

        void ReplayChapter(int stage, bool outro)
        {
            var info = VillageQuestService.Info(stage);
            if (info == null || map == null) return;
            if (outro && !VillageQuestService.IsStageDone(stage)) return;
            if (!outro && !VillageQuestService.IsIntroduced(stage)) return;
            string script = outro ? info.outroScript : info.introScript;
            map.PlayStoryReadOnly(script, info.title + (outro ? " · 下" : " · 上"));
        }

        void ReplayLatestHeart(int npc)
        {
            if (map == null) return;
            for (int k = HeartEventService.StageValues.Length - 1; k >= 0; k--)
            {
                int stage = HeartEventService.StageValues[k];
                if (!HeartEventService.IsSeen(npc, stage)) continue;
                var def = HeartEventService.EventOf(npc, stage);
                if (def != null) map.PlayStoryReadOnly(def.script, def.title + " · " + VillagerService.Get(npc).name);
                return;
            }
        }

        void RefreshChapters()
        {
            for (int i = 0; i < chapterCards.Length; i++)
            {
                var card = chapterCards[i];
                if (card == null) continue;
                var info = VillageQuestService.Info(i + 1);
                if (info == null) continue;
                string t = info.title ?? "";
                int dot = t.IndexOf('·');
                card.head.text = dot > 0 ? t.Substring(0, dot).Trim() : t;
                card.name.text = dot > 0 ? t.Substring(dot + 1).Trim() : "";
                bool done = VillageQuestService.IsStageDone(i + 1);
                bool intro = VillageQuestService.IsIntroduced(i + 1);
                bool current = VillageQuestService.Stage == i + 1;
                VillageQuestService.RequirementsMet(i + 1, out _, out bool ready);
                if (done)
                {
                    card.status.text = "已完成";
                    card.status.color = new Color(0.56f, 0.76f, 0.50f);
                    card.name.color = Palette.ParchmentLight;
                }
                else if (current && ready)
                {
                    card.status.text = "可回报阿禾";
                    card.status.color = Palette.GoldLight;
                    card.name.color = Palette.ParchmentLight;
                }
                else if (current)
                {
                    card.status.text = intro ? "进行中" : "待开启";
                    card.status.color = Palette.GoldLight;
                    card.name.color = Palette.ParchmentLight;
                }
                else
                {
                    card.status.text = "未开启";
                    card.status.color = Palette.WithAlpha(Palette.ParchmentLight, 0.5f);
                    card.name.color = Palette.WithAlpha(Palette.ParchmentLight, 0.55f);
                }
                if (card.introBtn != null) card.introBtn.gameObject.SetActive(intro);
                if (card.outroBtn != null) card.outroBtn.gameObject.SetActive(done);
            }

            if (chapterHint != null)
            {
                int st = VillageQuestService.Stage;
                var cur = VillageQuestService.Info(st);
                if (cur != null) chapterHint.text = "<color=#E8C060>当前目标</color>　" + cur.title + "\n" + cur.objective;
                else chapterHint.text = "南山卷线索已了，村中事务与手札回看随时可翻。";
            }

            for (int n = 0; n < heRows.Length; n++)
            {
                var row = heRows[n];
                if (row == null || row.btn == null) continue;
                string nm = VillagerService.Get(n).name;
                int seen = HeartEventService.SeenCount(n);
                bool can = seen > 0;
                row.btn.interactable = can;
                row.label.text = can
                    ? nm + "　已看 " + seen + " / " + HeartEventService.StagesPerNpc + "　·　点击回看最近一段"
                    : nm + "　尚未看过心事件（好感 2 / 4 / 6 / 8 心触发）";
                row.label.color = can ? Palette.ParchmentLight : Palette.WithAlpha(Palette.ParchmentLight, 0.42f);
            }
        }
    }
}
