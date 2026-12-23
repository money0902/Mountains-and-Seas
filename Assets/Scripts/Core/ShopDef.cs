using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shanhai
{
    public enum ShopFacility
    {
        Backpack,       // 背包扩容
        ToolUpgrade,    // 工具升级
        Smelt,          // 矿石熔炼
        CrackGeode      // 切开玉璞
    }

    [Serializable]
    public class ShopGoods
    {
        public string itemId;
        public int price;
        public bool limitedOne;   // 回流柜：每件限购 1 件
    }

    /// <summary>店铺定义（ScriptableObject）。资源路径：Resources/Data/Shops/&lt;id&gt;。</summary>
    public class ShopDef : ScriptableObject
    {
        public string id;
        public string title;
        public string greeting;
        public List<ShopGoods> goods = new List<ShopGoods>();
        public List<ShopFacility> services = new List<ShopFacility>();
    }

    /// <summary>六家店铺的默认数据与博古斋回流柜的商品池。</summary>
    public static class ShopCatalog
    {
        public static readonly string[] Ids = { "grocery", "smith", "carpenter", "curio", "herb", "tavern" };

        public static string TitleOf(string id)
        {
            switch (id)
            {
                case "grocery": return "拾穗杂货";
                case "smith": return "临川铁匠铺";
                case "carpenter": return "临川木工坊";
                case "curio": return "博古斋";
                case "herb": return "回春堂";
                case "tavern": return "山海食肆";
            }
            return id;
        }

        /// <summary>博古斋回流柜的固定商品池（每次休息后随机抽 3 件）。</summary>
        public static readonly (string id, int price)[] CurioPool =
        {
            ("FRG_MIGU", 90), ("FRG_ZHUYU", 70), ("FRG_YAOCAO", 160), ("FRG_ZHUCAO", 260),
            ("MAT_QINGQIU_STONE", 20), ("MIN_COPPER", 25), ("MAT_QINGTAN", 24),
            ("MIN_GEODE", 160), ("CURI_BRUSH", 420),
            ("SD_ZHUYU", 180), ("SD_YAO", 260), ("SD_ZHU", 360), ("SD_SHATANG", 220),
        };

        static readonly string[] CurioRandomPool =
        {
            "CURI_PAGE", "CURI_XUN", "CURI_DING", "CURI_JIA", "CURI_BI", "CURI_RUB", "CURI_CHESS",
            "CURI_DRUM", "CURI_BAMBOO", "CURI_ZONG", "CURI_PENDANT", "CURI_TALLY", "CURI_BONE",
            "CURI_BELL", "CURI_MIRROR"
        };

        static ShopDef cachedCurio;
        static ShopDef cachedGrocery;

        public static ShopDef Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            var asset = Resources.Load<ShopDef>("Data/Shops/" + id);
            if (asset != null) return asset;
            if (id == "curio") return cachedCurio ?? (cachedCurio = BuildDefault(id));
            if (id == "grocery") return cachedGrocery ?? (cachedGrocery = BuildDefault(id));
            return BuildDefault(id);
        }

        public static void ClearCache()
        {
            cachedCurio = null;
            cachedGrocery = null;
        }

        /// <summary>生成一次回流柜的 3 件商品（不重复，每件限购 1 件）。</summary>
        public static List<ShopGoods> RollCurioStock(System.Random rnd, HashSet<string> exclude = null)
        {
            var stock = new List<ShopGoods>();
            var used = new HashSet<string>();
            if (exclude != null) foreach (var e in exclude) used.Add(e);
            // 从固定池抽 2–3 件
            var pool = new List<(string id, int price)>(CurioPool);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rnd.Next(i + 1);
                var tmp = pool[i]; pool[i] = pool[j]; pool[j] = tmp;
            }
            int fixedCount = 2 + (rnd.NextDouble() < 0.5 ? 1 : 0);
            foreach (var p in pool)
            {
                if (stock.Count >= fixedCount) break;
                if (used.Contains(p.id) || ItemDatabase.Find(p.id) == null) continue;
                stock.Add(new ShopGoods { itemId = p.id, price = p.price, limitedOne = true });
                used.Add(p.id);
            }
            // 剩余位置：随机古物（按基价 ×2）
            var candidates = new List<string>();
            foreach (var cid in CurioRandomPool)
                if (!used.Contains(cid) && ItemDatabase.Find(cid) != null) candidates.Add(cid);
            while (stock.Count < 3 && candidates.Count > 0)
            {
                int k = rnd.Next(candidates.Count);
                string cid = candidates[k];
                candidates.RemoveAt(k);
                var def = ItemDatabase.Find(cid);
                if (def == null) continue;
                stock.Add(new ShopGoods { itemId = cid, price = Mathf.Max(120, def.price * 2), limitedOne = true });
                used.Add(cid);
            }
            return stock;
        }

        public static ShopDef BuildDefault(string id)
        {
            var s = ScriptableObject.CreateInstance<ShopDef>();
            s.id = id;
            s.title = TitleOf(id);
            s.goods = new List<ShopGoods>();
            s.services = new List<ShopFacility>();
            switch (id)
            {
                case "grocery":
                    s.greeting = "柳婶：缺什么尽管拿，记账就免了，概不赊欠。种子在左手边架子上。";
                    Goods(s, "CONS_BREAD", 90); Goods(s, "CONS_SPRING", 30);
                    Goods(s, "SD_RADISH", 60); Goods(s, "SD_POTATO", 90); Goods(s, "SD_GREENS", 75);
                    Goods(s, "SD_CORN", 180); Goods(s, "SD_TOMATO", 120); Goods(s, "SD_PUMPKIN", 150);
                    Goods(s, "SD_STRAWBERRY", 240); Goods(s, "SD_WHEAT", 120); Goods(s, "SD_SUNFLOWER", 210);
                    Goods(s, "SD_BLUEBERRY", 270);
                    Goods(s, "TOOL_ROD", 320);
                    Goods(s, "BAIT", 8); Goods(s, "FERT_BASIC", 30);
                    Goods(s, "GREENHOUSE", 2500);
                    s.services.Add(ShopFacility.Backpack);
                    break;
                case "smith":
                    s.greeting = "铁叔：炉子烧得正旺，矿石、锭子、兵器，都放这儿。下矿记得带把趁手的家伙。";
                    Goods(s, "MIN_COPPER_BAR", 180); Goods(s, "MIN_IRON_BAR", 450);
                    Goods(s, "WEAPON_SWORD", 120); Goods(s, "WEAPON_COPPER_SWORD", 420);
                    Goods(s, "WEAPON_IRON_SWORD", 1100); Goods(s, "WEAPON_JADE_SWORD", 3000);
                    s.services.Add(ShopFacility.ToolUpgrade);
                    s.services.Add(ShopFacility.Smelt);
                    s.services.Add(ShopFacility.CrackGeode);
                    break;
                case "carpenter":
                    s.greeting = "鲁师傅：木头石头青竹，盖房修屋打家具都用得上。";
                    Goods(s, "MAT_WOOD", 6); Goods(s, "MAT_STONE", 6); Goods(s, "MAT_BAMBOO", 12);
                    Goods(s, "MAT_QINGTAN", 18); Goods(s, "MAT_QINGQIU_STONE", 15);
                    Goods(s, "MAT_MIGU_WOOD", 36); Goods(s, "MAT_HARDWOOD", 45);
                    Goods(s, "SCARECROW", 120); Goods(s, "SPRINKLER_1", 260);
                    Goods(s, "BED_UPGRADE", 1200); Goods(s, "KITCHEN_UPGRADE", 1500);
                    break;
                case "curio":
                    s.greeting = "沈先生：总有东西会自己从书页缝里漏出来，你说是不是？";
                    s.services.Add(ShopFacility.CrackGeode);
                    break;
                case "herb":
                    s.greeting = "苏先生：抓药还是调养？山里带的草，我这儿都收。";
                    Goods(s, "CONS_SPRING", 30); Goods(s, "CONS_PINCHA", 300);
                    Goods(s, "CONS_CHIZHI", 480); Goods(s, "CONS_HUANSHEN", 600);
                    break;
                case "tavern":
                    s.greeting = "阿蘅：刚出锅的，趁热吃！从书里带出来的食材，我也照收。";
                    Goods(s, "CONS_BREAD", 90); Goods(s, "FD_PIE", 135); Goods(s, "FD_FERN", 165);
                    Goods(s, "FD_TANG", 195); Goods(s, "CONS_PINCHA", 300);
                    break;
            }
            return s;
        }

        static void Goods(ShopDef s, string itemId, int price)
        {
            s.goods.Add(new ShopGoods { itemId = itemId, price = price, limitedOne = false });
        }
    }
}
