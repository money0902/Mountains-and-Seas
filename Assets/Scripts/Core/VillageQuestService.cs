using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Shanhai
{
    public class VillageQuestInfo
    {
        public int stage;
        public string title;
        public string desc;
        public string objective;
        public string guidePlace;
        public int rewardCoins;
        public int rewardAffinity;
        public string rewardItems = "";
        public string introScript = "";
        public string outroScript = "";
        public string beastKey = "";
        public string beastPlace = "";
        public string[] itemIds = new string[0];
        public int[] itemCounts = new int[0];
        public int talkNpc = -1;
        public string visitMap = "";
    }

    /// <summary>一次待播放的主线剧情（章节开场或收尾）。</summary>
    public class MainStoryScene
    {
        public int chapter;
        public bool outro;
        public string script;
    }

    /// <summary>
    /// 南山卷主线（9 章，一兽一章，终章九尾狐）：vq_1 ~ vq_9。
    /// 每章先与村长阿禾交谈看开场剧情，再去完成采集 / 交谈 / 到访 / 收服等目标，
    /// 条件齐备后再找阿禾看收尾剧情并结算。章序：狌狌→灌灌→赤鱬→旋龟→白猿→鹿蜀→山精→墨精→九尾狐。
    /// </summary>
    public static class VillageQuestService
    {
        public const int LastStage = 9;
        public const int DoneStage = 10;

        public static readonly VillageQuestInfo[] Stages =
        {
            new VillageQuestInfo { stage = 1, title = "第一章 · 麦田里的白耳客",
                desc = "你带着祖父留下的《山海经录》在招摇村落脚，对书里的世界一无所知。阿禾说，近来村西麦田夜里总被糟蹋，麦穗啃落一地，还留下几缕白毛。",
                objective = "备齐 野莓 ×2、木头 ×4 作见面礼；在 招摇村 · 麦田西缘 收服「狌狌」；回招摇村找阿禾复命。",
                guidePlace = "招摇村 · 田埂（清晨 / 白天）或村口老井旁（黄昏 / 夜晚）",
                rewardCoins = 150, rewardAffinity = 10, rewardItems = "CONS_BREAD:2",
                introScript = "Story/Main/ch_01_a", outroScript = "Story/Main/ch_01_b",
                beastKey = "shixing", beastPlace = "招摇村 · 麦田西缘",
                itemIds = new[] { "FRG_BERRY", "MAT_WOOD" }, itemCounts = new[] { 2, 4 } },
            new VillageQuestInfo { stage = 2, title = "第二章 · 古树上的呵声",
                desc = "青丘林古树空地夜夜传来像人呵斥的怪声，进林的樵夫都头昏脑涨、认不得路。阿禾翻书说那是「灌灌」，守林人岑伯就住在空地边。",
                objective = "采 薲草 ×1 给岑伯安神；与 青丘林 · 古树空地 的岑伯交谈；收服「灌灌」；带回 灌灌羽 ×1 交给阿禾。",
                guidePlace = "招摇村 · 田埂 / 村口老井旁",
                rewardCoins = 250, rewardAffinity = 12, rewardItems = "FRG_MIGU:1",
                introScript = "Story/Main/ch_02_a", outroScript = "Story/Main/ch_02_b",
                beastKey = "guanguan", beastPlace = "青丘林 · 古树空地",
                itemIds = new[] { "FRG_PINCAO", "MAT_GUANYU" }, itemCounts = new[] { 1, 1 }, talkNpc = 1 },
            new VillageQuestInfo { stage = 3, title = "第三章 · 清池里的人面鱼",
                desc = "入夏后井水忽然发苦，回春堂也收了好几个起红疹的病人。阿桑说青丘林清池与丽麂水泽的水面泛着墨色，阿禾让你先问她，再去水边看看。",
                objective = "与阿桑交谈打听病情；采 蒲公英 ×2、车前草 ×2；到 丽麂水泽 查看水色；收服「赤鱬」；带回 赤鱬 ×1 交给阿禾。",
                guidePlace = "招摇村 · 田埂 / 村口老井旁",
                rewardCoins = 260, rewardAffinity = 12, rewardItems = "CONS_SPRING:2",
                introScript = "Story/Main/ch_03_a", outroScript = "Story/Main/ch_03_b",
                beastKey = "chiru", beastPlace = "青丘林清池 / 丽麂水泽",
                itemIds = new[] { "FRG_DANDELION", "FRG_PLANTIAN", "FSH_CHIRU" }, itemCounts = new[] { 2, 2, 1 },
                talkNpc = 2, visitMap = "lili" },
            new VillageQuestInfo { stage = 4, title = "第四章 · 水泽中的玄甲",
                desc = "丽麂水泽的水位一夜涨了半尺，芦苇成片倒伏，水底还传出“判木”似的劈木声。阿禾说那是「旋龟」——佩之不聋，怕是卡在了泽心。",
                objective = "备好 石块 ×4、木头 ×4 垒埂修桩；在 丽麂水泽 收服「旋龟」；带回 旋龟甲 ×1 交给阿禾。",
                guidePlace = "招摇村 · 田埂 / 村口老井旁",
                rewardCoins = 300, rewardAffinity = 14, rewardItems = "CONS_BREAD:2",
                introScript = "Story/Main/ch_04_a", outroScript = "Story/Main/ch_04_b",
                beastKey = "xuangui", beastPlace = "丽麂水泽",
                itemIds = new[] { "MAT_STONE", "MAT_WOOD", "MAT_XUANGUI_SHELL" }, itemCounts = new[] { 4, 4, 1 } },
            new VillageQuestInfo { stage = 5, title = "第五章 · 堂庭水玉",
                desc = "临川市铁匠铺的一批玉料迟迟不到，说是堂庭山道近来玉矿黯淡，进山采玉的人总被白影掷石头。阿禾翻书：堂庭之山，多棪木，多白猿，多水玉。",
                objective = "前往 堂庭山道 查探玉矿；采 棪木 ×2 修缮矿架；收服「白猿」；带回 石英 ×1 给阿禾看成色。",
                guidePlace = "招摇村 · 田埂 / 村口老井旁",
                rewardCoins = 320, rewardAffinity = 14, rewardItems = "FRG_ZHUYU:1",
                introScript = "Story/Main/ch_05_a", outroScript = "Story/Main/ch_05_b",
                beastKey = "baiyuan", beastPlace = "堂庭山道",
                itemIds = new[] { "MAT_YANMU", "MIN_QUARTZ" }, itemCounts = new[] { 2, 1 }, visitMap = "tangting" },
            new VillageQuestInfo { stage = 6, title = "第六章 · 山道谣歌",
                desc = "堂庭山道深处一到夜里就飘起歌谣，樵夫听着听着便跟着走，天亮才在路边醒来。柳先生查书说那是「鹿蜀」，其音如谣。",
                objective = "采 赤芝 ×1、白芝 ×1 煮定魂汤；在 堂庭山道深处 收服「鹿蜀」；带回 鹿蜀鬃 ×1 交给阿禾。",
                guidePlace = "招摇村 · 田埂 / 村口老井旁",
                rewardCoins = 360, rewardAffinity = 15, rewardItems = "FRG_WHITE_ZHII:1",
                introScript = "Story/Main/ch_06_a", outroScript = "Story/Main/ch_06_b",
                beastKey = "lushu", beastPlace = "堂庭山道深处",
                itemIds = new[] { "FRG_RED_ZHII", "FRG_WHITE_ZHII", "MAT_LUSHU_MANE" }, itemCounts = new[] { 1, 1, 1 } },
            new VillageQuestInfo { stage = 7, title = "第七章 · 护山的石灵",
                desc = "堂庭山道的采药人抱怨，药田总被“会走的石头”踩坏，晾着的草药也被搬进石缝。阿禾说那是「山精」——山之精气所结，顽皮护山。",
                objective = "采 祝余草 ×1、荀草 ×1 给山精备“买路礼”；收服「山精」；带回 山精 ×1 交给阿禾。",
                guidePlace = "招摇村 · 田埂 / 村口老井旁",
                rewardCoins = 360, rewardAffinity = 15, rewardItems = "FRG_XUNCAO:1",
                introScript = "Story/Main/ch_07_a", outroScript = "Story/Main/ch_07_b",
                beastKey = "shanjing", beastPlace = "堂庭山道",
                itemIds = new[] { "FRG_ZHUYU", "FRG_XUNCAO", "MAT_SPIRIT" }, itemCounts = new[] { 1, 1, 1 } },
            new VillageQuestInfo { stage = 8, title = "第八章 · 石圈的墨影",
                desc = "青丘林石圈遗迹一到夜里就冒出墨气，花叶沾墨便枯，石圈里还有墨色箭影游荡。阿禾神色凝重——那是曾蚀去书页字迹的墨精。",
                objective = "与守林人岑伯交谈；采 薲草 ×1、瑶草 ×1 护心；在 青丘林 · 石圈遗迹 收服「墨精」；带回 墨精 ×1 交给阿禾。",
                guidePlace = "招摇村 · 田埂 / 村口老井旁",
                rewardCoins = 420, rewardAffinity = 16, rewardItems = "FRG_YAOCAO:1",
                introScript = "Story/Main/ch_08_a", outroScript = "Story/Main/ch_08_b",
                beastKey = "mojing", beastPlace = "青丘林 · 石圈遗迹",
                itemIds = new[] { "FRG_PINCAO", "FRG_YAOCAO", "MAT_INK_ESSENCE" }, itemCounts = new[] { 1, 1, 1 }, talkNpc = 1 },
            new VillageQuestInfo { stage = 9, title = "第九章 · 狐祠深处 · 九尾狐",
                desc = "狐祠供桌上的果子一夜成灰，墨气从祠门缝里往外翻涌。阿绯说祠里的“青丘之主”被墨色缠住，认不得人了；再这样下去，南山卷的名字都会被吞掉。",
                objective = "采 朱草 ×1、备 迷谷枝 ×1（拾穗杂货有售）；与狐祠外的阿绯交谈；在 青丘林 · 狐祠深处 击败并收服「九尾狐」；带回 九尾狐灵尾 ×1 交给阿禾。",
                guidePlace = "招摇村 · 田埂 / 村口老井旁",
                rewardCoins = 800, rewardAffinity = 25, rewardItems = "CONS_SPRING:2,CONS_BREAD:2",
                introScript = "Story/Main/ch_09_a", outroScript = "Story/Main/ch_09_b",
                beastKey = "jiuweihu", beastPlace = "青丘林 · 狐祠深处",
                itemIds = new[] { "FRG_ZHUCAO", "FRG_MIGU", "MAT_FOX_TAIL" }, itemCounts = new[] { 1, 1, 1 }, talkNpc = 4 },
        };

        static readonly Vector2 FieldPos = new Vector2(-14.5f, 6.8f);
        static readonly Vector2 WellPos = new Vector2(-10.0f, 2.0f);

        public static bool IsStageDone(int stage) => InventoryManager.HasFlag("vq_" + stage);

        /// <summary>本章开场剧情是否已经看过。</summary>
        public static bool IsIntroduced(int stage) => InventoryManager.HasFlag("ms_intro_" + stage);

        public static void MarkIntroSeen(int stage)
        {
            if (stage >= 1 && stage <= LastStage) InventoryManager.SetFlag("ms_intro_" + stage);
        }

        /// <summary>当前章节：1~9 进行中，10 = 南山卷完结。</summary>
        public static int Stage
        {
            get
            {
                int st = 1;
                while (st <= LastStage && IsStageDone(st)) st++;
                return Mathf.Clamp(st, 1, DoneStage);
            }
        }

        public static int DoneCount
        {
            get
            {
                int n = 0;
                for (int i = 1; i <= LastStage; i++) if (IsStageDone(i)) n++;
                return n;
            }
        }

        public static VillageQuestInfo Info(int stage)
        {
            if (stage < 1 || stage > LastStage) return null;
            return Stages[stage - 1];
        }

        public static VillageQuestInfo Current => Info(Stage);

        static bool Caught(string beastKey) => InventoryManager.HasFlag("beast_" + beastKey);

        static string Mark(bool ok) => ok ? "已收服" : "未收服";

        static string ItemName(string id) => ItemDatabase.DisplayName(id);

        static string MapName(string id)
        {
            switch (id)
            {
                case "village": return "招摇村";
                case "forest": return "青丘林";
                case "lili": return "丽麂水泽";
                case "tangting": return "堂庭山道";
                case "city": return "临川市";
                case "farm": return "青禾农场";
                default: return id;
            }
        }

        static string TalkFlag(int stage, int npc) => "ms_ch" + stage + "_talk_" + npc;

        static string VisitFlag(int stage, string mapId) => "ms_ch" + stage + "_visit_" + mapId;

        public static bool HasTalked(int stage, int npc)
        {
            var info = Info(stage);
            if (info == null || info.talkNpc != npc) return false;
            return InventoryManager.HasFlag(TalkFlag(stage, npc));
        }

        public static bool HasVisited(int stage, string mapId)
        {
            var info = Info(stage);
            if (info == null || info.visitMap != mapId) return false;
            return InventoryManager.HasFlag(VisitFlag(stage, mapId));
        }

        /// <summary>与任意村民打开聊天时调用：记录本章“找某人谈谈”的进度。</summary>
        public static bool NotifyChat(int npcIndex)
        {
            int st = Stage;
            var info = Info(st);
            if (info == null || !IsIntroduced(st) || info.talkNpc != npcIndex) return false;
            string key = TalkFlag(st, npcIndex);
            if (InventoryManager.HasFlag(key)) return false;
            InventoryManager.SetFlag(key);
            return true;
        }

        /// <summary>进入地图时调用：记录本章“到访某地”的进度。</summary>
        public static bool NotifyVisit(string mapId)
        {
            if (string.IsNullOrEmpty(mapId)) return false;
            int st = Stage;
            var info = Info(st);
            if (info == null || !IsIntroduced(st) || info.visitMap != mapId) return false;
            string key = VisitFlag(st, mapId);
            if (InventoryManager.HasFlag(key)) return false;
            InventoryManager.SetFlag(key);
            return true;
        }

        /// <summary>当前章节是否条件齐备，并给出进度文本。</summary>
        public static bool RequirementsMet(int stage, out string progress, out bool ready)
        {
            progress = "";
            ready = false;
            var info = Info(stage);
            if (info == null) return false;
            var parts = new List<string>();
            bool all = true;

            if (info.talkNpc >= 0 && info.talkNpc < VillagerService.Count)
            {
                bool ok = InventoryManager.HasFlag(TalkFlag(stage, info.talkNpc));
                parts.Add(VillagerService.Get(info.talkNpc).name + "：" + (ok ? "已谈" : "未谈"));
                if (!ok) all = false;
            }
            if (!string.IsNullOrEmpty(info.visitMap))
            {
                bool ok = InventoryManager.HasFlag(VisitFlag(stage, info.visitMap));
                parts.Add(MapName(info.visitMap) + "：" + (ok ? "已到" : "未到"));
                if (!ok) all = false;
            }
            for (int i = 0; i < info.itemIds.Length; i++)
            {
                int need = info.itemCounts[i];
                int have = InventoryManager.CountOf(info.itemIds[i]);
                parts.Add(ItemName(info.itemIds[i]) + " " + Mathf.Min(have, need) + " / " + need);
                if (have < need) all = false;
            }
            if (!string.IsNullOrEmpty(info.beastKey))
            {
                var b = BeastService.Get(info.beastKey);
                bool ok = Caught(info.beastKey);
                parts.Add((b != null ? b.name : info.beastKey) + "：" + Mark(ok));
                if (!ok) all = false;
            }
            ready = all;
            progress = string.Join("　·　", parts);
            return ready;
        }

        public static string ProgressText(int stage)
        {
            RequirementsMet(stage, out string p, out _);
            return p;
        }

        /// <summary>当前是否该播放主线剧情（开场 / 收尾）。</summary>
        public static bool TryGetStory(out MainStoryScene scene)
        {
            scene = null;
            int st = Stage;
            if (st > LastStage) return false;
            var info = Info(st);
            if (info == null) return false;
            if (!IsIntroduced(st))
            {
                scene = new MainStoryScene { chapter = st, outro = false, script = info.introScript };
                return true;
            }
            if (RequirementsMet(st, out _, out bool ready) && ready)
            {
                scene = new MainStoryScene { chapter = st, outro = true, script = info.outroScript };
                return true;
            }
            return false;
        }

        /// <summary>收尾剧情播完后结算：扣除交付物、发酬劳与额外物品、加阿禾好感、写 vq_ 旗标。返回阿禾实际增加的好感。</summary>
        public static int CompleteChapter(int stage, MapController map)
        {
            var info = Info(stage);
            if (info == null || IsStageDone(stage)) return 0;
            for (int i = 0; i < info.itemIds.Length; i++)
            {
                int need = info.itemCounts[i];
                if (InventoryManager.CountOf(info.itemIds[i]) >= need)
                    InventoryManager.Remove(info.itemIds[i], need);
            }
            PlayerStats.AddCoins(info.rewardCoins);
            int gained = VillagerService.AddAffinity(0, info.rewardAffinity);
            GrantRewardItems(info.rewardItems);
            InventoryManager.SetFlag("vq_" + stage);
            if (stage == 2) QuestBoardService.UnlockByStory();
            var s = GameStateManager.EnsureInstance();
            s.EnsureDefaults();
            s.Save();
            AudioService.PlaySfx("sfx_quest");
            if (map != null) ScheduleService.Apply(map);
            return gained;
        }

        static void GrantRewardItems(string spec)
        {
            if (string.IsNullOrEmpty(spec)) return;
            var parts = spec.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                var kv = parts[i].Trim().Split(':');
                if (kv.Length < 2) continue;
                if (!int.TryParse(kv[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) || n <= 0) continue;
                string id = kv[0].Trim();
                if (ItemDatabase.Find(id) == null) continue;
                InventoryManager.TryAdd(id, n);
            }
        }

        /// <summary>兜底：条件齐备却没能通过交谈看到收尾剧情时，直接结算。正常流程由 MapController 播完收尾剧情后调 CompleteChapter。</summary>
        public static List<string> OnTalkToAhe(MapController map, out bool changed)
        {
            changed = false;
            var msgs = new List<string>();
            int st = Stage;
            if (st > LastStage || !IsIntroduced(st)) return msgs;
            if (!RequirementsMet(st, out _, out bool ready) || !ready) return msgs;
            var info = Info(st);
            int gained = CompleteChapter(st, map);
            changed = true;
            msgs.Add("【" + info.title + "】完成！得酬 " + info.rewardCoins + " 文，阿禾好感 +" + gained + "。");
            return msgs;
        }

        /// <summary>阿禾聊天时的当前主线提示。</summary>
        public static string ChatHint(bool festivalOk)
        {
            int st = Stage;
            if (st > LastStage) return "南山卷的九只异兽已经录全了，书页上的墨色也稳住了。往后的日子，村里的灶台和田埂，随时给你留着。";
            var info = Info(st);
            if (!IsIntroduced(st))
                return "看你的神色，像是刚从哪处山野回来。眼下村里有桩怪事要同你商量——坐下来听我细说：「" + info.title + "」。";
            RequirementsMet(st, out string prog, out bool ready);
            string tail = ready ? "（事情已经办妥了，跟我说一声就行）" : (string.IsNullOrEmpty(prog) ? "" : "（进度：" + prog + "）");
            return "眼下主线是「" + info.title + "」：" + info.objective + tail
                + " 屏幕右边的小任务栏、或按 J 打开任务日志，都记着呢。";
        }

        /// <summary>阿禾聊异兽时的指引。</summary>
        public static string BeastHint()
        {
            int caught = 0;
            string next = null, nextLoc = null;
            for (int i = 0; i < BeastService.All.Length; i++)
            {
                var b = BeastService.All[i];
                if (b.Caught) { caught++; continue; }
                if (next == null) { next = b.name; nextLoc = b.locText; }
            }
            if (next == null) return "九只异兽都录全了——狌狌、灌灌、赤鱬、白猿、鹿蜀、旋龟、山精、墨精、九尾狐，一只不落。往后再遇九尾狐，是去切磋，不是去收服了。";
            return "《山海经》里的异兽，收服一只就会记入手札·异兽（现在已录 " + caught + "/9）。眼下最该去寻的是「" + next + "」，出没在：" + nextLoc
                + "。带上顺手的工具和护身的吃食，打不过就先回村歇一歇。";
        }

        /// <summary>按当前章节给出阿禾的主动指引站位；返回 false 则沿用默认行程。</summary>
        public static bool TryGuideSlot(int phase, out SchedSlot slot, out bool atNotice)
        {
            slot = null;
            atNotice = false;
            int st = Stage;
            bool day = phase == 0 || phase == 1;

            if (st >= 1 && st <= LastStage)
            {
                slot = day
                    ? new SchedSlot { map = "village", pos = FieldPos, place = "招摇村 · 田埂（村长在等你）" }
                    : new SchedSlot { map = "village", pos = WellPos, place = "招摇村 · 村口老井旁（村长提着灯）" };
                return true;
            }
            // 南山卷完结：清晨 / 白天田埂，黄昏 / 夜里老井旁
            if (phase <= 1)
                slot = new SchedSlot { map = "village", pos = FieldPos, place = "招摇村 · 田埂" };
            else
                slot = new SchedSlot { map = "village", pos = WellPos, place = "招摇村 · 村口老井旁（村长提着灯）" };
            return true;
        }
    }
}
