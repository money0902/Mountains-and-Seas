using UnityEngine;

namespace Shanhai
{
    public class WeaponDef
    {
        public string id, name, desc;
        public int damage;
    }

    /// <summary>
    /// 武器表：矿洞里自由挥动攻击小怪，伤害只看手里拿的是哪把武器。
    /// 武器可向临川铁匠铺购买，也能在矿洞宝箱里开出来；攻击力最高的一把决定提示。
    /// </summary>
    public static class WeaponService
    {
        public static readonly WeaponDef[] All =
        {
            new WeaponDef { id = "WEAPON_SWORD", name = "桃木剑", damage = 4, desc = "辟邪的桃木剑，轻巧顺手。挥击伤害 4。" },
            new WeaponDef { id = "WEAPON_COPPER_SWORD", name = "赤铜剑", damage = 7, desc = "赤铜锻打的短剑，刃口泛着暖光。挥击伤害 7。" },
            new WeaponDef { id = "WEAPON_IRON_SWORD", name = "玄铁剑", damage = 11, desc = "玄铁沉剑，砍矿傀也不卷刃。挥击伤害 11。" },
            new WeaponDef { id = "WEAPON_JADE_SWORD", name = "白玉剑", damage = 16, desc = "白玉为锋，剑身映着矿灯的光。挥击伤害 16。" },
        };

        public static WeaponDef Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            string bid = ItemDatabase.BaseId(id);
            for (int i = 0; i < All.Length; i++) if (All[i].id == bid) return All[i];
            return null;
        }

        public static bool IsWeaponId(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            var def = ItemDatabase.Find(id);
            return def != null && def.category == ItemCategory.Weapon;
        }

        public static int DamageOf(string id)
        {
            var w = Find(id);
            if (w != null) return w.damage;
            return IsWeaponId(id) ? 3 : 1;
        }

        /// <summary>背包里攻击力最高的一把武器（没有则返回 null）。</summary>
        public static WeaponDef BestOwned()
        {
            WeaponDef best = null;
            float bestDmg = 0f;
            for (int i = 0; i < All.Length; i++)
            {
                var w = All[i];
                if (InventoryManager.CountOf(w.id) > 0 && w.damage > bestDmg)
                {
                    best = w;
                    bestDmg = w.damage;
                }
            }
            return best;
        }

        /// <summary>按宝箱层数抽一把武器：浅层桃木/赤铜，中层赤铜/玄铁，深层玄铁/白玉。</summary>
        public static string RollChestWeapon(int depth)
        {
            float r = Random.value;
            if (depth <= 5) return r < 0.7f ? "WEAPON_SWORD" : "WEAPON_COPPER_SWORD";
            if (depth <= 10) return r < 0.5f ? "WEAPON_COPPER_SWORD" : "WEAPON_IRON_SWORD";
            return r < 0.55f ? "WEAPON_IRON_SWORD" : "WEAPON_JADE_SWORD";
        }
    }
}
