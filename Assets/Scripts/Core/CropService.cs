using System.Collections.Generic;
using UnityEngine;

namespace Shanhai
{
    /// <summary>A2 作物定义：独立生长天数（3–7 天）、适宜季节、复收周期（草莓 / 蓝莓 / 番茄）。</summary>
    public class CropDef
    {
        public string seedId;
        public string cropId;
        public string key;        // 贴图 key：Pixel/Farm/crop_<key>_<0..2>
        public string name;
        public int[] seasons;     // 0 春 / 1 夏 / 2 秋 / 3 冬
        public int growDays;
        public int regrowDays;    // 0 = 一次性收获；>0 = 收获后每隔 regrowDays 天再熟
        public int qualityBonus;  // 品质加成百分点（灵种更高）
        public bool spirit;
    }

    public static class CropService
    {
        public static readonly string[] SeasonNames = { "春", "夏", "秋", "冬" };

        public static readonly CropDef[] All =
        {
            new CropDef { seedId = "SD_RADISH",     cropId = "CRP_RADISH",     key = "RADISH",     name = "萝卜",   seasons = new[] { 0, 2 },     growDays = 3 },
            new CropDef { seedId = "SD_POTATO",     cropId = "CRP_POTATO",     key = "POTATO",     name = "土豆",   seasons = new[] { 0, 1 },     growDays = 4 },
            new CropDef { seedId = "SD_GREENS",     cropId = "CRP_GREENS",     key = "GREENS",     name = "青菜",   seasons = new[] { 0, 2, 3 },  growDays = 3 },
            new CropDef { seedId = "SD_CORN",       cropId = "CRP_CORN",       key = "CORN",       name = "玉米",   seasons = new[] { 1, 2 },     growDays = 6 },
            new CropDef { seedId = "SD_TOMATO",     cropId = "CRP_TOMATO",     key = "TOMATO",     name = "番茄",   seasons = new[] { 1 },        growDays = 5, regrowDays = 2 },
            new CropDef { seedId = "SD_PUMPKIN",    cropId = "CRP_PUMPKIN",    key = "PUMPKIN",    name = "南瓜",   seasons = new[] { 2 },        growDays = 5 },
            new CropDef { seedId = "SD_STRAWBERRY", cropId = "CRP_STRAWBERRY", key = "STRAWBERRY", name = "草莓",   seasons = new[] { 0 },        growDays = 5, regrowDays = 2 },
            new CropDef { seedId = "SD_WHEAT",      cropId = "CRP_WHEAT",      key = "WHEAT",      name = "小麦",   seasons = new[] { 0, 2 },     growDays = 4 },
            new CropDef { seedId = "SD_SUNFLOWER",  cropId = "CRP_SUNFLOWER",  key = "SUNFLOWER",  name = "向日葵", seasons = new[] { 1, 2 },     growDays = 5 },
            new CropDef { seedId = "SD_BLUEBERRY",  cropId = "CRP_BLUEBERRY",  key = "BLUEBERRY",  name = "蓝莓",   seasons = new[] { 1 },        growDays = 6, regrowDays = 2 },
            new CropDef { seedId = "SD_ZHUYU",      cropId = "CRP_ZHUYU",      key = "ZHUYU",      name = "灵祝余", seasons = new[] { 0 },        growDays = 5, qualityBonus = 15, spirit = true },
            new CropDef { seedId = "SD_YAO",        cropId = "CRP_YAOCAO",     key = "YAOCAO",     name = "灵瑶草", seasons = new[] { 1 },        growDays = 6, qualityBonus = 15, spirit = true },
            new CropDef { seedId = "SD_ZHU",        cropId = "CRP_ZHUCAO",     key = "ZHUCAO",     name = "灵朱草", seasons = new[] { 2 },        growDays = 7, qualityBonus = 20, spirit = true },
            new CropDef { seedId = "SD_SHATANG",    cropId = "CRP_SHATANG",    key = "SHATANG",    name = "灵沙棠", seasons = new[] { 0, 1 },     growDays = 5, qualityBonus = 15, spirit = true },
        };

        static Dictionary<string, CropDef> bySeed;
        static Dictionary<string, CropDef> byCrop;

        static void Init()
        {
            if (bySeed != null) return;
            bySeed = new Dictionary<string, CropDef>();
            byCrop = new Dictionary<string, CropDef>();
            foreach (var d in All)
            {
                bySeed[d.seedId] = d;
                byCrop[d.cropId] = d;
            }
        }

        public static CropDef BySeed(string seedId)
        {
            if (string.IsNullOrEmpty(seedId)) return null;
            Init();
            return bySeed.TryGetValue(ItemDatabase.BaseId(seedId), out var d) ? d : null;
        }

        public static CropDef ByCrop(string cropId)
        {
            if (string.IsNullOrEmpty(cropId)) return null;
            Init();
            return byCrop.TryGetValue(ItemDatabase.BaseId(cropId), out var d) ? d : null;
        }

        public static string SpriteKey(string seedId)
        {
            var d = BySeed(seedId);
            if (d != null) return d.key;
            if (string.IsNullOrEmpty(seedId)) return "";
            int i = seedId.IndexOf('_');
            return i >= 0 ? seedId.Substring(i + 1) : seedId;
        }

        public static bool LikesSeason(CropDef def, int season)
        {
            if (def == null) return false;
            for (int i = 0; i < def.seasons.Length; i++) if (def.seasons[i] == season) return true;
            return false;
        }

        public static string SeasonListText(CropDef def)
        {
            if (def == null) return "";
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < def.seasons.Length; i++) sb.Append(SeasonNames[def.seasons[i]]);
            return sb.ToString();
        }

        public static string GrowthText(CropDef def)
        {
            if (def == null) return "";
            if (def.regrowDays > 0) return def.growDays + " 日成熟，之后每 " + def.regrowDays + " 日复收";
            return def.growDays + " 日成熟";
        }

        /// <summary>生长进度对应的贴图帧：1 幼苗 / 2 成株 / 3 成熟。</summary>
        public static int StageOf(CropDef def, int growDays)
        {
            if (def == null || def.growDays <= 0) return 3;
            if (growDays >= def.growDays) return 3;
            float p = growDays / (float)def.growDays;
            return p < 0.45f ? 1 : 2;
        }

        /// <summary>收获时掷品质：普通 / 银星（售价 +25%） / 金星（售价 +50%）。</summary>
        public static int RollQuality(CropDef def)
        {
            int bonus = def != null ? def.qualityBonus : 0;
            float r = Random.value * 100f;
            int gold = 6 + bonus / 2;
            int silver = 22 + bonus;
            if (r < gold) return 2;
            if (r < gold + silver) return 1;
            return 0;
        }

        public static float QualityPriceMul(int q) => q == 1 ? 1.25f : q == 2 ? 1.5f : 1f;
    }
}
