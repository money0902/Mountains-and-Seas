namespace Shanhai
{
    /// <summary>
    /// 一周七日与天气位标记工具：每季第 1 天为周一，与手札日历页 7 列排布、每 7 日送礼周期一致。
    /// </summary>
    public static class CalendarUtil
    {
        public static readonly string[] WeekNames = { "周一", "周二", "周三", "周四", "周五", "周六", "周日" };

        /// <summary>0 = 周一 … 6 = 周日。</summary>
        public static int WeekdayOf(int day)
        {
            int dayOfSeason = (day - 1) % SeasonWeatherService.DaysPerSeason + 1;
            return (dayOfSeason - 1) % 7;
        }

        public static int Weekday => WeekdayOf(SeasonWeatherService.Day);

        public static string WeekdayName(int weekday)
        {
            return WeekNames[(weekday % 7 + 7) % 7];
        }

        public static string TodayWeekdayName => WeekdayName(Weekday);

        public static bool IsRainyWeather(WeatherKind w) => w == WeatherKind.Rain || w == WeatherKind.Storm;

        /// <summary>雨 / 雷雨 / 雪：户外活动不便的天气（店主多数会改成照常开铺）。</summary>
        public static bool IsShelterWeather(WeatherKind w) => w == WeatherKind.Rain || w == WeatherKind.Storm || w == WeatherKind.Snow;
    }
}
