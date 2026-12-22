using UnityEditor.SceneManagement;
using UnityEngine;

namespace Shanhai.EditorTools
{
    public static partial class SceneBaker
    {
        // ============================================================ 青禾农场 Farm（96×60）
        public static void BakeFarmScene()
        {
            PropCounts.Clear();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var font = BakeFont();

            var cam = CreateCamera();
            var camMin = new Vector2(-48f, -30f);
            var camMax = new Vector2(48f, 30f);
            var pMin = new Vector2(-46.2f, -28.2f);
            var pMax = new Vector2(46.2f, 28.2f);
            var map = CreateMapRoot("farm", "青禾农场", camMin, camMax, pMin, pMax, cam, out CameraFollow2D follow, out Transform mapRoot);

            AddGround(mapRoot, "farm_ground");

            var props = new GameObject("Props").transform;
            props.SetParent(mapRoot, false);
            var npcsRoot = new GameObject("NPCs").transform;
            npcsRoot.SetParent(mapRoot, false);
            var labels = CreateWorldLabelsRoot(mapRoot, cam);
            var roomsRoot = new GameObject("Rooms").transform;
            roomsRoot.SetParent(mapRoot, false);
            var exits = new GameObject("Exits").transform;
            exits.SetParent(mapRoot, false);
            var spawns = new GameObject("SpawnPoints").transform;
            spawns.SetParent(mapRoot, false);

            // ---------- 归庐老宅外观（西北）与前院 ----------
            AddProp(props, "house_farm", new Vector2(-34f, 19.0f), new Vector2(10.6f, 2.4f), new Vector2(0f, 1.2f));
            AddProp(props, "well_old", new Vector2(-37.3f, 13.5f), new Vector2(1.3f, 0.75f), new Vector2(0f, 0.38f));
            AddProp(props, "bench", new Vector2(-28.6f, 13.0f), new Vector2(1.6f, 0.6f), new Vector2(0f, 0.3f));
            AddProp(props, "flower_bed", new Vector2(-29.0f, 17.1f), Vector2.zero, Vector2.zero);
            AddProp(props, "flower_bed", new Vector2(-38.9f, 17.2f), Vector2.zero, Vector2.zero);
            AddProp(props, "lantern", new Vector2(-31.6f, 18.3f), Vector2.zero, Vector2.zero);
            AddProp(props, "lantern", new Vector2(-36.4f, 18.3f), Vector2.zero, Vector2.zero);
            AddProp(props, "lantern", new Vector2(-26.4f, 16.4f), Vector2.zero, Vector2.zero);
            AddProp(props, "lantern", new Vector2(-42.0f, 15.8f), Vector2.zero, Vector2.zero);
            AddProp(props, "tree_oak", new Vector2(-41.6f, 19.8f), new Vector2(0.7f, 0.5f), new Vector2(0f, 0.25f));
            AddProp(props, "tree_birch", new Vector2(-26.8f, 19.8f), new Vector2(0.5f, 0.4f), new Vector2(0f, 0.2f));

            // ---------- 归庐室内（同场景偏移区房间，中心 (300, 0)） ----------
            var homeCenter = new Vector2(300f, 0f);
            var home = CreateRoomBase(roomsRoot, "home", "归庐 · 室内", homeCenter, "room_home", "FromHomeRoom",
                new Vector2(300f, -3.8f), false, "");
            var hr = home.transform;
            AddProp(hr, "bed", new Vector2(292.4f, 3.4f), new Vector2(4.0f, 1.5f), new Vector2(0f, 0.75f));
            var bedIt = AddInteract(hr, "Bed", new Vector2(292.4f, 2.4f), InteractKind.Rest, "床铺 · 休息（回满气血与体力）", 2.6f);
            bedIt.restTitle = "归庐 · 休息";
            bedIt.restToast = "一觉醒来，气血与体力已回满。采集点与博古斋回流柜都已刷新。";

            AddProp(hr, "desk_book", new Vector2(307.4f, 3.3f), new Vector2(3.8f, 1.3f), new Vector2(0f, 0.65f));
            var deskIt = AddInteract(hr, "BookDesk", new Vector2(307.4f, 2.4f), InteractKind.BookDesk, "翻开《山海经录》", 2.6f);
            deskIt.grantItem = "QST_NOTEBOOK";
            deskIt.grantItem2 = "CURI_TALLY";
            deskIt.grantFlag = "desk_first";
            deskIt.targetScene = "Village";
            deskIt.targetSpawnId = "FromHome";
            deskIt.caption = "翻开了《山海经录》…";

            AddProp(hr, "bookcase", new Vector2(309.7f, 4.8f), new Vector2(1.5f, 0.8f), new Vector2(0f, 0.4f));
            var shelfIt = AddInteract(hr, "Bookshelf", new Vector2(309.7f, 3.6f), InteractKind.Dialogue, "查看 · 书架", 2.0f);
            shelfIt.title = "旧书架";
            shelfIt.text = "架上多是祖父留下的旧书，书脊上蒙着薄灰。最上层空着一格，大小正好放得下一本厚书。";

            AddProp(hr, "cabinet", new Vector2(290.5f, 4.9f), new Vector2(1.5f, 0.8f), new Vector2(0f, 0.4f));
            AddProp(hr, "table_tea", new Vector2(299.6f, -1.4f), new Vector2(1.8f, 0.8f), new Vector2(0f, 0.4f));
            // ---- v0.2 新增家具（8 件新美术：地毯 / 木椅×2 / 圆凳 / 屏风 / 挂轴 / 灶台 / 盆栽 / 米缸）
            AddProp(hr, "rug", new Vector2(303.8f, 0.9f), Vector2.zero, Vector2.zero);
            AddProp(hr, "chair", new Vector2(297.7f, -1.4f), new Vector2(1.1f, 0.5f), new Vector2(0f, 0.25f));
            AddProp(hr, "chair", new Vector2(301.5f, -1.4f), new Vector2(1.1f, 0.5f), new Vector2(0f, 0.25f));
            AddProp(hr, "stool", new Vector2(304.6f, -2.9f), new Vector2(0.9f, 0.4f), new Vector2(0f, 0.2f));
            AddProp(hr, "screen", new Vector2(297.0f, 3.9f), new Vector2(3.0f, 0.5f), new Vector2(0f, 0.25f), 0.8f);
            AddProp(hr, "wall_scroll", new Vector2(303.6f, 3.7f), Vector2.zero, Vector2.zero, 0.75f);
            AddProp(hr, "stove", new Vector2(290.9f, 1.2f), new Vector2(2.7f, 0.7f), new Vector2(0f, 0.35f), 0.85f);
            AddProp(hr, "plant_pot", new Vector2(310.2f, -4.8f), new Vector2(0.9f, 0.45f), new Vector2(0f, 0.2f));
            AddProp(hr, "rice_jar", new Vector2(310.0f, 1.9f), new Vector2(1.0f, 0.55f), new Vector2(0f, 0.25f));
            AddRoomExit(hr, "DoorExit_Home", new Vector2(300f, -5.45f), new Vector2(3.6f, 1.7f));

            var doorHome = AddInteract(props, "Door_Home", new Vector2(-34f, 18.1f), InteractKind.DoorRoom, "推门进入 · 归庐", 2.1f);
            doorHome.room = home;

            // ---------- 待垦农田围栏（西门在 y≈5.6） ----------
            for (float x = -5f; x <= 37.01f; x += 2f)
            {
                AddProp(props, "fence_h", new Vector2(x, 14.2f), new Vector2(1.9f, 0.45f), new Vector2(0f, 0.25f));
                AddProp(props, "fence_h", new Vector2(x, -12.2f), new Vector2(1.9f, 0.45f), new Vector2(0f, 0.25f));
            }
            for (float y = -11f; y <= 13.01f; y += 1.5f)
            {
                AddProp(props, "fence_v", new Vector2(38.2f, y), new Vector2(0.4f, 1.4f), new Vector2(0f, 0.7f));
                if (y > 3.0f && y < 7.5f) continue;   // 西门缺口
                AddProp(props, "fence_v", new Vector2(-6.2f, y), new Vector2(0.4f, 1.4f), new Vector2(0f, 0.7f));
            }

            // 农田内的老水井 / 谷仓 / 工具棚（预留展示）
            AddProp(props, "well_old", new Vector2(16f, 2.2f), new Vector2(1.3f, 0.75f), new Vector2(0f, 0.38f));
            var fieldWell = AddInteract(props, "OldFieldWell", new Vector2(16f, 3.4f), InteractKind.Dialogue, "查看 · 老水井", 1.8f);
            fieldWell.title = "老水井";
            fieldWell.text = "井台的石沿被磨得发亮，井水清冽。等农田开垦出来，这里就是灌溉的水源。";
            AddProp(props, "barn", new Vector2(32f, 8.0f), new Vector2(5.6f, 2.2f), new Vector2(0f, 1.1f));
            AddProp(props, "shed", new Vector2(-2.5f, 11.0f), new Vector2(4.4f, 1.8f), new Vector2(0f, 0.9f));

            // ---------- 西南竹塘 ----------
            AddPondCollider(props, "PondCollider", new Vector2(-41.8f, -17.0f), new Vector2(10.6f, 6.5f));

            // ---------- 南侧乡道与公交站 ----------
            AddProp(props, "bus_stop", new Vector2(12.4f, -23.8f), new Vector2(1.8f, 0.7f), new Vector2(0f, 0.35f));
            AddProp(props, "bench", new Vector2(14.6f, -23.8f), new Vector2(1.6f, 0.6f), new Vector2(0f, 0.3f));
            AddProp(props, "lamp_post", new Vector2(7.6f, -24.0f), new Vector2(0.35f, 0.35f), new Vector2(0f, 0.17f));
            AddProp(props, "sign", new Vector2(11.2f, -22.9f), Vector2.zero, Vector2.zero);
            // 乡道行道树（装饰）
            foreach (var p in new[]
                     {
                         new Vector2(-8f, -22.8f), new Vector2(-18f, -22.6f), new Vector2(22f, -23.0f),
                         new Vector2(33f, -22.6f), new Vector2(-29f, -22.8f), new Vector2(41f, -22.8f)
                     })
                AddProp(props, "tree_pine", p, new Vector2(0.7f, 0.5f), new Vector2(0f, 0.25f));

            // ---------- 资源节点：普通树 18（含竹林边的树）、竹 6、大木桩 2、岩石 22、大岩石 4、杂草 24、采集点 8 ----------
            // 北坡林地树 10
            var northTrees = new (float x, float y, string v)[]
            {
                (-22f, 22.5f, "pine"), (-16f, 24.5f, "birch"), (-9.5f, 22.0f, "pine"), (-3.0f, 25.0f, "pine"),
                (4.0f, 22.5f, "birch"), (10.5f, 24.8f, "pine"), (17.0f, 22.0f, "birch"), (23.5f, 25.2f, "pine"),
                (30.0f, 22.5f, "pine"), (37.0f, 24.5f, "birch")
            };
            foreach (var t in northTrees) AddNode(props, "tree_" + t.v, new Vector2(t.x, t.y), NodeKind.Tree, false, t.v);
            // 竹塘边 2 + 林缘 2
            AddNode(props, "tree_birch", new Vector2(-29.0f, -10.2f), NodeKind.Tree, false, "birch");
            AddNode(props, "tree_pine", new Vector2(-45.4f, -22.8f), NodeKind.Tree, false, "pine");
            AddNode(props, "tree_pine", new Vector2(41.6f, -8.0f), NodeKind.Tree, false, "pine");
            AddNode(props, "tree_oak", new Vector2(42.6f, -17.0f), NodeKind.Tree, false, "oak");
            // 田内树苗 4（清理后不再生）
            var fieldTrees = new (float x, float y)[]
            {
                (2.0f, 10.0f), (12.5f, 10.8f), (26.0f, -4.0f), (34.0f, 1.0f)
            };
            foreach (var t in fieldTrees)
                AddNode(props, "tree_birch", new Vector2(t.x, t.y), NodeKind.Tree, false, "birch", farmField: true);

            // 竹塘竹林 6（竹子节点：青竹 + 纤维）
            var bamboos = new (float x, float y)[]
            {
                (-36.0f, -13.4f), (-35.8f, -20.8f), (-40.6f, -21.8f),
                (-45.8f, -20.0f), (-46.6f, -14.0f), (-42.4f, -11.4f)
            };
            foreach (var b in bamboos) AddNode(props, "bamboo", new Vector2(b.x, b.y), NodeKind.Bamboo, false);

            // 大木桩 / 倒木 2（一次性）
            AddNode(props, "log", new Vector2(6.0f, -8.0f), NodeKind.BigStump, false, "log", farmField: true);
            AddNode(props, "stump", new Vector2(41.4f, 4.0f), NodeKind.BigStump, false, "", false, 1.9f);

            // 岩石 22（田内 14 + 北坡 4 + 竹塘边 4）
            var rocks = new (float x, float y)[]
            {
                (0.5f, -4.0f), (6.5f, -1.5f), (11.0f, -5.5f), (17.5f, -3.0f), (22.0f, -7.5f), (28.5f, -2.0f),
                (34.5f, -6.0f), (20.0f, -10.0f), (29.0f, 4.8f), (35.0f, 11.0f), (9.0f, -10.0f), (-2.0f, -8.5f),
                (14.5f, 8.6f), (24.0f, 11.5f),
                (-19.0f, 25.6f), (-1.0f, 26.6f), (7.5f, 26.9f), (27.0f, 26.4f),
                (-33.0f, -11.6f), (-28.0f, -18.4f), (-38.6f, -22.6f), (-44.6f, -9.8f)
            };
            foreach (var r in rocks) AddNode(props, "rock", new Vector2(r.x, r.y), NodeKind.Rock, false);

            // 大岩石 4（北坡林地，一次性）
            AddNode(props, "rock", new Vector2(-12.5f, 26.2f), NodeKind.BigRock, false, "", false, 2.2f);
            AddNode(props, "rock", new Vector2(14.0f, 26.8f), NodeKind.BigRock, false, "", false, 2.2f);
            AddNode(props, "rock", new Vector2(-24.5f, 26.4f), NodeKind.BigRock, false, "", false, 2.2f);
            AddNode(props, "rock", new Vector2(21.0f, 27.0f), NodeKind.BigRock, false, "", false, 2.2f);

            // 杂草 24（田内 15 + 田外 9；田内清理后不再生）
            var fieldWeeds = new[]
            {
                new Vector2(3.0f, -0.5f), new Vector2(8.5f, -3.5f), new Vector2(14.0f, -1.0f), new Vector2(19.5f, 0.5f),
                new Vector2(25.5f, -4.5f), new Vector2(31.0f, 1.5f), new Vector2(36.0f, -2.5f), new Vector2(5.0f, -6.5f),
                new Vector2(12.0f, -8.5f), new Vector2(18.0f, -6.5f), new Vector2(26.0f, -9.5f), new Vector2(33.5f, -4.5f),
                new Vector2(1.5f, 8.8f), new Vector2(7.5f, 11.5f), new Vector2(19.0f, 11.5f)
            };
            for (int i = 0; i < fieldWeeds.Length; i++)
                AddNode(props, i % 2 == 0 ? "fern" : "grass_tuft", fieldWeeds[i], NodeKind.Weed, false, "", farmField: true);
            var wildWeeds = new[]
            {
                new Vector2(-20.0f, 21.0f), new Vector2(-11.0f, 20.4f), new Vector2(6.5f, 20.2f), new Vector2(26.0f, 20.6f),
                new Vector2(-31.6f, -9.4f), new Vector2(-40.6f, -10.2f), new Vector2(-41.0f, -23.4f), new Vector2(-26.4f, -21.6f),
                new Vector2(43.4f, -12.0f)
            };
            for (int i = 0; i < wildWeeds.Length; i++)
                AddNode(props, i % 2 == 0 ? "fern" : "grass_tuft", wildWeeds[i], NodeKind.Weed, false);

            // 采集点 8（竹塘 3 + 林地 3 + 院角 2）
            AddForage(props, "fern", new Vector2(-31.2f, -10.4f), PoolFarm);
            AddForage(props, "flower_yellow", new Vector2(-41.6f, -22.2f), PoolFarm);
            AddForage(props, "flower_pink", new Vector2(-36.0f, -21.4f), PoolFarm);
            AddForage(props, "flower_white", new Vector2(-34.8f, -14.2f), null, null, 0f, "MAT_YPEI");   // 竹塘东岸 · 育沛
            AddForage(props, "flower_white", new Vector2(-25.5f, 24.0f), PoolFarm);
            AddForage(props, "mushroom_brown", new Vector2(1.0f, 20.9f), PoolFarm);
            AddForage(props, "flower_purple", new Vector2(20.2f, 24.0f), PoolFarm);
            AddForage(props, "flower_yellow", new Vector2(-38.6f, 11.9f), PoolFarm);
            AddForage(props, "flower_red", new Vector2(-27.2f, 15.4f), PoolFarm);

            // ---------- 北坡林缘与院角装饰树 ----------
            foreach (var p in new[]
                     {
                         new Vector2(-45.4f, 23.0f), new Vector2(-39.0f, 22.6f), new Vector2(-28.0f, 22.8f),
                         new Vector2(-18.5f, 27.4f), new Vector2(-6.0f, 27.6f), new Vector2(2.0f, 27.2f),
                         new Vector2(9.0f, 27.6f), new Vector2(16.0f, 23.0f), new Vector2(28.0f, 27.4f),
                         new Vector2(33.5f, 22.2f), new Vector2(41.0f, 22.6f), new Vector2(45.0f, 26.8f),
                         new Vector2(44.8f, 12.6f), new Vector2(44.6f, -2.4f), new Vector2(-45.2f, 3.0f),
                         new Vector2(-45.4f, -4.0f), new Vector2(-12.0f, -22.4f), new Vector2(39.0f, -23.2f)
                     })
                AddProp(props, "tree_pine", p, new Vector2(0.7f, 0.5f), new Vector2(0f, 0.25f));

            foreach (var p in new[]
                     {
                         new Vector2(-24.0f, 11.0f), new Vector2(-28.0f, 6.6f), new Vector2(-19.0f, 3.6f),
                         new Vector2(-9.5f, 2.6f), new Vector2(-38.5f, 6.0f), new Vector2(-38.2f, -2.0f),
                         new Vector2(-26.5f, -4.0f), new Vector2(-31.5f, 0.4f), new Vector2(-8.0f, 16.6f),
                         new Vector2(4.0f, 17.6f), new Vector2(16.0f, 17.0f), new Vector2(28.0f, 17.6f),
                         new Vector2(40.0f, 17.6f), new Vector2(43.0f, 0.0f), new Vector2(-8.0f, -14.8f),
                         new Vector2(12.0f, -14.6f), new Vector2(26.0f, -14.8f), new Vector2(40.0f, -13.6f),
                         new Vector2(-2.0f, -16.0f), new Vector2(34.0f, -17.6f), new Vector2(8.0f, -19.6f),
                         new Vector2(-24.0f, -22.0f), new Vector2(-44.0f, -5.2f)
                     })
                AddProp(props, "bush", p, Vector2.zero, Vector2.zero);

            var flowerSprites = new[] { "flower_pink", "flower_yellow", "flower_white", "flower_red", "flower_purple" };
            var flowerPos = new[]
            {
                new Vector2(-41.0f, 17.4f), new Vector2(-26.0f, 17.6f), new Vector2(-30.0f, 11.8f), new Vector2(-22.0f, 13.0f),
                new Vector2(-16.0f, 15.6f), new Vector2(-10.0f, 12.6f), new Vector2(-24.4f, 18.6f), new Vector2(-38.0f, 21.0f),
                new Vector2(-18.0f, 21.6f), new Vector2(-6.0f, 21.2f), new Vector2(3.0f, 21.4f), new Vector2(11.0f, 21.0f),
                new Vector2(22.0f, 21.2f), new Vector2(31.0f, 21.4f), new Vector2(40.0f, 20.8f), new Vector2(-30.0f, -8.4f),
                new Vector2(-40.0f, -12.0f), new Vector2(-32.0f, -23.0f), new Vector2(-46.4f, -22.6f), new Vector2(0.0f, -20.5f),
                new Vector2(17.0f, -20.2f), new Vector2(29.0f, -20.4f), new Vector2(38.6f, -20.0f), new Vector2(44.0f, -14.0f)
            };
            for (int i = 0; i < flowerPos.Length; i++)
                AddProp(props, flowerSprites[i % flowerSprites.Length], flowerPos[i], Vector2.zero, Vector2.zero);

            foreach (var p in new[]
                     {
                         new Vector2(-24.0f, 13.0f), new Vector2(-14.0f, 14.0f), new Vector2(-9.0f, 17.0f),
                         new Vector2(-18.0f, 10.6f), new Vector2(-28.0f, 2.0f), new Vector2(-25.0f, -6.6f),
                         new Vector2(-41.0f, 2.0f), new Vector2(-42.0f, -6.6f), new Vector2(-31.0f, -8.0f),
                         new Vector2(2.0f, 16.8f), new Vector2(12.0f, 17.4f), new Vector2(24.0f, 16.6f),
                         new Vector2(36.0f, 17.2f), new Vector2(43.0f, 7.6f), new Vector2(-4.0f, -15.4f),
                         new Vector2(9.0f, -15.8f), new Vector2(22.0f, -15.6f), new Vector2(35.0f, -15.0f),
                         new Vector2(-16.0f, -18.6f), new Vector2(18.0f, -21.4f), new Vector2(28.0f, -24.4f),
                         new Vector2(-10.0f, 26.4f), new Vector2(19.0f, 26.8f), new Vector2(34.0f, 26.6f)
                     })
                AddProp(props, "grass_tuft", p, Vector2.zero, Vector2.zero);

            // ---------- 场景文字 ----------
            AddWorldLabel(labels, "Label_Home", new Vector2(-34f, 27.8f), "归 庐", font, 36, Palette.GoldLight);
            AddWorldLabel(labels, "Label_Field", new Vector2(16f, 15.4f), "待垦农田", font, 30, Palette.ParchmentLight);
            AddWorldLabel(labels, "Label_Bus", new Vector2(6.6f, -21.4f), "公交站 · 前往临川市", font, 32, Palette.GoldLight);
            AddWorldLabel(labels, "Label_Pond", new Vector2(-41.8f, -11.6f), "竹塘", font, 30, Palette.ParchmentLight);
            AddWorldLabel(labels, "Label_Wood", new Vector2(-12f, 20.2f), "北坡林地", font, 30, Palette.ParchmentLight);

            // ---------- 玩家 ----------
            var player = CreatePlayer(mapRoot, new Vector2(-34f, 15.2f), pMin, pMax);

            // ---------- 出口 / 出生点 ----------
            AddExit(exits, "Exit_ToCity", new Vector2(10.0f, -25.2f), new Vector2(3.6f, 3.0f), "City", "FromFarm", "乘公交前往临川市…");

            AddSpawn(spawns, "Spawn_Default", new Vector2(-34f, 15.2f));
            AddSpawn(spawns, "Spawn_FromBook", new Vector2(-34f, 14.4f));
            AddSpawn(spawns, "Spawn_FromHomeRoom", new Vector2(-34f, 15.4f));
            AddSpawn(spawns, "Spawn_FromCity", new Vector2(12.6f, -24.6f));

            FinalizeMap(map, mapRoot, player, follow, cam, font, "title_farm", WorldHint);

            EditorSceneManager.SaveScene(scene, ProjectSetup.FarmScenePath);
            Debug.Log("[山海经录] 已生成青禾农场场景: " + ProjectSetup.FarmScenePath);
        }

        // ============================================================ 临川市·东门老街 City（112×64）
        public static void BakeCityScene()
        {
            PropCounts.Clear();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var font = BakeFont();

            var cam = CreateCamera();
            var camMin = new Vector2(-56f, -32f);
            var camMax = new Vector2(56f, 32f);
            var pMin = new Vector2(-54.2f, -30.2f);
            var pMax = new Vector2(54.2f, 30.2f);
            var map = CreateMapRoot("city", "临川市 · 东门老街", camMin, camMax, pMin, pMax, cam, out CameraFollow2D follow, out Transform mapRoot);

            AddGround(mapRoot, "city_ground");

            var props = new GameObject("Props").transform;
            props.SetParent(mapRoot, false);
            var npcsRoot = new GameObject("NPCs").transform;
            npcsRoot.SetParent(mapRoot, false);
            var labels = CreateWorldLabelsRoot(mapRoot, cam);
            var roomsRoot = new GameObject("Rooms").transform;
            roomsRoot.SetParent(mapRoot, false);
            var exits = new GameObject("Exits").transform;
            exits.SetParent(mapRoot, false);
            var spawns = new GameObject("SpawnPoints").transform;
            spawns.SetParent(mapRoot, false);

            // ---------- 六家店铺（北侧门朝南 / 南侧门朝北，均用 Interactable 按 E 进室内） ----------
            // 店铺位置与顺序与 ShopCatalog.Ids 对应：grocery, smith, carpenter, curio, herb, tavern
            var shopNorth = new (string id, float x)[] { ("grocery", -34f), ("herb", -4f), ("curio", 30f) };
            var shopSouth = new (string id, float x)[] { ("smith", -16f), ("tavern", 12f), ("carpenter", 42.5f) };
            var shopRooms = new System.Collections.Generic.Dictionary<string, RoomDef>();

            for (int i = 0; i < ShopCatalog.Ids.Length; i++)
            {
                string id = ShopCatalog.Ids[i];
                Vector2 center = new Vector2(300f + 40f * i, 0f);
                var room = BakeShopRoom(roomsRoot, npcsRoot, labels, font, id, center, i);
                shopRooms[id] = room;
            }

            foreach (var s in shopNorth)
            {
                AddProp(props, "shop_" + s.id, new Vector2(s.x, 8.6f), new Vector2(8.4f, 3.2f), new Vector2(0f, 1.6f));
                var door = AddInteract(props, "Door_" + s.id, new Vector2(s.x, 7.8f), InteractKind.DoorRoom, "进入 · " + ShopCatalog.TitleOf(s.id), 2.0f);
                door.room = shopRooms[s.id];
                AddSpawn(spawns, "Spawn_ShopOut_" + s.id, new Vector2(s.x, 6.6f));
            }
            foreach (var s in shopSouth)
            {
                AddProp(props, "shop_" + s.id + "_n", new Vector2(s.x, -14.2f), new Vector2(8.4f, 5.4f), new Vector2(0f, 2.7f));
                var door = AddInteract(props, "Door_" + s.id, new Vector2(s.x, -7.6f), InteractKind.DoorRoom, "进入 · " + ShopCatalog.TitleOf(s.id), 2.0f);
                door.room = shopRooms[s.id];
                AddSpawn(spawns, "Spawn_ShopOut_" + s.id, new Vector2(s.x, -6.4f));
            }

            // ---------- 西口牌坊与公交站（回青禾坳） ----------
            AddProp(props, "archway", new Vector2(-52.0f, -0.8f), Vector2.zero, Vector2.zero);
            AddProp(props, "bus_stop", new Vector2(-45.2f, 3.4f), new Vector2(1.8f, 0.7f), new Vector2(0f, 0.35f));
            AddProp(props, "bench", new Vector2(-43.2f, 3.4f), new Vector2(1.6f, 0.6f), new Vector2(0f, 0.3f));
            AddExit(exits, "Exit_ToFarm", new Vector2(-52.0f, 0f), new Vector2(3.6f, 9.0f), "Farm", "FromCity", "回到青禾坳…");

            // ---------- 东端老城门（装饰，无出口） ----------
            AddProp(props, "city_gate", new Vector2(50.0f, -1.4f), Vector2.zero, Vector2.zero);

            // ---------- 街心小广场（中心 (20, 0) 半径 7） ----------
            AddProp(props, "tree_ancient", new Vector2(23.0f, 1.6f), new Vector2(1.1f, 0.65f), new Vector2(0f, 0.32f));
            AddProp(props, "notice_board", new Vector2(17.6f, 2.8f), new Vector2(1.5f, 0.6f), new Vector2(0f, 0.3f));
            var boardIt = AddInteract(props, "NoticeBoard", new Vector2(17.6f, 2.0f), InteractKind.Dialogue, "阅读 · 公告栏", 2.0f);
            boardIt.title = "东门老街 · 公告栏";
            boardIt.text = "【青禾坳农场继承公告】\n青禾坳农场由归庐后人继承，请于月底前到东门老街博古斋登记。\n\n【老街铺面一览】\n拾穗杂货、临川铁匠铺、临川木工坊、博古斋、回春堂、山海食肆。";
            AddProp(props, "bench", new Vector2(17.6f, -1.8f), new Vector2(1.6f, 0.6f), new Vector2(0f, 0.3f));
            AddProp(props, "bench", new Vector2(24.6f, -2.2f), new Vector2(1.6f, 0.6f), new Vector2(0f, 0.3f));
            AddProp(props, "flower_bed", new Vector2(15.2f, 0.6f), Vector2.zero, Vector2.zero);
            AddProp(props, "flower_bed", new Vector2(25.8f, 0.4f), Vector2.zero, Vector2.zero);
            AddProp(props, "flower_bed", new Vector2(20.0f, 4.8f), Vector2.zero, Vector2.zero);
            AddProp(props, "flower_bed", new Vector2(20.0f, -4.6f), Vector2.zero, Vector2.zero);

            // ---------- 路灯（主街两侧） ----------
            foreach (float x in new[] { -44f, -28f, -22f, -10f, 2f, 24f, 34f, 47f })
            {
                AddProp(props, "lamp_post", new Vector2(x, 5.4f), new Vector2(0.35f, 0.35f), new Vector2(0f, 0.17f));
                AddProp(props, "lamp_post", new Vector2(x, -5.4f), new Vector2(0.35f, 0.35f), new Vector2(0f, 0.17f));
            }

            // ---------- 行道树（装饰，不可砍伐） ----------
            var streetTrees = new (string sp, float x, float y)[]
            {
                ("tree_oak", -24.2f, 6.9f), ("tree_birch", -15.2f, 6.8f), ("tree_oak", 2.4f, 6.9f),
                ("tree_pine", 9.0f, 6.9f), ("tree_birch", 38.0f, 6.8f), ("tree_oak", 45.0f, 6.9f),
                ("tree_oak", -29.5f, -6.8f), ("tree_birch", -23.0f, -6.9f), ("tree_pine", -8.5f, -6.9f),
                ("tree_oak", 2.5f, -6.8f), ("tree_birch", 24.5f, -6.8f), ("tree_oak", 33.0f, -6.8f),
                ("tree_pine", -45.6f, -6.6f), ("tree_birch", 45.0f, -6.8f)
            };
            foreach (var t in streetTrees)
                AddProp(props, t.sp, new Vector2(t.x, t.y),
                    t.sp == "tree_birch" ? new Vector2(0.5f, 0.4f) : new Vector2(0.7f, 0.5f),
                    t.sp == "tree_birch" ? new Vector2(0f, 0.2f) : new Vector2(0f, 0.25f));

            // ---------- 民居门面（装饰） ----------
            var northHouses = new (string sp, float x)[]
            {
                ("house_town_a", -44.5f), ("house_town_c", -21.6f), ("house_town_b", -13.5f),
                ("house_town_a", 4.0f), ("house_town_b", 38.5f), ("house_town_c", 44.5f)
            };
            foreach (var h in northHouses)
                AddProp(props, h.sp, new Vector2(h.x, 8.8f), new Vector2(5.0f, 2.0f), new Vector2(0f, 1.0f));

            var southHouses = new (string sp, float x)[]
            {
                ("house_town_a", -43.0f), ("house_town_b", -30.5f), ("house_town_c", -24.0f),
                ("house_town_a", -4.5f), ("house_town_c", 2.5f), ("house_town_b", 23.0f), ("house_town_a", 30.0f)
            };
            foreach (var h in southHouses)
                AddProp(props, h.sp, new Vector2(h.x, -14.2f), new Vector2(5.0f, 2.0f), new Vector2(0f, 1.0f));

            // ---------- 街坊 NPC（3 位，可交谈） ----------
            AddStreetNpc(npcsRoot, labels, font, 12, 13, new Vector2(-20.5f, 3.6f), 0, "街坊·阿伯",
                "这条街几十年没变过样，就是博古斋里总有些看不懂的老物件。", props);
            AddStreetNpc(npcsRoot, labels, font, 13, 14, new Vector2(6.0f, -3.4f), 2, "街坊·小满",
                "听说归庐换了新主人？有空来食肆坐坐呀，新出锅的野莓酥最好吃。", props);
            AddStreetNpc(npcsRoot, labels, font, 14, 15, new Vector2(34.5f, 2.8f), 0, "街坊·茶客",
                "铁匠铺能升工具、炼矿锭，木工坊收木石竹料，缺钱就去那两家。", props);

            // ---------- 场景文字 ----------
            AddWorldLabel(labels, "Label_Arch", new Vector2(-50.4f, 8.2f), "← 青禾坳 · 公交站", font, 32, Palette.GoldLight);
            AddWorldLabel(labels, "Label_Street", new Vector2(0f, 9.6f), "东 门 老 街", font, 34, Palette.GoldLight);
            AddWorldLabel(labels, "Label_Plaza", new Vector2(20f, 7.6f), "街心小广场", font, 28, Palette.ParchmentLight);

            // ---------- 玩家 ----------
            var player = CreatePlayer(mapRoot, new Vector2(-47f, -0.5f), pMin, pMax);

            // ---------- 出生点 ----------
            AddSpawn(spawns, "Spawn_Default", new Vector2(-47f, -0.5f));
            AddSpawn(spawns, "Spawn_FromFarm", new Vector2(-47f, -0.5f));

            FinalizeMap(map, mapRoot, player, follow, cam, font, "title_city", WorldHint);

            EditorSceneManager.SaveScene(scene, ProjectSetup.CityScenePath);
            Debug.Log("[山海经录] 已生成临川市场景: " + ProjectSetup.CityScenePath);
        }

        static string MerchantName(string shopId)
        {
            switch (shopId)
            {
                case "grocery": return "柳婶";
                case "smith": return "铁叔";
                case "carpenter": return "鲁师傅";
                case "curio": return "沈先生";
                case "herb": return "苏先生";
                case "tavern": return "阿蘅";
            }
            return "店主";
        }

        static void AddStreetNpc(Transform npcsRoot, Transform labelsRoot, Font font, int npcIndex, int npcNumber,
            Vector2 pos, int facing, string label, string line, Transform props)
        {
            AddNpc(npcsRoot, labelsRoot, font, npcIndex, npcNumber, pos, facing, label);
            var it = AddInteract(props, "Talk_" + npcNumber, pos + new Vector2(0f, 0.2f), InteractKind.Chat, "交谈 · " + VillagerService.Get(npcIndex).name, 2.0f);
            it.npcIndex = npcIndex;
            it.title = label;
            it.text = line;
        }

        /// <summary>房间底板：地板贴图 + RoomDef（22×13）。坐标全部用世界坐标（房间中心 + 本地偏移）。</summary>
        static RoomDef CreateRoomBase(Transform roomsRoot, string roomId, string title, Vector2 center, string floorSprite,
            string outdoorSpawnId, Vector2 entryPos, bool isShop, string shopId)
        {
            var go = new GameObject("Room_" + roomId);
            go.transform.SetParent(roomsRoot, false);
            go.transform.position = new Vector3(center.x, center.y, 0f);
            var floor = new GameObject("Floor");
            floor.transform.SetParent(go.transform, false);
            var sr = floor.AddComponent<SpriteRenderer>();
            sr.sprite = PixelArt.Ground(floorSprite);
            sr.sortingOrder = -10000;

            var room = go.AddComponent<RoomDef>();
            room.id = roomId;
            room.title = title;
            room.center = center;
            room.size = new Vector2(22f, 13f);
            room.entryPos = entryPos;
            room.outdoorSpawnId = outdoorSpawnId;
            room.orthoSize = 6f;
            room.isShop = isShop;
            room.shopId = shopId ?? "";
            return room;
        }

        /// <summary>店铺室内：柜台、店主、柜台交互点、按店铺主题摆放的家具、底边出口。</summary>
        static RoomDef BakeShopRoom(Transform roomsRoot, Transform npcsRoot, Transform labelsRoot, Font font,
            string shopId, Vector2 center, int shopIndex)
        {
            string title = ShopCatalog.TitleOf(shopId);
            var room = CreateRoomBase(roomsRoot, shopId, title + " · 店内", center, "room_" + shopId,
                "ShopOut_" + shopId, new Vector2(center.x, center.y - 3.6f), true, shopId);
            var rp = room.transform;
            float bx = center.x, by = center.y;

            // 柜台（宽 6.4、深约 1.2，带碰撞）
            AddProp(rp, "counter", new Vector2(bx, by + 1.8f), new Vector2(5.8f, 1.0f), new Vector2(0f, 0.55f));
            // 店主站在柜台后
            string merchant = MerchantName(shopId);
            AddNpc(npcsRoot, labelsRoot, font, 6 + shopIndex, 7 + shopIndex, new Vector2(bx, by + 4.4f), 0, merchant);
            var counter = AddInteract(rp, "Counter_" + shopId, new Vector2(bx, by + 1.1f), InteractKind.Shop,
                "与" + merchant + "交易 · " + title, 2.4f);
            counter.shopId = shopId;

            // 店内软装（按店铺主题）
            switch (shopId)
            {
                case "grocery":
                    AddProp(rp, "shelf_goods", new Vector2(bx - 8.0f, by + 4.6f), new Vector2(4.4f, 1.0f), new Vector2(0f, 0.5f));
                    AddProp(rp, "shelf_jars", new Vector2(bx + 8.0f, by + 4.6f), new Vector2(4.4f, 1.0f), new Vector2(0f, 0.5f));
                    AddProp(rp, "crate", new Vector2(bx - 8.6f, by - 2.0f), Vector2.zero, Vector2.zero);
                    AddProp(rp, "crate", new Vector2(bx - 7.4f, by - 3.2f), Vector2.zero, Vector2.zero);
                    AddProp(rp, "barrel", new Vector2(bx + 8.4f, by - 2.6f), Vector2.zero, Vector2.zero);
                    break;
                case "smith":
                    AddProp(rp, "furnace", new Vector2(bx - 7.2f, by + 4.2f), new Vector2(4.2f, 1.4f), new Vector2(0f, 0.7f));
                    AddProp(rp, "workbench", new Vector2(bx + 7.2f, by + 4.3f), new Vector2(4.4f, 1.2f), new Vector2(0f, 0.6f));
                    AddProp(rp, "shelf_jars", new Vector2(bx + 7.8f, by - 1.0f), new Vector2(4.4f, 1.0f), new Vector2(0f, 0.5f));
                    AddProp(rp, "barrel", new Vector2(bx - 8.6f, by - 1.6f), Vector2.zero, Vector2.zero);
                    break;
                case "carpenter":
                    AddProp(rp, "workbench", new Vector2(bx - 7.2f, by + 4.3f), new Vector2(4.4f, 1.2f), new Vector2(0f, 0.6f));
                    AddProp(rp, "shelf_goods", new Vector2(bx + 7.6f, by + 4.6f), new Vector2(4.4f, 1.0f), new Vector2(0f, 0.5f));
                    AddProp(rp, "log", new Vector2(bx - 8.2f, by - 1.2f), new Vector2(1.6f, 0.45f), new Vector2(0f, 0.22f));
                    AddProp(rp, "log", new Vector2(bx - 8.4f, by - 2.6f), new Vector2(1.6f, 0.45f), new Vector2(0f, 0.22f));
                    AddProp(rp, "crate", new Vector2(bx + 8.0f, by - 1.4f), Vector2.zero, Vector2.zero);
                    break;
                case "curio":
                    AddProp(rp, "shelf_scroll", new Vector2(bx - 8.0f, by + 4.6f), new Vector2(4.4f, 1.0f), new Vector2(0f, 0.5f));
                    AddProp(rp, "shelf_scroll", new Vector2(bx + 8.0f, by + 4.6f), new Vector2(4.4f, 1.0f), new Vector2(0f, 0.5f));
                    AddProp(rp, "cabinet", new Vector2(bx + 8.8f, by + 1.2f), new Vector2(1.6f, 0.9f), new Vector2(0f, 0.45f));
                    AddProp(rp, "cabinet", new Vector2(bx - 8.8f, by + 1.2f), new Vector2(1.6f, 0.9f), new Vector2(0f, 0.45f));
                    AddProp(rp, "table_tea", new Vector2(bx - 6.6f, by - 1.4f), new Vector2(1.8f, 0.8f), new Vector2(0f, 0.4f));
                    break;
                case "herb":
                    AddProp(rp, "shelf_medicine", new Vector2(bx - 8.0f, by + 4.6f), new Vector2(4.4f, 1.0f), new Vector2(0f, 0.5f));
                    AddProp(rp, "shelf_medicine", new Vector2(bx + 8.0f, by + 4.6f), new Vector2(4.4f, 1.0f), new Vector2(0f, 0.5f));
                    AddProp(rp, "table_tea", new Vector2(bx - 7.2f, by - 1.6f), new Vector2(1.8f, 0.8f), new Vector2(0f, 0.4f));
                    AddProp(rp, "herb_plot", new Vector2(bx + 7.2f, by - 1.8f), new Vector2(3.6f, 1.0f), new Vector2(0f, 0.5f));
                    break;
                case "tavern":
                    AddProp(rp, "steamer", new Vector2(bx - 7.4f, by + 4.2f), new Vector2(3.6f, 1.2f), new Vector2(0f, 0.6f));
                    AddProp(rp, "shelf_jars", new Vector2(bx + 7.8f, by + 4.6f), new Vector2(4.4f, 1.0f), new Vector2(0f, 0.5f));
                    AddProp(rp, "table_tea", new Vector2(bx - 7.4f, by - 0.4f), new Vector2(2.6f, 0.9f), new Vector2(0f, 0.45f));
                    AddProp(rp, "table_tea", new Vector2(bx + 7.4f, by - 0.4f), new Vector2(2.6f, 0.9f), new Vector2(0f, 0.45f));
                    break;
            }

            AddRoomExit(rp, "DoorExit_" + shopId, new Vector2(bx, by - 5.45f), new Vector2(3.6f, 1.7f));
            return room;
        }
    }
}
