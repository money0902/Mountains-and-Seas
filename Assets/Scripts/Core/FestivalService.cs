using System.Collections.Generic;
using UnityEngine;

namespace Shanhai
{
    public class FestivalDef
    {
        public int season;
        public int dayOfSeason = 14;
        public string name;
        public string desc;
        public string taskText;
        public int needCount;
        public string[] matchIds;
        public int rewardCoins;
        public string[] rewardItems;
        public int[] rewardCounts;
        public int affinityBonus;
    }

    /// <summary>
    /// E2 四季祭典：每季第 14 天在临川市街心小广场举办一场（春·播种会 / 夏·渔汛 / 秋·丰收赛 / 冬·雪灯会），
    /// 9:00–17:00 开放，带齐指定物品即可参加，领取奖励并提升全体村民好感。
    /// </summary>
    public static class FestivalService
    {
        public const int StartMinute = 540;    // 9:00
        public const int EndMinute = 1020;     // 17:00
        public const string PlazaMapId = "city";
        public static readonly Vector2 PlazaPos = new Vector2(20f, 1.2f);

        static string[] CropIds()
        {
            var arr = new string[CropService.All.Length];
            for (int i = 0; i < arr.Length; i++) arr[i] = CropService.All[i].cropId;
            return arr;
        }

        static string[] FishIds()
        {
            var arr = new string[FishingService.All.Length];
            for (int i = 0; i < arr.Length; i++) arr[i] = FishingService.All[i].id;
            return arr;
        }

        static readonly string[] WinterIds = { "MAT_WOOD", "MAT_FIBER", "MAT_STONE", "MAT_BAMBOO", "MAT_HARDWOOD", "MAT_QINGQIU_STONE" };

        static readonly FestivalDef[] defs =
        {
            new FestivalDef { season = 0, name = "春 · 播种会",
                desc = "春和景明，临川街心小广场摆开种子与花苗的摊位，乡亲们互换新一季的收成。",
                taskText = "带 5 件任意作物来广场与大家分享", needCount = 5, matchIds = CropIds(),
                rewardCoins = 500, rewardItems = new[] { "SD_STRAWBERRY", "SD_PUMPKIN" }, rewardCounts = new[] { 2, 1 }, affinityBonus = 8 },
            new FestivalDef { season = 1, name = "夏 · 渔汛",
                desc = "丽麂之水鱼汛正盛，广场上支起烤架，鲜鱼换清酒，满城都是鱼香。",
                taskText = "带 3 尾鲜鱼来广场烤鱼分食", needCount = 3, matchIds = FishIds(),
                rewardCoins = 650, rewardItems = new[] { "MIN_GEODE", "SD_BLUEBERRY" }, rewardCounts = new[] { 1, 2 }, affinityBonus = 8 },
            new FestivalDef { season = 2, name = "秋 · 丰收赛",
                desc = "金秋时节，各家把最好的收成摆上长桌，比一比谁家的瓜果最沉、最甜。",
                taskText = "带 8 件任意作物参赛，比比谁家的收成好", needCount = 8, matchIds = CropIds(),
                rewardCoins = 1000, rewardItems = new[] { "MIN_WHITE_JADE", "SD_ZHUYU", "SD_YAO" }, rewardCounts = new[] { 1, 1, 1 }, affinityBonus = 10 },
            new FestivalDef { season = 3, name = "冬 · 雪灯会",
                desc = "初雪落满老街，广场上扎起一盏盏雪灯，灯火映着雪色，暖了半座城。",
                taskText = "带 10 件普通建材（木头/纤维/石块/青竹等）来广场扎雪灯", needCount = 10, matchIds = WinterIds,
                rewardCoins = 800, rewardItems = new[] { "CONS_HUANSHEN", "MIN_QUARTZ" }, rewardCounts = new[] { 1, 2 }, affinityBonus = 10 },
        };

        public static readonly FestivalDef[] All = defs;

        public static FestivalDef FindBySeason(int season)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].season == season) return All[i];
            return null;
        }

        /// <summary>某一天（从 1 起的累计天数）是否正好是祭典日。</summary>
        public static FestivalDef ForDay(int day)
        {
            VillagerService.SeasonDayOf(day, out int sea, out int dos);
            var f = FindBySeason(sea);
            return f != null && f.dayOfSeason == dos ? f : null;
        }

        public static FestivalDef Today => ForDay(SeasonWeatherService.Day);
        public static FestivalDef Tomorrow => ForDay(SeasonWeatherService.Day + 1);

        public static bool IsToday(FestivalDef f) => f != null && Today == f;

        public static bool IsOpenNow
        {
            get
            {
                int m = TimeService.Minutes;
                return m >= StartMinute && m < EndMinute;
            }
        }

        public static string FlagOf(FestivalDef f)
        {
            return f == null ? "" : "fest_" + SeasonWeatherService.Year + "_" + f.season;
        }

        public static bool Done(FestivalDef f) => f != null && InventoryManager.HasFlag(FlagOf(f));

        public static bool Matches(FestivalDef f, string itemId)
        {
            if (f == null || f.matchIds == null || string.IsNullOrEmpty(itemId)) return false;
            string bid = ItemDatabase.BaseId(itemId);
            for (int i = 0; i < f.matchIds.Length; i++) if (f.matchIds[i] == bid) return true;
            return false;
        }

        public static int CountReady(FestivalDef f)
        {
            if (f == null) return 0;
            return InventoryManager.CountWhere(s => s != null && s.count > 0 && Matches(f, s.id));
        }

        public static string TaskProgressText(FestivalDef f)
        {
            if (f == null) return "";
            return "已备 " + Mathf.Min(CountReady(f), f.needCount) + " / " + f.needCount + " 件";
        }

        public static string RewardText(FestivalDef f)
        {
            if (f == null) return "";
            string s = "酬谢：" + f.rewardCoins + " 文";
            for (int i = 0; i < f.rewardItems.Length; i++)
            {
                var d = ItemDatabase.Find(f.rewardItems[i]);
                s += "、" + (d != null ? ItemDatabase.DisplayName(d) : f.rewardItems[i]) + (f.rewardCounts[i] > 1 ? "×" + f.rewardCounts[i] : "");
            }
            s += "；全体乡邻好感 +" + f.affinityBonus;
            return s;
        }

        public static bool CanJoin(FestivalDef f, out string reason)
        {
            reason = "";
            if (f == null) { reason = "今日没有祭典。"; return false; }
            if (!IsToday(f)) { reason = f.name + "是在本季第 " + f.dayOfSeason + " 天举办。"; return false; }
            if (Done(f)) { reason = "今年的" + f.name + "已经参加过了。"; return false; }
            if (!IsOpenNow) { reason = "祭典在 9:00–17:00 开放，现在还没到时候。"; return false; }
            int have = CountReady(f);
            if (have < f.needCount) { reason = "还缺 " + (f.needCount - have) + " 件可分享的物品（" + f.taskText + "）。"; return false; }
            for (int i = 0; i < f.rewardItems.Length; i++)
                if (!InventoryManager.CanAdd(f.rewardItems[i], f.rewardCounts[i])) { reason = "行囊已满，放不下祭典的谢礼。"; return false; }
            return true;
        }

        /// <summary>参加祭典：收走物品，发放铜钱 / 奖励 / 全体好感，并保存。</summary>
        public static bool TryJoin(FestivalDef f, out string msg)
        {
            if (!CanJoin(f, out msg)) return false;
            var s = GameStateManager.EnsureInstance();
            s.EnsureDefaults();
            int removed = InventoryManager.RemoveWhere(sd => sd != null && sd.count > 0 && Matches(f, sd.id), f.needCount);
            if (removed < f.needCount)
            {
                msg = "物品不足，没能参加祭典。";
                return false;
            }
            PlayerStats.AddCoins(f.rewardCoins);
            for (int i = 0; i < f.rewardItems.Length; i++) InventoryManager.TryAdd(f.rewardItems[i], f.rewardCounts[i]);
            for (int i = 0; i < VillagerService.Count; i++)
            {
                if (s.affinity == null || i >= s.affinity.Length) break;
                s.affinity[i] = Mathf.Clamp(s.affinity[i] + f.affinityBonus, 0, VillagerService.MaxAffinity);
            }
            InventoryManager.SetFlag(FlagOf(f));
            s.Save();
            AudioService.PlaySfx("sfx_fest");
            msg = "参加了" + f.name + "！获得 " + f.rewardCoins + " 文谢礼，全体乡邻好感 +" + f.affinityBonus + "。";
            return true;
        }

        /// <summary>下一场祭典的说明（今天正逢则提示今日）。</summary>
        public static string NextText()
        {
            int today = SeasonWeatherService.Day;
            var f0 = ForDay(today);
            if (f0 != null) return (Done(f0) ? "今日祭典已参加：" : "今日祭典：") + f0.name;
            for (int d = 1; d <= 29; d++)
            {
                var f = ForDay(today + d);
                if (f != null) return "下一场祭典：" + f.name + "（" + d + " 天后）";
            }
            return "";
        }

        // ------------------------------------------------------------ 节日小游戏（30 秒投壶）
        public const float MiniGameSeconds = 30f;

        public static string MgFlag(FestivalDef f) => f == null ? "" : "fest_mg_" + SeasonWeatherService.Year + "_" + f.season;
        public static bool MgDone(FestivalDef f) => f != null && InventoryManager.HasFlag(MgFlag(f));

        public static bool CanPlayMiniGame(FestivalDef f, out string reason)
        {
            reason = "";
            if (f == null) { reason = "今日没有祭典。"; return false; }
            if (!IsToday(f)) { reason = f.name + "是在本季第 " + f.dayOfSeason + " 天举办。"; return false; }
            if (!IsOpenNow) { reason = "祭典小游戏在 9:00–17:00 开放。"; return false; }
            if (MgDone(f)) { reason = "今年的" + f.name + "小游戏奖励已经领过了。"; return false; }
            return true;
        }

        /// <summary>小游戏结算：命中次数越多，铜钱与临川祭券越多（祭券每日最多 3 张）。至少命中 1 次才计成绩。</summary>
        public static bool TryBonus(FestivalDef f, int score, out string msg)
        {
            if (!CanPlayMiniGame(f, out msg)) return false;
            if (score <= 0) { msg = "一箭未中……调整手感再来一次吧。"; return false; }
            int coins = 30 + score * 15;
            int tickets = Mathf.Clamp(score, 1, 3);
            if (!InventoryManager.CanAdd("FEST_TICKET", tickets)) { msg = "行囊已满，放不下临川祭券。"; return false; }
            PlayerStats.AddCoins(coins);
            InventoryManager.TryAdd("FEST_TICKET", tickets);
            InventoryManager.SetFlag(MgFlag(f));
            var s = GameStateManager.EnsureInstance();
            s.EnsureDefaults();
            s.Save();
            AudioService.PlaySfx("sfx_fest");
            msg = "投中 " + score + " 箭！小游戏奖励 " + coins + " 文与临川祭券 ×" + tickets + "。";
            return true;
        }

        // ------------------------------------------------------------ 祭典限定兑换（每季 2 件，限一次）
        static readonly (string itemId, int count, int cost)[][] Exchanges =
        {
            new[] { ("SD_ZHUYU", 1, 4), ("FERT_GOOD", 2, 3) },
            new[] { ("SD_SHATANG", 1, 4), ("BAIT", 5, 2) },
            new[] { ("MIN_WHITE_JADE", 1, 5), ("SD_YAO", 1, 4) },
            new[] { ("CONS_HUANSHEN", 1, 5), ("MIN_FIVE_JADE", 1, 6) },
        };

        public static (string itemId, int count, int cost)[] ExchangeOf(int season)
        {
            if (season < 0 || season >= Exchanges.Length) return new (string, int, int)[0];
            return Exchanges[season];
        }

        public static string ExFlag(int season, int index) => "fest_ex_" + SeasonWeatherService.Year + "_" + season + "_" + index;
        public static bool ExDone(int season, int index) => InventoryManager.HasFlag(ExFlag(season, index));

        public static bool CanExchange(int season, int index, out string reason)
        {
            reason = "";
            var f = FindBySeason(season);
            if (f == null) { reason = "本季没有祭典。"; return false; }
            if (!IsToday(f)) { reason = "限定兑换只在" + f.name + "当天开放。"; return false; }
            if (!IsOpenNow) { reason = "限定兑换在 9:00–17:00 开放。"; return false; }
            var arr = ExchangeOf(season);
            if (index < 0 || index >= arr.Length) { reason = "没有这件限定物品。"; return false; }
            if (ExDone(season, index)) { reason = "今年已经兑换过了，明年再来吧。"; return false; }
            int have = InventoryManager.CountOf("FEST_TICKET");
            if (have < arr[index].cost) { reason = "临川祭券不足（需 " + arr[index].cost + " 张，现有 " + have + " 张）。"; return false; }
            if (!InventoryManager.CanAdd(arr[index].itemId, arr[index].count)) { reason = "行囊已满，放不下兑换的物品。"; return false; }
            return true;
        }

        public static bool TryExchange(int season, int index, out string msg)
        {
            if (!CanExchange(season, index, out msg)) return false;
            var arr = ExchangeOf(season);
            var ex = arr[index];
            InventoryManager.Remove("FEST_TICKET", ex.cost);
            InventoryManager.TryAdd(ex.itemId, ex.count);
            InventoryManager.SetFlag(ExFlag(season, index));
            var s = GameStateManager.EnsureInstance();
            s.EnsureDefaults();
            s.Save();
            AudioService.PlaySfx("sfx_buy");
            msg = "用 " + ex.cost + " 张临川祭券换到了「" + ItemDatabase.FullName(ex.itemId) + "」×" + ex.count + "。";
            return true;
        }
    }
}
