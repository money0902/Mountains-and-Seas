using UnityEngine;

namespace Shanhai
{
    /// <summary>
    /// 全局时钟（A1）：6:00 起床，约 7 秒 = 游戏内 10 分钟（一天约 14 分钟）。
    /// 0:00 后疲劳提示，2:00（1560 分）强制晕倒；提供清晨 / 白天 / 黄昏 / 夜晚的画面色温。
    /// </summary>
    public static class TimeService
    {
        public const int DayStartMinutes = 6 * 60;      // 6:00 起床
        public const int DuskStartMinutes = 17 * 60;    // 17:00 黄昏
        public const int NightStartMinutes = 19 * 60 + 30; // 19:30 入夜
        public const int FatigueMinutes = 24 * 60;      // 0:00 疲劳提示
        public const int PassOutMinutes = 26 * 60;      // 次日 2:00 强制晕倒
        public const float GameMinutesPerSecond = 10f / 7f;

        static float acc;
        static int lastPhase = -1;

        static GameStateManager State => GameStateManager.Instance;

        public static int Minutes => State != null ? Mathf.Clamp(State.minutes, 0, PassOutMinutes) : DayStartMinutes;
        public static int Hour => (Minutes / 60) % 24;
        public static int Minute => Minutes % 60;
        public static string ClockText => string.Format("{0:00}:{1:00}", Hour, Minute);

        /// <summary>绝对分钟（从第 1 天 0:00 起累计），用于判断料理增益等跨天时效。</summary>
        public static int AbsoluteMinute => State != null ? (State.day - 1) * 1440 + Minutes : 0;

        /// <summary>0 清晨 6:00–9:00 / 1 白天 9:00–17:00 / 2 黄昏 17:00–19:30 / 3 夜晚 19:30–次日 6:00</summary>
        public static int Phase
        {
            get
            {
                int m = Minutes;
                if (m >= NightStartMinutes || m < DayStartMinutes) return 3;
                if (m >= DuskStartMinutes) return 2;
                if (m < 9 * 60) return 0;
                return 1;
            }
        }

        public static string PhaseName
        {
            get
            {
                switch (Phase)
                {
                    case 0: return "清晨";
                    case 2: return "黄昏";
                    case 3: return "夜晚";
                    default: return "白天";
                }
            }
        }

        public static bool IsNight => Phase == 3;
        public static bool IsLateNight => Minutes >= FatigueMinutes;
        public static bool IsPassOut => Minutes >= PassOutMinutes;

        /// <summary>是否已到一个新的时段（清晨 / 白天 / 黄昏 / 夜晚），用于触发村民行程刷新。</summary>
        public static bool ConsumePhaseChanged()
        {
            int p = Phase;
            if (p == lastPhase) return false;
            lastPhase = p;
            return true;
        }

        public static void ResetPhaseCache() => lastPhase = -1;

        public static void Advance(float dt)
        {
            var st = State;
            if (st == null || dt <= 0f) return;
            if (st.minutes >= PassOutMinutes) return;
            acc += dt * GameMinutesPerSecond;
            if (acc >= 1f)
            {
                int add = (int)acc;
                acc -= add;
                st.minutes = Mathf.Min(PassOutMinutes, st.minutes + add);
            }
        }

        public static void ResetMorning()
        {
            acc = 0f;
            lastPhase = -1;
            var st = State;
            if (st != null) st.minutes = DayStartMinutes;
        }

        public static void SetMinutes(int m)
        {
            acc = 0f;
            lastPhase = -1;
            var st = State;
            if (st != null) st.minutes = Mathf.Clamp(m, 0, PassOutMinutes);
        }

        /// <summary>当前时段叠加在画面上的色温（含透明度；室内减半）。</summary>
        public static Color PhaseTint(bool indoor)
        {
            int m = Minutes;
            Color c;
            if (m >= NightStartMinutes || m < DayStartMinutes) c = new Color(0.10f, 0.14f, 0.36f, 0.36f);
            else if (m >= 18 * 60) c = new Color(0.55f, 0.42f, 0.62f, 0.22f);
            else if (m >= 16 * 60 + 30) c = new Color(1.00f, 0.60f, 0.32f, 0.14f);
            else if (m < 8 * 60) c = new Color(1.00f, 0.84f, 0.60f, 0.07f);
            else if (m < 9 * 60) c = new Color(1.00f, 0.92f, 0.78f, 0.03f);
            else c = new Color(1f, 1f, 1f, 0f);
            if (indoor) c.a *= 0.55f;
            return c;
        }

        /// <summary>两种叠加色合成（用于天气色温 + 时段色温）。</summary>
        public static Color Blend(Color a, Color b)
        {
            float aOut = b.a + a.a * (1f - b.a);
            if (aOut <= 0.0001f) return new Color(1f, 1f, 1f, 0f);
            float w1 = a.a * (1f - b.a) / aOut;
            float w2 = b.a / aOut;
            return new Color(a.r * w1 + b.r * w2, a.g * w1 + b.g * w2, a.b * w1 + b.b * w2, aOut);
        }
    }
}
