using System.Collections.Generic;
using UnityEngine;

namespace Shanhai
{
    /// <summary>
    /// B3 堂庭矿洞：从堂庭山道进入的同场景偏移房间（中心 300,0，22×13），共 15 层。
    /// 每层随机分布矿岩（越深越硬、矿石越稀有），最深层有极低概率挖到五色玉英 / 古物；
    /// 每 5 层为电梯层（解锁后可乘电梯直达）并有 1 个每日宝箱；矿道中游荡着实时小怪（用武器自由挥击，不再回合制）。
    /// 每天重置回第 1 层。镐的品级（木 1 / 铜 2 / 铁 4 / 玉 6）决定几下挖开。
    /// </summary>
    public static class MineManager
    {
        public const int MaxDepth = 15;
        public const int ElevatorStep = 5;
        public const float CenterX = 300f, CenterY = 0f;
        public static readonly Vector2 EntryPos = new Vector2(300f, -4.2f);
        public static readonly Vector2 ElevatorPos = new Vector2(CenterX - 6.6f, 4.6f);
        public static readonly Vector2 ChestPos = new Vector2(CenterX + 6.0f, -4.6f);

        public static int CurrentDepth { get; private set; }
        static GameObject roomGo;
        static RoomDef room;
        static GameObject chestGo;

        /// <summary>已解锁的最高电梯层（0 = 尚未解锁任何电梯）。</summary>
        public static int HighestElevator()
        {
            int best = 0;
            for (int d = ElevatorStep; d < MaxDepth; d += ElevatorStep)
                if (InventoryManager.HasFlag("mine_elev_" + d)) best = d;
            return best;
        }

        public static List<int> UnlockedElevators()
        {
            var list = new List<int>();
            for (int d = ElevatorStep; d < MaxDepth; d += ElevatorStep)
                if (InventoryManager.HasFlag("mine_elev_" + d)) list.Add(d);
            return list;
        }

        public static string ChestFlag(int depth, int day) => "mine_chest_" + depth + "_" + day;

        public static void HideChest()
        {
            if (chestGo != null) chestGo.SetActive(false);
        }

        struct OreDrop { public string id; public int min, max; public float chance; }

        static void EnsureDay()
        {
            var s = GameStateManager.EnsureInstance();
            s.EnsureDefaults();
            if (s.mineDay != s.day) { s.mineDay = s.day; s.mineDepth = 1; }
        }

        public static void OnNewDay()
        {
            var s = GameStateManager.EnsureInstance();
            s.EnsureDefaults();
            s.mineDay = s.day;
            s.mineDepth = 1;
        }

        public static void Clear()
        {
            if (roomGo != null) Object.Destroy(roomGo);
            roomGo = null;
            room = null;
            chestGo = null;
            CurrentDepth = 0;
        }

        static float F(int depth, float w) => w;

        /// <summary>该层的矿石主掉落权重表（@ARTIFACT = 随机古物）。</summary>
        static List<OreDrop> OreTable(int depth)
        {
            var t = new List<OreDrop>();
            void Add(string id, int mn, int mx, float ch) { t.Add(new OreDrop { id = id, min = mn, max = mx, chance = ch }); }
            switch (depth)
            {
                case 1:
                    Add("MIN_COPPER", 1, 2, 46f); Add("MIN_COAL", 1, 2, 24f); Add("MIN_IRON", 1, 1, 12f);
                    Add("MIN_QUARTZ", 1, 1, 8f); Add("MAT_STONE", 1, 2, 10f);
                    break;
                case 2:
                    Add("MIN_COPPER", 1, 2, 30f); Add("MIN_COAL", 1, 2, 20f); Add("MIN_IRON", 1, 2, 22f);
                    Add("MIN_QUARTZ", 1, 1, 13f); Add("MIN_AZURITE", 1, 1, 8f); Add("MIN_GEODE", 1, 1, 7f);
                    break;
                case 3:
                    Add("MIN_IRON", 1, 2, 26f); Add("MIN_COAL", 1, 2, 12f); Add("MIN_COPPER", 1, 2, 10f);
                    Add("MIN_QUARTZ", 1, 1, 14f); Add("MIN_AZURITE", 1, 1, 8f); Add("MIN_MICA", 1, 1, 9f);
                    Add("MIN_GOLD", 1, 1, 7f); Add("MIN_CINNABAR", 1, 1, 6f); Add("MIN_GEODE", 1, 1, 5f);
                    Add("MIN_WHITE_JADE", 1, 1, 3f);
                    break;
                case 4:
                    Add("MIN_IRON", 1, 2, 20f); Add("MIN_QUARTZ", 1, 1, 13f); Add("MIN_MICA", 1, 1, 12f);
                    Add("MIN_GOLD", 1, 1, 13f); Add("MIN_CINNABAR", 1, 1, 10f); Add("MIN_AZURITE", 1, 1, 6f);
                    Add("MIN_GEODE", 1, 1, 10f); Add("MIN_CHALCEDONY", 1, 1, 8f); Add("MIN_WHITE_JADE", 1, 1, 6f);
                    Add("MIN_FIVE_JADE", 1, 1, 1f); Add("@ARTIFACT", 1, 1, 1.2f);
                    break;
                default:
                    bool deep = depth >= 10;
                    Add("MIN_GOLD", 1, 2, deep ? 22f : 18f); Add("MIN_MICA", 1, 1, 12f); Add("MIN_CINNABAR", 1, 1, 10f);
                    Add("MIN_GEODE", 1, 1, 13f); Add("MIN_CHALCEDONY", 1, 1, 10f); Add("MIN_WHITE_JADE", 1, 1, deep ? 16f : 12f);
                    Add("MIN_QUARTZ", 1, 1, 7f); Add("MIN_IRON", 1, 2, 8f); Add("MIN_FIVE_JADE", 1, 1, deep ? 8f : 5f);
                    Add("@ARTIFACT", 1, 1, deep ? 4f : 2.5f);
                    break;
            }
            float total = 0f;
            for (int i = 0; i < t.Count; i++) total += t[i].chance;
            for (int i = 0; i < t.Count; i++)
            {
                var d = t[i];
                d.chance /= total;
                t[i] = d;
            }
            return t;
        }

        static Color OreColor(string id)
        {
            switch (id)
            {
                case "MIN_COPPER": return new Color(0.88f, 0.56f, 0.36f);
                case "MIN_COAL": return new Color(0.36f, 0.35f, 0.38f);
                case "MIN_IRON": return new Color(0.56f, 0.62f, 0.72f);
                case "MIN_QUARTZ": return new Color(0.93f, 0.93f, 0.90f);
                case "MIN_GOLD": return new Color(0.98f, 0.84f, 0.36f);
                case "MIN_AZURITE": return new Color(0.34f, 0.58f, 0.86f);
                case "MIN_MICA": return new Color(0.82f, 0.86f, 0.92f);
                case "MIN_CINNABAR": return new Color(0.86f, 0.32f, 0.26f);
                case "MIN_GEODE": return new Color(0.56f, 0.80f, 0.62f);
                case "MIN_CHALCEDONY": return new Color(0.72f, 0.78f, 0.92f);
                case "MIN_WHITE_JADE": return new Color(0.82f, 0.94f, 0.84f);
                case "MIN_FIVE_JADE": return new Color(0.96f, 0.78f, 0.92f);
                case "@ARTIFACT": return new Color(0.84f, 0.72f, 0.44f);
                default: return new Color(0.62f, 0.60f, 0.56f);
            }
        }

        static Sprite MakeFloorSprite(int depth)
        {
            const int tw = 16, cols = 22, rows = 13;
            int w = cols * tw, h = rows * tw;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            var rng = new System.Random(9001 + depth * 131);
            Color baseC = depth >= 4 ? new Color(0.17f, 0.15f, 0.20f) : depth >= 2 ? new Color(0.20f, 0.18f, 0.19f) : new Color(0.23f, 0.20f, 0.18f);
            Color dark = baseC * 0.72f; dark.a = 1f;
            Color light = baseC * 1.22f; light.a = 1f;
            for (int ty = 0; ty < rows; ty++)
            {
                for (int tx = 0; tx < cols; tx++)
                {
                    float v = (float)rng.NextDouble();
                    Color c = baseC;
                    if (v < 0.12f) c = dark;
                    else if (v > 0.9f) c = light;
                    bool border = (tx == 0 || ty == 0 || tx == cols - 1 || ty == rows - 1);
                    for (int py = 0; py < tw; py++)
                    {
                        for (int px = 0; px < tw; px++)
                        {
                            Color p = c;
                            if (px == 0 || py == 0) p = dark * 0.86f; p.a = 1f;
                            if (border) p = p * 0.7f; p.a = 1f;
                            if ((px + py + tx + ty) % 7 == 0 && (float)rng.NextDouble() < 0.3f) { p = light; p.a = 1f; }
                            if (py == tw - 1 && px % 5 == 0) { p = dark; p.a = 1f; }
                            tex.SetPixel(tx * tw + px, ty * tw + py, p);
                        }
                    }
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
        }

        static void SpawnDecoProp(Transform parent, string name, Vector2 pos, float scale, Color tint)
        {
            var sp = PixelArt.Prop(name);
            if (sp == null) return;
            var go = new GameObject("Deco_" + name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.color = tint;
            sr.sortingOrder = Mathf.RoundToInt(-pos.y * 100f) - 1;
        }

        static GameObject SpawnOre(MapController map, Transform parent, Vector2 pos, int hp, List<OreDrop> table, int salt)
        {
            var rng = new System.Random(salt * 7919 + 13);
            // 主矿
            float main = (float)rng.NextDouble();
            float acc = 0f;
            OreDrop pick = table[table.Count - 1];
            for (int i = 0; i < table.Count; i++)
            {
                acc += table[i].chance;
                if (main <= acc) { pick = table[i]; break; }
            }
            var drops = new List<NodeDrop>();
            string primary = pick.id;
            drops.Add(new NodeDrop { id = primary, min = pick.min, max = pick.max, chance = 1f });
            // 伴生矿：少量铜/煤或石块
            if (primary != "MAT_STONE" && rng.NextDouble() < 0.45)
                drops.Add(new NodeDrop { id = rng.NextDouble() < 0.5 ? "MAT_STONE" : "MIN_COAL", min = 1, max = 1, chance = 1f });
            if (drops.Count == 1 && rng.NextDouble() < 0.5)
                drops.Add(new NodeDrop { id = "MAT_STONE", min = 1, max = 1, chance = 0.6f });

            var go = new GameObject("MineOre");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            float s = 0.9f + (hp - 4f) * 0.035f;
            go.transform.localScale = new Vector3(s, s, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PixelArt.Prop("rock");
            sr.color = OreColor(primary);
            sr.sortingOrder = Mathf.RoundToInt(-pos.y * 100f);
            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.36f;
            col.offset = new Vector2(0f, 0.05f);
            var node = go.AddComponent<ResourceNode>();
            node.kind = NodeKind.Rock;
            node.hp = node.maxHp = hp;
            node.regrowSeconds = 0f;
            node.harvested = false;
            node.drops = drops;
            return go;
        }

        static Interactable MakeMineInteractable(Transform parent, string name, Vector2 pos, InteractKind kind, string prompt)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            var it = go.AddComponent<Interactable>();
            it.kind = kind;
            it.prompt = prompt;
            it.radius = 1.9f;
            return it;
        }

        /// <summary>在堂庭场景里生成第 depth 层矿洞房间，并返回 RoomDef（由 MapController 切换镜头与落点）。</summary>
        public static RoomDef Build(MapController map, int depth)
        {
            Clear();
            depth = Mathf.Clamp(depth, 1, MaxDepth);
            CurrentDepth = depth;
            var s = GameStateManager.EnsureInstance();
            s.EnsureDefaults();
            if (s.mineDay != s.day) { s.mineDay = s.day; s.mineDepth = 1; }
            s.mineDepth = depth;

            roomGo = new GameObject("MineRoom_L" + depth);
            roomGo.transform.SetParent(map.transform, false);
            roomGo.transform.position = new Vector3(CenterX, CenterY, 0f);
            var def = roomGo.AddComponent<RoomDef>();
            def.id = "mine_L" + depth;
            bool elevFloor = depth % ElevatorStep == 0;
            def.title = "堂庭矿洞 · 第 " + depth + " 层" + (depth == MaxDepth ? "（最深处）" : (elevFloor ? "（电梯层）" : ""));
            def.center = new Vector2(CenterX, CenterY);
            def.size = new Vector2(22f, 13f);
            def.entryPos = EntryPos;
            def.outdoorSpawnId = "";
            def.orthoSize = 6f;

            var floorGo = new GameObject("Floor");
            floorGo.transform.SetParent(roomGo.transform, false);
            floorGo.transform.position = new Vector3(CenterX, CenterY, 0f);
            var fsr = floorGo.AddComponent<SpriteRenderer>();
            fsr.sprite = MakeFloorSprite(depth);
            fsr.sortingOrder = -10000;

            // 装饰：洞口灯 / 木箱 / 石块
            SpawnDecoProp(roomGo.transform, "lantern", new Vector2(CenterX - 9.4f, -5.6f), 1f, Color.white);
            SpawnDecoProp(roomGo.transform, "lantern", new Vector2(CenterX + 9.0f, 5.4f), 1f, Color.white);
            SpawnDecoProp(roomGo.transform, "crate", new Vector2(CenterX - 9.6f, -1.0f), 1f, new Color(0.8f, 0.78f, 0.74f));
            SpawnDecoProp(roomGo.transform, "rock", new Vector2(CenterX + 8.8f, -2.6f), 0.8f, new Color(0.55f, 0.52f, 0.5f));
            SpawnDecoProp(roomGo.transform, "rock", new Vector2(CenterX - 2.0f, 5.8f), 0.8f, new Color(0.55f, 0.52f, 0.5f));
            SpawnDecoProp(roomGo.transform, "rock", new Vector2(CenterX + 5.0f, -5.7f), 0.8f, new Color(0.55f, 0.52f, 0.5f));

            // 交互点：出口（左下绳梯）+ 下层绳梯（右上，最深层没有）
            MakeMineInteractable(roomGo.transform, "MineExit", new Vector2(CenterX - 8.6f, -4.6f), InteractKind.MineExit, "攀绳梯离开矿洞 · 返回堂庭山道");
            if (depth < MaxDepth)
                MakeMineInteractable(roomGo.transform, "MineLadderDown", new Vector2(CenterX + 8.6f, 4.6f), InteractKind.MineLadder, "沿绳梯下到第 " + (depth + 1) + " 层");

            // 电梯：每下到 5 的倍数层即解锁该层电梯，可在入口或电梯层之间直达
            if (elevFloor && !InventoryManager.HasFlag("mine_elev_" + depth))
            {
                InventoryManager.SetFlag("mine_elev_" + depth);
                if (map != null && map.hud != null) map.hud.Toast("发现矿洞电梯！第 " + depth + " 层已可从入口直达。");
            }
            if (elevFloor || depth == 1)
            {
                var elev = MakeMineInteractable(roomGo.transform, "MineElevator", ElevatorPos, InteractKind.MineElevator,
                    elevFloor ? "乘坐矿洞电梯 · 前往已解锁的电梯层" : "矿洞电梯 · 直达已解锁的电梯层");
                elev.radius = 1.8f;
                SpawnDecoProp(roomGo.transform, "sign", ElevatorPos + new Vector2(0f, 0.3f), 1f, new Color(0.72f, 0.84f, 0.92f));
            }

            // 宝箱层：每 5 层 1 个每日宝箱（铜钱 / 矿石 / 古卷）
            if (elevFloor)
            {
                bool opened = InventoryManager.HasFlag(ChestFlag(depth, s.day));
                chestGo = SpawnMineChest(roomGo.transform, ChestPos);
                if (!opened)
                {
                    var chest = MakeMineInteractable(roomGo.transform, "MineChest", ChestPos, InteractKind.MineChest, "打开矿洞宝箱（每日 1 次）");
                    chest.arg = depth.ToString();
                    chest.radius = 1.8f;
                }
                else if (chestGo != null) chestGo.SetActive(false);
            }

            // 矿岩分布（确定性随机：同一天同一层布局一致）
            var rng = new System.Random(s.day * 997 + depth * 37 + 5);
            var table = OreTable(depth);
            var placed = new List<Vector2>();
            placed.Add(EntryPos);
            placed.Add(new Vector2(CenterX - 8.6f, -4.6f));
            placed.Add(new Vector2(CenterX + 8.6f, 4.6f));
            placed.Add(ElevatorPos);
            placed.Add(ChestPos);
            placed.Add(new Vector2(CenterX - 2.0f, 5.8f));
            placed.Add(new Vector2(CenterX + 5.0f, -5.7f));
            placed.Add(new Vector2(CenterX - 9.6f, -1.0f));
            placed.Add(new Vector2(CenterX + 8.8f, 2.6f));

            // 矿洞小怪（实时游荡，不再回合制）：浅层史莱姆/矿鼠，中层石蝠/矿蛛，深层矿灵/矿傀
            string[] mobPool = depth <= 2 ? new[] { "mine_slime", "mine_rat", "mine_rat" }
                : depth <= 5 ? new[] { "mine_slime", "mine_bat", "mine_rat", "mine_spider" }
                : depth <= 9 ? new[] { "mine_bat", "mine_wisp", "mine_spider", "mine_golem" }
                : new[] { "mine_bat", "mine_wisp", "mine_golem", "mine_golem", "mine_spider" };
            int mobCount = Mathf.Clamp(2 + depth / 5, 2, 5);
            for (int m = 0; m < mobCount; m++)
            {
                Vector2 p;
                if (!PickFreePos(rng, placed, 1.9f, 8.2f, 4.8f, out p, 1.6f)) continue;
                placed.Add(p);
                SpawnMob(roomGo.transform, mobPool[rng.Next(mobPool.Length)], p, depth);
            }

            int want = 8 + Mathf.Min(depth, 8) + depth;
            int baseHp = 4 + depth * 2;
            int guard = 0;
            while (placed.Count - 9 - mobCount < want && guard++ < 600)
            {
                Vector2 p;
                if (!PickFreePos(rng, placed, 1.75f, 8.8f, 4.4f, out p, 1.4f)) continue;
                placed.Add(p);
                float r = (float)rng.NextDouble();
                int hp = baseHp + (r < 0.3f ? 2 : 0);
                SpawnOre(map, roomGo.transform, p, hp, table, depth * 100 + placed.Count);
            }

            room = def;
            return def;
        }

        static bool PickFreePos(System.Random rng, List<Vector2> placed, float minDist, float halfX, float halfY, out Vector2 pos, float entryClear)
        {
            pos = Vector2.zero;
            for (int attempt = 0; attempt < 80; attempt++)
            {
                float x = (float)(rng.NextDouble() * 2.0 * halfX - halfX);
                float y = (float)(rng.NextDouble() * 2.0 * halfY - halfY);
                // 落点周围留空
                if (Mathf.Abs(x) < entryClear && y < -2.4f) continue;
                if (Mathf.Abs(y) > halfY - 0.2f) continue;
                var p = new Vector2(CenterX + x, y);
                bool ok = true;
                for (int i = 0; i < placed.Count; i++)
                    if (Vector2.Distance(placed[i], p) < minDist) { ok = false; break; }
                if (!ok) continue;
                pos = p;
                return true;
            }
            return false;
        }

        static void SpawnMob(Transform parent, string key, Vector2 pos, int depth)
        {
            var go = new GameObject("MineMob_" + key);
            go.transform.SetParent(parent, false);
            go.AddComponent<MineMob>().Init(key, depth, pos);
        }

        static GameObject SpawnMineChest(Transform parent, Vector2 pos)
        {
            var go = new GameObject("MineChestProp");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.transform.localScale = Vector3.one * 1.05f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PixelArt.Prop("crate");
            sr.color = new Color(0.98f, 0.84f, 0.46f);
            sr.sortingOrder = Mathf.RoundToInt(-pos.y * 100f) - 1;
            return go;
        }
    }
}
