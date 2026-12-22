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
                inputIds = new[] { "MAT_WOOD", "MAT_FIBER" }, inputCounts = new[] { 10, 4 }, note = "可存放 16 格物品的木箱，右键使用打开箱笼。" },
        };

        public static string OutName(RecipeDef r)
        {
            var def = ItemDatabase.Find(r.outId);
            return def != null ? ItemDatabase.DisplayName(def) : r.outId;
        }

        public static bool CanCraft(RecipeDef r, out string reason)
        {
            reason = "";
            if (r == null) { reason = "没有配方"; return false; }
            if (!InventoryManager.CanAdd(r.outId, r.outCount))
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
            InventoryManager.TryAdd(r.outId, r.outCount);
            msg = "做好了 " + OutName(r) + " ×" + r.outCount + "。";
            return true;
        }
    }

    /// <summary>木箱箱笼：16 格储物，随存档保存。</summary>
    public static class ChestManager
    {
        public const int Size = 16;

        static SlotData[] Slots
        {
            get
            {
                var s = GameStateManager.EnsureInstance();
                s.EnsureDefaults();
                return s.chestSlots;
            }
        }

        public static SlotData GetSlot(int i)
        {
            if (i < 0 || i >= Size) return null;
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
            var arr = Slots;
            for (int i = 0; i < Size; i++) if (arr[i] != null && !string.IsNullOrEmpty(arr[i].id) && arr[i].count > 0) n++;
            return n;
        }

        static bool CanAdd(string id, int count)
        {
            var def = ItemDatabase.Find(id);
            if (def == null || count <= 0) return false;
            var arr = Slots;
            int left = count;
            for (int i = 0; i < Size && left > 0; i++)
            {
                var s = arr[i];
                if (s != null && s.id == id && s.count > 0 && s.count < def.maxStack)
                    left -= Mathf.Min(def.maxStack - s.count, left);
            }
            for (int i = 0; i < Size && left > 0; i++)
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
            int left = src.count;
            for (int i = 0; i < Size && left > 0; i++)
            {
                var s = arr[i];
                if (s != null && s.id == src.id && s.count > 0 && s.count < def.maxStack)
                {
                    int mv = Mathf.Min(def.maxStack - s.count, left);
                    s.count += mv; left -= mv;
                }
            }
            for (int i = 0; i < Size && left > 0; i++)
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
