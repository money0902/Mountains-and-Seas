using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    public class SchedSlot
    {
        public string map = "";      // 空 = 不在场（歇息）
        public Vector2 pos;
        public bool useBaked;        // true = 沿用场景里烘焙好的站位
        public string place = "";
        public bool atHome;          // 在家（隐藏，文案由 place 说明）
        public string shopId = "";   // 店铺室内站位所属店铺
        public string roomId = "";   // 非空 = 位于对应室内房间（村民住宅，同场景偏移区）
        public bool sleeping;        // 已上床睡下（仍显示在小人床上，但交谈/送礼关闭）
        public Vector2[] route;      // 非空 = 沿航点步行（带驻留）
        public bool loop;            // true = 走完航点后从头循环
        public string act = "";      // 停驻小动作：sweep/dry/fish/sell/exercise/work/chess/cards/chat/play/read
    }

    public class NpcSched
    {
        public SchedSlot[] slots = new SchedSlot[4]; // 0 清晨 / 1 白天 / 2 黄昏 / 3 夜晚（旧结构，保留兼容）
    }

    public class PlanSeg
    {
        public int from, to;         // 当日分钟 [from, to)
        public SchedSlot slot;
    }

    /// <summary>
    /// 村民作息（v0.6）：一周七日 + 天气变通 + 固定路线 + 祭典特殊行程 + 住宅回家。
    /// 优先级：祭典当天 > 阿禾主线指引 > 天气变通 > 周几特殊日 > 常规时间表 > 回家。
    /// 每名村民当天 6:00–次日 2:00 的时间表在 CompileDay 时一次性算好；NpcWalker 负责沿路点步行。
    /// </summary>
    public static class ScheduleService
    {
        const int M0600 = 360, M0640 = 400, M0700 = 420, M0730 = 450, M0800 = 480, M0830 = 510, M0900 = 540;
        const int M0930 = 570, M1000 = 600, M1030 = 630, M1100 = 660, M1200 = 720, M1300 = 780, M1330 = 810;
        const int M1500 = 900, M1600 = 960, M1630 = 990, M1700 = 1020, M1730 = 1050, M1800 = 1080, M1830 = 1110;
        const int M1900 = 1140, M1930 = 1170, M2000 = 1200, M2100 = 1260, M2130 = 1290, M2230 = 1350, M2630 = 1590;

        static readonly int[] FestivalVisitors = { 0, 2, 3, 5, 12, 13, 14 };

        public static bool IsFestivalVisitor(int npcIndex)
        {
            for (int i = 0; i < FestivalVisitors.Length; i++) if (FestivalVisitors[i] == npcIndex) return true;
            return false;
        }

        static Vector2 FestPos(int i)
        {
            switch (i)
            {
                case 0: return new Vector2(16.6f, 4.8f);
                case 2: return new Vector2(23.4f, 5.2f);
                case 3: return new Vector2(23.4f, 1.0f);
                case 5: return new Vector2(18.6f, 5.4f);
                case 12: return new Vector2(16.4f, 0.2f);
                case 13: return new Vector2(19.0f, 0.0f);
                case 1: return new Vector2(16.0f, 3.2f);
                case 4: return new Vector2(25.0f, 4.6f);
                default: return new Vector2(23.8f, 3.0f);
            }
        }

        // ------------------------------------------------------------ 槽位构造
        static SchedSlot P(string map, float x, float y, string place)
            => new SchedSlot { map = map, pos = new Vector2(x, y), place = place };

        static SchedSlot R(string map, string place, params float[] xy)
        {
            int n = xy.Length / 2;
            var pts = new Vector2[n];
            for (int i = 0; i < n; i++) pts[i] = new Vector2(xy[i * 2], xy[i * 2 + 1]);
            return new SchedSlot { map = map, pos = pts[n - 1], place = place, route = pts };
        }

        static SchedSlot RL(string map, string place, params float[] xy)
        {
            var s = R(map, place, xy);
            s.loop = true;
            return s;
        }

        static SchedSlot B(string shopId, string place)
            => new SchedSlot { map = "city", useBaked = true, shopId = shopId, place = place };

        /// <summary>在家：在自家屋内活动（屋内环线走动，玩家进屋可见可对话）。</summary>
        static SchedSlot Home(int npc)
        {
            var spec = HouseInteriorService.SpecOfNpc(npc);
            if (spec == null) return new SchedSlot { map = "", atHome = true, place = HouseService.SleepText(npc) };
            return new SchedSlot
            {
                map = spec.mapId, roomId = spec.roomId, pos = spec.patrol[0],
                route = spec.patrol, loop = true, place = HouseInteriorService.IndoorPlace(spec),
            };
        }

        /// <summary>在自家屋内，但用自定义文案说明此刻在做什么。</summary>
        static SchedSlot InHouse(int npc, string place)
        {
            var spec = HouseInteriorService.SpecOfNpc(npc);
            if (spec == null) return new SchedSlot { map = "", atHome = true, place = place };
            return new SchedSlot
            {
                map = spec.mapId, roomId = spec.roomId, pos = spec.patrol[0],
                route = spec.patrol, loop = true, place = place,
            };
        }

        /// <summary>上床睡下：走到床边停下，交谈与送礼关闭。</summary>
        static SchedSlot Sleep(int npc)
        {
            var spec = HouseInteriorService.SpecOfNpc(npc);
            if (spec == null) return new SchedSlot { map = "", sleeping = true, place = HouseService.SleepText(npc) };
            Vector2 bed = spec.bedPos;
            var home = HouseService.HomeOf(npc);
            if (home != null && home.residents != null && home.residents.Length > 1)
            {
                // 同住一间：床头左右各睡一边，避免两个人叠在同一个点上
                int idx = 0;
                for (int i = 0; i < home.residents.Length; i++) if (home.residents[i] == npc) { idx = i; break; }
                bed.x += idx == 0 ? -0.9f : 0.9f;
            }
            return new SchedSlot
            {
                map = spec.mapId, roomId = spec.roomId, pos = bed,
                sleeping = true, place = HouseService.SleepText(npc),
            };
        }

        static SchedSlot Away(string place) => new SchedSlot { map = "", place = place };

        /// <summary>给槽位挂上停驻小动作。</summary>
        static SchedSlot Act(SchedSlot s, string act)
        {
            s.act = act;
            return s;
        }

        /// <summary>去别人家串门：进对方住宅（阿满婚后自动变归庐），停在屋里靠右的位置。</summary>
        static SchedSlot Visit(int host, string place, string act = "")
        {
            var spec = HouseInteriorService.SpecOfNpc(host);
            if (spec == null) return new SchedSlot { map = "", atHome = true, place = place, act = act ?? "" };
            return new SchedSlot
            {
                map = spec.mapId, roomId = spec.roomId,
                pos = new Vector2(spec.center.x + 2.6f, -2.6f),
                place = place, act = act ?? "",
            };
        }

        /// <summary>到点收尾：裁掉就寝之后的安排，统一接一段"已睡下"直到当日结束。</summary>
        static void ClampSleep(List<PlanSeg> l, int npc)
        {
            int sleepAt = HouseService.SleepMinute(npc);
            var keep = new List<PlanSeg>();
            for (int i = 0; i < l.Count; i++)
            {
                var s = l[i];
                if (s == null || s.slot == null || s.slot.sleeping) continue;
                if (s.from >= sleepAt) continue;
                if (s.to > sleepAt) s.to = sleepAt;
                if (s.to > s.from) keep.Add(s);
            }
            keep.Add(new PlanSeg { from = sleepAt, to = M2630, slot = Sleep(npc) });
            l.Clear();
            l.AddRange(keep);
        }

        static void Seg(List<PlanSeg> l, int from, int to, SchedSlot s)
        {
            if (to <= from || s == null) return;
            l.Add(new PlanSeg { from = from, to = to, slot = s });
        }

        // ------------------------------------------------------------ 编译缓存
        const int NpcCount = VillagerService.Count;
        static int compiledDay = -1;
        static string compiledSig = "";
        static List<PlanSeg>[] plans = new List<PlanSeg>[NpcCount];
        static string[] dayNotes = new string[NpcCount];
        static readonly string[] lastSig = new string[NpcCount];
        static int lastMinute = -1;
        static bool dirty = true;

        static readonly string[] ShopIdOf = { "", "", "", "", "", "", "grocery", "smith", "carpenter", "curio", "herb", "tavern", "", "", "" };

        public static string ShopIdOfNpc(int npc)
        {
            if (npc < 0 || npc >= ShopIdOf.Length) return "";
            return ShopIdOf[npc];
        }

        public static int OwnerOfShop(string shopId)
        {
            for (int i = 0; i < ShopIdOf.Length; i++) if (ShopIdOf[i] == shopId) return i;
            return -1;
        }

        static string PendingSig()
        {
            bool[] p = new bool[NpcCount];
            for (int i = 0; i < NpcCount; i++) p[i] = HeartEventService.HasPendingUnseen(i);
            string s = "";
            for (int i = 0; i < NpcCount; i++) s += p[i] ? "1" : "0";
            return s;
        }

        public static void InvalidateDay()
        {
            dirty = true;
            lastMinute = -1;
        }

        static void EnsureCompiled()
        {
            int day = GameStateManager.EnsureInstance().day;
            if (compiledDay != day || dirty)
            {
                CompileDay(day);
                return;
            }
            // 好感/心事件进度变化时，店主的休市日可能让位给"留在铺里等你"
            string ps = PendingSig();
            if (ps != compiledSig) CompileDay(day);
        }

        static void CompileDay(int day)
        {
            compiledDay = day;
            compiledSig = PendingSig();
            dirty = false;
            for (int i = 0; i < NpcCount; i++)
            {
                plans[i] = BuildPlan(i, day);
                for (int k = 0; k < lastSig.Length; k++) lastSig[k] = null;
            }
        }

        static int ShopSampleOpen(int npc)
        {
            // 店主今天是否有"在店内烘焙站位"的时段（祭典日早晚仍开铺）
            var p = plans[npc];
            if (p == null) return -1;
            for (int i = 0; i < p.Count; i++)
                if (p[i].slot != null && p[i].slot.useBaked && p[i].slot.shopId == ShopIdOfNpc(npc)) return i;
            return -1;
        }

        /// <summary>某店铺今天是否营业（店主当天有在店时段）。</summary>
        public static bool IsShopOpenToday(string shopId)
        {
            EnsureCompiled();
            int npc = OwnerOfShop(shopId);
            if (npc < 0) return true;
            return ShopSampleOpen(npc) >= 0;
        }

        /// <summary>今日休市的店铺名（顿号连接），全开返回空串。</summary>
        public static string RestShopsTodayText()
        {
            EnsureCompiled();
            string s = "";
            for (int n = 6; n <= 11; n++)
            {
                if (ShopSampleOpen(n) >= 0) continue;
                string shop = ShopIdOfNpc(n);
                if (s.Length > 0) s += "、";
                s += ShopCatalog.TitleOf(shop);
            }
            return s;
        }

        /// <summary>休市日告示文案（含原因）；营业中返回空串。</summary>
        public static string ShopClosedText(string shopId)
        {
            EnsureCompiled();
            int npc = OwnerOfShop(shopId);
            if (npc < 0) return "";
            if (ShopSampleOpen(npc) >= 0) return "";
            string note = dayNotes[npc];
            return string.IsNullOrEmpty(note) ? "今日休市，明天再来吧。" : note;
        }

        public static string TodayNote(int npc)
        {
            EnsureCompiled();
            if (npc < 0 || npc >= NpcCount) return "";
            return dayNotes[npc] ?? "";
        }

        // ------------------------------------------------------------ 时间表
        static List<PlanSeg> BuildPlan(int npc, int day)
        {
            var l = new List<PlanSeg>();
            dayNotes[npc] = "";
            var fest = FestivalService.ForDay(day);
            if (fest != null)
            {
                BuildFestivalPlan(npc, fest, l);
                ClampSleep(l, npc);
                return l;
            }

            int wd = CalendarUtil.WeekdayOf(day);
            int dos = (day - 1) % SeasonWeatherService.DaysPerSeason + 1;
            var w = SeasonWeatherService.WeatherForDay(day);
            bool rain = CalendarUtil.IsRainyWeather(w);
            bool storm = w == WeatherKind.Storm;
            bool snow = w == WeatherKind.Snow;
            bool wind = w == WeatherKind.Wind;
            bool wet = rain;                  // 雨 / 雷雨
            bool shelter = CalendarUtil.IsShelterWeather(w); // 雨 / 雷雨 / 雪
            bool pendingHeart = HeartEventService.HasPendingUnseen(npc);
            bool marriedAman = npc == 5 && RomanceService.IsMarried(5);

            switch (npc)
            {
                case 0: BuildAhe(l); break;
                case 1: BuildCenbo(l, wd, dos, wet, storm, snow); break;
                case 2: BuildAsang(l, wd, wet, snow); break;
                case 3: BuildLiuTeacher(l, wd, wet, snow); break;
                case 4: BuildAfei(l, wd, wet, snow); break;
                case 5: BuildAman(l, wd, wet, marriedAman); break;
                case 6: BuildLiuShen(l, wd, shelter, pendingHeart); break;
                case 7: BuildTie(l, wd, shelter, pendingHeart); break;
                case 8: BuildLu(l, wd, shelter, pendingHeart, wind); break;
                case 9: BuildShen(l, wd, shelter, pendingHeart, wd == 2); break;
                case 10: BuildSu(l, wd, shelter, pendingHeart); break;
                case 11: BuildHeng(l, wd, shelter, pendingHeart); break;
                case 12: BuildAbo(l, wd, wet, snow); break;
                case 13: BuildXiaoman(l, wd, wet, snow); break;
                case 14: BuildChake(l, wd, wet, snow); break;
            }
            if (l.Count == 0) Seg(l, M0600, M2630, Away("云游在外"));
            ClampSleep(l, npc);
            return l;
        }

        static void BuildFestivalPlan(int npc, FestivalDef fest, List<PlanSeg> l)
        {
            string fname = "临川市 · 街心广场（" + fest.name + "）";
            if (IsFestivalVisitor(npc))
            {
                var vp = FestPos(npc);
                Seg(l, M0600, M0830, Home(npc));
                Seg(l, M0830, M0900, P("city", vp.x, vp.y, "临川市 · 街心广场（布置 " + fest.name + "）"));
                Seg(l, M0900, M1700, P("city", vp.x, vp.y, fname));
                Seg(l, M1700, M1930, P("city", 20.5f, 2.6f, "临川市 · 街心广场（祭典收场）"));
                Seg(l, M1930, M2630, Home(npc));
                return;
            }
            if (npc == 1)
            {
                Seg(l, M0600, M0730, Home(npc));
                Seg(l, M0730, M0900, P("city", 16.0f, 3.2f, "临川市 · 街心广场（摆青丘古树茶摊）"));
                Seg(l, M0900, M1700, P("city", 16.0f, 3.2f, "临川市 · 街心广场（青丘古树茶摊）"));
                Seg(l, M1700, M1930, P("city", 16.8f, 2.4f, "临川市 · 街心广场（收拾茶摊）"));
                Seg(l, M1930, M2630, Home(npc));
                return;
            }
            if (npc == 4)
            {
                Seg(l, M0600, M0900, Home(npc));
                Seg(l, M0900, M1700, P("city", 25.0f, 4.6f, "临川市 · 广场边树荫下（远远看一眼热闹）"));
                Seg(l, M1700, M2630, Home(npc));
                return;
            }
            // 6~11 店主：祭典日早晚备货/营业，白天在铺面前摆祭典摊位
            string shop = ShopIdOfNpc(npc);
            string title = ShopCatalog.TitleOf(shop);
            float fx = 0f, fy = 0f;
            switch (shop)
            {
                case "grocery": fx = -34.0f; fy = 5.6f; break;
                case "smith": fx = -16.0f; fy = -5.2f; break;
                case "carpenter": fx = 42.5f; fy = -5.2f; break;
                case "curio": fx = 30.0f; fy = 5.6f; break;
                case "herb": fx = -4.0f; fy = 5.6f; break;
                case "tavern": fx = 12.0f; fy = -5.2f; break;
            }
            Seg(l, M0600, M0830, B(shop, "临川市 · " + title + "（祭典日备货）"));
            Seg(l, M0830, M1700, P("city", fx, fy, "临川市 · " + title + "祭典摊位"));
            Seg(l, M1700, M1930, B(shop, "临川市 · " + title + "（祭典日傍晚营业）"));
            if (npc == 11)
            {
                Seg(l, M1930, M2130, B(shop, "临川市 · 食肆夜市"));
                Seg(l, M2130, M2630, Home(npc));
            }
            else Seg(l, M1930, M2630, Home(npc));
        }

        // ------------------------------------------------------------ 各位村民
        static void BuildAhe(List<PlanSeg> l)
        {
            // 主线指引常驻（与改造前一致）：白天田埂、黄昏/夜里老井旁
            Seg(l, M0600, M0900, Guide(0));
            Seg(l, M0900, M1700, Guide(1));
            Seg(l, M1700, M1930, Guide(2));
            Seg(l, M1930, M2630, Guide(3));
        }

        static SchedSlot Guide(int phase)
        {
            if (VillageQuestService.TryGuideSlot(phase, out SchedSlot slot, out _) && slot != null) return slot;
            return phase <= 1 ? P("village", -14.5f, 6.8f, "招摇村 · 田埂") : P("village", -10.0f, 2.0f, "招摇村 · 村口老井旁");
        }

        static void BuildCenbo(List<PlanSeg> l, int wd, int dos, bool wet, bool storm, bool snow)
        {
            if (wet)
            {
                if (storm)
                {
                    Seg(l, M0600, M0730, P("forest", 6.0f, -2.0f, "青丘林 · 石圈遗迹边看雷雨"));
                    Seg(l, M0730, M2630, Home(1));
                }
                else
                {
                    Seg(l, M0600, M1930, P("forest", 6.0f, -2.0f, "青丘林 · 石圈旁避雨亭（雨停再巡林）"));
                    Seg(l, M1930, M2630, Home(1));
                }
                return;
            }
            string tree = snow ? "青丘林 · 古树空地（看积雪）" : "青丘林 · 古树空地";
            bool sweep = dos == 1 || dos == 15;
            if (sweep)
                Seg(l, M0600, M0900, Act(P("forest", -24.0f, -13.6f, "青丘林 · 狐祠外扫落叶"), "sweep"));
            else
                Seg(l, M0600, M0900, P("forest", 22.6f, 15.8f, tree));
            Seg(l, M0900, M1200, P("forest", 22.6f, 15.8f, tree));
            Seg(l, M1200, M1300, R("forest", "青丘林 · 巡林去石圈", 22.6f, 15.8f, 15f, 8f, 8f, 1f, 6f, -2f));
            Seg(l, M1300, M1930, P("forest", 6.0f, -2.0f, "青丘林 · 石圈遗迹边"));
            Seg(l, M1930, M2630, Home(1));
        }

        static void BuildAsang(List<PlanSeg> l, int wd, bool wet, bool snow)
        {
            string front = "招摇村 · 自家院前";
            if (wet)
            {
                Seg(l, M0600, M0700, P("village", -14.2f, -5.0f, front + "（雨天不采药）"));
                Seg(l, M0700, M1200, Home(2));
                if (wd == 2)
                {
                    Seg(l, M1200, M1500, P("city", -4.0f, 4.8f, "临川市 · 回春堂门前送药（撑伞）"));
                    Seg(l, M1500, M1700, Home(2));
                }
                else Seg(l, M1200, M1700, Home(2));
                Seg(l, M1700, M1930, Act(P("village", -14.2f, -5.0f, front + "（收药）"), "dry"));
                Seg(l, M1930, M2630, Home(2));
                return;
            }
            if (snow)
            {
                Seg(l, M0600, M0700, P("village", -14.2f, -5.0f, front + "（雪天）"));
                Seg(l, M0700, M0900, P("village", 26.0f, 15.2f, "招摇村 · 药田（雪天短采）"));
                Seg(l, M0900, M1000, Home(2));
                if (wd == 2)
                {
                    Seg(l, M1000, M1300, P("city", -4.0f, 4.8f, "临川市 · 回春堂门前送药"));
                    Seg(l, M1300, M1500, Home(2));
                }
                else Seg(l, M1000, M1500, Home(2));
                Seg(l, M1500, M1630, P("village", 26.0f, 15.2f, "招摇村 · 药田（雪天短采）"));
                Seg(l, M1630, M1930, Act(P("village", -14.2f, -5.0f, front + "整理药篓"), "dry"));
                Seg(l, M1930, M2630, Home(2));
                return;
            }
            if (wd == 6)
            {
                // 周日休息：院前晒药 + 在家分拣
                Seg(l, M0600, M0900, Act(P("village", -14.2f, -5.0f, front + "晒药（周日歇息）"), "dry"));
                Seg(l, M0900, M1700, Home(2));
                Seg(l, M1700, M1930, Act(P("village", -14.2f, -5.0f, front + "收药"), "dry"));
                Seg(l, M1930, M2630, Home(2));
                return;
            }
            if (wd == 0 || wd == 2 || wd == 4)
            {
                // 采药日：迷谷林环线
                Seg(l, M0600, M0700, P("village", -14.2f, -5.0f, front + "背起药篓"));
                Seg(l, M0700, M0730, R("village", "招摇村 · 往青丘林", -14.2f, -5.0f, -10.0f, 2.0f, 2.0f, -1.0f, 10.0f, 2.0f, 20.0f, -9.0f));
                Seg(l, M0730, M1630, RL("forest", "青丘林 · 迷谷林采药（环线）",
                    22.0f, -9.0f, 20.0f, -5.5f, 16.0f, -8.0f, 18.4f, -10.0f, 22.0f, -11.0f));
                if (wd == 2)
                {
                    Seg(l, M1630, M1800, P("city", -4.0f, 4.8f, "临川市 · 回春堂门前送药"));
                    Seg(l, M1800, M1930, Act(P("village", -14.2f, -5.0f, front), "dry"));
                    // 周三晚饭后去阿满家串门（阿满婚后自动改归庐）
                    Seg(l, M1930, M2130, Visit(5, "阿满家花圃小院（周三串门）", "chat"));
                    Seg(l, M2130, M2630, Home(2));
                    return;
                }
                else if (wd == 4)
                {
                    Seg(l, M1630, M1730, Act(P("village", 21.2f, 12.2f, "招摇村 · 花圃（给阿满送药草）"), "chat"));
                    Seg(l, M1730, M1930, Act(P("village", -14.2f, -5.0f, front), "dry"));
                }
                else
                {
                    Seg(l, M1630, M1930, Act(P("village", -14.2f, -5.0f, front + "分拣药材"), "dry"));
                }
                Seg(l, M1930, M2630, Home(2));
                return;
            }
            // 药田日（周二 / 周四 / 周六）
            if (wd == 5)
            {
                // 周六：等阿满来汇合，结伴去药田；傍晚一道收工回村
                Seg(l, M0600, M0730, P("village", -14.2f, -5.0f, front + "（等阿满来汇合）"));
                Seg(l, M0730, M0800, R("village", "招摇村 · 与阿满结伴去药田", -14.2f, -5.0f, -10.0f, 2.0f, 4.0f, 6.0f, 14.0f, 12.0f, 24.6f, 13.8f));
            }
            else
            {
                Seg(l, M0600, M0700, P("village", -14.2f, -5.0f, front));
                Seg(l, M0700, M0800, R("village", "招摇村 · 走去药田", -14.2f, -5.0f, -10.0f, 2.0f, 4.0f, 6.0f, 14.0f, 12.0f, 24.0f, 14.6f));
            }
            Seg(l, M0800, M1200, Act(P("village", 26.0f, 15.2f, "招摇村 · 药田采种"), "work"));
            Seg(l, M1200, M1330, P("village", -14.2f, -5.0f, front + "吃午饭"));
            Seg(l, M1330, M1630, Act(P("village", 24.6f, 13.8f, "招摇村 · 药田整理晾晒"), "dry"));
            if (wd == 5)
            {
                Seg(l, M1630, M1730, R("village", "招摇村 · 与阿满一道收工回村", 24.6f, 13.8f, 14.0f, 12.0f, 4.0f, 6.0f, -10.0f, 2.0f, -14.2f, -5.0f));
                Seg(l, M1730, M1930, Act(P("village", -14.2f, -5.0f, front + "挑拣晒好的药材"), "dry"));
            }
            else
            {
                Seg(l, M1630, M1930, P("village", -14.2f, -5.0f, front));
            }
            Seg(l, M1930, M2630, Home(2));
        }

        static void BuildLiuTeacher(List<PlanSeg> l, int wd, bool wet, bool snow)
        {
            const string school = "招摇村 · 村塾";
            if (wd == 5 || wd == 6)
            {
                if (wet || snow)
                {
                    Seg(l, M0600, M1930, Act(P("village", 13.8f, 6.5f, "招摇村 · 村塾（周末檐下读书）"), "read"));
                    Seg(l, M1930, M2630, Act(P("village", 13.8f, 6.5f, "招摇村 · 村塾夜读"), "read"));
                    return;
                }
                Seg(l, M0600, M0800, P("village", 13.8f, 6.5f, "村塾后院小屋前"));
                if (wd == 5)
                {
                    Seg(l, M0800, M1700, Act(P("forest", -24.0f, 24.2f, "青丘林 · 清池边垂钓（周六休）"), "fish"));
                }
                else
                {
                    Seg(l, M0800, M1200, Act(P("city", -34.0f, 5.2f, "临川市 · 拾穗杂货门前（看望姐姐柳婶）"), "chat"));
                    Seg(l, M1200, M1300, R("city", "临川市 · 去博古斋", -34.0f, 5.2f, -20.0f, 3.0f, 6.0f, 2.8f, 22.0f, 3.2f, 30.0f, 5.2f));
                    Seg(l, M1300, M1700, Act(P("city", 30.0f, 5.2f, "临川市 · 博古斋门前借书（周日休）"), "read"));
                }
                Seg(l, M1700, M1930, P("village", 9.0f, 0.4f, "招摇村 · 村塾外散步"));
                Seg(l, M1930, M2630, Act(P("village", 13.8f, 6.5f, "招摇村 · 村塾夜读"), "read"));
                return;
            }
            Seg(l, M0600, M1700, Act(P("village", 13.8f, 6.5f, wet ? "招摇村 · 村塾（雨天檐下授课）" : school), "chat"));
            Seg(l, M1700, M1930, wet ? Act(P("village", 13.8f, 6.5f, "招摇村 · 村塾檐下读书"), "read") : P("village", 9.0f, 0.4f, "招摇村 · 村塾外散步"));
            Seg(l, M1930, M2630, Act(P("village", 13.8f, 6.5f, "招摇村 · 村塾夜读"), "read"));
        }

        static void BuildAfei(List<PlanSeg> l, int wd, bool wet, bool snow)
        {
            const string shrine = "青丘林 · 狐祠";
            if (wet || snow)
            {
                Seg(l, M0600, M2630, InHouse(4, "青丘林 · 狐祠（雨雪天闭门歇息，不见客）"));
                return;
            }
            Seg(l, M0600, M0900, InHouse(4, "青丘林 · 狐祠（屋内歇息）"));
            if (wd == 2)
            {
                Seg(l, M0900, M1600, P("forest", -24.2f, -15.2f, shrine));
                Seg(l, M1600, M1830, P("forest", -24.0f, 24.2f, "青丘林 · 清池边临水照影"));
                Seg(l, M1830, M2630, P("forest", -24.2f, -15.2f, shrine + "（月下）"));
            }
            else if (wd == 6)
            {
                Seg(l, M0900, M1200, P("forest", 18.0f, 13.2f, "青丘林 · 古树空地远处"));
                Seg(l, M1200, M1930, P("forest", -24.2f, -15.2f, shrine));
                Seg(l, M1930, M2630, P("forest", -24.2f, -15.2f, shrine + "（月下）"));
            }
            else
            {
                Seg(l, M0900, M1930, P("forest", -24.2f, -15.2f, shrine));
                Seg(l, M1930, M2630, P("forest", -24.2f, -15.2f, shrine + "（月下）"));
            }
        }

        static void BuildAman(List<PlanSeg> l, int wd, bool wet, bool married)
        {
            const string garden = "招摇村 · 花圃";
            if (wet)
            {
                if (married)
                {
                    Seg(l, M0600, M0700, P("farm", -34.0f, 15.2f, "归庐门口（雨天）"));
                    Seg(l, M0700, M1700, InHouse(5, "归庐 · 室内（雨天在屋里陪着你）"));
                    Seg(l, M1700, M1930, P("farm", -34.0f, 15.2f, "归庐门口看雨"));
                    Seg(l, M1930, M2630, Home(5));
                }
                else
                {
                    Seg(l, M0600, M0700, Act(P("village", 21.2f, 13.4f, garden), "work"));
                    Seg(l, M0700, M1700, Act(P("village", 21.2f, 13.4f, "招摇村 · 花圃棚下整理花枝（雨天不出摊）"), "work"));
                    Seg(l, M1700, M1930, Act(P("village", 21.2f, 13.4f, garden), "work"));
                    Seg(l, M1930, M2630, Home(5));
                }
                return;
            }
            if (married) Seg(l, M0600, M0700, P("farm", -34.0f, 15.2f, "归庐门口"));
            else Seg(l, M0600, M0700, Act(P("village", 21.2f, 13.4f, garden), "work"));

            if (wd == 4)
            {
                // 周五：阿桑家院前"花药之约"
                Seg(l, M0700, M0800, R("village", "招摇村 · 去阿桑家送花", 21.2f, 13.4f, 14f, 8f, 4f, 2f, -8f, -2f, -13.6f, -4.2f));
                Seg(l, M0800, M1500, Act(P("village", -13.6f, -4.2f, "招摇村 · 阿桑家院前（送花换药）"), "chat"));
                Seg(l, M1500, M1600, R("village", "招摇村 · 回花圃", -13.6f, -4.2f, -6f, 0f, 6f, 6f, 14f, 10f, 21.2f, 13.4f));
                Seg(l, M1600, M1930, Act(P("village", 21.2f, 13.4f, garden), "work"));
            }
            else if (wd == 5)
            {
                // 周六：去阿桑家汇合，结伴去药田帮忙，傍晚一道收工回村
                Seg(l, M0700, M0730, R("village", "招摇村 · 去阿桑家汇合", 21.2f, 13.4f, 14f, 8f, 4f, 2f, -8f, -2f, -13.6f, -4.2f));
                Seg(l, M0730, M0800, R("village", "招摇村 · 与阿桑结伴去药田", -13.6f, -4.2f, -9.2f, 2.8f, 4.8f, 6.8f, 14.8f, 12.8f, 25.4f, 14.4f));
                Seg(l, M0800, M1630, Act(P("village", 25.4f, 14.4f, "招摇村 · 药田帮阿桑的忙"), "dry"));
                Seg(l, M1630, M1730, R("village", "招摇村 · 与阿桑一道收工回村", 25.4f, 14.4f, 14.8f, 12.6f, 4.8f, 6.8f, 9.2f, 9.4f, 15.2f, 11.8f, 21.2f, 13.4f));
                Seg(l, M1730, M1930, Act(P("village", 21.2f, 13.4f, garden), "work"));
            }
            else if (wd == 6)
            {
                // 周日：药田帮忙理枝
                Seg(l, M0700, M0800, R("village", "招摇村 · 去药田", 21.2f, 13.4f, 24f, 14f, 26f, 15.2f));
                Seg(l, M0800, M1700, Act(P("village", 26.0f, 15.2f, "招摇村 · 药田帮忙理枝"), "dry"));
                Seg(l, M1700, M1930, Act(P("village", 21.2f, 13.4f, garden), "work"));
            }
            else
            {
                Seg(l, M0700, M0800, P("village", 12.0f, 4.0f, "招摇村 · 出村去临川的路上"));
                Seg(l, M0800, M1700, Act(P("city", 20.0f, 3.6f, "临川市 · 街心广场卖花"), "sell"));
                Seg(l, M1700, M1730, R("city", "临川市 · 收摊回村", 20f, 3.6f, 15f, 3.0f, 10f, 2.4f));
                Seg(l, M1730, M1930, Act(P("village", 21.2f, 13.4f, garden), "work"));
            }
            Seg(l, M1930, M2630, Home(5));
        }

        static void BuildLiuShen(List<PlanSeg> l, int wd, bool shelter, bool pendingHeart)
        {
            const string shop = "grocery", title = "拾穗杂货";
            bool rest = wd == 3 && !shelter && !pendingHeart;
            if (!rest)
            {
                Seg(l, M0600, M0640, P("city", -34.0f, 5.6f, "临川市 · 拾穗杂货门前"));
                Seg(l, M0640, M1930, B(shop, "临川市 · " + title));
                Seg(l, M1930, M2630, Home(6));
                if (wd == 3) dayNotes[6] = shelter ? "周四雨雪天不休市：不出城，柳婶在店里盘点货架，照常开铺" : "今日休市，但柳婶像是特意留在铺里等你，去店里看看吧";
                return;
            }
            dayNotes[6] = "周四休市：柳婶进城去招摇村看弟弟柳先生";
            Seg(l, M0600, M0700, P("city", -34.0f, 5.6f, "临川市 · 拾穗杂货门前挂休市牌"));
            Seg(l, M0700, M0800, R("city", "临川市 · 出城去招摇村", -34f, 5.2f, -40f, 2.0f, -46.5f, -2.6f));
            Seg(l, M0800, M1630, P("village", 12.6f, 5.4f, "招摇村 · 村塾门口（周四休市，看望弟弟柳先生）"));
            Seg(l, M1630, M1930, P("city", -34.0f, 5.6f, "临川市 · 拾穗杂货门前"));
            Seg(l, M1930, M2630, Home(6));
        }

        static void BuildTie(List<PlanSeg> l, int wd, bool shelter, bool pendingHeart)
        {
            const string shop = "smith", title = "临川铁匠铺";
            bool rest = wd == 0 && !shelter && !pendingHeart;
            if (!rest)
            {
                Seg(l, M0600, M0640, Act(P("city", -16.0f, -5.2f, "临川市 · 铁匠铺门前生火"), "work"));
                Seg(l, M0640, M1930, B(shop, "临川市 · " + title));
                if (!shelter && wd != 1)
                {
                    // 收工后与鲁师傅到街心广场闲聊（周二鲁师傅休市，铁叔便不去）
                    Seg(l, M1930, M2000, R("city", "临川市 · 收工去街心广场", -16.0f, -5.2f, -4.0f, -3.0f, 10.0f, -1.0f, 17.0f, 1.2f, 19.4f, 2.0f));
                    Seg(l, M2000, M2100, Act(P("city", 19.4f, 2.0f, "临川市 · 街心广场与鲁师傅聊木料铁料"), "chat"));
                    Seg(l, M2100, M2630, Home(7));
                }
                else Seg(l, M1930, M2630, Home(7));
                if (wd == 0) dayNotes[7] = shelter ? "周一雨雪天不休市：炉火不熄，照常开炉" : "今日休市，但铁叔像是特意留在铺里等你，去店里看看吧";
                return;
            }
            dayNotes[7] = "周一休市：去城西驿道口看料，在食肆门口喝茶";
            Seg(l, M0600, M0700, P("city", -16.0f, -5.2f, "临川市 · 铁匠铺门前挂休市牌"));
            Seg(l, M0700, M0900, Act(P("city", 12.0f, -5.2f, "临川市 · 食肆门口喝茶"), "chat"));
            Seg(l, M0900, M1630, P("city", -46.5f, -1.8f, "临川市 · 城西驿道口看料"));
            Seg(l, M1630, M1930, P("city", 12.0f, -5.2f, "临川市 · 食肆门口"));
            Seg(l, M1930, M2630, Home(7));
        }

        static void BuildLu(List<PlanSeg> l, int wd, bool shelter, bool pendingHeart, bool wind)
        {
            const string shop = "carpenter", title = "临川木工坊";
            bool rest = wd == 1 && !shelter && !pendingHeart;
            if (!rest)
            {
                Seg(l, M0600, M0640, Act(P("city", 42.5f, -5.2f, "临川市 · 木工坊门前扫刨花"), "sweep"));
                Seg(l, M0640, M1930, B(shop, "临川市 · " + title));
                if (!shelter && wd != 0)
                {
                    // 收工后与铁叔到街心广场闲聊（周一铁叔休市，鲁师傅便不去）
                    Seg(l, M1930, M2000, R("city", "临川市 · 收工去街心广场", 42.5f, -5.2f, 34.0f, -1.0f, 27.0f, 1.6f, 20.6f, 2.2f));
                    Seg(l, M2000, M2100, Act(P("city", 20.6f, 2.2f, "临川市 · 街心广场与铁叔聊木料铁料"), "chat"));
                    Seg(l, M2100, M2630, Home(8));
                }
                else Seg(l, M1930, M2630, Home(8));
                if (wd == 1)
                    dayNotes[8] = shelter
                        ? "周二雨雪天不休市：不能去广场健身，鲁师傅在铺里修榫卯、升炉烤火，照常开铺"
                        : "周二原本休市，但鲁师傅像是特意留在铺里等你，去店里看看吧";
                return;
            }
            dayNotes[8] = wind
                ? "周二休市：风天照常去广场打拳，再去林缘采伐点挑木料"
                : "周二休市：鲁师傅去街心广场健身（打拳举石锁），下午去招摇村林缘采伐点挑木料";
            Seg(l, M0600, M0640, Act(P("city", 42.5f, -5.2f, "临川市 · 木工坊门前活动筋骨"), "exercise"));
            Seg(l, M0640, M0800, R("city", "临川市 · 晨练去街心广场", 42.5f, -5.2f, 34f, -1.0f, 27f, 1.8f, 20.0f, 2.4f));
            Seg(l, M0800, M1030, Act(P("city", 20.0f, 1.8f, "临川市 · 街心广场打拳举石锁（健身）"), "exercise"));
            Seg(l, M1030, M1200, Act(P("city", 20.0f, 1.8f, "临川市 · 街心广场歇口气"), "chat"));
            Seg(l, M1200, M1700, Act(P("village", 30.0f, -21.6f, "招摇村 · 林缘采伐点挑木料"), "work"));
            Seg(l, M1700, M1930, Act(P("city", 42.5f, -5.2f, "临川市 · 木工坊门前"), "work"));
            Seg(l, M1930, M2630, Home(8));
        }

        static void BuildShen(List<PlanSeg> l, int wd, bool shelter, bool pendingHeart, bool wed)
        {
            const string shop = "curio", title = "博古斋";
            bool rest = wed && !shelter && !pendingHeart;
            if (!rest)
            {
                Seg(l, M0600, M0640, P("city", 30.0f, 5.6f, "临川市 · 博古斋门前"));
                Seg(l, M0640, M1930, B(shop, "临川市 · " + title));
                Seg(l, M1930, M2630, Home(9));
                if (wed) dayNotes[9] = shelter ? "周三雨雪天不休市：不宜出行，沈先生在馆里擦拭古物，照常开馆" : "今日休市，但沈先生像是特意留在馆里等你，去店里看看吧";
                return;
            }
            dayNotes[9] = "周三休市：沈先生与茶客结伴去青丘林寻旧物";
            Seg(l, M0600, M0700, P("city", 30.0f, 5.6f, "临川市 · 博古斋门前挂休市牌"));
            Seg(l, M0700, M0800, R("city", "临川市 · 去茶座", 30f, 5.6f, 25f, 5.2f, 20.4f, 5.0f));
            Seg(l, M0800, M0900, Act(P("city", 20.4f, 5.2f, "临川市 · 街心广场茶座与茶客会合"), "chat"));
            Seg(l, M0900, M1200, RL("forest", "青丘林 · 迷谷林寻旧物", 22f, -9f, 20f, -5.5f, 16f, -8f, 18f, -10f, 22f, -11f));
            Seg(l, M1200, M1630, P("forest", 16.0f, -8.0f, "青丘林 · 迷谷林（寻旧物）"));
            Seg(l, M1630, M1700, R("city", "临川市 · 回茶座歇脚", 16f, -5f, 18f, 2f, 20.4f, 4.6f));
            Seg(l, M1700, M1830, Act(P("city", 19.0f, 5.4f, "临川市 · 街心广场茶座下棋（与茶客）"), "chess"));
            Seg(l, M1830, M1930, P("city", 30.0f, 5.6f, "临川市 · 博古斋门前"));
            Seg(l, M1930, M2630, Home(9));
        }

        static void BuildSu(List<PlanSeg> l, int wd, bool shelter, bool pendingHeart)
        {
            const string shop = "herb", title = "回春堂";
            bool rest = wd == 6 && !shelter && !pendingHeart;
            if (!rest)
            {
                Seg(l, M0600, M0640, P("city", -4.0f, 5.6f, "临川市 · 回春堂门前"));
                Seg(l, M0640, M1930, B(shop, "临川市 · " + title));
                Seg(l, M1930, M2630, Home(10));
                if (wd == 6) dayNotes[10] = shelter ? "周日雨雪天不休诊：雨后旧疾多，苏先生在堂里晒药看诊，照常开堂" : "今日休诊，但苏先生像是特意留在堂里等你，去看看吧";
                return;
            }
            dayNotes[10] = "周日休诊：苏先生去青丘林清池边采药、找岑伯辨药";
            Seg(l, M0600, M0700, P("city", -4.0f, 5.6f, "临川市 · 回春堂门前清点药篓"));
            Seg(l, M0700, M0800, R("city", "临川市 · 出城采药", -4f, 5.6f, -14f, 2.4f, -28f, 2.0f));
            Seg(l, M0800, M1200, Act(P("forest", -24.0f, 23.4f, "青丘林 · 清池边认药"), "work"));
            Seg(l, M1200, M1300, R("forest", "青丘林 · 去古树空地", -24f, 23.4f, -8f, 18f, 8f, 16f, 20f, 15.8f));
            Seg(l, M1300, M1700, Act(P("forest", 21.8f, 14.8f, "青丘林 · 古树空地找岑伯辨药"), "chat"));
            Seg(l, M1700, M1930, P("city", -4.0f, 5.6f, "临川市 · 回春堂门前"));
            Seg(l, M1930, M2630, Home(10));
        }

        static void BuildHeng(List<PlanSeg> l, int wd, bool shelter, bool pendingHeart)
        {
            const string shop = "tavern", title = "食肆";
            bool rest = wd == 0 && !shelter && !pendingHeart;
            if (!rest)
            {
                Seg(l, M0600, M0640, P("city", 12.0f, -5.2f, "临川市 · 食肆门前"));
                Seg(l, M0640, M1930, B(shop, "临川市 · " + title));
                Seg(l, M1930, M2630, B(shop, "临川市 · 食肆夜市"));
                if (wd == 0) dayNotes[11] = shelter ? "周一雨雪天不休市：天冷要热汤，山海食肆照常开市" : "今日休市，但阿蘅像是特意留在灶前等你，去店里看看吧";
                return;
            }
            dayNotes[11] = "周一休市：阿蘅去挑鲜货，找柳婶喝茶";
            Seg(l, M0600, M0700, P("city", 12.0f, -5.2f, "临川市 · 食肆门前挂休市牌"));
            Seg(l, M0700, M0800, R("city", "临川市 · 去拾穗杂货", 12f, -5.2f, 2f, -1.5f, -12f, 2f, -28f, 3.4f, -34f, 5.2f));
            Seg(l, M0800, M1100, Act(P("city", -34.0f, 5.2f, "临川市 · 拾穗杂货门前等柳婶"), "chat"));
            Seg(l, M1100, M1630, Act(P("city", -4.0f, 3.0f, "临川市 · 城北菜市挑鲜货"), "work"));
            Seg(l, M1630, M1930, Act(P("city", 12.0f, -5.2f, "临川市 · 食肆门前备灶"), "work"));
            // 周一晚间去柳婶家后院打牌
            Seg(l, M1930, M2130, Visit(6, "临川市 · 柳婶家后院打牌（周一休市）", "cards"));
            Seg(l, M2130, M2630, Home(11));
        }

        static void BuildAbo(List<PlanSeg> l, int wd, bool wet, bool snow)
        {
            const float ox = -20.5f, oy = 3.7f;
            if (wd == 6)
            {
                if (wet)
                {
                    Seg(l, M0600, M1700, P("city", ox, oy, "临川市 · 东门老街（雨天铺檐下）"));
                    Seg(l, M1700, M2630, Home(12));
                }
                else
                {
                    Seg(l, M0600, M0800, Act(P("city", ox, oy, "临川市 · 东门老街"), "chat"));
                    Seg(l, M0800, M1200, R("city", "临川市 · 周日带小满逛城郊", ox, oy, -8f, 2.8f, 6f, -2.8f, 14f, -1.0f, 18.5f, 0.8f));
                    Seg(l, M1200, M1700, Act(P("city", 18.5f, 0.8f, "临川市 · 广场边看热闹（带小满）"), "chat"));
                    Seg(l, M1700, M2630, Home(12));
                }
                return;
            }
            if (wet)
            {
                Seg(l, M0600, M1100, P("city", 12.0f, -4.6f, "临川市 · 食肆廊下避雨"));
                Seg(l, M1100, M1300, Act(P("city", 12.0f, -4.6f, "临川市 · 食肆廊下摆桌聊天（与茶客）"), "chat"));
                Seg(l, M1300, M1700, P("city", 12.0f, -4.6f, "临川市 · 食肆廊下看雨"));
                Seg(l, M1700, M1930, P("city", ox, oy, "临川市 · 东门老街（雨小了些）"));
                Seg(l, M1930, M2630, Home(12));
                return;
            }
            if (snow)
            {
                Seg(l, M0600, M1200, P("city", ox, oy, "临川市 · 东门老街（雪天上午转转）"));
                Seg(l, M1200, M2630, Home(12));
                return;
            }
            Seg(l, M0600, M1100, Act(P("city", ox, oy, "临川市 · 东门老街"), "chat"));
            Seg(l, M1100, M1300, Act(P("city", 10.6f, -4.6f, "临川市 · 食肆门口摆桌聊天（与茶客）"), "chat"));
            Seg(l, M1300, M1700, Act(P("city", ox, oy, "临川市 · 东门老街"), "chat"));
            Seg(l, M1700, M1800, R("city", "临川市 · 踱去街心小广场", ox, oy, -10f, 2.6f, 2f, 2.0f, 12f, 1.8f, 20f, 4.8f));
            Seg(l, M1800, M1930, Act(P("city", 20.0f, 4.8f, "临川市 · 街心小广场下棋看热闹"), "chat"));
            Seg(l, M1930, M2630, Home(12));
        }

        static void BuildXiaoman(List<PlanSeg> l, int wd, bool wet, bool snow)
        {
            const float oldStreetX = 6.0f, oldStreetY = -3.4f;
            const float plazaX = 22.6f, plazaY = 0.6f;
            if (wd == 0)
            {
                // 周一食肆休市：跟阿伯逛老街
                if (wet)
                {
                    Seg(l, M0600, M1700, Act(P("city", oldStreetX, oldStreetY, "临川市 · 东门老街（雨天）"), "chat"));
                    Seg(l, M1700, M2630, Home(13));
                }
                else
                {
                    Seg(l, M0600, M1700, Act(P("city", oldStreetX, oldStreetY, "临川市 · 东门老街"), "chat"));
                    Seg(l, M1700, M1930, Act(P("city", plazaX, plazaY, "临川市 · 街心小广场"), "play"));
                    Seg(l, M1930, M2630, Home(13));
                }
                return;
            }
            if (wd == 6)
            {
                // 周日陪阿伯
                if (wet)
                {
                    Seg(l, M0600, M1700, Act(P("city", 12.0f, -4.6f, "临川市 · 食肆廊下躲雨（陪着阿伯）"), "chat"));
                    Seg(l, M1700, M2630, Home(13));
                }
                else
                {
                    Seg(l, M0600, M0800, Act(P("city", oldStreetX, oldStreetY, "临川市 · 东门老街"), "chat"));
                    Seg(l, M0800, M1200, P("city", 8.0f, 1.8f, "临川市 · 跟着阿伯逛老街"));
                    Seg(l, M1200, M1700, Act(P("city", 18.5f, 0.8f, "临川市 · 广场边看热闹（陪阿伯）"), "play"));
                    Seg(l, M1700, M2630, Home(13));
                }
                return;
            }
            // 周二~周六：白天在食肆帮工（厨房/堂内）
            if (wet)
            {
                Seg(l, M0600, M0900, Act(P("city", oldStreetX, oldStreetY, "临川市 · 东门老街"), "chat"));
                Seg(l, M0900, M1700, Act(P("city", 500.0f, 3.4f, "临川市 · 食肆帮工"), "work"));
                Seg(l, M1700, M2630, Home(13));
                return;
            }
            Seg(l, M0600, M0900, Act(P("city", oldStreetX, oldStreetY, "临川市 · 东门老街"), "chat"));
            Seg(l, M0900, M1700, Act(P("city", 500.0f, 3.4f, snow ? "临川市 · 食肆帮工（雪天灶上缺人手）" : "临川市 · 食肆帮工"), "work"));
            Seg(l, M1700, M1930, Act(P("city", plazaX, plazaY, "临川市 · 街心小广场"), "play"));
            Seg(l, M1930, M2630, Home(13));
        }

        static void BuildChake(List<PlanSeg> l, int wd, bool wet, bool snow)
        {
            const float teaX = 20.4f, teaY = 5.0f, oldX = 34.5f, oldY = 2.8f;
            if (wet)
            {
                Seg(l, M0600, M1100, P("city", teaX, teaY, "临川市 · 街心广场茶座（棚下）"));
                Seg(l, M1100, M1300, Act(P("city", 10.8f, -4.6f, "临川市 · 食肆廊下摆桌聊天（与阿伯）"), "chat"));
                Seg(l, M1300, M1700, P("city", teaX, teaY, "临川市 · 街心广场茶座（棚下）"));
                Seg(l, M1700, M1830, P("city", oldX, oldY, "临川市 · 东门老街（雨天收摊早）"));
                Seg(l, M1830, M2630, Home(14));
                return;
            }
            if (wd == 2)
            {
                Seg(l, M0600, M0900, P("city", teaX, teaY, "临川市 · 街心广场茶座"));
                Seg(l, M0900, M1200, RL("forest", "青丘林 · 陪沈先生寻旧物", 22f, -9f, 20f, -5.5f, 16f, -8f, 18f, -10f, 22f, -11f));
                Seg(l, M1200, M1630, P("forest", 16.0f, -8.0f, "青丘林 · 迷谷林（陪沈先生寻旧物）"));
                Seg(l, M1630, M1700, R("city", "临川市 · 回茶座", 16f, -5f, 18f, 2f, teaX, teaY));
                Seg(l, M1700, M1930, Act(P("city", 20.6f, 5.4f, "临川市 · 街心广场茶座讲古下棋（与沈先生）"), "chess"));
                Seg(l, M1930, M2630, Home(14));
                return;
            }
            if (wd != 6 && !snow)
            {
                Seg(l, M0600, M1100, P("city", teaX, teaY, "临川市 · 街心广场茶座"));
                Seg(l, M1100, M1300, Act(P("city", 11.8f, -4.6f, "临川市 · 食肆门口摆桌聊天（与阿伯）"), "chat"));
                Seg(l, M1300, M1700, P("city", teaX, teaY, "临川市 · 街心广场茶座"));
            }
            else Seg(l, M0600, M1700, P("city", teaX, teaY, "临川市 · 街心广场茶座"));
            Seg(l, M1700, M1930, P("city", oldX, oldY, "临川市 · 东门老街"));
            Seg(l, M1930, M2630, Home(14));
        }

        // ------------------------------------------------------------ 对外查询
        public static SchedSlot Current(int npcIndex)
        {
            EnsureCompiled();
            if (npcIndex < 0 || npcIndex >= NpcCount) return Away("云游在外");
            var segs = plans[npcIndex];
            if (segs == null || segs.Count == 0) return Away("歇下了");
            int m = TimeService.Minutes;
            for (int i = 0; i < segs.Count; i++)
            {
                var s = segs[i];
                if (m >= s.from && m < s.to) return s.slot;
            }
            return segs[segs.Count - 1].slot;
        }

        /// <summary>此刻在哪（给手札好感页用）。</summary>
        public static string WhereText(int npcIndex)
        {
            var s = Current(npcIndex);
            return s != null ? s.place : "";
        }

        public static string SlotKey(SchedSlot s)
        {
            if (s == null) return "null";
            string k = (s.map ?? "") + "|" + Mathf.RoundToInt(s.pos.x * 10f) + "|" + Mathf.RoundToInt(s.pos.y * 10f)
                + (s.useBaked ? "|B" : "") + (s.atHome ? "|H" : "") + "|" + (s.shopId ?? "")
                + "|" + (s.roomId ?? "") + (s.sleeping ? "|S" : "") + "|A" + (s.act ?? "");
            if (s.route != null && s.route.Length > 0)
            {
                k += "|R" + s.route.Length + ":" + Mathf.RoundToInt(s.route[0].x * 10f) + "," + Mathf.RoundToInt(s.route[0].y * 10f);
            }
            return k;
        }

        /// <summary>走路中的 NPC 每帧同步名字标签与交谈点。</summary>
        public static void SyncNpcAttachments(MapController map, int npcIndex, Vector2 pos, Interactable chat, bool sleeping = false)
        {
            if (map == null) return;
            MoveLabel(map, npcIndex, pos, true, sleeping);
            if (chat != null && chat.kind == InteractKind.Chat)
                chat.transform.position = new Vector3(pos.x, pos.y + 0.2f, 0f);
        }

        static void MoveLabel(MapController map, int npcIndex, Vector2 worldPos, bool visible, bool sleeping = false)
        {
            var labels = map.transform.Find("WorldLabels");
            if (labels == null) return;
            string[] names = { "NPC" + (npcIndex + 1) + "Tag", "NPCR_" + (npcIndex + 1) + "Tag" };
            for (int n = 0; n < names.Length; n++)
            {
                var t = labels.Find(names[n]);
                if (t == null) continue;
                if (t.gameObject.activeSelf != visible) t.gameObject.SetActive(visible);
                if (!visible) continue;
                var ui = t.GetComponent<Text>();
                if (ui != null)
                {
                    string nm = VillagerService.Get(npcIndex).name + (sleeping ? "（已睡下）" : "");
                    if (ui.text != nm) ui.text = nm;
                }
                var rt = t as RectTransform;
                if (rt != null) rt.anchoredPosition = (worldPos + new Vector2(0f, 1.55f)) / 0.02f;
                else t.position = new Vector3(worldPos.x, worldPos.y + 1.55f, 0f);
            }
        }

        public static Interactable FindNearestChat(int npcIndex, Vector2 pos)
        {
            Interactable best = null;
            float bestD = 9f;
            var its = Object.FindObjectsOfType<Interactable>(true);
            for (int c = 0; c < its.Length; c++)
            {
                var it = its[c];
                if (it == null || it.kind != InteractKind.Chat || it.npcIndex != npcIndex) continue;
                float d = ((Vector2)it.transform.position - pos).sqrMagnitude;
                if (d < bestD) { bestD = d; best = it; }
            }
            return best;
        }

        static void SpawnRuntimeNpc(MapController map, int npcIndex, Vector2 pos)
        {
            var prof = VillagerService.Get(npcIndex);
            var go = new GameObject("RuntimeNPC_" + npcIndex);
            go.transform.SetParent(map.transform, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.SetActive(false);
            var pc = go.AddComponent<PixelCharacter>();
            pc.npcIndex = npcIndex;
            pc.facing = 0;
            pc.frame = 0;
            go.SetActive(true);   // Awake → Build

            var chatGo = new GameObject("RuntimeChat_" + npcIndex);
            chatGo.transform.SetParent(go.transform, false);
            chatGo.transform.position = new Vector3(pos.x, pos.y + 0.2f, 0f);
            var it = chatGo.AddComponent<Interactable>();
            it.kind = InteractKind.Chat;
            it.npcIndex = npcIndex;
            it.prompt = "交谈 · " + prof.name;
            it.title = prof.name;
            it.radius = 2.0f;

            var labels = map.transform.Find("WorldLabels");
            if (labels != null)
            {
                var txt = UIFactory.CenterText(labels, "NPCR_" + (npcIndex + 1) + "Tag", prof.name, 34, Palette.ParchmentLight,
                    TextAnchor.MiddleCenter, Vector2.zero, new Vector2(520f, 90f), AppFonts.UI, shadow: true);
                txt.fontStyle = FontStyle.Bold;
                txt.rectTransform.anchoredPosition = (pos + new Vector2(0f, 1.55f)) / 0.02f;
            }
        }

        static Vector2 SlotStartPos(SchedSlot slot)
        {
            if (slot.route != null && slot.route.Length > 0) return slot.route[0];
            return slot.pos;
        }

        /// <summary>把本场景里的村民、交谈点与名字标签对齐到当前时间表（缺失的补生成；走路中的继续按 NpcWalker 移动）。</summary>
        public static void Apply(MapController map)
        {
            if (map == null) return;
            EnsureCompiled();
            lastMinute = TimeService.Minutes;
            // 所有村民（含不在本场景的）都记下当前槽位签名，否则无关村民换段会让 Tick 每分钟都判定"有变化"
            for (int i = 0; i < NpcCount; i++) lastSig[i] = SlotKey(Current(i));

            // 先记下场景里烘焙好的站位（任何人被挪走之前），否则开局就进屋/睡下的村民会把室内坐标误当室外站位
            var allChars = Object.FindObjectsOfType<PixelCharacter>(true);
            for (int c = 0; c < allChars.Length; c++)
            {
                var pc = allChars[c];
                if (pc == null || pc.npcIndex < 0 || pc.npcIndex >= NpcCount) continue;
                if (!string.IsNullOrEmpty(pc.beastKey)) continue;
                if (pc.gameObject.name.StartsWith("RuntimeNPC_")) continue;
                int id = pc.GetInstanceID();
                if (!basePos.ContainsKey(id)) basePos[id] = pc.transform.position;
            }
            var allIts = Object.FindObjectsOfType<Interactable>(true);
            for (int c = 0; c < allIts.Length; c++)
            {
                var it = allIts[c];
                if (it == null || it.kind != InteractKind.Chat) continue;
                if (it.gameObject.name.StartsWith("RuntimeChat_")) continue;
                if (!it.schedHasBase) { it.schedHasBase = true; it.schedBasePos = it.transform.position; }
            }

            var labelRoot = map.transform.Find("WorldLabels");
            if (labelRoot != null)
            {
                for (int i = 0; i < NpcCount; i++)
                {
                    var tag = labelRoot.Find("NPC" + (i + 1) + "Tag");
                    if (tag != null && tag.gameObject.activeSelf) tag.gameObject.SetActive(false);
                }
            }
            var seen = new HashSet<int>();
            var chars = Object.FindObjectsOfType<PixelCharacter>(true);

            // 1) 本场景已有的村民小人
            for (int c = 0; c < chars.Length; c++)
            {
                var pc = chars[c];
                if (pc == null || pc.npcIndex < 0 || pc.npcIndex >= NpcCount) continue;
                if (!string.IsNullOrEmpty(pc.beastKey)) continue;
                seen.Add(pc.npcIndex);
            }

            // 2) 缺的补生成（在本场景应有位置的）
            for (int i = 0; i < NpcCount; i++)
            {
                var slot = Current(i);
                if (string.IsNullOrEmpty(slot.map) || slot.map != map.mapId) continue;
                if (seen.Contains(i)) continue;
                SpawnRuntimeNpc(map, i, SlotStartPos(slot));
            }
            chars = Object.FindObjectsOfType<PixelCharacter>(true);

            var activeChar = new Dictionary<int, PixelCharacter>();
            for (int c = 0; c < chars.Length; c++)
            {
                var pc = chars[c];
                if (pc == null || pc.npcIndex < 0 || pc.npcIndex >= NpcCount) continue;
                if (!string.IsNullOrEmpty(pc.beastKey)) continue;
                int i = pc.npcIndex;
                var slot = Current(i);
                lastSig[i] = SlotKey(slot);
                bool here = !string.IsNullOrEmpty(slot.map) && slot.map == map.mapId;
                bool wasActive = pc.gameObject.activeSelf;
                if (wasActive != here) pc.gameObject.SetActive(here);
                if (!here) continue;
                activeChar[i] = pc;

                bool runtime = pc.gameObject.name.StartsWith("RuntimeNPC_");
                bool baked = slot.useBaked && !runtime;
                if (baked)
                {
                    Vector3 bp;
                    if (!basePos.TryGetValue(pc.GetInstanceID(), out bp)) { bp = pc.transform.position; basePos[pc.GetInstanceID()] = bp; }
                    pc.transform.position = new Vector3(bp.x, bp.y, 0f);
                    var bw = pc.GetComponent<NpcWalker>();
                    if (bw != null) bw.SetSlot(slot, true);   // 停下步行组件，免得还朝旧路点走
                    MoveLabel(map, i, bp, true);
                    continue;
                }
                var walker = pc.GetComponent<NpcWalker>();
                if (walker == null)
                {
                    Vector2 start = SlotStartPos(slot);
                    pc.transform.position = new Vector3(start.x, start.y, 0f);
                    MoveLabel(map, i, start, true, slot.sleeping);
                    walker = pc.gameObject.AddComponent<NpcWalker>();
                    walker.Init(map, pc, i, slot);
                }
                else
                {
                    walker.SetSlot(slot, !wasActive);
                }
            }

            // 3) 交谈交互点
            var its = Object.FindObjectsOfType<Interactable>(true);
            for (int c = 0; c < its.Length; c++)
            {
                var it = its[c];
                if (it == null || it.kind != InteractKind.Chat) continue;
                int i = it.npcIndex;
                if (i < 0 || i >= NpcCount) continue;
                var slot = Current(i);
                // 已睡下的村民交谈点关闭（靠近没有 [F] 交谈提示，也不能送礼）
                bool here = !string.IsNullOrEmpty(slot.map) && slot.map == map.mapId && !slot.sleeping;
                if (it.gameObject.activeSelf != here) it.gameObject.SetActive(here);
                if (!here) continue;
                bool runtime = it.gameObject.name.StartsWith("RuntimeChat_");
                if (slot.useBaked && !runtime)
                {
                    if (!it.schedHasBase) { it.schedHasBase = true; it.schedBasePos = it.transform.position; }
                    it.transform.position = it.schedBasePos;
                }
                else
                {
                    Vector2 pos = activeChar.TryGetValue(i, out var apc) ? (Vector2)apc.transform.position : SlotStartPos(slot);
                    it.transform.position = new Vector3(pos.x, pos.y + 0.2f, 0f);
                }
            }

            // 4) 祭典交互点：只在祭典当天出现
            bool festDay = FestivalService.Today != null;
            for (int c = 0; c < its.Length; c++)
            {
                var it = its[c];
                if (it == null || it.kind != InteractKind.Festival) continue;
                if (it.gameObject.activeSelf != festDay) it.gameObject.SetActive(festDay);
            }

            // 5) 歇业牌 / 店门提示 / 门口托付竹篮 / 节日摊位
            VillageLifeService.OnScheduleApplied(map);
        }

        /// <summary>每帧调用：分钟跨过时间段边界时，对齐村民位置/路线。</summary>
        public static void Tick(MapController map)
        {
            if (map == null) return;
            EnsureCompiled();
            int m = TimeService.Minutes;
            if (m == lastMinute) return;
            lastMinute = m;
            bool changed = false;
            for (int i = 0; i < NpcCount; i++)
            {
                var s = Current(i);
                if (SlotKey(s) != lastSig[i]) { changed = true; break; }
            }
            if (changed) Apply(map);
        }

        static readonly Dictionary<int, Vector3> basePos = new Dictionary<int, Vector3>();
    }
}
