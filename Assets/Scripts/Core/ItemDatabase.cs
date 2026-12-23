using System.Collections.Generic;
using UnityEngine;

namespace Shanhai
{
    /// <summary>
    /// 物品总表（ScriptableObject）。资源路径：Resources/Data/ItemDatabase。
    /// 2.1 起共 140 件（截止当前版本全部可得）：工具 / 材料 / 矿物 / 采集 / 种子与作物 / 渔获 / 料理 / 古物 / 任务物品。
    /// 运行时通过 ItemDatabase.Get() 读取；资源缺失时回退到代码内默认表。
    /// 物品编号可带后缀：|1 / |2 表示银星 / 金星品质（A2），#n 表示独立木箱实例（D3）。
    /// </summary>
    public class ItemDatabase : ScriptableObject
    {
        public List<ItemDef> items = new List<ItemDef>();

        static ItemDatabase cached;
        static Dictionary<string, ItemDef> lookup;

        public static ItemDatabase Get()
        {
            if (cached != null) return cached;
            cached = Resources.Load<ItemDatabase>("Data/ItemDatabase");
            if (cached == null || cached.items == null || cached.items.Count == 0)
                cached = BuildDefault();
            lookup = null;
            return cached;
        }

        /// <summary>去掉品质 / 实例后缀后的基础编号（CRP_RADISH|2 → CRP_RADISH；CRAFT_CHEST#3 → CRAFT_CHEST）。</summary>
        public static string BaseId(string id)
        {
            if (string.IsNullOrEmpty(id)) return id;
            int i = id.IndexOfAny(SuffixChars);
            return i < 0 ? id : id.Substring(0, i);
        }
        public static readonly char[] SuffixChars = { '|', '#' };

        /// <summary>品质星级：0 普通 / 1 银星 / 2 金星。</summary>
        public static int QualityOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return 0;
            int i = id.IndexOf('|');
            if (i < 0 || i + 1 >= id.Length) return 0;
            int q;
            return int.TryParse(id.Substring(i + 1), out q) ? Mathf.Clamp(q, 0, 2) : 0;
        }

        public static string WithQuality(string baseId, int quality)
            => quality <= 0 ? baseId : baseId + "|" + Mathf.Clamp(quality, 0, 2);

        public static string QualityWord(int quality) => quality >= 2 ? "金星" : quality == 1 ? "银星" : "";

        /// <summary>带品质前缀的显示名：银星·萝卜 / 金星·萝卜。</summary>
        public static string FullName(string id)
        {
            var def = Find(id);
            if (def == null) return id;
            string n = DisplayName(def);
            int q = QualityOf(id);
            if (q == 1) return "银星·" + n;
            if (q == 2) return "金星·" + n;
            return n;
        }

        public static ItemDef Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            id = BaseId(id);
            var db = Get();
            if (lookup == null)
            {
                lookup = new Dictionary<string, ItemDef>();
                foreach (var it in db.items)
                    if (it != null && !string.IsNullOrEmpty(it.id)) lookup[it.id] = it;
            }
            return lookup.TryGetValue(id, out var def) ? def : null;
        }

        public static void ClearCache()
        {
            cached = null;
            lookup = null;
        }

        /// <summary>界面上显示的名字：斧、镐按当前等级显示为 木斧 / 铜斧 / 铁斧 / 玉斧 等。</summary>
        public static string DisplayName(ItemDef def)
        {
            if (def == null) return "";
            if (def.id == "TOOL_AXE") return PlayerStats.ToolName(ToolKind.Axe);
            if (def.id == "TOOL_PICK") return PlayerStats.ToolName(ToolKind.Pick);
            return def.name;
        }

        public static string DisplayName(string id) => DisplayName(Find(id));

        // ------------------------------------------------------------ 默认表
        static void Add(List<ItemDef> l, string id, string name, ItemCategory cat, int price, int stack,
            ItemPhase phase, string sell, int energy, bool full, string desc, bool edible = false)
        {
            l.Add(new ItemDef
            {
                id = id, name = name, category = cat, price = price, maxStack = stack,
                phase = phase, sellTags = sell ?? "", energyRestore = energy, fullRestore = full,
                usable = energy > 0 || full || edible,
                canBringOut = cat != ItemCategory.Quest,
                desc = desc
            });
        }

        public static ItemDatabase BuildDefault()
        {
            var db = CreateInstance<ItemDatabase>();
            var l = db.items;
            const ItemCategory T = ItemCategory.Tool, W = ItemCategory.Weapon, M = ItemCategory.Material,
                N = ItemCategory.Mineral, F = ItemCategory.Forage, S = ItemCategory.Seed, C = ItemCategory.Crop,
                H = ItemCategory.Fish, K = ItemCategory.Consumable, D = ItemCategory.Dish, Q = ItemCategory.Curio,
                X = ItemCategory.Quest;
            const ItemPhase cur = ItemPhase.Current, farm = ItemPhase.Farming, fish = ItemPhase.Fishing,
                kit = ItemPhase.Kitchen, bat = ItemPhase.Combat, side = ItemPhase.SideQuest;

            // ---------------- 工具与武器（10）
            Add(l, "TOOL_AXE", "斧（木/铜/铁/玉）", T, 0, 1, cur, "", 0, false, "砍伐树木、迷谷树、大木桩与竹子；可在临川铁匠铺升级。");
            Add(l, "TOOL_PICK", "镐（木/铜/铁/玉）", T, 0, 1, cur, "", 0, false, "敲碎岩石与大岩石，采集矿石与玉璞；可在临川铁匠铺升级。");
            Add(l, "TOOL_SCYTHE", "镰刀", T, 0, 1, cur, "", 0, false, "割除杂草与蕨丛，获得纤维与少量采集物。");
            Add(l, "TOOL_HOE", "锄头", T, 0, 1, farm, "", 0, false, "把农田里的空地翻松，才能播种。每次耗体力 2 点。");
            Add(l, "TOOL_CAN", "水壶", T, 0, 1, farm, "", 0, false, "给播了种的田块浇水。当天浇过水，休息后作物才会长大。每次耗体力 2 点。");
            Add(l, "TOOL_ROD", "鱼竿", T, 0, 1, fish, "", 0, false, "钓鱼用的竿子。在池塘、水泽、溪流边的钓点按 F 垂钓（每次耗体力 2 点）；不同季节、天气与地点出没的鱼不同。");
            Add(l, "WEAPON_SWORD", "桃木剑", W, 0, 1, bat, "", 0, false, "辟邪的桃木剑，轻巧顺手。矿洞里手持按 F / 空格 / 鼠标左键自由挥击，伤害 4；可在临川铁匠铺换更好的武器。");
            Add(l, "WEAPON_COPPER_SWORD", "赤铜剑", W, 0, 1, bat, "", 0, false, "赤铜锻打的短剑。矿洞里自由挥击，伤害 7。");
            Add(l, "WEAPON_IRON_SWORD", "玄铁剑", W, 0, 1, bat, "", 0, false, "玄铁沉剑。矿洞里自由挥击，伤害 11。");
            Add(l, "WEAPON_JADE_SWORD", "白玉剑", W, 0, 1, bat, "", 0, false, "白玉为锋的剑。矿洞里自由挥击，伤害 16。");

            // ---------------- 基础材料（13）
            Add(l, "MAT_WOOD", "木头", M, 2, 999, cur, "woodshop:1.0", 0, false, "砍伐普通树得到的木料，建材与工具升级的基础。");
            Add(l, "MAT_STONE", "石块", M, 2, 999, cur, "woodshop:1.0", 0, false, "敲碎岩石得到的石料。");
            Add(l, "MAT_FIBER", "纤维", M, 1, 999, cur, "woodshop:1.0", 0, false, "割除杂草得到的植物纤维。");
            Add(l, "MAT_SAP", "树液", M, 2, 999, cur, "woodshop:1.0", 0, false, "砍树时偶尔渗出的树液。");
            Add(l, "MAT_HARDWOOD", "铁木", M, 15, 999, cur, "woodshop:1.0", 0, false, "砍伐大木桩与倒木得到的硬木。");
            Add(l, "MAT_BAMBOO", "青竹", M, 4, 999, cur, "woodshop:1.0", 0, false, "砍伐竹林得到的青竹。");
            Add(l, "MAT_QINGTAN", "青檀木", M, 6, 999, cur, "woodshop:1.0", 0, false, "书中山林特有的青檀木，敲之有声。");
            Add(l, "MAT_SONGZHI", "松脂", M, 3, 999, cur, "woodshop:1.0", 0, false, "书内松树流出的松脂。");
            Add(l, "MAT_MIGU_WOOD", "迷谷木", M, 12, 999, cur, "woodshop:1.0,curio:1.0", 0, false, "迷谷树之木，佩之不迷。");
            Add(l, "MAT_YPEI", "育沛", M, 45, 999, cur, "curio:1.0,herb:0.8", 0, false, "《南山经》：丽麂之水多育沛，佩之无瘕疾。可出售、送礼或食用：食用后下一场战斗开局驱散全部负面状态，并获得 8 点护盾。", true);
            Add(l, "MAT_CASSIA", "桂枝", M, 12, 999, cur, "woodshop:1.0,herb:0.8", 0, false, "招摇之山多桂。桂枝辛烈，可入药可作料；可出售、送礼或食用：食用后下一场战斗获得「奋气」，攻击 +2（2 回合）。", true);
            Add(l, "MAT_GUANYU", "灌灌羽", M, 18, 999, cur, "curio:1.0", 0, false, "《南山经》：灌灌之鸟状如鸠，其音如呵，佩之不惑。可出售、送礼或食用：食用后下一场战斗获得「不惑」，命中 +30%、可破闪避、免疫目盲（2 回合）。", true);
            Add(l, "MAT_YANMU", "棪木", M, 10, 999, cur, "woodshop:1.0", 0, false, "《南山经》：堂庭之山多棪木。果实似柰而赤，可食；木料木工坊按价收购。");
            Add(l, "MAT_QINGQIU_STONE", "青丘石", M, 5, 999, cur, "woodshop:1.0", 0, false, "青丘山特有的青石。");
            Add(l, "MAT_YUGAO", "玉膏", M, 80, 999, cur, "curio:1.0,herb:1.0", 0, false, "《山海经》所载玉膏，温润如脂。");
            Add(l, "MAT_SPIRIT", "山精", M, 45, 999, bat, "", 0, false, "山野精灵凝结之物，战胜山精后所得。");
            Add(l, "MAT_INK_ESSENCE", "墨精", M, 60, 999, bat, "", 0, false, "蚀影溃散后留下的墨核，战胜墨精后所得。");

            // ---------------- 异兽掉落（v0.3）
            Add(l, "CONS_XINGXINGGUO", "狌狌果", K, 18, 99, cur, "herb:1.0,tavern:1.0", 25, false, "狌狌攀枝采来的野果，酸甜多汁，食用恢复 25 气血与体力。");
            Add(l, "CONS_BAIYUTAO", "白玉桃", K, 60, 99, cur, "herb:1.0,tavern:1.0", 35, false, "白猿栖于堂庭，性喜食桃。此桃莹白如玉，食用恢复 35 气血与体力。");
            Add(l, "MAT_LUSHU_MANE", "鹿蜀鬃", M, 40, 999, cur, "curio:1.0", 0, false, "鹿蜀颈间的一缕鬃毛，赤白相间，光泽如焰。");
            Add(l, "MAT_XUANGUI_SHELL", "旋龟甲", M, 45, 999, cur, "curio:1.0,herb:0.8", 0, false, "旋龟蜕下的甲片，纹如龟裂，叩之清越。");
            Add(l, "MAT_FOX_TAIL", "九尾狐灵尾", M, 200, 999, bat, "curio:1.0", 0, false, "九尾狐的一缕灵尾，莹莹生光。可出售、送礼，或留作他用。");

            // ---------------- 矿石与宝石（15）
            Add(l, "MIN_COPPER", "赤铜矿", N, 5, 999, cur, "smith:1.0", 0, false, "暗红带锈的铜矿石，可熔炼成赤铜锭。");
            Add(l, "MIN_IRON", "玄铁矿", N, 12, 999, cur, "smith:1.0", 0, false, "沉重的黑灰色铁矿，可熔炼成玄铁锭。");
            Add(l, "MIN_COAL", "石涅", N, 8, 999, cur, "smith:1.0", 0, false, "《山海经》所载石涅，即煤。");
            Add(l, "MIN_QUARTZ", "石英", N, 25, 999, cur, "smith:1.0,curio:1.0", 0, false, "透亮的石英，可熔炼白玉锭。");
            Add(l, "MIN_GOLD", "金砂", N, 45, 999, cur, "smith:1.0,curio:1.0", 0, false, "溪砂里淘出的金屑。");
            Add(l, "MIN_WHITE_JADE", "白玉", N, 120, 999, cur, "smith:1.0,curio:1.0", 0, false, "温润的白玉原石。");
            Add(l, "MIN_CINNABAR", "丹砂", N, 30, 999, cur, "smith:1.0,herb:1.0", 0, false, "朱红色的丹砂，可入药。");
            Add(l, "MIN_AZURITE", "青雘", N, 22, 999, cur, "smith:1.0,curio:1.0,herb:1.0", 0, false, "《山海经》里常作颜料与药引的青雘。");
            Add(l, "MIN_MICA", "云母", N, 35, 999, cur, "smith:1.0,curio:1.0", 0, false, "层层可剥的云母片。");
            Add(l, "MIN_CHALCEDONY", "玉髓", N, 60, 999, cur, "smith:1.0,curio:1.0", 0, false, "半透的玉髓。");
            Add(l, "MIN_GEODE", "玉璞", N, 50, 999, cur, "smith:1.0,curio:1.0", 0, false, "未切开的璞玉，可在铁匠铺或博古斋花 30 文切开。");
            Add(l, "MIN_COPPER_BAR", "赤铜锭", N, 60, 999, cur, "smith:1.0", 0, false, "赤铜矿熔炼而成，升级铜工具的材料。");
            Add(l, "MIN_IRON_BAR", "玄铁锭", N, 150, 999, cur, "smith:1.0", 0, false, "玄铁矿熔炼而成，升级铁工具的材料。");
            Add(l, "MIN_JADE_BAR", "白玉锭", N, 700, 999, cur, "smith:1.0", 0, false, "白玉与石英熔炼而成，升级玉工具的材料。");
            Add(l, "MIN_FIVE_JADE", "五色玉英", N, 1500, 999, cur, "curio:1.0", 0, false, "传说补天所余的五色石髓，极罕见。");

            // ---------------- 采集物（17）
            Add(l, "FRG_BERRY", "野莓", F, 15, 999, cur, "tavern:1.0,grocery:0.8", 30, false, "酸甜的野莓，食用恢复 30 气血与体力。");
            Add(l, "FRG_DANDELION", "蒲公英", F, 8, 999, cur, "herb:1.0", 0, false, "随处可见的药材。");
            Add(l, "FRG_PLANTIAN", "车前草", F, 6, 999, cur, "herb:1.0", 0, false, "路边的草药。");
            Add(l, "FRG_MUSHROOM_B", "褐蕈", F, 12, 999, cur, "tavern:1.0,herb:1.0,grocery:0.8", 15, false, "林下褐蕈，食用恢复 15 气血与体力。");
            Add(l, "FRG_MUSHROOM_R", "赤伞蕈", F, 18, 999, cur, "herb:1.0", 0, false, "色艳而有微毒，只作药材。");
            Add(l, "FRG_SHOOT", "竹笋", F, 14, 999, cur, "tavern:1.0,grocery:0.8", 0, false, "竹林里新冒的嫩笋。");
            Add(l, "FRG_FERN", "蕨菜", F, 10, 999, cur, "tavern:1.0", 0, false, "山间常见的野菜。");
            Add(l, "FRG_LEEK", "野韭", F, 6, 999, cur, "tavern:1.0,grocery:0.8", 0, false, "带着辛香的野韭。");
            Add(l, "FRG_ZHUYU", "祝余草", F, 20, 999, cur, "herb:1.0,tavern:1.0,curio:1.0", 30, false, "《山海经》载：食之不饥。可出售、送礼或食用：食用立即恢复 30 气血与 30 体力。", true);
            Add(l, "FRG_MIGU", "迷谷枝", F, 28, 999, cur, "curio:1.0,tavern:1.0", 20, false, "迷谷树的花枝，佩之不迷。可出售、送礼或食用：食用恢复 20 气血与体力，并使下一场战斗获得「不迷」（命中 +30%、可破闪避，2 回合）。", true);
            Add(l, "FRG_SHATANG", "沙棠果", F, 26, 999, cur, "tavern:1.0", 40, false, "《山海经》载：食之使人不溺。食用恢复 40 气血与体力。");
            Add(l, "FRG_PINCAO", "薲草", F, 35, 999, cur, "herb:1.0,tavern:1.0", 60, false, "青丘林稀有的薲草，食用恢复 60 气血与体力。");
            Add(l, "FRG_XUNCAO", "荀草", F, 40, 999, cur, "herb:1.0", 0, false, "《山海经》载：服之美人色。回春堂高价收购。");
            Add(l, "FRG_RED_ZHII", "赤芝", F, 55, 999, cur, "herb:1.0", 0, false, "古树空地边长出的赤芝，回春堂收购。");
            Add(l, "FRG_WHITE_ZHII", "白芝", F, 45, 999, cur, "herb:1.0", 0, false, "罕见白芝，药材。");
            Add(l, "FRG_YAOCAO", "瑶草", F, 50, 999, cur, "curio:1.0,herb:1.0", 0, false, "《山海经》载：服之媚于人。");
            Add(l, "FRG_ZHUCAO", "朱草", F, 80, 999, cur, "curio:1.0,herb:1.0", 0, false, "遗迹石缝里极罕见的朱草，博古斋高价收购。");

            // ---------------- 种子与作物（28，预留·耕种）
            SeedPair(l, "RADISH", "萝卜", 20, 35, "tavern:1.0", "萝卜种子", "萝卜", 60);
            SeedPair(l, "POTATO", "土豆", 30, 50, "tavern:1.0", "土豆种子", "土豆", 90);
            SeedPair(l, "GREENS", "青菜", 25, 30, "tavern:1.0", "青菜种子", "青菜", 75);
            SeedPair(l, "CORN", "玉米", 60, 90, "tavern:1.0", "玉米种子", "玉米", 180);
            SeedPair(l, "TOMATO", "番茄", 40, 70, "tavern:1.0", "番茄种子", "番茄", 120);
            SeedPair(l, "PUMPKIN", "南瓜", 50, 110, "tavern:1.0", "南瓜种子", "南瓜", 150);
            SeedPair(l, "STRAWBERRY", "草莓", 80, 130, "tavern:1.0", "草莓种子", "草莓", 240);
            SeedPair(l, "WHEAT", "小麦", 40, 60, "tavern:1.0", "小麦种子", "小麦", 120);
            SeedPair(l, "SUNFLOWER", "向日葵", 70, 100, "tavern:1.0", "向日葵种子", "向日葵", 210);
            SeedPair(l, "BLUEBERRY", "蓝莓", 90, 150, "tavern:1.0", "蓝莓种子", "蓝莓", 270);
            Add(l, "SD_ZHUYU", "祝余灵种", S, 80, 999, farm, "", 0, false, "博古斋回流柜出售的灵种，可在灵田种出灵祝余（春季，5 日成熟）。");
            Add(l, "CRP_ZHUYU", "灵祝余", C, 150, 999, farm, "tavern:1.0,curio:1.0", 0, false, "由祝余灵种种出的灵祝余（春季 5 日成熟），可出售、送礼或入菜。");
            Add(l, "SD_YAO", "瑶草灵种", S, 120, 999, farm, "", 0, false, "博古斋回流柜出售的灵种，可种出瑶草（夏季，6 日成熟）。");
            Add(l, "CRP_YAOCAO", "灵瑶草", C, 240, 999, farm, "curio:1.0,herb:1.0", 0, false, "由瑶草灵种种出的灵瑶草（夏季 6 日成熟），可出售或送礼。");
            Add(l, "SD_ZHU", "朱草灵种", S, 180, 999, farm, "", 0, false, "博古斋回流柜出售的灵种，可种出朱草（秋季，7 日成熟）。");
            Add(l, "CRP_ZHUCAO", "灵朱草", C, 350, 999, farm, "curio:1.0", 0, false, "由朱草灵种种出的灵朱草（秋季 7 日成熟），可出售或送礼。");
            Add(l, "SD_SHATANG", "沙棠灵种", S, 100, 999, farm, "", 0, false, "博古斋回流柜出售的灵种，可种出沙棠（春夏，5 日成熟）。");
            Add(l, "CRP_SHATANG", "灵沙棠", C, 200, 999, farm, "tavern:1.0", 0, false, "由沙棠灵种种出的灵沙棠（春夏 5 日成熟），可出售或送礼。");

            // ---------------- 渔获（11，预留·钓鱼）
            Add(l, "FSH_CRUCIAN", "鲫鱼", H, 12, 999, fish, "tavern:1.0", 0, false, "农场池塘常见的鲫鱼。");
            Add(l, "FSH_CARP", "鲤鱼", H, 20, 999, fish, "tavern:1.0", 0, false, "池塘里的鲤鱼。");
            Add(l, "FSH_GRASS", "草鱼", H, 28, 999, fish, "tavern:1.0", 0, false, "个大的草鱼。");
            Add(l, "FSH_SHRIMP", "河虾", H, 30, 999, fish, "tavern:1.0", 0, false, "鲜活河虾。");
            Add(l, "FSH_CRAB", "河蟹", H, 45, 999, fish, "tavern:1.0", 0, false, "秋天最肥的河蟹。");
            Add(l, "FSH_WENYAO", "文鳐鱼", H, 180, 999, fish, "tavern:1.0,curio:1.0", 0, false, "《山海经》载：食之已狂。青丘林溪流中的传说鱼。");
            Add(l, "FSH_CHIRU", "赤鱬", H, 120, 999, fish, "tavern:1.0,herb:1.0", 0, false, "《山海经》载：食之不疥。");
            Add(l, "FSH_LU", "鯥鱼", H, 90, 999, fish, "tavern:1.0,herb:1.0", 0, false, "《山海经》载：食之无肿疾。");
            Add(l, "FSH_HELUO", "何罗鱼", H, 70, 999, fish, "tavern:1.0,herb:1.0", 0, false, "《山海经》载：食之已痈。");
            Add(l, "FSH_ZHEN", "箴鱼", H, 55, 999, fish, "tavern:1.0,herb:1.0", 0, false, "《山海经》载：食之无疫。");
            Add(l, "FSH_HUA", "滑鱼", H, 48, 999, fish, "tavern:1.0", 0, false, "《山海经》载：食之已疣。");

            // ---------------- 消耗品与料理（13）
            Add(l, "CONS_BREAD", "麦饼", K, 30, 99, cur, "tavern:1.0", 40, false, "干粮麦饼，食用恢复 40 气血与体力。");
            Add(l, "CONS_SPRING", "山泉", K, 10, 99, cur, "tavern:1.0", 15, false, "清冽山泉，饮用恢复 15 气血与体力。");
            Add(l, "CONS_PINCHA", "薲草茶", K, 120, 99, cur, "tavern:1.0", 80, false, "薲草煎的茶，饮用恢复 80 气血与体力。");
            Add(l, "CONS_CHIZHI", "赤芝露", K, 180, 99, cur, "herb:1.0", 120, false, "回春堂熬制的赤芝露，饮用恢复 120 气血与体力。");
            Add(l, "CONS_HUANSHEN", "还神散", K, 250, 99, cur, "herb:1.0", 0, true, "回春堂的秘制药散，服用后气血与体力回满。");
            Add(l, "FD_ZHOU", "祝余粥", D, 60, 99, kit, "tavern:1.0", 80, false, "祝余草熬的粥，食用恢复 80 气血与体力。附「轻身」：半天内体力消耗 -1。");
            Add(l, "FD_GAO", "迷谷糕", D, 70, 99, kit, "tavern:1.0", 70, false, "迷谷枝做的甜糕，食用恢复 70 气血与体力。附「采运」：半天内采集与挖矿掉落几率提升。");
            Add(l, "FD_TANG", "沙棠甜汤", D, 65, 99, cur, "tavern:1.0", 75, false, "沙棠果与野莓煮的甜汤，食用恢复 75 气血与体力。");
            Add(l, "FD_SOUP", "赤芝山菌汤", D, 110, 99, kit, "tavern:1.0", 130, false, "赤芝与山菌炖的汤，食用恢复 130 气血与体力。附「益气」：半天内体力上限 +20。");
            Add(l, "FD_STEW", "薲草炖鲫", D, 100, 99, kit, "tavern:1.0", 120, false, "薲草炖鲫鱼，食用恢复 120 气血与体力。附「巧手」：半天内工具威力 +1。");
            Add(l, "FD_SASHIMI", "文鳐鱼脍", D, 260, 99, kit, "tavern:1.0,curio:1.0", 200, false, "文鳐鱼脍，传说食之已狂；食用恢复 200 气血与体力。附「疾行」：半天内移速 +15%。");
            Add(l, "FD_FERN", "笋炒蕨菜", D, 55, 99, cur, "tavern:1.0", 60, false, "山野家常小炒，食用恢复 60 气血与体力。");
            Add(l, "FD_PIE", "野莓酥", D, 45, 99, cur, "tavern:1.0", 50, false, "野莓馅的小酥饼，食用恢复 50 气血与体力。附「手稳」：半天内钓鱼判定区 +25%。");

            // ---------------- 山海古物与奇物（16）
            Add(l, "CURI_PAGE", "山海残页", Q, 80, 1, cur, "curio:1.0", 0, false, "不知是哪一卷散落的残页。");
            Add(l, "CURI_XUN", "陶埙", Q, 100, 1, cur, "curio:1.0", 0, false, "远古陶埙，尚能吹出呜咽之声。");
            Add(l, "CURI_DING", "青铜小鼎", Q, 160, 1, cur, "curio:1.0", 0, false, "三足青铜小鼎，绿锈斑驳。");
            Add(l, "CURI_JIA", "鸟篆卜甲", Q, 140, 1, cur, "curio:1.0", 0, false, "刻着鸟篆的龟甲。");
            Add(l, "CURI_BI", "古玉璧", Q, 260, 1, cur, "curio:1.0", 0, false, "苍青的圆形古玉璧。");
            Add(l, "CURI_RUB", "青丘图腾拓片", Q, 180, 1, cur, "curio:1.0", 0, false, "从石上拓下的九尾狐图腾。");
            Add(l, "CURI_CHESS", "墨玉棋子", Q, 120, 1, cur, "curio:1.0", 0, false, "不知遗落多久的一枚墨玉棋。");
            Add(l, "CURI_DRUM", "石鼓残片", Q, 90, 1, cur, "curio:1.0", 0, false, "刻有铭文的石鼓残片。");
            Add(l, "CURI_BAMBOO", "竹简残卷", Q, 110, 1, cur, "curio:1.0", 0, false, "编绳已朽的竹简残卷。");
            Add(l, "CURI_ZONG", "玉琮", Q, 320, 1, cur, "curio:1.0", 0, false, "外方内圆的古玉琮。");
            Add(l, "CURI_PENDANT", "龙纹玉佩", Q, 450, 1, cur, "curio:1.0", 0, false, "雕着蟠龙的玉佩，价值不菲。");
            Add(l, "CURI_TALLY", "录师旧签", Q, 60, 1, cur, "curio:1.0", 0, false, "上一代录师留下的旧木签。");
            Add(l, "CURI_BONE", "异兽骨雕", Q, 220, 1, cur, "curio:1.0", 0, false, "以异兽之骨雕成的小件。");
            Add(l, "CURI_BELL", "巫祝铜铃", Q, 280, 1, cur, "curio:1.0", 0, false, "巫祝祭祀用的铜铃。");
            Add(l, "CURI_BRUSH", "青丘狐毫笔", Q, 300, 1, cur, "curio:1.0", 0, false, "笔毫泛着青丘灵气的古笔。");
            Add(l, "CURI_MIRROR", "照影铜镜", Q, 380, 1, cur, "curio:1.0", 0, false, "镜面隐约映出不属于此世的影子。");

            // ---------------- 任务与特殊物品（10）
            Add(l, "QST_BOOKMARK", "书灵信物·云笺", X, 0, 1, cur, "", 0, false, "云笺赠予的信物，一片会发光的笺纸。");
            Add(l, "QST_WING", "墨蝶残翼", X, 0, 1, cur, "", 0, false, "序章里飘落的一片墨色蝶翼。");
            Add(l, "QST_WELL", "归墟井水", X, 0, 1, side, "", 0, false, "归墟古井里的一瓶井水（支线）。");
            Add(l, "QST_FOX", "青丘狐的谢礼", X, 0, 1, side, "", 0, false, "青丘狐赠予的谢礼（支线）。");
            Add(l, "QST_SPIRIT_CORE", "山精核", X, 0, 1, bat, "", 0, false, "山精体内的核心（战斗，预留）。");
            Add(l, "QST_MAP_ZHAOYAO", "残卷·招摇山图", X, 0, 1, cur, "", 0, false, "云笺赠予的残卷，标注着招摇村。");
            Add(l, "QST_MAP_QINGQIU", "残卷·青丘山图", X, 0, 1, cur, "", 0, false, "首次抵达青丘林时获得的残卷。");
            Add(l, "QST_NOTEBOOK", "录师手札", X, 0, 1, cur, "", 0, false, "归庐书桌上留下的手札，记着录师的规矩。");
            Add(l, "QST_HOME_KEY", "归庐钥匙", X, 0, 1, cur, "", 0, false, "归庐老宅的黄铜钥匙。");
            Add(l, "QST_BUS_CARD", "临川公交卡", X, 0, 1, cur, "", 0, false, "往返青禾坳与临川市的公交卡。");
            Add(l, "CRAFT_CHEST", "木箱", M, 0, 1, cur, "", 0, false, "自己打的木箱，每只都有独立的 16 格储物；选中后按空格或右键打开箱笼。");

            // ---------------- v0.4 心事件新物品（15）
            Add(l, "FD_MAIFAN", "田埂麦饭", D, 85, 99, kit, "tavern:1.0", 70, false, "新麦与土豆、野韭同焖的一锅麦饭，阿禾的做法。食用恢复 70 气血与体力。附「轻身」：半天内体力消耗 -1。");
            Add(l, "FD_MIGUTEA", "迷谷引路茶", D, 90, 99, kit, "tavern:1.0,herb:1.0", 45, false, "迷谷花枝入山泉煎成的清茶，守林人的老方子。饮用恢复 45 气血与体力。附「疾行」：半天内移速 +15%。");
            Add(l, "FD_BAMBOO", "山野竹筒饭", D, 95, 99, kit, "tavern:1.0", 65, false, "青竹筒里装新麦与嫩笋焖熟的饭，带着竹香。食用恢复 65 气血与体力。附「采运」：半天内采集与挖矿掉落更多。");
            Add(l, "FD_TAOSU", "白玉桃酥", D, 110, 99, kit, "tavern:1.0,herb:1.0", 70, false, "以白玉桃肉和面烤成的酥点，入口即化。食用恢复 70 气血与体力。附「益气」：半天内体力上限 +20。");
            Add(l, "FD_MOONDEW", "青丘月露", D, 160, 99, kit, "tavern:1.0,curio:1.0", 80, false, "瑶草与沙棠果浸山泉，映着青丘月色的一盏。食用恢复 80 气血与体力。附「巧手」：半天内工具威力 +1。");
            Add(l, "FD_BERRYJELLY", "花圃野莓冻", D, 85, 99, kit, "tavern:1.0", 70, false, "野莓与沙棠果熬成的透亮果冻，阿满的拿手小点。食用恢复 70 气血与体力。附「益气」：半天内体力上限 +20。");
            Add(l, "FD_BOGUTEA", "博古双芝茶", D, 150, 99, kit, "tavern:1.0,herb:1.0", 75, false, "白芝与薲草同煎的茶汤，博古斋待客之饮。饮用恢复 75 气血与体力。附「采运」：半天内采集与挖矿掉落更多。");
            Add(l, "FD_CHIZHITANG", "回春赤芝汤", D, 130, 99, kit, "tavern:1.0,herb:1.0", 80, false, "赤芝与嫩笋煨成的清汤，回春堂的温补方。饮用恢复 80 气血与体力。附「益气」：半天内体力上限 +20。");
            Add(l, "FD_QUANXIAN", "山海全鲜锅", D, 320, 99, kit, "tavern:1.0,curio:1.0", 120, false, "鲫、鲤、河虾与桂枝同沸的一锅全鲜，阿蘅的压轴菜。食用恢复 120 气血与体力。附「手稳」：半天内钓鱼判定区扩大。");
            Add(l, "FD_FRUITTEA", "老街果片茶", D, 80, 99, kit, "tavern:1.0", 60, false, "沙棠果与野莓切片晒干后泡的果茶，老街坊的家常味。饮用恢复 60 气血与体力。附「轻身」：半天内体力消耗 -1。");
            Add(l, "FD_STARDRINK", "星果特饮", D, 110, 99, kit, "tavern:1.0,herb:1.0", 65, false, "狌狌果与山泉调成的酸甜饮子，小满的独门配方。饮用恢复 65 气血与体力。附「疾行」：半天内移速 +15%。");
            Add(l, "FD_GAIWAN", "百果盖碗茶", D, 170, 99, kit, "tavern:1.0", 80, false, "薲草、沙棠、野莓三味配山泉，一盖碗里尝尽山野。饮用恢复 80 气血与体力。附「轻身」：半天内体力消耗 -1。");
            Add(l, "CONS_FRUITDRY", "拾穗果干包", K, 45, 99, cur, "tavern:1.0,grocery:0.8", 35, false, "野莓与沙棠果晒成的随手果干包，耐久存。食用恢复 35 气血与体力。", true);
            Add(l, "CONS_GUARD", "赤铜护心镜", K, 100, 20, cur, "", 0, false, "赤铜镜心嵌松脂，镜背刻着一道护心纹。使用后下一场战斗开局获得 12 点护盾（不叠加）。", true);
            Add(l, "CRAFT_CHEST2", "雕花木箱", M, 0, 1, cur, "", 0, false, "鲁师傅亲手雕的柏木箱，每只都有独立的 24 格储物；选中后按空格或右键打开箱笼。");

            // ---------------- 山海经出处（v0.3：引文 + 山系，进手札·山海经页）
            Mark(l, "FRG_ZHUYU", "《南山经》· 招摇之山", "有草焉，其状如韭而青华，其名曰祝余，食之不饥。");
            Mark(l, "FRG_MIGU", "《南山经》· 招摇之山", "有木焉，其状如榖而黑理，其华四照，其名曰迷榖，佩之不迷。");
            Mark(l, "MAT_YPEI", "《南山经》· 招摇之山", "丽麂之水出焉，而西流注于海，其中多育沛，佩之无瘕疾。");
            Mark(l, "MAT_CASSIA", "《南山经》· 招摇之山", "招摇之山，临于西海之上，多桂。");
            Mark(l, "CONS_XINGXINGGUO", "《南山经》· 招摇之山", "有兽焉，其状如禺而白耳，伏行人走，其名曰狌狌，食之善走。");
            Mark(l, "CONS_BAIYUTAO", "《南山经》· 堂庭之山", "又东三百里，曰堂庭之山，多棪木，多白猿，多水玉，多黄金。");
            Mark(l, "MAT_GUANYU", "《南山经》· 青丘之山", "有鸟焉，其状如鸠，其音若呵，名曰灌灌，佩之不惑。");
            Mark(l, "FSH_CHIRU", "《南山经》· 青丘之山", "英水出焉，南流注于即翼之泽。其中多赤鱬，其状如鱼而人面，其音如鸳鸯，食之不疥。");
            Mark(l, "MIN_AZURITE", "《南山经》· 青丘之山", "青丘之山，其阳多玉，其阴多青雘。");
            Mark(l, "CURI_BRUSH", "《南山经》· 青丘之山", "有兽焉，其状如狐而九尾，其音如婴儿，能食人，食者不蛊。");
            Mark(l, "MAT_FOX_TAIL", "《南山经》· 青丘之山", "有兽焉，其状如狐而九尾，其音如婴儿，能食人，食者不蛊。");
            Mark(l, "MAT_YANMU", "《南山经》· 堂庭之山", "又东三百里，曰堂庭之山，多棪木，多白猿，多水玉，多黄金。");
            Mark(l, "MAT_LUSHU_MANE", "《南山经》· 杻阳之山", "有兽焉，其状如马而白首，其文如虎而赤尾，其音如谣，其名曰鹿蜀，佩之宜子孙。");
            Mark(l, "MAT_XUANGUI_SHELL", "《南山经》· 杻阳之山", "怪水出焉，而东流注于宪翼之水。其中多玄龟，其状如龟而鸟首虺尾，其名曰旋龟，其音如判木，佩之不聋。");
            Mark(l, "MAT_SPIRIT", "《山海经录》· 山野", "山有灵，木有魂。山精者，山之精气所结。");
            Mark(l, "MAT_INK_ESSENCE", "《山海经录》· 书外之物", "蚀影者，自墨中来。墨之所蚀，字迹无存。");
            Mark(l, "FD_MIGUTEA", "《南山经》· 招摇之山", "有木焉，其状如榖而黑理，其华四照，其名曰迷榖，佩之不迷。");
            Mark(l, "FD_MOONDEW", "《南山经》· 青丘之山", "有兽焉，其状如狐而九尾，其音如婴儿，能食人，食者不蛊。");
            Mark(l, "FD_STARDRINK", "《南山经》· 招摇之山", "有兽焉，其状如禺而白耳，伏行人走，其名曰狌狌，食之善走。");
            Mark(l, "FD_TAOSU", "《南山经》· 堂庭之山", "又东三百里，曰堂庭之山，多棪木，多白猿，多水玉，多黄金。");

            // ---------------- v0.5 农事 / 钓鱼 / 归庐升级 / 祭典（16）
            Add(l, "FERT_BASIC", "基础肥", M, 20, 999, farm, "", 0, false, "施在翻好的田块上：收获时提升品质（升一星）的概率 +10%；可制作。");
            Add(l, "FERT_GOOD", "优质肥", M, 45, 999, farm, "", 0, false, "施在翻好的田块上：收获时提升品质（升一星）的概率 +25%；可制作。");
            Add(l, "FERT_FAST", "速生肥", M, 35, 999, farm, "", 0, false, "施在翻好的田块上：作物下次浇水生长时额外长 1 天（肥料随即耗尽）；可制作。");
            Add(l, "SPRINKLER_1", "初级洒水器", M, 120, 99, farm, "", 0, false, "放在农田里（选中后对田块按 F）：每天清晨自动浇灌十字四格；可制作。");
            Add(l, "SPRINKLER_2", "优质洒水器", M, 420, 99, farm, "", 0, false, "放在农田里：每天清晨自动浇灌周围 3×3 九格；可制作。");
            Add(l, "SPRINKLER_3", "灵泉洒水器", M, 1200, 99, farm, "", 0, false, "放在农田里：每天清晨自动浇灌周围 5×5 二十五格；可制作。");
            Add(l, "SCARECROW", "稻草人", M, 60, 99, farm, "", 0, false, "放在农田里：8 格范围内的作物长得更好（品质提升概率 +10%）；可制作。");
            Add(l, "BAIT", "鱼饵", M, 8, 999, fish, "grocery:0.6", 0, false, "垂钓时自动消耗 1 份：更容易遇到稀有的鱼，钓起时还有机会附赠古物。");
            Add(l, "GREENHOUSE", "温室棚架", M, 0, 9, farm, "", 0, false, "在杂货铺买来后在背包里使用：在青禾农场搭起温室，此后种庄稼不受季节限制。", true);
            Add(l, "BED_UPGRADE", "归庐·软榻", M, 0, 9, farm, "", 0, false, "在背包里使用：给归庐换上软榻，此后每次睡醒体力上限 +10。", true);
            Add(l, "KITCHEN_UPGRADE", "归庐·大灶", M, 0, 9, farm, "", 0, false, "在背包里使用：给归庐灶台扩容，此后烹饪可一次做两份（食材各耗两份）。", true);
            Add(l, "FEST_TICKET", "临川祭券", M, 30, 999, side, "curio:0.5", 0, false, "祭典小游戏赢来的兑换券，可在祭典限定兑换处换购限定物品（每季每种限兑 1 次）。");

            return db;
        }

        static void Mark(List<ItemDef> l, string id, string source, string quote)
        {
            var def = l.Find(x => x.id == id);
            if (def == null) return;
            def.shanhaiSource = source;
            def.shanhaiQuote = quote;
        }

        static void SeedPair(List<ItemDef> l, string key, string cropName, int seedPrice, int cropPrice, string sell,
            string seedName, string cname, int shopPrice)
        {
            Add(l, "SD_" + key, seedName, ItemCategory.Seed, seedPrice, 999, ItemPhase.Farming, "", 0, false,
                "拾穗杂货有售（" + shopPrice + " 文）。种在翻松的田块里，当天浇水后再休息才会生长，成熟天数因作物而异，可收" + cropName + "。");
            Add(l, "CRP_" + key, cname, ItemCategory.Crop, cropPrice, 999, ItemPhase.Farming, sell, 0, false,
                "田里收获的" + cropName + "，可出售或拿去制作料理。");
        }
    }
}
