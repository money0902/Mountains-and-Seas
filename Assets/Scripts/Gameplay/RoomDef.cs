using UnityEngine;

namespace Shanhai
{
    /// <summary>
    /// 同场景「偏移区房间」：22×13 的室内（归庐室内 + 6 间店铺）与城市 / 农场同属一个 Scene，
    /// 放在地面外的偏移区（城市 (300,0) 起，每间间隔 40；农场 (300,0)）。
    /// 进入房间时 MapController 把相机与玩家边界切换到本房间范围，不额外 LoadScene。
    /// </summary>
    public class RoomDef : MonoBehaviour
    {
        [Header("房间信息")]
        public string id = "room";
        public string title = "房间";
        public Vector2 center = Vector2.zero;
        public Vector2 size = new Vector2(22f, 13f);

        [Header("进出")]
        [Tooltip("玩家进入房间后的落点（世界坐标）")]
        public Vector2 entryPos = Vector2.zero;
        [Tooltip("离开房间时回到的室外出生点 id（对应 SpawnPoints/Spawn_<id>）")]
        public string outdoorSpawnId = "FromRoom";

        [Header("相机")]
        [Tooltip("室内相机正交尺寸（6 时可看到整间 22×13 的室内）")]
        public float orthoSize = 6f;

        [Header("店铺（可选）")]
        public bool isShop = false;
        public string shopId = "";

        public Vector2 CamMin => new Vector2(center.x - size.x * 0.5f, center.y - size.y * 0.5f);
        public Vector2 CamMax => new Vector2(center.x + size.x * 0.5f, center.y + size.y * 0.5f);
        public Vector2 PlayerMin => new Vector2(center.x - size.x * 0.5f + 0.85f, center.y - size.y * 0.5f + 1.05f);
        public Vector2 PlayerMax => new Vector2(center.x + size.x * 0.5f - 0.85f, center.y + size.y * 0.5f - 1.05f);
    }
}
