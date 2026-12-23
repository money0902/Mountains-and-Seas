using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    public class ErrandDef
    {
        public int npc;
        public string itemId;
        public int count;
        public int coins;
        public string wish;
    }

    /// <summary>
    /// v0.8 村落生活细节：路上偶遇寒暄气泡、每日邻里传闻、门口小托付、店主离店歇业牌、节日摊位与次日余韵。
    /// 只读当天日期 / 天气 / 好感与 flags，不升存档结构。
    /// </summary>
    public static class VillageLifeService
    {
        public const int ErrandAffinity = 8;

        // ------------------------------------------------------------ 每日门口小托付
        static readonly ErrandDef[] errands =
        {
            new ErrandDef { npc = 0, itemId = "CONS_BREAD", count = 2, coins = 70, wish = "给巡田的人备些麦饼当干粮" },
            new ErrandDef { npc = 1, itemId = "MAT_BAMBOO", count = 3, coins = 80, wish = "修补古树围栏，缺几根青竹" },
            new ErrandDef { npc = 2, itemId = "FRG_ZHUYU", count = 3, coins = 90, wish = "配一剂止血的祝余草" },
            new ErrandDef { npc = 3, itemId = "FRG_FERN", count = 3, coins = 80, wish = "给村塾的学童添个菜" },
            new ErrandDef { npc = 4, itemId = "FRG_SHATANG", count = 2, coins = 100, wish = "供在狐祠案上的供果" },
            new ErrandDef { npc = 5, itemId = "FRG_DANDELION", count = 3, coins = 80, wish = "扎花束用的蒲公英" },
            new ErrandDef { npc = 6, itemId = "FRG_SHOOT", count = 3, coins = 80, wish = "给杂货架添几把鲜竹笋" },
            new ErrandDef { npc = 7, itemId = "MIN_COAL", count = 3, coins = 90, wish = "炉火要压几块石涅" },
            new ErrandDef { npc = 8, itemId = "MAT_WOOD", count = 4, coins = 90, wish = "赶工一张桌子的木料" },
            new ErrandDef { npc = 9, itemId = "CONS_PINCHA", count = 1, coins = 90, wish = "待客用的一盅薲草茶" },
            new ErrandDef { npc = 10, itemId = "FRG_DANDELION", count = 3, coins = 80, wish = "晒一簸箕蒲公英入药" },
            new ErrandDef { npc = 11, itemId = "FRG_MUSHROOM_B", count = 3, coins = 80, wish = "炖山菌汤要的褐蕈" },
            new ErrandDef { npc = 12, itemId = "CONS_SPRING", count = 2, coins = 70, wish = "泡茶用的两壶山泉" },
            new ErrandDef { npc = 13, itemId = "FRG_BERRY", count = 3, coins = 80, wish = "做野莓酥的野莓" },
            new ErrandDef { npc = 14, itemId = "FRG_SHATANG", count = 2, coins = 80, wish = "配茶的一碟沙棠果" },
        };

        static int TodayDay => SeasonWeatherService.Day;
        static string ErrandDoneFlag(int day) => "errand_done_" + day;

        public static ErrandDef TodayErrand
        {
            get
            {
                int d = Mathf.Max(1, TodayDay) - 1;
                return errands[d % errands.Length];
            }
        }

        public static bool ErrandDoneToday => InventoryManager.HasFlag(ErrandDoneFlag(TodayDay));

        /// <summary>托付交付的住宅（阿满婚后仍收在花圃小院门口）。</summary>
        static HouseDef ErrandHomeOf(int npc)
        {
            var h = HouseService.HomeOf(npc);
            if (h != null && h.id == HouseService.Guilu) h = HouseService.Find("aman_house");
            return h;
        }

        public static string ErrandSummaryLine()
        {
            var e = TodayErrand;
            if (e == null) return "";
            var p = VillagerService.Get(e.npc);
            var home = ErrandHomeOf(e.npc);
            string where = home != null ? home.name : "家门口";
            return p.name + "：" + e.wish + "（" + e.count + " 份「" + ItemDatabase.FullName(e.itemId) + "」，放到" + where + "门口的竹篮）";
        }

        public static void ShowErrandBasket(MapController map)
        {
            if (map == null) return;
            if (ErrandDoneToday)
            {
                map.ShowNotice("归庐门口的小竹篮", "今日门口的小托付已经办妥了。\n小竹篮里空空的，明早兴许又会有新的纸条。");
                return;
            }
            var e = TodayErrand;
            var p = VillagerService.Get(e.npc);
            var home = ErrandHomeOf(e.npc);
            string where = home != null ? home.name + "（" + HouseService.MapTitle(home.mapId) + "）" : "家门口";
            string msg = p.name + "在篮子里留了张纸条：\n\n「" + e.wish + "」\n\n劳烦录师备 " + e.count + " 份「" + ItemDatabase.FullName(e.itemId)
                + "」，放到" + where + "门口的竹篮里。\n酬谢：" + e.coins + " 文 · " + p.name + "好感 +" + ErrandAffinity;
            map.ShowNotice("门口的小托付", msg);
        }

        public static void TryDeliver(MapController map, string houseId)
        {
            if (map == null || string.IsNullOrEmpty(houseId)) return;
            if (ErrandDoneToday)
            {
                if (map.hud != null) map.hud.Toast("今日的门口托付已经办妥了。");
                return;
            }
            var e = TodayErrand;
            var home = ErrandHomeOf(e.npc);
            if (home == null || home.id != houseId) return;
            var p = VillagerService.Get(e.npc);
            string full = ItemDatabase.FullName(e.itemId);
            int have = InventoryManager.CountOf(e.itemId);
            if (have < e.count)
            {
                if (map.hud != null) map.hud.Toast("竹篮里还空着：" + p.name + "托付要 " + e.count + " 份「" + full + "」（行囊现有 " + have + " 份）。");
                AudioService.PlaySfx("sfx_error", 0.75f);
                return;
            }
            int removed = InventoryManager.RemoveWhere(s => s != null && s.count > 0 && InventoryManager.Matches(s.id, e.itemId), e.count);
            if (removed < e.count) return;
            PlayerStats.AddCoins(e.coins);
            int aff = VillagerService.AddAffinity(e.npc, ErrandAffinity);
            InventoryManager.SetFlag(ErrandDoneFlag(TodayDay));
            GameStateManager.EnsureInstance().Save();
            if (map.hud != null)
            {
                map.hud.Toast(home.name + "门口的竹篮已装满：" + p.name + "的托付办妥了！酬谢 " + e.coins + " 文 · " + p.name + "好感 +" + aff);
                map.hud.RefreshAll();
            }
            AudioService.PlaySfx("sfx_coin", 0.8f);
            RefreshErrand(map);
        }

        static void RefreshErrand(MapController map)
        {
            bool done = ErrandDoneToday;
            var e = TodayErrand;
            HouseDef home = e != null ? ErrandHomeOf(e.npc) : null;
            for (int i = 0; i < drops.Count; i++)
            {
                var it = drops[i];
                if (it == null) continue;
                bool on = !done && home != null && it.arg == home.id;
                if (it.gameObject.activeSelf != on) it.gameObject.SetActive(on);
                if (i < dropTags.Count && dropTags[i] != null)
                {
                    if (dropTags[i].gameObject.activeSelf != on) dropTags[i].gameObject.SetActive(on);
                }
            }
        }

        // ------------------------------------------------------------ 每日传闻 / 节日余韵 / 生日
        static readonly string[] rumorTails =
        {
            "最近总往青丘林跑，说是夜里林子会发光。",
            "家的灯昨夜亮到子时才熄，不知在忙些什么。",
            "最近逢人就问城里的新鲜事，心思怕是飞远了。",
            "屋里总飘出股药香，八成又在琢磨什么新方子。",
            "最近练起了拳脚，天不亮就能听见动静。",
            "门前多了只小木凳，说是给路过歇脚的人留的。",
            "近来总盯着天看，说是在等一场好雨。",
            "最近把旧书翻了又翻，书页里都夹满了纸条。",
            "托人从城里捎了包新茶，宝贝得很，谁也不让碰。",
            "最近常去老井边打水，说是井水泡茶格外甜。",
            "这两天心情极好，走路都带着哼唱。",
            "在院里新种了一株花，天天守着，生怕长歪了。",
        };

        static readonly string[] rumorDetails =
        {
            "其实呀，是去给青丘狐阿绯送吃食的。",
            "听说是照着古方给归庐备一份乔迁礼呢。",
            "据说还托人打听去临川的班车几时开。",
            "方子是给村塾里那帮皮孩子防暑的。",
            "练得还挺像样，说不定哪天真能举石锁。",
            "那木凳做得精细，八成花了不少心思。",
            "他（她）说，好雨知时节，庄稼和人一样。",
            "有人瞧见纸条上写着你的名字，别往外说。",
            "那茶是留给贵客的，只怕你也快轮上了。",
            "有人馋那口井水，提着桶跟去瞧过，啥也没见着。",
            "听说是收了份称心的礼，乐了好几天。",
            "那株花据说是照着你夸过的那枝配的色。",
        };

        static readonly string[] festivalAfterLines =
        {
            "那天的锣鼓，我到现在耳朵还嗡嗡响。",
            "摊位上的陶埙我都没抢着，可惜了。",
            "明年我还要摆头一个摊！",
            "人多得哟，连茶碗都不够使了。",
            "那盏灯笼现在还挂在窗棂上呢。",
            "要不是身子骨不许，我真想再挤一回。",
        };

        public static string TodayRumorText()
        {
            int today = Mathf.Max(1, TodayDay);
            int subj = (today * 5 + 2) % VillagerService.Count;
            int k = (today * 7 + subj * 3) % rumorTails.Length;
            return "听说" + VillagerService.Get(subj).name + rumorTails[k];
        }

        /// <summary>与村民聊天时的一次性今日见闻：节日次日余韵 / 每日传闻（按好感补细节）。没有新内容返回 null。</summary>
        public static string ChatIntro(int npc)
        {
            int today = Mathf.Max(1, TodayDay);
            string speaker = VillagerService.Get(npc).name;
            var yFest = FestivalService.ForDay(today - 1);
            string afterFlag = "fest_after_" + today;
            if (yFest != null && !InventoryManager.HasFlag(afterFlag))
            {
                InventoryManager.SetFlag(afterFlag);
                string line = festivalAfterLines[(today + npc) % festivalAfterLines.Length];
                return "（" + speaker + "还念叨着昨天的" + yFest.name + "：「" + line + "」）";
            }
            string rFlag = "rumor_" + today;
            if (InventoryManager.HasFlag(rFlag)) return null;
            InventoryManager.SetFlag(rFlag);
            int subj = (today * 5 + 2) % VillagerService.Count;
            if (subj == npc) subj = (subj + 3) % VillagerService.Count;
            int k = (today * 7 + subj * 3) % rumorTails.Length;
            string text = "（" + speaker + "压低声音）听说" + VillagerService.Get(subj).name + rumorTails[k];
            if (VillagerService.Affinity(npc) >= 50) text += "……" + rumorDetails[k];
            return text + "\n" + speaker + "摆摆手：「可别说是从我这儿听的。」（今日传闻）";
        }

        // ------------------------------------------------------------ 路上偶遇寒暄气泡
        class BubbleEntry
        {
            public Transform follow;
            public Transform label;
            public Text text;
            public float until;
            public float lift;
        }

        static readonly List<BubbleEntry> bubbles = new List<BubbleEntry>();
        static readonly Dictionary<int, float> spokeAt = new Dictionary<int, float>();
        static readonly Dictionary<int, float> pairAt = new Dictionary<int, float>();
        static MapController bubbleMap;
        static float nextScanAt;
        static float nextEventAt;

        static readonly string[] villagerGreets =
        {
            "地里有草就拔一拔，别误了农时。",
            "林子里的古树，我替你看着。",
            "去采药啊，回头给你留两枝。",
            "温书了么？不曾温，便与我说两句闲话。",
            "咦，你身上又有云笺的气味了。",
            "花圃的花开得正好，来看呀！",
            "要补货就早些来，晚了可不候着。",
            "炉子正热，打铁改天来！",
            "好木料难寻哪……",
            "脚步轻些，别惊了架上的古物。",
            "天色多变，记得添衣。",
            "今儿灶上炖着汤，香不香？",
            "这条老街的事，我门儿清！",
            "回村去呀？替我向阿桑姐问好！",
            "茶要趁热，话要趁早。",
        };

        static string Pick(string[] arr, int k)
        {
            if (arr == null || arr.Length == 0) return "";
            return arr[((k % arr.Length) + arr.Length) % arr.Length];
        }

        static string GreetLine(int npc)
        {
            var w = SeasonWeatherService.Weather;
            if (CalendarUtil.IsRainyWeather(w))
                return Pick(new[] { "雨下起来了，先避一避吧。", "这雨一时半会儿停不了。", "衣裳都要淋透了，快寻处屋檐！" }, npc);
            if (w == WeatherKind.Snow)
                return Pick(new[] { "好雪！路上滑，慢些走。", "这雪一落，山野都白了。", "搓搓手，雪天里倒精神。" }, npc);
            if (w == WeatherKind.Wind)
                return Pick(new[] { "今儿风大，帽子都要吹跑了。", "风一起，晾的衣裳都飞了。", "这风里带着山里的潮气呢。" }, npc);
            string place = ScheduleService.WhereText(npc) ?? "";
            if (place.Contains("药田")) return "药田里的草正鲜，你要不要来搭把手？";
            if (place.Contains("采药")) return "进林子采药去，回头见。";
            if (place.Contains("扫")) return "落叶扫了又落，可真扫不完。";
            if (place.Contains("钓")) return "嘘——莫惊了我的鱼。";
            if (place.Contains("卖花")) return "今早新摘的花，挑一枝吧？";
            if (place.Contains("茶")) return "来一碗茶再走嘛。";
            if (place.Contains("下棋") || place.Contains("棋盘")) return "将军！……哎，你来得正好，替我看一步。";
            if (place.Contains("讲古")) return "故事讲到一半，坐下听听？";
            if (place.Contains("打拳") || place.Contains("健身")) return "一、二——你要不要也来比划两下？";
            if (SeasonWeatherService.SeasonIndex == 0) return Pick(new[] { "春阳正好，地里的苗都精神了。", "春风一吹，人就犯懒喽。" }, npc);
            return Pick(villagerGreets, npc);
        }

        static void PairLines(int a, int b, out string la, out string lb)
        {
            bool swapped = a > b;
            if (swapped) { int t = a; a = b; b = t; }
            if (a == 2 && b == 5) { la = "阿满，花摊收啦？"; lb = "嗯！阿桑姐今儿药草卖完了吗？"; }
            else if (a == 7 && b == 8) { la = "老鲁，收工了？"; lb = "收工！明儿见。"; }
            else if (a == 6 && b == 11) { la = "放心，我先把三张藏袖里！"; lb = "柳婶，明儿牌桌可别迟到。"; }
            else if (a == 12 && b == 13) { la = "哎，跟得上跟不上？"; lb = "阿伯，走慢些！"; }
            else if (a == 9 && b == 14) { la = "茶座见，老规矩。"; lb = "沈先生，茶座见。"; }
            else { la = "忙着呢？"; lb = "可不是嘛，回头聊。"; }
            if (swapped) { string t2 = la; la = lb; lb = t2; }
        }

        static void ShowBubble(MapController map, NpcWalker w, string text, float dur, float lift = 0f)
        {
            if (map == null || w == null || string.IsNullOrEmpty(text)) return;
            var labels = map.transform.Find("WorldLabels");
            if (labels == null) return;
            string name = "BubbleTag_" + (w.NpcIndex + 1);
            Transform t = labels.Find(name);
            Text ui = t != null ? t.GetComponent<Text>() : null;
            if (t == null || ui == null)
            {
                ui = UIFactory.CenterText(labels, name, text, 26, new Color(1f, 0.95f, 0.80f, 1f),
                    TextAnchor.MiddleCenter, Vector2.zero, new Vector2(1000f, 80f), AppFonts.UI, shadow: true, style: FontStyle.Bold);
                ui.horizontalOverflow = HorizontalWrapMode.Overflow;
                ui.raycastTarget = false;
                t = ui.transform;
            }
            ui.text = text;
            if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
            float now = Time.unscaledTime;
            BubbleEntry e = null;
            for (int i = 0; i < bubbles.Count; i++) if (bubbles[i].label == t) { e = bubbles[i]; break; }
            if (e == null)
            {
                e = new BubbleEntry { label = t, text = ui };
                bubbles.Add(e);
            }
            e.follow = w.transform;
            e.until = now + dur;
            e.lift = lift;
            Vector3 p = w.transform.position;
            ((RectTransform)t).anchoredPosition = (new Vector2(p.x, p.y + 2.15f + lift)) / 0.02f;
        }

        static void HideAllBubbles()
        {
            for (int i = 0; i < bubbles.Count; i++)
                if (bubbles[i].label != null) bubbles[i].label.gameObject.SetActive(false);
            bubbles.Clear();
            spokeAt.Clear();
            pairAt.Clear();
        }

        /// <summary>每帧由 MapController.Update 调用：维护气泡跟随/消失，并定期扫描偶遇寒暄；顺带刷新门口托付标记。</summary>
        public static void Tick(MapController map)
        {
            if (map == null) return;
            float now = Time.unscaledTime;
            if (bubbleMap != map)
            {
                HideAllBubbles();
                bubbleMap = map;
                nextScanAt = 0f;
                nextEventAt = 0f;
            }
            for (int i = bubbles.Count - 1; i >= 0; i--)
            {
                var b = bubbles[i];
                if (b.label == null) { bubbles.RemoveAt(i); continue; }
                bool expired = now >= b.until || b.follow == null || !b.follow.gameObject.activeInHierarchy;
                if (expired)
                {
                    if (b.label.gameObject.activeSelf) b.label.gameObject.SetActive(false);
                    continue;
                }
                Vector3 p = b.follow.position;
                ((RectTransform)b.label).anchoredPosition = (new Vector2(p.x, p.y + 2.15f + b.lift)) / 0.02f;
            }
            if (now < nextScanAt) return;
            nextScanAt = now + 0.9f;
            RefreshErrand(map);
            if (map.InputBlocked || map.player == null) return;
            var walkers = Object.FindObjectsOfType<NpcWalker>();
            if (walkers == null || walkers.Length == 0) return;
            for (int i = walkers.Length - 1; i >= 0; i--)
                if (walkers[i] == null || !walkers[i].isActiveAndEnabled || walkers[i].Sleeping) walkers[i] = null;
            Vector2 pp = map.player.transform.position;

            // 1) 两位村民路上碰面（在玩家视野附近才播），让「关系」看得见
            if (now >= nextEventAt && walkers.Length >= 2)
            {
                for (int i = 0; i < walkers.Length; i++)
                {
                    var a = walkers[i];
                    if (a == null) continue;
                    if (Vector2.Distance(a.transform.position, pp) > 9f) continue;
                    for (int j = i + 1; j < walkers.Length; j++)
                    {
                        var b = walkers[j];
                        if (b == null) continue;
                        if (Vector2.Distance(a.transform.position, b.transform.position) > 3.2f) continue;
                        int key = Mathf.Min(a.NpcIndex, b.NpcIndex) * 100 + Mathf.Max(a.NpcIndex, b.NpcIndex);
                        if (pairAt.TryGetValue(key, out float last) && now < last + 45f) continue;
                        PairLines(a.NpcIndex, b.NpcIndex, out string la, out string lb);
                        ShowBubble(map, a, la, 2.6f);
                        ShowBubble(map, b, lb, 2.6f, 0.62f);
                        pairAt[key] = now;
                        nextEventAt = now + 5.5f;
                        break;
                    }
                    if (now < nextEventAt) break;
                }
            }

            // 2) 玩家走近村民：抬头寒暄一句
            if (now >= nextEventAt)
            {
                for (int i = 0; i < walkers.Length; i++)
                {
                    var w = walkers[i];
                    if (w == null) continue;
                    int npc = w.NpcIndex;
                    if (Vector2.Distance(w.transform.position, pp) > 4.0f) continue;
                    if (spokeAt.TryGetValue(npc, out float last) && now < last + 26f) continue;
                    ShowBubble(map, w, GreetLine(npc), 2.6f);
                    spokeAt[npc] = now;
                    nextEventAt = now + 4.5f;
                    break;
                }
            }
        }

        // ------------------------------------------------------------ 运行时物件：竹篮 / 交付点 / 节日摊位
        static readonly List<Interactable> drops = new List<Interactable>();
        static readonly List<Transform> dropTags = new List<Transform>();
        static readonly List<GameObject> stalls = new List<GameObject>();

        static GameObject AddSprite(Transform parent, string name, string sprite, float x, float y, float scale, int orderOffset, Color? tint = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, y, 0f);
            if (!Mathf.Approximately(scale, 1f)) go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PixelArt.Prop(sprite);
            if (tint.HasValue) sr.color = tint.Value;
            sr.sortingOrder = 1000 + Mathf.RoundToInt(-y * 100f) + orderOffset;
            return go;
        }

        /// <summary>MapController.Start 调用（HouseInteriorService.Setup 之后、ScheduleService.Apply 之前）。</summary>
        public static void Setup(MapController map)
        {
            if (map == null) return;
            drops.Clear();
            dropTags.Clear();
            stalls.Clear();
            Transform labels = map.transform.Find("WorldLabels");

            if (map.mapId == "farm")
            {
                var basketPos = new Vector2(-37.2f, 17.0f);
                AddSprite(map.transform, "HomeDoorBasket", "crate", basketPos.x, basketPos.y, 0.72f, 0, new Color(0.98f, 0.88f, 0.70f, 1f));
                var go = new GameObject("HomeDoorBasketSpot");
                go.transform.SetParent(map.transform, false);
                go.transform.position = new Vector3(basketPos.x, basketPos.y, 0f);
                var it = go.AddComponent<Interactable>();
                it.kind = InteractKind.DoorErrand;
                it.prompt = "查看 · 归庐门口的小竹篮";
                it.title = "门口的小托付";
                it.radius = 1.9f;
            }

            var houses = HouseService.All;
            for (int i = 0; i < houses.Length; i++)
            {
                var h = houses[i];
                if (h == null || h.id == HouseService.Guilu) continue;
                var sp = HouseInteriorService.Spec(h.id);
                if (sp == null || sp.mapId != map.mapId) continue;
                Vector2 pos = sp.doorPos + new Vector2(1.25f, -0.25f);
                var go = new GameObject("ErrandDrop_" + h.id);
                go.transform.SetParent(map.transform, false);
                go.transform.position = new Vector3(pos.x, pos.y, 0f);
                var it = go.AddComponent<Interactable>();
                it.kind = InteractKind.ErrandDrop;
                it.arg = h.id;
                it.prompt = "交付托付 · " + h.name + "门口";
                it.title = h.name;
                it.radius = 1.6f;
                go.SetActive(false);
                drops.Add(it);

                Transform tag = null;
                if (labels != null)
                {
                    var txt = UIFactory.CenterText(labels, "ErrandTag_" + h.id, "托付竹篮 · " + h.name, 24, new Color(1f, 0.86f, 0.5f, 1f),
                        TextAnchor.MiddleCenter, Vector2.zero, new Vector2(520f, 80f), AppFonts.UI, shadow: true);
                    txt.fontStyle = FontStyle.Bold;
                    txt.rectTransform.anchoredPosition = (pos + new Vector2(0f, 1.15f)) / 0.02f;
                    txt.gameObject.SetActive(false);
                    tag = txt.transform;
                }
                dropTags.Add(tag);
            }

            if (map.mapId == "city")
            {
                // 祭典摊位：平时收起，祭典当天摆出（店主各在摊前）
                float[,] stPos =
                {
                    { -34.0f, 6.9f }, { -4.0f, 6.9f }, { 30.0f, 6.9f },
                    { -16.0f, -6.6f }, { 12.0f, -6.6f }, { 42.5f, -6.6f },
                    { 16.0f, 4.2f },
                };
                for (int i = 0; i < stPos.GetLength(0); i++)
                {
                    var go = AddSprite(map.transform, "FestStall_" + i, "stall", stPos[i, 0], stPos[i, 1], 1f, 0);
                    go.SetActive(false);
                    stalls.Add(go);
                }
            }
        }

        /// <summary>ScheduleService.Apply 末尾调用：歇业牌 / 店门提示 / 托付标记 / 祭典摊位 全部对齐今日状态。</summary>
        public static void OnScheduleApplied(MapController map)
        {
            if (map == null) return;
            RefreshErrand(map);
            bool fest = FestivalService.Today != null;
            for (int i = 0; i < stalls.Count; i++)
                if (stalls[i] != null && stalls[i].activeSelf != fest) stalls[i].SetActive(fest);
            if (map.mapId != "city") return;

            Transform labels = map.transform.Find("WorldLabels");
            for (int n = 6; n <= 11; n++)
            {
                string shop = ScheduleService.ShopIdOfNpc(n);
                if (string.IsNullOrEmpty(shop)) continue;
                bool closed = !ScheduleService.IsShopOpenToday(shop);
                string title = ShopCatalog.TitleOf(shop);
                if (labels != null)
                {
                    string name = "RestSign_" + shop;
                    Transform t = labels.Find(name);
                    if (closed)
                    {
                        string note = ScheduleService.TodayNote(n);
                        string reason = (note.Contains("雨") || note.Contains("雪")) ? "避雨歇业" : "东家外出";
                        Text ui;
                        if (t == null)
                        {
                            ui = UIFactory.CenterText(labels, name, "", 24, new Color(1f, 0.84f, 0.52f, 1f),
                                TextAnchor.MiddleCenter, Vector2.zero, new Vector2(520f, 80f), AppFonts.UI, shadow: true);
                            ui.fontStyle = FontStyle.Bold;
                            t = ui.transform;
                        }
                        else ui = t.GetComponent<Text>();
                        if (ui != null) ui.text = "歇业牌 · " + reason;
                        bool north = shop == "grocery" || shop == "herb" || shop == "curio";
                        float ax = shop == "grocery" ? -34f : shop == "herb" ? -4f : shop == "curio" ? 30f : shop == "smith" ? -16f : shop == "tavern" ? 12f : 42.5f;
                        float ay = north ? 9.05f : -6.85f;
                        ((RectTransform)t).anchoredPosition = new Vector2(ax, ay) / 0.02f;
                        if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
                    }
                    else if (t != null && t.gameObject.activeSelf) t.gameObject.SetActive(false);
                }
            }

            // 店门交互提示：休市时追加「（今日休市）」
            var its = Object.FindObjectsOfType<Interactable>(true);
            for (int c = 0; c < its.Length; c++)
            {
                var it = its[c];
                if (it == null || it.kind != InteractKind.DoorRoom || it.room == null || !it.room.isShop) continue;
                string shop = it.room.shopId;
                if (string.IsNullOrEmpty(shop)) continue;
                if (string.IsNullOrEmpty(it.schedBasePrompt)) it.schedBasePrompt = it.prompt;
                bool closed = !ScheduleService.IsShopOpenToday(shop);
                string p = it.schedBasePrompt + (closed ? "（今日休市）" : "");
                if (it.prompt != p) it.prompt = p;
            }
        }
    }
}
