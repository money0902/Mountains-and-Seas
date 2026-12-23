using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shanhai
{
    /// <summary>
    /// 交易逻辑（纯静态）：买卖、背包扩容、工具升级、熔炼、切开玉璞、博古斋回流柜、食物使用。
    /// 所有数据仍写在 GameStateManager / InventoryManager / PlayerStats 里，失败时返回 false 并给出中文提示。
    /// </summary>
    public static class ShopService
    {
        public class SmeltRecipe
        {
            public string outId;
            public string outName;
            public string[] inputs;
            public int[] counts;
            public int fee;
        }

        /// <summary>表 22 熔炼配方。</summary>
        public static readonly SmeltRecipe[] SmeltRecipes =
        {
            new SmeltRecipe { outId = "MIN_COPPER_BAR", outName = "赤铜锭", inputs = new[] { "MIN_COPPER" }, counts = new[] { 5 }, fee = 30 },
            new SmeltRecipe { outId = "MIN_IRON_BAR", outName = "玄铁锭", inputs = new[] { "MIN_IRON" }, counts = new[] { 5 }, fee = 60 },
            new SmeltRecipe { outId = "MIN_JADE_BAR", outName = "白玉锭", inputs = new[] { "MIN_WHITE_JADE", "MIN_QUARTZ" }, counts = new[] { 3, 5 }, fee = 150 },
        };

        const int CrackGeodeFee = 30;

        static readonly string[] CurioArtifactPool =
        {
            "CURI_PAGE", "CURI_XUN", "CURI_DING", "CURI_JIA", "CURI_BI", "CURI_RUB", "CURI_CHESS",
            "CURI_DRUM", "CURI_BAMBOO", "CURI_ZONG", "CURI_PENDANT", "CURI_TALLY", "CURI_BONE",
            "CURI_BELL", "CURI_MIRROR"
        };

        static GameStateManager State => GameStateManager.EnsureInstance();

        // ------------------------------------------------------------ 每日补货（v0.5）
        /// <summary>种子每日限购 6 包，过夜补满；其它商品（含鱼饵）不限。</summary>
        public static int DailyLimit(string shopId, ShopGoods goods)
        {
            if (goods == null || goods.limitedOne || string.IsNullOrEmpty(goods.itemId)) return 0;
            if (shopId == "grocery" && goods.itemId.StartsWith("SD_")) return 6;
            return 0;
        }

        static string StockPrefix(string itemId) => "shopbuy_" + State.day + "_" + ItemDatabase.BaseId(itemId) + "_";

        public static int BoughtToday(string itemId)
        {
            string prefix = StockPrefix(itemId);
            int n = 0;
            while (InventoryManager.HasFlag(prefix + (n + 1))) n++;
            return n;
        }

        /// <summary>今日剩余可买数量；-1 表示不限量。</summary>
        public static int Remaining(string shopId, ShopGoods goods)
        {
            int limit = DailyLimit(shopId, goods);
            if (limit <= 0) return -1;
            return Mathf.Max(0, limit - BoughtToday(goods.itemId));
        }

        /// <summary>过夜补货：清除今日购买计数（由 MapController 在 day++ 后调用）。</summary>
        public static void OnNewDay()
        {
            State.EnsureDefaults();
            InventoryManager.RemoveFlagWithPrefix("shopbuy_");
        }

        // ------------------------------------------------------------ 收购价
        static bool TagMatches(string tag, string shopId)
        {
            if (string.IsNullOrEmpty(tag) || string.IsNullOrEmpty(shopId)) return false;
            if (tag == shopId) return true;
            if (tag == "woodshop" && shopId == "carpenter") return true;   // 木工坊在物品表里以 woodshop 标记
            return false;
        }

        /// <summary>某店对某件物品的收购单价（不看库存）；不收返回 0。</summary>
        public static int SellPrice(ItemDef def, string shopId)
        {
            if (def == null || !def.CanSell) return 0;
            var tags = def.sellTags.Split(',');
            for (int i = 0; i < tags.Length; i++)
            {
                var part = tags[i].Trim();
                if (part.Length == 0) continue;
                int c = part.IndexOf(':');
                string key = c >= 0 ? part.Substring(0, c) : part;
                float factor = 1f;
                if (c >= 0) float.TryParse(part.Substring(c + 1), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out factor);
                if (!TagMatches(key, shopId)) continue;
                return Mathf.Max(1, Mathf.FloorToInt(def.price * factor + 0.0001f));
            }
            return 0;
        }

        /// <summary>按物品编号（可带品质后缀）算收购价：银星 +25%，金星 +50%（向下取整）。</summary>
        public static int SellPrice(string itemId, string shopId)
        {
            var def = ItemDatabase.Find(itemId);
            int basePrice = SellPrice(def, shopId);
            if (basePrice <= 0) return 0;
            int q = ItemDatabase.QualityOf(itemId);
            if (q == 1) return Mathf.Max(1, Mathf.FloorToInt(basePrice * 1.25f + 0.0001f));
            if (q == 2) return Mathf.Max(1, Mathf.FloorToInt(basePrice * 1.5f + 0.0001f));
            return basePrice;
        }

        /// <summary>该店是否收购此物（用于出售页灰显）。</summary>
        public static bool ShopBuys(string shopId, ItemDef def) => SellPrice(def, shopId) > 0;

        // ------------------------------------------------------------ 购买
        public static bool Buy(ShopDef shop, ShopGoods goods, int count, out string msg)
        {
            msg = "";
            if (shop == null || goods == null) { msg = "没有这件商品。"; return false; }
            var def = ItemDatabase.Find(goods.itemId);
            if (def == null) { msg = "没有这件商品。"; return false; }
            if (count <= 0) { msg = "数量不对。"; return false; }
            if (goods.limitedOne && count > 1) { msg = "这件商品每件限购 1 件。"; return false; }
            if (goods.limitedOne && shop.id == "curio")
            {
                // 回流柜里已卖掉的不再出现
                var stock = State.curioStock;
                bool found = false;
                if (stock != null) for (int i = 0; i < stock.Length; i++) if (stock[i] == goods.itemId) { found = true; break; }
                if (!found) { msg = "已经被人买走了。"; return false; }
            }
            int total = goods.price * count;
            int left = Remaining(shop.id, goods);
            if (left >= 0 && count > left)
            {
                msg = left <= 0 ? "今天的「" + def.name + "」卖完了，明日再来吧。" : "今日只剩 " + left + " 份「" + def.name + "」了。";
                return false;
            }
            if (PlayerStats.Coins < total) { msg = "铜钱不够（还差 " + (total - PlayerStats.Coins) + " 文）。"; return false; }
            if (!InventoryManager.CanAdd(goods.itemId, count)) { msg = "背包已满，放不下了。"; return false; }
            if (!PlayerStats.SpendCoins(total)) { msg = "铜钱不够。"; return false; }
            InventoryManager.TryAdd(goods.itemId, count);
            if (left >= 0)
            {
                int bought = BoughtToday(goods.itemId);
                string prefix = StockPrefix(goods.itemId);
                for (int i = 0; i < count; i++) InventoryManager.SetFlag(prefix + (bought + i + 1));
            }
            if (goods.limitedOne && shop.id == "curio")
            {
                // 回流柜里卖掉的位置留空（数组长度仍为 3），剩下的继续在售，直到下次休息才整柜刷新
                var stock = State.curioStock;
                if (stock != null) for (int i = 0; i < stock.Length; i++) if (stock[i] == goods.itemId) { stock[i] = ""; break; }
            }
            AudioService.PlaySfx("sfx_buy");
            msg = "购入 " + def.name + " ×" + count + "，花费 " + total + " 文。";
            return true;
        }

        // ------------------------------------------------------------ 出售
        public static bool Sell(string shopId, int slotIndex, int count, out string msg)
        {
            msg = "";
            var slot = InventoryManager.GetSlot(slotIndex);
            if (slot == null || string.IsNullOrEmpty(slot.id) || slot.count <= 0) { msg = "这个格子里没有东西。"; return false; }
            var def = ItemDatabase.Find(slot.id);
            if (def == null) { msg = "没有这件物品。"; return false; }
            int price = SellPrice(slot.id, shopId);
            if (price <= 0)
            {
                msg = def.CanSell ? "本店不收" + ItemDatabase.FullName(slot.id) + "。" : ItemDatabase.FullName(slot.id) + " 不能出售。";
                return false;
            }
            if (count <= 0) { msg = "数量不对。"; return false; }
            count = Mathf.Min(count, slot.count);
            InventoryManager.RemoveAt(slotIndex, count);
            int total = price * count;
            PlayerStats.AddCoins(total);
            AudioService.PlaySfx("sfx_coin");
            msg = "卖出 " + ItemDatabase.FullName(slot.id) + " ×" + count + "，得到 " + total + " 文。";
            return true;
        }

        // ------------------------------------------------------------ 背包扩容
        /// <summary>下一次扩容：24→32 格 2000 文；32→40 格 5000 文；已满返回 cost=0。</summary>
        public static void NextBackpackUpgrade(out int from, out int to, out int cost)
        {
            int cur = InventoryManager.Capacity;
            if (cur < 32) { from = cur; to = 32; cost = 2000; }
            else if (cur < 40) { from = cur; to = 40; cost = 5000; }
            else { from = 40; to = 40; cost = 0; }
        }

        public static bool TryUpgradeBackpack(out string msg)
        {
            NextBackpackUpgrade(out int from, out int to, out int cost);
            if (cost <= 0) { msg = "背包已经是最大容量（40 格）了。"; return false; }
            if (!PlayerStats.SpendCoins(cost)) { msg = "铜钱不够（需要 " + cost + " 文）。"; return false; }
            State.backpackSlots = to;
            InventoryManager.RaiseChanged();
            msg = "背包扩容成功：" + from + " → " + to + " 格。";
            return true;
        }

        // ------------------------------------------------------------ 工具升级
        public static bool CanUpgradeTool(ToolKind kind, out string reason, out int cost, out string matA, out int cntA, out string matB, out int cntB)
        {
            reason = ""; cost = 0; matA = null; cntA = 0; matB = null; cntB = 0;
            if (kind != ToolKind.Axe && kind != ToolKind.Pick) { reason = "这把工具不能升级。"; return false; }
            int tier = PlayerStats.ToolTier(kind);
            if (tier >= 3) { reason = "已是最高等级（玉）。"; return false; }
            cost = PlayerStats.UpgradeCost(tier);
            PlayerStats.GetUpgradeMaterials(tier, out matA, out cntA, out matB, out cntB);
            if (PlayerStats.Coins < cost) { reason = "铜钱不够（需要 " + cost + " 文）。"; return false; }
            if (CountOk(matA, cntA, out string miss)) { reason = miss; return false; }
            if (!string.IsNullOrEmpty(matB) && CountOk(matB, cntB, out miss)) { reason = miss; return false; }
            return true;
        }

        static bool CountOk(string id, int need, out string miss)
        {
            miss = "";
            if (string.IsNullOrEmpty(id) || need <= 0) return false;
            int have = InventoryManager.CountOf(id);
            if (have >= need) return false;
            var def = ItemDatabase.Find(id);
            miss = "缺少 " + (def != null ? def.name : id) + "（" + have + "/" + need + "）。";
            return true;
        }

        public static bool TryUpgradeTool(ToolKind kind, out string msg)
        {
            if (!CanUpgradeTool(kind, out string reason, out int cost, out string matA, out int cntA, out string matB, out int cntB))
            {
                msg = reason;
                return false;
            }
            int tier = PlayerStats.ToolTier(kind);
            PlayerStats.SpendCoins(cost);
            InventoryManager.Remove(matA, cntA);
            if (!string.IsNullOrEmpty(matB)) InventoryManager.Remove(matB, cntB);
            PlayerStats.SetToolTier(kind, tier + 1);
            msg = PlayerStats.ToolName(kind) + " 升级成功！每击伤害 " + PlayerStats.ToolDamageByTier[tier] + " → " + PlayerStats.ToolDamageByTier[tier + 1] + "。";
            return true;
        }

        // ------------------------------------------------------------ 熔炼
        public static bool CanSmelt(int index, out string reason)
        {
            reason = "";
            if (index < 0 || index >= SmeltRecipes.Length) { reason = "没有这个配方。"; return false; }
            var r = SmeltRecipes[index];
            for (int i = 0; i < r.inputs.Length; i++)
            {
                int have = InventoryManager.CountOf(r.inputs[i]);
                if (have < r.counts[i])
                {
                    var def = ItemDatabase.Find(r.inputs[i]);
                    reason = "缺少 " + (def != null ? def.name : r.inputs[i]) + "（" + have + "/" + r.counts[i] + "）。";
                    return false;
                }
            }
            if (PlayerStats.Coins < r.fee) { reason = "手工费不够（需要 " + r.fee + " 文）。"; return false; }
            return true;
        }

        public static bool TrySmelt(int index, out string msg)
        {
            if (index < 0 || index >= SmeltRecipes.Length) { msg = "没有这个配方。"; return false; }
            var r = SmeltRecipes[index];
            if (!CanSmelt(index, out msg)) return false;
            // 先扣材料腾位置再检查产物能否入包
            for (int i = 0; i < r.inputs.Length; i++) InventoryManager.Remove(r.inputs[i], r.counts[i]);
            if (!InventoryManager.CanAdd(r.outId, 1))
            {
                for (int i = 0; i < r.inputs.Length; i++) InventoryManager.TryAdd(r.inputs[i], r.counts[i]);
                msg = "背包已满，放不下熔炼产物。";
                return false;
            }
            PlayerStats.SpendCoins(r.fee);
            InventoryManager.TryAdd(r.outId, 1);
            msg = "熔炼成功：" + r.outName + " ×1（手工费 " + r.fee + " 文）。";
            return true;
        }

        // ------------------------------------------------------------ 切开玉璞
        struct GeodeDrop { public string id; public int min, max; public float weight; }

        static readonly GeodeDrop[] GeodeTable =
        {
            new GeodeDrop { id = "MAT_STONE", min = 1, max = 2, weight = 24f },
            new GeodeDrop { id = "MIN_COPPER", min = 1, max = 2, weight = 16f },
            new GeodeDrop { id = "MIN_IRON", min = 1, max = 1, weight = 10f },
            new GeodeDrop { id = "MIN_QUARTZ", min = 1, max = 2, weight = 10f },
            new GeodeDrop { id = "MIN_CINNABAR", min = 1, max = 1, weight = 8f },
            new GeodeDrop { id = "MIN_AZURITE", min = 1, max = 1, weight = 8f },
            new GeodeDrop { id = "MIN_MICA", min = 1, max = 1, weight = 6f },
            new GeodeDrop { id = "MIN_CHALCEDONY", min = 1, max = 1, weight = 5f },
            new GeodeDrop { id = "MIN_GOLD", min = 1, max = 1, weight = 4f },
            new GeodeDrop { id = "MAT_YUGAO", min = 1, max = 1, weight = 2f },
            new GeodeDrop { id = "@ARTIFACT", min = 1, max = 1, weight = 6.2f },
            new GeodeDrop { id = "MIN_FIVE_JADE", min = 1, max = 1, weight = 0.8f },
        };

        public static bool TryCrackGeode(out string msg)
        {
            if (InventoryManager.CountOf("MIN_GEODE") <= 0) { msg = "没有玉璞可以切开。"; return false; }
            if (PlayerStats.Coins < CrackGeodeFee) { msg = "铜钱不够（切开 1 个需要 " + CrackGeodeFee + " 文）。"; return false; }
            // 抽结果
            float total = 0f;
            for (int i = 0; i < GeodeTable.Length; i++) total += GeodeTable[i].weight;
            float roll = UnityEngine.Random.value * total;
            GeodeDrop pick = GeodeTable[GeodeTable.Length - 1];
            for (int i = 0; i < GeodeTable.Length; i++)
            {
                roll -= GeodeTable[i].weight;
                if (roll <= 0f) { pick = GeodeTable[i]; break; }
            }
            string outId = pick.id;
            if (outId == "@ARTIFACT") outId = CurioArtifactPool[UnityEngine.Random.Range(0, CurioArtifactPool.Length)];
            int cnt = UnityEngine.Random.Range(pick.min, pick.max + 1);

            // 先取出玉璞，再检查能否放下产物，放不下则原样退回
            InventoryManager.Remove("MIN_GEODE", 1);
            if (!InventoryManager.CanAdd(outId, cnt))
            {
                InventoryManager.TryAdd("MIN_GEODE", 1);
                msg = "背包已满，放不下切出来的东西。";
                return false;
            }
            PlayerStats.SpendCoins(CrackGeodeFee);
            InventoryManager.TryAdd(outId, cnt);
            var def = ItemDatabase.Find(outId);
            msg = "玉璞应声而开：" + (def != null ? def.name : outId) + " ×" + cnt + "。";
            return true;
        }

        // ------------------------------------------------------------ 博古斋回流柜
        public static void RefreshCurioStock(bool force = false)
        {
            var st = State;
            var stock = st.curioStock;
            bool valid = stock != null && stock.Length == 3;
            if (valid) for (int i = 0; i < stock.Length; i++)
            {
                if (string.IsNullOrEmpty(stock[i])) continue;   // 已售出的位置
                if (ItemDatabase.Find(stock[i]) == null) { valid = false; break; }
            }
            if (!force && valid) return;
            // 休息次数作为种子的一部分，保证同一轮存档刷新结果可复现
            var rnd = new System.Random(unchecked(20261222 + st.restCount * 7919 + (int)(Time.realtimeSinceStartup * 1000f)));
            var rolled = ShopCatalog.RollCurioStock(rnd, null);
            var ids = new List<string>();
            foreach (var g in rolled) ids.Add(g.itemId);
            while (ids.Count < 3)
            {
                string cid = CurioArtifactPool[rnd.Next(CurioArtifactPool.Length)];
                if (!ids.Contains(cid)) ids.Add(cid);
            }
            st.curioStock = ids.ToArray();
        }

        public static int CurioPrice(string id)
        {
            foreach (var p in ShopCatalog.CurioPool) if (p.id == id) return p.price;
            var def = ItemDatabase.Find(id);
            return def != null ? Mathf.Max(120, def.price * 2) : 120;
        }

        /// <summary>当前回流柜在售的 3 件商品（按 curioStock 里的顺序，每件限购 1 件）。</summary>
        public static List<ShopGoods> GetCurioGoods()
        {
            RefreshCurioStock(false);
            var list = new List<ShopGoods>();
            var stock = State.curioStock;
            if (stock == null) return list;
            foreach (var id in stock)
            {
                if (string.IsNullOrEmpty(id)) continue;
                if (ItemDatabase.Find(id) == null) continue;
                list.Add(new ShopGoods { itemId = id, price = CurioPrice(id), limitedOne = true });
            }
            return list;
        }

        // ------------------------------------------------------------ 吃东西 / 使用物品
        /// <summary>
        /// 食用：所有食物同时回复气血与体力（按 energyRestore，fullRestore 则两者回满）；
        /// 经文特品只能在此（战斗外）食用——祝余草立即回复，其余特品给「下一场战斗」挂上增益。
        /// </summary>
        public static bool UseItem(int slotIndex, out string msg)
        {
            msg = "";
            var slot = InventoryManager.GetSlot(slotIndex);
            if (slot == null || string.IsNullOrEmpty(slot.id) || slot.count <= 0) { msg = "这个格子里没有东西。"; return false; }
            var def = ItemDatabase.Find(slot.id);
            if (def == null) { msg = "没有这件物品。"; return false; }
            if (!def.usable) { msg = def.name + " 不能直接使用。"; return false; }

            string buffId = BeastService.SpecialtyBuffId(def.id);
            if (def.id == "GREENHOUSE")
            {
                InventoryManager.SetFlag("greenhouse");
                InventoryManager.RemoveAt(slotIndex, 1);
                AudioService.PlaySfx("sfx_craft");
                msg = "温室棚架搭好了！此后青禾农场里的庄稼不受季节限制。";
                return true;
            }
            if (def.id == "BED_UPGRADE")
            {
                InventoryManager.SetFlag("home_bed");
                InventoryManager.RemoveAt(slotIndex, 1);
                AudioService.PlaySfx("sfx_craft");
                msg = "给归庐换上了软榻：此后每次睡醒，体力上限 +10。";
                return true;
            }
            if (def.id == "KITCHEN_UPGRADE")
            {
                InventoryManager.SetFlag("home_kitchen2");
                InventoryManager.RemoveAt(slotIndex, 1);
                AudioService.PlaySfx("sfx_craft");
                msg = "灶台扩容完毕：此后烹饪可一次做两份。";
                return true;
            }
            if (def.fullRestore)
            {
                PlayerStats.FullRestore();
                msg = "服下 " + def.name + "，气血与体力回满。";
            }
            else if (def.id == "CONS_GUARD")
            {
                bool already = PlayerStats.HasPendingBuff("guard");
                PlayerStats.AddPendingBuff("guard");
                msg = "佩上 " + def.name + "：" + (already ? "下一场战斗的护盾已刷新" : "下一场战斗开局生效") + "：" + BeastService.SpecialtyBuffName("guard") + "。";
            }
            else if (BeastService.IsSpecialty(def.id))
            {
                if (def.energyRestore > 0)
                {
                    PlayerStats.RestoreEnergy(def.energyRestore);
                    PlayerStats.RestoreHp(def.energyRestore);
                }
                if (!string.IsNullOrEmpty(buffId))
                {
                    bool already = PlayerStats.HasPendingBuff(buffId);
                    PlayerStats.AddPendingBuff(buffId);
                    msg = "食用 " + def.name + "：" + (def.energyRestore > 0 ? "气血与体力 +" + def.energyRestore + "；" : "")
                        + (already ? "下一场战斗增益已刷新" : "下一场战斗生效") + "：" + BeastService.SpecialtyBuffName(buffId) + "。";
                }
                else
                {
                    msg = "食用 " + def.name + "，气血与体力 +" + def.energyRestore + "。";
                }
            }
            else
            {
                PlayerStats.RestoreEnergy(def.energyRestore);
                PlayerStats.RestoreHp(def.energyRestore);
                msg = "食用 " + ItemDatabase.FullName(slot.id) + "，气血与体力 +" + def.energyRestore + "。";
            }
            // B2 料理增益：吃菜附带半天效果
            string foodBuff = KitchenService.BuffOf(def.id);
            if (!string.IsNullOrEmpty(foodBuff))
            {
                FoodBuffService.Activate(foodBuff);
                msg += " 获得「" + FoodBuffService.NameOf(foodBuff) + "」：" + FoodBuffService.DescOf(foodBuff) + "（约半天）。";
            }
            AudioService.PlaySfx("sfx_eat");
            InventoryManager.RemoveAt(slotIndex, 1);
            return true;
        }
    }
}
