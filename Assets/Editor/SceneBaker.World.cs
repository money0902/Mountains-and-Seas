using UnityEditor.SceneManagement;
using UnityEngine;

namespace Shanhai.EditorTools
{
    public static partial class SceneBaker
    {
        static readonly string[] PoolFarm = { "FRG_BERRY", "FRG_DANDELION", "FRG_PLANTIAN", "FRG_LEEK", "FRG_MUSHROOM_B" };
        static readonly string[] PoolVillage = { "FRG_BERRY", "FRG_DANDELION", "FRG_PLANTIAN", "FRG_LEEK", "FRG_MUSHROOM_B", "FRG_SHOOT" };
        static readonly string[] PoolForest = { "FRG_BERRY", "FRG_DANDELION", "FRG_FERN", "FRG_MUSHROOM_B", "FRG_LEEK", "FRG_PINCAO" };

        // ============================================================ 招摇村 Village（96×56）
        public static void BakeVillageScene()
        {
            PropCounts.Clear();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var font = BakeFont();

            var cam = CreateCamera();
            var camMin = new Vector2(-48f, -28f);
            var camMax = new Vector2(48f, 28f);
            var pMin = new Vector2(-46.2f, -26.2f);
            var pMax = new Vector2(46.2f, 26.2f);
            var map = CreateMapRoot("village", "招摇村", camMin, camMax, pMin, pMax, cam, out CameraFollow2D follow, out Transform mapRoot);

            AddGround(mapRoot, "village_ground");

            var props = new GameObject("Props").transform;
            props.SetParent(mapRoot, false);

            // ---------- 房屋（旧三座 + 新民居、谷仓、粮仓、工具棚） ----------
            AddProp(props, "house_red", new Vector2(-17.5f, 8.5f), new Vector2(3.6f, 1.8f), new Vector2(0f, 0.9f));
            AddProp(props, "house_blue", new Vector2(16.5f, 9.0f), new Vector2(3.6f, 1.8f), new Vector2(0f, 0.9f));
            AddProp(props, "house_big", new Vector2(-8.0f, -11.5f), new Vector2(4.6f, 2.0f), new Vector2(0f, 1.0f));
            AddProp(props, "windmill", new Vector2(25.5f, 12.0f), new Vector2(2.0f, 1.3f), new Vector2(0f, 0.65f));
            // 新增民居
            AddProp(props, "house_red", new Vector2(8.0f, 18.5f), new Vector2(3.6f, 1.8f), new Vector2(0f, 0.9f));
            AddProp(props, "house_blue", new Vector2(40.0f, 18.5f), new Vector2(3.6f, 1.8f), new Vector2(0f, 0.9f));
            AddProp(props, "house_red", new Vector2(12.0f, -19.0f), new Vector2(3.6f, 1.8f), new Vector2(0f, 0.9f));
            AddProp(props, "house_blue", new Vector2(40.0f, -17.0f), new Vector2(3.6f, 1.8f), new Vector2(0f, 0.9f));
            AddProp(props, "house_big", new Vector2(-14.0f, -19.5f), new Vector2(4.6f, 2.0f), new Vector2(0f, 1.0f));
            AddProp(props, "barn", new Vector2(21.0f, -21.0f), new Vector2(5.6f, 2.2f), new Vector2(0f, 1.1f));
            AddProp(props, "granary", new Vector2(40.0f, 11.0f), new Vector2(5.2f, 2.0f), new Vector2(0f, 1.0f));
            AddProp(props, "shed", new Vector2(-43.0f, -13.8f), new Vector2(4.6f, 1.8f), new Vector2(0f, 0.9f));

            // ---------- 西北高台：归墟古井（走入触发区 → 青禾农场） ----------
            AddProp(props, "well_ruin", new Vector2(-33f, 19.6f), new Vector2(2.2f, 1.2f), new Vector2(0f, 0.6f));
            AddProp(props, "stele", new Vector2(-37.0f, 20.2f), new Vector2(1.3f, 0.4f), new Vector2(0f, 0.2f));
            AddProp(props, "stone_lamp", new Vector2(-29.6f, 20.6f), new Vector2(0.7f, 0.4f), new Vector2(0f, 0.2f));
            AddProp(props, "stone_lamp", new Vector2(-36.4f, 17.4f), new Vector2(0.7f, 0.4f), new Vector2(0f, 0.2f));

            // ---------- 广场与旧物 ----------
            AddProp(props, "well", new Vector2(0f, 3.0f), new Vector2(1.1f, 0.8f), new Vector2(0f, 0.35f));
            AddProp(props, "stall", new Vector2(8.5f, 0.8f), new Vector2(2.7f, 1.0f), new Vector2(0f, 0.45f));
            AddProp(props, "sign", new Vector2(4.0f, -5.0f), Vector2.zero, Vector2.zero);
            AddProp(props, "sign", new Vector2(42.5f, 1.9f), Vector2.zero, Vector2.zero);
            AddProp(props, "crate", new Vector2(10.8f, -3.6f), Vector2.zero, Vector2.zero);
            AddProp(props, "barrel", new Vector2(11.4f, -2.9f), Vector2.zero, Vector2.zero);
            AddProp(props, "barrel", new Vector2(6.0f, -4.0f), Vector2.zero, Vector2.zero);
            AddProp(props, "boat", new Vector2(-19.0f, -11.6f), Vector2.zero, Vector2.zero);

            foreach (var p in new[]
                     {
                         new Vector2(-13.0f, -0.4f), new Vector2(-4.0f, -3.4f), new Vector2(4.5f, -3.6f),
                         new Vector2(12.5f, -0.5f), new Vector2(1.2f, 6.2f), new Vector2(-1.2f, 9.2f),
                         new Vector2(-10.5f, -5.0f), new Vector2(11.6f, 2.2f), new Vector2(-30.0f, -3.4f),
                         new Vector2(20.5f, -4.6f), new Vector2(37.5f, -4.4f), new Vector2(-24.5f, 20.8f),
                         new Vector2(44.5f, 9.5f), new Vector2(-44.5f, 10.5f), new Vector2(21.5f, -14.8f),
                         new Vector2(3.0f, -13.5f), new Vector2(35.0f, 12.2f)
                     })
                AddProp(props, "lantern", p, Vector2.zero, Vector2.zero);

            // 农田围栏（上方留一个入口）
            foreach (float x in new[] { 11.5f, 13.5f, 18.5f, 20.5f, 22.5f, 24.5f })
                AddProp(props, "fence_h", new Vector2(x, -6.3f), new Vector2(1.9f, 0.45f), new Vector2(0f, 0.25f));
            foreach (float y in new[] { -7.6f, -9.1f, -10.6f, -12.1f, -13.6f })
                AddProp(props, "fence_v", new Vector2(10.0f, y), new Vector2(0.4f, 1.4f), new Vector2(0f, 0.7f));

            // ---------- 麦田 / 晒谷场 / 药田 / 打谷场（装饰） ----------
            AddProp(props, "haystack", new Vector2(-39.6f, -13.0f), new Vector2(2.0f, 0.9f), new Vector2(0f, 0.45f));
            AddProp(props, "haystack", new Vector2(-34.6f, -12.8f), new Vector2(2.0f, 0.9f), new Vector2(0f, 0.45f));
            AddProp(props, "herb_plot", new Vector2(23.5f, 12.4f), new Vector2(3.8f, 1.0f), new Vector2(0f, 0.5f));
            AddProp(props, "herb_plot", new Vector2(29.0f, 12.4f), new Vector2(3.8f, 1.0f), new Vector2(0f, 0.5f));
            AddProp(props, "haystack", new Vector2(32.6f, -9.2f), new Vector2(2.0f, 0.9f), new Vector2(0f, 0.45f));
            AddProp(props, "haystack", new Vector2(35.2f, -6.4f), new Vector2(2.0f, 0.9f), new Vector2(0f, 0.45f));

            // ---------- 压暗水面碰撞 ----------
            AddPondCollider(props, "PondCollider", new Vector2(-20.6f, -9.9f), new Vector2(12.2f, 7.2f));

            // ---------- 装饰树（不可采伐） ----------
            var decoTrees = new (string sprite, float x, float y)[]
            {
                ("tree_pine", -42.5f, 22.8f), ("tree_oak", -39.2f, 14.4f), ("tree_pine", -44.8f, 12.6f),
                ("tree_pine", -18.0f, 23.2f), ("tree_pine", -6.8f, 21.2f), ("tree_oak", 1.2f, 23.0f),
                ("tree_pine", 15.5f, 23.0f), ("tree_pine", 29.5f, 23.6f), ("tree_oak", 44.0f, 23.0f),
                ("tree_pine", 44.6f, 5.8f), ("tree_oak", 5.6f, 12.6f), ("tree_pine", 12.2f, 9.4f),
                ("tree_oak", 22.4f, 3.4f), ("tree_pine", -24.2f, -21.6f), ("tree_oak", -4.2f, -22.6f),
                ("tree_pine", 4.2f, -23.4f), ("tree_oak", 17.2f, -24.8f), ("tree_pine", 44.2f, -22.6f),
                ("tree_oak", 44.5f, -15.2f), ("tree_pine", -44.6f, -22.0f), ("tree_birch", -44.0f, 18.0f),
                ("tree_birch", 36.6f, 22.2f), ("tree_oak", 2.0f, -10.6f), ("tree_birch", 8.0f, -14.8f),
                ("tree_pine", -26.5f, -17.6f), ("tree_oak", 37.5f, -13.2f)
            };
            foreach (var t in decoTrees)
                AddProp(props, t.sprite, new Vector2(t.x, t.y),
                    t.sprite == "tree_birch" ? new Vector2(0.5f, 0.4f) : new Vector2(0.7f, 0.5f),
                    t.sprite == "tree_birch" ? new Vector2(0f, 0.2f) : new Vector2(0f, 0.25f));

            // ---------- 资源节点：树 16、岩石 10、大岩石 2、杂草 12、采集点 8 ----------
            var trees = new (float x, float y, string v)[]
            {
                // 东南林缘采伐点（10 棵）
                (24.6f, -22.6f, "pine"), (26.6f, -24.4f, "oak"), (29.6f, -23.8f, "pine"), (32.6f, -22.8f, "birch"),
                (35.2f, -20.6f, "pine"), (33.6f, -18.0f, "oak"), (27.2f, -17.2f, "pine"), (24.2f, -14.6f, "oak"),
                (37.4f, -24.2f, "birch"), (22.6f, -17.4f, "birch"),
                // 村西麦田边（6 棵）
                (-29.0f, 4.2f, "pine"), (-26.0f, 7.2f, "oak"), (-30.6f, 9.6f, "pine"), (-25.2f, 10.4f, "birch"),
                (-23.4f, 4.8f, "oak"), (-31.6f, 12.4f, "birch")
            };
            foreach (var t in trees)
            {
                string sp = "tree_" + t.v;
                AddNode(props, sp, new Vector2(t.x, t.y), NodeKind.Tree, true, t.v);
            }

            var rocks = new (float x, float y)[]
            {
                // 林缘（4）
                (23.6f, -24.2f), (28.6f, -18.2f), (34.2f, -23.6f), (37.6f, -18.6f),
                // 麦田边（6）
                (-27.6f, 2.8f), (-22.6f, 6.8f), (-22.8f, 8.6f), (-30.0f, 6.4f), (-25.4f, 13.2f), (-33.2f, 2.6f)
            };
            foreach (var r in rocks) AddNode(props, "rock", new Vector2(r.x, r.y), NodeKind.Rock, true);

            // 大岩石 2（林缘与麦田边各一）
            AddNode(props, "rock", new Vector2(31.0f, -25.0f), NodeKind.BigRock, true, "", false, 2.2f);
            AddNode(props, "rock", new Vector2(-33.6f, 12.2f), NodeKind.BigRock, true, "", false, 2.2f);

            var weeds = new (float x, float y, string sp)[]
            {
                (25.6f, -19.2f, "fern"), (28.0f, -21.8f, "grass_tuft"), (31.4f, -24.4f, "fern"),
                (34.6f, -18.6f, "grass_tuft"), (21.2f, -21.4f, "fern"), (26.6f, -15.0f, "grass_tuft"),
                (-28.6f, 5.2f, "fern"), (-24.8f, 5.8f, "grass_tuft"), (-26.2f, 9.4f, "fern"),
                (-31.2f, 3.6f, "grass_tuft"), (-20.6f, 7.6f, "fern"), (-28.0f, 7.6f, "grass_tuft")
            };
            foreach (var w in weeds) AddNode(props, w.sp, new Vector2(w.x, w.y), NodeKind.Weed, true);

            // 采集点 8
            AddForage(props, "flower_yellow", new Vector2(33.0f, -25.2f), PoolVillage);                 // 林缘
            AddForage(props, "flower_purple", new Vector2(-31.6f, 10.6f), PoolVillage);                // 麦田边
            AddForage(props, "flower_white", new Vector2(-40.0f, -9.8f), PoolVillage);                 // 晒谷场
            AddForage(props, "fern", new Vector2(20.2f, 13.6f), PoolVillage);                          // 药田边
            AddForage(props, "flower_pink", new Vector2(30.6f, 3.4f), PoolVillage);                    // 药田边
            AddForage(props, "mushroom_brown", new Vector2(-41.6f, -21.6f), PoolVillage);              // 西南
            AddForage(props, "flower_red", new Vector2(10.6f, 22.2f), PoolVillage);                    // 北侧
            AddForage(props, "flower_yellow", new Vector2(-34.8f, 15.4f), PoolVillage);                // 井台石阶旁
            // v0.3 经文特品：药田旁祝余草、药田东侧桂树（桂枝）
            AddForage(props, "flower_pink", new Vector2(23.6f, 10.4f), null, null, 0f, "FRG_ZHUYU");
            AddForage(props, "osmanthus", new Vector2(33.2f, 14.6f), null, null, 0f, "MAT_CASSIA");

            // ---------- 灌木 / 石头 / 花草点缀 ----------
            foreach (var p in new[]
                     {
                         new Vector2(-24.5f, 6.5f), new Vector2(12.5f, 2.0f), new Vector2(-4.0f, 6.0f),
                         new Vector2(20.5f, -5.0f), new Vector2(3.0f, 10.5f), new Vector2(-9.0f, 12.5f),
                         new Vector2(21.0f, 10.5f), new Vector2(-12.0f, -12.5f), new Vector2(2.0f, -8.5f),
                         new Vector2(-38.0f, 23.4f), new Vector2(-6.5f, 18.5f), new Vector2(16.5f, 15.5f),
                         new Vector2(35.5f, 19.5f), new Vector2(44.0f, 14.5f), new Vector2(-36.0f, -19.8f),
                         new Vector2(-4.5f, -16.5f), new Vector2(27.0f, -11.6f), new Vector2(40.0f, -9.0f),
                         new Vector2(-40.5f, -7.8f), new Vector2(2.5f, -18.5f), new Vector2(17.5f, 20.2f)
                     })
                AddProp(props, "bush", p, Vector2.zero, Vector2.zero);

            var flowerSprite = new[] { "flower_red", "flower_pink", "flower_yellow", "flower_white", "flower_purple" };
            var flowerPos = new[]
            {
                new Vector2(-21.5f, 8.0f), new Vector2(-21.0f, 9.0f), new Vector2(-13.5f, 8.5f), new Vector2(-13.0f, 7.5f),
                new Vector2(12.5f, 8.5f), new Vector2(12.0f, 7.5f), new Vector2(20.5f, 9.0f), new Vector2(21.0f, 8.0f),
                new Vector2(-2.0f, 5.0f), new Vector2(2.0f, 5.0f), new Vector2(-7.5f, -2.5f), new Vector2(7.0f, 0.5f),
                new Vector2(-16.5f, -2.5f), new Vector2(15.0f, 2.0f), new Vector2(-11.5f, 2.0f), new Vector2(3.5f, -8.0f),
                new Vector2(-5.0f, -8.5f), new Vector2(18.0f, -5.0f), new Vector2(22.0f, -5.0f), new Vector2(-2.0f, 11.5f),
                new Vector2(6.0f, 15.5f), new Vector2(11.5f, 15.8f), new Vector2(19.5f, 18.0f), new Vector2(26.5f, 15.2f),
                new Vector2(36.5f, 16.2f), new Vector2(42.5f, 14.5f), new Vector2(-19.0f, 16.5f), new Vector2(-40.5f, 15.5f),
                new Vector2(-35.5f, -9.2f), new Vector2(-38.0f, -16.2f), new Vector2(-9.5f, -22.0f), new Vector2(8.5f, -16.8f),
                new Vector2(26.2f, -13.6f), new Vector2(38.0f, -11.5f), new Vector2(-30.5f, -15.6f), new Vector2(43.5f, -19.5f),
                new Vector2(6.5f, -22.5f), new Vector2(-2.5f, 17.0f), new Vector2(31.0f, 20.6f), new Vector2(-25.5f, 17.6f)
            };
            for (int i = 0; i < flowerPos.Length; i++)
                AddProp(props, flowerSprite[i % flowerSprite.Length], flowerPos[i], Vector2.zero, Vector2.zero);

            var tufts = new[]
            {
                new Vector2(-19.0f, 5.5f), new Vector2(-15.0f, 4.0f), new Vector2(-9.0f, 8.0f), new Vector2(3.0f, 8.5f),
                new Vector2(11.5f, 5.5f), new Vector2(14.0f, 11.5f), new Vector2(20.0f, 1.0f), new Vector2(25.0f, 1.5f),
                new Vector2(-25.0f, -1.0f), new Vector2(-22.0f, -5.0f), new Vector2(-13.0f, -3.5f), new Vector2(-5.0f, -6.5f),
                new Vector2(2.5f, -7.0f), new Vector2(7.5f, -7.0f), new Vector2(9.0f, -10.5f), new Vector2(15.0f, -3.0f),
                new Vector2(22.0f, -4.5f), new Vector2(-7.0f, 10.5f), new Vector2(2.0f, 12.0f), new Vector2(17.0f, 6.0f),
                new Vector2(-24.0f, 15.0f), new Vector2(-14.0f, 15.5f), new Vector2(9.5f, 15.5f), new Vector2(20.0f, 20.5f),
                new Vector2(34.0f, 17.5f), new Vector2(42.0f, 11.0f), new Vector2(-41.0f, 15.8f), new Vector2(-36.0f, -10.0f),
                new Vector2(-11.0f, -22.5f), new Vector2(6.0f, -18.5f), new Vector2(24.0f, -11.5f), new Vector2(36.0f, -12.0f),
                new Vector2(44.0f, -19.0f), new Vector2(-28.0f, -23.0f), new Vector2(1.0f, -24.0f), new Vector2(-40.0f, -6.8f)
            };
            foreach (var p in tufts) AddProp(props, "grass_tuft", p, Vector2.zero, Vector2.zero);

            // ---------- NPC 与场景文字 ----------
            var npcsRoot = new GameObject("NPCs").transform;
            npcsRoot.SetParent(mapRoot, false);
            var labels = CreateWorldLabelsRoot(mapRoot, cam);
            AddNpc(npcsRoot, labels, font, 0, 1, new Vector2(-14.5f, 6.8f), 0);
            AddNpc(npcsRoot, labels, font, 1, 2, new Vector2(-5.5f, -1.2f), 2);
            AddNpc(npcsRoot, labels, font, 2, 3, new Vector2(-14.2f, -5.0f), 0);
            AddNpc(npcsRoot, labels, font, 3, 4, new Vector2(13.8f, 6.5f), 0);
            AddNpc(npcsRoot, labels, font, 4, 5, new Vector2(2.5f, 3.2f), 2);
            AddNpc(npcsRoot, labels, font, 5, 6, new Vector2(21.2f, 13.4f), 0);
            // v0.2：靠近按 E 打开聊天面板（AI / 本地台词）
            AddChatInteract(props, 0, new Vector2(-14.5f, 6.8f));
            AddChatInteract(props, 1, new Vector2(-5.5f, -1.2f));
            AddChatInteract(props, 2, new Vector2(-14.2f, -5.0f));
            AddChatInteract(props, 3, new Vector2(13.8f, 6.5f));
            AddChatInteract(props, 4, new Vector2(2.5f, 3.2f));
            AddChatInteract(props, 5, new Vector2(21.2f, 13.4f));

            // v0.3：招摇之山的狌狌（麦田西缘游走，收服后消失）
            AddBeast(props, labels, font, "shixing", new Vector2(-36f, -9f), "狌狌 · 白耳伏行");
            AddWorldLabel(labels, "ExitLabel_Lili", new Vector2(-43.5f, -4.4f), "丽麂水泽 ←", font, 32, Palette.ParchmentLight);
            AddWorldLabel(labels, "ExitLabel_Forest", new Vector2(42.5f, 4.4f), "青丘林 →", font, 32, Palette.ParchmentLight);
            AddWorldLabel(labels, "Label_Well", new Vector2(-33f, 25.4f), "归墟古井 · 回青禾农场", font, 32, Palette.GoldLight);
            AddWorldLabel(labels, "Label_Wheat", new Vector2(-38.5f, -5.6f), "麦田", font, 30, Palette.ParchmentLight);
            AddWorldLabel(labels, "Label_Herb", new Vector2(26f, 15.2f), "药田", font, 30, Palette.ParchmentLight);
            AddWorldLabel(labels, "Label_Cut", new Vector2(30f, -21.6f), "林缘采伐点", font, 30, Palette.ParchmentLight);

            // ---------- 玩家 ----------
            var player = CreatePlayer(mapRoot, new Vector2(0f, -5.2f), pMin, pMax);

            // ---------- 出口 / 出生点 ----------
            var exits = new GameObject("Exits").transform;
            exits.SetParent(mapRoot, false);
            AddExit(exits, "Exit_ToForest", new Vector2(47.2f, -1.6f), new Vector2(2.4f, 9.0f), "Forest", "FromVillage", "前往青丘林…");
            AddExit(exits, "Exit_ToFarm", new Vector2(-32.6f, 19.0f), new Vector2(5.0f, 3.0f), "Farm", "FromBook", "坠入井中，回到了归庐…");
            AddExit(exits, "Exit_ToLili", new Vector2(-46.0f, -8.0f), new Vector2(2.0f, 8.0f), "Lili", "FromVillage", "沿丽麂之水进入水泽…");

            var spawns = new GameObject("SpawnPoints").transform;
            spawns.SetParent(mapRoot, false);
            AddSpawn(spawns, "Spawn_Default", new Vector2(0f, -5.2f));
            AddSpawn(spawns, "Spawn_FromForest", new Vector2(42.4f, -1.8f));
            AddSpawn(spawns, "Spawn_FromHome", new Vector2(-28.2f, 14.6f));
            AddSpawn(spawns, "Spawn_FromLili", new Vector2(-42.4f, -8.0f));

            FinalizeMap(map, mapRoot, player, follow, cam, font, "title_village", WorldHint);

            EditorSceneManager.SaveScene(scene, ProjectSetup.VillageScenePath);
            Debug.Log("[山海经录] 已生成招摇村场景: " + ProjectSetup.VillageScenePath);
        }

        // ============================================================ 青丘林 Forest（88×56）
        public static void BakeForestScene()
        {
            PropCounts.Clear();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var font = BakeFont();

            var cam = CreateCamera();
            var camMin = new Vector2(-44f, -28f);
            var camMax = new Vector2(44f, 28f);
            var pMin = new Vector2(-42.2f, -26.2f);
            var pMax = new Vector2(42.2f, 26.2f);
            var map = CreateMapRoot("forest", "青丘林", camMin, camMax, pMin, pMax, cam, out CameraFollow2D follow, out Transform mapRoot);

            AddGround(mapRoot, "forest_ground");

            var props = new GameObject("Props").transform;
            props.SetParent(mapRoot, false);

            // ---------- 四周密林（西侧留出通往招摇村的入口） ----------
            var rnd = new System.Random(20261222);
            string[] borderSprites = { "tree_pine", "tree_oak", "tree_ancient", "tree_birch", "tree_pine", "tree_birch" };
            var treeCol = new Vector2(0.7f, 0.5f);
            var treeOff = new Vector2(0f, 0.25f);

            void AddBorderTree(float bx, float by)
            {
                float jx = bx + ((float)rnd.NextDouble() - 0.5f) * 0.8f;
                float jy = by + ((float)rnd.NextDouble() - 0.5f) * 0.7f;
                string sp = borderSprites[rnd.Next(borderSprites.Length)];
                AddProp(props, sp, new Vector2(jx, jy),
                    sp == "tree_birch" ? new Vector2(0.5f, 0.4f) : treeCol,
                    sp == "tree_birch" ? new Vector2(0f, 0.2f) : treeOff);
            }
            bool InPond(float x, float y)
            {
                float dx = (x + 24f) / 9.4f, dy = (y - 18f) / 6.3f;
                return dx * dx + dy * dy < 1f;
            }

            for (int row = 0; row < 2; row++)
            {
                float y = row == 0 ? 25.1f : 22.7f;
                for (float x = -41.4f; x <= 41.45f; x += 2.55f)
                    if (!InPond(x, y)) AddBorderTree(x, y);
            }
            for (int row = 0; row < 2; row++)
            {
                float y = row == 0 ? -25.1f : -22.7f;
                for (float x = -41.4f; x <= 41.45f; x += 2.55f) AddBorderTree(x, y);
            }
            // 西侧竖排（入口缺口）
            for (float y = 13.2f; y >= -14.6f; y -= 2.55f)
            {
                if (y > -13.6f && y < -5.6f) continue;
                AddBorderTree(-41.2f, y);
            }
            for (float y = 13.2f; y >= -14.6f; y -= 2.55f)
            {
                if (y > -13.8f && y < -5.4f) continue;
                AddBorderTree(-38.6f, y);
            }
            // 东侧竖排
            for (float y = 13.2f; y >= -14.6f; y -= 2.55f)
            {
                AddBorderTree(41.2f, y);
                if (y > 12.5f || y < -15.5f) AddBorderTree(38.6f, y);
            }

            // ---------- 中央石圈遗迹 (0, 0.9) ----------
            AddProp(props, "ruin_altar", new Vector2(0f, 0.9f), new Vector2(1.9f, 0.6f), new Vector2(0f, 0.3f));
            AddProp(props, "ruin_pillar", new Vector2(-3.3f, 1.0f), new Vector2(0.6f, 0.5f), new Vector2(0f, 0.25f));
            AddProp(props, "ruin_pillar", new Vector2(3.3f, 1.0f), new Vector2(0.6f, 0.5f), new Vector2(0f, 0.25f));
            AddProp(props, "ruin_pillar", new Vector2(-2.9f, -1.2f), new Vector2(0.6f, 0.5f), new Vector2(0f, 0.25f));
            AddProp(props, "ruin_pillar", new Vector2(2.9f, -1.2f), new Vector2(0.6f, 0.5f), new Vector2(0f, 0.25f));
            AddProp(props, "ruin_pillar", new Vector2(4.8f, -2.6f), new Vector2(0.6f, 0.5f), new Vector2(0f, 0.25f));
            AddProp(props, "ruin_pillar", new Vector2(-5.0f, -1.0f), new Vector2(0.6f, 0.5f), new Vector2(0f, 0.25f));
            AddForage(props, "flower_purple", new Vector2(2.2f, 2.4f), null, null, 0f, "FRG_ZHUCAO");

            // ---------- 东北古树空地 (20, 14) ----------
            AddProp(props, "tree_ancient", new Vector2(20f, 14.6f), new Vector2(1.0f, 0.6f), new Vector2(0f, 0.3f));
            AddProp(props, "ruin_pillar", new Vector2(16.4f, 16.2f), new Vector2(0.6f, 0.5f), new Vector2(0f, 0.25f));
            AddForage(props, "mushroom_red", new Vector2(21.6f, 11.0f), null, null, 0f, "FRG_RED_ZHII");
            AddForage(props, "mushroom_brown", new Vector2(18.0f, 16.6f), null, null, 0f, "FRG_WHITE_ZHII");

            // ---------- 西北池塘 (-24, 18) ----------
            AddPondCollider(props, "PondCollider", new Vector2(-24f, 18.2f), new Vector2(12.8f, 7.4f));
            AddForage(props, "flower_white", new Vector2(-31.4f, 13.8f), null, null, 0f, "FRG_YAOCAO");
            AddForage(props, "flower_purple", new Vector2(-16.4f, 14.4f), null, null, 0f, "FRG_PINCAO");
            // v0.3 经文特品：清池东岸育沛、古树空地西南祝余
            AddForage(props, "flower_white", new Vector2(-13.6f, 17.6f), null, null, 0f, "MAT_YPEI");
            AddForage(props, "flower_pink", new Vector2(15.6f, 10.2f), null, null, 0f, "FRG_ZHUYU");

            // ---------- 南溪石滩 (0, -20)：溪流阻挡 ----------
            {
                var stream = new GameObject("StreamCollider");
                stream.transform.SetParent(props, false);
                stream.transform.position = new Vector3(4f, -21.1f, 0f);
                var col = stream.AddComponent<BoxCollider2D>();
                col.size = new Vector2(30f, 1.8f);
            }
            AddForage(props, "fern", new Vector2(1.8f, -19.6f), new[] { "FRG_LEEK", "FRG_FERN", "FRG_MUSHROOM_B" });
            AddForage(props, "flower_yellow", new Vector2(-9.4f, -19.2f), new[] { "FRG_LEEK", "FRG_DANDELION", "FRG_FERN" });

            // ---------- 西南狐祠 (-26, -14) ----------
            AddProp(props, "shrine_fox", new Vector2(-26f, -11.8f), new Vector2(1.6f, 0.8f), new Vector2(0f, 0.4f));
            AddProp(props, "stone_lamp", new Vector2(-29.8f, -12.4f), new Vector2(0.7f, 0.4f), new Vector2(0f, 0.2f));
            AddProp(props, "stone_lamp", new Vector2(-22.2f, -12.4f), new Vector2(0.7f, 0.4f), new Vector2(0f, 0.2f));
            AddProp(props, "table_tea", new Vector2(-26f, -16.0f), new Vector2(1.4f, 0.6f), new Vector2(0f, 0.3f));
            AddForage(props, "flower_purple", new Vector2(-29.6f, -16.8f), null, null, 0f, "FRG_XUNCAO");
            AddForage(props, "flower_pink", new Vector2(-21.6f, -16.6f), new[] { "FRG_DANDELION", "FRG_PINCAO" }, "CURI_BRUSH", 0.01f);

            // ---------- 资源节点：普通树 24、迷谷树 3、大木桩 4、岩石 14、大岩石 6、杂草 10 ----------
            var trees = new (float x, float y, string v)[]
            {
                // 古树空地周边 6
                (14.0f, 17.8f, "oak"), (26.2f, 18.6f, "pine"), (27.6f, 14.0f, "birch"), (25.2f, 10.4f, "pine"),
                (13.0f, 13.6f, "birch"), (12.2f, 19.4f, "pine"),
                // 池塘边 2
                (-34.4f, 20.6f, "pine"), (-13.8f, 19.6f, "birch"),
                // 迷谷林 6
                (13.2f, -10.2f, "oak"), (31.6f, -16.2f, "pine"), (24.2f, -8.8f, "birch"),
                (15.8f, -18.6f, "oak"), (33.6f, -12.0f, "pine"), (12.2f, -15.8f, "birch"),
                // 狐祠周边 6
                (-32.6f, -13.2f, "oak"), (-33.6f, -17.8f, "pine"), (-20.0f, -17.0f, "birch"),
                (-18.2f, -13.0f, "pine"), (-27.8f, -19.6f, "oak"), (-22.6f, -19.2f, "birch"),
                // 林地散布 4
                (-12.0f, 17.4f, "pine"), (28.0f, 4.8f, "oak"), (-10.0f, -11.4f, "birch"), (-10.6f, 22.2f, "pine")
            };
            foreach (var t in trees)
                AddNode(props, "tree_" + t.v, new Vector2(t.x, t.y), NodeKind.Tree, true, t.v);

            // 迷谷树 3（东南迷谷林）
            AddNode(props, "migu_tree", new Vector2(18.0f, -11.2f), NodeKind.MiguTree, true);
            AddNode(props, "migu_tree", new Vector2(25.0f, -16.8f), NodeKind.MiguTree, true);
            AddNode(props, "migu_tree", new Vector2(29.2f, -11.6f), NodeKind.MiguTree, true);

            // 大木桩 / 倒木 4（古树空地 2 + 狐祠 2；一次性）
            AddNode(props, "stump", new Vector2(23.4f, 12.2f), NodeKind.BigStump, true, "", false, 1.9f);
            AddNode(props, "log", new Vector2(24.0f, 16.6f), NodeKind.BigStump, true, "log");
            AddNode(props, "stump", new Vector2(-30.6f, -16.8f), NodeKind.BigStump, true, "", false, 1.9f);
            AddNode(props, "log", new Vector2(-29.4f, -10.0f), NodeKind.BigStump, true, "log");

            // 岩石 14
            var rocks = new (float x, float y)[]
            {
                (-6.6f, 2.8f), (8.6f, 1.4f), (-3.0f, -6.6f),
                (-8.0f, -19.4f), (-4.8f, -19.8f), (4.6f, -18.9f), (8.2f, -19.8f), (9.8f, -17.8f),
                (-3.4f, -16.6f), (3.2f, -16.4f), (-9.6f, -18.2f),
                (-31.8f, -15.2f), (-20.6f, -14.8f), (-25.2f, -18.8f)
            };
            foreach (var r in rocks) AddNode(props, "rock", new Vector2(r.x, r.y), NodeKind.Rock, true);

            // 大岩石 6（石圈 2 + 溪滩 4；一次性）
            AddNode(props, "rock", new Vector2(-5.8f, -4.4f), NodeKind.BigRock, true, "", false, 2.2f);
            AddNode(props, "rock", new Vector2(5.8f, -4.4f), NodeKind.BigRock, true, "", false, 2.2f);
            AddNode(props, "rock", new Vector2(-6.4f, -16.8f), NodeKind.BigRock, true, "", false, 2.2f);
            AddNode(props, "rock", new Vector2(6.6f, -17.0f), NodeKind.BigRock, true, "", false, 2.2f);
            AddNode(props, "rock", new Vector2(-1.8f, -23.2f), NodeKind.BigRock, true, "", false, 2.2f);
            AddNode(props, "rock", new Vector2(6.6f, -23.4f), NodeKind.BigRock, true, "", false, 2.2f);

            // 杂草 / 蕨丛 10
            var weeds = new (float x, float y, string sp)[]
            {
                (-4.2f, 4.6f, "fern"), (4.2f, -3.4f, "grass_tuft"), (11.5f, 3.2f, "fern"),
                (-10.5f, 0.8f, "grass_tuft"), (6.6f, 10.6f, "fern"), (-15.0f, -1.6f, "grass_tuft"),
                (14.6f, 1.8f, "fern"), (26.2f, -3.8f, "grass_tuft"), (-28.2f, 2.2f, "fern"),
                (3.2f, -14.2f, "grass_tuft")
            };
            foreach (var w in weeds) AddNode(props, w.sp, new Vector2(w.x, w.y), NodeKind.Weed, true);

            // ---------- 林内装饰大树（不可采伐，增加纵深） ----------
            var decoTrees = new (string sprite, float x, float y)[]
            {
                ("tree_pine", -6.6f, 11.6f), ("tree_oak", 9.0f, 15.2f), ("tree_pine", 31.0f, 20.4f),
                ("tree_oak", -34.4f, 9.6f), ("tree_pine", -35.0f, 1.6f), ("tree_oak", 30.6f, -1.6f),
                ("tree_pine", 35.6f, 8.6f), ("tree_birch", 36.4f, -7.0f), ("tree_oak", -36.4f, -19.8f),
                ("tree_pine", 34.6f, -20.4f), ("tree_birch", -12.6f, -17.4f), ("tree_oak", -25.6f, 5.4f),
                ("tree_pine", 15.4f, 20.8f), ("tree_oak", -35.6f, 16.4f), ("tree_birch", 32.6f, 4.6f),
                ("tree_pine", -1.6f, 7.4f), ("tree_oak", 9.6f, 21.6f), ("tree_birch", -2.8f, 15.6f),
                ("tree_pine", -19.6f, 21.4f), ("tree_oak", -33.6f, -6.4f)
            };
            foreach (var t in decoTrees)
            {
                AddProp(props, t.sprite, new Vector2(t.x, t.y),
                    t.sprite == "tree_birch" ? new Vector2(0.5f, 0.4f) : treeCol,
                    t.sprite == "tree_birch" ? new Vector2(0f, 0.2f) : treeOff);
            }

            // ---------- 灌木 / 蕨草 / 蘑菇 / 花 ----------
            foreach (var p in new[]
                     {
                         new Vector2(-18.8f, 8.4f), new Vector2(-7.2f, 11.8f), new Vector2(4.6f, 7.2f),
                         new Vector2(9.8f, 11.4f), new Vector2(17.8f, 11.0f), new Vector2(19.2f, -3.8f),
                         new Vector2(12.5f, -8.6f), new Vector2(5.8f, -10.2f), new Vector2(-1.8f, -7.4f),
                         new Vector2(-9.4f, -11.0f), new Vector2(-17.2f, -4.6f), new Vector2(-19.8f, 1.4f),
                         new Vector2(11.0f, 1.6f), new Vector2(15.8f, -2.4f), new Vector2(-15.2f, 15.8f),
                         new Vector2(-32.6f, 8.4f), new Vector2(28.4f, 8.2f), new Vector2(30.4f, -7.6f),
                         new Vector2(-22.6f, -8.6f), new Vector2(-31.6f, -4.6f), new Vector2(20.6f, 18.6f),
                         new Vector2(6.4f, 18.8f), new Vector2(-16.4f, 6.6f), new Vector2(34.6f, 12.6f),
                         new Vector2(-30.6f, 21.2f), new Vector2(16.6f, -6.4f), new Vector2(-34.6f, -10.6f)
                     })
                AddProp(props, "bush", p, Vector2.zero, Vector2.zero);

            foreach (var p in new[]
                     {
                         new Vector2(-17.8f, 5.4f), new Vector2(-15.0f, 13.2f), new Vector2(-11.6f, 8.6f),
                         new Vector2(-4.0f, 12.8f), new Vector2(2.4f, 9.8f), new Vector2(8.8f, 6.8f),
                         new Vector2(12.4f, 10.0f), new Vector2(18.6f, 8.8f), new Vector2(18.0f, -1.2f),
                         new Vector2(14.2f, -9.4f), new Vector2(9.0f, -11.2f), new Vector2(-3.2f, -9.8f),
                         new Vector2(-12.0f, -12.8f), new Vector2(-20.6f, -3.6f), new Vector2(6.4f, -6.6f),
                         new Vector2(-7.4f, 2.8f), new Vector2(21.4f, 4.2f), new Vector2(-22.6f, 11.4f),
                         new Vector2(27.4f, 2.4f), new Vector2(-29.6f, -2.4f), new Vector2(-13.6f, 21.0f),
                         new Vector2(10.6f, -13.6f), new Vector2(-32.6f, -8.4f), new Vector2(33.4f, -2.6f)
                     })
                AddProp(props, "fern", p, Vector2.zero, Vector2.zero);

            foreach (var p in new[]
                     {
                         new Vector2(-14.9f, 6.4f), new Vector2(-14.2f, 6.1f), new Vector2(16.0f, 5.4f),
                         new Vector2(16.6f, 5.8f), new Vector2(-4.8f, -6.8f), new Vector2(10.2f, 8.4f),
                         new Vector2(13.9f, 8.3f), new Vector2(-18.6f, 4.8f), new Vector2(-5.4f, 12.4f),
                         new Vector2(19.4f, 12.2f), new Vector2(-28.4f, -6.6f), new Vector2(7.4f, 16.2f)
                     })
                AddProp(props, "mushroom_red", p, Vector2.zero, Vector2.zero);
            foreach (var p in new[]
                     {
                         new Vector2(-13.6f, 6.8f), new Vector2(17.2f, 8.6f), new Vector2(9.6f, -9.0f),
                         new Vector2(-18.4f, 2.8f), new Vector2(2.8f, 7.8f), new Vector2(-8.2f, -11.6f),
                         new Vector2(14.7f, 5.8f), new Vector2(-10.6f, 5.2f), new Vector2(24.4f, 6.4f),
                         new Vector2(-21.4f, -12.8f), new Vector2(4.4f, 18.4f), new Vector2(31.4f, -9.4f)
                     })
                AddProp(props, "mushroom_brown", p, Vector2.zero, Vector2.zero);

            var flowerSprites = new[] { "flower_white", "flower_purple", "flower_white", "flower_yellow", "flower_purple", "flower_pink" };
            var flowerPos = new[]
            {
                new Vector2(-19.0f, 4.5f), new Vector2(-18.2f, 5.1f), new Vector2(-16.6f, 1.8f), new Vector2(-10.3f, 0.6f),
                new Vector2(-9.8f, 10.6f), new Vector2(-7.8f, 8.6f), new Vector2(-1.2f, 4.4f), new Vector2(1.4f, 2.6f),
                new Vector2(4.2f, 4.4f), new Vector2(6.8f, 9.8f), new Vector2(12.4f, 10.8f), new Vector2(13.8f, 3.8f),
                new Vector2(19.8f, 5.4f), new Vector2(18.8f, 0.4f), new Vector2(12.0f, -3.4f), new Vector2(8.2f, -10.6f),
                new Vector2(0.2f, -8.8f), new Vector2(-8.6f, -6.8f), new Vector2(-2.2f, 12.2f), new Vector2(3.4f, 12.2f),
                new Vector2(3.6f, -4.2f), new Vector2(19.8f, 12.6f), new Vector2(-15.2f, 1.2f), new Vector2(10.4f, 5.2f),
                new Vector2(-22.6f, 22.8f), new Vector2(-27.4f, 23.4f), new Vector2(-30.6f, 21.6f), new Vector2(20.6f, 16.8f),
                new Vector2(25.6f, 20.6f), new Vector2(30.4f, 15.6f), new Vector2(-33.6f, -8.8f), new Vector2(-21.6f, -11.2f),
                new Vector2(-29.8f, -18.4f), new Vector2(18.6f, -17.6f), new Vector2(27.4f, -19.6f), new Vector2(33.4f, -14.6f),
                new Vector2(-4.6f, -14.8f), new Vector2(5.4f, -15.8f), new Vector2(11.4f, -13.4f), new Vector2(-13.6f, -9.6f),
                new Vector2(14.4f, 14.4f), new Vector2(-6.4f, 18.8f), new Vector2(4.6f, 21.4f), new Vector2(28.6f, 19.4f)
            };
            for (int i = 0; i < flowerPos.Length; i++)
                AddProp(props, flowerSprites[i % flowerSprites.Length], flowerPos[i], Vector2.zero, Vector2.zero);

            // ---------- NPC 与场景文字 ----------
            var npcsRoot = new GameObject("NPCs").transform;
            npcsRoot.SetParent(mapRoot, false);
            var labels = CreateWorldLabelsRoot(mapRoot, cam);
            AddNpc(npcsRoot, labels, font, 4, 5, new Vector2(-24.2f, -15.2f), 2);      // 青丘狐（狐祠旁）
            AddNpc(npcsRoot, labels, font, 1, 2, new Vector2(22.6f, 15.8f), 0);        // NPC2（古树空地）
            AddChatInteract(props, 4, new Vector2(-24.2f, -15.2f));
            AddChatInteract(props, 1, new Vector2(22.6f, 15.8f));

            // v0.3：青丘之山的异兽（收服后消失；九尾狐为可重复 BOSS）
            AddBeast(props, labels, font, "guanguan", new Vector2(18f, 12f));
            AddBeast(props, labels, font, "guanguan", new Vector2(24f, 17f));
            AddBeast(props, labels, font, "chiru", new Vector2(-24f, 16f));
            AddBeast(props, labels, font, "mojing", new Vector2(0f, 3.4f), "墨精 · 蚀影");
            AddBeast(props, labels, font, "jiuweihu", new Vector2(-29f, -14f), "九尾狐 · 狐祠深处");
            AddWorldLabel(labels, "ExitLabel_Tangting", new Vector2(0f, 23.4f), "堂庭山道 ↑", font, 32, Palette.ParchmentLight);
            AddWorldLabel(labels, "ExitLabel_Village", new Vector2(-39.6f, -5.6f), "← 招摇村", font, 32, Palette.ParchmentLight);
            AddWorldLabel(labels, "Label_Ruins", new Vector2(0f, 4.6f), "石圈遗迹", font, 30, Palette.GoldLight);
            AddWorldLabel(labels, "Label_Ancient", new Vector2(20f, 18.2f), "古树空地", font, 30, Palette.ParchmentLight);
            AddWorldLabel(labels, "Label_Pond", new Vector2(-24f, 24.2f), "清池", font, 30, Palette.ParchmentLight);
            AddWorldLabel(labels, "Label_Migu", new Vector2(22f, -8.2f), "迷谷林", font, 30, Palette.ParchmentLight);
            AddWorldLabel(labels, "Label_Stream", new Vector2(0f, -16.4f), "南溪石滩", font, 30, Palette.ParchmentLight);
            AddWorldLabel(labels, "Label_Shrine", new Vector2(-26f, -9.6f), "狐祠", font, 30, Palette.ParchmentLight);

            // ---------- 玩家 ----------
            var player = CreatePlayer(mapRoot, new Vector2(-38.8f, -9.5f), pMin, pMax);

            // ---------- 出口 / 出生点 ----------
            var exits = new GameObject("Exits").transform;
            exits.SetParent(mapRoot, false);
            AddExit(exits, "Exit_ToVillage", new Vector2(-42.6f, -9.5f), new Vector2(3.2f, 7.2f), "Village", "FromForest", "返回招摇村…");
            AddExit(exits, "Exit_ToTangting", new Vector2(0f, 26.4f), new Vector2(3.0f, 2.2f), "Tangting", "FromForest", "北上堂庭山道…");

            var spawns = new GameObject("SpawnPoints").transform;
            spawns.SetParent(mapRoot, false);
            AddSpawn(spawns, "Spawn_Default", new Vector2(-38.8f, -9.5f));
            AddSpawn(spawns, "Spawn_FromVillage", new Vector2(-38.8f, -9.5f));
            AddSpawn(spawns, "Spawn_FromTangting", new Vector2(0f, 24f));

            FinalizeMap(map, mapRoot, player, follow, cam, font, "title_forest", WorldHint);

            EditorSceneManager.SaveScene(scene, ProjectSetup.ForestScenePath);
            Debug.Log("[山海经录] 已生成青丘林场景: " + ProjectSetup.ForestScenePath);
        }
    
        static Interactable AddChatInteract(Transform props, int npcIndex, Vector2 npcPos)
        {
            var prof = VillagerService.Get(npcIndex);
            var it = AddInteract(props, "Chat_NPC" + (npcIndex + 1), npcPos + new Vector2(0f, 0.2f), InteractKind.Chat, "交谈 · " + prof.name, 2.0f);
            it.npcIndex = npcIndex;
            it.title = prof.name;
            return it;
        }
}
}
