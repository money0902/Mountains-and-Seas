using UnityEngine;

namespace Shanhai
{
    public enum WeatherKind { Sunny = 0, Rain = 1, Wind = 2, Storm = 3, Snow = 4 }

    /// <summary>
    /// 星露谷式岁时：1 月（季）= 28 天，4 月（春/夏/秋/冬）= 1 年，每年 112 天。
    /// 天气按天确定（同一天读档结果一致），按季节概率分布；雨天会替玩家浇透农田。
    /// </summary>
    public static class SeasonWeatherService
    {
        public const int DaysPerSeason = 28;
        public const int SeasonsPerYear = 4;
        public const int DaysPerYear = DaysPerSeason * SeasonsPerYear;

        public static readonly string[] SeasonNames = { "春", "夏", "秋", "冬" };
        public static readonly string[] WeatherNames = { "晴", "雨", "风", "雷雨", "雪" };

        public static int Day => Mathf.Max(1, GameStateManager.EnsureInstance().day);

        public static int Year => (Day - 1) / DaysPerYear + 1;
        public static int SeasonIndex => ((Day - 1) % DaysPerYear) / DaysPerSeason;
        public static string SeasonName => SeasonNames[SeasonIndex];
        public static int DayOfSeason => (Day - 1) % DaysPerSeason + 1;
        public static int WeekOfSeason => (DayOfSeason - 1) / 7 + 1;

        public static WeatherKind Weather => WeatherForDay(Day);
        public static string WeatherNameNow => WeatherNames[(int)Weather];
        public static bool IsRainy => Weather == WeatherKind.Rain || Weather == WeatherKind.Storm;
        public static bool IsWindy => Weather == WeatherKind.Wind;
        public static bool IsSnowy => Weather == WeatherKind.Snow;

        public static string DateText => "第 " + Year + " 年 · " + SeasonName + " · 第 " + DayOfSeason + " 天";
        public static string DateWeatherText => DateText + " · " + WeatherNameNow;

        public static string WeatherDesc(WeatherKind w)
        {
            switch (w)
            {
                case WeatherKind.Rain: return "细雨绵绵，田地会被自动浇透，适合在家歇息或去林子里转转。";
                case WeatherKind.Wind: return "山风阵阵，吹得枝叶沙沙作响。";
                case WeatherKind.Storm: return "雷雨交加，雨水浇透田地；出门记得添件衣裳。";
                case WeatherKind.Snow: return "细雪纷纷，山野一片素白。";
            }
            return "风和日丽，正是下地干活的好天气。";
        }

        /// <summary>第 day 天的天气：按季节概率分布，用确定性哈希选取（同日读档不变）。</summary>
        public static WeatherKind WeatherForDay(int day)
        {
            day = Mathf.Max(1, day);
            if (day == 1) return WeatherKind.Sunny;
            int season = ((day - 1) % DaysPerYear) / DaysPerSeason;
            int roll = (int)(HashDay(day) % 100);
            switch (season)
            {
                case 0: // 春：晴 50 / 雨 30 / 风 20
                    if (roll < 50) return WeatherKind.Sunny;
                    if (roll < 80) return WeatherKind.Rain;
                    return WeatherKind.Wind;
                case 1: // 夏：晴 45 / 雨 25 / 雷雨 15 / 风 15
                    if (roll < 45) return WeatherKind.Sunny;
                    if (roll < 70) return WeatherKind.Rain;
                    if (roll < 85) return WeatherKind.Storm;
                    return WeatherKind.Wind;
                case 2: // 秋：晴 50 / 雨 20 / 风 30
                    if (roll < 50) return WeatherKind.Sunny;
                    if (roll < 70) return WeatherKind.Rain;
                    return WeatherKind.Wind;
                default: // 冬：晴 40 / 雪 35 / 风 25
                    if (roll < 40) return WeatherKind.Sunny;
                    if (roll < 75) return WeatherKind.Snow;
                    return WeatherKind.Wind;
            }
        }

        static uint HashDay(int day)
        {
            uint h = (uint)day * 2654435761u;
            h ^= h >> 15;
            h *= 2246822519u;
            h ^= h >> 13;
            h *= 3266489917u;
            h ^= h >> 16;
            return h;
        }
    }
}
