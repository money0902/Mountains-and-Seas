using System.Collections.Generic;
using UnityEngine;

namespace Shanhai
{
    /// <summary>
    /// 青禾农场待垦农田：1×1 格。锄头翻地 → 种子播种 → 水壶浇水 → 床铺休息后成长（3 阶段）→ 收获。
    /// 地块数据存在 GameStateManager.farmTiles（存档 v3），贴图运行时在同场景生成。
    /// </summary>
    public class FarmingManager : MonoBehaviour
    {
        public static FarmingManager Instance { get; private set; }

        public const int MinX = -4, MaxX = 36, MinY = -11, MaxY = 13;

        class TileView
        {
            public GameObject go;
            public SpriteRenderer tile;
            public SpriteRenderer crop;
        }

        MapController map;
        GameStateManager state;
        readonly Dictionary<long, FarmTileData> tiles = new Dictionary<long, FarmTileData>();
        readonly Dictionary<long, TileView> views = new Dictionary<long, TileView>();
        readonly HashSet<long> blocked = new HashSet<long>();
        Transform tilesRoot;

        static long Key(int x, int y) => ((long)(x + 100) << 32) | (uint)(y + 100);

        public static bool InField(int x, int y) => x >= MinX && x <= MaxX && y >= MinY && y <= MaxY;

        public static Vector2Int TargetTile(Vector2 playerPos, Vector2 facing)
        {
            Vector2 p = playerPos + facing.normalized * 0.9f;
            return new Vector2Int(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y));
        }

        public static FarmingManager Ensure(MapController controller)
        {
            if (Instance != null) return Instance;
            var go = new GameObject("Farming");
            go.transform.SetParent(controller.transform, false);
            var fm = go.AddComponent<FarmingManager>();
            fm.map = controller;
            fm.Build();
            return fm;
        }

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Bind(MapController controller) => map = controller;

        void Build()
        {
            state = GameStateManager.EnsureInstance();
            state.EnsureDefaults();
            tilesRoot = new GameObject("FarmTiles").transform;
            tilesRoot.SetParent(transform, false);

            // 1. 读出已有地块
            tiles.Clear();
            if (state.farmTiles != null)
            {
                foreach (var t in state.farmTiles)
                {
                    if (t == null) continue;
                    if (!InField(t.x, t.y)) continue;
                    if (!t.tilled && (string.IsNullOrEmpty(t.seedId) || t.stage <= 0)) continue;
                    tiles[Key(t.x, t.y)] = t;
                }
            }

            // 雨天：所有翻好的田地自动浇透
            if (SeasonWeatherService.IsRainy)
            {
                foreach (var t in tiles.Values)
                    if (t != null && t.tilled) t.watered = true;
            }

            // 2. 计算被已有物体（围栏、谷仓、老井、树石等）占住的格子
            blocked.Clear();
            foreach (var col in FindObjectsOfType<Collider2D>())
            {
                if (col == null || col.isTrigger) continue;
                if (col.GetComponentInParent<PlayerController>() != null) continue;
                if (col.GetComponentInParent<PixelCharacter>() != null) continue;
                Bounds b = col.bounds;
                if (b.max.x < MinX - 1f || b.min.x > MaxX + 1f || b.max.y < MinY - 1f || b.min.y > MaxY + 1f) continue;
                int x0 = Mathf.CeilToInt(b.min.x + 0.2f), x1 = Mathf.FloorToInt(b.max.x - 0.2f);
                int y0 = Mathf.CeilToInt(b.min.y + 0.2f), y1 = Mathf.FloorToInt(b.max.y - 0.2f);
                for (int x = x0; x <= x1; x++)
                    for (int y = y0; y <= y1; y++)
                        if (InField(x, y)) blocked.Add(Key(x, y));
            }

            // 3. 生成视图
            foreach (var kv in tiles)
            {
                if (kv.Value.tilled) CreateView(kv.Value);
                UpdateView(kv.Value);
            }
        }

        public FarmTileData Get(int x, int y)
        {
            tiles.TryGetValue(Key(x, y), out var t);
            return t;
        }

        public bool IsBlocked(int x, int y) => blocked.Contains(Key(x, y));

        void Sync()
        {
            state.farmTiles = new List<FarmTileData>(tiles.Values).ToArray();
        }

        // ------------------------------------------------------------ 视图
        void CreateView(FarmTileData t)
        {
            long k = Key(t.x, t.y);
            if (views.ContainsKey(k)) return;
            var go = new GameObject("Tile_" + t.x + "_" + t.y);
            go.transform.SetParent(tilesRoot, false);
            go.transform.position = new Vector3(t.x, t.y - 0.5f, 0f);
            var v = new TileView { go = go };
            v.tile = go.AddComponent<SpriteRenderer>();
            v.tile.sortingOrder = -2000 + Mathf.RoundToInt(-t.y * 100f);

            var cgo = new GameObject("Crop");
            cgo.transform.SetParent(go.transform, false);
            cgo.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            v.crop = cgo.AddComponent<SpriteRenderer>();
            v.crop.sortingOrder = 1000 + Mathf.RoundToInt(-t.y * 100f);
            v.crop.enabled = false;
            views[k] = v;
        }

        static string SeedKey(string seedId)
        {
            if (string.IsNullOrEmpty(seedId)) return "";
            int i = seedId.IndexOf('_');
            return i >= 0 ? seedId.Substring(i + 1) : seedId;
        }

        void UpdateView(FarmTileData t)
        {
            if (t == null) return;
            long k = Key(t.x, t.y);
            if (t.tilled && !views.ContainsKey(k)) CreateView(t);
            if (!views.TryGetValue(k, out var v)) return;
            if (!t.tilled)
            {
                v.tile.sprite = null;
                v.crop.enabled = false;
                return;
            }
            v.tile.sprite = PixelArt.Load(t.watered ? "Pixel/Farm/tile_wet" : "Pixel/Farm/tile_tilled");
            v.tile.enabled = v.tile.sprite != null;
            bool hasCrop = !string.IsNullOrEmpty(t.seedId) && t.stage > 0;
            if (hasCrop)
            {
                int idx = Mathf.Clamp(t.stage - 1, 0, 2);
                v.crop.sprite = PixelArt.Load("Pixel/Farm/crop_" + SeedKey(t.seedId) + "_" + idx);
                v.crop.enabled = v.crop.sprite != null;
            }
            else
            {
                v.crop.enabled = false;
            }
        }

        // ------------------------------------------------------------ 提示（HUD）
        /// <summary>面向农田时给出当前可做的操作提示；不在农田或没有可做的事时返回 null。</summary>
        public string DescribePrompt(Vector2 playerPos, Vector2 facing, string selectedId)
        {
            var tt = TargetTile(playerPos, facing);
            if (!InField(tt.x, tt.y)) return null;
            var t = Get(tt.x, tt.y);
            var sel = string.IsNullOrEmpty(selectedId) ? null : ItemDatabase.Find(selectedId);
            if (t != null && t.tilled)
            {
                if (!string.IsNullOrEmpty(t.seedId) && t.stage >= 3)
                {
                    var crop = ItemDatabase.Find("CRP_" + SeedKey(t.seedId));
                    return "[F] 收获 " + (crop != null ? crop.name : "作物");
                }
                if (!string.IsNullOrEmpty(t.seedId) && t.stage > 0)
                    return t.watered ? "已浇水 · 等它长大" : "[F] 浇水";
                if (sel != null && sel.category == ItemCategory.Seed)
                    return "[F] 播种 " + ItemDatabase.DisplayName(sel);
                return t.watered ? "已浇水" : "[F] 浇水";
            }
            if (sel != null && sel.id == "TOOL_HOE" && !IsBlocked(tt.x, tt.y)) return "[F] 开垦";
            return null;
        }

        // ------------------------------------------------------------ 农事操作（F / 空格 / 左键）
        /// <summary>按手持物与面向地块尝试农事操作。返回 true 表示已处理（无论成败），调用方不再执行采集。</summary>
        public bool TryAct(string selectedId, out bool didSomething)
        {
            didSomething = false;
            if (map == null || map.player == null) return false;
            var player = map.player;
            var tt = TargetTile((Vector2)player.transform.position, player.FacingDir);
            var sel = string.IsNullOrEmpty(selectedId) ? null : ItemDatabase.Find(selectedId);
            var t = Get(tt.x, tt.y);
            bool inField = InField(tt.x, tt.y);

            // 1. 收获：成熟作物不挑手持物
            if (inField && t != null && t.tilled && !string.IsNullOrEmpty(t.seedId) && t.stage >= 3)
            {
                Harvest(t);
                didSomething = true;
                return true;
            }

            bool holdingHoe = sel != null && sel.id == "TOOL_HOE";
            bool holdingCan = sel != null && sel.id == "TOOL_CAN";
            bool holdingSeed = sel != null && sel.category == ItemCategory.Seed;

            // 2. 开垦
            if (holdingHoe)
            {
                if (!inField) { Toast("这里不是农田，锄不开。"); return true; }
                if (t != null && t.tilled) { Toast("这块地已经翻好了。"); return true; }
                if (IsBlocked(tt.x, tt.y)) { Toast("这块地被东西占着，锄不开。"); return true; }
                if (PlayerStats.Energy < PlayerStats.EnergyCost(ToolKind.Hoe)) { Toast("太累了，先吃点东西，或回归庐歇一会儿。"); return true; }
                PlayerStats.SpendEnergy(PlayerStats.EnergyCost(ToolKind.Hoe));
                var nt = new FarmTileData { x = tt.x, y = tt.y, tilled = true, watered = false, seedId = "", stage = 0 };
                tiles[Key(tt.x, tt.y)] = nt;
                CreateView(nt);
                UpdateView(nt);
                Sync();
                map.RequestSave();
                if (player != null) player.HoldFor(0.12f);
                didSomething = true;
                return true;
            }

            // 3. 播种
            if (holdingSeed)
            {
                if (!inField) { Toast("种子要种在农场的田里。"); return true; }
                if (t == null || !t.tilled) { Toast("先用锄头把地翻松，再播种。"); return true; }
                if (!string.IsNullOrEmpty(t.seedId) && t.stage > 0) { Toast("这块地已经种了东西。"); return true; }
                if (InventoryManager.CountOf(selectedId) <= 0) { Toast("种子用完了。"); return true; }
                InventoryManager.Remove(selectedId, 1);
                t.seedId = selectedId;
                t.stage = 1;
                t.watered = false;
                UpdateView(t);
                Sync();
                map.RequestSave();
                if (player != null) player.HoldFor(0.12f);
                Toast("种下了" + ItemDatabase.DisplayName(sel) + "。记得浇水。");
                didSomething = true;
                return true;
            }

            // 4. 浇水
            if (holdingCan)
            {
                if (!inField || t == null || !t.tilled) { Toast("这里没有需要浇水的地。"); return true; }
                if (t.watered) { Toast("这块地已经浇过水了。"); return true; }
                if (PlayerStats.Energy < PlayerStats.EnergyCost(ToolKind.Can)) { Toast("太累了，先吃点东西，或回归庐歇一会儿。"); return true; }
                PlayerStats.SpendEnergy(PlayerStats.EnergyCost(ToolKind.Can));
                t.watered = true;
                UpdateView(t);
                Sync();
                map.RequestSave();
                if (player != null) player.HoldFor(0.12f);
                Toast(string.IsNullOrEmpty(t.seedId) ? "给这块地浇了水。" : "浇了水，明天休息后就会长大。");
                didSomething = true;
                return true;
            }
            return false;
        }

        void Harvest(FarmTileData t)
        {
            string key = SeedKey(t.seedId);
            string cropId = "CRP_" + key;
            var cropDef = ItemDatabase.Find(cropId);
            int count = 1 + (Random.value < 0.2f ? 1 : 0);
            if (!InventoryManager.CanAdd(cropId, count))
            {
                // 如果至少能收 1 个就收 1 个，否则提示背包满
                if (InventoryManager.CanAdd(cropId, 1)) count = 1;
                else { Toast("背包已满，放不下收获的作物。"); return; }
            }
            InventoryManager.TryAdd(cropId, count);
            t.seedId = "";
            t.stage = 0;
            t.watered = false;
            UpdateView(t);
            Sync();
            map.RequestSave();
            if (map.player != null) map.player.HoldFor(0.12f);
            if (map.hud != null) map.hud.ToastItem(cropId, count);
        }

        /// <summary>在归庐床铺休息后调用：当天浇过水的地块成长 +1 阶段（最高 3），随后全部变干；若新的一天是雨天，则所有翻好的地自动浇透。</summary>
        public void OnRest()
        {
            bool changed = false;
            bool rainToday = SeasonWeatherService.IsRainy;
            foreach (var t in tiles.Values)
            {
                if (t == null || !t.tilled) continue;
                if (!string.IsNullOrEmpty(t.seedId) && t.stage > 0 && t.stage < 3)
                {
                    if (t.watered) { t.stage++; changed = true; }
                }
                if (t.watered) { t.watered = false; changed = true; }
                if (rainToday) { t.watered = true; changed = true; }
                UpdateView(t);
            }
            if (changed)
            {
                Sync();
                map.RequestSave();
            }
        }

        void Toast(string msg)
        {
            if (map != null && map.hud != null) map.hud.Toast(msg);
        }
    }
}
