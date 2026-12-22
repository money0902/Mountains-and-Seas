using System.Collections.Generic;
using UnityEngine;

namespace Shanhai
{
    /// <summary>
    /// 送礼数值表：每件可送物品都有各自的基础好感值（经文特品与古物最高，石头木头最低）。
    /// 村民各有「最爱」（×2）与「讨厌」（好感 -4），每日每人 1 份、每 7 日 2 份。
    /// </summary>
    public static class GiftService
    {
        static readonly Dictionary<string, int> Values = new Dictionary<string, int>
        {
            // 经文特品
            { "FRG_ZHUYU", 26 }, { "FRG_MIGU", 30 }, { "MAT_YPEI", 38 }, { "MAT_CASSIA", 24 }, { "MAT_GUANYU", 32 },
            // 消耗品
            { "CONS_BREAD", 12 }, { "CONS_SPRING", 8 }, { "CONS_PINCHA", 22 }, { "CONS_CHIZHI", 28 },
            { "CONS_HUANSHEN", 35 }, { "CONS_XINGXINGGUO", 16 }, { "CONS_BAIYUTAO", 24 },
            // 料理
            { "FD_ZHOU", 20 }, { "FD_GAO", 22 }, { "FD_TANG", 19 }, { "FD_SOUP", 24 }, { "FD_STEW", 26 },
            { "FD_SASHIMI", 34 }, { "FD_FERN", 18 }, { "FD_PIE", 15 },
            // 渔获
            { "FSH_CHIRU", 30 }, { "FSH_CRUCIAN", 10 }, { "FSH_CARP", 13 }, { "FSH_GRASS", 15 }, { "FSH_SHRIMP", 17 },
            { "FSH_CRAB", 21 }, { "FSH_WENYAO", 36 }, { "FSH_LU", 23 }, { "FSH_HELUO", 19 }, { "FSH_ZHEN", 14 }, { "FSH_HUA", 11 },
            // 采集物
            { "FRG_BERRY", 14 }, { "FRG_DANDELION", 5 }, { "FRG_PLANTIAN", 4 }, { "FRG_MUSHROOM_B", 9 },
            { "FRG_MUSHROOM_R", 6 }, { "FRG_SHOOT", 11 }, { "FRG_FERN", 7 }, { "FRG_LEEK", 10 },
            { "FRG_SHATANG", 17 }, { "FRG_PINCAO", 25 }, { "FRG_XUNCAO", 19 }, { "FRG_RED_ZHII", 16 },
            { "FRG_WHITE_ZHII", 21 }, { "FRG_YAOCAO", 27 }, { "FRG_ZHUCAO", 33 },
            // 作物
            { "CRP_RADISH", 10 }, { "CRP_POTATO", 12 }, { "CRP_GREENS", 9 }, { "CRP_CORN", 17 }, { "CRP_TOMATO", 16 },
            { "CRP_PUMPKIN", 21 }, { "CRP_STRAWBERRY", 25 }, { "CRP_WHEAT", 13 }, { "CRP_SUNFLOWER", 23 },
            { "CRP_BLUEBERRY", 28 }, { "CRP_ZHUYU", 31 }, { "CRP_YAOCAO", 34 }, { "CRP_ZHUCAO", 36 }, { "CRP_SHATANG", 29 },
            // 材料与异兽掉落
            { "MAT_WOOD", 3 }, { "MAT_STONE", 2 }, { "MAT_FIBER", 1 }, { "MAT_SAP", 3 }, { "MAT_HARDWOOD", 8 },
            { "MAT_BAMBOO", 6 }, { "MAT_QINGTAN", 9 }, { "MAT_SONGZHI", 2 }, { "MAT_MIGU_WOOD", 15 }, { "MAT_YANMU", 8 },
            { "MAT_QINGQIU_STONE", 6 }, { "MAT_YUGAO", 34 }, { "MAT_SPIRIT", 22 }, { "MAT_INK_ESSENCE", 23 },
            { "MAT_LUSHU_MANE", 27 }, { "MAT_XUANGUI_SHELL", 28 }, { "MAT_FOX_TAIL", 40 },
            // 矿物
            { "MIN_COPPER", 4 }, { "MIN_IRON", 6 }, { "MIN_COAL", 4 }, { "MIN_QUARTZ", 9 }, { "MIN_GOLD", 16 },
            { "MIN_WHITE_JADE", 28 }, { "MIN_CINNABAR", 10 }, { "MIN_AZURITE", 8 }, { "MIN_MICA", 11 },
            { "MIN_CHALCEDONY", 18 }, { "MIN_GEODE", 12 }, { "MIN_COPPER_BAR", 11 }, { "MIN_IRON_BAR", 15 },
            { "MIN_JADE_BAR", 30 }, { "MIN_FIVE_JADE", 38 },
            // 古物奇珍
            { "CURI_PAGE", 24 }, { "CURI_XUN", 20 }, { "CURI_DING", 28 }, { "CURI_JIA", 25 }, { "CURI_BI", 32 },
            { "CURI_RUB", 26 }, { "CURI_CHESS", 23 }, { "CURI_DRUM", 18 }, { "CURI_BAMBOO", 19 }, { "CURI_ZONG", 34 },
            { "CURI_PENDANT", 38 }, { "CURI_TALLY", 15 }, { "CURI_BONE", 27 }, { "CURI_BELL", 30 }, { "CURI_BRUSH", 40 },
            { "CURI_MIRROR", 36 },
        };

        public static bool CanGift(ItemDef def)
        {
            if (def == null || string.IsNullOrEmpty(def.id)) return false;
            if (def.IsTool || def.IsQuest) return false;
            if (def.category == ItemCategory.Seed) return false;
            if (ItemDatabase.BaseId(def.id) == "CRAFT_CHEST") return false;
            return true;
        }

        public static bool CanGift(string itemId) => CanGift(ItemDatabase.Find(itemId));

        public static int BaseValue(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return 0;
            string bid = ItemDatabase.BaseId(itemId);
            if (!Values.TryGetValue(bid, out int v))
            {
                var d = ItemDatabase.Find(bid);
                v = d == null ? 2 : Mathf.Clamp(d.price / 6 + 2, 2, 35);
            }
            // 品质加成（A2）：银星 +25%，金星 +50%
            int q = ItemDatabase.QualityOf(itemId);
            if (q == 1) v = Mathf.CeilToInt(v * 1.25f);
            else if (q == 2) v = Mathf.CeilToInt(v * 1.5f);
            return v;
        }
    }
}
