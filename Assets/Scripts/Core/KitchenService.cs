using System.Collections.Generic;
using UnityEngine;

namespace Shanhai
{
    public class KitchenRecipe
    {
        public string id;
        public string outId;
        public string[] inputs;
        public int[] counts;
        public string buffId;
        public string buffDesc;
        [Tooltip("为空 = 初始会做；否则需在 8 心事件里学会（旗标 recipe_<id>）。")]
        public string requiresFlag = "";
    }

    /// <summary>B2 归庐灶台烹饪：用田里 / 山野 / 水泽的食材做菜，吃菜附带半天增益（见 FoodBuffService）。</summary>
    public static class KitchenService
    {
        public const string B_LIGHT = "轻身：半天内体力消耗 -1";
        public const string B_VIGOR = "益气：半天内体力上限 +20";
        public const string B_CRAFT = "巧手：半天内工具威力 +1";
        public const string B_SWIFT = "疾行：半天内移速 +15%";
        public const string B_STEADY = "手稳：半天内钓鱼判定区扩大";
        public const string B_GATHER = "采运：半天内采集与挖矿掉落更多";

        public static readonly KitchenRecipe[] Recipes =
        {
            new KitchenRecipe { id = "zhou", outId = "FD_ZHOU", inputs = new[] { "FRG_ZHUYU", "CRP_WHEAT" }, counts = new[] { 1, 1 }, buffId = FoodBuffService.Light, buffDesc = B_LIGHT },
            new KitchenRecipe { id = "soup", outId = "FD_SOUP", inputs = new[] { "FRG_RED_ZHII", "FRG_MUSHROOM_B" }, counts = new[] { 1, 1 }, buffId = FoodBuffService.Vigor, buffDesc = B_VIGOR },
            new KitchenRecipe { id = "stew", outId = "FD_STEW", inputs = new[] { "FRG_PINCAO", "FSH_CRUCIAN" }, counts = new[] { 1, 1 }, buffId = FoodBuffService.Craft, buffDesc = B_CRAFT },
            new KitchenRecipe { id = "sashimi", outId = "FD_SASHIMI", inputs = new[] { "FSH_WENYAO", "FRG_SHATANG" }, counts = new[] { 1, 1 }, buffId = FoodBuffService.Swift, buffDesc = B_SWIFT },
            new KitchenRecipe { id = "pie", outId = "FD_PIE", inputs = new[] { "FRG_BERRY", "CRP_WHEAT" }, counts = new[] { 2, 1 }, buffId = FoodBuffService.Steady, buffDesc = B_STEADY },
            new KitchenRecipe { id = "gao", outId = "FD_GAO", inputs = new[] { "FRG_MIGU", "CRP_POTATO" }, counts = new[] { 1, 1 }, buffId = FoodBuffService.Gather, buffDesc = B_GATHER },

            // ---------------- 心事件习得（8 心赠方，12 道）
            new KitchenRecipe { id = "maifan", outId = "FD_MAIFAN", inputs = new[] { "CRP_WHEAT", "CRP_POTATO", "FRG_LEEK" }, counts = new[] { 2, 1, 1 }, buffId = FoodBuffService.Light, buffDesc = B_LIGHT, requiresFlag = "recipe_maifan" },
            new KitchenRecipe { id = "migutea", outId = "FD_MIGUTEA", inputs = new[] { "FRG_MIGU", "CONS_SPRING" }, counts = new[] { 1, 1 }, buffId = FoodBuffService.Swift, buffDesc = B_SWIFT, requiresFlag = "recipe_migutea" },
            new KitchenRecipe { id = "bamboo", outId = "FD_BAMBOO", inputs = new[] { "MAT_BAMBOO", "FRG_SHOOT", "CRP_WHEAT" }, counts = new[] { 1, 1, 1 }, buffId = FoodBuffService.Gather, buffDesc = B_GATHER, requiresFlag = "recipe_bamboo" },
            new KitchenRecipe { id = "taosu", outId = "FD_TAOSU", inputs = new[] { "CONS_BAIYUTAO", "CRP_WHEAT" }, counts = new[] { 1, 2 }, buffId = FoodBuffService.Vigor, buffDesc = B_VIGOR, requiresFlag = "recipe_taosu" },
            new KitchenRecipe { id = "moondew", outId = "FD_MOONDEW", inputs = new[] { "FRG_YAOCAO", "FRG_SHATANG", "CONS_SPRING" }, counts = new[] { 1, 1, 1 }, buffId = FoodBuffService.Craft, buffDesc = B_CRAFT, requiresFlag = "recipe_moondew" },
            new KitchenRecipe { id = "berryjelly", outId = "FD_BERRYJELLY", inputs = new[] { "FRG_BERRY", "FRG_SHATANG", "CONS_SPRING" }, counts = new[] { 2, 1, 1 }, buffId = FoodBuffService.Vigor, buffDesc = B_VIGOR, requiresFlag = "recipe_berryjelly" },
            new KitchenRecipe { id = "bogutea", outId = "FD_BOGUTEA", inputs = new[] { "FRG_WHITE_ZHII", "FRG_PINCAO", "CONS_SPRING" }, counts = new[] { 1, 1, 1 }, buffId = FoodBuffService.Gather, buffDesc = B_GATHER, requiresFlag = "recipe_bogutea" },
            new KitchenRecipe { id = "chizhitang", outId = "FD_CHIZHITANG", inputs = new[] { "FRG_RED_ZHII", "FRG_SHOOT", "CONS_SPRING" }, counts = new[] { 1, 1, 1 }, buffId = FoodBuffService.Vigor, buffDesc = B_VIGOR, requiresFlag = "recipe_chizhitang" },
            new KitchenRecipe { id = "quanxian", outId = "FD_QUANXIAN", inputs = new[] { "FSH_CRUCIAN", "FSH_CARP", "FSH_SHRIMP", "MAT_CASSIA" }, counts = new[] { 1, 1, 1, 1 }, buffId = FoodBuffService.Steady, buffDesc = B_STEADY, requiresFlag = "recipe_quanxian" },
            new KitchenRecipe { id = "fruittea", outId = "FD_FRUITTEA", inputs = new[] { "FRG_SHATANG", "FRG_BERRY", "CONS_SPRING" }, counts = new[] { 1, 1, 1 }, buffId = FoodBuffService.Light, buffDesc = B_LIGHT, requiresFlag = "recipe_fruittea" },
            new KitchenRecipe { id = "stardrink", outId = "FD_STARDRINK", inputs = new[] { "CONS_XINGXINGGUO", "CONS_SPRING" }, counts = new[] { 2, 1 }, buffId = FoodBuffService.Swift, buffDesc = B_SWIFT, requiresFlag = "recipe_stardrink" },
            new KitchenRecipe { id = "gaiwan", outId = "FD_GAIWAN", inputs = new[] { "FRG_PINCAO", "FRG_SHATANG", "FRG_BERRY", "CONS_SPRING" }, counts = new[] { 1, 1, 1, 1 }, buffId = FoodBuffService.Light, buffDesc = B_LIGHT, requiresFlag = "recipe_gaiwan" },
        };

        public static bool IsUnlocked(KitchenRecipe r)
            => r != null && (string.IsNullOrEmpty(r.requiresFlag) || InventoryManager.HasFlag(r.requiresFlag));

        /// <summary>8 心事件奖励：解锁某道灶台菜，返回中文菜名。</summary>
        public static bool Learn(string recipeKey)
        {
            foreach (var r in Recipes)
            {
                if (r.id != recipeKey) continue;
                InventoryManager.SetFlag(string.IsNullOrEmpty(r.requiresFlag) ? "recipe_" + r.id : r.requiresFlag);
                return true;
            }
            return false;
        }

        /// <summary>已解锁的菜谱数。</summary>
        public static int UnlockedCount()
        {
            int n = 0;
            foreach (var r in Recipes) if (IsUnlocked(r)) n++;
            return n;
        }

        public static KitchenRecipe RecipeFor(string dishId)
        {
            string bid = ItemDatabase.BaseId(dishId);
            foreach (var r in Recipes) if (r.outId == bid) return r;
            return null;
        }

        /// <summary>该料理对应的增益 id（空 = 无增益）。</summary>
        public static string BuffOf(string itemId)
        {
            var r = RecipeFor(itemId);
            return r != null ? r.buffId : "";
        }

        public static bool HasIngredients(KitchenRecipe r)
        {
            for (int i = 0; i < r.inputs.Length; i++)
                if (InventoryManager.CountOf(r.inputs[i]) < r.counts[i]) return false;
            return true;
        }

        public static bool TryCook(KitchenRecipe r, out string msg)
        {
            msg = "";
            if (r == null) return false;
            if (!IsUnlocked(r)) { msg = "还没学会这道菜的做法。"; return false; }
            var def = ItemDatabase.Find(r.outId);
            if (def == null) return false;
            int portions = 1;
            if (InventoryManager.HasFlag("home_kitchen2"))
            {
                bool doubleOk = InventoryManager.CanAdd(r.outId, 2);
                for (int i = 0; i < r.inputs.Length && doubleOk; i++)
                    if (InventoryManager.CountOf(r.inputs[i]) < r.counts[i] * 2) doubleOk = false;
                if (doubleOk) portions = 2;
            }
            for (int i = 0; i < r.inputs.Length; i++)
                if (InventoryManager.CountOf(r.inputs[i]) < r.counts[i])
                {
                    msg = "食材不足：" + ItemDatabase.FullName(r.inputs[i]) + " " + InventoryManager.CountOf(r.inputs[i]) + "/" + r.counts[i];
                    return false;
                }
            if (!InventoryManager.CanAdd(r.outId, portions))
            {
                msg = "背包已满，放不下做好的菜。";
                return false;
            }
            for (int i = 0; i < r.inputs.Length; i++) InventoryManager.Remove(r.inputs[i], r.counts[i] * portions);
            InventoryManager.TryAdd(r.outId, portions);
            AudioService.PlaySfx("sfx_cook");
            msg = (portions == 2 ? "大灶一次做出两份 " : "做好了一份 ") + def.name + "。" + (string.IsNullOrEmpty(r.buffDesc) ? "" : "食用后获得：" + r.buffDesc + "。");
            return true;
        }

        /// <summary>食材名与「拥有/需要」列表文本。</summary>
        public static string IngredientText(KitchenRecipe r, out bool enough)
        {
            enough = true;
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < r.inputs.Length; i++)
            {
                if (i > 0) sb.Append("　+　");
                int have = InventoryManager.CountOf(r.inputs[i]);
                if (have < r.counts[i]) enough = false;
                sb.Append(ItemDatabase.DisplayName(r.inputs[i])).Append(" ").Append(have).Append("/").Append(r.counts[i]);
            }
            return sb.ToString();
        }
    }
}
