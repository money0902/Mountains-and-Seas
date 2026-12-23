using System;
using UnityEngine;

namespace Shanhai
{
    public class VillagerProfile
    {
        public int index;
        public string name;
        public string identity;
        public string persona;
        public string[] low;
        public string[] mid;
        public string[] high;
        public string[] loved;      // 最爱的礼物（好感 ×2）
        public string[] liked;      // 喜欢的礼物（好感 ×1.5）
        public string disliked;     // 不喜欢的礼物（好感 -4）
        public string[] hated;      // 讨厌的礼物（好感 -8）
        public int birthdaySeason;  // 生日：季节 0 春 / 1 夏 / 2 秋 / 3 冬（C1）
        public int birthdayDay;     // 生日：该季第几天（1–28）
    }

    public enum GiftTier { Hates = 0, Dislikes = 1, Neutral = 2, Likes = 3, Loves = 4 }

    /// <summary>
    /// 15 位村民的设定、好感、每日聊天与送礼。
    /// 好感 0–250，每 25 点 1 心；每日首次聊天 +6。
    /// 送礼：每件物品有各自基础好感（GiftService），最爱 ×2，讨厌 -4；每人每日 1 份、每 7 日 2 份。
    /// C1：每位村民有生日（季节 + 第几天），生日当天送礼好感 ×3。
    /// </summary>
    public static class VillagerService
    {
        public const int Count = 15;
        public const int MaxAffinity = 250;
        public const int PerHeart = 25;
        public const int DailyGain = 6;
        public const int DailyGiftLimit = 1;
        public const int WeeklyGiftLimit = 2;
        public const int DislikedPenalty = 4;
        public const int HatedPenalty = 8;
        public const int BirthdayBlessGain = 12;

        public static readonly VillagerProfile[] All =
        {
            new VillagerProfile { index = 0, name = "阿禾", identity = "招摇村 · 村长",
                persona = "在招摇村当了三十年村长的阿禾，说话温和却有分量，谁家有个大小事都愿意找她拿主意。她把你祖父当年留下的归庐看得比什么都重，也最盼着新来的录师能把《山海经》里的异兽一只只录回来。",
                low = new[] { "新来的录师吧？我叫阿禾，招摇村的事，往后只管来找我。", "村口那口老井、田埂那条道，都是归庐的老邻居，你慢慢就熟了。" },
                mid = new[] { "你回来啦？灶上还温着半块麦饼，别饿着。", "种地没有巧，翻土、浇水、等它长；做村长也一样，急不得。" },
                high = new[] { "归庐交到你手里，我瞧着放心。", "有空来田埂上坐坐，我给你讲讲你祖父当年录异兽的事。" },
                loved = new[] { "CONS_BREAD", "FRG_SHOOT", "CRP_POTATO" }, liked = new[] { "FD_ZHOU", "FRG_SHATANG", "CRP_CORN" }, hated = new[] { "FRG_MUSHROOM_R" }, disliked = "MAT_FIBER" , birthdaySeason = 0, birthdayDay = 5},
            new VillagerProfile { index = 1, name = "岑伯", identity = "青丘林 · 守林人",
                persona = "守了半辈子青丘林的老人，寡言，惜草木，提到古树时会多话。",
                low = new[] { "林子里路滑，别乱踩药草。", "古树不许砍，记住了。" },
                mid = new[] { "你身上有书里的墨气，我闻得出来。", "迷谷林的树到了夜里会发光，别怕。" },
                high = new[] { "这片林子认你了，往后它护着你。", "守着古树的人，终究也会被古树记住。" },
                loved = new[] { "FRG_MIGU", "MAT_MIGU_WOOD", "FRG_RED_ZHII" }, liked = new[] { "FRG_ZHUYU", "MAT_BAMBOO", "FRG_FERN" }, hated = new[] { "MIN_COAL" }, disliked = "MAT_HARDWOOD" , birthdaySeason = 0, birthdayDay = 12},
            new VillagerProfile { index = 2, name = "阿桑", identity = "招摇村 · 采药姑娘",
                persona = "背着竹篓采药的姑娘，性子爽利，认得满山药草，常去回春堂送药。",
                low = new[] { "让一让，我篓里的药草不能挤。", "你也认得药草？那说说看这是哪一味。" },
                mid = new[] { "村后药田的花开了，你若得闲可以去看看。", "回春堂的苏先生收药，价钱公道。" },
                high = new[] { "下次进林子，我带你认药去。", "你身上的墨香配上青草气，倒挺好闻。" },
                loved = new[] { "FRG_ZHUYU", "FRG_PINCAO", "MIN_CINNABAR" }, liked = new[] { "FRG_DANDELION", "FRG_WHITE_ZHII", "CONS_SPRING" }, hated = new[] { "FRG_MUSHROOM_R", "MAT_INK_ESSENCE" }, disliked = "MIN_COAL" , birthdaySeason = 0, birthdayDay = 20},
            new VillagerProfile { index = 3, name = "柳先生", identity = "招摇村 · 教书先生",
                persona = "在村里教孩童识字的老先生，斯文，爱掉书袋，对《山海经》的古本很感兴趣。",
                low = new[] { "后生，字要一笔一画写。", "《山海经》里写的奇兽，未必都是虚的。" },
                mid = new[] { "你祖父从前也常与我谈书，一晃好些年。", "南山经开篇便是招摇山，你可知其故？" },
                high = new[] { "若得空，可否把那厚册借我翻上几页？", "后继有人，老夫心里欢喜。" },
                loved = new[] { "CURI_PAGE", "CURI_BAMBOO", "CONS_PINCHA" }, liked = new[] { "FD_ZHOU", "CURI_TALLY", "FRG_ZHUYU" }, hated = new[] { "MIN_COAL" }, disliked = "FRG_LEEK" , birthdaySeason = 0, birthdayDay = 27},
            new VillagerProfile { index = 4, name = "阿绯", identity = "青丘林 · 狐祠的青丘狐",
                persona = "栖在狐祠的青丘狐，化成人形时爱捉弄人，其实心软；语气灵动，偶尔带点古意。",
                low = new[] { "咦，新来的录师？你身上有云笺的气味。", "狐祠的供果，可别偷吃。" },
                mid = new[] { "你倒比上一位录师有趣些，肯陪我说这么多话。", "青丘的月色好，可惜如今看月亮的人少了。" },
                high = new[] { "我在你衣袖上系了根狐毛，山里的精怪会给你让路。", "下回进林子，记得先来祠前唤我一声。" },
                loved = new[] { "MAT_FOX_TAIL", "FRG_YAOCAO", "FD_GAO" }, liked = new[] { "FRG_SHATANG", "CRP_STRAWBERRY", "CURI_RUB" }, hated = new[] { "FRG_LEEK", "MAT_SONGZHI" }, disliked = "MIN_CINNABAR" , birthdaySeason = 1, birthdayDay = 7},
            new VillagerProfile { index = 5, name = "阿满", identity = "招摇村 · 卖花姑娘",
                persona = "村口卖花的年轻姑娘，声音清脆，喜欢热闹和漂亮东西，对城里的新鲜事很好奇。",
                low = new[] { "买一枝花吗？今早刚摘的！", "城里是不是有好多稀罕物件呀？" },
                mid = new[] { "你的衣服颜色真好看，配这枝最合适。", "阿桑姐常送我药草，我回赠她花。" },
                high = new[] { "喏，这枝最好看的留给你，不许推辞。", "等你有空，带我去临川看看好不好？" },
                loved = new[] { "FRG_YAOCAO", "CONS_XINGXINGGUO", "FRG_BERRY" }, liked = new[] { "FD_PIE", "FD_TANG", "CRP_STRAWBERRY" }, hated = new[] { "MAT_FIBER", "FRG_MUSHROOM_R" }, disliked = "MAT_STONE" , birthdaySeason = 1, birthdayDay = 15},
            new VillagerProfile { index = 6, name = "柳婶", identity = "拾穗杂货店主",
                persona = "精打细算的杂货店主，嘴快心热，把种子、干粮与零碎都记在账上。",
                low = new[] { "买种子就买种子，别在架子上乱摸。", "概不赊账，这是我柳婶的规矩。" },
                mid = new[] { "田里要什么种子，只管来我这儿挑。", "你回来啦？我还给你留了点山泉。" },
                high = new[] { "往后缺钱了先来我这搭把手，算工钱。", "归庐的孩子，我看着长大的。" },
                loved = new[] { "CONS_SPRING", "FD_ZHOU", "FRG_SHATANG" }, liked = new[] { "CONS_BREAD", "CRP_POTATO", "FRG_SHOOT" }, hated = new[] { "FRG_MUSHROOM_R", "MAT_STONE" }, disliked = "FRG_DANDELION" , birthdaySeason = 1, birthdayDay = 22},
            new VillagerProfile { index = 7, name = "铁叔", identity = "临川铁匠铺店主",
                persona = "铁匠铺的掌柜，嗓门大、性子直，认手艺不认人。",
                low = new[] { "要打铁还是买锭？别站在风口挡光。", "木斧砍不动大石头，趁早来升级。" },
                mid = new[] { "你那把斧子我认得，是该升铜了。", "炉火够旺，什么矿都能炼。" },
                high = new[] { "以后玉斧的苗子，我替你留着。", "你一进铺子，我就知道有活干了。" },
                loved = new[] { "MIN_IRON", "MIN_COAL", "MIN_COPPER_BAR" }, liked = new[] { "MIN_COPPER", "MAT_STONE", "CONS_CHIZHI" }, hated = new[] { "FRG_DANDELION" }, disliked = "FRG_BERRY" , birthdaySeason = 1, birthdayDay = 28},
            new VillagerProfile { index = 8, name = "鲁师傅", identity = "临川木工坊店主",
                persona = "手艺极好的老木匠，话少，说到木料就停不下来。",
                low = new[] { "木料在那边，按牌价称。", "青檀木要挑纹路直的，别只图便宜。" },
                mid = new[] { "打家具的木头我都收，越好的料越有去处。", "你这孩子，倒懂木头的脾气。" },
                high = new[] { "哪天想给归庐添件家具，带料来找我。", "好木要慢慢干，好匠要慢慢磨，你也是。" },
                loved = new[] { "MAT_HARDWOOD", "MAT_QINGTAN", "MAT_BAMBOO" }, liked = new[] { "MAT_WOOD", "MAT_MIGU_WOOD", "CURI_BAMBOO" }, hated = new[] { "FRG_MUSHROOM_R" }, disliked = "FRG_FERN" , birthdaySeason = 2, birthdayDay = 6},
            new VillagerProfile { index = 9, name = "沈先生", identity = "博古斋店主",
                persona = "博古斋的沈先生，说话慢条斯理带点神秘，爱谈古物与书页间漏出来的东西。",
                low = new[] { "随便看看，只是别碰落了灰的架子。", "书里带出来的东西，我这儿只收三件，卖完要等明日。" },
                mid = new[] { "听说了吗？回流柜里的货一休息便换一批。", "古物会自己挑人，看来你被挑中了。" },
                high = new[] { "有些东西，是先记得你，再被你拾到的。", "下回有好货，我替你留一件。" },
                loved = new[] { "CURI_DING", "CURI_JIA", "CURI_BRUSH" }, liked = new[] { "CURI_PAGE", "CURI_BAMBOO", "CONS_PINCHA" }, hated = new[] { "MIN_COAL" }, disliked = "FRG_MUSHROOM_B" , birthdaySeason = 2, birthdayDay = 14},
            new VillagerProfile { index = 10, name = "苏先生", identity = "回春堂店主",
                persona = "回春堂的坐堂先生，温和有礼，讲养生，惜病患，说话爱引药性。",
                low = new[] { "身子要紧，累了就来抓副药。", "这味草止血，那味草安神，莫要弄混。" },
                mid = new[] { "山野里采来的草药，我这儿都收。", "体力若乏，山楂丸与回神散都备着。" },
                high = new[] { "你气色比上回好多了，可见有好好歇息。", "若哪天受了伤，记得先来回春堂。" },
                loved = new[] { "MAT_YPEI", "FRG_WHITE_ZHII", "CONS_CHIZHI" }, liked = new[] { "FRG_DANDELION", "FRG_PLANTIAN", "FRG_PINCAO" }, hated = new[] { "MAT_INK_ESSENCE" }, disliked = "FRG_MUSHROOM_R" , birthdaySeason = 2, birthdayDay = 21},
            new VillagerProfile { index = 11, name = "阿蘅", identity = "山海食肆店主",
                persona = "食肆的掌勺人，爽利热情，把吃食看得比什么都重，爱用菜品说人。",
                low = new[] { "吃饭就坐下，别在门口堵着！", "书里来的食材我也收，价钱照给。" },
                mid = new[] { "累了吧？来碗热汤，比什么都强。", "田里种出的萝卜和青菜，我全要。" },
                high = new[] { "今日新熬了甜汤，先给你留了一碗。", "你这孩子，就该多吃点。" },
                loved = new[] { "FD_SASHIMI", "FSH_CHIRU", "MAT_CASSIA" }, liked = new[] { "FSH_CARP", "FSH_CRAB", "FD_SOUP" }, hated = new[] { "FRG_MUSHROOM_R" }, disliked = "MAT_INK_ESSENCE" , birthdaySeason = 2, birthdayDay = 27},
            new VillagerProfile { index = 12, name = "街坊·阿伯", identity = "临川市街坊",
                persona = "在东门老街住了几十年的阿伯，爱看热闹，记性好，一张嘴能把整条街的事说完。",
                low = new[] { "小年轻，走路看着点车。", "这条街几十年没变过样喽。" },
                mid = new[] { "博古斋里头总有些看不懂的老物件。", "有事就问，这条街我没不知道的。" },
                high = new[] { "你这娃儿，像我年轻时候的邻居。", "老街的事，往后我也只说给你听。" },
                loved = new[] { "CURI_XUN", "CURI_TALLY", "CONS_PINCHA" }, liked = new[] { "CURI_ZONG", "FD_PIE", "CONS_SPRING" }, hated = new[] { "FRG_MUSHROOM_B" }, disliked = "MAT_SONGZHI" , birthdaySeason = 3, birthdayDay = 8},
            new VillagerProfile { index = 13, name = "街坊·小满", identity = "临川市街坊",
                persona = "在食肆帮忙、爱笑的姑娘，热心肠，对归庐的新主人充满好奇。",
                low = new[] { "你是归庐的新主人吧？我听阿伯说了！", "新出锅的野莓酥最好吃，快来尝尝呀。" },
                mid = new[] { "乡下现在是什么样子？油菜花开了吗？", "下次来食肆，我请你喝山泉。" },
                high = new[] { "等忙完这阵，我也想去青禾坳看看。", "认识你真好，这条街都热闹了些。" },
                loved = new[] { "FD_PIE", "CONS_XINGXINGGUO", "FRG_BERRY" }, liked = new[] { "FD_STARDRINK", "FD_BERRYJELLY", "CRP_STRAWBERRY" }, hated = new[] { "FRG_MUSHROOM_R" }, disliked = "MAT_FIBER" , birthdaySeason = 3, birthdayDay = 16},
            new VillagerProfile { index = 14, name = "街坊·茶客", identity = "临川市街坊",
                persona = "常在街心广场喝茶的老茶客，见多识广，说话慢悠悠，喜欢提点年轻人。",
                low = new[] { "小友，茶要趁热，话要趁早。", "铁匠铺升工具，木工坊收材料，缺钱就往那两家去。" },
                mid = new[] { "我看人还算准，你是个能守住归庐的。", "这城里的店，各有各的规矩，摸清了就好办。" },
                high = new[] { "来，陪我饮一杯，今儿这茶正香。", "你既肯听老头子唠叨，便多说几句。" },
                loved = new[] { "CONS_PINCHA", "FRG_WHITE_ZHII", "CURI_ZONG" }, liked = new[] { "CONS_SPRING", "FD_BOGUTEA", "CURI_CHESS" }, hated = new[] { "MIN_COAL" }, disliked = "FRG_MUSHROOM_B" , birthdaySeason = 3, birthdayDay = 24},
        };

        public static VillagerProfile Get(int i) => All[Mathf.Clamp(i, 0, Count - 1)];

        // ------------------------------------------------------------ C1 生日
        /// <summary>某天（从 1 起的累计天数）是哪个季节的第几天。</summary>
        public static void SeasonDayOf(int day, out int season, out int dayOfSeason)
        {
            int d = Mathf.Max(1, day) - 1;
            dayOfSeason = d % SeasonWeatherService.DaysPerSeason + 1;
            season = (d / SeasonWeatherService.DaysPerSeason) % SeasonWeatherService.SeasonsPerYear;
        }

        public static bool IsBirthdayOn(int i, int day)
        {
            var p = Get(i);
            SeasonDayOf(day, out int sea, out int dos);
            return p.birthdaySeason == sea && p.birthdayDay == dos;
        }

        public static bool IsBirthdayToday(int i) => IsBirthdayOn(i, Today);
        public static bool IsBirthdayTomorrow(int i) => IsBirthdayOn(i, Today + 1);

        public static string BirthdayText(int i)
        {
            var p = Get(i);
            return SeasonWeatherService.SeasonNames[p.birthdaySeason] + " · 第 " + p.birthdayDay + " 天";
        }

        /// <summary>今天过生日的村民名字（没有则返回 null）。</summary>
        public static string TodayBirthdayNames()
        {
            string names = null;
            for (int i = 0; i < Count; i++)
                if (IsBirthdayToday(i)) names = names == null ? Get(i).name : names + "、" + Get(i).name;
            return names;
        }

        /// <summary>明天过生日的村民名字（没有则返回 null）。</summary>
        public static string TomorrowBirthdayNames()
        {
            string names = null;
            for (int i = 0; i < Count; i++)
                if (IsBirthdayTomorrow(i)) names = names == null ? Get(i).name : names + "、" + Get(i).name;
            return names;
        }

        static GameStateManager State => GameStateManager.EnsureInstance();

        public static int Affinity(int i)
        {
            var s = State; s.EnsureDefaults();
            i = Mathf.Clamp(i, 0, Count - 1);
            return Mathf.Clamp(s.affinity[i], 0, MaxAffinity);
        }

        public static int Hearts(int i) => Mathf.Clamp(Affinity(i) / PerHeart, 0, 10);

        public static int Today { get { var s = State; s.EnsureDefaults(); return s.day; } }

        public static bool TalkedToday(int i)
        {
            var s = State; s.EnsureDefaults();
            i = Mathf.Clamp(i, 0, Count - 1);
            return s.lastTalkDay[i] == s.day;
        }

        /// <summary>每日首次与某位村民聊天：好感 +6（封顶 250），并保存。</summary>
        public static bool Talk(int i, out int gained)
        {
            gained = 0;
            var s = State; s.EnsureDefaults();
            i = Mathf.Clamp(i, 0, Count - 1);
            if (s.lastTalkDay[i] == s.day) return false;
            s.lastTalkDay[i] = s.day;
            int before = s.affinity[i];
            int gain = DailyGain + ((i == RomanceService.AmanIndex && RomanceService.IsMarried(i)) ? RomanceService.MarriedDailyBonus : 0);
            s.affinity[i] = Mathf.Clamp(before + gain, 0, MaxAffinity);
            gained = s.affinity[i] - before;
            if (gained > 0) PlayerStats.NoteAffinity(gained);
            s.Save();
            return gained > 0;
        }

        /// <summary>直接增减好感（任务奖励用），返回实际变化量。</summary>
        public static int AddAffinity(int i, int delta)
        {
            var s = State; s.EnsureDefaults();
            i = Mathf.Clamp(i, 0, Count - 1);
            int before = Mathf.Clamp(s.affinity[i], 0, MaxAffinity);
            s.affinity[i] = Mathf.Clamp(before + delta, 0, MaxAffinity);
            int d = s.affinity[i] - before;
            if (d != 0) PlayerStats.NoteAffinity(d);
            return d;
        }

        // ------------------------------------------------------------ 送礼（星露谷式：每日每人 1 次、每 7 日 2 份）
        static int WeekOf(int day) => (Mathf.Max(1, day) - 1) / 7;

        public static bool GiftedToday(int i)
        {
            var s = State; s.EnsureDefaults();
            i = Mathf.Clamp(i, 0, Count - 1);
            return s.lastGiftDay[i] == s.day;
        }

        /// <summary>本周（每 7 天为一周）已送给该村民的份数。</summary>
        public static int GiftsThisWeek(int i)
        {
            var s = State; s.EnsureDefaults();
            i = Mathf.Clamp(i, 0, Count - 1);
            if (s.giftWeek[i] != WeekOf(s.day)) return 0;
            return Mathf.Clamp(s.giftWeekCount[i], 0, WeeklyGiftLimit);
        }

        /// <summary>今天还能不能送（每人每天 1 份）。</summary>
        public static bool CanGiftToday(int i, out string reason)
        {
            reason = null;
            var p = Get(i);
            if (GiftedToday(i)) { reason = p.name + "今天已经收过礼了，明日再来吧。"; return false; }
            if (GiftsThisWeek(i) >= WeeklyGiftLimit) { reason = "这周已经给" + p.name + "送过两份礼物了（每周上限 2 份）。"; return false; }
            return true;
        }

        /// <summary>五档礼物判定：讨厌 &gt; 最爱 &gt; 喜欢 &gt; 不喜欢 &gt; 普通。</summary>
        public static GiftTier TierOf(int i, string itemId)
        {
            var p = Get(i);
            string bid = ItemDatabase.BaseId(itemId);
            if (p.hated != null && Array.IndexOf(p.hated, bid) >= 0) return GiftTier.Hates;
            if (p.loved != null && Array.IndexOf(p.loved, bid) >= 0) return GiftTier.Loves;
            if (p.liked != null && Array.IndexOf(p.liked, bid) >= 0) return GiftTier.Likes;
            if (p.disliked == bid) return GiftTier.Dislikes;
            return GiftTier.Neutral;
        }

        public static string GiftTierName(GiftTier t)
        {
            switch (t)
            {
                case GiftTier.Loves: return "最爱";
                case GiftTier.Likes: return "喜欢";
                case GiftTier.Dislikes: return "不喜欢";
                case GiftTier.Hates: return "讨厌";
            }
            return "普通";
        }

        /// <summary>是否已通过送礼了解该村民对这件物品的喜好（旗标 gk_&lt;npc&gt;_&lt;item&gt;）。</summary>
        public static bool KnowsPref(int i, string itemId)
            => InventoryManager.HasFlag("gk_" + Mathf.Clamp(i, 0, Count - 1) + "_" + ItemDatabase.BaseId(itemId));

        /// <summary>这件物品对该村民的五档好感（含生日 ×3）。用于界面预览与实际结算。</summary>
        public static int PreviewAffinityTier(int i, string itemId, out GiftTier tier, out int baseVal)
        {
            tier = TierOf(i, itemId);
            baseVal = GiftService.BaseValue(itemId);
            int delta;
            switch (tier)
            {
                case GiftTier.Loves: delta = baseVal * 2; break;
                case GiftTier.Likes: delta = Mathf.CeilToInt(baseVal * 1.5f); break;
                case GiftTier.Dislikes: delta = -DislikedPenalty; break;
                case GiftTier.Hates: delta = -HatedPenalty; break;
                default: delta = baseVal; break;
            }
            // C1：生日当天送礼好感 ×3（负档不加倍）
            if (delta > 0 && IsBirthdayToday(i)) delta *= 3;
            return delta;
        }

        /// <summary>旧接口：最爱（×2）/ 讨厌（-4）/ 普通。内部走五档。</summary>
        public static int PreviewAffinity(int i, string itemId, out bool loved, out bool disliked)
        {
            int delta = PreviewAffinityTier(i, itemId, out GiftTier tier, out _);
            loved = tier == GiftTier.Loves;
            disliked = tier == GiftTier.Dislikes || tier == GiftTier.Hates;
            return delta;
        }

        static string GiftLine(string name, string fullName, GiftTier tier)
        {
            switch (tier)
            {
                case GiftTier.Loves: return name + "眼睛一亮：「" + fullName + "！正合我意！」";
                case GiftTier.Likes: return name + "眉眼弯弯：「" + fullName + "，多谢，我很喜欢。」";
                case GiftTier.Dislikes: return name + "顿了顿：「" + fullName + "……我用不太上。」";
                case GiftTier.Hates: return name + "脸色一沉：「你怎么把这东西拿来了？」";
            }
            return name + "收下了「" + fullName + "」";
        }

        /// <summary>送礼（五档好感）：调用方负责从行囊扣除 1 件。成功后写好感、收礼记录与已了解喜好旗标并保存。</summary>
        public static bool TryGift(int i, string itemId, out int gained, out GiftTier tier, out string msg)
        {
            gained = 0; tier = GiftTier.Neutral; msg = "";
            var def = ItemDatabase.Find(itemId);
            if (def == null) { msg = "没有这件物品。"; return false; }
            if (!GiftService.CanGift(def)) { msg = "「" + ItemDatabase.FullName(itemId) + "」不适合当作礼物。"; return false; }
            i = Mathf.Clamp(i, 0, Count - 1);
            if (!CanGiftToday(i, out string reason)) { msg = reason; return false; }
            var p = Get(i);
            var s = State; s.EnsureDefaults();

            int delta = PreviewAffinityTier(i, itemId, out tier, out _);
            int before = Mathf.Clamp(s.affinity[i], 0, MaxAffinity);
            s.affinity[i] = Mathf.Clamp(before + delta, 0, MaxAffinity);
            gained = s.affinity[i] - before;
            if (gained != 0) PlayerStats.NoteAffinity(gained);

            s.lastGiftDay[i] = s.day;
            int w = WeekOf(s.day);
            if (s.giftWeek[i] != w) { s.giftWeek[i] = w; s.giftWeekCount[i] = 0; }
            s.giftWeekCount[i] = Mathf.Clamp(s.giftWeekCount[i] + 1, 0, WeeklyGiftLimit);
            // 记下「已了解喜好」，供手札展示
            InventoryManager.SetFlag("gk_" + i + "_" + ItemDatabase.BaseId(itemId));
            s.Save();

            bool birthday = IsBirthdayToday(i) && delta > 0;
            string sign = gained >= 0 ? "+" + gained : gained.ToString();
            string full = ItemDatabase.FullName(itemId);
            string prefix = birthday ? "今日是" + p.name + "的生辰！" : "";
            msg = prefix + GiftLine(p.name, full, tier) + " 好感 " + sign
                + (birthday ? "（生辰 ×3）" : "")
                + (delta > 0 && gained <= 0 ? "（已达上限）" : "");
            return true;
        }

        /// <summary>生日当天在对话里送上祝福（每日一次）：好感 +BirthdayBlessGain，写旗标并保存。</summary>
        public static bool TryBirthdayBless(int i, string text, out int gained)
        {
            gained = 0;
            if (string.IsNullOrEmpty(text)) return false;
            i = Mathf.Clamp(i, 0, Count - 1);
            int today = Today;
            if (!IsBirthdayOn(i, today)) return false;
            if (!(text.Contains("生辰") || text.Contains("生日") || text.Contains("寿") || text.Contains("生快"))) return false;
            string flag = "bd_bless_" + today + "_" + i;
            if (InventoryManager.HasFlag(flag)) return false;
            InventoryManager.SetFlag(flag);
            gained = AddAffinity(i, BirthdayBlessGain);
            State.Save();
            return true;
        }

        /// <summary>AI 不可用时的本地好感兜底：按关键词粗判喜欢（+1）/ 不喜欢（-1）/ 普通（0）。</summary>
        public static int LocalMood(int i, string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return 0;
            string t = text;
            string[] pos = { "喜欢", "谢谢", "感谢", "好看", "真美", "可爱", "辛苦", "加油", "陪你", "想你", "开心", "厉害", "好吃", "温柔", "照顾", "帮你", "送给你", "一起", "真好", "太棒" };
            string[] neg = { "讨厌", "滚", "丑", "蠢", "烦死了", "闭嘴", "垃圾", "没用", "差劲", "无聊", "走开", "恶心", "笨蛋", "蠢货", "废物", "别来烦", "烦人", "讨厌你" };
            for (int k = 0; k < neg.Length; k++) if (t.Contains(neg[k])) return -1;
            for (int k = 0; k < pos.Length; k++) if (t.Contains(pos[k])) return 1;
            return 0;
        }

        /// <summary>村民性格化评论（ChatUI 展示 AI 心情标签用）。</summary>
        public static string MoodLabel(int i, int delta)
        {
            var p = Get(i);
            if (delta > 0) return p.name + "似乎很受用（好感 +" + delta + "）";
            if (delta < 0) return p.name + "似乎不太高兴（好感 " + delta + "）";
            return "";
        }

        static string Pick(string[] arr, string text)
        {
            if (arr == null || arr.Length == 0) return "……";
            // 优先按关键词挑一句，避免每次都完全相同
            if (!string.IsNullOrEmpty(text))
            {
                if (text.Contains("累") || text.Contains("体力")) return arr[0];
                if (text.Contains("田") || text.Contains("种") || text.Contains("庄稼")) return arr[Mathf.Min(1, arr.Length - 1)];
            }
            int seed = Mathf.Abs((text ?? "").GetHashCode()) + Mathf.FloorToInt(Time.unscaledTime * 7f);
            return arr[seed % arr.Length];
        }

        public static string LocalReply(int i, string text)
        {
            var p = Get(i);
            string t = text ?? "";
            if (i == RomanceService.AmanIndex && RomanceService.IsMarried(i))
            {
                if (t.Contains("再见") || t.Contains("走了")) return "早些回来，我给你留了花。";
                if (t.Contains("你好") || t.Contains("在吗") || t.Contains("嗨") || t.Contains("回来")) return "回来啦？今天的花我都给你留着呢。";
                if (t.Contains("喜欢") || t.Contains("爱")) return "……我也是。花都卖完了，就剩这一枝，给你的。";
                return "回来啦？今天的花我都给你留着呢。路上累了就早点回家。";
            }
            int a = Affinity(i);
            if (IsBirthdayToday(i) && (t.Contains("生辰") || t.Contains("生日") || t.Contains("寿") || t.Contains("生快")))
                return "（" + p.name + "眉眼弯弯）难得你还记着……这份心意我收下啦。";
            string[] arr = a < 60 ? p.low : (a < 150 ? p.mid : p.high);
            string line = Pick(arr, t);
            if (t.Contains("名字") || t.Contains("你是谁")) return "我叫" + p.name + "，" + p.identity + "。" + line;
            if (i == 0 && (t.Contains("任务") || t.Contains("帮忙") || t.Contains("委托") || t.Contains("公告栏") || t.Contains("指引") || t.Contains("谢谢")))
                return VillageQuestService.ChatHint(FestivalService.Today == null);
            if (i == 0 && t.Contains("异兽")) return VillageQuestService.BeastHint();
            if (t.Contains("山海经") || t.Contains("录师")) return "《山海经录》啊……" + line;
            if (t.Contains("云笺")) return "书灵云笺？那位大人许久没露面了。你替她好好看着这本书吧。";
            if (t.Contains("你好") || t.Contains("在吗") || t.Contains("嗨")) return "嗯，" + line;
            if (t.Contains("再见") || t.Contains("走了")) return "慢走。" + line;
            return line;
        }
    }
}
