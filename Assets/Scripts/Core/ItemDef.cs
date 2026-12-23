using System;

namespace Shanhai
{
    public enum ItemCategory
    {
        Tool, Weapon, Material, Mineral, Forage, Seed, Crop, Fish, Consumable, Dish, Curio, Quest
    }

    public enum ItemPhase
    {
        Current, Farming, Fishing, Kitchen, Combat, SideQuest
    }

    /// <summary>
    /// 物品定义：数据全部在 Assets/Resources/Data/ItemDatabase.asset 里（可在 Inspector 直接改）。
    /// id 同时是图标文件名：Resources/Art/Items/&lt;id&gt;.png。
    /// </summary>
    [Serializable]
    public class ItemDef
    {
        public string id;
        public string name;
        public ItemCategory category;
        public int price;                       // 收购基价（文）；0 = 不可交易
        public int maxStack = 999;              // 单格堆叠上限
        public bool canBringOut = true;         // 能否从书中带回现实
        public string sellTags = "";            // 收购方：shopId:系数，用逗号分隔，如 "woodshop:1.0,curio:1.0"
        public bool usable;                     // 是否可食用 / 使用
        public int energyRestore;               // 食用恢复体力（≤0 表示回满）
        public bool fullRestore;
        public ItemPhase phase = ItemPhase.Current;
        public string desc = "";
        public string shanhaiSource = "";       // 山海经出处：如 "《南山经》· 招摇之山"
        public string shanhaiQuote = "";        // 原文引文

        public bool IsTool => category == ItemCategory.Tool || category == ItemCategory.Weapon;
        public bool IsWeapon => category == ItemCategory.Weapon;
        public bool IsQuest => category == ItemCategory.Quest;
        public bool CanSell => !IsTool && !IsQuest && price > 0 && !string.IsNullOrEmpty(sellTags);
        public bool HasShanhaiSource => !string.IsNullOrEmpty(shanhaiSource);

        public string CategoryName
        {
            get
            {
                switch (category)
                {
                    case ItemCategory.Tool: return "工具";
                    case ItemCategory.Weapon: return "武器";
                    case ItemCategory.Material: return "材料";
                    case ItemCategory.Mineral: return "矿物";
                    case ItemCategory.Forage: return "采集物";
                    case ItemCategory.Seed: return "种子";
                    case ItemCategory.Crop: return "作物";
                    case ItemCategory.Fish: return "渔获";
                    case ItemCategory.Consumable: return "消耗品";
                    case ItemCategory.Dish: return "料理";
                    case ItemCategory.Curio: return "古物奇珍";
                    case ItemCategory.Quest: return "任务物品";
                }
                return "物品";
            }
        }
    }

    public enum ToolKind { Axe, Pick, Scythe, Hoe, Can, Rod }
}
