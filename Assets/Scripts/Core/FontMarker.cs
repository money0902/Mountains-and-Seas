using UnityEngine;

namespace Shanhai
{
    /// <summary>
    /// 挂在 Text 上，记录该文字使用界面字体（雅黑）还是剧情字体（楷体）。
    /// 字体本身没法序列化进场景，运行时由 FontResolver 按这个标记统一赋上系统字体。
    /// </summary>
    public class FontMarker : MonoBehaviour
    {
        [Tooltip("勾选 = 使用楷体（剧情字体）；不勾 = 界面字体（雅黑）")]
        public bool story;
    }
}
