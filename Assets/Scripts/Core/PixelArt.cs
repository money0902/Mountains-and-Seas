using System.Collections.Generic;
using UnityEngine;

namespace Shanhai
{
    /// <summary>
    /// 像素素材统一入口。所有图片都放在 Assets/Resources/Art 下，运行时按路径读取并缓存。
    /// 路径约定：
    ///   Pixel/Player/body_g{性别}_s{肤色}_{方向}_{帧}
    ///   Pixel/Player/outfit_g{性别}_c{衣色}_{方向}_{帧}
    ///   Pixel/Player/hair_h{发型}_c{发色}_{方向}
    ///   Pixel/NPC/npc{1-6}_{方向}
    ///   Pixel/Props/{名字}
    ///   Pixel/Ground/village_ground
    ///   UI/{名字}
    /// </summary>
    public static class PixelArt
    {
        public static readonly string[] DirNames = { "down", "up", "side" };
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        public static Sprite Load(string path)
        {
            if (Cache.TryGetValue(path, out var sprite)) return sprite;
            sprite = Resources.Load<Sprite>("Art/" + path);
            if (sprite == null) Debug.LogWarning("[山海经录] 找不到图片: Resources/Art/" + path);
            Cache[path] = sprite;
            return sprite;
        }

        /// <summary>清空缓存（编辑器重新导入美术 / 烘焙场景后调用）。</summary>
        public static void ClearCache() => Cache.Clear();

        public static Sprite Body(int gender, int skin, int dir, int frame)
            => Load($"Pixel/Player/body_g{gender}_s{skin}_{DirNames[dir]}_{frame}");

        public static Sprite Outfit(int gender, int color, int dir, int frame)
            => Load($"Pixel/Player/outfit_g{gender}_c{color}_{DirNames[dir]}_{frame}");

        public static Sprite Hair(int style, int color, int dir)
            => Load($"Pixel/Player/hair_h{style}_c{color}_{DirNames[dir]}");

        public static Sprite Npc(int index, int dir)
            => Load($"Pixel/NPC/npc{index + 1}_{DirNames[dir]}");

        public static Sprite Prop(string name) => Load("Pixel/Props/" + name);

        public static Sprite Ground(string name) => Load("Pixel/Ground/" + name);

        public static Sprite UI(string name) => Load("UI/" + name);

        public static Sprite Hud(string name) => Load("UI/" + name);

        /// <summary>物品图标：Resources/Art/Items/&lt;id&gt;.png。</summary>
        public static Sprite Item(string id) => string.IsNullOrEmpty(id) ? null : Load("Items/" + ItemDatabase.BaseId(id));

        /// <summary>动漫立绘（npc1~npc6），仅用于剧情对话。</summary>
        public static Sprite Portrait(int npcIndex) => Load("Portraits/npc" + (npcIndex + 1));

        /// <summary>15 位村民的动漫立绘（Portraits/villager0~14）；缺失时回退到像素小人。</summary>
        public static Sprite VillagerPortrait(int villagerIndex)
        {
            string path = "Portraits/villager" + villagerIndex;
            if (Cache.TryGetValue(path, out var cached)) return cached != null ? cached : Npc(villagerIndex, 0);
            var sprite = Resources.Load<Sprite>("Art/" + path);
            if (sprite == null) { Cache[path] = null; return Npc(villagerIndex, 0); }
            Cache[path] = sprite;
            return sprite;
        }

        public static readonly string[] Expressions = { "neutral", "smile", "angry", "sad", "shy", "surprise" };

        /// <summary>带表情差分立绘：优先 Portraits/villagerN_expr、Portraits/npc{N+1}_expr，均缺失时回退基础立绘。</summary>
        public static Sprite VillagerPortrait(int villagerIndex, string expr)
        {
            if (string.IsNullOrEmpty(expr) || expr == "neutral") return VillagerPortrait(villagerIndex);
            string[] paths = { "Portraits/villager" + villagerIndex + "_" + expr, "Portraits/npc" + (villagerIndex + 1) + "_" + expr };
            for (int i = 0; i < paths.Length; i++)
            {
                if (Cache.TryGetValue(paths[i], out var cached))
                {
                    if (cached != null) return cached;
                    continue;
                }
                var sp = Resources.Load<Sprite>("Art/" + paths[i]);
                Cache[paths[i]] = sp;
                if (sp != null) return sp;
            }
            return VillagerPortrait(villagerIndex);
        }
    }
}
