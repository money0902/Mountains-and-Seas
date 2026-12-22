using System.Collections.Generic;
using UnityEngine;

namespace Shanhai
{
    /// <summary>
    /// 青禾农场待垦农田：1×1 格。锄头翻地 → 种子播种 → 水壶浇水 → 床铺休息后成长 → 收获。
    /// A2：每种作物有独立生长天数与适宜季节；换季不适宜的作物枯萎；草莓 / 番茄 / 蓝莓可多次复收；收获掷品质（普通 / 银星 / 金星）。
    /// 地块数据存在 GameStateManager.farmTiles（存档 v6），贴图运行时在同场景生成。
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

        static bool IsMature(FarmTileData t, CropDef def) => t != null && def != null && !t.withered && t.growDays >= def.growDays;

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
                    // 旧档（v5）地块没有 growDays / season：按原来的 stage 折算成生长天数
                    if (!string.IsNullOrEmpty(t.seedId))
                    {
                        var def = CropService.BySeed(t.seedId);
                        if (def != null)
                        {
                            if (t.season < 0) t.season = SeasonWeatherService.SeasonIndex;
                            if (t.growDays <= 0 && t.stage > 0)
                                t.growDays = t.stage >= 3 ? def.growDays : Mathf.Max(0, t.stage - 1);
                            t.stage = CropService.StageOf(def, t.growDays);
                        }
                    }
                    tiles[Key(t.x, t.y)] = t;
                }
            }

            // 雨天：所有翻好的田地自动浇透
            if (SeasonWeatherService.IsRainy)
            {
                foreach (var t in tiles.Values)
                    if (t != null && t.tilled && !t.withered) t.watered = true;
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
                string key = CropService.SpriteKey(t.seedId);
                var sp = PixelArt.Load("Pixel/Farm/crop_" + key + "_" + idx);
                if (sp == null) sp = PixelArt.Load("Pixel/Farm/crop_RADISH_" + idx);
                v.crop.sprite = sp;
                v.crop.enabled = sp != null;
                v.crop.color = t.withered ? new Color(0.58f, 0.46f, 0.34f, 1f) : Color.white;
            }
            else
            {
                v.crop.enabled = false;
                v.crop.color = Color.white;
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
                if (!string.IsNullOrEmpty(t.seedId) && t.stage > 0)
                {
                    var def = CropService.BySeed(t.seedId);
                    if (t.withered) return "[F] 清理枯株";
                    if (IsMature(t, def))
                    {
                        var crop = ItemDatabase.Find(def.cropId);
                        return "[F] 收获 " + (crop != null ? crop.name : "作物");
                    }
                    if (!t.watered) return "[F] 浇水";
                    int left = def != null ? Mathf.Max(1, def.growDays - t.growDays) : 1;
                    return "已浇水 · 还需 " + left + " 天成熟";
                }
                if (sel != null && sel.category == ItemCategory.Seed) return "[F] 播种 " + ItemDatabase.DisplayName(sel);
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

            // 1. 收获 / 清理枯株：不挑手持物
            if (inField && t != null && t.tilled && !string.IsNullOrEmpty(t.seedId) && t.stage > 0)
            {
                var def = CropService.BySeed(t.seedId);
                if (t.withered)
                {
                    t.seedId = "";
                    t.stage = 0;
                    t.growDays = 0;
                    t.withered = false;
                    t.season = -1;
                    t.watered = false;
                    UpdateView(t);
                    Sync();
                    map.RequestSave();
                    AudioService.PlaySfx("sfx_harvest", 0.7f);
                    FxService.Debris(map.player.transform.position + (Vector3)(player.FacingDir * 0.9f), new Color(0.6f, 0.48f, 0.3f), 5);
                    Toast("拔掉了枯萎的作物。");
                    didSomething = true;
                    return true;
                }
                if (IsMature(t, def))
                {
                    Harvest(t, def);
                    didSomething = true;
                    return true;
                }
            }

            bool holdingHoe = sel != null && sel.id == "TOOL_HOE";
            bool holdingCan = sel != null && sel.id == "TOOL_CAN";
            bool holdingSeed = sel != null && sel.category == ItemCategory.Seed;

            // 2. 开垦
            if (holdingHoe)
            {
                if (!inField) { Toast("这里不是农田，锄不开。"); return true; }
                if (t != null && t.tilled)
                {
                    if (string.IsNullOrEmpty(t.seedId))
                    {
                        // 空田再锄一次 → 填平（方便重新规划）
                        tiles.Remove(Key(tt.x, tt.y));
                        if (views.TryGetValue(Key(tt.x, tt.y), out var tv) && tv.go != null) Destroy(tv.go);
                        views.Remove(Key(tt.x, tt.y));
                        Sync();
                        map.RequestSave();
                        AudioService.PlaySfx("sfx_hoe", 0.8f);
                        didSomething = true;
                        return true;
                    }
                    Toast("这块地已经翻好了。");
                    return true;
                }
                if (IsBlocked(tt.x, tt.y)) { Toast("这块地被东西占着，锄不开。"); return true; }
                int cost = PlayerStats.EnergyCost(ToolKind.Hoe);
                if (PlayerStats.Energy < cost) { Toast("太累了，先吃点东西，或回归庐歇一会儿。"); AudioService.PlaySfx("sfx_error"); return true; }
                PlayerStats.SpendEnergy(cost);
                var nt = new FarmTileData { x = tt.x, y = tt.y, tilled = true, watered = false, seedId = "", stage = 0, growDays = 0, season = -1, withered = false };
                tiles[Key(tt.x, tt.y)] = nt;
                CreateView(nt);
                UpdateView(nt);
                Sync();
                map.RequestSave();
                AudioService.PlaySfx("sfx_hoe");
                FxService.Debris(new Vector3(tt.x + 0.5f, tt.y - 0.5f, 0f), new Color(0.52f, 0.36f, 0.24f), 6);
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
                var def = CropService.BySeed(selectedId);
                if (def == null) { Toast("这种种子现在种不出来。"); return true; }
                int season = SeasonWeatherService.SeasonIndex;
                if (!CropService.LikesSeason(def, season))
                {
                    Toast(def.name + "只适宜在「" + CropService.SeasonListText(def) + "」季种植，现在种下去会枯死。");
                    AudioService.PlaySfx("sfx_error");
                    return true;
                }
                if (InventoryManager.CountOf(selectedId) <= 0) { Toast("种子用完了。"); return true; }
                InventoryManager.Remove(selectedId, 1);
                t.seedId = ItemDatabase.BaseId(selectedId);
                t.stage = 1;
                t.growDays = 0;
                t.season = season;
                t.withered = false;
                t.watered = false;
                UpdateView(t);
                Sync();
                map.RequestSave();
                AudioService.PlaySfx("sfx_plant");
                if (player != null) player.HoldFor(0.12f);
                Toast("种下了" + def.name + "（" + CropService.GrowthText(def) + "）。记得浇水。");
                didSomething = true;
                return true;
            }

            // 4. 浇水
            if (holdingCan)
            {
                if (!inField || t == null || !t.tilled) { Toast("这里没有需要浇水的地。"); return true; }
                if (t.withered) { Toast("这株已经枯萎了，浇水也没用。"); return true; }
                if (t.watered) { Toast("这块地已经浇过水了。"); return true; }
                int cost = PlayerStats.EnergyCost(ToolKind.Can);
                if (PlayerStats.Energy < cost) { Toast("太累了，先吃点东西，或回归庐歇一会儿。"); AudioService.PlaySfx("sfx_error"); return true; }
                PlayerStats.SpendEnergy(cost);
                t.watered = true;
                UpdateView(t);
                Sync();
                map.RequestSave();
                AudioService.PlaySfx("sfx_water");
                FxService.Debris(new Vector3(tt.x + 0.5f, tt.y - 0.2f, 0f), new Color(0.45f, 0.7f, 0.95f), 6, 0.7f);
                if (player != null) player.HoldFor(0.12f);
                Toast(string.IsNullOrEmpty(t.seedId) ? "给这块地浇了水。" : "浇了水，今晚休息后就会长大一点。");
                didSomething = true;
                return true;
            }
            return false;
        }

        void Harvest(FarmTileData t, CropDef def)
        {
            if (def == null) { Toast("这株作物有点古怪，收不了。"); return; }
            int count = 1 + (Random.value < 0.2f ? 1 : 0);
            int q = CropService.RollQuality(def);
            string itemId = ItemDatabase.WithQuality(def.cropId, q);
            if (!InventoryManager.CanAdd(itemId, count))
            {
                if (q > 0 && InventoryManager.CanAdd(def.cropId, count)) { itemId = def.cropId; q = 0; }
                else if (InventoryManager.CanAdd(itemId, 1)) count = 1;
                else { Toast("背包已满，放不下收获的作物。"); AudioService.PlaySfx("sfx_error"); return; }
            }
            InventoryManager.TryAdd(itemId, count);
            Vector3 wpos = new Vector3(t.x + 0.5f, t.y + 0.1f, 0f);
            FxService.Debris(wpos, new Color(0.45f, 0.72f, 0.36f), 7);
            AudioService.PlaySfx("sfx_harvest");
            if (map.hud != null)
            {
                map.hud.ToastItem(itemId, count);
                map.hud.ShowFloatingText(wpos + Vector3.up * 0.6f, "+" + ItemDatabase.FullName(itemId) + (count > 1 ? " ×" + count : ""),
                    q == 2 ? new Color(1f, 0.86f, 0.35f) : q == 1 ? new Color(0.85f, 0.9f, 1f) : new Color(0.95f, 0.95f, 0.85f));
            }

            if (def.regrowDays > 0)
            {
                // 复收作物：留下一株，过 regrowDays 天（浇水）再次成熟
                t.growDays = Mathf.Max(0, def.growDays - def.regrowDays);
                t.stage = CropService.StageOf(def, t.growDays);
            }
            else
            {
                t.seedId = "";
                t.stage = 0;
                t.growDays = 0;
                t.withered = false;
                t.season = -1;
            }
            t.watered = false;
            UpdateView(t);
            Sync();
            map.RequestSave();
            if (map.player != null) map.player.HoldFor(0.12f);
        }

        /// <summary>
        /// 在归庐床铺休息后调用（此时 state.day 已 +1）：当天浇过水的地块生长进度 +1 天；
        /// 换季后不适宜的作物枯萎；随后全部变干；若新的一天是雨天，则所有翻好的地自动浇透。
        /// </summary>
        public void OnRest()
        {
            bool changed = false;
            bool rainToday = SeasonWeatherService.IsRainy;
            int newSeason = SeasonWeatherService.SeasonIndex;
            int witheredNow = 0;
            foreach (var t in tiles.Values)
            {
                if (t == null || !t.tilled) continue;
                if (!string.IsNullOrEmpty(t.seedId) && t.stage > 0 && !t.withered)
                {
                    var def = CropService.BySeed(t.seedId);
                    if (def == null || !CropService.LikesSeason(def, newSeason))
                    {
                        t.withered = true;
                        t.watered = false;
                        witheredNow++;
                        changed = true;
                    }
                    else
                    {
                        if (t.watered && t.growDays < def.growDays)
                        {
                            t.growDays++;
                            changed = true;
                        }
                        t.stage = CropService.StageOf(def, t.growDays);
                        if (t.watered) { t.watered = false; changed = true; }
                    }
                }
                else if (t.watered)
                {
                    t.watered = false;
                    changed = true;
                }
                if (rainToday && !t.withered)
                {
                    if (!t.watered) changed = true;
                    t.watered = true;
                }
                UpdateView(t);
            }
            if (witheredNow > 0)
                Toast("换季了，有 " + witheredNow + " 块田的作物因不适宜当季而枯萎了。");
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
