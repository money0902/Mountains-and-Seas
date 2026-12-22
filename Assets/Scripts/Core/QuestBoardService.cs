using System.Collections.Generic;
using UnityEngine;

namespace Shanhai
{
    public class QuestDef
    {
        public string id;
        public string itemId;
        public int count;
        public int rewardCoins;
        public int rewardAffinity;
        public int giver;
        public string flavor;
    }

    /// <summary>
    /// A4 公告栏每日委托：每天 2–3 张收购委托，交齐物品换铜钱与村民好感，次日刷新。
    /// 默认锁定，需剧情标记 story_questboard（或存档调试面板里的临时开关 devQuestBoardUnlock）。
    /// </summary>
    public static class QuestBoardService
    {
        public const string UnlockFlag = "story_questboard";

        static GameStateManager St => GameStateManager.EnsureInstance();

        public static bool IsUnlocked
        {
            get
            {
                var s = St;
                if (s == null) return false;
                return s.devQuestBoardUnlock || InventoryManager.HasFlag(UnlockFlag);
            }
        }

        /// <summary>剧情解锁入口（后续剧情脚本过完对应章节时调用）。</summary>
        public static void UnlockByStory()
        {
            if (!InventoryManager.HasFlag(UnlockFlag)) InventoryManager.SetFlag(UnlockFlag);
        }

        static readonly string[] Pool =
        {
            "CRP_RADISH", "CRP_POTATO", "CRP_GREENS", "CRP_CORN", "CRP_TOMATO", "CRP_PUMPKIN",
            "CRP_STRAWBERRY", "CRP_WHEAT", "CRP_SUNFLOWER", "CRP_BLUEBERRY",
            "FRG_BERRY", "FRG_MUSHROOM_B", "FRG_SHOOT", "FRG_FERN", "FRG_LEEK", "FRG_SHATANG", "FRG_PINCAO", "FRG_XUNCAO",
            "FRG_DANDELION", "FRG_PLANTIAN",
            "FSH_CRUCIAN", "FSH_CARP", "FSH_GRASS", "FSH_SHRIMP", "FSH_CRAB", "FSH_HUA",
            "MAT_WOOD", "MAT_STONE", "MAT_FIBER", "MAT_BAMBOO", "MAT_QINGTAN",
            "MIN_COPPER", "MIN_COAL", "MIN_IRON", "MIN_QUARTZ",
        };

        static readonly string[] Flavors =
        {
            "灶上缺些食材，劳烦录师搭把手。",
            "临川的客人多，货架眼看要空了。",
            "药铺要备一批山货，收多少算多少。",
            "家里孩子嘴馋，想尝个新鲜。",
            "食肆明日开席，正愁缺料呢。",
            "工坊赶工，急等用料。",
            "老主顾订了货，拜托了。",
        };

        static int genDay = -1;
        static List<QuestDef> genList;

        public static List<QuestDef> QuestsForDay(int day)
        {
            day = Mathf.Max(1, day);
            if (genDay == day && genList != null) return genList;
            genDay = day;
            genList = new List<QuestDef>();
            var rng = new System.Random(20261222 + day * 7919 + 17);
            int n = 2 + rng.Next(2);
            var used = new List<string>();
            var usedGiver = new List<int>();
            for (int k = 0; k < n; k++)
            {
                string id = null;
                for (int tries = 0; tries < 20; tries++)
                {
                    string cand = Pool[rng.Next(Pool.Length)];
                    if (!used.Contains(cand)) { id = cand; break; }
                }
                if (id == null) continue;
                used.Add(id);
                var def = ItemDatabase.Find(id);
                int price = def != null ? Mathf.Max(1, def.price) : 10;
                int count;
                if (price <= 10) count = 2 + rng.Next(2);
                else if (price <= 30) count = 1 + rng.Next(2);
                else count = 1;
                int coins = Mathf.Max(40, Mathf.RoundToInt((price * count * 1.6f + 36f) / 10f) * 10);
                int giver = rng.Next(0, 12);
                for (int tries = 0; tries < 12; tries++)
                {
                    int cand = rng.Next(0, 12);
                    if (!usedGiver.Contains(cand)) { giver = cand; break; }
                }
                usedGiver.Add(giver);
                genList.Add(new QuestDef
                {
                    id = "d" + day + "_" + k,
                    itemId = id,
                    count = count,
                    rewardCoins = coins,
                    rewardAffinity = 6 + rng.Next(5),
                    giver = giver,
                    flavor = Flavors[rng.Next(Flavors.Length)],
                });
            }
            return genList;
        }

        public static bool IsDone(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            var s = St; s.EnsureDefaults();
            if (s.questDone == null) return false;
            for (int i = 0; i < s.questDone.Length; i++)
                if (s.questDone[i] == id) return true;
            return false;
        }

        /// <summary>历史上完成过的公告栏委托总数（id 形如 d<天>_<序号>）。</summary>
        public static int DoneCount()
        {
            var s = St; s.EnsureDefaults();
            if (s.questDone == null) return 0;
            int n = 0;
            for (int i = 0; i < s.questDone.Length; i++)
                if (!string.IsNullOrEmpty(s.questDone[i]) && s.questDone[i][0] == 'd' && s.questDone[i].IndexOf('_') > 1) n++;
            return n;
        }

        /// <summary>今天已交付的委托数。</summary>
        public static int DoneTodayCount()
        {
            int n = 0;
            foreach (var q in QuestsForDay(SeasonWeatherService.Day)) if (IsDone(q.id)) n++;
            return n;
        }

        public static bool CanSubmit(QuestDef q, out string reason)
        {
            reason = "";
            if (q == null) { reason = "没有委托。"; return false; }
            if (!IsUnlocked) { reason = "公告栏还没开放。"; return false; }
            if (IsDone(q.id)) { reason = "这张委托已经交过了。"; return false; }
            int have = InventoryManager.CountOf(q.itemId);
            if (have < q.count)
            {
                var def = ItemDatabase.Find(q.itemId);
                string nm = def != null ? ItemDatabase.DisplayName(def) : q.itemId;
                reason = "还缺 " + nm + " ×" + (q.count - have);
                return false;
            }
            return true;
        }

        /// <summary>交付委托：扣除物品，发放铜钱与好感，并保存。</summary>
        public static bool TrySubmit(QuestDef q, out string msg)
        {
            if (!CanSubmit(q, out msg)) return false;
            var s = St; s.EnsureDefaults();
            if (!InventoryManager.Remove(q.itemId, q.count))
            {
                msg = "物品不足，交付失败。";
                return false;
            }
            PlayerStats.AddCoins(q.rewardCoins);
            int gi = Mathf.Clamp(q.giver, 0, VillagerService.Count - 1);
            if (s.affinity == null || s.affinity.Length <= gi) s.EnsureDefaults();
            int before = s.affinity[gi];
            s.affinity[gi] = Mathf.Clamp(before + q.rewardAffinity, 0, VillagerService.MaxAffinity);
            int gained = s.affinity[gi] - before;

            var list = new List<string>(s.questDone ?? new string[0]) { q.id };
            s.questDone = list.ToArray();
            s.Save();
            AudioService.PlaySfx("sfx_quest");
            var idef = ItemDatabase.Find(q.itemId);
            string itemName = idef != null ? ItemDatabase.DisplayName(idef) : q.itemId;
            var prof = VillagerService.Get(gi);
            msg = "委托完成！交付 " + itemName + " ×" + q.count + "，得酬 " + q.rewardCoins + " 文"
                + (gained > 0 ? "，" + prof.name + "好感 +" + gained : "") + "。";
            return true;
        }
    }
}
