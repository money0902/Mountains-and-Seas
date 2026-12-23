using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shanhai
{
    /// <summary>
    /// 背包（常驻）：实际数据存在 GameStateManager（存档 v2 的 slots 数组），这里只做增删、合并、整理。
    /// 前 8 格同时就是快捷栏（1–8 键 / 滚轮选择）。
    /// </summary>
    public static class InventoryManager
    {
        public const int HotbarSize = 8;

        public static event Action OnChanged;
        public static event Action<int> OnSelectedChanged;

        public static void RaiseChanged() => OnChanged?.Invoke();

        static GameStateManager State
        {
            get
            {
                var s = GameStateManager.EnsureInstance();
                if (s.slots == null || s.slots.Length != GameStateManager.SlotCapacity) s.EnsureDefaults();
                return s;
            }
        }

        public static int Capacity
        {
            get
            {
                int c = State.backpackSlots;
                return Mathf.Clamp(c <= 0 ? 24 : c, 24, GameStateManager.SlotCapacity);
            }
        }

        public static SlotData GetSlot(int index)
        {
            if (index < 0 || index >= Capacity) return null;
            return State.slots[index];
        }

        public static bool IsEmpty(int index)
        {
            var s = GetSlot(index);
            return s == null || string.IsNullOrEmpty(s.id) || s.count <= 0;
        }

        /// <summary>查询某格是否算作 id：带 |质量 或 #实例 后缀的精确匹配；纯基础编号匹配所有品质。</summary>
        public static bool Matches(string slotId, string query)
        {
            if (string.IsNullOrEmpty(slotId) || string.IsNullOrEmpty(query)) return false;
            if (query.IndexOfAny(ItemDatabase.SuffixChars) >= 0) return slotId == query;
            return ItemDatabase.BaseId(slotId) == query;
        }

        public static int CountOf(string id)
        {
            if (string.IsNullOrEmpty(id)) return 0;
            int total = 0;
            var arr = State.slots;
            int cap = Capacity;
            for (int i = 0; i < cap; i++)
                if (arr[i] != null && Matches(arr[i].id, id) && arr[i].count > 0) total += arr[i].count;
            return total;
        }

        /// <summary>按条件统计（祭典「任意作物」等模糊提交用）。</summary>
        public static int CountWhere(Func<SlotData, bool> pred)
        {
            int total = 0;
            var arr = State.slots;
            int cap = Capacity;
            for (int i = 0; i < cap; i++)
                if (arr[i] != null && arr[i].count > 0 && !string.IsNullOrEmpty(arr[i].id) && pred(arr[i])) total += arr[i].count;
            return total;
        }

        /// <summary>按条件扣除至多 count 件（优先普通品质、后扣品质高的），返回实际扣除数量。</summary>
        public static int RemoveWhere(Func<SlotData, bool> pred, int count)
        {
            var arr = State.slots;
            int cap = Capacity, removed = 0;
            for (int q = 0; q <= 2 && removed < count; q++)
            {
                for (int i = cap - 1; i >= 0 && removed < count; i--)
                {
                    var s = arr[i];
                    if (s == null || string.IsNullOrEmpty(s.id) || s.count <= 0) continue;
                    if (!pred(s) || ItemDatabase.QualityOf(s.id) != q) continue;
                    int take = Mathf.Min(s.count, count - removed);
                    s.count -= take; removed += take;
                    if (s.count <= 0) { s.id = ""; s.count = 0; }
                }
            }
            if (removed > 0) OnChanged?.Invoke();
            return removed;
        }

        /// <summary>检查能否把 count 个 id 全部放入背包（现有堆叠 + 空位）。</summary>
        public static bool CanAdd(string id, int count)
        {
            var def = ItemDatabase.Find(id);
            if (def == null || count <= 0) return false;
            return Simulate(id, count, out _, out _);
        }

        static bool Simulate(string id, int count, out Dictionary<int, int> merge, out int empties)
        {
            var arr = State.slots;
            int cap = Capacity;
            merge = null;
            empties = 0;
            var def = ItemDatabase.Find(id);
            if (def == null || count <= 0) return false;
            int left = count;
            for (int i = 0; i < cap && left > 0; i++)
            {
                var s = arr[i];
                if (s == null || string.IsNullOrEmpty(s.id) || s.count <= 0) continue;
                if (s.id != id) continue;
                int room = def.maxStack - s.count;
                if (room <= 0) continue;
                int move = Mathf.Min(room, left);
                if (merge == null) merge = new Dictionary<int, int>();
                merge[i] = move;
                left -= move;
            }
            for (int i = 0; i < cap && left > 0; i++)
            {
                var s = arr[i];
                if (s == null || string.IsNullOrEmpty(s.id) || s.count <= 0)
                {
                    empties++;
                    left -= Mathf.Min(def.maxStack, left);
                }
            }
            return left <= 0;
        }

        /// <summary>尝试全部放入；放不下则一个也不放，返回 false。</summary>
        public static bool TryAdd(string id, int count)
        {
            var def = ItemDatabase.Find(id);
            if (def == null || count <= 0) return false;
            if (!Simulate(id, count, out var merge, out _)) return false;
            var arr = State.slots;
            int left = count;
            if (merge != null)
            {
                foreach (var kv in merge)
                {
                    arr[kv.Key].count += kv.Value;
                    left -= kv.Value;
                }
            }
            int cap = Capacity;
            for (int i = 0; i < cap && left > 0; i++)
            {
                var s = arr[i];
                if (s == null) { s = new SlotData { id = "", count = 0 }; arr[i] = s; }
                if (!string.IsNullOrEmpty(s.id) && s.count > 0) continue;
                int move = Mathf.Min(def.maxStack, left);
                s.id = id;
                s.count = move;
                left -= move;
            }
            SetFlag("col_" + ItemDatabase.BaseId(id));
            OnChanged?.Invoke();
            return true;
        }

        /// <summary>批量放入（用于采集掉落）：先检查全部能否放下，再统一入包。</summary>
        public static bool TryAddMany(List<SlotData> drops)
        {
            if (drops == null || drops.Count == 0) return true;
            // 合并相同物品
            var merged = new List<SlotData>();
            foreach (var d in drops)
            {
                if (d == null || string.IsNullOrEmpty(d.id) || d.count <= 0) continue;
                var found = merged.Find(x => x.id == d.id);
                if (found != null) found.count += d.count;
                else merged.Add(new SlotData { id = d.id, count = d.count });
            }
            // 逐个检查（用临时副本模拟）
            if (!CanAddMany(merged)) return false;
            foreach (var d in merged) { AddInternal(d.id, d.count); SetFlag("col_" + ItemDatabase.BaseId(d.id)); }
            OnChanged?.Invoke();
            return true;
        }

        static bool CanAddMany(List<SlotData> drops)
        {
            // 用副本模拟：复制当前槽位
            var arr = State.slots;
            int cap = Capacity;
            var ids = new string[cap];
            var cnt = new int[cap];
            for (int i = 0; i < cap; i++)
            {
                ids[i] = arr[i] != null ? arr[i].id : "";
                cnt[i] = arr[i] != null ? arr[i].count : 0;
            }
            foreach (var d in drops)
            {
                var def = ItemDatabase.Find(d.id);
                if (def == null) return false;
                int left = d.count;
                for (int i = 0; i < cap && left > 0; i++)
                {
                    if (ids[i] == d.id && cnt[i] > 0)
                    {
                        int room = def.maxStack - cnt[i];
                        if (room > 0) { int mv = Mathf.Min(room, left); cnt[i] += mv; left -= mv; }
                    }
                }
                for (int i = 0; i < cap && left > 0; i++)
                {
                    if (string.IsNullOrEmpty(ids[i]) || cnt[i] <= 0)
                    {
                        int mv = Mathf.Min(def.maxStack, left);
                        ids[i] = d.id; cnt[i] = mv; left -= mv;
                    }
                }
                if (left > 0) return false;
            }
            return true;
        }

        static void AddInternal(string id, int count)
        {
            var def = ItemDatabase.Find(id);
            if (def == null || count <= 0) return;
            var arr = State.slots;
            int left = count;
            int cap = Capacity;
            for (int i = 0; i < cap && left > 0; i++)
            {
                var s = arr[i];
                if (s != null && s.id == id && s.count > 0 && s.count < def.maxStack)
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
                    s.id = id; s.count = Mathf.Min(def.maxStack, left); left -= s.count;
                }
            }
        }

        /// <summary>扣除 count 个 id（基础编号会优先扣普通品质，再扣高品质；从后往前扣）。</summary>
        public static bool Remove(string id, int count)
        {
            if (count <= 0) return true;
            if (CountOf(id) < count) return false;
            var arr = State.slots;
            int cap = Capacity, left = count;
            for (int q = 0; q <= 2 && left > 0; q++)
            {
                for (int i = cap - 1; i >= 0 && left > 0; i--)
                {
                    var s = arr[i];
                    if (s == null || s.count <= 0 || !Matches(s.id, id)) continue;
                    if (ItemDatabase.QualityOf(s.id) != q) continue;
                    int take = Mathf.Min(s.count, left);
                    s.count -= take; left -= take;
                    if (s.count <= 0) { s.id = ""; s.count = 0; }
                }
            }
            OnChanged?.Invoke();
            return left <= 0;
        }

        public static void RemoveAt(int index, int count)
        {
            var s = GetSlot(index);
            if (s == null || string.IsNullOrEmpty(s.id)) return;
            s.count -= count;
            if (s.count <= 0) { s.id = ""; s.count = 0; }
            OnChanged?.Invoke();
        }

        public static void SetSlot(int index, string id, int count)
        {
            if (index < 0 || index >= Capacity) return;
            var s = State.slots[index];
            if (s == null) { s = new SlotData(); State.slots[index] = s; }
            if (string.IsNullOrEmpty(id) || count <= 0) { s.id = ""; s.count = 0; }
            else { s.id = id; s.count = count; SetFlag("col_" + ItemDatabase.BaseId(id)); }
            OnChanged?.Invoke();
        }

        /// <summary>把 a 格（或手持）放到 b 格：空格直接放、同类合并、异类交换。</summary>
        public static void MoveOrSwap(int from, int to)
        {
            if (from == to || from < 0 || to < 0 || from >= Capacity || to >= Capacity) return;
            var a = State.slots[from];
            var b = State.slots[to];
            bool aEmpty = a == null || string.IsNullOrEmpty(a.id) || a.count <= 0;
            bool bEmpty = b == null || string.IsNullOrEmpty(b.id) || b.count <= 0;
            if (aEmpty) return;
            if (bEmpty)
            {
                State.slots[to] = a;
                State.slots[from] = new SlotData { id = "", count = 0 };
            }
            else if (b.id == a.id)
            {
                var def = ItemDatabase.Find(a.id);
                int max = def != null ? def.maxStack : 999;
                int room = max - b.count;
                if (room > 0)
                {
                    int mv = Mathf.Min(room, a.count);
                    b.count += mv; a.count -= mv;
                    if (a.count <= 0) { a.id = ""; a.count = 0; }
                }
                else
                {
                    State.slots[to] = a;
                    State.slots[from] = b;
                }
            }
            else
            {
                State.slots[to] = a;
                State.slots[from] = b;
            }
            OnChanged?.Invoke();
        }

        /// <summary>整理：合并同类 → 按 类别 / 名称 排序；工具与任务物品排在最后。</summary>
        public static void Sort()
        {
            var arr = State.slots;
            int cap = Capacity;
            var totals = new Dictionary<string, int>();
            for (int i = 0; i < cap; i++)
            {
                var s = arr[i];
                if (s == null || string.IsNullOrEmpty(s.id) || s.count <= 0) continue;
                totals.TryGetValue(s.id, out int c);
                totals[s.id] = c + s.count;
            }
            var stacks = new List<SlotData>();
            foreach (var kv in totals)
            {
                var def = ItemDatabase.Find(kv.Key);
                int max = def != null ? def.maxStack : 999;
                int left = kv.Value;
                while (left > 0)
                {
                    int take = Mathf.Min(max, left);
                    stacks.Add(new SlotData { id = kv.Key, count = take });
                    left -= take;
                }
            }
            stacks.Sort((x, y) =>
            {
                var a = ItemDatabase.Find(x.id);
                var b = ItemDatabase.Find(y.id);
                int ra = SortRank(a), rb = SortRank(b);
                if (ra != rb) return ra.CompareTo(rb);
                int ca = a != null ? (int)a.category : 99, cb = b != null ? (int)b.category : 99;
                if (ca != cb) return ca.CompareTo(cb);
                string na = a != null ? a.name : x.id, nb = b != null ? b.name : y.id;
                int cmp = string.CompareOrdinal(na, nb);
                if (cmp != 0) return cmp;
                int qa = ItemDatabase.QualityOf(x.id), qb = ItemDatabase.QualityOf(y.id);
                if (qa != qb) return qb.CompareTo(qa);
                return string.CompareOrdinal(x.id, y.id);
            });
            for (int i = 0; i < cap; i++)
                arr[i] = i < stacks.Count ? stacks[i] : new SlotData { id = "", count = 0 };
            OnChanged?.Invoke();
        }

        static int SortRank(ItemDef d)
        {
            if (d == null) return 3;
            if (d.IsQuest) return 2;
            if (d.IsTool) return 1;
            return 0;
        }

        // ------------------------------------------------------------ 快捷栏选择
        public static int SelectedIndex
        {
            get => Mathf.Clamp(State.selectedSlot, 0, HotbarSize - 1);
            set
            {
                int v = Mathf.Clamp(value, 0, HotbarSize - 1);
                if (State.selectedSlot == v) return;
                State.selectedSlot = v;
                OnSelectedChanged?.Invoke(v);
            }
        }

        public static ItemDef SelectedDef
        {
            get
            {
                var s = GetSlot(SelectedIndex);
                if (s == null || string.IsNullOrEmpty(s.id) || s.count <= 0) return null;
                return ItemDatabase.Find(s.id);
            }
        }

        public static bool HasAxe => CountOf("TOOL_AXE") > 0;
        public static bool HasPick => CountOf("TOOL_PICK") > 0;
        public static bool HasScythe => CountOf("TOOL_SCYTHE") > 0;

        // ------------------------------------------------------------ 标记位（flag）
        public static bool HasFlag(string flag)
        {
            var f = State.flags;
            if (f == null) return false;
            for (int i = 0; i < f.Length; i++) if (f[i] == flag) return true;
            return false;
        }

        public static void SetFlag(string flag)
        {
            if (HasFlag(flag)) return;
            var f = State.flags ?? new string[0];
            var arr = new string[f.Length + 1];
            f.CopyTo(arr, 0);
            arr[f.Length] = flag;
            State.flags = arr;
        }

        public static void RemoveFlagWithPrefix(string prefix)
        {
            var f = State.flags;
            if (f == null || string.IsNullOrEmpty(prefix)) return;
            var keep = new List<string>();
            for (int i = 0; i < f.Length; i++)
                if (f[i] != null && !f[i].StartsWith(prefix)) keep.Add(f[i]);
            if (keep.Count != f.Length) State.flags = keep.ToArray();
        }

        public static void RemoveFlag(string flag)
        {
            var f = State.flags;
            if (f == null || string.IsNullOrEmpty(flag)) return;
            var keep = new List<string>();
            for (int i = 0; i < f.Length; i++)
                if (f[i] != null && f[i] != flag) keep.Add(f[i]);
            if (keep.Count != f.Length) State.flags = keep.ToArray();
        }
    }
}
