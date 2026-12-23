using System.Collections.Generic;
using UnityEngine;

namespace Shanhai
{
    public class RecipeDef
    {
        public string id;
        public string outId;
        public int outCount = 1;
        public string[] inputIds;
        public int[] inputCounts;
        public string note;
        [Tooltip("为空 = 初始会做；否则需在 8 心事件里学会（旗标 recipe_<id>）。")]
        public string requiresFlag = "";
    }

    /// <summary>制作配方：材料即时扣除，产出直接进背包；背包放不下时不扣材料。</summary>
    public static class CraftingService
    {
        public static readonly RecipeDef[] Recipes =
        {
            new RecipeDef { id = "bread", outId = "CONS_BREAD", outCount = 1,
                inputIds = new[] { "CRP_WHEAT" }, inputCounts = new[] { 2 }, note = "新麦磨粉烙成的麦饼，食用回复 40 气血与体力。" },
            new RecipeDef { id = "sweet_soup", outId = "FD_TANG", outCount = 1,
                inputIds = new[] { "CRP_STRAWBERRY", "CRP_BLUEBERRY" }, inputCounts = new[] { 2, 1 }, note = "莓果同煮的甜汤，食用回复 75 气血与体力。" },
            new RecipeDef { id = "migu_cake", outId = "FD_GAO", outCount = 1,
                inputIds = new[] { "CRP_CORN", "CRP_POTATO" }, inputCounts = new[] { 1, 1 }, note = "玉米与土豆蒸成的软糕，食用回复 70 气血与体力。" },
            new RecipeDef { id = "chest", outId = "CRAFT_CHEST", outCount = 1,
                inputIds = new[] { "MAT_WOOD", "MAT_FIBER" }, inputCounts = new[] { 10, 4 }, note = "每只木箱都有独立的 16 格储物；选中后按空格或右键打开。" },
            new RecipeDef { id = "fruitdry", outId = "CONS_FRUITDRY", outCount = 1, requiresFlag = "recipe_fruitdry",
                inputIds = new[] { "FRG_BERRY", "FRG_SHATANG" }, inputCounts = new[] { 2, 2 }, note = "野莓与沙棠果晒成的果干包，食用回复 35 气血与体力；可食用、可送礼。" },
            new RecipeDef { id = "guard", outId = "CONS_GUARD", outCount = 1, requiresFlag = "recipe_guard",
                inputIds = new[] { "MIN_COPPER_BAR", "MAT_SONGZHI" }, inputCounts = new[] { 2, 1 }, note = "赤铜镜心嵌松脂，佩于身侧。使用后下一场战斗开局获得 12 点护盾。" },
            new RecipeDef { id = "chest2", outId = "CRAFT_CHEST2", outCount = 1, requiresFlag = "recipe_chest2",
                inputIds = new[] { "MAT_HARDWOOD", "MAT_QINGTAN", "MAT_SONGZHI" }, inputCounts = new[] { 4, 4, 2 }, note = "雕花木箱：每只有独立的 24 格储物；选中后按空格或右键打开。" },
            // ---------------- v0.5 农事：肥料 / 洒水器 / 稻草人 ----------------
            new RecipeDef { id = "fert_basic", outId = "FERT_BASIC", outCount = 2,
                inputIds = new[] { "FRG_DANDELION", "MAT_FIBER" }, inputCounts = new[] { 2, 2 }, note = "基础肥：施在田块上，收获时品质升一星的概率 +10%。" },
            new RecipeDef { id = "fert_good", outId = "FERT_GOOD", outCount = 1,
                inputIds = new[] { "FRG_YAOCAO", "FRG_PINCAO", "MAT_FIBER" }, inputCounts = new[] { 1, 1, 3 }, note = "优质肥：施在田块上，收获时品质升一星的概率 +25%。" },
            new RecipeDef { id = "fert_fast", outId = "FERT_FAST", outCount = 1,
                inputIds = new[] { "FRG_MIGU", "MAT_FIBER" }, inputCounts = new[] { 1, 3 }, note = "速生肥：作物下次浇水生长时额外长 1 天。" },
            new RecipeDef { id = "scarecrow", outId = "SCARECROW", outCount = 1,
                inputIds = new[] { "MAT_WOOD", "MAT_FIBER" }, inputCounts = new[] { 8, 6 }, note = "稻草人：放在农田里，8 格内作物品质提升概率 +10%。" },
            new RecipeDef { id = "sprinkler1", outId = "SPRINKLER_1", outCount = 1,
                inputIds = new[] { "MIN_COPPER_BAR", "MAT_QINGTAN" }, inputCounts = new[] { 2, 2 }, note = "初级洒水器：每天清晨自动浇灌十字四格。" },
            new RecipeDef { id = "sprinkler2", outId = "SPRINKLER_2", outCount = 1,
                inputIds = new[] { "MIN_IRON_BAR", "MAT_MIGU_WOOD" }, inputCounts = new[] { 2, 2 }, note = "优质洒水器：每天清晨自动浇灌 3×3 九格。" },
            new RecipeDef { id = "sprinkler3", outId = "SPRINKLER_3", outCount = 1,
                inputIds = new[] { "MIN_JADE_BAR", "MIN_IRON_BAR", "MAT_QINGTAN" }, inputCounts = new[] { 1, 3, 4 }, note = "灵泉洒水器：每天清晨自动浇灌 5×5 二十五格。" },
        };

        public static string OutName(RecipeDef r)
        {
            var def = ItemDatabase.Find(r.outId);
            return def != null ? ItemDatabase.DisplayName(def) : r.outId;
        }

        public static bool IsChestRecipe(RecipeDef r) => r != null && !string.IsNullOrEmpty(r.outId) && r.outId.StartsWith("CRAFT_CHEST");

        public static bool IsUnlocked(RecipeDef r)
            => r != null && (string.IsNullOrEmpty(r.requiresFlag) || InventoryManager.HasFlag(r.requiresFlag));

        /// <summary>8 心事件奖励：解锁某个制作台配方，返回中文配方名。</summary>
        public static bool Learn(string recipeKey)
        {
            foreach (var r in Recipes)
            {
                if (r.id != recipeKey) continue;
                InventoryManager.SetFlag(string.IsNullOrEmpty(r.requiresFlag) ? "recipe_" + r.id : r.requiresFlag);
                return true;
            }
            return false;
        }

        public static bool CanCraft(RecipeDef r, out string reason)
        {
            reason = "";
            if (r == null) { reason = "没有配方"; return false; }
            if (!IsUnlocked(r)) { reason = "尚未学会这个配方。"; return false; }
            string outId = IsChestRecipe(r) ? r.outId + "#new" : r.outId;
            if (!InventoryManager.CanAdd(outId, r.outCount))
            {
                reason = "背包已满，放不下做好的东西。";
                return false;
            }
            for (int i = 0; i < r.inputIds.Length; i++)
            {
                var def = ItemDatabase.Find(r.inputIds[i]);
                string nm = def != null ? ItemDatabase.DisplayName(def) : r.inputIds[i];
                int have = InventoryManager.CountOf(r.inputIds[i]);
                if (have < r.inputCounts[i])
                {
                    reason = "还缺 " + nm + " ×" + (r.inputCounts[i] - have);
                    return false;
                }
            }
            return true;
        }

        public static bool TryCraft(RecipeDef r, out string msg)
        {
            if (!CanCraft(r, out msg)) return false;
            for (int i = 0; i < r.inputIds.Length; i++)
                InventoryManager.Remove(r.inputIds[i], r.inputCounts[i]);
            if (IsChestRecipe(r))
            {
                string cid = ChestManager.CreateNewChest(r.outId);
                InventoryManager.TryAdd(cid, 1);
                msg = "做好了一只新" + OutName(r) + "（独立储物 #" + ChestManager.NumberOf(cid) + " · " + ChestManager.CapacityOf(cid) + " 格）。";
            }
            else
            {
                InventoryManager.TryAdd(r.outId, r.outCount);
                msg = "做好了 " + OutName(r) + " ×" + r.outCount + "。";
            }
            AudioService.PlaySfx("sfx_craft");
            return true;
        }
    }

    /// <summary>木箱箱笼：每只木箱各有独立储物（普通 16 格 / 雕花 24 格），随存档保存。编号形如 CRAFT_CHEST#n / CRAFT_CHEST2#n。</summary>
    public static class ChestManager
    {
        public const int Size = 16;
        public const int BigSize = 24;
        public const string DefaultId = "CRAFT_CHEST#0";

        static string activeId = DefaultId;
        public static string ActiveId => activeId;

        /// <summary>箱型容量：CRAFT_CHEST2#n 为 24 格，其余为 16 格。</summary>
        public static int CapacityOf(string chestId)
            => !string.IsNullOrEmpty(chestId) && chestId.StartsWith("CRAFT_CHEST2") ? BigSize : Size;

        public static int ActiveCapacity => CapacityOf(activeId);

        public static bool IsBig(string chestId) => CapacityOf(chestId) == BigSize;

        static GameStateManager St
        {
            get
            {
                var s = GameStateManager.EnsureInstance();
                s.EnsureDefaults();
                return s;
            }
        }

        public static int NumberOf(string chestId)
        {
            if (string.IsNullOrEmpty(chestId)) return 0;
            int i = chestId.IndexOf('#');
            int n;
            if (i >= 0 && int.TryParse(chestId.Substring(i + 1), out n)) return n;
            return 0;
        }

        public static string NormalizeId(string id)
        {
            if (string.IsNullOrEmpty(id) || !id.StartsWith("CRAFT_CHEST")) return DefaultId;
            return id;
        }

        /// <summary>当前打开的箱子（写进 state 的 chests 列表）。</summary>
        public static void Open(string chestId)
        {
            chestId = NormalizeId(chestId);
            var st = St;
            EnsureChest(st, chestId);
            activeId = chestId;
        }

        static ChestData EnsureChest(GameStateManager st, string chestId)
        {
            if (st.chests == null) st.chests = new ChestData[0];
            foreach (var c in st.chests)
                if (c != null && c.id == chestId) return c;
            int cap = CapacityOf(chestId);
            var nd = new ChestData { id = chestId, slots = new SlotData[cap] };
            for (int i = 0; i < cap; i++) nd.slots[i] = new SlotData { id = "", count = 0 };
            var list = new List<ChestData>(st.chests) { nd };
            st.chests = list.ToArray();
            return nd;
        }

        /// <summary>制作出一只新木箱：按箱型分配新编号并建好储物数据（模板为 CRAFT_CHEST 或 CRAFT_CHEST2）。</summary>
        public static string CreateNewChest(string templateId = "CRAFT_CHEST")
        {
            var st = St;
            if (st.nextChestId < 1) st.nextChestId = 1;
            string prefix = !string.IsNullOrEmpty(templateId) && templateId.StartsWith("CRAFT_CHEST2") ? "CRAFT_CHEST2#" : "CRAFT_CHEST#";
            string cid = prefix + st.nextChestId++;
            EnsureChest(st, cid);
            return cid;
        }

        static SlotData[] Slots
        {
            get
            {
                var st = St;
                var c = EnsureChest(st, activeId);
                int cap = CapacityOf(activeId);
                if (c.slots == null || c.slots.Length != cap)
                {
                    var arr = new SlotData[cap];
                    if (c.slots != null) for (int i = 0; i < c.slots.Length && i < cap; i++) arr[i] = c.slots[i];
                    for (int i = 0; i < cap; i++) if (arr[i] == null) arr[i] = new SlotData { id = "", count = 0 };
                    c.slots = arr;
                }
                return c.slots;
            }
        }

        public static SlotData GetSlot(int i)
        {
            if (i < 0 || i >= ActiveCapacity) return null;
            return Slots[i];
        }

        public static bool IsEmpty(int i)
        {
            var s = GetSlot(i);
            return s == null || string.IsNullOrEmpty(s.id) || s.count <= 0;
        }

        public static int UsedCount()
        {
            int n = 0;
            int cap = ActiveCapacity;
            var arr = Slots;
            for (int i = 0; i < cap; i++) if (arr[i] != null && !string.IsNullOrEmpty(arr[i].id) && arr[i].count > 0) n++;
            return n;
        }

        static bool CanAdd(string id, int count)
        {
            var def = ItemDatabase.Find(id);
            if (def == null || count <= 0) return false;
            var arr = Slots;
            int cap = arr.Length;
            int left = count;
            for (int i = 0; i < cap && left > 0; i++)
            {
                var s = arr[i];
                if (s != null && s.id == id && s.count > 0 && s.count < def.maxStack)
                    left -= Mathf.Min(def.maxStack - s.count, left);
            }
            for (int i = 0; i < cap && left > 0; i++)
            {
                var s = arr[i];
                if (s == null || string.IsNullOrEmpty(s.id) || s.count <= 0) left -= Mathf.Min(def.maxStack, left);
            }
            return left <= 0;
        }

        /// <summary>把行囊某格的整组物品放进木箱（放不下则不动）。</summary>
        public static bool MoveFromInventory(int invIndex)
        {
            var src = InventoryManager.GetSlot(invIndex);
            if (src == null || string.IsNullOrEmpty(src.id) || src.count <= 0) return false;
            var def = ItemDatabase.Find(src.id);
            if (def == null) return false;
            if (!CanAdd(src.id, src.count)) return false;
            var arr = Slots;
            int cap = arr.Length;
            int left = src.count;
            for (int i = 0; i < cap && left > 0; i++)
            {
                var s = arr[i];
                if (s != null && s.id == src.id && s.count > 0 && s.count < def.maxStack)
                {
                    int mv = Mathf.Min(def.maxStack - s.count, left);
                    s.count += mv; left -= mv;
                }
            }
            for (int i = 0; i < cap && left > 0; i++)
            {
                var s = arr[i];
                if (s == null) { s = new SlotData { id = "", count = 0 }; arr[i] = s; }
                if (string.IsNullOrEmpty(s.id) || s.count <= 0)
                {
                    int mv = Mathf.Min(def.maxStack, left);
                    s.id = src.id; s.count = mv; left -= mv;
                }
            }
            InventoryManager.SetSlot(invIndex, "", 0);
            return true;
        }

        /// <summary>把木箱某格的整组物品取回行囊（行囊放不下则不动）。</summary>
        public static bool MoveToInventory(int chestIndex)
        {
            var src = GetSlot(chestIndex);
            if (src == null || string.IsNullOrEmpty(src.id) || src.count <= 0) return false;
            if (!InventoryManager.CanAdd(src.id, src.count)) return false;
            string id = src.id; int cnt = src.count;
            src.id = ""; src.count = 0;
            InventoryManager.TryAdd(id, cnt);
            return true;
        }
    }
}
