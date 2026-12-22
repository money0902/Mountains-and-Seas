using UnityEditor.SceneManagement;
using UnityEngine;

namespace Shanhai.EditorTools
{
    /// <summary>
    /// v0.3 新增地图：丽麂水泽（招摇之水，育沛/赤鱬/旋龟）与堂庭山道（白猿/鹿蜀/山精/水玉棪木）。
    /// </summary>
    public static partial class SceneBaker
    {
        static readonly string[] PoolLili = { "FRG_BERRY", "FRG_DANDELION", "FRG_SHOOT", "FRG_LEEK" };
        static readonly string[] PoolTangting = { "FRG_MUSHROOM_B", "FRG_FERN", "FRG_DANDELION" };

        /// <summary>放置一只异兽：像素小人 + 游走组件 + 对战交互点。</summary>
        static void AddBeast(Transform props, Transform labels, Font font, string beastKey, Vector2 pos, string label = null)
        {
            var def = BeastService.Get(beastKey);
            string name = def != null ? def.name : beastKey;

            var go = new GameObject("Beast_" + beastKey);
            go.transform.SetParent(props, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            var pc = go.AddComponent<PixelCharacter>();
            pc.beastKey = beastKey;
            pc.npcIndex = -1;
            pc.facing = 0;
            pc.Build();
            go.AddComponent<BeastEntity>().beastKey = beastKey;

            var it = AddInteract(props, "Battle_" + beastKey, pos + new Vector2(0f, 0.2f), InteractKind.Battle,
                "对战 · " + name + "（" + WuXingUtil.Names[(int)def.element] + "）", 2.0f);
            it.beastKey = beastKey;
            it.title = name;

            AddWorldLabel(labels, "BeastTag_" + beastKey, pos + new Vector2(0f, 1.55f),
                string.IsNullOrEmpty(label) ? name : label, font, 34, new Color(0.95f, 0.62f, 0.45f, 1f));
        }

        // ============================================================ 丽麂水泽（72×52）
        public static void BakeLiliScene()
        {
            PropCounts.Clear();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var font = BakeFont();

            var cam = CreateCamera();
            var camMin = new Vector2(-36f, -26f);
            var camMax = new Vector2(36f, 26f);
            var pMin = new Vector2(-34.2f, -24.2f);
            var pMax = new Vector2(34.2f, 24.2f);
            var map = CreateMapRoot("lili", "丽麂水泽", camMin, camMax, pMin, pMax, cam, out CameraFollow2D follow, out Transform mapRoot);

            AddGround(mapRoot, "lili_ground");

            var props = new GameObject("Props").transform;
            props.SetParent(mapRoot, false);

            // 水洼碰撞（对应地面图上的五片大水洼）
            AddPondCollider(props, "Pond1", new Vector2(12.5f, 12.5f), new Vector2(17f, 9f));
            AddPondCollider(props, "Pond2", new Vector2(55f, 10.6f), new Vector2(19f, 10f));
            AddPondCollider(props, "Pond3", new Vector2(35f, 26.9f), new Vector2(14f, 8f));
            AddPondCollider(props, "Pond4", new Vector2(11.2f, 40f), new Vector2(21f, 10f));
            AddPondCollider(props, "Pond5", new Vector2(56.2f, 41.2f), new Vector2(17f, 9.5f));
            // 溪流（蜿蜒西去）
            AddPondCollider(props, "Stream", new Vector2(2f, 29.8f), new Vector2(4f, 3.4f));

            // 装饰：芦苇、石滩、水灯
            foreach (var p in new[] {
                new Vector2(-30f, 16f), new Vector2(-26f, -10f), new Vector2(24f, -18f), new Vector2(28f, 22f),
                new Vector2(-8f, -16f), new Vector2(8f, 6f), new Vector2(40f, -2f), new Vector2(-20f, 2f) })
                AddProp(props, "bush", p, Vector2.zero, Vector2.zero);
            foreach (var p in new[] {
                new Vector2(-32f, 22f), new Vector2(30f, 8f), new Vector2(-18f, -20f), new Vector2(20f, 18f) })
                AddProp(props, "stone_lamp", p, new Vector2(0.7f, 0.4f), new Vector2(0f, 0.2f));

            // 采集点：育沛（水边特产）+ 山货
            for (int i = 0; i < 4; i++)
            {
                var pos = new[] { new Vector2(6f, 19f), new Vector2(48f, 17f), new Vector2(28f, 33f), new Vector2(18f, 43f) }[i];
                AddForage(props, "flower_purple", pos, null, singleItem: "MAT_YPEI");
            }
            foreach (var pos in new[] { new Vector2(-14f, 8f), new Vector2(22f, -8f), new Vector2(-6f, -6f), new Vector2(38f, 30f) })
                AddForage(props, "flower_red", pos, PoolLili);

            // 异兽：赤鱬、旋龟
            var npcsRoot = new GameObject("NPCs").transform;
            npcsRoot.SetParent(mapRoot, false);
            var labels = CreateWorldLabelsRoot(mapRoot, cam);
            AddBeast(props, labels, font, "chiru", new Vector2(14f, 20f));
            AddBeast(props, labels, font, "xuangui", new Vector2(46f, 12f), "旋龟 · 鸟首蛇尾");

            AddWorldLabel(labels, "Label_Lili", new Vector2(-6f, 24f), "丽麂之水", font, 34, Palette.GoldLight);
            AddWorldLabel(labels, "Label_Ypei", new Vector2(6f, 21.4f), "育沛 · 水边琥珀", font, 28, Palette.ParchmentLight);
            AddWorldLabel(labels, "ExitLabel", new Vector2(31f, -20f), "招摇村 →", font, 32, Palette.ParchmentLight);

            // ---------- 玩家 ----------
            var player = CreatePlayer(mapRoot, new Vector2(-28f, -14f), pMin, pMax);

            // ---------- 出口 / 出生点 ----------
            var exits = new GameObject("Exits").transform;
            exits.SetParent(mapRoot, false);
            AddExit(exits, "Exit_ToVillage", new Vector2(34.4f, -20f), new Vector2(2.4f, 8f), "Village", "FromLili", "回到招摇村…");

            var spawns = new GameObject("SpawnPoints").transform;
            spawns.SetParent(mapRoot, false);
            AddSpawn(spawns, "Spawn_Default", new Vector2(-28f, -14f));
            AddSpawn(spawns, "Spawn_FromVillage", new Vector2(-32f, -14f));

            FinalizeMap(map, mapRoot, player, follow, cam, font, "title_lili", WorldHint);

            EditorSceneManager.SaveScene(scene, ProjectSetup.LiliScenePath);
            Debug.Log("[山海经录] 已生成丽麂水泽场景: " + ProjectSetup.LiliScenePath);
        }

        // ============================================================ 堂庭山道（72×52）
        public static void BakeTangtingScene()
        {
            PropCounts.Clear();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var font = BakeFont();

            var cam = CreateCamera();
            var camMin = new Vector2(-36f, -26f);
            var camMax = new Vector2(36f, 26f);
            var pMin = new Vector2(-34.2f, -24.2f);
            var pMax = new Vector2(34.2f, 24.2f);
            var map = CreateMapRoot("tangting", "堂庭山道", camMin, camMax, pMin, pMax, cam, out CameraFollow2D follow, out Transform mapRoot);

            AddGround(mapRoot, "tangting_ground");

            var props = new GameObject("Props").transform;
            props.SetParent(mapRoot, false);

            // 山道两侧岩壁
            foreach (var p in new[] {
                new Vector2(-24f, 14f), new Vector2(-14f, 22f), new Vector2(6f, 24f), new Vector2(22f, 20f),
                new Vector2(-30f, -6f), new Vector2(-20f, -18f), new Vector2(10f, -20f), new Vector2(26f, -14f) })
                AddProp(props, "rock", p, new Vector2(2.2f, 1.1f), new Vector2(0f, 0.5f));
            foreach (var p in new[] {
                new Vector2(-32f, 4f), new Vector2(-6f, 12f), new Vector2(18f, 6f), new Vector2(32f, 14f),
                new Vector2(-12f, -8f), new Vector2(14f, -6f) })
                AddProp(props, "rock", p, new Vector2(3.0f, 1.5f), new Vector2(0f, 0.7f), 1.5f);
            // 山道上的树
            foreach (var p in new[] { new Vector2(-28f, 20f), new Vector2(-2f, 18f), new Vector2(30f, -20f), new Vector2(-34f, -14f) })
                AddProp(props, "tree_pine", p, new Vector2(1.2f, 0.6f), new Vector2(0f, 0.35f));

            // 采集点：棪木（堂庭特产）、山货与水玉
            foreach (var pos in new[] { new Vector2(-18f, 6f), new Vector2(8f, 14f), new Vector2(26f, -2f), new Vector2(-26f, -10f) })
                AddForage(props, "log", pos, null, singleItem: "MAT_YANMU");
            foreach (var pos in new[] { new Vector2(-10f, -2f), new Vector2(20f, 10f), new Vector2(-22f, 16f), new Vector2(4f, -14f) })
                AddForage(props, "mushroom_brown", pos, PoolTangting);
            AddForage(props, "flower_white", new Vector2(30f, 6f), null, singleItem: "MIN_QUARTZ");

            // 岩石可敲（水玉多出于堂庭）
            AddNode(props, "rock", new Vector2(24f, 22f), NodeKind.Rock, true);
            AddNode(props, "rock", new Vector2(-30f, 18f), NodeKind.Rock, true);

            // 异兽：白猿 ×2、鹿蜀、山精
            var npcsRoot = new GameObject("NPCs").transform;
            npcsRoot.SetParent(mapRoot, false);
            var labels = CreateWorldLabelsRoot(mapRoot, cam);
            AddBeast(props, labels, font, "baiyuan", new Vector2(10f, 6f));
            AddBeast(props, labels, font, "baiyuan", new Vector2(-10f, -8f));
            AddBeast(props, labels, font, "lushu", new Vector2(18f, -12f), "鹿蜀 · 音如谣");
            AddBeast(props, labels, font, "shanjing", new Vector2(-20f, 10f), "山精 · 石灵");

            AddWorldLabel(labels, "Label_Tangting", new Vector2(2f, 14f), "堂庭之山 · 多白猿多水玉", font, 32, Palette.GoldLight);
            AddWorldLabel(labels, "ExitLabel", new Vector2(-6f, -22.6f), "↓ 青丘林", font, 32, Palette.ParchmentLight);

            // ---------- 玩家 ----------
            var player = CreatePlayer(mapRoot, new Vector2(0f, -20f), pMin, pMax);

            // ---------- 出口 / 出生点 ----------
            var exits = new GameObject("Exits").transform;
            exits.SetParent(mapRoot, false);
            AddExit(exits, "Exit_ToForest", new Vector2(0f, -25.2f), new Vector2(4f, 2.4f), "Forest", "FromTangting", "下山回青丘林…");

            var spawns = new GameObject("SpawnPoints").transform;
            spawns.SetParent(mapRoot, false);
            AddSpawn(spawns, "Spawn_Default", new Vector2(0f, -20f));
            AddSpawn(spawns, "Spawn_FromForest", new Vector2(0f, 22f));

            FinalizeMap(map, mapRoot, player, follow, cam, font, "title_tangting", WorldHint);

            EditorSceneManager.SaveScene(scene, ProjectSetup.TangtingScenePath);
            Debug.Log("[山海经录] 已生成堂庭山道场景: " + ProjectSetup.TangtingScenePath);
        }
    }
}
