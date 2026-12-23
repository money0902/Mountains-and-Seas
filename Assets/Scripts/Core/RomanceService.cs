using UnityEngine;

namespace Shanhai
{
    /// <summary>
    /// 恋爱结婚（星露谷式：表白 → 求婚 → 成亲）。
    /// 目前只开放招摇村卖花姑娘阿满（VillagerService index 5）；以后其他村庄居民只须在 IsRomanceable 里加编号。
    /// 进度写在存档 flags 里：romance_aman_lover / _engaged / _married。
    /// </summary>
    public static class RomanceService
    {
        public const int AmanIndex = 5;
        public const int ConfessAffinity = 150;   // ≥6 心可表白
        public const int ProposeAffinity = 200;   // ≥8 心可求婚
        public const string ProposeItem = "FRG_YAOCAO";
        public const int ProposeItemCount = 1;
        public const int LoverBonus = 10;         // 表白成功额外好感
        public const int EngagedBonus = 15;       // 求婚成功额外好感
        public const int MarriedDailyBonus = 2;   // 婚后每日首次聊天额外好感

        public static bool IsRomanceable(int npc) => npc == AmanIndex;

        static string Key(int npc) => npc == AmanIndex ? "aman" : ("npc" + npc);
        static bool Flag(int npc, string stage) => InventoryManager.HasFlag("romance_" + Key(npc) + "_" + stage);
        static void SetFlag(int npc, string stage) => InventoryManager.SetFlag("romance_" + Key(npc) + "_" + stage);

        /// <summary>0 普通 / 1 恋人 / 2 已订婚 / 3 已成亲。</summary>
        public static int Stage(int npc)
        {
            if (Flag(npc, "married")) return 3;
            if (Flag(npc, "engaged")) return 2;
            if (Flag(npc, "lover")) return 1;
            return 0;
        }

        public static bool IsLover(int npc) => Stage(npc) >= 1;
        public static bool IsEngaged(int npc) => Stage(npc) >= 2;
        public static bool IsMarried(int npc) => Stage(npc) >= 3;

        public static string StageName(int npc)
        {
            if (!IsRomanceable(npc)) return "";
            switch (Stage(npc))
            {
                case 3: return "已成亲";
                case 2: return "已订婚";
                case 1: return "恋人";
                default: return "";
            }
        }

        public static string ActionLabel(int npc)
        {
            if (!IsRomanceable(npc)) return "";
            switch (Stage(npc))
            {
                case 3: return "已 成 亲";
                case 2: return "成 亲";
                case 1: return "求 婚";
                default: return "表 白";
            }
        }

        public static bool CanConfess(int npc, out string reason)
        {
            reason = "";
            var p = VillagerService.Get(npc);
            if (!IsRomanceable(npc)) { reason = "对方暂时还没有恋爱线。"; return false; }
            if (Stage(npc) >= 1) { reason = "你们已经在一起了。"; return false; }
            int a = VillagerService.Affinity(npc);
            if (a < ConfessAffinity)
            {
                reason = p.name + "目前只把你当朋友（好感 " + a + " / " + ConfessAffinity + "，约 " + Mathf.CeilToInt(ConfessAffinity / (float)VillagerService.PerHeart) + " 心）。";
                return false;
            }
            return true;
        }

        public static bool CanPropose(int npc, out string reason)
        {
            reason = "";
            var p = VillagerService.Get(npc);
            if (!IsRomanceable(npc)) { reason = "对方暂时还没有恋爱线。"; return false; }
            if (IsEngaged(npc)) { reason = "你们已经订婚了，择日成亲吧。"; return false; }
            if (!IsLover(npc)) { reason = "得先向" + p.name + "表白才行。"; return false; }
            int a = VillagerService.Affinity(npc);
            if (a < ProposeAffinity)
            {
                reason = p.name + "还需要更多相处（好感 " + a + " / " + ProposeAffinity + "）。";
                return false;
            }
            int have = InventoryManager.CountOf(ProposeItem);
            if (have < ProposeItemCount)
            {
                reason = "定亲需要「" + ItemDatabase.FullName(ProposeItem) + "」×" + ProposeItemCount + "（现有 " + have + "）。";
                return false;
            }
            return true;
        }

        public static bool CanMarry(int npc, out string reason)
        {
            reason = "";
            if (!IsRomanceable(npc)) { reason = "对方暂时还没有恋爱线。"; return false; }
            if (IsMarried(npc)) { reason = "你们已经成亲了。"; return false; }
            if (!IsEngaged(npc)) { reason = "还没订婚呢——先求婚吧。"; return false; }
            return true;
        }

        /// <summary>表白：需先通过 CanConfess。成功后成为恋人并加好感。</summary>
        public static void Confess(int npc)
        {
            SetFlag(npc, "lover");
            VillagerService.AddAffinity(npc, LoverBonus);
        }

        /// <summary>求婚：需先通过 CanPropose。消耗定情信物并加好感。</summary>
        public static void Propose(int npc)
        {
            InventoryManager.Remove(ProposeItem, ProposeItemCount);
            SetFlag(npc, "engaged");
            VillagerService.AddAffinity(npc, EngagedBonus);
        }

        /// <summary>成亲：需先通过 CanMarry。</summary>
        public static void Marry(int npc)
        {
            SetFlag(npc, "married");
        }
    }
}
