using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>
    /// 地图场景的总控：出生点、玩家外观、相机边界、HUD / 背包 / 商店面板、暂停菜单、出口转场、
    /// 同场景房间进出、休息、采集与交互判定。挂在每张地图的根物体「Map」上。
    /// </summary>
    public class MapController : MonoBehaviour
    {
        public static MapController Instance { get; private set; }

        /// <summary>左下角操作提示（烘焙场景里的 HintText 会在运行时被替换为这句）。</summary>
        public const string HintLine = "WASD 移动 · F 交互/采集/对话 · J 任务 · E 手札 · B 背包 · M 地图\n1-8 快捷栏 · 右键 送礼/食用 · Esc 菜单";

        [Header("地图信息")]
        public string mapId = "village";
        [Tooltip("进入地图时屏幕上方显示的标题（可留空）")]
        public string mapTitle = "招摇村";
        [Tooltip("相机能看到的地图范围（= 地图画布边界）")]
        public Vector2 cameraBoundsMin = new Vector2(-30f, -17f);
        public Vector2 cameraBoundsMax = new Vector2(30f, 17f);
        [Tooltip("玩家可走动的范围")]
        public Vector2 playerBoundsMin = new Vector2(-28.4f, -14.2f);
        public Vector2 playerBoundsMax = new Vector2(28.4f, 14.2f);
        [Tooltip("室外相机正交尺寸（默认 6）")]
        public float mapOrthoSize = 6f;

        [Header("场景引用（烘焙时已接好，可在 Inspector 更换）")]
        public PlayerController player;
        public CameraFollow2D cameraFollow;
        public MapFader fader;
        public GameObject pauseRoot;
        public Button menuButton;
        public Button resumeButton;
        public Button replayButton;
        public Button resetButton;
        public Button quitButton;
        public Text playerTagText;

        [Header("转场")]
        [Tooltip("碰到出口后黑屏持续的时间（秒）")]
        public float fadeOutDuration = 1f;
        [Tooltip("重新开始 / 重看序章时回到的场景名")]
        public string mainScene = "Main";

        // 运行时生成的界面（不存进场景）
        [HideInInspector] public HudOverlayUI hud;
        [HideInInspector] public InventoryUI inventoryUI;
        [HideInInspector] public ShopUI shopUI;
        [HideInInspector] public JournalUI journalUI;
        [HideInInspector] public ChatUI chatUI;
        [HideInInspector] public SettingsUI settingsUI;
        [HideInInspector] public ChestUI chestUI;
        [HideInInspector] public BattleUI battleUI;
        [HideInInspector] public QuestBoardUI questBoardUI;
        [HideInInspector] public KitchenUI kitchenUI;
        [HideInInspector] public BeastPenUI beastPenUI;
        [HideInInspector] public FishingUI fishingUI;
        [HideInInspector] public FestivalUI festivalUI;
        [HideInInspector] public MineElevatorUI mineElevatorUI;
        [HideInInspector] public AnchorUI anchorUI;
        [HideInInspector] public QuestLogUI questLogUI;
        [HideInInspector] public EventPlayer eventPlayer;
        [HideInInspector] public FarmingManager farming;

        RectTransform runtimeRoot;
        Canvas uiCanvas;
        GameStateManager state;

        bool paused;
        bool transitioning;
        bool resting;
        bool bound;
        bool eventPlaying;
        bool hasHeartGuard;
        Vector2 lastHeartPos;
        string lastHeartMap = "";
        float heartCooldownUntil;
        int lastJournalTab;

        RoomDef currentRoom;
        bool inMine;
        Vector2 mineReturnPos;
        Interactable nearInteractable;
        ResourceNode nearForage;
        readonly List<ResourceNode> forageNodes = new List<ResourceNode>();

        public bool PanelOpen => (inventoryUI != null && inventoryUI.IsOpen) || (shopUI != null && shopUI.IsOpen)
            || (journalUI != null && journalUI.IsOpen) || (chatUI != null && chatUI.IsOpen) || (chestUI != null && chestUI.IsOpen)
            || (battleUI != null && battleUI.IsOpen) || (questBoardUI != null && questBoardUI.IsOpen)
            || (kitchenUI != null && kitchenUI.IsOpen) || (beastPenUI != null && beastPenUI.IsOpen)
            || (fishingUI != null && fishingUI.IsOpen) || (festivalUI != null && festivalUI.IsOpen)
            || (mineElevatorUI != null && mineElevatorUI.IsOpen) || (anchorUI != null && anchorUI.IsOpen)
            || (questLogUI != null && questLogUI.IsOpen) || (settingsUI != null && settingsUI.IsOpen);
        public bool InputBlocked => paused || transitioning || resting || eventPlaying || PanelOpen;
        public bool EventPlaying => eventPlaying;
        public bool NearInteractableOrForage => nearInteractable != null || nearForage != null;
        public RoomDef CurrentRoom => currentRoom;

        // ------------------------------------------------------------ 生命周期
        void Awake()
        {
            Instance = this;
            if (player == null) player = FindObjectOfType<PlayerController>();
            if (cameraFollow == null && Camera.main != null) cameraFollow = Camera.main.GetComponent<CameraFollow2D>();
            if (fader == null) fader = FindObjectOfType<MapFader>(true);
            if (pauseRoot != null) pauseRoot.SetActive(false);
            if (mapOrthoSize <= 0f) mapOrthoSize = 6f;

            // 运行时界面：挂在 ScreenSpaceOverlay 的 UI Canvas 下
            uiCanvas = null;
            if (pauseRoot != null) uiCanvas = pauseRoot.GetComponentInParent<Canvas>();
            if (uiCanvas == null)
            {
                foreach (var c in FindObjectsOfType<Canvas>(true))
                    if (c.renderMode == RenderMode.ScreenSpaceOverlay) { uiCanvas = c; break; }
            }
            if (uiCanvas != null)
            {
                runtimeRoot = UIFactory.Rect(uiCanvas.transform, "RuntimeUI", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                runtimeRoot.offsetMin = Vector2.zero;
                runtimeRoot.offsetMax = Vector2.zero;
                hud = runtimeRoot.gameObject.AddComponent<HudOverlayUI>();
                hud.Build(runtimeRoot);
                inventoryUI = runtimeRoot.gameObject.AddComponent<InventoryUI>();
                inventoryUI.Build(runtimeRoot);
                shopUI = runtimeRoot.gameObject.AddComponent<ShopUI>();
                shopUI.Build(runtimeRoot);
                journalUI = runtimeRoot.gameObject.AddComponent<JournalUI>();
                journalUI.Build(runtimeRoot);
                chatUI = runtimeRoot.gameObject.AddComponent<ChatUI>();
                chatUI.Build(runtimeRoot);
                chestUI = runtimeRoot.gameObject.AddComponent<ChestUI>();
                chestUI.Build(runtimeRoot);
                battleUI = runtimeRoot.gameObject.AddComponent<BattleUI>();
                battleUI.Build(runtimeRoot);
                questBoardUI = runtimeRoot.gameObject.AddComponent<QuestBoardUI>();
                questBoardUI.Build(runtimeRoot);
                kitchenUI = runtimeRoot.gameObject.AddComponent<KitchenUI>();
                kitchenUI.Build(runtimeRoot);
                beastPenUI = runtimeRoot.gameObject.AddComponent<BeastPenUI>();
                beastPenUI.Build(runtimeRoot);
                fishingUI = runtimeRoot.gameObject.AddComponent<FishingUI>();
                fishingUI.Build(runtimeRoot);
                festivalUI = runtimeRoot.gameObject.AddComponent<FestivalUI>();
                festivalUI.Build(runtimeRoot);
                mineElevatorUI = runtimeRoot.gameObject.AddComponent<MineElevatorUI>();
                mineElevatorUI.Build(runtimeRoot);
                anchorUI = runtimeRoot.gameObject.AddComponent<AnchorUI>();
                anchorUI.Build(runtimeRoot);
                questLogUI = runtimeRoot.gameObject.AddComponent<QuestLogUI>();
                questLogUI.Build(runtimeRoot);
                settingsUI = runtimeRoot.gameObject.AddComponent<SettingsUI>();
                settingsUI.Build(runtimeRoot);
                eventPlayer = EventPlayer.Build(runtimeRoot);
            }
            FixOrder();
            WireButtons();
        }

        void FixOrder()
        {
            // 画布子物体顺序：HUD < RuntimeUI < PauseMenu < Map Fade
            if (fader != null) fader.transform.SetAsLastSibling();
            if (runtimeRoot != null && pauseRoot != null && pauseRoot.transform.parent == runtimeRoot.parent)
                runtimeRoot.SetSiblingIndex(pauseRoot.transform.GetSiblingIndex());
        }

        void OnDestroy()
        {
            if (state != null) state.Changed -= UpdatePlayerTag;
            if (Instance == this) Instance = null;
        }

        void WireButtons()
        {
            if (bound) return;
            bound = true;
            if (menuButton != null) menuButton.onClick.AddListener(() => { if (!transitioning && !resting && !PanelOpen && !eventPlaying) OpenSettings(); });
            if (resumeButton != null) resumeButton.onClick.AddListener(() => TogglePause(false));
            if (replayButton != null) replayButton.onClick.AddListener(ReplayPrologue);
            if (resetButton != null) resetButton.onClick.AddListener(ResetAndRestart);
            if (quitButton != null) quitButton.onClick.AddListener(QuitGame);
        }

        IEnumerator Start()
        {
            Time.timeScale = 1f;
            state = GameStateManager.EnsureInstance();
            state.EnsureDefaults();
            FontResolver.ApplyScene(AppFonts.UI, AppFonts.Story);

            // 烘焙进场景的旧操作提示：替换成新键位说明（F 交互 / E 手札）
            var hintT = transform.Find("HUD/HintText");
            if (hintT == null)
            {
                var hintGo = GameObject.Find("UI Canvas/HUD/HintText");
                if (hintGo != null) hintT = hintGo.transform;
            }
            if (hintT != null)
            {
                var ht = hintT.GetComponent<Text>();
                if (ht != null)
                {
                    ht.text = HintLine;
                    ht.fontSize = 18;
                }
            }

            if (hud != null) hud.Bind(this);
            if (inventoryUI != null) inventoryUI.Bind(this);
            if (shopUI != null) shopUI.Bind(this);
            if (journalUI != null) journalUI.Bind(this);
            if (chatUI != null) chatUI.Bind(this);
            if (chestUI != null) chestUI.Bind(this);
            if (battleUI != null) battleUI.Bind(this);
            if (questBoardUI != null) questBoardUI.Bind(this);
            if (kitchenUI != null) kitchenUI.Bind(this);
            if (beastPenUI != null) beastPenUI.Bind(this);
            if (fishingUI != null) fishingUI.Bind(this);
            if (festivalUI != null) festivalUI.Bind(this);
            if (mineElevatorUI != null) mineElevatorUI.Bind(this);
            if (anchorUI != null) anchorUI.Bind(this);
            if (questLogUI != null) questLogUI.Bind(this);
            if (settingsUI != null) settingsUI.Bind(this);
            HeartEventService.SyncRewardFlags();
            hasHeartGuard = false;
            if (!string.IsNullOrEmpty(mapId)) InventoryManager.SetFlag("visited_" + mapId);
            if (VillageQuestService.NotifyVisit(mapId)) state.Save();
            if (mapId == "farm") farming = FarmingManager.Ensure(this);

            // 已收服的异兽（非 BOSS）：读档/重进地图时隐藏残留的世界标签
            var worldLabels = transform.Find("WorldLabels");
            if (worldLabels != null)
                foreach (var b in BeastService.All)
                    if (b != null && b.Caught && !b.repeatable)
                    {
                        var tag = worldLabels.Find("BeastTag_" + b.key);
                        if (tag != null) tag.gameObject.SetActive(false);
                    }

            // 采集点列表（F 采摘）
            forageNodes.Clear();
            foreach (var n in FindObjectsOfType<ResourceNode>())
                if (n != null && n.IsForage) forageNodes.Add(n);

            // 博古斋回流柜确保有 3 件商品
            ShopService.RefreshCurioStock(false);

            // 2.1：时钟 / 音效 / 村民行程 / 运行时交互点（钓鱼、灶台、异兽栏、公告栏、祭典、矿洞）
            TimeService.ResetPhaseCache();
            TimeService.ConsumePhaseChanged();
            MineManager.Clear();
            inMine = false;
            SetupRuntimeInteractables();
            HouseInteriorService.Setup(this);
            VillageLifeService.Setup(this);
            ScheduleService.Apply(this);
            AudioService.RefreshBgm();

            if (player == null) yield break;

            var visual = player.GetComponent<PixelCharacter>();
            if (visual != null)
                visual.SetLook(state.gender, state.skin, state.hairStyle, state.hairColor, state.outfitColor);

            Vector2 spawn = player.transform.position;
            string spawnId = MapSession.ConsumeSpawnId();
            if (!string.IsNullOrEmpty(spawnId))
            {
                var sp = FindSpawnPoint(spawnId);
                if (sp != null) spawn = sp.transform.position;
            }
            string anchorArrive = MapSession.ConsumeAnchor();
            AnchorDef arrivedAnchor = null;
            if (!string.IsNullOrEmpty(anchorArrive) && anchorArrive == mapId)
            {
                arrivedAnchor = AnchorService.Find(mapId);
                if (arrivedAnchor != null) spawn = arrivedAnchor.arrivePos;
            }
            player.boundsMin = playerBoundsMin;
            player.boundsMax = playerBoundsMax;
            player.Teleport(spawn);
            player.SetPaused(false);

            if (cameraFollow != null)
            {
                cameraFollow.target = player.transform;
                cameraFollow.SetOrthoSize(mapOrthoSize);
                cameraFollow.SetBounds(cameraBoundsMin, cameraBoundsMax);
                cameraFollow.Snap();
            }

            UpdatePlayerTag();
            if (state != null) state.Changed += UpdatePlayerTag;

            if (hud != null) hud.RefreshAll();
            if (hud != null && arrivedAnchor != null)
                hud.Toast("已抵达" + arrivedAnchor.name + " · " + arrivedAnchor.mapTitle + "（引路人「" + arrivedAnchor.keeper + "」守在锚点旁）");

            // 首次进入地图：介绍新的战斗与交互方式（只提示一次）
            if (state != null && !InventoryManager.HasFlag("tip_beast_ui"))
            {
                InventoryManager.SetFlag("tip_beast_ui");
                state.Save();
                if (hud != null)
                    hud.ShowNotice("异兽助战 · 挥击 · 气血",
                        "经文特品不再用于战斗，只能出售、送礼或食用（食用后的增益在下一场战斗生效）。\n"
                        + "战斗中点击下方「异兽栏」召唤已收服的异兽助战（每只每场一次，耗灵力）；未收服的异兽不可使用。\n"
                        + "每回合还可用一次「挥击」。气血跨战斗保留，回庐休息或吃东西可回复。\n"
                        + "靠近村民按 F 交谈，手持可送之物时按鼠标右键送礼。");
            }

            if (fader != null)
            {
                fader.SetOpaque();
                fader.ShowCaption(null);
                StartCoroutine(fader.FadeIn());
            }
            if (hud != null && !string.IsNullOrEmpty(mapTitle)) hud.ShowAreaTitle(mapTitle);
        }

        SpawnPoint FindSpawnPoint(string id)
        {
            foreach (var sp in GetComponentsInChildren<SpawnPoint>(true))
                if (sp != null && sp.id == id) return sp;
            return null;
        }

        public void SetLastJournalTab(int tab) => lastJournalTab = Mathf.Clamp(tab, 0, JournalUI.TabCount - 1);
        public int LastJournalTab => lastJournalTab;

        void UpdatePlayerTag()
        {
            if (playerTagText == null || state == null) return;
            string genderText = state.gender == 0 ? "男" : "女";
            playerTagText.text = "录师 · " + state.nickname + "  （" + genderText + "）";
        }

        // ------------------------------------------------------------ 输入与交互
        void Update()
        {
            if (transitioning || resting) return;
            if (eventPlaying) return;
            ResourceNode.Tick(Time.deltaTime);
            VillageLifeService.Tick(this);

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (settingsUI != null && settingsUI.IsOpen) { CloseSettings(); return; }
                if (battleUI != null && battleUI.IsOpen) { battleUI.Close(); return; }   // 战斗中 Esc = 弃战
                if (fishingUI != null && fishingUI.IsOpen) { fishingUI.Close(); return; }
                if (questBoardUI != null && questBoardUI.IsOpen) { questBoardUI.Close(); return; }
                if (kitchenUI != null && kitchenUI.IsOpen) { kitchenUI.Close(); return; }
                if (beastPenUI != null && beastPenUI.IsOpen) { beastPenUI.Close(); return; }
                if (festivalUI != null && festivalUI.IsOpen) { festivalUI.Close(); return; }
                if (mineElevatorUI != null && mineElevatorUI.IsOpen) { mineElevatorUI.Close(); return; }
                if (anchorUI != null && anchorUI.IsOpen) { anchorUI.Close(); return; }
                if (chatUI != null && chatUI.IsOpen) { chatUI.Close(); return; }
                if (chestUI != null && chestUI.IsOpen) { chestUI.Close(); return; }
                if (shopUI != null && shopUI.IsOpen) { shopUI.Close(); return; }
                if (journalUI != null && journalUI.IsOpen) { journalUI.Close(); return; }
                if (inventoryUI != null && inventoryUI.IsOpen) { inventoryUI.Close(); return; }
                if (questLogUI != null && questLogUI.IsOpen) { questLogUI.Close(); return; }
                if (paused) { CloseSettings(); return; }
                if (settingsUI != null) { OpenSettings(); return; }
                if (pauseRoot != null) { TogglePause(true); return; }
            }
            if (paused) return;

            bool blockingPanel = (shopUI != null && shopUI.IsOpen) || (chatUI != null && chatUI.IsOpen) || (chestUI != null && chestUI.IsOpen)
                || (battleUI != null && battleUI.IsOpen) || (questBoardUI != null && questBoardUI.IsOpen)
                || (kitchenUI != null && kitchenUI.IsOpen) || (beastPenUI != null && beastPenUI.IsOpen)
                || (fishingUI != null && fishingUI.IsOpen) || (festivalUI != null && festivalUI.IsOpen)
                || (mineElevatorUI != null && mineElevatorUI.IsOpen) || (anchorUI != null && anchorUI.IsOpen)
                || (questLogUI != null && questLogUI.IsOpen);

            // J：任务日志（星露谷式，汇总所有任务）
            if (Input.GetKeyDown(KeyCode.J))
            {
                if (questLogUI != null && questLogUI.IsOpen) { questLogUI.Close(); return; }
                if (blockingPanel) return;
                OpenQuestLog();
                return;
            }

            // B / I：行囊
            if (Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.I))
            {
                if (blockingPanel) return;
                if (journalUI != null && journalUI.IsOpen)
                {
                    journalUI.Close();
                    if (inventoryUI != null) inventoryUI.Open();
                    return;
                }
                if (inventoryUI != null) inventoryUI.Toggle();
                return;
            }
            // M：手札 · 地图
            if (Input.GetKeyDown(KeyCode.M))
            {
                if (blockingPanel) return;
                OpenJournalTab(JournalUI.TabMap);
                return;
            }
            // Tab：手札（上次停留的页）
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                if (blockingPanel) return;
                if (inventoryUI != null && inventoryUI.IsOpen)
                {
                    inventoryUI.Close();
                    OpenJournalTab(lastJournalTab);
                    return;
                }
                if (journalUI != null && journalUI.IsOpen) { journalUI.Close(); return; }
                OpenJournalTab(lastJournalTab);
                return;
            }
            // E：手札（个人页），再按一次收起
            if (Input.GetKeyDown(KeyCode.E))
            {
                if (blockingPanel) return;
                if (inventoryUI != null && inventoryUI.IsOpen)
                {
                    inventoryUI.Close();
                    OpenJournalTab(JournalUI.TabProfile);
                    return;
                }
                if (journalUI != null && journalUI.IsOpen) { journalUI.Close(); return; }
                OpenJournalTab(JournalUI.TabProfile);
                return;
            }
            if (InputBlocked) return;

            // A1 时钟：游戏时间随现实时间流逝；跨时段刷新村民行程与 BGM，次日 2:00 强制晕倒
            TimeService.Advance(Time.deltaTime);
            ScheduleService.Tick(this);
            if (TimeService.ConsumePhaseChanged())
            {
                ScheduleService.Apply(this);
                AudioService.RefreshBgm();
                if (hud != null)
                {
                    if (TimeService.Phase == 2) hud.Toast("天色渐晚，日头偏西了。");
                    else if (TimeService.Phase == 3) hud.Toast("入夜了，早些回归庐歇息吧。");
                }
            }
            if (TimeService.IsPassOut)
            {
                StartCoroutine(PassOutRoutine());
                return;
            }

            // 1-8：切换快捷栏（右键食用/使用、右键送礼都作用于选中格）
            for (int i = 0; i < InventoryManager.HotbarSize; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i))
                {
                    InventoryManager.SelectedIndex = i;
                    break;
                }
            }

            UpdateNearTarget();

            // F / 空格：全能交互（对话、门、商店、异兽战斗、休息、农田、采集、拾取）；剧情刚结束时短暂屏蔽，防止连按空格误触发交谈
            if ((Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Space)) && Time.unscaledTime >= heartCooldownUntil)
            {
                if (nearInteractable != null)
                {
                    var it = nearInteractable;
                    nearInteractable = null;
                    if (hud != null) hud.SetPrompt(null);
                    it.Trigger(this);
                    return;
                }
                if (nearForage != null)
                {
                    HarvestNearForage();
                    return;
                }
            }

            // 鼠标右键：向身边、面前的村民送礼（消耗手中快捷栏选中的 1 件）
            if (Input.GetMouseButtonDown(1))
            {
                if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
                    TryGiftNearby();
            }

            TryStartHeartEvent();
        }

        // ------------------------------------------------------------ 心事件
        void TryStartHeartEvent()
        {
            if (eventPlaying || eventPlayer == null || player == null) return;
            if (Time.unscaledTime < heartCooldownUntil) return;
            if (hasHeartGuard && lastHeartMap == mapId && Vector2.Distance((Vector2)player.transform.position, lastHeartPos) < 1.6f) return;
            if (HeartEventService.TryGetPending(this, player.transform.position, out HeartEventDef def))
                StartCoroutine(HeartEventRoutine(def));
        }

        IEnumerator HeartEventRoutine(HeartEventDef def)
        {
            eventPlaying = true;
            RefreshInputState();
            if (fader != null)
            {
                fader.ShowCaption(null);
                yield return fader.FadeOut(0.2f);
                yield return fader.FadeIn(0.2f);
            }
            yield return eventPlayer.Play(def, this);
            HeartEventService.MarkSeen(def.npcIndex, def.stage);
            if (state != null) state.Save();
            lastHeartPos = player != null ? (Vector2)player.transform.position : Vector2.zero;
            lastHeartMap = mapId;
            hasHeartGuard = true;
            heartCooldownUntil = Time.unscaledTime + 0.8f;
            eventPlaying = false;
            RefreshInputState();
            ScheduleService.Apply(this);
            if (hud != null)
            {
                hud.RefreshAll();
                var prof = VillagerService.Get(def.npcIndex);
                hud.Toast("记下了一段故事：「" + def.title + "」（" + prof.name + "）");
            }
        }

        public void OpenQuestLog()
        {
            if (transitioning || resting || eventPlaying || questLogUI == null) return;
            CloseAllPanels(questLogUI);
            questLogUI.Open();
        }

        public void CloseQuestLog()
        {
            if (questLogUI != null && questLogUI.IsOpen) questLogUI.Close();
        }

        /// <summary>星露谷式送礼：快捷栏选中的物品可送礼时，对着身边村民右键送出 1 件。</summary>
        void TryGiftNearby()
        {
            if (player == null) return;
            var npc = Interactable.FindNearestChat(player.transform.position, player.FacingDir);
            if (npc == null) return;
            int idx = npc.npcIndex;
            var prof = VillagerService.Get(idx);
            string nm = prof != null ? prof.name : "村民";
            var slot = InventoryManager.GetSlot(InventoryManager.SelectedIndex);
            if (slot == null || string.IsNullOrEmpty(slot.id))
            {
                if (hud != null) hud.Toast("先在快捷栏（1-8）选中要送的礼物，再对着" + nm + "按鼠标右键送礼。");
                return;
            }
            var def = ItemDatabase.Find(slot.id);
            if (!GiftService.CanGift(def))
            {
                if (hud != null) hud.Toast("「" + (def != null ? def.name : slot.id) + "」不适合当礼物。");
                return;
            }
            if (VillagerService.TryGift(idx, slot.id, out int gained, out GiftTier tier, out string msg))
            {
                InventoryManager.RemoveAt(InventoryManager.SelectedIndex, 1);
                Color col = gained >= 0 ? new Color(0.31f, 0.72f, 0.48f) : new Color(0.78f, 0.30f, 0.27f);
                if (hud != null)
                {
                    hud.Toast(msg);
                    hud.ShowFloatingText(npc.transform.position + Vector3.up * 1.5f, (gained >= 0 ? "+" : "") + gained + " 好感", col);
                }
                string sfx = tier == GiftTier.Loves ? "sfx_gift" : (tier == GiftTier.Hates ? "sfx_error" : tier == GiftTier.Dislikes ? "sfx_error" : "sfx_pickup");
                AudioService.PlaySfx(sfx, 0.85f);
                RequestSave();
                if (GameSettings.AiGiftLines && AiChatService.IsConfigured)
                    StartCoroutine(AiGiftLineRoutine(idx, slot.id, tier));
            }
            else if (hud != null && !string.IsNullOrEmpty(msg))
            {
                hud.Toast(msg);
            }
        }

        IEnumerator AiGiftLineRoutine(int idx, string itemId, GiftTier tier)
        {
            string line = null;
            yield return AiChatService.GiftLine(idx, GameStateManager.EnsureInstance().nickname, ItemDatabase.FullName(itemId),
                VillagerService.GiftTierName(tier), r => { line = r; });
            if (!string.IsNullOrWhiteSpace(line) && hud != null) hud.Toast(VillagerService.Get(idx).name + "：「" + line + "」");
        }

        /// <summary>在对应村民头顶飘一条字（聊天好感变化用）。</summary>
        public void ShowNpcFloat(int npcIndex, string text, Color color)
        {
            if (hud == null) return;
            var all = FindObjectsOfType<Interactable>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].kind == InteractKind.Chat && all[i].npcIndex == npcIndex)
                {
                    hud.ShowFloatingText(all[i].transform.position + Vector3.up * 1.6f, text, color);
                    return;
                }
            }
        }

        void UpdateNearTarget()
        {
            if (player == null || hud == null) return;
            Vector2 p = player.transform.position;
            Vector2 f = player.FacingDir;
            nearInteractable = Interactable.FindNearest(p, f);
            nearForage = FindNearestForage(p, f);
            if (nearInteractable != null)
            {
                string pr = "[F] " + nearInteractable.prompt;
                if (nearInteractable.kind == InteractKind.Chat)
                {
                    var hs = InventoryManager.GetSlot(InventoryManager.SelectedIndex);
                    if (hs != null && GiftService.CanGift(hs.id))
                    {
                        var prof = VillagerService.Get(nearInteractable.npcIndex);
                        pr += "　·　右键 送礼（" + (prof != null ? prof.name : "村民") + "）";
                    }
                }
                hud.SetPrompt(pr);
                return;
            }
            if (nearForage != null)
            {
                hud.SetPrompt("[F] 采摘");
                return;
            }
            if (farming != null && player != null)
            {
                var hs = InventoryManager.GetSlot(InventoryManager.SelectedIndex);
                string fp = farming.DescribePrompt(player.transform.position, player.FacingDir, hs != null ? hs.id : null);
                if (!string.IsNullOrEmpty(fp)) { hud.SetPrompt(fp); return; }
            }
            hud.SetPrompt("[E] 手札 · 个人");
        }

        ResourceNode FindNearestForage(Vector2 p, Vector2 facing)
        {
            ResourceNode best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < forageNodes.Count; i++)
            {
                var n = forageNodes[i];
                if (n == null || n.harvested) continue;
                Vector2 d = (Vector2)n.transform.position - p;
                float dist = d.magnitude;
                if (dist > 1.6f) continue;
                float dot = dist > 0.05f ? Vector2.Dot(d / dist, facing) : 1f;
                float score = dist - dot * 0.4f;
                if (score < bestScore) { bestScore = score; best = n; }
            }
            return best;
        }

        void HarvestNearForage()
        {
            var node = nearForage;
            nearForage = null;
            if (node == null) return;
            if (hud != null) hud.SetPrompt(null);
            string id = node.HarvestForage();
            if (id == null)
            {
                if (hud != null) hud.Toast("背包已满，放不下采到的东西。");
                return;
            }
            if (hud != null)
            {
                hud.ToastItem(id, 1);
                hud.ShowFloatingText(node.transform.position + Vector3.up * 0.9f, "+" + ItemDatabase.FullName(id), new Color(0.98f, 0.92f, 0.62f));
            }
            AudioService.PlaySfx("sfx_harvest", 0.75f);
            FxService.Debris(node.transform.position + Vector3.up * 0.3f, new Color(0.55f, 0.72f, 0.36f), 5, 0.7f);
            RequestSave();
        }

        public void OnPanelChanged()
        {
            RefreshInputState();
        }

        public void RefreshInputState()
        {
            bool blocked = InputBlocked;
            if (player != null) player.SetPaused(blocked);
            if (blocked)
            {
                nearInteractable = null;
                nearForage = null;
                if (hud != null) hud.SetPrompt(null);
            }
            if (!blocked) FixOrder();
        }

        public void RequestSave()
        {
            if (state != null) state.Save();
        }

        public void ShowNotice(string title, string text)
        {
            if (hud != null) hud.ShowNotice(title, text);
        }

        // ------------------------------------------------------------ 暂停 / 设置
        public void TogglePause(bool value)
        {
            if (transitioning || resting) return;
            if (value) OpenSettings();
            else CloseSettings();
        }

        public void OpenSettings()
        {
            if (transitioning || resting || eventPlaying) return;
            if (battleUI != null && battleUI.IsOpen) return;
            CloseAllPanels(settingsUI);
            paused = true;
            if (pauseRoot != null) pauseRoot.SetActive(false);
            if (settingsUI != null) settingsUI.Open();
            FixOrder();
            RefreshInputState();
        }

        public void CloseSettings()
        {
            if (settingsUI != null && settingsUI.IsOpen) settingsUI.Close();
            paused = false;
            if (pauseRoot != null) pauseRoot.SetActive(false);
            FixOrder();
            RefreshInputState();
        }

        /// <summary>设置页点「继续游戏 / × / 点遮罩」后由 SettingsUI 回调。</summary>
        public void OnSettingsClosed()
        {
            paused = false;
            if (pauseRoot != null) pauseRoot.SetActive(false);
            FixOrder();
            RefreshInputState();
        }

        /// <summary>设置页点「回到标题」：保存当前档并回 Main 场景显示标题页。</summary>
        public void ReturnToTitle()
        {
            Time.timeScale = 1f;
            if (state != null) state.Save();
            MapSession.ReturnToTitle = true;
            MapSession.PendingSpawnId = null;
            AudioService.StopBgm();
            SceneManager.LoadScene(mainScene);
        }

        public void QuitFromSettings()
        {
            QuitGame();
        }

        // ------------------------------------------------------------ 手札 / 聊天 / 木箱
        public void OpenJournalTab(int tab)
        {
            if (transitioning || resting) return;
            if (inventoryUI != null && inventoryUI.IsOpen) inventoryUI.Close();
            if (journalUI != null) journalUI.Open(tab);
        }

        /// <summary>从行囊点顶部标签切到手札（slot 为标签序号 0–6）。</summary>
        public void OpenJournalFromInventory(int slot)
        {
            if (inventoryUI != null && inventoryUI.IsOpen) inventoryUI.Close();
            if (journalUI != null) journalUI.Open(slot == 0 ? JournalUI.TabProfile : slot - 1);
        }

        public void OpenInventoryFromJournal()
        {
            if (journalUI != null && journalUI.IsOpen) journalUI.Close();
            if (inventoryUI != null) inventoryUI.Open();
        }

        public void OpenChat(int npcIndex)
        {
            if (transitioning || resting || eventPlaying) return;
            if (inventoryUI != null && inventoryUI.IsOpen) inventoryUI.Close();
            if (journalUI != null && journalUI.IsOpen) journalUI.Close();
            if (chestUI != null && chestUI.IsOpen) chestUI.Close();
            // 与村长阿禾交谈时，若主线有开场 / 收尾剧情待播，先播剧情
            if (npcIndex == 0 && eventPlayer != null && VillageQuestService.TryGetStory(out MainStoryScene scene))
            {
                StartCoroutine(MainStoryRoutine(scene));
                return;
            }
            if (VillageQuestService.NotifyChat(npcIndex) && state != null) state.Save();
            if (chatUI != null) chatUI.Open(npcIndex);
        }

        IEnumerator MainStoryRoutine(MainStoryScene scene)
        {
            if (scene == null) yield break;
            eventPlaying = true;
            RefreshInputState();
            if (fader != null)
            {
                fader.ShowCaption(null);
                yield return fader.FadeOut(0.2f);
                yield return fader.FadeIn(0.2f);
            }
            yield return eventPlayer.PlayMain(scene.script, this, 0);
            var info = VillageQuestService.Info(scene.chapter);
            string toast;
            if (scene.outro)
            {
                int gained = VillageQuestService.CompleteChapter(scene.chapter, this);
                if (state != null) state.Save();
                toast = "主线完成：「" + (info != null ? info.title : "第" + scene.chapter + "章") + "」 酬劳 "
                    + (info != null ? info.rewardCoins + " 文 · 阿禾好感 +" + gained : "");
                // 章末回顾卡：本章纪要 + 已收异兽 + 下一章预告
                if (eventPlayer != null && info != null)
                {
                    var next = VillageQuestService.Info(scene.chapter + 1);
                    string recap = (info.desc ?? "") + "\n<color=#E8C060>本章目标</color>　" + (info.objective ?? "")
                        + "\n<color=#E8C060>山海经录</color>　已收异兽 " + BeastService.CaughtCount + " / " + BeastService.Total;
                    string nextLine = next != null
                        ? "下一章预告　〈" + next.title + "〉\n" + next.desc
                        : "南山卷九章至此终卷，山海经录的墨色稳住了。";
                    yield return eventPlayer.ShowSummaryCard(info.title + " · 本章纪要", recap, nextLine,
                        scene.chapter >= VillageQuestService.LastStage ? "完 卷" : "继 续");
                }
            }
            else
            {
                VillageQuestService.MarkIntroSeen(scene.chapter);
                if (state != null) state.Save();
                toast = "主线开启：「" + (info != null ? info.title : "第" + scene.chapter + "章") + "」";
            }
            heartCooldownUntil = Time.unscaledTime + 0.8f;
            eventPlaying = false;
            RefreshInputState();
            ScheduleService.Apply(this);
            if (hud != null)
            {
                hud.RefreshAll();
                hud.Toast(toast);
            }
        }

        public void OpenChest()
        {
            if (transitioning || resting) return;
            if (inventoryUI != null && inventoryUI.IsOpen) inventoryUI.Close();
            if (journalUI != null && journalUI.IsOpen) journalUI.Close();
            if (chatUI != null && chatUI.IsOpen) chatUI.Close();
            if (chestUI != null) chestUI.Open();
        }

        // ------------------------------------------------------------ 2.1 新面板：公告栏 / 灶台 / 异兽栏 / 钓鱼 / 祭典
        void CloseAllPanels(MonoBehaviour except)
        {
            if (inventoryUI != null && inventoryUI != except && inventoryUI.IsOpen) inventoryUI.Close();
            if (shopUI != null && shopUI != except && shopUI.IsOpen) shopUI.Close();
            if (journalUI != null && journalUI != except && journalUI.IsOpen) journalUI.Close();
            if (chatUI != null && chatUI != except && chatUI.IsOpen) chatUI.Close();
            if (chestUI != null && chestUI != except && chestUI.IsOpen) chestUI.Close();
            if (battleUI != null && battleUI != except && battleUI.IsOpen) battleUI.Close();
            if (questBoardUI != null && questBoardUI != except && questBoardUI.IsOpen) questBoardUI.Close();
            if (kitchenUI != null && kitchenUI != except && kitchenUI.IsOpen) kitchenUI.Close();
            if (beastPenUI != null && beastPenUI != except && beastPenUI.IsOpen) beastPenUI.Close();
            if (fishingUI != null && fishingUI != except && fishingUI.IsOpen) fishingUI.Close();
            if (festivalUI != null && festivalUI != except && festivalUI.IsOpen) festivalUI.Close();
            if (mineElevatorUI != null && mineElevatorUI != except && mineElevatorUI.IsOpen) mineElevatorUI.Close();
            if (anchorUI != null && anchorUI != except && anchorUI.IsOpen) anchorUI.Close();
            if (questLogUI != null && questLogUI != except && questLogUI.IsOpen) questLogUI.Close();
            if (settingsUI != null && settingsUI != except && settingsUI.IsOpen) settingsUI.Close();
        }

        public void OpenQuestBoard()
        {
            if (transitioning || resting || questBoardUI == null) return;
            if (!QuestBoardService.IsUnlocked)
            {
                if (hud != null) hud.Toast("公告栏尚未开放：完成主线第一章后，阿禾会把村里的委托托付给你。");
                AudioService.PlaySfx("sfx_error", 0.8f);
                return;
            }
            CloseAllPanels(questBoardUI);
            questBoardUI.Open();
        }

        public void OpenKitchen()
        {
            if (transitioning || resting || kitchenUI == null) return;
            CloseAllPanels(kitchenUI);
            kitchenUI.Open();
        }

        public void OpenBeastPen()
        {
            if (transitioning || resting || beastPenUI == null) return;
            CloseAllPanels(beastPenUI);
            beastPenUI.Open();
        }

        public void OpenFestival()
        {
            if (transitioning || resting || festivalUI == null) return;
            CloseAllPanels(festivalUI);
            festivalUI.Open();
        }

        public void OpenAnchor(string fromMapId)
        {
            if (transitioning || resting || eventPlaying || anchorUI == null || inMine) return;
            CloseAllPanels(anchorUI);
            anchorUI.Open(string.IsNullOrEmpty(fromMapId) ? mapId : fromMapId);
        }

        /// <summary>锚点传送：付 5 文后由引路人提灯带路，播一小段引路动画再切到目标地图的锚点旁。</summary>
        public void StartAnchorTravel(string fromMapId, string toMapId)
        {
            if (transitioning || resting || eventPlaying) return;
            if (!AnchorService.CanTeleport(fromMapId, toMapId, out string reason))
            {
                if (hud != null) hud.Toast(reason);
                AudioService.PlaySfx("sfx_error", 0.7f);
                return;
            }
            var to = AnchorService.Find(toMapId);
            if (to == null) return;
            int cost = AnchorService.Cost(fromMapId, toMapId);
            if (!PlayerStats.SpendCoins(cost))
            {
                if (hud != null) hud.Toast("铜钱不足（传送需要 " + cost + " 文）。");
                AudioService.PlaySfx("sfx_error", 0.7f);
                return;
            }
            CloseAllPanels(null);
            StartCoroutine(AnchorTravelRoutine(fromMapId, to, cost));
        }

        IEnumerator AnchorTravelRoutine(string fromMapId, AnchorDef to, int cost)
        {
            transitioning = true;
            paused = false;
            Time.timeScale = 1f;
            if (hud != null)
            {
                hud.SetPrompt(null);
                hud.Toast("付了 " + cost + " 文，引路人提着灯在前头领路……");
            }
            RefreshInputState();
            AudioService.PlaySfx("sfx_coin", 0.7f);

            var from = AnchorService.Find(fromMapId);
            Vector2 guideStart = from != null ? from.pos : (player != null ? (Vector2)player.transform.position : Vector2.zero);
            Vector2 dir = Vector2.up;
            Vector2 pStart = player != null ? (Vector2)player.transform.position : guideStart;

            var guideGo = new GameObject("AnchorGuideWalk");
            guideGo.transform.position = new Vector3(guideStart.x, guideStart.y, 0f);
            var gsr = guideGo.AddComponent<SpriteRenderer>();
            gsr.sprite = PixelArt.Npc(from != null ? from.npcIndex : 0, 1);
            gsr.sortingOrder = 5000;
            var lamp = new GameObject("Lamp");
            lamp.transform.SetParent(guideGo.transform, false);
            lamp.transform.localPosition = new Vector3(0.42f, 0.5f, 0f);
            var lsr = lamp.AddComponent<SpriteRenderer>();
            lsr.sprite = PixelArt.Hud("ink_dot");
            lsr.color = new Color(1f, 0.84f, 0.42f, 0.95f);
            lsr.sortingOrder = 5001;
            lsr.transform.localScale = Vector3.one * 0.9f;

            if (fader != null)
                fader.ShowCaption((from != null ? from.keeper + "提着引路灯，领你往" : "引路人提着灯，领你往") + to.name + "走去……");

            float dur = 1.3f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / dur);
                float walk = Mathf.SmoothStep(0f, 1f, k);
                Vector2 gp = guideStart + dir * (2.4f * walk) + Vector2.up * (Mathf.Sin(t * 18f) * 0.04f);
                if (guideGo != null) guideGo.transform.position = new Vector3(gp.x, gp.y, 0f);
                if (lsr != null) lsr.color = new Color(1f, 0.84f, 0.42f, 0.75f + 0.2f * Mathf.Sin(t * 9f));
                if (player != null)
                {
                    Vector2 pp = Vector2.Lerp(pStart, guideStart + dir * 1.9f, walk);
                    player.Teleport(pp);
                    if (player.visual != null)
                    {
                        player.visual.SetFrame(1, 0);
                        player.visual.SetFlip(false);
                    }
                }
                yield return null;
            }
            if (guideGo != null) Destroy(guideGo);

            if (fader != null) yield return fader.FadeOut(0.45f);
            if (state != null) state.Save();
            MapSession.PendingSpawnId = null;
            MapSession.PendingAnchor = to.mapId;
            SceneManager.LoadScene(to.scene);
        }

        public void StartFishing(string spotTag, string label)
        {
            if (transitioning || resting || fishingUI == null) return;
            if (InventoryManager.CountOf("TOOL_ROD") <= 0)
            {
                if (hud != null) hud.Toast("手里没有鱼竿。临川市拾穗杂货有鱼竿可买。");
                AudioService.PlaySfx("sfx_error");
                return;
            }
            if (PlayerStats.Energy < FishingService.EnergyCost)
            {
                if (hud != null) hud.Toast("太累了，提不起鱼竿。先吃点东西或回庐歇一会儿。");
                AudioService.PlaySfx("sfx_error");
                return;
            }
            bool bait = InventoryManager.CountOf("BAIT") > 0;
            if (bait) InventoryManager.Remove("BAIT", 1);
            var fish = FishingService.Roll(spotTag, bait);
            if (fish == null)
            {
                if (hud != null) hud.Toast("这片水面静悄悄的，什么也没有。");
                return;
            }
            CloseAllPanels(fishingUI);
            PlayerStats.SpendEnergy(FishingService.EnergyCost);
            fishingUI.Open(spotTag, label, fish, bait);
        }

        // ------------------------------------------------------------ B3 堂庭矿洞
        public void EnterMine(int depth)
        {
            if (transitioning || resting || inMine) return;
            // 第一次下矿且身上没有任何兵器时，在矿洞口捡到一把桃木剑
            if (WeaponService.BestOwned() == null)
            {
                if (InventoryManager.TryAdd("WEAPON_SWORD", 1))
                {
                    if (hud != null)
                    {
                        hud.ToastItem("WEAPON_SWORD", 1);
                        hud.Toast("矿洞口捡到一把「" + ItemDatabase.FullName("WEAPON_SWORD") + "」——选中它后按 F / 空格 / 鼠标左键即可挥击小怪。");
                    }
                    RequestSave();
                }
                else if (hud != null)
                {
                    hud.Toast("背包已满，腾出一格才能在矿洞口带上「" + ItemDatabase.FullName("WEAPON_SWORD") + "」。");
                }
            }
            StartCoroutine(MineBuildRoutine(depth));
        }

        public void MineDescend()
        {
            if (transitioning || resting || !inMine) return;
            if (MineManager.CurrentDepth >= MineManager.MaxDepth) return;
            StartCoroutine(MineBuildRoutine(MineManager.CurrentDepth + 1));
        }

        public void MineUseElevator()
        {
            if (transitioning || resting || !inMine || mineElevatorUI == null) return;
            if (MineManager.HighestElevator() <= 0)
            {
                if (hud != null) hud.Toast("电梯井还没通灵火：挖到第 " + MineManager.ElevatorStep + " 层解锁电梯。");
                AudioService.PlaySfx("sfx_error", 0.8f);
                return;
            }
            mineElevatorUI.Open();
        }

        public void MineRideElevator(int depth)
        {
            if (transitioning || resting || !inMine) return;
            depth = Mathf.Clamp(depth, 1, MineManager.MaxDepth);
            if (depth == MineManager.CurrentDepth) return;
            StartCoroutine(MineBuildRoutine(depth));
        }

        static readonly string[] ChestCurioPool =
        {
            "CURI_PAGE", "CURI_XUN", "CURI_DING", "CURI_BI", "CURI_RUB", "CURI_BONE", "CURI_MIRROR", "CURI_BELL"
        };

        public void MineOpenChest(int depth)
        {
            if (transitioning || resting || !inMine) return;
            var s = state != null ? state : GameStateManager.EnsureInstance();
            int day = s != null ? s.day : 1;
            string flag = MineManager.ChestFlag(depth, day);
            if (InventoryManager.HasFlag(flag))
            {
                if (hud != null) hud.Toast("这只宝箱今日已经打开过了，明日会重新封好。");
                return;
            }
            float roll = Random.value;
            string msg;
            if (roll < 0.30f)
            {
                int coins = Mathf.RoundToInt(40 + depth * 8 + Random.Range(0, 20) * 0.5f);
                PlayerStats.AddCoins(coins);
                msg = "打开矿洞宝箱：得到 " + coins + " 文铜钱！";
            }
            else if (roll < 0.56f)
            {
                string[] ores = depth <= 5
                    ? new[] { "MIN_COPPER", "MIN_IRON", "MIN_QUARTZ", "MIN_GEODE" }
                    : depth <= 10
                        ? new[] { "MIN_IRON", "MIN_GOLD", "MIN_MICA", "MIN_GEODE", "MIN_WHITE_JADE" }
                        : new[] { "MIN_GOLD", "MIN_CINNABAR", "MIN_WHITE_JADE", "MIN_FIVE_JADE", "MIN_GEODE" };
                string a = ores[Random.Range(0, ores.Length)];
                string b = ores[Random.Range(0, ores.Length)];
                int na = 1 + Random.Range(0, 2), nb = 1 + Random.Range(0, 2);
                InventoryManager.TryAdd(a, na);
                InventoryManager.TryAdd(b, nb);
                string an = ItemDatabase.FullName(a), bn = ItemDatabase.FullName(b);
                msg = "打开矿洞宝箱：得到 " + an + "×" + na + (a == b ? "" : "、" + bn + "×" + nb) + "！";
            }
            else if (roll < 0.70f)
            {
                string wid = WeaponService.RollChestWeapon(depth);
                if (InventoryManager.TryAdd(wid, 1))
                    msg = "打开矿洞宝箱：得到兵器「" + ItemDatabase.FullName(wid) + "」（伤害 " + WeaponService.DamageOf(wid) + "）！";
                else
                {
                    int coins = 40 + depth * 8;
                    PlayerStats.AddCoins(coins);
                    msg = "打开矿洞宝箱：背包已满，只拿到 " + coins + " 文铜钱。";
                }
            }
            else
            {
                string cid = ChestCurioPool[Random.Range(0, ChestCurioPool.Length)];
                int n = depth >= 10 ? 2 : 1;
                InventoryManager.TryAdd(cid, n);
                msg = "打开矿洞宝箱：发现一卷古物「" + ItemDatabase.FullName(cid) + "」×" + n + "！";
            }
            InventoryManager.SetFlag(flag);
            MineManager.HideChest();
            AudioService.PlaySfx("sfx_buy");
            RequestSave();
            if (hud != null) hud.Toast(msg);
        }

        IEnumerator MineBuildRoutine(int depth)
        {
            transitioning = true;
            if (hud != null) hud.SetPrompt(null);
            RefreshInputState();
            if (fader != null) yield return fader.FadeOut(0.22f);
            if (!inMine && player != null) mineReturnPos = player.transform.position;
            var room = MineManager.Build(this, depth);
            if (player != null)
            {
                player.boundsMin = room.PlayerMin;
                player.boundsMax = room.PlayerMax;
                player.Teleport(room.entryPos);
            }
            inMine = true;
            currentRoom = room;
            if (cameraFollow != null)
            {
                cameraFollow.SetOrthoSize(room.orthoSize > 0f ? room.orthoSize : 6f);
                cameraFollow.SetBounds(room.CamMin, room.CamMax);
                cameraFollow.Snap();
            }
            if (fader != null) yield return fader.FadeIn(0.22f);
            transitioning = false;
            RefreshInputState();
            if (hud != null && !string.IsNullOrEmpty(room.title)) hud.ShowAreaTitle(room.title);
            AudioService.PlaySfx("sfx_door");
        }

        public void ExitMine()
        {
            if (transitioning || resting || !inMine) return;
            StartCoroutine(ExitMineRoutine());
        }

        IEnumerator ExitMineRoutine()
        {
            transitioning = true;
            if (hud != null) hud.SetPrompt(null);
            RefreshInputState();
            if (fader != null) yield return fader.FadeOut(0.22f);
            MineManager.Clear();
            inMine = false;
            currentRoom = null;
            RestoreMainArea(mineReturnPos);
            if (fader != null) yield return fader.FadeIn(0.22f);
            transitioning = false;
            RefreshInputState();
            if (hud != null && !string.IsNullOrEmpty(mapTitle)) hud.ShowAreaTitle(mapTitle);
            AudioService.PlaySfx("sfx_door");
        }

        // 运行时交互点：钓鱼点、公告栏、祭典、灶台、异兽栏、矿洞入口
        Interactable MakeRuntime(string name, Vector2 pos, InteractKind kind, string prompt, float radius)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            var it = go.AddComponent<Interactable>();
            it.kind = kind;
            it.prompt = prompt;
            it.radius = radius;
            return it;
        }

        void SetupRuntimeInteractables()
        {
            int fi = 0;
            for (int i = 0; i < FishingService.Spots.Length; i++)
            {
                var sp = FishingService.Spots[i];
                if (sp.mapId != mapId) continue;
                var it = MakeRuntime("FishingSpot_" + (fi++), sp.pos, InteractKind.Fishing, "垂钓 · " + sp.label, 2.2f);
                it.arg = sp.tag;
                it.title = sp.label;
                // 水面涟漪 + 浮标，让钓点看得见
                var ripple = new GameObject("Ripple");
                ripple.transform.SetParent(it.transform, false);
                ripple.transform.localPosition = Vector3.zero;
                var rsr = ripple.AddComponent<SpriteRenderer>();
                var rsp = PixelArt.Hud("ink_circle");
                rsr.sprite = rsp;
                rsr.color = new Color(0.62f, 0.88f, 0.98f, 0.78f);
                rsr.sortingOrder = Mathf.RoundToInt(-sp.pos.y * 100f) + 1;
                ripple.transform.localScale = Vector3.one * (rsp != null ? 0.9f : 1f);
                var bob = new GameObject("Bobber");
                bob.transform.SetParent(it.transform, false);
                bob.transform.localPosition = new Vector3(0f, 0.05f, 0f);
                var bsr = bob.AddComponent<SpriteRenderer>();
                bsr.sprite = PixelArt.Hud("ink_dot");
                bsr.color = new Color(0.98f, 0.86f, 0.52f, 1f);
                bsr.sortingOrder = Mathf.RoundToInt(-sp.pos.y * 100f) + 2;
                bob.transform.localScale = Vector3.one * (bsr.sprite != null ? 0.55f : 1f);
            }
            if (mapId == "city")
            {
                foreach (var it in FindObjectsOfType<Interactable>(true))
                {
                    if (it == null || it.name != "NoticeBoard") continue;
                    it.kind = InteractKind.QuestBoard;
                    it.prompt = "查看公告栏 · 每日委托";
                    it.title = "临川市 · 公告栏";
                }
                var fest = MakeRuntime("FestivalSpot", new Vector2(21.4f, 3.2f), InteractKind.Festival, "参加祭典 · 街心小广场", 2.4f);
                fest.title = "临川祭典";
            }
            if (mapId == "farm")
            {
                // 归庐室内在农场场景的偏移区房间（中心 300,0）
                MakeRuntime("KitchenStove", new Vector2(290.6f, 1.0f), InteractKind.Kitchen, "生火做饭 · 归庐灶台", 1.9f);
                MakeRuntime("BeastPenSpot", new Vector2(305.8f, -4.2f), InteractKind.BeastPen, "照看异兽栏 · 归庐偏院", 2.0f);
            }
            if (mapId == "tangting")
            {
                MakeRuntime("MineEntrance", new Vector2(-29.0f, 10.5f), InteractKind.MineEntrance, "进入 · 堂庭矿洞", 2.4f);
                var deco = new GameObject("MineDeco");
                deco.transform.SetParent(transform, false);
                deco.transform.position = new Vector3(-29.0f, 10.5f, 0f);
                deco.transform.localScale = Vector3.one * 1.6f;
                var sr = deco.AddComponent<SpriteRenderer>();
                sr.sprite = PixelArt.Prop("rock");
                sr.color = new Color(0.40f, 0.38f, 0.46f);
                sr.sortingOrder = Mathf.RoundToInt(-10.5f * 100f) - 1;
                var labels = transform.Find("WorldLabels");
                if (labels != null)
                {
                    var t = UIFactory.CenterText(labels, "Label_Mine", "堂庭矿洞", 32, Palette.GoldLight, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(520f, 90f), AppFonts.UI, shadow: true);
                    t.fontStyle = FontStyle.Bold;
                    t.rectTransform.anchoredPosition = new Vector2(-29.0f, 11.7f) / 0.02f;
                }
            }

            // 驿站锚点：每张地图一位引路人守着锚点（对话可付费传送到其他已到过的驿站）
            var anchor = AnchorService.Find(mapId);
            if (anchor != null)
            {
                var it = MakeRuntime("AnchorGuide", anchor.pos, InteractKind.Anchor, "与" + anchor.keeper + "交谈 · " + anchor.name + "（锚点传送）", 2.2f);
                it.arg = mapId;
                it.title = anchor.name;
                var spriteGo = new GameObject("Sprite");
                spriteGo.transform.SetParent(it.transform, false);
                var sr = spriteGo.AddComponent<SpriteRenderer>();
                sr.sprite = PixelArt.Npc(anchor.npcIndex, 0);
                sr.sortingOrder = Mathf.RoundToInt(-anchor.pos.y * 100f);
                var lampGo = new GameObject("Lantern");
                lampGo.transform.SetParent(it.transform, false);
                lampGo.transform.localPosition = new Vector3(0.62f, 0.35f, 0f);
                var lsr = lampGo.AddComponent<SpriteRenderer>();
                lsr.sprite = PixelArt.Prop("lantern");
                lsr.sortingOrder = Mathf.RoundToInt(-anchor.pos.y * 100f) + 1;
                var labels = transform.Find("WorldLabels");
                if (labels != null)
                {
                    var t = UIFactory.CenterText(labels, "Label_Anchor", anchor.name, 32, Palette.GoldLight, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(520f, 90f), AppFonts.UI, shadow: true);
                    t.fontStyle = FontStyle.Bold;
                    t.rectTransform.anchoredPosition = new Vector2(anchor.pos.x, anchor.pos.y + 1.2f) / 0.02f;
                }
            }
        }

        // ------------------------------------------------------------ 剧情内战斗 / 只读回看
        /// <summary>剧本 @battle：打开战斗界面，结束后回调 onDone(是否胜利)。</summary>
        public void StartStoryBattle(string beastKey, System.Action<bool> onDone)
        {
            if (battleUI == null || !battleUI.gameObject.activeInHierarchy)
            {
                onDone?.Invoke(true);
                return;
            }
            if (inventoryUI != null && inventoryUI.IsOpen) inventoryUI.Close();
            if (journalUI != null && journalUI.IsOpen) journalUI.Close();
            if (chatUI != null && chatUI.IsOpen) chatUI.Close();
            if (chestUI != null && chestUI.IsOpen) chestUI.Close();
            battleUI.OpenStory(beastKey, onDone);
        }

        /// <summary>手札回看：只读播放一段剧本（不改好感、不发物品配方、不写旗标）。</summary>
        public void PlayStoryReadOnly(string resourcePath, string title)
        {
            if (transitioning || resting || eventPlaying) return;
            StartCoroutine(StoryReadOnlyRoutine(resourcePath, title));
        }

        IEnumerator StoryReadOnlyRoutine(string resourcePath, string title)
        {
            if (eventPlayer == null || string.IsNullOrEmpty(resourcePath)) yield break;
            if (journalUI != null && journalUI.IsOpen) journalUI.Close();
            if (inventoryUI != null && inventoryUI.IsOpen) inventoryUI.Close();
            eventPlaying = true;
            RefreshInputState();
            if (fader != null)
            {
                fader.ShowCaption(null);
                yield return fader.FadeOut(0.15f);
                yield return fader.FadeIn(0.15f);
            }
            yield return eventPlayer.PlayReadOnly(resourcePath, title, this);
            heartCooldownUntil = Time.unscaledTime + 0.6f;
            eventPlaying = false;
            RefreshInputState();
            ScheduleService.Apply(this);
        }

        // ------------------------------------------------------------ 异兽战斗
        public void OpenBattle(string beastKey)
        {
            if (transitioning || resting) return;
            if (inventoryUI != null && inventoryUI.IsOpen) inventoryUI.Close();
            if (journalUI != null && journalUI.IsOpen) journalUI.Close();
            if (chatUI != null && chatUI.IsOpen) chatUI.Close();
            if (chestUI != null && chestUI.IsOpen) chestUI.Close();
            if (battleUI != null) battleUI.Open(beastKey);
        }

        /// <summary>战斗失败：扣钱已由 BattleUI 处理；矿洞里则被拖回矿洞入口（第 1 层），否则回招摇村。</summary>
        public void OnBattleDefeat()
        {
            if (transitioning) return;
            if (inMine)
            {
                StartCoroutine(MineBuildRoutine(1));
                if (hud != null) hud.Toast("你在矿道里昏了过去……醒来时已被拖回矿洞入口（第 1 层）。");
                return;
            }
            RequestTransitionTo("Village", null, "昏迷中，被路人抬回了招摇村…", 1.2f);
        }

        /// <summary>矿洞实时小怪把玩家打倒：气血保留一截，矿洞里被拖回矿洞入口（第 1 层），否则回招摇村。</summary>
        public void OnMineMobDefeat()
        {
            if (transitioning) return;
            float ratio = GameSettings.IsEasy ? 0.5f : 0.3f;
            PlayerStats.Hp = Mathf.Min(PlayerStats.MaxHp, Mathf.Max(10, Mathf.FloorToInt(PlayerStats.MaxHp * ratio)));
            if (inMine)
            {
                StartCoroutine(MineBuildRoutine(1));
                if (hud != null) hud.Toast("你在矿道里昏了过去……醒来时已被拖回矿洞入口（第 1 层）。");
                return;
            }
            RequestTransitionTo("Village", null, "昏迷中，被路人抬回了招摇村…", 1.2f);
        }

        /// <summary>战斗胜利收服（BOSS 除外）：场景中的该兽立即消失，并隐藏其世界标签。</summary>
        public void NotifyBeastCaught(string beastKey)
        {
            BeastEntity.DespawnCaught(beastKey);
            var tagT = transform.Find("WorldLabels/BeastTag_" + beastKey);
            if (tagT != null) tagT.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------ 商店
        public void OpenShop(string shopId)
        {
            if (transitioning || resting) return;
            if (!ScheduleService.IsShopOpenToday(shopId))
            {
                string why = ScheduleService.ShopClosedText(shopId);
                ShowNotice("今日休市", string.IsNullOrEmpty(why) ? "店主今天歇业了，明天再来吧。" : why);
                AudioService.PlaySfx("sfx_door");
                return;
            }
            var def = ShopCatalog.Get(shopId);
            if (def == null || shopUI == null) return;
            shopUI.Open(def);
        }

        // ------------------------------------------------------------ 同场景房间
        public void EnterRoom(RoomDef room)
        {
            if (room == null || transitioning || resting) return;
            if (room.isShop && !string.IsNullOrEmpty(room.shopId) && !ScheduleService.IsShopOpenToday(room.shopId))
            {
                string why = ScheduleService.ShopClosedText(room.shopId);
                ShowNotice("今日休市", string.IsNullOrEmpty(why) ? "店主今天歇业了，明天再来吧。" : why);
                AudioService.PlaySfx("sfx_door");
                return;
            }
            StartCoroutine(EnterRoomRoutine(room));
        }

        IEnumerator EnterRoomRoutine(RoomDef room)
        {
            transitioning = true;
            RefreshInputState();
            if (fader != null) yield return fader.FadeOut(0.22f);
            if (player != null)
            {
                player.boundsMin = room.PlayerMin;
                player.boundsMax = room.PlayerMax;
                player.Teleport(room.entryPos);
            }
            currentRoom = room;
            if (cameraFollow != null)
            {
                cameraFollow.SetOrthoSize(room.orthoSize > 0f ? room.orthoSize : 4f);
                cameraFollow.SetBounds(room.CamMin, room.CamMax);
                cameraFollow.Snap();
            }
            if (fader != null) yield return fader.FadeIn(0.22f);
            transitioning = false;
            RefreshInputState();
            if (hud != null && !string.IsNullOrEmpty(room.title)) hud.ShowAreaTitle(room.title);
            AudioService.PlaySfx("sfx_door");
        }

        public void RequestRoomExit()
        {
            if (transitioning || resting || currentRoom == null) return;
            StartCoroutine(ExitRoomRoutine());
        }

        IEnumerator ExitRoomRoutine()
        {
            transitioning = true;
            if (hud != null) hud.SetPrompt(null);
            RefreshInputState();
            if (fader != null) yield return fader.FadeOut(0.22f);
            var room = currentRoom;
            currentRoom = null;
            Vector2 spawn = player != null ? (Vector2)player.transform.position : Vector2.zero;
            if (room != null)
            {
                var sp = FindSpawnPoint(room.outdoorSpawnId);
                if (sp != null) spawn = sp.transform.position;
            }
            RestoreMainArea(spawn);
            if (fader != null) yield return fader.FadeIn(0.22f);
            transitioning = false;
            RefreshInputState();
            AudioService.PlaySfx("sfx_door");
        }

        void RestoreMainArea(Vector2 pos)
        {
            if (player == null) return;
            player.boundsMin = playerBoundsMin;
            player.boundsMax = playerBoundsMax;
            player.Teleport(pos);
            if (cameraFollow != null)
            {
                cameraFollow.SetOrthoSize(mapOrthoSize);
                cameraFollow.SetBounds(cameraBoundsMin, cameraBoundsMax);
                cameraFollow.Snap();
            }
        }

        // ------------------------------------------------------------ 休息（回庐床铺）
        public void RequestRest(string toast)
        {
            if (resting || transitioning) return;
            StartCoroutine(RestRoutine(toast));
        }

        IEnumerator RestRoutine(string toast)
        {
            resting = true;
            RefreshInputState();
            if (fader != null)
            {
                fader.ShowCaption("……");
                yield return fader.FadeOut(0.8f);
            }
            else
            {
                yield return new WaitForSeconds(0.8f);
            }
            AudioService.PlaySfx("sfx_sleep");
            int spentDay = state != null ? state.day : 1;
            PlayerStats.Rest();
            ResourceNode.RegrowAll();
            if (state != null) state.day = Mathf.Max(1, state.day + 1);
            TimeService.ResetMorning();
            if (farming != null) farming.OnRest();
            BeastPenService.OnNewDay();
            MineManager.OnNewDay();
            FoodBuffService.Clear();
            ShopService.OnNewDay();
            ShopService.RefreshCurioStock(true);
            ScheduleService.Apply(this);
            AudioService.RefreshBgm();
            if (state != null) state.Save();
            if (fader != null)
            {
                fader.ShowCaption(null);
                yield return fader.FadeIn(0.4f);
            }
            resting = false;
            RefreshInputState();
            if (hud != null)
            {
                hud.RefreshAll();
                if (currentRoom != null && !string.IsNullOrEmpty(currentRoom.title)) hud.ShowAreaTitle(currentRoom.title);
            }
            // 先合上今日小结，再弹新一天的横幅（反过来会被小结卡片遮住）
            if (eventPlayer != null)
                yield return eventPlayer.ShowSummaryCard("今日小结 · 第 " + spentDay + " 天", DayLedgerText(), "新的一天开始了。", "合 上");
            PlayerStats.ResetDayLedger();
            if (hud != null)
            {
                string dateLine = SeasonWeatherService.DateWeatherText + (SeasonWeatherService.IsRainy ? " · 雨水浇透了田地" : "") + " · 已自动存档";
                string sub = "";
                string tb = VillagerService.TodayBirthdayNames();
                if (!string.IsNullOrEmpty(tb)) sub = "今日是 " + tb + " 的生辰！";
                else
                {
                    string tmr = VillagerService.TomorrowBirthdayNames();
                    if (!string.IsNullOrEmpty(tmr)) sub = "明日是 " + tmr + " 的生辰。";
                }
                // 季节提醒：今日刚换季 / 明日换季
                if (SeasonWeatherService.DayOfSeason == 1)
                    sub += (sub.Length > 0 ? "　" : "") + "已入" + SeasonWeatherService.SeasonName + "季，非本季作物会枯萎。";
                else if (SeasonWeatherService.DayOfSeason == SeasonWeatherService.DaysPerSeason)
                {
                    int nextSeason = (SeasonWeatherService.SeasonIndex + 1) % SeasonWeatherService.SeasonsPerYear;
                    sub += (sub.Length > 0 ? "　" : "") + "明日换季（" + SeasonWeatherService.SeasonNames[nextSeason] + "季），请收好不适宜的作物。";
                }
                var fest = FestivalService.Today;
                if (fest != null) sub += (sub.Length > 0 ? "　" : "") + "今日祭典：" + fest.name + "（街心小广场 9:00–17:00）";
                hud.ShowDayBanner(dateLine, sub);
                hud.Toast(string.IsNullOrEmpty(toast) ? "一觉醒来，体力与气血已回满。" : toast);
            }
        }

        string DayLedgerText()
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("收入　+" ).Append(PlayerStats.DayIncome).Append(" 文\n");
            sb.Append("支出　-").Append(PlayerStats.DaySpend).Append(" 文\n");
            sb.Append("好感　+").Append(PlayerStats.DayAffUp);
            if (PlayerStats.DayAffDown > 0) sb.Append("　-").Append(PlayerStats.DayAffDown);
            sb.Append("\n现有铜钱　").Append(PlayerStats.Coins).Append(" 文");
            return sb.ToString();
        }

        // 次日 2:00 仍未睡：晕倒在野外，掉些铜钱，醒来已是第二天清晨、体力气血减半
        IEnumerator PassOutRoutine()
        {
            if (resting || transitioning) yield break;
            resting = true;
            RefreshInputState();
            if (fader != null)
            {
                fader.ShowCaption("……");
                yield return fader.FadeOut(0.8f);
            }
            else yield return new WaitForSeconds(0.8f);
            // 在别人家屋里晕倒：先回到屋外门口，别把人留在偏移房间里
            var room = currentRoom;
            if (room != null && !string.IsNullOrEmpty(room.outdoorSpawnId) && player != null)
            {
                currentRoom = null;
                var sp0 = FindSpawnPoint(room.outdoorSpawnId);
                Vector2 back = sp0 != null ? (Vector2)sp0.transform.position : (Vector2)player.transform.position;
                RestoreMainArea(back);
            }
            int lost = Mathf.Clamp(PlayerStats.Coins / 20, 10, 100);
            if (lost > PlayerStats.Coins) lost = PlayerStats.Coins;
            if (lost > 0) PlayerStats.SpendCoins(lost);
            var s = GameStateManager.Instance;
            int halfEnergy = Mathf.Max(10, PlayerStats.Energy / 2);
            int halfHp = Mathf.Max(10, PlayerStats.Hp / 2);
            int spentDay = s != null ? s.day : 1;
            if (s != null) s.day = Mathf.Max(1, s.day + 1);
            TimeService.ResetMorning();
            PlayerStats.Energy = halfEnergy;
            PlayerStats.Hp = halfHp;
            ResourceNode.RegrowAll();
            if (farming != null) farming.OnRest();
            BeastPenService.OnNewDay();
            MineManager.OnNewDay();
            FoodBuffService.Clear();
            ShopService.OnNewDay();
            ShopService.RefreshCurioStock(true);
            ScheduleService.Apply(this);
            AudioService.RefreshBgm();
            if (s != null) s.Save();
            if (fader != null)
            {
                fader.ShowCaption(null);
                yield return fader.FadeIn(0.5f);
            }
            resting = false;
            RefreshInputState();
            if (hud != null) hud.RefreshAll();
            if (eventPlayer != null)
                yield return eventPlayer.ShowSummaryCard("今日小结 · 第 " + spentDay + " 天", DayLedgerText(), "昨夜晕倒在野外，醒来已是清晨。", "合 上");
            PlayerStats.ResetDayLedger();
            if (hud != null)
            {
                hud.ShowDayBanner(SeasonWeatherService.DateWeatherText + " · 已自动存档", "昨夜体力不支晕了过去……" + (lost > 0 ? "醒来时少了 " + lost + " 文。" : ""));
                hud.Toast("你眼前一黑晕了过去……" + (lost > 0 ? "掉了 " + lost + " 文，" : "") + "体力与气血只剩一半。");
            }
        }

        // ------------------------------------------------------------ 出口转场
        public void RequestTransition(MapExit exit)
        {
            if (transitioning || exit == null || string.IsNullOrEmpty(exit.targetScene)) return;
            StartCoroutine(TransitionToRoutine(exit.targetScene, exit.targetSpawnId, exit.caption, fadeOutDuration));
        }

        public void RequestTransitionTo(string scene, string spawnId, string caption, float fade)
        {
            if (transitioning || string.IsNullOrEmpty(scene)) return;
            StartCoroutine(TransitionToRoutine(scene, spawnId, caption, fade));
        }

        IEnumerator TransitionToRoutine(string scene, string spawnId, string caption, float fade)
        {
            transitioning = true;
            paused = false;
            Time.timeScale = 1f;
            if (pauseRoot != null) pauseRoot.SetActive(false);
            if (shopUI != null && shopUI.IsOpen) shopUI.Close();
            if (inventoryUI != null && inventoryUI.IsOpen) inventoryUI.Close();
            if (journalUI != null && journalUI.IsOpen) journalUI.Close();
            CloseAllPanels(null);
            RefreshInputState();
            if (fader != null)
            {
                fader.ShowCaption(caption);
                yield return fader.FadeOut(fade);
            }
            if (state != null) state.Save();
            MapSession.PendingSpawnId = spawnId;
            SceneManager.LoadScene(scene);
        }

        // ------------------------------------------------------------ 暂停菜单
        public void ReplayPrologue()
        {
            Time.timeScale = 1f;
            if (state != null)
            {
                state.hasCompletedPrologue = false;
                state.Save();
            }
            MapSession.PendingSpawnId = null;
            SceneManager.LoadScene(mainScene);
        }

        void ResetAndRestart()
        {
            Time.timeScale = 1f;
            if (state != null) state.ResetProgress();
            MapSession.PendingSpawnId = null;
            SceneManager.LoadScene(mainScene);
        }

        void QuitGame()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
