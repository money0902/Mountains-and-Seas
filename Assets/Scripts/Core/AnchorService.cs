using UnityEngine;

namespace Shanhai
{
    public class AnchorDef
    {
        public string mapId, scene, mapTitle, name, keeper;
        public Vector2 pos;          // 锚点（引路人）所在坐标
        public Vector2 arrivePos;    // 传送抵达后玩家站立的位置
        public int npcIndex;         // 引路人像素小人造型
    }

    /// <summary>
    /// 驿站锚点：每张地图一个，由一位引路人守着。
    /// 与引路人对话可付费前往已到过的其他锚点（每次 5 文；Cost 预留按距离加价的扩展口，最低 5 文）。
    /// 场景里生成锚点 NPC 与抵达落点、手札地图显示锚点都读这张表。
    /// </summary>
    public static class AnchorService
    {
        public const int BaseCost = 5;

        public static readonly AnchorDef[] All =
        {
            new AnchorDef { mapId = "village", scene = "Village", mapTitle = "招摇村", name = "招摇驿", keeper = "阿福", npcIndex = 1,
                pos = new Vector2(-2.0f, -4.2f), arrivePos = new Vector2(-2.0f, -5.4f) },
            new AnchorDef { mapId = "farm", scene = "Farm", mapTitle = "归庐农场", name = "归庐驿", keeper = "阿桥", npcIndex = 3,
                pos = new Vector2(-34f, 12.2f), arrivePos = new Vector2(-34f, 11.0f) },
            new AnchorDef { mapId = "forest", scene = "Forest", mapTitle = "青丘林", name = "青丘驿", keeper = "阿鹿", npcIndex = 4,
                pos = new Vector2(-38.8f, -11.6f), arrivePos = new Vector2(-38.8f, -12.8f) },
            new AnchorDef { mapId = "city", scene = "City", mapTitle = "临川市", name = "临川驿", keeper = "老周", npcIndex = 2,
                pos = new Vector2(-47f, -2.6f), arrivePos = new Vector2(-47f, -3.8f) },
            new AnchorDef { mapId = "lili", scene = "Lili", mapTitle = "丽麂水泽", name = "丽麂驿", keeper = "阿泽", npcIndex = 6,
                pos = new Vector2(-30f, -14f), arrivePos = new Vector2(-30f, -15.2f) },
            new AnchorDef { mapId = "tangting", scene = "Tangting", mapTitle = "堂庭山道", name = "堂庭驿", keeper = "阿岩", npcIndex = 8,
                pos = new Vector2(2.2f, -20f), arrivePos = new Vector2(2.2f, -21.2f) },
        };

        public static AnchorDef Find(string mapId)
        {
            if (string.IsNullOrEmpty(mapId)) return null;
            for (int i = 0; i < All.Length; i++) if (All[i].mapId == mapId) return All[i];
            return null;
        }

        /// <summary>是否到过该地图（进过图即有 visited_ 标记）。</summary>
        public static bool Unlocked(string mapId)
        {
            if (string.IsNullOrEmpty(mapId)) return false;
            return InventoryManager.HasFlag("visited_" + mapId);
        }

        /// <summary>两驿之间的传送费用：暂定 5 文；以后要按远近加价改这里，保证不低于 BaseCost。</summary>
        public static int Cost(string fromMapId, string toMapId)
        {
            return BaseCost;
        }

        public static bool CanTeleport(string fromMapId, string toMapId, out string reason)
        {
            reason = "";
            var to = Find(toMapId);
            if (to == null) { reason = "没有这个驿站。"; return false; }
            if (fromMapId == toMapId) { reason = "你已经在" + to.name + "了。"; return false; }
            if (!Unlocked(toMapId)) { reason = "还没到过" + to.mapTitle + "，无法传送到" + to.name + "。"; return false; }
            int cost = Cost(fromMapId, toMapId);
            if (PlayerStats.Coins < cost) { reason = "铜钱不足（传送需要 " + cost + " 文，现有 " + PlayerStats.Coins + " 文）。"; return false; }
            return true;
        }
    }
}
