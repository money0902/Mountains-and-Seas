using System.Collections.Generic;
using UnityEngine;

namespace Shanhai
{
    /// <summary>
    /// AI 对话好感判定的本地保护层（v0.5 §6.2 / §6.4）：
    /// 单次 ±2、每人每日判定 ≤8 条、每人每日净 ±6、好感 &lt; 50 不扣分、恶意词黑名单、
    /// 快捷话题/重复发言不判定、无 AI 时本地关键词兜底（每人每日各 1 次）。
    /// AI 只给态度（like/neutral/dislike），数值完全由这里决定。
    /// </summary>
    public static class AiMoodService
    {
        public const int DailyJudgeLimit = 8;
        public const int DailyNetCap = 6;
        public const int LowAffinityProtect = 50;
        public const int DailyCallLimit = 20;

        static readonly string[] Blacklist =
        {
            "傻逼", "煞笔", "沙比", "操你", "草泥马", "去死", "贱人", "婊子", "滚蛋", "脑残",
            "狗东西", "废物", "垃圾", "蠢货", "笨蛋", "白痴", "智障"
        };

        static readonly char[] Punct = { ' ', '　', ',', '，', '.', '。', '!', '！', '?', '？', '~', '～', '…', '.', '、', '\n', '\r', '\t' };

        static GameStateManager State => GameStateManager.EnsureInstance();

        public static bool IsBlacklisted(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < Blacklist.Length; i++)
                if (text.Contains(Blacklist[i])) return true;
            return false;
        }

        public static string Normalize(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var sb = new System.Text.StringBuilder();
            foreach (char c in text)
            {
                bool drop = false;
                for (int i = 0; i < Punct.Length; i++) if (Punct[i] == c) { drop = true; break; }
                if (!drop) sb.Append(char.ToLowerInvariant(c));
            }
            return sb.ToString();
        }

        /// <summary>与上一条玩家发言相同或高度相似（去除标点后相等，或一方包含另一方且较短者 ≥4 字）。</summary>
        public static bool IsRepeat(string last, string now)
        {
            string a = Normalize(last), b = Normalize(now);
            if (a.Length == 0 || b.Length == 0) return false;
            if (a == b) return true;
            string shorter = a.Length <= b.Length ? a : b;
            string longer = a.Length <= b.Length ? b : a;
            return shorter.Length >= 4 && longer.Contains(shorter);
        }

        static void EnsureDay(int npc)
        {
            var s = State;
            s.EnsureDefaults();
            if (s.aiJudgeDay == null || s.aiJudgeDay.Length < 15) return;
            if (s.aiJudgeDay[npc] != s.day)
            {
                s.aiJudgeDay[npc] = s.day;
                s.aiJudgeDelta[npc] = 0;
                s.aiJudgeCount[npc] = 0;
            }
        }

        public static int JudgesToday(int npc)
        {
            npc = Mathf.Clamp(npc, 0, VillagerService.Count - 1);
            var s = State; s.EnsureDefaults();
            if (s.aiJudgeDay == null || s.aiJudgeDay.Length < 15) return 0;
            return s.aiJudgeDay[npc] == s.day ? s.aiJudgeCount[npc] : 0;
        }

        public static int NetToday(int npc)
        {
            npc = Mathf.Clamp(npc, 0, VillagerService.Count - 1);
            var s = State; s.EnsureDefaults();
            if (s.aiJudgeDay == null || s.aiJudgeDay.Length < 15) return 0;
            return s.aiJudgeDay[npc] == s.day ? s.aiJudgeDelta[npc] : 0;
        }

        public static bool CanCallAi(int npc)
        {
            npc = Mathf.Clamp(npc, 0, VillagerService.Count - 1);
            var s = State;
            string prefix = "aic_" + npc + "_" + s.day + "_";
            var f = s.flags;
            int n = 0;
            if (f != null)
                for (int i = 0; i < f.Length; i++)
                    if (f[i] != null && f[i].StartsWith(prefix) && int.TryParse(f[i].Substring(prefix.Length), out int c) && c > n) n = c;
            return n < DailyCallLimit;
        }

        public static void MarkAiCall(int npc)
        {
            npc = Mathf.Clamp(npc, 0, VillagerService.Count - 1);
            var s = State;
            string oldPrefix = "aic_" + npc + "_";
            InventoryManager.RemoveFlagWithPrefix(oldPrefix);
            string prefix = "aic_" + npc + "_" + s.day + "_";
            int n = 0;
            var f = s.flags;
            if (f != null)
                for (int i = 0; i < f.Length; i++)
                    if (f[i] != null && f[i].StartsWith(prefix) && int.TryParse(f[i].Substring(prefix.Length), out int c) && c > n) n = c;
            InventoryManager.SetFlag(prefix + (n + 1));
        }

        /// <summary>
        /// 结算一次聊天好感。isQuick=快捷话题（固定不判定）；fromAi=true 用模型 mood/delta，否则本地关键词兜底。
        /// 返回实际好感变化（0 表示不增不减）。
        /// </summary>
        public static int Settle(int npc, string playerText, string mood, int modelDelta, bool fromAi, bool isQuick, bool repeat)
        {
            npc = Mathf.Clamp(npc, 0, VillagerService.Count - 1);
            if (isQuick) return 0;

            var s = State;
            s.EnsureDefaults();
            EnsureDay(npc);

            int baseDelta;
            if (fromAi)
            {
                if (repeat) return 0;
                if (string.IsNullOrEmpty(playerText)) return 0;
                if (s.aiJudgeCount[npc] >= DailyJudgeLimit) return 0;
                string m = (mood ?? "neutral").Trim().ToLowerInvariant();
                int d = Mathf.Clamp(modelDelta, -2, 2);
                if (m == "like") baseDelta = d > 0 ? d : 2;
                else if (m == "dislike") baseDelta = d < 0 ? d : -2;
                else baseDelta = 0;
                if (baseDelta > 0 && IsBlacklisted(playerText)) baseDelta = 0;
                // 即使本次 neutral 也算用掉一次判定额度（防止刷判定）
                s.aiJudgeCount[npc]++;
                if (baseDelta == 0) { s.Save(); return 0; }
            }
            else
            {
                int lm = VillagerService.LocalMood(npc, playerText);
                if (lm == 0) return 0;
                string key = "lm_" + npc + "_" + s.day + (lm > 0 ? "_up" : "_dn");
                if (InventoryManager.HasFlag(key)) return 0;
                baseDelta = lm;
            }

            int aff = Mathf.Clamp(s.affinity[npc], 0, VillagerService.MaxAffinity);
            if (baseDelta < 0 && aff < LowAffinityProtect) return 0;

            int net = s.aiJudgeDelta[npc];
            int allowed;
            if (baseDelta > 0) allowed = Mathf.Min(baseDelta, Mathf.Max(0, DailyNetCap - net));
            else allowed = Mathf.Max(baseDelta, Mathf.Min(0, -DailyNetCap - net));

            if (!fromAi) InventoryManager.SetFlag("lm_" + npc + "_" + s.day + (baseDelta > 0 ? "_up" : "_dn"));
            if (allowed == 0) { s.Save(); return 0; }

            int before = aff;
            int after = Mathf.Clamp(before + allowed, 0, VillagerService.MaxAffinity);
            int actual = after - before;
            if (actual == 0) { s.Save(); return 0; }

            s.affinity[npc] = after;
            s.aiJudgeDelta[npc] = net + actual;
            s.Save();
            return actual;
        }
    }
}
