using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>系统字体统一入口（雅黑 / 楷体），按需创建一次，全局复用。</summary>
    public static class AppFonts
    {
        static Font uiFont;
        static Font storyFont;

        public static Font UI
        {
            get
            {
                if (uiFont == null)
                    uiFont = Create(new[] { "Microsoft YaHei", "微软雅黑", "SimHei", "黑体", "PingFang SC", "Noto Sans CJK SC", "Arial" }, 32);
                return uiFont;
            }
        }

        public static Font Story
        {
            get
            {
                if (storyFont == null)
                    storyFont = Create(new[] { "KaiTi", "楷体", "STKaiti", "华文楷体", "SimSun", "宋体", "Microsoft YaHei", "Arial" }, 36);
                return storyFont;
            }
        }

        public static Font Create(string[] names, int size)
        {
            Font font = null;
            try
            {
                font = Font.CreateDynamicFontFromOSFont(names, size);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[山海经录] 创建系统字体失败: " + e.Message);
            }
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    /// <summary>运行时把场景里所有 Text 的字体按 FontMarker 换成系统字体（中文才能正常显示）。</summary>
    public static class FontResolver
    {
        public static void Apply(Transform root, Font uiFont, Font storyFont)
        {
            if (root == null) return;
            foreach (var t in root.GetComponentsInChildren<Text>(true))
                Assign(t, uiFont, storyFont);
        }

        public static void ApplyScene(Font uiFont, Font storyFont)
        {
            foreach (var t in Object.FindObjectsOfType<Text>(true))
                Assign(t, uiFont, storyFont);
        }

        static void Assign(Text t, Font uiFont, Font storyFont)
        {
            if (t == null) return;
            var m = t.GetComponent<FontMarker>();
            t.font = (m != null && m.story) ? storyFont : uiFont;
        }
    }
}
