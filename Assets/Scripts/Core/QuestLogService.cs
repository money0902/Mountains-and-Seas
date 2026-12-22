using System.Collections.Generic;
using UnityEngine;

namespace Shanhai
{
    public class QuestEntry
    {
        public string id;
        public string category;       // main / board / beast / heart / recipe
        public string categoryName;
        public string title;
        public string desc;
        public string objective;
        public string hint;
        public int status;            // 0 未解锁 / 1 进行中 / 2 可完成（可交付·可触发·材料齐） / 3 已完成
        public string statusText;
    }

    public class TrackerData
    {
        public string mainTitle = "";
        public string mainObjective = "";
        public string mainProgress = "";
        public bool mainReady;
        public bool mainAllDone;
        public string line2 = "";
        public string line3 = "";
    }

    /// <summary>
    /// 任务日志汇总（星露谷式）：把序章、村长主线、公告栏每日委托、异兽收集、心事件、制作/烹饪配方
    /// 统一成 QuestEntry 列表，并给 HUD 右侧小任务追踪面板提供 TrackerData。
    /// </summary>
    public static class QuestLogService
    {
        public const string CatAll = "all";
        public const string CatMain = "main";
        public const string CatBoard = "board";
        public const string CatBeast = "beast";
        public const string CatHeart = "heart";
        public const string CatRecipe = "recipe";

        public static readonly string[] Categories = { CatAll, CatMain, CatBoard, CatBeast, CatHeart, CatRecipe };
        public static readonly string[] CategoryNames = { "全部", "主线", "委托", "异兽", "好感", "食谱" };

        public static string StatusTextOf(int status)
        {
            switch (status)
            {
                case 0: return "未解锁";
                case 2: return "可完成";
                case 3: return "已完成";
                default: return "进行中";
            }
        }

        static QuestEntry Make(string id, string cat, string catName, string title, string desc, string objective,
            string hint, int status, string statusText = null)
        {
            return new QuestEntry
            {
                id = id, category = cat, categoryName = catName, title = title, desc = desc ?? "",
                objective = objective ?? "", hint = hint ?? "", status = status,
                statusText = statusText ?? StatusTextOf(status),
            };
        }

        static string ItemName(string id)
        {
            var d = ItemDatabase.Find(id);
            return d != null ? ItemDatabase.DisplayName(d) : id;
        }

        static string IngredientLine(string[] ids, int[] counts)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < ids.Length; i++)
            {
                if (i > 0) sb.Append("　+　");
                int have = InventoryManager.CountOf(ids[i]);
                sb.Append(ItemName(ids[i])).Append(" ").Append(Mathf.Min(have, counts[i])).Append("/").Append(counts[i]);
            }
            return sb.ToString();
        }

        static bool IngredientsEnough(string[] ids, int[] counts)
        {
            for (int i = 0; i < ids.Length; i++)
                if (InventoryManager.CountOf(ids[i]) < counts[i]) return false;
            return true;
        }

        public static int TotalRecipeCount => CraftingService.Recipes.Length + KitchenService.Recipes.Length;

        public static int LearnedRecipeCount()
        {
            int n = 0;
            foreach (var r in CraftingService.Recipes) if (CraftingService.IsUnlocked(r)) n++;
            foreach (var r in KitchenService.Recipes) if (KitchenService.IsUnlocked(r)) n++;
            return n;
        }

        static void AddMain(List<QuestEntry> list)
        {
            var s = GameStateManager.EnsureInstance();
            bool prologueDone = s != null && s.hasCompletedPrologue;
            list.Add(Make("prologue", CatMain, "主线", "序章 · 山海初醒",
                "你继承了祖父留下的归庐，也接过了那本《山海经录》。书灵云笺说，书页里的异兽正等着被一一录回。",
                prologueDone ? "已完成序章，在招摇村落脚。" : "在归庐醒来，听书灵云笺讲完山海经录的来历。",
                prologueDone ? "" : "醒来后顺着剧情推进即可。",
                prologueDone ? 3 : 1));

            int stage = VillageQuestService.Stage;
            int lastShown = Mathf.Min(stage, VillageQuestService.LastStage);
            for (int i = 1; i <= lastShown; i++)
            {
                var info = VillageQuestService.Info(i);
                if (info == null) continue;
                bool done = VillageQuestService.IsStageDone(i);
                bool introSeen = VillageQuestService.IsIntroduced(i);
                VillageQuestService.RequirementsMet(i, out string prog, out bool ready);
                int status = done ? 3 : (ready ? 2 : 1);
                string stText = done ? "已完成" : (ready ? "可回报阿禾" : (introSeen ? "进行中" : "待开启"));
                string obj;
                if (!introSeen)
                {
                    obj = "去招摇村找村长阿禾，听她讲讲这一章的怪事。";
                }
                else if (!done && ready)
                {
                    obj = info.objective + "\n已办妥，回去找阿禾说一声，听她说完收尾就能结算。";
                }
                else
                {
                    obj = info.objective + (done || string.IsNullOrEmpty(prog) ? "" : "\n进度：" + prog);
                }
                list.Add(Make("vq_" + i, CatMain, "主线", info.title, info.desc, obj,
                    info.guidePlace + (done ? "" : "　·　酬劳 " + info.rewardCoins + " 文、阿禾好感 +" + info.rewardAffinity),
                    status, stText));
            }
            if (stage > VillageQuestService.LastStage)
            {
                list.Add(Make("vq_done", CatMain, "主线", "南山卷 · 九兽俱全",
                    "南山卷九章走完，九只异兽一一录回，狐祠深处的墨色终于散去。往后的日子，灶台与田埂都给你留着。",
                    "南山卷主线已全部完成。可以继续经营归庐、与村民相处，或再去找九尾狐切磋。",
                    "青丘林 · 狐祠深处（九尾狐可反复切磋）。", 3));
            }
        }

        static void AddBoard(List<QuestEntry> list)
        {
            if (!QuestBoardService.IsUnlocked)
            {
                list.Add(Make("board_locked", CatBoard, "委托", "公告栏 · 尚未开放",
                    "临川市街心小广场的公告栏每天都会贴出街坊的收购委托。等村长阿禾把规矩讲给你听之后就会开放。",
                    "先完成主线第二章「古树上的呵声」，阿禾会把公告栏的规矩讲给你听。",
                    "招摇村 · 找村长阿禾。", 0, "未解锁"));
                return;
            }
            int day = SeasonWeatherService.Day;
            var quests = QuestBoardService.QuestsForDay(day);
            int doneToday = 0;
            for (int i = 0; i < quests.Count; i++)
            {
                var q = quests[i];
                bool done = QuestBoardService.IsDone(q.id);
                if (done) doneToday++;
                int have = InventoryManager.CountOf(q.itemId);
                string nm = ItemName(q.itemId);
                int status = done ? 3 : (have >= q.count ? 2 : 1);
                string stText = done ? "已完成" : (status == 2 ? "可交付" : "进行中");
                var giver = VillagerService.Get(q.giver);
                string obj = done ? "已交付 " + nm + " ×" + q.count + "。" : "交付 " + nm + " ×" + q.count + "（已有 " + Mathf.Min(have, q.count) + "/" + q.count + "）";
                list.Add(Make(q.id, CatBoard, "委托", "公告栏 · 收购" + nm, q.flavor + "（委托人：" + giver.name + "）", obj,
                    "临川市 · 街心小广场公告栏　·　酬劳 " + q.rewardCoins + " 文、" + giver.name + "好感 +" + q.rewardAffinity,
                    status, stText));
            }
            if (doneToday >= quests.Count && quests.Count > 0)
            {
                list.Add(Make("board_tomorrow", CatBoard, "委托", "明日委托",
                    "今天的公告栏委托都交齐了，街坊们托你的事都办妥了。",
                    "今天没有待交的委托了，明日清晨会贴出新的委托。",
                    "临川市 · 街心小广场公告栏", 1, "等待刷新"));
            }
        }

        static void AddBeasts(List<QuestEntry> list)
        {
            var all = BeastService.All;
            for (int i = 0; i < all.Length; i++)
            {
                var b = all[i];
                bool caught = b.Caught;
                string desc = (string.IsNullOrEmpty(b.quote) ? "" : "「" + b.quote + "」\n") + (b.cardDesc ?? "");
                string obj = caught
                    ? "已收服并录入异兽手札。" + (string.IsNullOrEmpty(b.dropsText) ? "" : "\n掉落：" + b.dropsText)
                    : "找到并收服「" + b.name + "」" + (b.boss ? "（狐祠深处首领，可反复切磋）。" : "。");
                list.Add(Make("beast_" + b.key, CatBeast, "异兽", "异兽 · " + b.name,
                    string.IsNullOrEmpty(b.mountain) ? desc : "《" + b.mountain + "》　" + desc,
                    obj, caught ? b.locText : "出没在：" + b.locText + (string.IsNullOrEmpty(b.dropsText) ? "" : "　·　掉落：" + b.dropsText),
                    caught ? 3 : 1, caught ? "已收服" : "未收服"));
            }
        }

        static void AddHearts(List<QuestEntry> list)
        {
            for (int i = 0; i < VillagerService.Count; i++)
            {
                var prof = VillagerService.Get(i);
                int aff = VillagerService.Affinity(i);
                int hearts = Mathf.FloorToInt(aff / (float)VillagerService.PerHeart);
                for (int k = 0; k < HeartEventService.StageValues.Length; k++)
                {
                    int stage = HeartEventService.StageValues[k];
                    var def = HeartEventService.EventOf(i, stage);
                    if (def == null) continue;
                    bool seen = HeartEventService.IsSeen(i, stage);
                    if (!seen)
                    {
                        if (stage > 2 && !HeartEventService.IsSeen(i, stage - 2)) break;  // 只展示下一段
                        int need = stage * VillagerService.PerHeart;
                        bool affOk = aff >= need;
                        string obj = "与「" + prof.name + "」的好感达到 " + stage + " 心（当前 " + hearts + " / 10 心，好感 " + Mathf.Min(aff, need) + " / " + need + "）";
                        if (affOk) obj = "好感已足够（" + stage + " 心）。" + HeartEventService.DescribeTrigger(def);
                        list.Add(Make("he_" + i + "_" + stage, CatHeart, "好感", "心事件 · " + def.title,
                            "与「" + prof.name + "（" + prof.identity + "）」之间的小故事（" + stage + " 心事件）。",
                            obj,
                            HeartEventService.DescribeTrigger(def) + "　·　触发后与「" + prof.name + "」对话/走近即可。",
                            affOk ? 2 : 1, affOk ? "可触发" : "进行中"));
                        break;
                    }
                    string reward = string.IsNullOrEmpty(def.rewardRecipe)
                        ? ""
                        : "\n已学会配方：「" + HeartEventService.RecipeName(def.rewardRecipe) + "」";
                    list.Add(Make("he_" + i + "_" + stage, CatHeart, "好感", "心事件 · " + def.title,
                        "与「" + prof.name + "（" + prof.identity + "）」之间的小故事（" + stage + " 心事件）。",
                        "已看过这段故事" + reward,
                        HeartEventService.DescribeTrigger(def), 3, "已完成"));
                }
            }
        }

        static void AddRecipes(List<QuestEntry> list)
        {
            var unlockedEntries = new List<QuestEntry>();
            var lockedEntries = new List<QuestEntry>();
            foreach (var r in CraftingService.Recipes)
            {
                bool unlocked = CraftingService.IsUnlocked(r);
                string name = CraftingService.OutName(r);
                bool enough = unlocked && IngredientsEnough(r.inputIds, r.inputCounts);
                string obj = IngredientLine(r.inputIds, r.inputCounts);
                string hint;
                int status;
                string stText;
                if (unlocked)
                {
                    hint = "在 归庐 · 手札·制作 中制作。";
                    status = enough ? 2 : 1;
                    stText = enough ? "材料齐全" : "已学会";
                }
                else
                {
                    int owner = HeartEventService.RecipeOwner(r.id);
                    hint = owner >= 0 ? "在「" + VillagerService.Get(owner).name + "」的 8 心事件中学会。" : "通过村民的心事件学会。";
                    status = 0;
                    stText = "未学会";
                }
                var e = Make("recipe_" + r.id, CatRecipe, "食谱", "制作 · " + name,
                    string.IsNullOrEmpty(r.note) ? "在制作台做出的物件。" : r.note,
                    unlocked ? "所需材料：" + obj : "尚未学会这个配方。学会后可制作：" + obj, hint, status, stText);
                (unlocked ? unlockedEntries : lockedEntries).Add(e);
            }
            foreach (var r in KitchenService.Recipes)
            {
                bool unlocked = KitchenService.IsUnlocked(r);
                var def = ItemDatabase.Find(r.outId);
                string name = def != null ? ItemDatabase.DisplayName(def) : r.outId;
                bool enough = unlocked && IngredientsEnough(r.inputs, r.counts);
                string obj = IngredientLine(r.inputs, r.counts);
                string desc = (def != null ? def.desc : "") + (string.IsNullOrEmpty(r.buffDesc) ? "" : "\n食用增益：" + r.buffDesc);
                string hint;
                int status;
                string stText;
                if (unlocked)
                {
                    hint = "在 归庐 · 灶台 或 手札·制作 中烹饪。";
                    status = enough ? 2 : 1;
                    stText = enough ? "材料齐全" : "已学会";
                }
                else
                {
                    int owner = HeartEventService.RecipeOwner(r.id);
                    hint = owner >= 0 ? "在「" + VillagerService.Get(owner).name + "」的 8 心事件中学会。" : "通过村民的心事件学会。";
                    status = 0;
                    stText = "未学会";
                }
                var e = Make("recipe_" + r.id, CatRecipe, "食谱", "烹饪 · " + name, desc,
                    unlocked ? "所需食材：" + obj : "尚未学会这道菜。学会后可在灶台烹饪。", hint, status, stText);
                (unlocked ? unlockedEntries : lockedEntries).Add(e);
            }
            list.AddRange(unlockedEntries);
            list.AddRange(lockedEntries);
        }

        /// <summary>汇总全部任务条目（顺序：主线 → 公告栏委托 → 异兽 → 心事件 → 食谱）。</summary>
        public static List<QuestEntry> BuildAll()
        {
            var s = GameStateManager.EnsureInstance();
            if (s != null) s.EnsureDefaults();
            var list = new List<QuestEntry>();
            AddMain(list);
            AddBoard(list);
            AddBeasts(list);
            AddHearts(list);
            AddRecipes(list);
            return list;
        }

        public static List<QuestEntry> Filter(List<QuestEntry> all, string category)
        {
            if (string.IsNullOrEmpty(category) || category == CatAll) return all;
            var list = new List<QuestEntry>();
            for (int i = 0; i < all.Count; i++) if (all[i].category == category) list.Add(all[i]);
            return list;
        }

        /// <summary>HUD 右侧小任务面板的数据。</summary>
        public static TrackerData BuildTracker()
        {
            var s = GameStateManager.EnsureInstance();
            if (s != null) s.EnsureDefaults();
            var d = new TrackerData();
            int st = VillageQuestService.Stage;
            if (st <= VillageQuestService.LastStage)
            {
                var info = VillageQuestService.Info(st);
                bool introSeen = VillageQuestService.IsIntroduced(st);
                VillageQuestService.RequirementsMet(st, out string prog, out bool ready);
                d.mainTitle = "主线 · " + info.title;
                if (!introSeen)
                {
                    d.mainObjective = "去招摇村找村长阿禾，听她讲讲这一章的怪事。";
                    d.mainProgress = "";
                    d.mainReady = false;
                }
                else
                {
                    d.mainObjective = ready ? "已办妥，回招摇村找阿禾说一声。" : info.objective;
                    d.mainProgress = ready ? "" : prog;
                    d.mainReady = ready;
                }
            }
            else
            {
                d.mainAllDone = true;
                d.mainTitle = "南山卷 · 九兽俱全";
                d.mainObjective = "南山卷主线已全部完成，往后的日子自由安排。";
                d.mainProgress = "";
            }

            int caught = 0;
            foreach (var b in BeastService.All) if (b.Caught) caught++;
            string board = "公告栏未开放";
            if (QuestBoardService.IsUnlocked)
            {
                var qs = QuestBoardService.QuestsForDay(SeasonWeatherService.Day);
                int done = 0, ready = 0;
                for (int i = 0; i < qs.Count; i++)
                {
                    if (QuestBoardService.IsDone(qs[i].id)) done++;
                    else if (InventoryManager.CountOf(qs[i].itemId) >= qs[i].count) ready++;
                }
                board = ready > 0 ? "公告栏委托：可交付 " + ready + " 张" : "公告栏委托：今日已交 " + done + "/" + qs.Count;
            }
            d.line2 = "异兽手札 " + caught + "/" + BeastService.All.Length + "　·　" + board;

            int pending = HeartEventService.AvailableCount();
            if (pending > 0) d.line3 = "有 " + pending + " 段村民故事可触发（回村看看）";
            else d.line3 = "已掌握食谱 " + LearnedRecipeCount() + "/" + TotalRecipeCount;
            return d;
        }
    }
}
