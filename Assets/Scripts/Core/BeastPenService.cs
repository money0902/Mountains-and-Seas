using System.Collections.Generic;
using UnityEngine;

namespace Shanhai
{
    public class PenBeastDef
    {
        public string key;
        public string productId;
        public int productCount = 1;
        public string[] feeds;
        public string note;
    }

    /// <summary>
    /// B4 归庐养异兽：最多同时养 3 只已收服的异兽；每天累计可喂食 3 次，
    /// 每次立刻产出对应产物，睡一觉后次数重置。
    /// </summary>
    public static class BeastPenService
    {
        public const int MaxFeedsPerDay = 3;
        public const int BaseSlots = 3;
        public const int MaxSlots = 5;
        public const string UpgradeWoodId = "MAT_HARDWOOD";
        public const int UpgradeWoodCount = 8;
        public const int UpgradeCoinCost = 500;

        public static readonly PenBeastDef[] Defs =
        {
            new PenBeastDef { key = "shixing", productId = "CONS_XINGXINGGUO",
                feeds = new[] { "CRP_TOMATO", "FRG_BERRY", "CRP_STRAWBERRY", "FRG_SHATANG" },
                note = "狌狌爱吃甜果，食毕总留下一枚狌狌果。" },
            new PenBeastDef { key = "guanguan", productId = "MAT_GUANYU",
                feeds = new[] { "CRP_CORN", "CRP_WHEAT", "FRG_LEEK", "CRP_GREENS" },
                note = "灌灌善鸣，饱食后会理下一根灌灌羽。" },
            new PenBeastDef { key = "chiru", productId = "FSH_CHIRU",
                feeds = new[] { "FSH_CRUCIAN", "FSH_CARP", "FSH_GRASS", "FSH_SHRIMP", "FSH_HUA" },
                note = "赤鱬性喜食鱼，喂鱼便会回赠一尾赤鱬。" },
            new PenBeastDef { key = "baiyuan", productId = "CONS_BAIYUTAO",
                feeds = new[] { "FRG_SHATANG", "FRG_BERRY", "CRP_STRAWBERRY", "CRP_BLUEBERRY" },
                note = "白猿栖于堂庭，喜食山果，吃饱便摘一枚白玉桃相赠。" },
            new PenBeastDef { key = "lushu", productId = "MAT_LUSHU_MANE",
                feeds = new[] { "CRP_WHEAT", "CRP_CORN", "CRP_GREENS", "FRG_SHOOT" },
                note = "鹿蜀食些谷蔬，便会留下一缕鬃毛。" },
            new PenBeastDef { key = "xuangui", productId = "MAT_XUANGUI_SHELL",
                feeds = new[] { "FSH_CRAB", "FSH_SHRIMP", "FRG_PINCAO", "FRG_LEEK", "FRG_FERN" },
                note = "旋龟栖于泽畔，食些水产草叶，会蜕下一片龟甲。" },
            new PenBeastDef { key = "shanjing", productId = "MAT_SPIRIT",
                feeds = new[] { "MIN_QUARTZ", "MIN_AZURITE", "MIN_MICA", "MAT_QINGQIU_STONE", "MAT_STONE" },
                note = "山精乃山石精气所化，喂些矿石便凝出一滴山精。" },
            new PenBeastDef { key = "mojing", productId = "MAT_INK_ESSENCE",
                feeds = new[] { "FRG_MUSHROOM_B", "FRG_MUSHROOM_R", "FRG_RED_ZHII", "MAT_BAMBOO", "FRG_MIGU" },
                note = "墨精以菌竹为食，食后吐出一点墨精。" },
            new PenBeastDef { key = "jiuweihu", productId = "MAT_FOX_TAIL",
                feeds = new[] { "FD_GAO", "CRP_STRAWBERRY", "CRP_BLUEBERRY", "FRG_YAOCAO", "FRG_ZHUYU" },
                note = "九尾狐通灵，喂些精细吃食，会留下一缕灵尾。" },
        };

        static GameStateManager St => GameStateManager.EnsureInstance();
        public static int SlotCount => GameStateManager.PenSlotCount;
        public static bool Upgraded => InventoryManager.HasFlag("pen_upgraded");
        public static int UnlockedCount => Upgraded ? MaxSlots : BaseSlots;
        public static bool IsSlotUnlocked(int slot) => slot >= 0 && slot < UnlockedCount;

        static string PetFlag(int day, int slot) => "penpet_" + day + "_" + slot;
        static string ReadyPrefix(int slot) => "penready_" + slot + "_";

        public static bool PettedToday(int slot)
        {
            var s = St; s.EnsureDefaults();
            return InventoryManager.HasFlag(PetFlag(s.day, slot));
        }

        /// <summary>抚摸当日未抚摸的异兽：被抚摸过的异兽睡醒后留下产物的概率更高（85% / 50%）。</summary>
        public static bool Pet(int slot, out string msg)
        {
            msg = "";
            var s = St; s.EnsureDefaults();
            var def = DefAt(slot);
            if (def == null) { msg = "这个栏位还空着。"; return false; }
            if (!IsSlotUnlocked(slot)) { msg = "这个栏位尚未扩建。"; return false; }
            var beast = BeastService.Get(def.key);
            if (beast == null || !beast.Caught) { msg = "尚未收服这只异兽。"; return false; }
            if (PettedToday(slot)) { msg = beast.name + "今天已经被你摸过了。"; return false; }
            InventoryManager.SetFlag(PetFlag(s.day, slot));
            AudioService.PlaySfx("sfx_pickup");
            msg = "你摸了摸" + beast.name + "，它舒服地眯起了眼。（被抚摸的灵兽睡醒后更可能留下" + ProductName(def) + "）";
            return true;
        }

        /// <summary>该栏位待收取的产物 id（没有则返回空字符串）。</summary>
        public static string PendingProduct(int slot)
        {
            var s = GameStateManager.Instance;
            if (s == null || s.flags == null) return "";
            string prefix = ReadyPrefix(slot);
            for (int i = 0; i < s.flags.Length; i++)
            {
                var f = s.flags[i];
                if (f == null || !f.StartsWith(prefix)) continue;
                string rest = f.Substring(prefix.Length);
                int bar = rest.IndexOf('|');
                return bar >= 0 ? rest.Substring(0, bar) : rest;
            }
            return "";
        }

        public static int PendingCount(int slot)
        {
            var s = GameStateManager.Instance;
            if (s == null || s.flags == null) return 0;
            string prefix = ReadyPrefix(slot);
            for (int i = 0; i < s.flags.Length; i++)
            {
                var f = s.flags[i];
                if (f == null || !f.StartsWith(prefix)) continue;
                int bar = f.IndexOf('|');
                int n;
                if (bar >= 0 && int.TryParse(f.Substring(bar + 1), out n) && n > 0) return n;
                return 1;
            }
            return 0;
        }

        public static bool Collect(int slot, out string msg)
        {
            msg = "";
            string pid = PendingProduct(slot);
            if (string.IsNullOrEmpty(pid)) { msg = "没有可收取的产物。"; return false; }
            int cnt = Mathf.Max(1, PendingCount(slot));
            var def = ItemDatabase.Find(pid);
            if (def == null) { msg = "产物不存在。"; return false; }
            if (!InventoryManager.CanAdd(pid, cnt)) { msg = "行囊已满，放不下" + ItemDatabase.DisplayName(def) + "。"; return false; }
            var s = GameStateManager.Instance;
            if (s != null && s.flags != null)
            {
                string prefix = ReadyPrefix(slot);
                for (int i = s.flags.Length - 1; i >= 0; i--)
                    if (s.flags[i] != null && s.flags[i].StartsWith(prefix))
                    {
                        var list = new List<string>(s.flags);
                        list.RemoveAt(i);
                        s.flags = list.ToArray();
                    }
            }
            InventoryManager.TryAdd(pid, cnt);
            AudioService.PlaySfx("sfx_pickup");
            msg = "收下了「" + ItemDatabase.DisplayName(def) + "」×" + cnt + "。";
            return true;
        }

        public static bool CanUpgrade(out string reason)
        {
            reason = "";
            if (Upgraded) { reason = "异兽栏已扩建到 " + MaxSlots + " 位。"; return false; }
            int have = InventoryManager.CountOf(UpgradeWoodId);
            if (have < UpgradeWoodCount) { reason = "还缺 " + ItemDatabase.FullName(UpgradeWoodId) + " ×" + (UpgradeWoodCount - have); return false; }
            if (PlayerStats.Coins < UpgradeCoinCost) { reason = "铜钱不足（需 " + UpgradeCoinCost + " 文）。"; return false; }
            return true;
        }

        public static bool TryUpgrade(out string msg)
        {
            if (!CanUpgrade(out msg)) return false;
            InventoryManager.Remove(UpgradeWoodId, UpgradeWoodCount);
            PlayerStats.SpendCoins(UpgradeCoinCost);
            InventoryManager.SetFlag("pen_upgraded");
            AudioService.PlaySfx("sfx_craft");
            msg = "异兽栏扩建完成！现在最多可同时养 " + MaxSlots + " 只异兽。";
            return true;
        }

        static void SyncDay(GameStateManager s)
        {
            if (s.penFeedDay != s.day) { s.penFeedDay = s.day; s.penFeedCount = 0; }
        }

        public static PenBeastDef DefOf(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            for (int i = 0; i < Defs.Length; i++) if (Defs[i].key == key) return Defs[i];
            return null;
        }

        public static PenBeastDef DefAt(int slot)
        {
            var s = St; s.EnsureDefaults();
            if (s.penBeasts == null || slot < 0 || slot >= s.penBeasts.Length) return null;
            return DefOf(s.penBeasts[slot]);
        }

        public static string BeastKeyAt(int slot)
        {
            var s = St; s.EnsureDefaults();
            if (s.penBeasts == null || slot < 0 || slot >= s.penBeasts.Length) return "";
            return s.penBeasts[slot] ?? "";
        }

        /// <summary>把某只已收服的异兽放进栏位（key 传空字符串则清空栏位）。</summary>
        public static bool SetSlot(int slot, string key, out string msg)
        {
            msg = "";
            var s = St; s.EnsureDefaults();
            if (s.penBeasts == null || slot < 0 || slot >= s.penBeasts.Length) { msg = "没有这个栏位。"; return false; }
            if (string.IsNullOrEmpty(key))
            {
                s.penBeasts[slot] = "";
                InventoryManager.RemoveFlagWithPrefix(ReadyPrefix(slot));
                return true;
            }
            if (!IsSlotUnlocked(slot)) { msg = "这个栏位尚未扩建（在异兽栏花费 " + UpgradeWoodCount + " 硬木与 " + UpgradeCoinCost + " 文扩建）。"; return false; }
            var beast = BeastService.Get(key);
            if (beast == null || !beast.Caught) { msg = "尚未收服这只异兽。"; return false; }
            if (DefOf(key) == null) { msg = beast.name + "性子野，圈养不了。"; return false; }
            for (int i = 0; i < s.penBeasts.Length; i++)
                if (i != slot && s.penBeasts[i] == key) { msg = beast.name + "已经在栏里了。"; return false; }
            s.penBeasts[slot] = key;
            return true;
        }

        /// <summary>睡醒换日：喂食次数清零；重置隔夜产物，并由被抚摸（85%）/未抚摸（50%）的灵兽各自掷骰留下 1 份产物待收取。</summary>
        public static void OnNewDay()
        {
            var s = St; s.EnsureDefaults();
            int prevDay = s.day - 1;
            InventoryManager.RemoveFlagWithPrefix("penready_");
            s.penFeedDay = s.day;
            s.penFeedCount = 0;
            if (s.penBeasts == null) return;
            for (int slot = 0; slot < s.penBeasts.Length && slot < UnlockedCount; slot++)
            {
                string key = s.penBeasts[slot];
                if (string.IsNullOrEmpty(key)) continue;
                var def = DefOf(key);
                if (def == null) continue;
                var beast = BeastService.Get(key);
                if (beast == null || !beast.Caught) continue;
                if (ItemDatabase.Find(def.productId) == null) continue;
                bool petted = InventoryManager.HasFlag(PetFlag(prevDay, slot));
                float chance = petted ? 0.85f : 0.5f;
                if (Random.value < chance)
                    InventoryManager.SetFlag(ReadyPrefix(slot) + def.productId + "|" + Mathf.Max(1, def.productCount));
            }
        }

        public static int FeedCountToday
        {
            get { var s = St; s.EnsureDefaults(); SyncDay(s); return Mathf.Clamp(s.penFeedCount, 0, MaxFeedsPerDay); }
        }

        public static int FeedLeft => Mathf.Max(0, MaxFeedsPerDay - FeedCountToday);

        /// <summary>已收服且可圈养的异兽名字列表（key 列表）。</summary>
        public static List<string> CaughtBeasts()
        {
            var list = new List<string>();
            for (int i = 0; i < Defs.Length; i++)
            {
                var b = BeastService.Get(Defs[i].key);
                if (b != null && b.Caught) list.Add(Defs[i].key);
            }
            return list;
        }

        /// <summary>行囊里第一件可喂给该异兽的吃食（没有则 null）。</summary>
        public static string FirstFeedAvailable(PenBeastDef def)
        {
            if (def == null || def.feeds == null) return null;
            for (int i = 0; i < def.feeds.Length; i++)
                if (InventoryManager.CountOf(def.feeds[i]) > 0) return def.feeds[i];
            return null;
        }

        public static string FeedListText(PenBeastDef def)
        {
            if (def == null || def.feeds == null) return "";
            var parts = new List<string>();
            for (int i = 0; i < def.feeds.Length; i++)
            {
                var d = ItemDatabase.Find(def.feeds[i]);
                parts.Add(d != null ? ItemDatabase.DisplayName(d) : def.feeds[i]);
            }
            return string.Join(" / ", parts.ToArray());
        }

        public static bool CanFeed(int slot, out string reason)
        {
            reason = "";
            var s = St; s.EnsureDefaults();
            var def = DefAt(slot);
            if (def == null) { reason = "这个栏位还空着。"; return false; }
            var beast = BeastService.Get(def.key);
            if (beast == null || !beast.Caught) { reason = "尚未收服这只异兽。"; return false; }
            if (FeedLeft <= 0) { reason = "今日已喂食 " + MaxFeedsPerDay + " 次，明日再来吧。"; return false; }
            if (FirstFeedAvailable(def) == null) { reason = "行囊里没有它能吃的：" + FeedListText(def) + "。"; return false; }
            if (!InventoryManager.CanAdd(def.productId, def.productCount)) { reason = "行囊已满，放不下" + ProductName(def) + "。"; return false; }
            return true;
        }

        public static string ProductName(PenBeastDef def)
        {
            if (def == null) return "";
            var d = ItemDatabase.Find(def.productId);
            return d != null ? ItemDatabase.DisplayName(d) : def.productId;
        }

        /// <summary>喂食一次：消耗 1 件吃食，立刻产出对应产物；成功后由调用方保存。</summary>
        public static bool Feed(int slot, out string msg)
        {
            if (!CanFeed(slot, out msg)) return false;
            var s = St; s.EnsureDefaults();
            SyncDay(s);
            var def = DefAt(slot);
            string feedId = FirstFeedAvailable(def);
            var beast = BeastService.Get(def.key);
            InventoryManager.Remove(feedId, 1);
            InventoryManager.TryAdd(def.productId, def.productCount);
            s.penFeedCount = Mathf.Clamp(s.penFeedCount + 1, 0, MaxFeedsPerDay);
            s.penFeedDay = s.day;
            var fdef = ItemDatabase.Find(feedId);
            string feedName = fdef != null ? ItemDatabase.FullName(feedId) : feedId;
            string prodName = ProductName(def);
            msg = "喂了" + beast.name + "一份「" + feedName + "」，它留下了「" + prodName + "」"
                + (def.productCount > 1 ? " ×" + def.productCount : "") + "。（今日已喂 " + s.penFeedCount + " / " + MaxFeedsPerDay + "）";
            AudioService.PlaySfx("sfx_gift");
            return true;
        }
    }
}
