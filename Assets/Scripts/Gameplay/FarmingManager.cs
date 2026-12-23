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
            public SpriteRenderer deco;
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
                    if (t.fertilizer == null) t.fertilizer = "";
                    if (t.deco == null) t.deco = "";
                    if (!t.tilled && (string.IsNullOrEmpty(t.seedId) || t.stage <= 0) && string.IsNullOrEmpty(t.deco)) continue;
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
                if (kv.Value.tilled || !string.IsNullOrEmpty(kv.Value.deco)) CreateView(kv.Value);
                UpdateView(kv.Value);
            }
        }

        // ------------------------------------------------------------ v0.5 农事：肥料 / 设施
        public static bool IsFertilizer(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            id = ItemDatabase.BaseId(id);
            return id == "FERT_BASIC" || id == "FERT_GOOD" || id == "FERT_FAST";
        }

        public static bool IsPlaceable(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            id = ItemDatabase.BaseId(id);
            return id == "SPRINKLER_1" || id == "SPRINKLER_2" || id == "SPRINKLER_3" || id == "SCARECROW";
        }

        public static string DecoName(string deco)
        {
            switch (deco)
            {
                case "SPRINKLER_1": return "初级洒水器";
                case "SPRINKLER_2": return "优质洒水器";
                case "SPRINKLER_3": return "灵泉洒水器";
                case "SCARECROW": return "稻草人";
            }
            return "设施";
        }

        static Sprite DecoProp(string deco)
        {
            if (deco == "SCARECROW") return PixelArt.Prop("sign");
            return PixelArt.Prop(deco == "SPRINKLER_3" ? "lantern" : "stone_lamp");
        }

        static Color DecoColor(string deco)
        {
            switch (deco)
            {
                case "SPRINKLER_1": return new Color(0.80f, 0.68f, 0.55f);
                case "SPRINKLER_2": return new Color(0.72f, 0.84f, 0.96f);
                case "SPRINKLER_3": return new Color(0.92f, 0.82f, 1f);
                case "SCARECROW": return new Color(0.86f, 0.66f, 0.42f);
            }
            return Color.white;
        }

        public bool HasScarecrowNear(int x, int y)
        {
            foreach (var t in tiles.Values)
            {
                if (t == null || t.deco != "SCARECROW") continue;
                int dx = t.x - x, dy = t.y - y;
                if (dx * dx + dy * dy <= 64) return true;
            }
            return false;
        }

        public bool IsGreenhouse => InventoryManager.HasFlag("greenhouse");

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

            var dgo = new GameObject("Deco");
            dgo.transform.SetParent(go.transform, false);
            dgo.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            v.deco = dgo.AddComponent<SpriteRenderer>();
            v.deco.sortingOrder = 900 + Mathf.RoundToInt(-t.y * 100f);
            v.deco.enabled = false;
            views[k] = v;
        }

        void UpdateView(FarmTileData t)
        {
            if (t == null) return;
            long k = Key(t.x, t.y);
            if ((t.tilled || !string.IsNullOrEmpty(t.deco)) && !views.ContainsKey(k)) CreateView(t);
            if (!views.TryGetValue(k, out var v)) return;
            if (!t.tilled)
            {
                v.tile.sprite = null;
                v.tile.enabled = false;
            }
            else
            {
                v.tile.sprite = PixelArt.Load(t.watered ? "Pixel/Farm/tile_wet" : "Pixel/Farm/tile_tilled");
                v.tile.enabled = v.tile.sprite != null;
            }
            if (v.deco != null)
            {
                bool hasDeco = !string.IsNullOrEmpty(t.deco);
                v.deco.enabled = hasDeco;
                if (hasDeco)
                {
                    v.deco.sprite = DecoProp(t.deco);
                    v.deco.enabled = v.deco.sprite != null;
                    v.deco.color = DecoColor(t.deco);
                }
            }
            bool hasCrop = t.tilled && !string.IsNullOrEmpty(t.seedId) && t.stage > 0;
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
            if (sel != null && IsPlaceable(sel.id))
            {
                if (t != null && !string.IsNullOrEmpty(t.deco)) return null;
                if (t != null && t.tilled && !string.IsNullOrEmpty(t.seedId) && t.stage > 0) return null;
                if (IsBlocked(tt.x, tt.y)) return null;
                return "[F] 放置 " + ItemDatabase.DisplayName(sel);
            }
            if (t != null && !string.IsNullOrEmpty(t.deco) && !(t.tilled && !string.IsNullOrEmpty(t.seedId)))
            {
                if (sel != null && IsFertilizer(sel.id) && t.tilled) return null;
                return DecoName(t.deco) + "（持锄按 F 可收回）";
            }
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
                    return "已浇水 · 还需 " + left + " 天成熟" + (HasScarecrowNear(t.x, t.y) ? " · 稻草人照看中" : "");
                }
                if (sel != null && sel.category == ItemCategory.Seed) return "[F] 播种 " + ItemDatabase.DisplayName(sel);
                if (sel != null && IsFertilizer(sel.id)) return "[F] 施" + ItemDatabase.DisplayName(sel);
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
            bool holdingFert = sel != null && IsFertilizer(sel.id);
            bool holdingPlace = sel != null && IsPlaceable(sel.id);

            // 1.5 v0.5 肥料：施在翻好的田块上（作物或空地皆可）
            if (holdingFert)
            {
                if (!inField || t == null || !t.tilled) { Toast("肥料要施在翻好的田块上。"); return true; }
                if (t.withered) { Toast("枯株施不了肥。"); return true; }
                if (t.fertilizer == sel.id) { Toast("这块地已经施过" + ItemDatabase.DisplayName(sel) + "了。"); return true; }
                if (InventoryManager.CountOf(selectedId) <= 0) { Toast("肥料用完了。"); return true; }
                InventoryManager.Remove(selectedId, 1);
                t.fertilizer = sel.id;
                UpdateView(t);
                Sync();
                map.RequestSave();
                AudioService.PlaySfx("sfx_plant", 0.8f);
                FxService.Debris(new Vector3(tt.x + 0.5f, tt.y - 0.2f, 0f), new Color(0.62f, 0.48f, 0.3f), 5, 0.6f);
                if (player != null) player.HoldFor(0.1f);
                Toast("施下了" + ItemDatabase.DisplayName(sel) + "……");
                didSomething = true;
                return true;
            }

            // 1.6 v0.5 设施：洒水器 / 稻草人 放在农田格上
            if (holdingPlace)
            {
                if (!inField) { Toast("设施只能放在农田里。"); return true; }
                if (IsBlocked(tt.x, tt.y)) { Toast("这块地被占着，放不下。"); return true; }
                if (t != null && !string.IsNullOrEmpty(t.deco)) { Toast("这块地上已经放了" + DecoName(t.deco) + "。"); return true; }
                if (t != null && t.tilled && !string.IsNullOrEmpty(t.seedId) && t.stage > 0) { Toast("这里种着作物，放不下设施。"); return true; }
                if (InventoryManager.CountOf(selectedId) <= 0) { Toast("背包里没有这个设施了。"); return true; }
                InventoryManager.Remove(selectedId, 1);
                if (t == null)
                {
                    t = new FarmTileData { x = tt.x, y = tt.y, tilled = false, watered = false, seedId = "", stage = 0, growDays = 0, season = -1, withered = false, fertilizer = "", deco = sel.id };
                    tiles[Key(tt.x, tt.y)] = t;
                    CreateView(t);
                }
                t.deco = sel.id;
                t.watered = false;
                UpdateView(t);
                Sync();
                map.RequestSave();
                AudioService.PlaySfx("sfx_craft", 0.8f);
                if (player != null) player.HoldFor(0.1f);
                Toast("放好了" + ItemDatabase.DisplayName(sel) + "。");
                didSomething = true;
                return true;
            }

            // 2. 开垦
            if (holdingHoe)
            {
                if (!inField) { Toast("这里不是农田，锄不开。"); return true; }
                // v0.5：锄头可以把农田里的设施收回背包
                if (t != null && !string.IsNullOrEmpty(t.deco))
                {
                    string did = t.deco;
                    if (!InventoryManager.CanAdd(did, 1)) { Toast("背包已满，收不回" + DecoName(did) + "。"); return true; }
                    t.deco = "";
                    InventoryManager.TryAdd(did, 1);
                    if (!t.tilled && (string.IsNullOrEmpty(t.seedId) || t.stage <= 0))
                    {
                        tiles.Remove(Key(tt.x, tt.y));
                        if (views.TryGetValue(Key(tt.x, tt.y), out var dv) && dv.go != null) Destroy(dv.go);
                        views.Remove(Key(tt.x, tt.y));
                    }
                    else UpdateView(t);
                    Sync();
                    map.RequestSave();
                    AudioService.PlaySfx("sfx_pickup", 0.8f);
                    Toast("收回了" + DecoName(did) + "。");
                    didSomething = true;
                    return true;
                }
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
                var nt = new FarmTileData { x = tt.x, y = tt.y, tilled = true, watered = false, seedId = "", stage = 0, growDays = 0, season = -1, withered = false, fertilizer = "", deco = "" };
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
                bool greenhouse = IsGreenhouse;
                if (!greenhouse && !CropService.LikesSeason(def, season))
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
                Toast("种下了" + def.name + "（" + CropService.GrowthText(def) + "）" + (greenhouse ? "·温室里四季如春" : "") + "。记得浇水。");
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
            // v0.5：肥料与稻草人的品质加成
            float bonus = t.fertilizer == "FERT_GOOD" ? 0.25f : (t.fertilizer == "FERT_BASIC" ? 0.10f : 0f);
            if (HasScarecrowNear(t.x, t.y)) bonus += 0.10f;
            if (bonus > 0f)
            {
                if (q == 0 && Random.value < bonus) q = 1;
                if (q == 1 && Random.value < bonus) q = 2;
            }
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
                t.fertilizer = "";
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
            bool greenhouse = IsGreenhouse;
            int newSeason = SeasonWeatherService.SeasonIndex;
            int witheredNow = 0;
            // v0.5：洒水器清晨自动浇水（十字 4 格 / 3×3 / 5×5）
            var autoWater = new HashSet<long>();
            foreach (var d in tiles.Values)
            {
                if (d == null || string.IsNullOrEmpty(d.deco)) continue;
                if (d.deco == "SPRINKLER_1")
                {
                    autoWater.Add(Key(d.x + 1, d.y)); autoWater.Add(Key(d.x - 1, d.y));
                    autoWater.Add(Key(d.x, d.y + 1)); autoWater.Add(Key(d.x, d.y - 1));
                }
                else if (d.deco == "SPRINKLER_2" || d.deco == "SPRINKLER_3")
                {
                    int r = d.deco == "SPRINKLER_2" ? 1 : 2;
                    for (int dx = -r; dx <= r; dx++)
                        for (int dy = -r; dy <= r; dy++)
                            if (dx != 0 || dy != 0) autoWater.Add(Key(d.x + dx, d.y + dy));
                }
            }
            autoWater.Remove(Key(0, 0));
            foreach (var t in tiles.Values)
            {
                if (t == null || !t.tilled) continue;
                bool wet = rainToday || autoWater.Contains(Key(t.x, t.y));
                if (!string.IsNullOrEmpty(t.seedId) && t.stage > 0 && !t.withered)
                {
                    var def = CropService.BySeed(t.seedId);
                    bool seasonOk = greenhouse || (def != null && CropService.LikesSeason(def, newSeason));
                    if (!seasonOk)
                    {
                        t.withered = true;
                        t.watered = false;
                        witheredNow++;
                        changed = true;
                    }
                    else
                    {
                        if ((t.watered || wet) && t.growDays < def.growDays)
                        {
                            t.growDays++;
                            changed = true;
                            if (t.fertilizer == "FERT_FAST")
                            {
                                if (t.growDays < def.growDays) t.growDays++;
                                t.fertilizer = "";
                            }
                        }
                        t.stage = CropService.StageOf(def, t.growDays);
                        if (t.watered != wet) { t.watered = wet; changed = true; }
                    }
                }
                else if (t.watered != wet)
                {
                    t.watered = wet;
                    changed = true;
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
