using System;
using UnityEngine;

namespace Shanhai
{
    /// <summary>
    /// 玩家数值（常驻）：铜钱、体力、气血、工具等级。数据存于 GameStateManager（存档 v5）。
    /// 体力：上限 100；斧 / 镐 / 锄 / 水壶每次 2 点，镰刀每次 1 点；吃东西恢复；归庐休息回满。
    /// 气血：独立的战斗血条（100），战斗中敌方每回合攻击扣气血，归零即败；带伤下场，归庐休息或食物回复。
    /// 工具等级：0 木 / 1 铜 / 2 铁 / 3 玉，每击伤害 1 / 2 / 4 / 6。
    /// </summary>
    public static class PlayerStats
    {
        public static readonly int[] ToolDamageByTier = { 1, 2, 4, 6 };
        public static readonly string[] TierNames = { "木", "铜", "铁", "玉" };

        public static event Action OnChanged;

        public static void RaiseChanged() => OnChanged?.Invoke();

        static GameStateManager State => GameStateManager.EnsureInstance();

        public static int Coins
        {
            get => State.coins;
            set { State.coins = Mathf.Max(0, value); OnChanged?.Invoke(); }
        }

        public static int Energy
        {
            get => State.energy;
            set { State.energy = Mathf.Clamp(value, 0, MaxEnergy); OnChanged?.Invoke(); }
        }

        public static int MaxEnergy => (State.maxEnergy > 0 ? State.maxEnergy : 100) + FoodBuffService.MaxEnergyBonus;

        /// <summary>气血（战斗血条，独立于体力，跨战斗保留）。</summary>
        public static int Hp
        {
            get => State.hp;
            set { State.hp = Mathf.Clamp(value, 0, MaxHp); OnChanged?.Invoke(); }
        }

        public static int MaxHp => State.maxHp > 0 ? State.maxHp : 100;

        public static void RestoreHp(int amount)
        {
            if (amount <= 0) return;
            State.hp = Mathf.Clamp(State.hp + amount, 0, MaxHp);
            OnChanged?.Invoke();
        }

        /// <summary>已食用、将在下一场战斗生效的经文特品增益（不叠加，同种刷新）。</summary>
        public static string[] PendingBuffs => State.pendingBuffs ?? new string[0];

        public static bool HasPendingBuff(string id)
        {
            var arr = State.pendingBuffs;
            if (arr == null || string.IsNullOrEmpty(id)) return false;
            for (int i = 0; i < arr.Length; i++) if (arr[i] == id) return true;
            return false;
        }

        public static void AddPendingBuff(string id)
        {
            if (!BeastService.IsPendingBuff(id)) return;
            if (HasPendingBuff(id)) return;
            var arr = State.pendingBuffs ?? new string[0];
            var nf = new string[arr.Length + 1];
            arr.CopyTo(nf, 0);
            nf[arr.Length] = id;
            State.pendingBuffs = nf;
            OnChanged?.Invoke();
        }

        public static void ClearPendingBuffs()
        {
            if (State.pendingBuffs == null || State.pendingBuffs.Length == 0) return;
            State.pendingBuffs = new string[0];
            OnChanged?.Invoke();
        }

        public static int BackpackSlots => State.backpackSlots;

        /// <summary>当日账本（每日小结用）：收入、支出、好感增加、好感减少。</summary>
        public static int DayIncome { get; private set; }
        public static int DaySpend { get; private set; }
        public static int DayAffUp { get; private set; }
        public static int DayAffDown { get; private set; }

        public static void ResetDayLedger()
        {
            DayIncome = 0; DaySpend = 0; DayAffUp = 0; DayAffDown = 0;
        }

        public static void NoteAffinity(int delta)
        {
            if (delta > 0) DayAffUp += delta;
            else if (delta < 0) DayAffDown += -delta;
        }

        public static bool SpendCoins(int amount)
        {
            if (amount < 0) return false;
            if (State.coins < amount) return false;
            State.coins -= amount;
            DaySpend += amount;
            OnChanged?.Invoke();
            return true;
        }

        public static void AddCoins(int amount)
        {
            if (amount > 0) DayIncome += amount;
            State.coins = Mathf.Max(0, State.coins + amount);
            OnChanged?.Invoke();
        }

        /// <summary>工具一次挥击的体力消耗：镰刀 1 点，斧 / 镐 / 锄 / 水壶 2 点；「轻身」增益再 -1（至少 1）。</summary>
        public static int EnergyCost(ToolKind kind)
        {
            int baseCost = kind == ToolKind.Scythe ? 1 : 2;
            return Mathf.Max(1, baseCost - FoodBuffService.EnergyCostReduce);
        }

        public static bool SpendEnergy(int cost)
        {
            if (State.energy < cost) return false;
            State.energy -= cost;
            OnChanged?.Invoke();
            return true;
        }

        public static void RestoreEnergy(int amount)
        {
            State.energy = Mathf.Clamp(State.energy + amount, 0, MaxEnergy);
            OnChanged?.Invoke();
        }

        /// <summary>食物 / 还神散：气血与体力一并回满。</summary>
        public static void FullRestore()
        {
            State.energy = MaxEnergy;
            State.hp = MaxHp;
            OnChanged?.Invoke();
        }

        public static int ToolTier(ToolKind kind)
        {
            switch (kind)
            {
                case ToolKind.Axe: return Mathf.Clamp(State.axeTier, 0, 3);
                case ToolKind.Pick: return Mathf.Clamp(State.pickTier, 0, 3);
            }
            return 0;
        }

        public static void SetToolTier(ToolKind kind, int tier)
        {
            tier = Mathf.Clamp(tier, 0, 3);
            if (kind == ToolKind.Axe) State.axeTier = tier;
            else if (kind == ToolKind.Pick) State.pickTier = tier;
            OnChanged?.Invoke();
        }

        public static int ToolDamage(ToolKind kind)
        {
            if (kind == ToolKind.Scythe) return 1;
            return ToolDamageByTier[ToolTier(kind)] + FoodBuffService.ToolDamageBonus;
        }

        public static string ToolName(ToolKind kind)
        {
            string tier = TierNames[ToolTier(kind)];
            switch (kind)
            {
                case ToolKind.Axe: return tier + "斧";
                case ToolKind.Pick: return tier + "镐";
                case ToolKind.Scythe: return "镰刀";
                case ToolKind.Hoe: return "锄头";
                case ToolKind.Can: return "水壶";
                case ToolKind.Rod: return "鱼竿";
            }
            return "工具";
        }

        /// <summary>升一级工具所需铜钱（2000 / 5000 / 10000）与材料（按 当前等级 → 下一级）。</summary>
        public static int UpgradeCost(int currentTier)
        {
            switch (currentTier)
            {
                case 0: return 2000;
                case 1: return 5000;
                case 2: return 10000;
            }
            return 0;
        }

        /// <summary>升级材料：tier 0→1 赤铜锭×5；1→2 玄铁锭×5；2→3 白玉锭×3 + 五色玉英×1。</summary>
        public static void GetUpgradeMaterials(int currentTier, out string matA, out int countA, out string matB, out int countB)
        {
            matB = null; countB = 0;
            switch (currentTier)
            {
                case 0: matA = "MIN_COPPER_BAR"; countA = 5; break;
                case 1: matA = "MIN_IRON_BAR"; countA = 5; break;
                default: matA = "MIN_JADE_BAR"; countA = 3; matB = "MIN_FIVE_JADE"; countB = 1; break;
            }
        }

        /// <summary>回到归庐休息：气血与体力回满、休息次数 +1。</summary>
        public static void Rest()
        {
            State.restCount++;
            if (InventoryManager.HasFlag("home_bed") && !InventoryManager.HasFlag("home_bed_bonus"))
            {
                State.maxEnergy = (State.maxEnergy > 0 ? State.maxEnergy : 100) + 10;
                InventoryManager.SetFlag("home_bed_bonus");
            }
            State.energy = MaxEnergy;
            State.hp = MaxHp;
            OnChanged?.Invoke();
        }
    }
}
