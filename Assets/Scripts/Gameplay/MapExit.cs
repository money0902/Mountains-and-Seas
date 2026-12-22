using UnityEngine;

namespace Shanhai
{
    /// <summary>跨场景传递的临时信息（从哪张地图、哪个出口切换过来）。</summary>
    public static class MapSession
    {
        /// <summary>下一张地图要使用的出生点 id（对应地图里 SpawnPoints 下 Spawn_xxx 的名字）。</summary>
        public static string PendingSpawnId;

        public static string ConsumeSpawnId()
        {
            string id = PendingSpawnId;
            PendingSpawnId = null;
            return id;
        }
    }

    /// <summary>
    /// 地图出口 / 门口触发区：挂在带 BoxCollider2D（Is Trigger）的物体上。
    /// 普通出口：玩家走进去 → 黑屏 1 秒 → 加载 targetScene，并在新地图的 targetSpawnId 出生点出现。
    /// sameSceneRoom = true：同场景房间的门，走进去 → 淡黑 0.22 秒 → 回到街面 / 前院的对应出生点。
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class MapExit : MonoBehaviour
    {
        [Tooltip("要切换到的场景名（必须在 Build Settings 里）")]
        public string targetScene = "Forest";
        [Tooltip("新地图里的出生点 id（对应 SpawnPoints 下的 Spawn_<id>）")]
        public string targetSpawnId = "FromVillage";
        [Tooltip("黑屏时显示的文字，可留空")]
        public string caption = "";
        [Tooltip("勾选 = 同场景房间的门：回到 room.outdoorSpawnId 对应的出生点，不加载新场景")]
        public bool sameSceneRoom = false;

        void Reset()
        {
            var col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null) return;
            if (other.GetComponentInParent<PlayerController>() == null) return;
            var map = MapController.Instance;
            if (map == null) return;
            if (sameSceneRoom) map.RequestRoomExit();
            else map.RequestTransition(this);
        }

        void OnDrawGizmos()
        {
            var box = GetComponent<BoxCollider2D>();
            if (box == null) return;
            Gizmos.color = sameSceneRoom ? new Color(0.3f, 0.7f, 0.9f, 0.35f) : new Color(0.9f, 0.3f, 0.2f, 0.35f);
            Gizmos.DrawCube(transform.position + (Vector3)box.offset, box.size);
        }
    }
}
