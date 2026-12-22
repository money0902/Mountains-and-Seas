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
        public const string HintLine = "WASD 移动 · F 交互/采集/对话 · E 手札 · B 背包 · M 地图\n1-8 快捷栏 · 右键 送礼/食用 · Esc 菜单";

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
        [HideInInspector] public ChestUI chestUI;
        [HideInInspector] public BattleUI battleUI;
        [HideInInspector] public FarmingManager farming;

        RectTransform runtimeRoot;
        Canvas uiCanvas;
        GameStateManager state;

        bool paused;
        bool transitioning;
        bool resting;
        bool bound;
        int lastJournalTab;

        RoomDef currentRoom;
        Interactable nearInteractable;
        ResourceNode nearForage;
        readonly List<ResourceNode> forageNodes = new List<ResourceNode>();

        public bool PanelOpen => (inventoryUI != null && inventoryUI.IsOpen) || (shopUI != null && shopUI.IsOpen)
            || (journalUI != null && journalUI.IsOpen) || (chatUI != null && chatUI.IsOpen) || (chestUI != null && chestUI.IsOpen)
            || (battleUI != null && battleUI.IsOpen);
        public bool InputBlocked => paused || transitioning || resting || PanelOpen;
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
            if (menuButton != null) menuButton.onClick.AddListener(() => { if (!transitioning && !resting && !PanelOpen) TogglePause(true); });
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
            if (!string.IsNullOrEmpty(mapId)) InventoryManager.SetFlag("visited_" + mapId);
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
            ResourceNode.Tick(Time.deltaTime);

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (battleUI != null && battleUI.IsOpen) { battleUI.Close(); return; }   // 战斗中 Esc = 弃战
                if (chatUI != null && chatUI.IsOpen) { chatUI.Close(); return; }
                if (chestUI != null && chestUI.IsOpen) { chestUI.Close(); return; }
                if (shopUI != null && shopUI.IsOpen) { shopUI.Close(); return; }
                if (journalUI != null && journalUI.IsOpen) { journalUI.Close(); return; }
                if (inventoryUI != null && inventoryUI.IsOpen) { inventoryUI.Close(); return; }
                if (paused) { TogglePause(false); return; }
                if (pauseRoot != null) { TogglePause(true); return; }
            }
            if (paused) return;

            bool blockingPanel = (shopUI != null && shopUI.IsOpen) || (chatUI != null && chatUI.IsOpen) || (chestUI != null && chestUI.IsOpen)
                || (battleUI != null && battleUI.IsOpen);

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

            // F / 空格：全能交互（对话、门、商店、异兽战斗、休息、农田、采集、拾取）
            if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Space))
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
            if (VillagerService.TryGift(idx, slot.id, out int gained, out bool loved, out bool disliked, out string msg))
            {
                InventoryManager.RemoveAt(InventoryManager.SelectedIndex, 1);
                if (hud != null) hud.Toast(msg);
                RequestSave();
            }
            else if (hud != null && !string.IsNullOrEmpty(msg))
            {
                hud.Toast(msg);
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
            if (hud != null) hud.ToastItem(id, 1);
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

        // ------------------------------------------------------------ 暂停
        public void TogglePause(bool value)
        {
            if (transitioning || resting) return;
            if (value)
            {
                if (inventoryUI != null && inventoryUI.IsOpen) inventoryUI.Close();
                if (shopUI != null && shopUI.IsOpen) shopUI.Close();
                if (journalUI != null && journalUI.IsOpen) journalUI.Close();
                if (chatUI != null && chatUI.IsOpen) chatUI.Close();
                if (chestUI != null && chestUI.IsOpen) chestUI.Close();
                if (battleUI != null && battleUI.IsOpen) battleUI.Close();
            }
            paused = value;
            if (pauseRoot != null) pauseRoot.SetActive(value);
            FixOrder();
            RefreshInputState();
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
            if (transitioning || resting) return;
            if (inventoryUI != null && inventoryUI.IsOpen) inventoryUI.Close();
            if (journalUI != null && journalUI.IsOpen) journalUI.Close();
            if (chestUI != null && chestUI.IsOpen) chestUI.Close();
            if (chatUI != null) chatUI.Open(npcIndex);
        }

        public void OpenChest()
        {
            if (transitioning || resting) return;
            if (inventoryUI != null && inventoryUI.IsOpen) inventoryUI.Close();
            if (journalUI != null && journalUI.IsOpen) journalUI.Close();
            if (chatUI != null && chatUI.IsOpen) chatUI.Close();
            if (chestUI != null) chestUI.Open();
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

        /// <summary>战斗失败：扣钱已由 BattleUI 处理，这里黑屏送回招摇村。</summary>
        public void OnBattleDefeat()
        {
            if (transitioning) return;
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
            var def = ShopCatalog.Get(shopId);
            if (def == null || shopUI == null) return;
            shopUI.Open(def);
        }

        // ------------------------------------------------------------ 同场景房间
        public void EnterRoom(RoomDef room)
        {
            if (room == null || transitioning || resting) return;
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
            PlayerStats.Rest();
            ResourceNode.RegrowAll();
            if (state != null) state.day = Mathf.Max(1, state.day + 1);
            if (farming != null) farming.OnRest();
            ShopService.RefreshCurioStock(true);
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
                string dateLine = SeasonWeatherService.DateWeatherText + (SeasonWeatherService.IsRainy ? " · 雨水浇透了田地" : "");
                hud.Toast(dateLine);
                hud.Toast(string.IsNullOrEmpty(toast) ? "一觉醒来，体力与气血已回满。" : toast);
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
            if (chatUI != null && chatUI.IsOpen) chatUI.Close();
            if (chestUI != null && chestUI.IsOpen) chestUI.Close();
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
