using System.Collections.Generic;
using UnityEngine;

namespace Shanhai
{
    public class HeartEventDef
    {
        public int npcIndex;
        public int stage;            // 2 / 4 / 6 / 8
        public string title;
        public string mapId;
        public string roomId = "";   // 非空 = 需进入对应房间（如 grocery / smith ...）
        public Vector2 pos;
        public float radius = 2.2f;
        public int[] phases;         // null / 空 = 任意时段；0 清晨 / 1 白天 / 2 黄昏 / 3 夜晚
        public string script;
        public string rewardRecipe = "";
    }

    /// <summary>
    /// 15 位村民 × 4 场心事件（2 / 4 / 6 / 8 心，共 60 场）。
    /// 触发条件：未看过；好感 ≥ 阶段×25；stage>2 需已看 stage-2；地图/房间与时段匹配；走到地点附近；非祭典日。
    /// 优先级：stage 升序 → npcIndex 升序，一次只播一场。旗标 he_&lt;npc&gt;_&lt;stage&gt;。
    /// </summary>
    public static class HeartEventService
    {
        public const int StagesPerNpc = 4;
        public static readonly int[] StageValues = { 2, 4, 6, 8 };

        static readonly int[] P_ANYD = { 0, 1, 2, 3 };
        static readonly int[] P_MORN_DAY = { 0, 1 };
        static readonly int[] P_DAY = { 1 };
        static readonly int[] P_DUSK = { 2 };
        static readonly int[] P_NIGHT = { 3 };
        static readonly int[] P_DAY_DUSK = { 1, 2 };
        static readonly int[] P_DAY_DUSK_NIGHT = { 1, 2, 3 };
        static readonly int[] P_MORN_DUSK = { 0, 2 };

        static HeartEventDef E(int npc, int stage, string title, string map, float x, float y, int[] phases,
            string reward = "", string room = "", float radius = 2.2f)
        {
            return new HeartEventDef
            {
                npcIndex = npc, stage = stage, title = title, mapId = map, roomId = room ?? "",
                pos = new Vector2(x, y), phases = phases, radius = radius, rewardRecipe = reward ?? "",
                script = "Story/HeartEvents/he_" + npc + "_" + stage,
            };
        }

        static readonly HeartEventDef[] table =
        {
            // ---------------- 0 阿禾（招摇村 · 村长）
            E(0, 2, "田埂上的第一课", "village", -14.5f, 6.8f, P_MORN_DAY),
            E(0, 4, "老井旁的话", "village", -10.0f, 2.0f, P_DUSK),
            E(0, 6, "雨前的麦田", "farm", 16.0f, 12.2f, P_DAY, radius: 2.6f),
            E(0, 8, "田埂麦饭", "village", -14.5f, 6.8f, P_DAY, "maifan"),

            // ---------------- 1 岑伯（青丘林 · 守林人）
            E(1, 2, "不许砍古树", "forest", 22.6f, 15.8f, P_MORN_DAY),
            E(1, 4, "石圈遗迹", "forest", 6.0f, -2.0f, P_DUSK),
            E(1, 6, "夜里的迷谷林", "forest", 22.0f, -8.0f, P_DAY),
            E(1, 8, "迷谷引路茶", "forest", 22.6f, 15.8f, P_DAY, "migutea"),

            // ---------------- 2 阿桑（招摇村 · 采药姑娘）
            E(2, 2, "让一让，药草不能挤", "forest", 18.4f, -10.0f, P_DAY),
            E(2, 4, "院前晒药", "village", -14.2f, -5.0f, P_MORN_DUSK),
            E(2, 6, "回春堂的缺页", "city", 460f, 0f, P_DAY, room: "herb"),
            E(2, 8, "山野竹筒饭", "forest", 18.4f, -10.0f, P_DAY, "bamboo"),

            // ---------------- 3 柳先生（招摇村 · 教书先生）
            E(3, 2, "字要一笔一画写", "village", 13.8f, 6.5f, P_MORN_DAY),
            E(3, 4, "村塾外散步", "village", 9.0f, 0.4f, P_DUSK),
            E(3, 6, "夜读与残页", "village", 13.8f, 6.5f, P_NIGHT),
            E(3, 8, "白玉桃酥", "village", 13.8f, 6.5f, P_DAY, "taosu"),

            // ---------------- 4 阿绯（青丘林 · 狐祠的青丘狐）
            E(4, 2, "狐祠供果", "forest", -24.2f, -15.2f, P_DAY_DUSK),
            E(4, 4, "青丘的月色", "forest", -24.2f, -15.2f, P_DUSK),
            E(4, 6, "狐祠的旧香客", "forest", -24.2f, -15.2f, P_NIGHT),
            E(4, 8, "青丘月露", "forest", -24.2f, -15.2f, P_NIGHT, "moondew"),

            // ---------------- 5 阿满（招摇村 · 卖花姑娘）
            E(5, 2, "买一枝花吗", "village", 21.2f, 13.4f, P_MORN_DUSK),
            E(5, 4, "广场上的花摊", "city", 20.0f, 3.6f, P_DAY),
            E(5, 6, "花香与药草", "village", 21.2f, 13.4f, P_DUSK),
            E(5, 8, "花圃野莓冻", "village", 21.2f, 13.4f, new[] { 0 }, "berryjelly"),

            // ---------------- 6 柳婶（临川市 · 拾穗杂货店主）
            E(6, 2, "概不赊账", "city", 300f, 0f, new[] { 0, 1, 2 }, room: "grocery"),
            E(6, 4, "留了一点山泉", "city", 300f, 0f, P_DAY, room: "grocery"),
            E(6, 6, "旧账本", "city", 300f, 0f, P_DUSK, room: "grocery"),
            E(6, 8, "拾穗果干包", "city", 300f, 0f, P_DAY, "fruitdry", "grocery"),

            // ---------------- 7 铁叔（临川市 · 临川铁匠铺店主）
            E(7, 2, "别挡光", "city", 340f, 0f, new[] { 0, 1, 2 }, room: "smith"),
            E(7, 4, "炉火够旺", "city", 340f, 0f, P_DAY, room: "smith"),
            E(7, 6, "留下的一块铜", "city", 340f, 0f, P_DUSK, room: "smith"),
            E(7, 8, "赤铜护心镜", "city", 340f, 0f, P_DAY, "guard", "smith"),

            // ---------------- 8 鲁师傅（临川市 · 临川木工坊店主）
            E(8, 2, "木头的脾气", "city", 380f, 0f, new[] { 0, 1, 2 }, room: "carpenter"),
            E(8, 4, "好木要慢慢干", "city", 380f, 0f, P_DAY, room: "carpenter"),
            E(8, 6, "归庐的旧梁", "city", 380f, 0f, P_DUSK, room: "carpenter"),
            E(8, 8, "雕花木箱", "city", 380f, 0f, P_DAY, "chest2", "carpenter"),

            // ---------------- 9 沈先生（临川市 · 博古斋店主）
            E(9, 2, "随便看看", "city", 420f, 0f, new[] { 0, 1, 2 }, room: "curio"),
            E(9, 4, "回流柜的旧物", "city", 420f, 0f, P_DAY, room: "curio"),
            E(9, 6, "书页间漏出来的", "city", 420f, 0f, P_DUSK, room: "curio"),
            E(9, 8, "博古双芝茶", "city", 420f, 0f, P_DAY, "bogutea", "curio"),

            // ---------------- 10 苏先生（临川市 · 回春堂店主）
            E(10, 2, "身子要紧", "city", 460f, 0f, new[] { 0, 1, 2 }, room: "herb"),
            E(10, 4, "药柜与病患", "city", 460f, 0f, P_DAY, room: "herb"),
            E(10, 6, "上代录师的旧方", "city", 460f, 0f, P_DUSK, room: "herb"),
            E(10, 8, "回春赤芝汤", "city", 460f, 0f, P_DAY, "chizhitang", "herb"),

            // ---------------- 11 阿蘅（临川市 · 山海食肆店主）
            E(11, 2, "吃饭就坐下", "city", 500f, 0f, P_ANYD, room: "tavern"),
            E(11, 4, "用菜说人", "city", 500f, 0f, P_DUSK, room: "tavern"),
            E(11, 6, "打烊前的灶火", "city", 500f, 0f, P_NIGHT, room: "tavern"),
            E(11, 8, "山海全鲜锅", "city", 500f, 0f, P_DUSK, "quanxian", "tavern"),

            // ---------------- 12 街坊·阿伯（临川市 · 东门老街）
            E(12, 2, "走路看着点", "city", 19.2f, 1.4f, P_MORN_DAY, radius: 1.7f),
            E(12, 4, "街心小广场的热闹", "city", 20.0f, 4.8f, P_DUSK, radius: 1.7f),
            E(12, 6, "几十年前的老街", "city", 19.2f, 1.4f, P_DAY, radius: 1.7f),
            E(12, 8, "老街果片茶", "city", 19.2f, 1.4f, P_DUSK, "fruittea", radius: 1.7f),

            // ---------------- 13 街坊·小满（临川市 · 食肆帮忙的姑娘）
            E(13, 2, "你是归庐的新主人吧", "city", 21.2f, 1.4f, P_MORN_DAY, radius: 1.7f),
            E(13, 4, "乡下的样子", "city", 22.6f, 0.6f, P_DUSK, radius: 1.7f),
            E(13, 6, "阿蘅姐的糖罐", "city", 500f, 0f, P_DAY_DUSK, room: "tavern"),
            E(13, 8, "星果特饮", "city", 22.6f, 0.6f, P_DUSK, "stardrink", radius: 1.7f),

            // ---------------- 14 街坊·茶客（临川市 · 街心广场茶客）
            E(14, 2, "茶要趁热", "city", 20.4f, 5.0f, P_MORN_DAY, radius: 1.7f),
            E(14, 4, "各家店的规矩", "city", 21.0f, 2.2f, P_DUSK, radius: 1.7f),
            E(14, 6, "老茶客的旧茶友", "city", 20.4f, 5.0f, P_DAY, radius: 1.7f),
            E(14, 8, "百果盖碗茶", "city", 20.4f, 5.0f, P_DAY, "gaiwan", radius: 1.7f),
        };

        public static HeartEventDef[] Events => table;

        public static string FlagKey(int npc, int stage) => "he_" + npc + "_" + stage;

        public static bool IsSeen(int npc, int stage) => InventoryManager.HasFlag(FlagKey(npc, stage));

        public static void MarkSeen(int npc, int stage) => InventoryManager.SetFlag(FlagKey(npc, stage));

        public static int SeenCount(int npc)
        {
            int n = 0;
            for (int i = 0; i < StageValues.Length; i++) if (IsSeen(npc, StageValues[i])) n++;
            return n;
        }

        public static HeartEventDef EventOf(int npc, int stage)
        {
            for (int i = 0; i < table.Length; i++)
                if (table[i].npcIndex == npc && table[i].stage == stage) return table[i];
            return null;
        }

        /// <summary>该村民解锁。recipeId=配方 id，name=配方名。</summary>
        public static List<HeartEventDef> EventsOf(int npc)
        {
            var list = new List<HeartEventDef>();
            for (int i = 0; i < table.Length; i++) if (table[i].npcIndex == npc) list.Add(table[i]);
            return list;
        }

        /// <summary>某位村民 8 心事件赠送的配方 id（制作台或灶台）。</summary>
        public static string RewardRecipeOf(int npc)
        {
            var e = EventOf(npc, 8);
            return e != null ? e.rewardRecipe : "";
        }

        /// <summary>配方由哪位村民赠送（找不到返回 -1）。</summary>
        public static int RecipeOwner(string recipeKey)
        {
            if (string.IsNullOrEmpty(recipeKey)) return -1;
            for (int i = 0; i < table.Length; i++)
                if (table[i].rewardRecipe == recipeKey) return table[i].npcIndex;
            return -1;
        }

        public static string RecipeName(string recipeKey)
        {
            foreach (var r in CraftingService.Recipes)
                if (r.id == recipeKey) return CraftingService.OutName(r);
            foreach (var r in KitchenService.Recipes)
                if (r.id == recipeKey)
                {
                    var def = ItemDatabase.Find(r.outId);
                    return def != null ? ItemDatabase.DisplayName(def) : r.outId;
                }
            return recipeKey;
        }

        public static bool IsRecipeLearned(string recipeKey)
        {
            return InventoryManager.HasFlag("recipe_" + recipeKey);
        }

        /// <summary>写入配方解锁旗标并返回配方名。</summary>
        public static string LearnRecipe(string recipeKey)
        {
            if (string.IsNullOrEmpty(recipeKey)) return "";
            CraftingService.Learn(recipeKey);
            KitchenService.Learn(recipeKey);
            if (!InventoryManager.HasFlag("recipe_" + recipeKey)) InventoryManager.SetFlag("recipe_" + recipeKey);
            return RecipeName(recipeKey);
        }

        /// <summary>旧档防呆：已看 8 心事件却没拿到配方旗标时补发。</summary>
        public static void SyncRewardFlags()
        {
            for (int i = 0; i < table.Length; i++)
            {
                var e = table[i];
                if (string.IsNullOrEmpty(e.rewardRecipe)) continue;
                if (IsSeen(e.npcIndex, e.stage) && !IsRecipeLearned(e.rewardRecipe)) LearnRecipe(e.rewardRecipe);
            }
        }

        public static string PhaseName(int phase)
        {
            switch (phase)
            {
                case 0: return "清晨";
                case 1: return "白天";
                case 2: return "黄昏";
                default: return "夜晚";
            }
        }

        public static string PlaceName(HeartEventDef def)
        {
            if (def == null) return "";
            if (!string.IsNullOrEmpty(def.roomId))
            {
                switch (def.roomId)
                {
                    case "grocery": return "临川市 · 拾穗杂货店内";
                    case "smith": return "临川市 · 临川铁匠铺店内";
                    case "carpenter": return "临川市 · 临川木工坊店内";
                    case "curio": return "临川市 · 博古斋店内";
                    case "herb": return "临川市 · 回春堂店内";
                    case "tavern": return "临川市 · 山海食肆店内";
                    case "home": return "归庐 · 室内";
                }
                return "店内";
            }
            switch (def.mapId)
            {
                case "village":
                    if (def.npcIndex == 0) return def.pos.x < -12f ? "招摇村 · 田埂" : "招摇村 · 村口老井旁";
                    if (def.npcIndex == 2) return "招摇村 · 阿桑家院前";
                    if (def.npcIndex == 3) return def.pos.x < 11f ? "招摇村 · 村塾外" : "招摇村 · 村塾";
                    if (def.npcIndex == 5) return "招摇村 · 花圃";
                    return "招摇村";
                case "forest":
                    if (def.pos.x > 20f && def.pos.y > 10f) return "青丘林 · 古树空地";
                    if (def.pos.x > 15f) return "青丘林 · 迷谷林";
                    if (def.pos.x < -20f) return "青丘林 · 狐祠";
                    return "青丘林 · 石圈遗迹边";
                case "farm": return "青禾农场 · 待垦农田北侧";
                case "city": return "临川市 · 街心小广场";
                case "lili": return "丽麂水泽";
                case "tangting": return "堂庭山道";
            }
            return def.mapId;
        }

        public static string WhenText(HeartEventDef def)
        {
            if (def == null || def.phases == null || def.phases.Length == 0 || def.phases.Length >= 4) return "全天";
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < def.phases.Length; i++)
            {
                if (i > 0) sb.Append(" / ");
                sb.Append(PhaseName(def.phases[i]));
            }
            return sb.ToString();
        }

        /// <summary>给任务日志的触发提示。</summary>
        public static string DescribeTrigger(HeartEventDef def)
        {
            if (def == null) return "";
            return "前往「" + PlaceName(def) + "」 · " + WhenText(def);
        }

        static bool PhaseAllowed(HeartEventDef def)
        {
            if (def.phases == null || def.phases.Length == 0) return true;
            int p = TimeService.Phase;
            for (int i = 0; i < def.phases.Length; i++) if (def.phases[i] == p) return true;
            return false;
        }

        /// <summary>该事件的静态条件（好感 / 前场 / 时段 / 地图房间 / 距离）是否都满足（不含祭典与已看判断）。</summary>
        public static bool ConditionsMet(HeartEventDef def, MapController map, Vector2 playerPos, bool checkSeen = true)
        {
            if (def == null || map == null) return false;
            if (checkSeen && IsSeen(def.npcIndex, def.stage)) return false;
            if (VillagerService.Affinity(def.npcIndex) < def.stage * VillagerService.PerHeart) return false;
            if (def.stage > 2 && !IsSeen(def.npcIndex, def.stage - 2)) return false;
            if (map.mapId != def.mapId) return false;
            if (!string.IsNullOrEmpty(def.roomId))
            {
                if (map.CurrentRoom == null || map.CurrentRoom.id != def.roomId) return false;
            }
            else
            {
                if (map.CurrentRoom != null) return false;
            }
            if (!PhaseAllowed(def)) return false;
            if (string.IsNullOrEmpty(def.roomId) && Vector2.Distance(playerPos, def.pos) > def.radius) return false;
            return true;
        }

        /// <summary>是否存在“条件全满足但还没看”的事件（不含距离），给追踪面板用。</summary>
        public static int AvailableCount()
        {
            if (FestivalService.Today != null) return 0;
            int n = 0;
            for (int i = 0; i < table.Length; i++)
            {
                var d = table[i];
                if (IsSeen(d.npcIndex, d.stage)) continue;
                if (VillagerService.Affinity(d.npcIndex) < d.stage * VillagerService.PerHeart) continue;
                if (d.stage > 2 && !IsSeen(d.npcIndex, d.stage - 2)) continue;
                if (!PhaseAllowed(d)) continue;
                n++;
            }
            return n;
        }

        /// <summary>该村民是否存在“好感 / 前置已满足、尚未看过”的心事件（休市日店主因此留铺等候，保证不卡关）。</summary>
        public static bool HasPendingUnseen(int npc)
        {
            for (int i = 0; i < table.Length; i++)
            {
                var d = table[i];
                if (d.npcIndex != npc) continue;
                if (IsSeen(d.npcIndex, d.stage)) continue;
                if (VillagerService.Affinity(d.npcIndex) < d.stage * VillagerService.PerHeart) continue;
                if (d.stage > 2 && !IsSeen(d.npcIndex, d.stage - 2)) continue;
                return true;
            }
            return false;
        }

        /// <summary>找出一条待触发的事件（优先级：stage 升序 → npcIndex 升序）。祭典日不触发。</summary>
        public static bool TryGetPending(MapController map, Vector2 playerPos, out HeartEventDef def)
        {
            def = null;
            if (map == null) return false;
            if (FestivalService.Today != null) return false;
            if (!InventoryManager.HasFlag("visited_" + map.mapId)) return false;
            HeartEventDef best = null;
            for (int i = 0; i < table.Length; i++)
            {
                var d = table[i];
                if (!ConditionsMet(d, map, playerPos, true)) continue;
                if (best == null || d.stage < best.stage || (d.stage == best.stage && d.npcIndex < best.npcIndex)) best = d;
            }
            def = best;
            return def != null;
        }
    }
}
