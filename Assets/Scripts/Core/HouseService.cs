using UnityEngine;

namespace Shanhai
{
    public class HouseDef
    {
        public string id;
        public string name;
        public string mapId;
        public int[] residents;       // 固定住户（阿满婚后动态改归归庐）
        public string note;           // 关系备注
    }

    /// <summary>
    /// 村民住宅、合住与关系：15 位村民各有住处；阿伯与小满爷孙同住，柳婶与柳先生姐弟，
    /// 阿桑与阿满干姐妹；阿满婚后搬入归庐。只读静态表（v6 不升存档）。
    /// </summary>
    public static class HouseService
    {
        public const string Guilu = "guilu";
        public const string AmanNpcMarriedHouse = "guilu";

        static readonly HouseDef[] houses =
        {
            new HouseDef { id = "guilu", name = "归庐", mapId = "farm", residents = new int[0], note = "录师的家；阿满婚后搬入同住" },
            new HouseDef { id = "ahe_house", name = "村长老宅", mapId = "village", residents = new[] { 0 }, note = "阿禾独居，村长祖屋" },
            new HouseDef { id = "asang_house", name = "阿桑家", mapId = "village", residents = new[] { 2 }, note = "母亲留下的院子，阿桑独居" },
            new HouseDef { id = "liu_teacher_house", name = "村塾后院小屋", mapId = "village", residents = new[] { 3 }, note = "柳先生独居；姐姐柳婶在临川" },
            new HouseDef { id = "aman_house", name = "花圃小院", mapId = "village", residents = new[] { 5 }, note = "阿满独居，婚后搬往归庐" },
            new HouseDef { id = "cenbo_cabin", name = "林中小屋", mapId = "forest", residents = new[] { 1 }, note = "守林人岑伯独居" },
            new HouseDef { id = "fox_shrine", name = "狐祠", mapId = "forest", residents = new[] { 4 }, note = "青丘狐阿绯栖身之处" },
            new HouseDef { id = "liu_aunt_home", name = "拾穗杂货后院", mapId = "city", residents = new[] { 6 }, note = "柳婶守铺独居" },
            new HouseDef { id = "tie_home", name = "铁匠铺后院", mapId = "city", residents = new[] { 7 }, note = "铁叔独居" },
            new HouseDef { id = "lu_home", name = "木工坊后院", mapId = "city", residents = new[] { 8 }, note = "鲁师傅独居" },
            new HouseDef { id = "shen_home", name = "博古斋后院", mapId = "city", residents = new[] { 9 }, note = "沈先生独居" },
            new HouseDef { id = "su_home", name = "回春堂后院", mapId = "city", residents = new[] { 10 }, note = "苏先生独居" },
            new HouseDef { id = "heng_home", name = "山海食肆后院", mapId = "city", residents = new[] { 11 }, note = "阿蘅独居；小满白天来帮工" },
            new HouseDef { id = "abo_home", name = "东门老街·阿伯家", mapId = "city", residents = new[] { 12, 13 }, note = "阿伯与小满祖孙同住" },
            new HouseDef { id = "chake_home", name = "茶座旁小院", mapId = "city", residents = new[] { 14 }, note = "茶客独居" },
        };

        // 各人熄灯上床的时间（当日分钟，22:00=1320 / 23:00=1380 / 24:00=1440 / 次日 1:00=1500）
        static readonly int[] sleepMinutes =
        {
            1320, 1320, 1380, 1380, 1500, 1380, 1320, 1320, 1320, 1440, 1380, 1440, 1320, 1380, 1500,
        };

        public static int SleepMinute(int npc)
        {
            if (npc < 0 || npc >= sleepMinutes.Length) return 1380;
            return sleepMinutes[npc];
        }

        public static string SleepClockText(int npc)
        {
            int m = SleepMinute(npc);
            return string.Format("{0:00}:{1:00}", (m / 60) % 24, m % 60);
        }

        static readonly string[] relationTexts =
        {
            "阿桑（邻里）、录师（村长 / 引路人）",                                  // 0 阿禾
            "阿绯（守望者与青丘狐·忘年交）、苏先生（老相识）、阿桑（采药同行）",       // 1 岑伯
            "阿满（干姐妹）、苏先生（半师半友）、岑伯（采药同行）、阿禾（邻里）",       // 2 阿桑
            "柳婶（姐姐）",                                                        // 3 柳先生
            "岑伯（守望者·忘年交）",                                               // 4 阿绯
            "阿桑（干姐妹）、录师（{romance}）",                                    // 5 阿满
            "柳先生（弟弟）、阿蘅（街坊牌搭子）",                                   // 6 柳婶
            "鲁师傅（邻铺老友）",                                                  // 7 铁叔
            "铁叔（邻铺老友）",                                                    // 8 鲁师傅
            "茶客（知交旧友）",                                                    // 9 沈先生
            "阿桑（半师半友）、岑伯（老相识）",                                     // 10 苏先生
            "柳婶（街坊牌搭子）、小满（店里帮工）",                                 // 11 阿蘅
            "小满（祖孙同住）",                                                    // 12 阿伯
            "阿伯（祖孙同住）、阿蘅（帮工东家）、柳婶（老街坊）",                   // 13 小满
            "沈先生（知交旧友）",                                                  // 14 茶客
        };

        public static HouseDef[] All => houses;

        public static string MapTitle(string mapId)
        {
            switch (mapId)
            {
                case "village": return "招摇村";
                case "forest": return "青丘林";
                case "city": return "临川市";
                case "farm": return "归庐农场";
            }
            return mapId;
        }

        public static HouseDef Find(string id)
        {
            for (int i = 0; i < houses.Length; i++) if (houses[i].id == id) return houses[i];
            return null;
        }

        /// <summary>该村民当前住哪处住宅（阿满婚后归归庐）。</summary>
        public static HouseDef HomeOf(int npc)
        {
            if (npc == 5 && RomanceService.IsMarried(5)) return Find(Guilu);
            for (int i = 0; i < houses.Length; i++)
                if (houses[i].residents != null)
                    for (int j = 0; j < houses[i].residents.Length; j++)
                        if (houses[i].residents[j] == npc) return houses[i];
            return Find("ahe_house");
        }

        public static string HomePlaceText(int npc)
        {
            var h = HomeOf(npc);
            if (h == null) return "家中";
            return h.name + "（" + MapTitle(h.mapId) + "）";
        }

        /// <summary>手札好感页：住处行。</summary>
        public static string HouseLine(int npc)
        {
            var h = HomeOf(npc);
            if (h == null) return "住处：未知";
            string line = "住处：" + h.name + "（" + MapTitle(h.mapId) + "） · 约" + SleepClockText(npc) + "就寝";
            if (h.id == "guilu")
                return line + " · 同住：录师" + (RomanceService.IsMarried(5) && npc == 5 ? "（夫君 / 伴侣）" : "");
            string co = "";
            if (h.residents != null && h.residents.Length > 1)
            {
                for (int i = 0; i < h.residents.Length; i++)
                {
                    if (h.residents[i] == npc) continue;
                    if (co.Length > 0) co += "、";
                    var p = VillagerService.Get(h.residents[i]);
                    co += p != null ? p.name : "街坊";
                }
            }
            return line + (co.Length > 0 ? " · 同住：" + co : " · 独居");
        }

        public static string RelationsLine(int npc)
        {
            if (npc < 0 || npc >= relationTexts.Length) return "";
            string t = relationTexts[npc];
            if (t.Contains("{romance}"))
            {
                string stage = RomanceService.StageName(npc);
                t = t.Replace("{romance}", stage);
            }
            return "关系：" + t;
        }

        public static string SleepText(int npc)
        {
            if (npc == 5 && RomanceService.IsMarried(5)) return "已回归庐歇下";
            var h = HomeOf(npc);
            if (h == null) return "已回家歇下";
            switch (h.id)
            {
                case "fox_shrine": return "在狐祠歇息";
                case "cenbo_cabin": return "已回林中小屋歇下";
                case "liu_aunt_home": return "杂货店打烊歇下了";
                case "tie_home": return "铁匠铺熄火歇下了";
                case "lu_home": return "木工坊收工歇下了";
                case "shen_home": return "博古斋闭门歇下了";
                case "su_home": return "回春堂闭馆歇下了";
                case "heng_home": return "食肆后院歇下了";
                case "abo_home": return "已回老街屋里歇下";
                case "chake_home": return "已回茶座小院歇下";
                case "liu_teacher_house": return "已回村塾后院小屋歇下";
                default: return "已回" + h.name + "歇下";
            }
        }
    }
}
