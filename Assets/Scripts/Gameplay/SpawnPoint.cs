using UnityEngine;

namespace Shanhai
{
    /// <summary>地图里的出生点。物体名以 Spawn_ 开头，id 填 MapExit.targetSpawnId 对应的值。</summary>
    public class SpawnPoint : MonoBehaviour
    {
        public string id = "Default";
    }
}
