using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    public class HouseRoomSpec
    {
        public string houseId;
        public string mapId;
        public string roomId;
        public string title;
        public string labelText;
        public Vector2 center;
        public bool bakedRoom;        // true = 场景里已有房间（归庐室内），不重建
        public Vector2 doorPos;
        public float doorRadius = 2.1f;
        public string doorPrompt;
        public Vector2 spawnPos;      // 出屋落点
        public string propSprite = ""; // 非空 = 运行时新增的房屋外观（林中小屋 / 花圃小院）
        public Vector2 propPos;
        public Vector2 propColSize;
        public Vector2 propColOff;
        public Vector2 labelPos;
        public Vector2[] patrol;      // 屋内活动环线（世界坐标）
        public Vector2 bedPos;        // 入睡站位（世界坐标）
    }

    /// <summary>
    /// v0.7 村民住宅室内：每处住宅在所属地图的偏移区运行时生成 22×13 室内房间（与归庐 / 店铺同一套房间机制），
    /// 并在屋外补上门（Interactable.DoorRoom）、出屋出生点与招牌；林中小屋、花圃小院没有现成建筑，运行时额外摆放外观。
    /// 室内基础家具沿用归庐布局，再按住户主题添置；住户的屋内活动环线与就寝站位也在规格表里定义。
    /// </summary>
    public static class HouseInteriorService
    {
        public const float RoomW = 22f;
        public const float RoomH = 13f;
        public const float EntryLocalY = -3.8f;
        const float ExitLocalY = -5.45f;

        static HouseRoomSpec R(string houseId, string mapId, string roomId, float cx, string title, string label,
            float doorX, float doorY, float spawnX, float spawnY, float labelX, float labelY, string prompt,
            string propSprite = "", float propY = 0f, float propW = 3.6f, float propH = 1.8f)
        {
            var sp = new HouseRoomSpec
            {
                houseId = houseId, mapId = mapId, roomId = roomId, title = title, labelText = label,
                center = new Vector2(cx, 0f),
                doorPos = new Vector2(doorX, doorY),
                doorRadius = 2.1f,
                doorPrompt = prompt,
                spawnPos = new Vector2(spawnX, spawnY),
                labelPos = new Vector2(labelX, labelY),
                propSprite = propSprite ?? "",
                patrol = new[]
                {
                    new Vector2(cx - 4.2f, 0.4f), new Vector2(cx + 0.6f, 1.0f), new Vector2(cx + 4.2f, 0.2f),
                },
                bedPos = new Vector2(cx - 7.6f, 3.2f),
            };
            if (!string.IsNullOrEmpty(sp.propSprite))
            {
                sp.propPos = new Vector2(doorX, propY);
                sp.propColSize = new Vector2(propW, propH);
                sp.propColOff = new Vector2(0f, propH * 0.5f);
            }
            return sp;
        }

        static readonly HouseRoomSpec guiluSpec = new HouseRoomSpec
        {
            houseId = "guilu", mapId = "farm", roomId = "home", title = "归庐 · 室内", labelText = "归庐",
            center = new Vector2(300f, 0f), bakedRoom = true,
            patrol = new[] { new Vector2(296.8f, 0.4f), new Vector2(299.6f, 1.6f), new Vector2(303.0f, 0.3f) },
            bedPos = new Vector2(292.4f, 3.2f),
        };

        static readonly HouseRoomSpec[] specs =
        {
            // ---------------- 招摇村（室内中心 x 300 起，间隔 40）
            R("ahe_house", "village", "ahe_house", 300f, "招摇村 · 村长老宅", "村长老宅",
                -17.5f, 7.9f, -17.5f, 6.7f, -17.5f, 12.9f, "推门进入 · 村长老宅"),
            R("asang_house", "village", "asang_house", 340f, "招摇村 · 阿桑家", "阿桑家",
                -8.0f, -12.5f, -8.0f, -13.6f, -8.0f, -6.6f, "推门进入 · 阿桑家"),
            R("liu_teacher_house", "village", "liu_teacher_house", 380f, "招摇村 · 村塾后院小屋", "柳先生家",
                16.5f, 8.1f, 16.5f, 7.0f, 16.5f, 13.5f, "推门进入 · 柳先生家"),
            R("aman_house", "village", "aman_house", 420f, "招摇村 · 花圃小院", "花圃小院",
                18.0f, 16.1f, 18.0f, 15.0f, 18.0f, 21.5f, "推门进入 · 花圃小院", "house_red", 17.0f),
            // ---------------- 青丘林（室内中心 x 300 起）
            R("cenbo_cabin", "forest", "cenbo_cabin", 300f, "青丘林 · 林中小屋", "林中小屋",
                30.2f, 13.9f, 30.2f, 12.9f, 30.2f, 20.6f, "推门进入 · 林中小屋", "hut_forest", 14.8f, 4.4f, 2.0f),
            R("fox_shrine", "forest", "fox_shrine", 340f, "青丘林 · 狐祠", "狐祠",
                -26.0f, -12.8f, -26.0f, -13.9f, -26.0f, -6.7f, "推门进入 · 狐祠"),
            // ---------------- 临川市（店铺房间占 300..500，住宅室内 540 起）
            R("liu_aunt_home", "city", "liu_aunt_home", 540f, "临川市 · 拾穗杂货后院", "柳婶家后院",
                -27.8f, 7.6f, -27.8f, 6.4f, -27.8f, 9.7f, "推门进入 · 柳婶家后院"),
            R("tie_home", "city", "tie_home", 580f, "临川市 · 铁匠铺后院", "铁叔家后院",
                -10.6f, -7.6f, -10.6f, -6.4f, -10.6f, -5.4f, "推门进入 · 铁叔家后院"),
            R("lu_home", "city", "lu_home", 620f, "临川市 · 木工坊后院", "鲁师傅家后院",
                36.8f, -7.6f, 36.8f, -6.4f, 36.8f, -5.4f, "推门进入 · 鲁师傅家后院"),
            R("shen_home", "city", "shen_home", 660f, "临川市 · 博古斋后院", "沈先生家后院",
                24.3f, 7.6f, 24.3f, 6.5f, 24.3f, 9.7f, "推门进入 · 沈先生家后院"),
            R("su_home", "city", "su_home", 700f, "临川市 · 回春堂后院", "苏先生家后院",
                -9.4f, 7.4f, -9.4f, 6.2f, -9.4f, 9.5f, "推门进入 · 苏先生家后院"),
            R("heng_home", "city", "heng_home", 740f, "临川市 · 山海食肆后院", "阿蘅家后院",
                17.4f, -7.6f, 17.4f, -6.4f, 17.4f, -5.4f, "推门进入 · 阿蘅家后院"),
            R("abo_home", "city", "abo_home", 780f, "临川市 · 阿伯家", "阿伯家",
                -21.6f, 7.9f, -21.6f, 6.7f, -21.6f, 14.6f, "推门进入 · 阿伯家"),
            R("chake_home", "city", "chake_home", 820f, "临川市 · 茶座旁小院", "茶客小院",
                38.5f, 7.9f, 38.5f, 6.2f, 38.5f, 14.6f, "推门进入 · 茶客小院"),
        };

        public static HouseRoomSpec Spec(string houseId)
        {
            if (string.IsNullOrEmpty(houseId)) return null;
            if (houseId == "guilu") return guiluSpec;
            for (int i = 0; i < specs.Length; i++) if (specs[i].houseId == houseId) return specs[i];
            return null;
        }

        /// <summary>该村民此刻住处的住宅规格（阿满婚后归归庐）。</summary>
        public static HouseRoomSpec SpecOfNpc(int npc)
        {
            var h = HouseService.HomeOf(npc);
            return h != null ? Spec(h.id) : null;
        }

        public static string IndoorPlace(HouseRoomSpec spec)
        {
            if (spec == null) return "";
            return spec.bakedRoom ? spec.title : spec.title + "（屋内）";
        }

        // ------------------------------------------------------------ 运行时搭建
        /// <summary>在 MapController.Start 调用（SetupRuntimeInteractables 之后、ScheduleService.Apply 之前）。</summary>
        public static void Setup(MapController map)
        {
            if (map == null) return;
            Transform labels = map.transform.Find("WorldLabels");
            var rooms = new Dictionary<string, RoomDef>();
            for (int i = 0; i < specs.Length; i++)
            {
                var sp = specs[i];
                if (sp.mapId != map.mapId || rooms.ContainsKey(sp.roomId)) continue;
                RoomDef room = null;
                if (sp.bakedRoom)
                {
                    foreach (var r in map.GetComponentsInChildren<RoomDef>(true))
                        if (r != null && r.id == sp.roomId) { room = r; break; }
                }
                if (room == null) room = BuildRoom(map, sp);
                rooms[sp.roomId] = room;
                BuildExterior(map, sp, room, labels);
            }
        }

        static GameObject AddProp(Transform parent, string sprite, float wx, float wy,
            float colW = 0f, float colH = 0f, float colOffY = 0f, float scale = 1f)
        {
            var go = new GameObject(sprite);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(wx, wy, 0f);
            if (!Mathf.Approximately(scale, 1f)) go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PixelArt.Prop(sprite);
            sr.sortingOrder = 1000 + Mathf.RoundToInt(-wy * 100f);
            if (colW > 0f && colH > 0f)
            {
                var col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(colW, colH);
                col.offset = new Vector2(0f, colOffY);
            }
            return go;
        }

        static RoomDef BuildRoom(MapController map, HouseRoomSpec sp)
        {
            var go = new GameObject("Room_" + sp.roomId);
            go.transform.SetParent(map.transform, false);
            go.transform.position = new Vector3(sp.center.x, sp.center.y, 0f);
            var floor = new GameObject("Floor");
            floor.transform.SetParent(go.transform, false);
            var fsr = floor.AddComponent<SpriteRenderer>();
            fsr.sprite = PixelArt.Ground("room_home");
            fsr.sortingOrder = -10000;

            var room = go.AddComponent<RoomDef>();
            room.id = sp.roomId;
            room.title = sp.title;
            room.center = sp.center;
            room.size = new Vector2(RoomW, RoomH);
            room.entryPos = new Vector2(sp.center.x, sp.center.y + EntryLocalY);
            room.outdoorSpawnId = "HouseOut_" + sp.roomId;
            room.orthoSize = 6f;
            room.isShop = false;
            room.shopId = "";

            var rp = go.transform;
            float cx = sp.center.x, cy = sp.center.y;

            // 基础布局沿用归庐室内；中央留出空当给住户走动（活动环线 y≈0.2–1.0）
            AddProp(rp, "bed", cx - 7.6f, cy + 3.4f, 4.0f, 1.5f, 0.75f);
            AddProp(rp, "table_tea", cx - 0.4f, cy - 1.4f, 1.8f, 0.8f, 0.4f);
            AddProp(rp, "chair", cx - 2.3f, cy - 1.4f, 1.1f, 0.5f, 0.25f);
            AddProp(rp, "chair", cx + 1.5f, cy - 1.4f, 1.1f, 0.5f, 0.25f);
            AddProp(rp, "stool", cx + 4.6f, cy - 2.9f, 0.9f, 0.4f, 0.2f);
            AddProp(rp, "rug", cx + 3.8f, cy + 0.9f);
            AddProp(rp, "wall_scroll", cx + 3.6f, cy + 3.8f, 0f, 0f, 0f, 0.75f);
            AddProp(rp, "plant_pot", cx + 9.9f, cy - 4.8f, 0.9f, 0.45f, 0.2f);
            BuildThemeProps(rp, sp.houseId, cx, cy);

            var exitGo = new GameObject("DoorExit_" + sp.roomId);
            exitGo.transform.SetParent(rp, false);
            exitGo.transform.position = new Vector3(cx, cy + ExitLocalY, 0f);
            var col = exitGo.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(3.6f, 1.7f);
            var exit = exitGo.AddComponent<MapExit>();
            exit.sameSceneRoom = true;
            return room;
        }

        // 主题家具只摆在左墙（x ≤ -5.5）/ 右墙（x ≥ 5.2）/ 后排（y ≥ 3.3）或前角，不挡中央走道
        static void BuildThemeProps(Transform rp, string houseId, float cx, float cy)
        {
            switch (houseId)
            {
                case "ahe_house":   // 村长老宅：灶台、碗柜、屏风
                    AddProp(rp, "cabinet", cx - 9.5f, cy + 4.9f, 1.5f, 0.8f, 0.4f);
                    AddProp(rp, "stove", cx - 9.1f, cy + 1.2f, 2.7f, 0.7f, 0.35f, 0.85f);
                    AddProp(rp, "screen", cx - 3.0f, cy + 3.9f, 3.0f, 0.5f, 0.25f, 0.8f);
                    AddProp(rp, "crate", cx - 8.8f, cy - 2.2f, 0.75f, 0.45f, 0.22f);
                    break;
                case "cenbo_cabin": // 林中小屋：工作台、柴垛、木桶
                    AddProp(rp, "cabinet", cx - 9.5f, cy + 4.9f, 1.5f, 0.8f, 0.4f);
                    AddProp(rp, "stove", cx - 9.1f, cy + 1.2f, 2.7f, 0.7f, 0.35f, 0.85f);
                    AddProp(rp, "workbench", cx + 7.4f, cy + 4.0f, 4.4f, 1.2f, 0.6f);
                    AddProp(rp, "log", cx - 8.6f, cy - 2.6f);
                    AddProp(rp, "barrel", cx - 9.7f, cy - 1.4f, 0.62f, 0.45f, 0.22f);
                    AddProp(rp, "crate", cx - 7.8f, cy - 3.4f, 0.75f, 0.45f, 0.22f);
                    break;
                case "asang_house": // 阿桑家：药柜、晾药架、盆栽
                    AddProp(rp, "cabinet", cx - 9.5f, cy + 4.9f, 1.5f, 0.8f, 0.4f);
                    AddProp(rp, "shelf_medicine", cx + 7.2f, cy + 4.6f, 4.4f, 1.0f, 0.5f);
                    AddProp(rp, "herb_plot", cx + 7.2f, cy - 3.4f, 3.6f, 1.0f, 0.5f);
                    AddProp(rp, "plant_pot", cx - 9.6f, cy - 0.6f, 0.9f, 0.45f, 0.2f);
                    break;
                case "liu_teacher_house": // 村塾后院小屋：书架、书案、挂轴
                    AddProp(rp, "cabinet", cx - 9.5f, cy + 4.9f, 1.5f, 0.8f, 0.4f);
                    AddProp(rp, "bookcase", cx + 8.6f, cy + 4.2f, 1.5f, 0.8f, 0.4f);
                    AddProp(rp, "desk_book", cx + 5.4f, cy + 3.5f, 3.8f, 1.3f, 0.65f);
                    AddProp(rp, "wall_scroll", cx - 4.4f, cy + 3.8f, 0f, 0f, 0f, 0.75f);
                    break;
                case "aman_house":  // 花圃小院：花圃、屏风、盆栽
                    AddProp(rp, "screen", cx - 3.0f, cy + 3.9f, 3.0f, 0.5f, 0.25f, 0.8f);
                    AddProp(rp, "flower_bed", cx - 8.6f, cy - 1.8f, 2.4f, 0.6f, 0.3f);
                    AddProp(rp, "flower_bed", cx - 8.4f, cy - 3.6f, 2.4f, 0.6f, 0.3f);
                    AddProp(rp, "plant_pot", cx + 9.6f, cy + 0.8f, 0.9f, 0.45f, 0.2f);
                    AddProp(rp, "flower_purple", cx - 5.6f, cy - 1.0f);
                    AddProp(rp, "flower_pink", cx - 6.2f, cy - 1.2f);
                    break;
                case "fox_shrine":  // 狐祠：屏风、挂轴、花丛
                    AddProp(rp, "screen", cx - 3.0f, cy + 3.9f, 3.0f, 0.5f, 0.25f, 0.8f);
                    AddProp(rp, "wall_scroll", cx - 4.4f, cy + 3.8f, 0f, 0f, 0f, 0.75f);
                    AddProp(rp, "plant_pot", cx - 9.6f, cy + 0.6f, 0.9f, 0.45f, 0.2f);
                    AddProp(rp, "plant_pot", cx + 9.6f, cy + 2.2f, 0.9f, 0.45f, 0.2f);
                    AddProp(rp, "flower_purple", cx - 6.4f, cy - 2.4f);
                    AddProp(rp, "flower_pink", cx - 7.2f, cy - 2.8f);
                    AddProp(rp, "flower_white", cx + 6.0f, cy - 3.8f);
                    break;
                case "liu_aunt_home": // 拾穗杂货后院：货架、酱罐架、灶台
                    AddProp(rp, "stove", cx - 9.1f, cy + 1.2f, 2.7f, 0.7f, 0.35f, 0.85f);
                    AddProp(rp, "shelf_goods", cx + 7.2f, cy + 4.6f, 4.4f, 1.0f, 0.5f);
                    AddProp(rp, "shelf_jars", cx + 7.4f, cy - 1.2f, 4.4f, 1.0f, 0.5f);
                    AddProp(rp, "crate", cx - 8.8f, cy - 2.4f, 0.75f, 0.45f, 0.22f);
                    AddProp(rp, "barrel", cx - 8.0f, cy - 3.4f, 0.62f, 0.45f, 0.22f);
                    break;
                case "tie_home":    // 铁匠铺后院：锻炉、铁砧工作台、木桶
                    AddProp(rp, "furnace", cx + 7.4f, cy + 3.8f, 4.2f, 1.4f, 0.7f);
                    AddProp(rp, "workbench", cx + 7.4f, cy - 2.2f, 4.4f, 1.2f, 0.6f);
                    AddProp(rp, "barrel", cx - 9.6f, cy - 1.4f, 0.62f, 0.45f, 0.22f);
                    AddProp(rp, "barrel", cx - 8.8f, cy - 2.6f, 0.62f, 0.45f, 0.22f);
                    AddProp(rp, "crate", cx - 7.8f, cy - 3.6f, 0.75f, 0.45f, 0.22f);
                    break;
                case "lu_home":     // 木工坊后院：工作台、料架、原木
                    AddProp(rp, "workbench", cx + 7.2f, cy + 4.0f, 4.4f, 1.2f, 0.6f);
                    AddProp(rp, "shelf_jars", cx + 7.4f, cy - 1.2f, 4.4f, 1.0f, 0.5f);
                    AddProp(rp, "log", cx - 8.8f, cy - 2.2f);
                    AddProp(rp, "log", cx - 8.0f, cy - 3.4f);
                    AddProp(rp, "crate", cx - 9.4f, cy - 3.2f, 0.75f, 0.45f, 0.22f);
                    break;
                case "shen_home":   // 博古斋后院：卷轴架、多宝柜、屏风
                    AddProp(rp, "cabinet", cx - 9.5f, cy + 4.9f, 1.5f, 0.8f, 0.4f);
                    AddProp(rp, "shelf_scroll", cx + 7.2f, cy + 4.6f, 4.4f, 1.0f, 0.5f);
                    AddProp(rp, "cabinet", cx + 8.6f, cy + 0.8f, 1.5f, 0.8f, 0.4f);
                    AddProp(rp, "screen", cx - 3.0f, cy + 3.9f, 3.0f, 0.5f, 0.25f, 0.8f);
                    break;
                case "su_home":     // 回春堂后院：药柜、晾药架、药圃
                    AddProp(rp, "cabinet", cx - 9.5f, cy + 4.9f, 1.5f, 0.8f, 0.4f);
                    AddProp(rp, "shelf_medicine", cx + 7.2f, cy + 4.6f, 4.4f, 1.0f, 0.5f);
                    AddProp(rp, "herb_plot", cx + 7.2f, cy - 3.4f, 3.6f, 1.0f, 0.5f);
                    AddProp(rp, "plant_pot", cx - 9.6f, cy - 0.4f, 0.9f, 0.45f, 0.2f);
                    break;
                case "heng_home":   // 山海食肆后院：灶台、酱罐架、蒸笼、米缸
                    AddProp(rp, "stove", cx - 9.1f, cy + 1.2f, 2.7f, 0.7f, 0.35f, 0.85f);
                    AddProp(rp, "shelf_jars", cx + 7.2f, cy + 4.6f, 4.4f, 1.0f, 0.5f);
                    AddProp(rp, "steamer", cx + 7.4f, cy - 3.4f, 3.6f, 1.2f, 0.6f);
                    AddProp(rp, "rice_jar", cx + 9.9f, cy + 1.6f, 1.0f, 0.55f, 0.25f);
                    AddProp(rp, "barrel", cx - 9.6f, cy - 1.2f, 0.62f, 0.45f, 0.22f);
                    break;
                case "abo_home":    // 阿伯家：灶台、碗柜、米缸、屏风
                    AddProp(rp, "cabinet", cx - 9.5f, cy + 4.9f, 1.5f, 0.8f, 0.4f);
                    AddProp(rp, "stove", cx - 9.1f, cy + 1.2f, 2.7f, 0.7f, 0.35f, 0.85f);
                    AddProp(rp, "screen", cx - 3.0f, cy + 3.9f, 3.0f, 0.5f, 0.25f, 0.8f);
                    AddProp(rp, "rice_jar", cx + 9.9f, cy + 1.6f, 1.0f, 0.55f, 0.25f);
                    AddProp(rp, "crate", cx - 8.8f, cy - 2.4f, 0.75f, 0.45f, 0.22f);
                    break;
                case "chake_home":  // 茶客小院：茶柜、屏风、盆栽
                    AddProp(rp, "cabinet", cx - 9.5f, cy + 4.9f, 1.5f, 0.8f, 0.4f);
                    AddProp(rp, "cabinet", cx + 9.0f, cy + 4.6f, 1.5f, 0.8f, 0.4f);
                    AddProp(rp, "screen", cx - 3.0f, cy + 3.9f, 3.0f, 0.5f, 0.25f, 0.8f);
                    AddProp(rp, "plant_pot", cx - 9.6f, cy - 1.0f, 0.9f, 0.45f, 0.2f);
                    break;
            }
        }

        static void BuildExterior(MapController map, HouseRoomSpec sp, RoomDef room, Transform labels)
        {
            // 林中小屋 / 花圃小院：场景里没有现成建筑，补一栋
            if (!string.IsNullOrEmpty(sp.propSprite))
            {
                var hg = new GameObject("House_" + sp.houseId);
                hg.transform.SetParent(map.transform, false);
                hg.transform.position = new Vector3(sp.propPos.x, sp.propPos.y, 0f);
                var sr = hg.AddComponent<SpriteRenderer>();
                sr.sprite = PixelArt.Prop(sp.propSprite);
                sr.sortingOrder = 1000 + Mathf.RoundToInt(-sp.propPos.y * 100f);
                if (sp.propColSize != Vector2.zero)
                {
                    var c = hg.AddComponent<BoxCollider2D>();
                    c.size = sp.propColSize;
                    c.offset = sp.propColOff;
                }
            }

            // 门
            var door = new GameObject("Door_" + sp.houseId);
            door.transform.SetParent(map.transform, false);
            door.transform.position = new Vector3(sp.doorPos.x, sp.doorPos.y, 0f);
            var it = door.AddComponent<Interactable>();
            it.kind = InteractKind.DoorRoom;
            it.room = room;
            it.prompt = sp.doorPrompt;
            it.title = sp.labelText;
            it.radius = sp.doorRadius;

            // 出屋出生点
            string spawnId = "HouseOut_" + sp.roomId;
            bool has = false;
            foreach (var s in map.GetComponentsInChildren<SpawnPoint>(true))
                if (s != null && s.id == spawnId) { has = true; break; }
            if (!has)
            {
                var spRoot = map.transform.Find("SpawnPoints");
                if (spRoot == null) spRoot = map.transform;
                var sg = new GameObject("Spawn_" + spawnId);
                sg.transform.SetParent(spRoot, false);
                sg.transform.position = new Vector3(sp.spawnPos.x, sp.spawnPos.y, 0f);
                sg.AddComponent<SpawnPoint>().id = spawnId;
            }

            // 屋外招牌
            if (labels != null)
            {
                var txt = UIFactory.CenterText(labels, "HouseTag_" + sp.roomId, sp.labelText, 26, Palette.ParchmentLight,
                    TextAnchor.MiddleCenter, Vector2.zero, new Vector2(520f, 90f), AppFonts.UI, shadow: true);
                txt.fontStyle = FontStyle.Bold;
                txt.rectTransform.anchoredPosition = sp.labelPos / 0.02f;
            }
        }
    }
}
