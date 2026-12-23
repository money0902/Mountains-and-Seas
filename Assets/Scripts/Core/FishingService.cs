using System.Collections.Generic;
using UnityEngine;

namespace Shanhai
{
    public class FishDef
    {
        public string id;
        public string[] spots;      // 可钓水域标签：farm / forest / lili
        public int[] seasons;       // 空 = 四季皆可
        public string[] weathers;   // 空 = 任意天气；"sunny" / "rain" / "wind" / "snow"
        public int startMin = 0;    // 当日分钟窗口（366 = 6:06 起）
        public int endMin = 1560;
        public float weight = 1f;   // 权重
        public float zoneHalf = 0.15f; // 判定区半宽（0–1，占整条力度条的比例）
        public string hint;
    }

    public class FishSpot
    {
        public string mapId;
        public string label;
        public string tag;
        public Vector2 pos;
    }

    /// <summary>
    /// B1 钓鱼：11 种鱼按水域 / 季节 / 天气 / 时段出现；简化咬钩小游戏（力度条停在判定区内即成功）。
    /// 鱼谱进度通过 col_FSH_* / fish_* 标记记录。
    /// </summary>
    public static class FishingService
    {
        public const float BarTravelSeconds = 1.15f;   // 浮标从一端扫到另一端所需时间
        public const int EnergyCost = 2;

        public static readonly FishDef[] All =
        {
            new FishDef { id = "FSH_CRUCIAN", spots = new[] { "farm", "forest", "lili" }, weight = 34f, zoneHalf = 0.17f,
                hint = "竹塘、清池、丽麂之水都有它的身影，四季皆可。" },
            new FishDef { id = "FSH_CARP", spots = new[] { "farm", "lili" }, weight = 22f, zoneHalf = 0.15f,
                hint = "竹塘与丽麂之水常见，四季皆可。" },
            new FishDef { id = "FSH_GRASS", spots = new[] { "farm", "forest", "lili" }, weight = 15f, zoneHalf = 0.14f,
                hint = "三处水边皆可钓到，四季皆可。" },
            new FishDef { id = "FSH_SHRIMP", spots = new[] { "farm", "lili" }, seasons = new[] { 1, 2 }, weight = 12f, zoneHalf = 0.13f,
                hint = "夏、秋两季，竹塘与丽麂之水。" },
            new FishDef { id = "FSH_CRAB", spots = new[] { "farm", "lili" }, seasons = new[] { 2 }, weight = 9f, zoneHalf = 0.13f,
                hint = "秋季，竹塘与丽麂之水。" },
            new FishDef { id = "FSH_HUA", spots = new[] { "forest" }, seasons = new[] { 0, 1 }, weight = 12f, zoneHalf = 0.13f,
                hint = "春、夏两季，青丘林清池；滑不留手。" },
            new FishDef { id = "FSH_ZHEN", spots = new[] { "farm", "forest" }, seasons = new[] { 0, 2 }, weathers = new[] { "sunny" }, weight = 7f, zoneHalf = 0.11f,
                hint = "春、秋的晴天，竹塘或清池。" },
            new FishDef { id = "FSH_LU", spots = new[] { "forest", "lili" }, seasons = new[] { 1 }, weight = 6f, zoneHalf = 0.105f,
                hint = "夏季，青丘林清池与丽麂之水。" },
            new FishDef { id = "FSH_HELUO", spots = new[] { "lili" }, seasons = new[] { 1, 2 }, weathers = new[] { "rain" }, weight = 6f, zoneHalf = 0.095f,
                hint = "夏、秋的雨天，丽麂之水。" },
            new FishDef { id = "FSH_CHIRU", spots = new[] { "forest", "lili" }, seasons = new[] { 1 }, weathers = new[] { "rain" }, weight = 3.5f, zoneHalf = 0.08f,
                hint = "夏季雨天，青丘林清池或丽麂之水。" },
            new FishDef { id = "FSH_WENYAO", spots = new[] { "lili" }, seasons = new[] { 0, 2 }, weathers = new[] { "wind" },
                startMin = 1020, endMin = 1560, weight = 1.8f, zoneHalf = 0.065f,
                hint = "春、秋起风的黄昏到深夜（17:00 后），丽麂之水。" },
        };

        public static readonly FishSpot[] Spots =
        {
            new FishSpot { mapId = "farm", label = "竹塘 · 北岸", tag = "farm", pos = new Vector2(-41.8f, -14.35f) },
            new FishSpot { mapId = "farm", label = "竹塘 · 东岸", tag = "farm", pos = new Vector2(-35.85f, -17.0f) },
            new FishSpot { mapId = "forest", label = "清池 · 南岸", tag = "forest", pos = new Vector2(-24.0f, 13.9f) },
            new FishSpot { mapId = "forest", label = "清池 · 东岸", tag = "forest", pos = new Vector2(-16.9f, 19.9f) },
            new FishSpot { mapId = "lili", label = "丽麂之水 · 南岸", tag = "lili", pos = new Vector2(12.5f, 7.45f) },
            new FishSpot { mapId = "lili", label = "丽麂之水 · 北岸", tag = "lili", pos = new Vector2(12.5f, 17.55f) },
            new FishSpot { mapId = "lili", label = "丽麂之水 · 西岸", tag = "lili", pos = new Vector2(3.45f, 12.5f) },
            new FishSpot { mapId = "lili", label = "丽麂之水 · 东岸", tag = "lili", pos = new Vector2(21.55f, 12.5f) },
        };

        public static FishDef Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].id == id) return All[i];
            return null;
        }

        static bool WeatherMatches(FishDef f)
        {
            if (f.weathers == null || f.weathers.Length == 0) return true;
            var w = SeasonWeatherService.Weather;
            bool rain = w == WeatherKind.Rain || w == WeatherKind.Storm;
            for (int i = 0; i < f.weathers.Length; i++)
            {
                switch (f.weathers[i])
                {
                    case "rain": if (rain) return true; break;
                    case "sunny": if (w == WeatherKind.Sunny) return true; break;
                    case "wind": if (w == WeatherKind.Wind) return true; break;
                    case "snow": if (w == WeatherKind.Snow) return true; break;
                }
            }
            return false;
        }

        static bool SeasonMatches(FishDef f)
        {
            if (f.seasons == null || f.seasons.Length == 0) return true;
            int s = SeasonWeatherService.SeasonIndex;
            for (int i = 0; i < f.seasons.Length; i++) if (f.seasons[i] == s) return true;
            return false;
        }

        static bool TimeMatches(FishDef f)
        {
            int m = TimeService.Minutes;
            return m >= f.startMin && m <= f.endMin;
        }

        public static bool IsAvailable(FishDef f, string spotTag)
        {
            if (f == null || f.spots == null) return false;
            bool spotOk = false;
            for (int i = 0; i < f.spots.Length; i++) if (f.spots[i] == spotTag) { spotOk = true; break; }
            return spotOk && SeasonMatches(f) && WeatherMatches(f) && TimeMatches(f);
        }

        public static List<FishDef> Candidates(string spotTag)
        {
            var list = new List<FishDef>();
            int season = SeasonWeatherService.SeasonIndex;
            for (int i = 0; i < All.Length; i++)
                if (IsAvailable(All[i], spotTag)) list.Add(All[i]);
            // 保底：按季节只筛水域与季节，忽略天气与时段，保证不会空池
            if (list.Count == 0)
            {
                for (int i = 0; i < All.Length; i++)
                    if (All[i].spots != null && System.Array.IndexOf(All[i].spots, spotTag) >= 0 && SeasonMatches(All[i]))
                        list.Add(All[i]);
            }
            return list;
        }

        public static FishDef Roll(string spotTag, bool bait = false)
        {
            var list = Candidates(spotTag);
            if (list.Count == 0) return All[0];
            float total = 0f;
            for (int i = 0; i < list.Count; i++) total += Mathf.Max(0.01f, list[i].weight) * (bait ? BaitMul(list[i]) : 1f);
            float r = Random.value * total;
            for (int i = 0; i < list.Count; i++)
            {
                r -= Mathf.Max(0.01f, list[i].weight) * (bait ? BaitMul(list[i]) : 1f);
                if (r <= 0f) return list[i];
            }
            return list[list.Count - 1];
        }

        /// <summary>鱼饵加成：判定区越窄的稀鱼权重越高。</summary>
        static float BaitMul(FishDef f)
        {
            if (f == null) return 1f;
            if (f.zoneHalf <= 0.09f) return 3f;
            if (f.zoneHalf <= 0.115f) return 2.2f;
            if (f.zoneHalf <= 0.135f) return 1.5f;
            return 1f;
        }

        /// <summary>鱼谱收录 6 种以上后鱼竿手感升级：判定区加宽 20%。</summary>
        public static bool RodUpgraded => CaughtKinds() >= 6;

        public static float ZoneHalfOf(FishDef f)
        {
            float half = (f != null ? f.zoneHalf : 0.14f) * FoodBuffService.FishZoneMul;
            if (RodUpgraded) half *= 1.2f;
            return Mathf.Clamp(half, 0.04f, 0.42f);
        }

        public static bool HasCaught(string fishId) => InventoryManager.HasFlag("fish_" + fishId);

        public static int CaughtKinds()
        {
            int n = 0;
            for (int i = 0; i < All.Length; i++) if (HasCaught(All[i].id)) n++;
            return n;
        }

        public static string SpotLabelForMap(string mapId)
        {
            for (int i = 0; i < Spots.Length; i++) if (Spots[i].mapId == mapId) return Spots[i].label;
            return null;
        }
    }
}
