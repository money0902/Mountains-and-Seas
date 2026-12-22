using UnityEngine;

namespace Shanhai
{
    /// <summary>B2 料理增益：吃菜后附加约半天（7 小时）的效果，同一时间只生效一种（新菜顶替旧菜）。</summary>
    public static class FoodBuffService
    {
        public const int BuffMinutes = 7 * 60;

        public const string Light = "light";   // 轻身：体力消耗 -1
        public const string Vigor = "vigor";   // 益气：体力上限 +20
        public const string Craft = "craft";   // 巧手：工具威力 +1
        public const string Swift = "swift";   // 疾行：移速 +15%
        public const string Steady = "steady"; // 手稳：钓鱼判定区 +22%
        public const string Gather = "gather"; // 采运：采集与挖矿额外掉落几率提升

        static GameStateManager State => GameStateManager.Instance;

        public static string ActiveBuff
        {
            get
            {
                var st = State;
                if (st == null || string.IsNullOrEmpty(st.foodBuff)) return "";
                if (TimeService.AbsoluteMinute >= st.foodBuffUntil) return "";
                return st.foodBuff;
            }
        }

        public static bool Has(string buffId) => !string.IsNullOrEmpty(buffId) && ActiveBuff == buffId;

        public static void Activate(string buffId, int minutes = BuffMinutes)
        {
            var st = State;
            if (st == null || string.IsNullOrEmpty(buffId)) return;
            st.foodBuff = buffId;
            st.foodBuffUntil = TimeService.AbsoluteMinute + minutes;
        }

        public static void Clear()
        {
            var st = State;
            if (st == null) return;
            st.foodBuff = "";
            st.foodBuffUntil = 0;
        }

        public static int RemainingMinutes
        {
            get
            {
                var st = State;
                if (st == null || string.IsNullOrEmpty(st.foodBuff)) return 0;
                return Mathf.Max(0, st.foodBuffUntil - TimeService.AbsoluteMinute);
            }
        }

        public static string NameOf(string buffId)
        {
            switch (buffId)
            {
                case Light: return "轻身";
                case Vigor: return "益气";
                case Craft: return "巧手";
                case Swift: return "疾行";
                case Steady: return "手稳";
                case Gather: return "采运";
                default: return "";
            }
        }

        public static string DescOf(string buffId)
        {
            switch (buffId)
            {
                case Light: return "体力消耗 -1（至少 1）";
                case Vigor: return "体力上限 +20";
                case Craft: return "工具威力 +1";
                case Swift: return "移动速度 +15%";
                case Steady: return "钓鱼判定区 +22%";
                case Gather: return "采集与挖矿掉落几率 ×1.35";
                default: return "";
            }
        }

        public static string ActiveText
        {
            get
            {
                string id = ActiveBuff;
                if (string.IsNullOrEmpty(id)) return "";
                int mins = RemainingMinutes;
                return "「" + NameOf(id) + "」" + DescOf(id) + "（还剩 " + (mins / 60) + " 小时 " + (mins % 60).ToString("00") + " 分）";
            }
        }

        public static int EnergyCostReduce => ActiveBuff == Light ? 1 : 0;
        public static int MaxEnergyBonus => ActiveBuff == Vigor ? 20 : 0;
        public static int ToolDamageBonus => ActiveBuff == Craft ? 1 : 0;
        public static float SpeedMul => ActiveBuff == Swift ? 1.15f : 1f;
        public static float FishZoneMul => ActiveBuff == Steady ? 1.22f : 1f;
        public static float GatherExtraMul => ActiveBuff == Gather ? 1.35f : 1f;
    }
}
