using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Shanhai.EditorTools
{
    /// <summary>
    /// 场景烘焙器：把主界面（登场动画 / 录师名帖 / 序章）以及四张地图（招摇村、青丘林、青禾农场、临川市）的全部物体
    /// 真正生成并保存进 Assets/Scenes 下的场景文件。烘焙之后所有东西都能在 Hierarchy / Scene / Inspector 里直接选中、拖动、修改。
    ///
    /// 菜单：山海经录 / 重新生成场景 / ...
    /// 注意：重新生成会用默认布局覆盖你手动修改过的场景，请谨慎使用。
    /// </summary>
    [InitializeOnLoad]
    public static partial class SceneBaker
    {
        // 自动化烘焙用的请求文件：项目 Temp 目录下出现这个文件时，编辑器编译完会自动执行一次「生成全部场景」（v0.3）
        const string RequestFile = "Temp/shanhai_bake_request";

        static readonly Dictionary<string, int> PropCounts = new Dictionary<string, int>();

        static SceneBaker()
        {
            EditorApplication.delayCall += CheckRequest;
        }

        static void CheckRequest()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            try
            {
                if (!File.Exists(RequestFile)) return;
                File.Delete(RequestFile);
                Debug.Log("[山海经录] 收到烘焙请求，开始生成全部场景…");
                BakeAll(false);
            }
            catch (System.Exception e)
            {
                Debug.LogError("[山海经录] 自动烘焙失败: " + e);
            }
        }

        // ------------------------------------------------------------ 菜单
        [MenuItem("山海经录/重新生成场景/全部场景（主界面 + 招摇村 + 青丘林 + 青禾农场 + 临川市）", false, 40)]
        public static void BakeAllMenu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[山海经录] 请先退出 Play 模式再重新生成场景。"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BakeAll(true);
        }

        [MenuItem("山海经录/重新生成场景/仅主界面 Main", false, 41)]
        public static void BakeMainMenu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[山海经录] 请先退出 Play 模式再重新生成场景。"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            PrepareArt();
            BakeMainScene();
            ProjectSetup.ApplyBuildSettings();
            Debug.Log("[山海经录] 主界面场景已重新生成（Main.unity）。");
        }

        [MenuItem("山海经录/重新生成场景/仅招摇村 Village", false, 42)]
        public static void BakeVillageMenu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[山海经录] 请先退出 Play 模式再重新生成场景。"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            PrepareArt();
            BakeVillageScene();
            ProjectSetup.ApplyBuildSettings();
            Debug.Log("[山海经录] 招摇村场景已重新生成（Village.unity）。");
        }

        [MenuItem("山海经录/重新生成场景/仅青丘林 Forest", false, 43)]
        public static void BakeForestMenu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[山海经录] 请先退出 Play 模式再重新生成场景。"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            PrepareArt();
            BakeForestScene();
            ProjectSetup.ApplyBuildSettings();
            Debug.Log("[山海经录] 青丘林场景已重新生成（Forest.unity）。");
        }

        [MenuItem("山海经录/重新生成场景/仅青禾农场 Farm", false, 44)]
        public static void BakeFarmMenu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[山海经录] 请先退出 Play 模式再重新生成场景。"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            PrepareArt();
            BakeFarmScene();
            ProjectSetup.ApplyBuildSettings();
            Debug.Log("[山海经录] 青禾农场场景已重新生成（Farm.unity）。");
        }

        [MenuItem("山海经录/重新生成场景/仅临川市 City", false, 45)]
        public static void BakeCityMenu()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[山海经录] 请先退出 Play 模式再重新生成场景。"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            PrepareArt();
            BakeCityScene();
            ProjectSetup.ApplyBuildSettings();
            Debug.Log("[山海经录] 临川市场景已重新生成（City.unity）。");
        }

        static void PrepareArt()
        {
            ProjectSetup.EnsureArtImported();
            AssetDatabase.Refresh();
            PixelArt.ClearCache();
            UIFactory.ClearCache();
            ItemDatabase.ClearCache();
            ShopCatalog.ClearCache();
        }

        public static void BakeAll(bool prompt)
        {
            if (EditorApplication.isPlaying) return;
            PrepareArt();
            BakeMainScene();
            BakeVillageScene();
            BakeForestScene();
            BakeFarmScene();
            BakeCityScene();
            BakeLiliScene();
            BakeTangtingScene();
            ProjectSetup.ApplyBuildSettings();
            if (File.Exists(ProjectSetup.MainScenePath))
                EditorSceneManager.OpenScene(ProjectSetup.MainScenePath, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            Debug.Log("[山海经录] 场景烘焙完成：Main / Village / Forest / Farm / City / Lili / Tangting 已写入 Assets/Scenes，Build Settings 已更新为 7 个场景。");
        }

        // ============================================================ 主界面 Main
        public static void BakeMainScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var font = BakeFont();

            // 全局状态（跨场景保留，切换地图不丢）
            var stateGo = new GameObject("Game State");
            stateGo.AddComponent<GameStateManager>();

            // 主界面总控
            var bootGo = new GameObject("GameBootstrap");
            var boot = bootGo.AddComponent<GameBootstrap>();
            boot.runMainFlow = true;
            boot.firstMapScene = "Village";
            boot.storyResource = "Story/prologue";

            CreateCamera();
            CreateEventSystem();
            var canvas = CreateCanvas();

            var intro = IntroScreen.Build(canvas.transform, font, font);
            var creation = CreationScreen.Build(canvas.transform, font, font);
            creation.gameObject.SetActive(false);
            var story = StoryScreen.Build(canvas.transform, font, font);
            story.gameObject.SetActive(false);

            boot.uiCanvas = canvas;
            boot.introScreen = intro;
            boot.creationScreen = creation;
            boot.storyScreen = story;

            EditorSceneManager.SaveScene(scene, ProjectSetup.MainScenePath);
            Debug.Log("[山海经录] 已生成主界面场景: " + ProjectSetup.MainScenePath);
        }

        // ============================================================ 通用搭建工具
        static Font BakeFont()
        {
            // 烘焙时先挂一个内置字体占位；运行时由 FontResolver 统一换成系统雅黑 / 楷体
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        static Camera CreateCamera()
        {
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Palette.Night;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 100f;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            camGo.AddComponent<AudioListener>();
            return cam;
        }

        static Canvas CreateCanvas()
        {
            var canvasGo = new GameObject("UI Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        static void CreateEventSystem()
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        static void AddGround(Transform parent, string groundSprite)
        {
            var ground = new GameObject("Ground");
            ground.transform.SetParent(parent, false);
            var sr = ground.AddComponent<SpriteRenderer>();
            sr.sprite = PixelArt.Ground(groundSprite);
            sr.sortingOrder = -10000;
        }

        static GameObject AddProp(Transform parent, string spriteName, Vector2 pos, Vector2 colliderSize, Vector2 colliderOffset, float scale = 1f)
        {
            int n;
            PropCounts.TryGetValue(spriteName, out n);
            n++;
            PropCounts[spriteName] = n;
            string objName = n == 1 ? spriteName : spriteName + "_" + n.ToString("00");

            var go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            if (!Mathf.Approximately(scale, 1f)) go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PixelArt.Prop(spriteName);
            sr.sortingOrder = 1000 + Mathf.RoundToInt(-pos.y * 100f);
            if (colliderSize != Vector2.zero)
            {
                var col = go.AddComponent<BoxCollider2D>();
                col.size = colliderSize;
                col.offset = colliderOffset;
            }
            return go;
        }

        /// <summary>资源节点：树 / 竹 / 迷谷树 / 大木桩 / 岩石 / 大岩石 / 杂草。挂上 ResourceNode 并按表 14 填好默认掉落。</summary>
        static GameObject AddNode(Transform parent, string spriteName, Vector2 pos, NodeKind kind, bool inBook,
            string variant = "oak", bool farmField = false, float scale = 1f)
        {
            Vector2 colSize = Vector2.zero, colOff = Vector2.zero;
            switch (kind)
            {
                case NodeKind.Tree:
                case NodeKind.MiguTree: colSize = new Vector2(0.7f, 0.5f); colOff = new Vector2(0f, 0.25f); break;
                case NodeKind.Bamboo: colSize = new Vector2(0.45f, 0.4f); colOff = new Vector2(0f, 0.2f); break;
                case NodeKind.BigStump:
                    if (variant == "log") { colSize = new Vector2(1.6f, 0.45f); colOff = new Vector2(0f, 0.22f); }
                    else { colSize = new Vector2(0.85f, 0.42f); colOff = new Vector2(0f, 0.21f); }
                    break;
                case NodeKind.Rock: colSize = new Vector2(0.8f, 0.45f); colOff = new Vector2(0f, 0.22f); break;
                case NodeKind.BigRock: colSize = new Vector2(0.75f, 0.4f); colOff = new Vector2(0f, 0.2f); break;
                default: colSize = Vector2.zero; colOff = Vector2.zero; break;   // Weed / Forage 不挡路
            }
            var go = AddProp(parent, spriteName, pos, colSize * scale, colOff * scale, scale);
            var node = go.AddComponent<ResourceNode>();
            node.kind = kind;
            node.inBook = inBook;
            node.variant = variant;
            node.farmField = farmField;
            node.ApplyDefaults();
            return go;
        }

        /// <summary>采集点（E 拾取，每次休息刷新）。pool 为空时用固定物品（singleItem）。</summary>
        static GameObject AddForage(Transform parent, string spriteName, Vector2 pos, string[] pool,
            string rareItem = null, float rareChance = 0f, string singleItem = null)
        {
            var go = AddProp(parent, spriteName, pos, Vector2.zero, Vector2.zero);
            var node = go.AddComponent<ResourceNode>();
            node.kind = NodeKind.Forage;
            node.regrowSeconds = 0f;
            node.hp = node.maxHp = 1f;
            node.foragePool = (pool != null && pool.Length > 0) ? pool : new[] { singleItem };
            node.rareItem = rareItem ?? "";
            node.rareChance = rareChance;
            return go;
        }

        static Interactable AddInteract(Transform parent, string name, Vector2 pos, InteractKind kind, string prompt, float radius = 1.9f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            var it = go.AddComponent<Interactable>();
            it.kind = kind;
            it.prompt = prompt;
            it.radius = radius;
            return it;
        }

        static void AddPondCollider(Transform parent, string name, Vector2 center, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(center.x, center.y, 0f);
            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        static Transform CreateWorldLabelsRoot(Transform mapRoot, Camera cam)
        {
            var go = new GameObject("WorldLabels", typeof(Canvas));
            go.transform.SetParent(mapRoot, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = cam;
            canvas.sortingOrder = 32000;   // 注意：sortingOrder 是 short 类型，超过 32767 会溢出变负
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(3000f, 1700f);
            rt.localScale = Vector3.one * 0.02f;
            rt.localPosition = Vector3.zero;
            return go.transform;
        }

        static Text AddWorldLabel(Transform labelsRoot, string name, Vector2 worldPos, string label, Font font, int fontSize, Color color)
        {
            var text = UIFactory.CenterText(labelsRoot, name, label, fontSize, color, TextAnchor.MiddleCenter, Vector2.zero,
                new Vector2(520f, 90f), font, shadow: true);
            text.fontStyle = FontStyle.Bold;
            text.rectTransform.anchoredPosition = worldPos / 0.02f;
            return text;
        }

        static void AddNpc(Transform npcsRoot, Transform labelsRoot, Font font, int npcIndex, int npcNumber, Vector2 pos, int facing, string label = null)
        {
            var go = new GameObject("NPC" + npcNumber);
            go.transform.SetParent(npcsRoot, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            var pc = go.AddComponent<PixelCharacter>();
            pc.npcIndex = npcIndex;
            pc.facing = facing;
            pc.frame = 0;
            pc.Build();

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.28f;
            col.offset = new Vector2(0f, 0.3f);
            col.isTrigger = true;   // 只做站位标记，不挡路

            AddWorldLabel(labelsRoot, "NPC" + npcNumber + "Tag", pos + new Vector2(0f, 1.55f),
                string.IsNullOrEmpty(label) ? "NPC" + npcNumber : label, font, 34, Palette.ParchmentLight);
        }

        static PlayerController CreatePlayer(Transform mapRoot, Vector2 pos, Vector2 boundsMin, Vector2 boundsMax)
        {
            var go = new GameObject("Player");
            go.tag = "Player";
            go.transform.SetParent(mapRoot, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);

            var pc = go.AddComponent<PixelCharacter>();
            pc.npcIndex = -1;
            pc.gender = 0;
            pc.skin = 0;
            pc.hairStyle = 0;
            pc.hairColor = 0;
            pc.outfitColor = 0;
            pc.facing = 0;
            pc.frame = 0;
            pc.Build();

            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.26f;
            col.offset = new Vector2(0f, 0.3f);

            var ctrl = go.AddComponent<PlayerController>();
            ctrl.moveSpeed = 4.2f;
            ctrl.visual = pc;
            ctrl.boundsMin = boundsMin;
            ctrl.boundsMax = boundsMax;

            // 工具 / 快捷栏操作
            go.AddComponent<ToolUseController>();
            return ctrl;
        }

        static void AddExit(Transform parent, string name, Vector2 pos, Vector2 size, string targetScene, string targetSpawnId, string caption)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = size;
            var exit = go.AddComponent<MapExit>();
            exit.targetScene = targetScene;
            exit.targetSpawnId = targetSpawnId;
            exit.caption = caption;
        }

        /// <summary>房间的门（同场景）：玩家走入触发区后回到室外对应出生点。</summary>
        static void AddRoomExit(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = size;
            var exit = go.AddComponent<MapExit>();
            exit.sameSceneRoom = true;
        }

        static void AddSpawn(Transform parent, string name, Vector2 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            var sp = go.AddComponent<SpawnPoint>();
            sp.id = name.StartsWith("Spawn_") ? name.Substring(6) : name;
        }

        static MapController CreateMapRoot(string mapId, string mapTitle, Vector2 camMin, Vector2 camMax,
            Vector2 playerMin, Vector2 playerMax, Camera cam, out CameraFollow2D follow, out Transform mapRoot)
        {
            follow = cam.gameObject.AddComponent<CameraFollow2D>();
            follow.boundsMin = camMin;
            follow.boundsMax = camMax;
            follow.smooth = 0f;

            var mapGo = new GameObject("Map");
            var map = mapGo.AddComponent<MapController>();
            map.mapId = mapId;
            map.mapTitle = mapTitle;
            map.cameraBoundsMin = camMin;
            map.cameraBoundsMax = camMax;
            map.playerBoundsMin = playerMin;
            map.playerBoundsMax = playerMax;
            map.mapOrthoSize = 6f;
            mapRoot = mapGo.transform;
            return map;
        }

        // ------------------------------------------------------------ 地图 HUD / 暂停菜单 / 黑屏
        class MapHudRefs
        {
            public GameObject pauseRoot;
            public Button menuButton, resumeButton, replayButton, resetButton, quitButton;
            public Text playerTagText;
        }

        static MapHudRefs BuildMapHud(Transform canvas, Font font, string titleSprite, string hint)
        {
            var refs = new MapHudRefs();
            var hud = UIFactory.Rect(canvas, "HUD", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            hud.offsetMin = Vector2.zero;
            hud.offsetMax = Vector2.zero;

            // 画面铺满整个窗口，不再加书页画框

            // 左上题签
            var title = UIFactory.Image(hud, "Title", PixelArt.UI(titleSprite), Color.white,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(38f, -2f), new Vector2(460f, 79f));
            title.raycastTarget = false;

            // 右上菜单按钮
            refs.menuButton = UIFactory.Button(hud, "MenuButton", "菜单", new Vector2(120f, 52f), new Vector2(1f, 1f),
                new Vector2(-82f, -36f), font, 26, Palette.Ink, null, false);

            // 左下操作提示
            var hintBg = UIFactory.Image(hud, "HintBg", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)),
                Color.white, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(28f, 20f), new Vector2(560f, 78f));
            hintBg.type = Image.Type.Sliced;
            hintBg.raycastTarget = false;
            UIFactory.Text(hud, "HintText", hint, 20, Palette.ParchmentLight,
                TextAnchor.MiddleCenter, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0.5f, 0.5f),
                new Vector2(28f + 280f, 20f + 39f), new Vector2(540f, 72f), font, lineSpacing: 1.12f);

            // 右下角色名牌
            var tagBg = UIFactory.Image(hud, "PlayerTagBg", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)),
                Color.white, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-40f, 22f), new Vector2(340f, 52f));
            tagBg.type = Image.Type.Sliced;
            tagBg.raycastTarget = false;
            refs.playerTagText = UIFactory.Text(hud, "PlayerTagText", "录师 · 拾遗  （男）", 24, Palette.GoldLight,
                TextAnchor.MiddleCenter, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f),
                new Vector2(-40f - 170f, 22f + 26f), new Vector2(340f, 52f), font);

            // 暂停面板（画布的直接子物体；运行时界面会插在 HUD 与它之间）
            refs.pauseRoot = UIFactory.Rect(canvas, "PauseMenu", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero).gameObject;
            var pauseRt = refs.pauseRoot.GetComponent<RectTransform>();
            pauseRt.offsetMin = Vector2.zero;
            pauseRt.offsetMax = Vector2.zero;
            UIFactory.FullImage(refs.pauseRoot.transform, "Dim", null, new Color(0.05f, 0.04f, 0.03f, 0.62f), raycast: true);

            var panel = UIFactory.Image(refs.pauseRoot.transform, "PausePanel", UIFactory.Sliced("UI/panel", new Vector4(12, 12, 12, 12)),
                Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(560f, 500f), raycast: true);
            panel.type = Image.Type.Sliced;

            UIFactory.CenterText(panel.transform, "PauseTitle", "暂  停", 52, Palette.Ink, TextAnchor.MiddleCenter,
                new Vector2(0f, 176f), new Vector2(480f, 70f), font, false, FontStyle.Bold);
            UIFactory.CenterImage(panel.transform, "PauseDivider", PixelArt.UI("divider"), Color.white,
                new Vector2(0f, 126f), new Vector2(380f, 10f));

            refs.resumeButton = UIFactory.Button(panel.transform, "ResumeButton", "继续游戏", new Vector2(300f, 62f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 58f), font, 28, Palette.White, null, true, true);
            refs.resetButton = UIFactory.Button(panel.transform, "ResetButton", "重置存档", new Vector2(300f, 62f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -20f), font, 28, Palette.Ink, null, false);
            refs.quitButton = UIFactory.Button(panel.transform, "QuitButton", "退出游戏", new Vector2(300f, 62f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -98f), font, 28, Palette.Ink, null, false);
            UIFactory.CenterText(panel.transform, "PauseHint", "章节回看在「手札 · 章节」里　·　进度会自动保存", 20, Palette.InkSoft, TextAnchor.MiddleCenter,
                new Vector2(0f, -176f), new Vector2(480f, 34f), font);

            refs.pauseRoot.SetActive(false);
            return refs;
        }

        static MapFader BuildMapFader(Transform canvas, Font font)
        {
            var rt = UIFactory.Rect(canvas, "Map Fade", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var fader = rt.gameObject.AddComponent<MapFader>();
            var img = UIFactory.FullImage(rt, "Black", null, Color.black, raycast: false);
            var caption = UIFactory.CenterText(rt, "Caption", "", 34, new Color(0.93f, 0.86f, 0.72f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0f, 0f), new Vector2(1100f, 64f), font, shadow: true);
            caption.GetComponent<FontMarker>().story = true;
            caption.gameObject.SetActive(false);
            fader.fadeImage = img;
            fader.captionText = caption;
            return fader;
        }

        static void FinalizeMap(MapController map, Transform mapRoot, PlayerController player, CameraFollow2D follow,
            Camera cam, Font font, string titleSprite, string hint)
        {
            var canvas = CreateCanvas();
            CreateEventSystem();
            var hud = BuildMapHud(canvas.transform, font, titleSprite, hint);
            var fader = BuildMapFader(canvas.transform, font);
            map.player = player;
            map.cameraFollow = follow;
            map.fader = fader;
            map.pauseRoot = hud.pauseRoot;
            map.menuButton = hud.menuButton;
            map.resumeButton = hud.resumeButton;
            map.replayButton = hud.replayButton;
            map.resetButton = hud.resetButton;
            map.quitButton = hud.quitButton;
            map.playerTagText = hud.playerTagText;
            follow.target = player.transform;
        }

        const string WorldHint = MapController.HintLine;
    }
}
