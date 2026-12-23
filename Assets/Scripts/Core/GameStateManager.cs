using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Shanhai
{
    [Serializable]
    public class SlotData
    {
        public string id;
        public int count;
    }

    [Serializable]
    public class FarmTileData
    {
        public int x;
        public int y;
        public bool tilled;
        public bool watered;
        public string seedId;
        public int stage;      // 0 空 / 1 幼苗 / 2 成株 / 3 成熟
        // ---------- v6（A2 农田深化）----------
        public int growDays;   // 已生长的有效天数（浇水并过夜才 +1）
        public int season = -1; // 种下时的季节（0 春 / 1 夏 / 2 秋 / 3 冬；-1 未记录）
        public bool withered;  // 换季不适宜的作物会枯萎
        // ---------- v0.5 农事深化 ----------
        public string fertilizer = ""; // 肥料：FERT_BASIC / FERT_GOOD / FERT_FAST / 空
        public string deco = "";       // 地块上的设施：SPRINKLER_1/2/3、SCARECROW / 空
    }

    [Serializable]
    public class ChestData
    {
        public string id;
        public SlotData[] slots;
    }

    [Serializable]
    public class GameStateData
    {
        public int saveVersion;
        public bool hasSeenIntro;
        public bool isRegistered;
        public bool hasCompletedPrologue;
        public string nickname = "拾遗";
        public int gender;
        public int skin;
        public int hairStyle;
        public int hairColor;
        public int outfitColor;

        // ---------- v2（v1.1 扩展）----------
        public int coins = 500;
        public int energy = 100;
        public int maxEnergy = 100;
        public int backpackSlots = 24;
        public int selectedSlot;
        public int axeTier;
        public int pickTier;
        public int restCount;
        public SlotData[] slots;
        public string[] flags;
        public string[] curioStock;

        // ---------- v3（v0.2 扩展）----------
        public int day = 1;
        public FarmTileData[] farmTiles = new FarmTileData[0];
        public SlotData[] chestSlots = new SlotData[0];
        public int[] affinity = new int[0];
        public int[] lastTalkDay = new int[0];

        // ---------- v4（v0.3 扩展：异兽录名战绩）----------
        public int battleWins;
        public int battleLosses;
        public int battleFled;

        // ---------- v5（v0.4 扩展：气血 / 特品增益 / 送礼）----------
        public int hp = 100;
        public int maxHp = 100;
        public string[] pendingBuffs = new string[0];
        public int[] lastGiftDay = new int[0];
        public int[] giftWeek = new int[0];
        public int[] giftWeekCount = new int[0];

        // ---------- v6（2.1：时钟 / 委托 / 兽栏 / 料理增益 / 矿洞 / 独立木箱）----------
        public int minutes = 360;
        public string[] questDone = new string[0];
        public string[] penBeasts = new string[0];
        public int penFeedDay;
        public int penFeedCount;
        public string foodBuff = "";
        public int foodBuffUntil;
        public int mineDay;
        public int mineDepth = 1;
        public ChestData[] chests = new ChestData[0];
        public int nextChestId;
        // ---------- v0.5：AI 对话好感判定（每人每日次数 / 当日净变化 / 当日已判定条数）----------
        public int[] aiJudgeDay = new int[0];
        public int[] aiJudgeDelta = new int[0];
        public int[] aiJudgeCount = new int[0];
    }

    /// <summary>
    /// 全局状态。所有关键状态都是 public 字段，可直接在 Inspector 里勾选/修改。
    /// 默认每次 Play 会读取本地存档（进过一次游戏后，下次就不用再登记）；
    /// 在 Inspector 里改动任意状态字段时会自动切换为以 Inspector 为准，方便打钩直接跳过某一步。
    /// v1.1 起存档升级为 v2：铜钱、体力、背包（40 格）、工具等级、休息次数、回流柜商品等都记在这里。
    /// 本地存档：Application.persistentDataPath/shanhai_save.json
    /// </summary>
    public class GameStateManager : MonoBehaviour
    {
        /// <summary>全局唯一实例。Main 场景里挂在「Game State」物体上，切换地图时跨场景保留。</summary>
        public static GameStateManager Instance { get; private set; }

        public const int SlotCapacity = 40;
        public const int PenSlotCount = 5;

        // 分组标题由 Assets/Editor/GameStateManagerEditor.cs 绘制（带中文标签和下拉选择）
        [Tooltip("勾选后：启动时忽略本地存档，直接以本组件 Inspector 里的状态为准。在下面改动任意字段会自动勾上。")]
        public bool useInspectorState = false;
        [Tooltip("未勾选 useInspectorState 时，启动是否读取本地存档。")]
        public bool loadSaveOnStart = true;

        [Tooltip("是否看过开场动画")]
        public bool hasSeenIntro = false;
        [Tooltip("是否已完成名帖登记。勾选 = 已登录，下次启动直接跳过登记页")]
        public bool isRegistered = false;
        [Tooltip("是否已看完序章剧情。勾选 = 直接进入村庄")]
        public bool hasCompletedPrologue = false;

        public string nickname = "拾遗";
        [Tooltip("0 = 男，1 = 女")]
        public int gender = 0;
        [Tooltip("0-2")]
        public int skin = 0;
        [Tooltip("0-3：短发 / 波波头 / 马尾 / 长发")]
        public int hairStyle = 0;
        [Tooltip("0-7")]
        public int hairColor = 0;
        [Tooltip("0-7")]
        public int outfitColor = 0;

        // ---------- v2：数值与背包 ----------
        [Header("v2 数值（铜钱 / 体力 / 背包 / 工具）")]
        public int saveVersion = 6;
        public int coins = 500;
        public int energy = 100;
        public int maxEnergy = 100;
        public int backpackSlots = 24;
        public int selectedSlot = 0;
        [Tooltip("斧的等级：0 木 / 1 铜 / 2 铁 / 3 玉")]
        public int axeTier = 0;
        [Tooltip("镐的等级：0 木 / 1 铜 / 2 铁 / 3 玉")]
        public int pickTier = 0;
        public int restCount = 0;
        public SlotData[] slots = new SlotData[SlotCapacity];
        public string[] flags = new string[0];
        [Tooltip("博古斋回流柜当前在售的 3 件书内流出物（物品编号）")]
        public string[] curioStock = new string[0];

        // ---------- v3：天数 / 农田 / 木箱 / 好感 ----------
        [Header("v3 天数 / 农田 / 木箱 / 好感")]
        public int day = 1;
        [Tooltip("已开垦的农田地块")]
        public FarmTileData[] farmTiles = new FarmTileData[0];
        [Tooltip("木箱箱笼内的 16 格物品")]
        public SlotData[] chestSlots = new SlotData[0];
        [Tooltip("15 位村民的好感点数（0–250，每 25 点 1 心）")]
        public int[] affinity = new int[15];
        [Tooltip("15 位村民最后一次聊天的天数")]
        public int[] lastTalkDay = new int[15];

        // ---------- v4：战绩 ----------
        [Header("v4 异兽战绩")]
        public int battleWins = 0;
        public int battleLosses = 0;
        public int battleFled = 0;

        // ---------- v5：气血 / 特品增益 / 送礼 ----------
        [Header("v5 气血 / 特品增益 / 送礼")]
        [Tooltip("气血（战斗血条，与体力分开；归庐休息、食用食物或祝余草回复）")]
        public int hp = 100;
        public int maxHp = 100;
        [Tooltip("已食用、将在下一场战斗生效的经文特品增益（atk / hitup / ypei / buhuo）")]
        public string[] pendingBuffs = new string[0];
        [Tooltip("15 位村民最后一次收礼的天数")]
        public int[] lastGiftDay = new int[15];
        [Tooltip("15 位村民本周（每 7 天一刷新）收礼所在周序号")]
        public int[] giftWeek = new int[15];
        [Tooltip("15 位村民本周已收礼份数（每周上限 2 份）")]
        public int[] giftWeekCount = new int[15];

        // ---------- v6：时钟 / 委托 / 兽栏 / 料理增益 / 矿洞 / 独立木箱 ----------
        [Header("v6 时钟 / 委托 / 兽栏 / 料理增益 / 矿洞 / 独立木箱")]
        [Tooltip("当天时刻（分钟）：6:00 = 360；0:00 后疲劳，2:00（1560）强制晕倒")]
        public int minutes = 360;
        [Tooltip("已完成的公告栏委托编号（Q<天数>_<序号>）")]
        public string[] questDone = new string[0];
        [Tooltip("归庐兽栏里的异兽（最多 3 只，存 BeastService 的 key）")]
        public string[] penBeasts = new string[0];
        [Tooltip("兽栏上一次喂食的天数")]
        public int penFeedDay = 0;
        [Tooltip("当天已喂食次数（每天上限 3 次，睡一觉重置）")]
        public int penFeedCount = 0;
        [Tooltip("当前生效的料理增益（KitchenService 的增益 id；空 = 无）")]
        public string foodBuff = "";
        [Tooltip("料理增益到期时刻（绝对分钟 = (day-1)*1440 + minutes）")]
        public int foodBuffUntil = 0;
        [Tooltip("矿洞最近一次进入/重置的天数")]
        public int mineDay = 0;
        [Tooltip("矿洞当前层数（1–5）")]
        public int mineDepth = 1;
        [Tooltip("每只木箱独立的 16 格储物")]
        public ChestData[] chests = new ChestData[0];
        [Tooltip("下一只新木箱的编号")]
        public int nextChestId = 0;
        [Tooltip("AI 对话好感判定：15 位村民各自当日已判定的天数")]
        public int[] aiJudgeDay = new int[15];
        [Tooltip("AI 对话好感判定：15 位村民当日好感净变化（每日封顶 ±6）")]
        public int[] aiJudgeDelta = new int[15];
        [Tooltip("AI 对话好感判定：15 位村民当日已判定次数（每日上限 8 次）")]
        public int[] aiJudgeCount = new int[15];

        [NonSerialized]
        [Tooltip("【开发调试】临时解锁公告栏每日委托（正式版由剧情标记 story_questboard 开启）")]
        public bool devQuestBoardUnlock = false;

        public event Action Changed;

        public string SavePath => SaveSlots.PathOf(SaveSlots.CurrentSlot);

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                // 已有跨场景保留的状态实例（例如从地图返回主界面时场景里自带的那个），销毁重复的
                Destroy(this);
                return;
            }
            Instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);
            if (!useInspectorState && loadSaveOnStart) Load();
            EnsureDefaults();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>取得全局状态；若当前是直接从某个地图场景开始 Play，则自动创建一个默认状态的实例。</summary>
        public static GameStateManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("Game State");
            return go.AddComponent<GameStateManager>();
        }

        void OnValidate()
        {
            gender = Mathf.Clamp(gender, 0, 1);
            skin = Mathf.Clamp(skin, 0, 2);
            hairStyle = Mathf.Clamp(hairStyle, 0, 3);
            hairColor = Mathf.Clamp(hairColor, 0, 7);
            outfitColor = Mathf.Clamp(outfitColor, 0, 7);
            if (string.IsNullOrWhiteSpace(nickname)) nickname = "拾遗";
        }

        /// <summary>补齐存档数组与初始物品（旧档迁移 / 新档初始化都走这里）。</summary>
        public void EnsureDefaults()
        {
            if (maxEnergy <= 0) maxEnergy = 100;
            if (maxHp <= 0) maxHp = 100;
            if (backpackSlots != 24 && backpackSlots != 32 && backpackSlots != 40) backpackSlots = 24;
            bool fresh = saveVersion < 2;
            if (slots == null || slots.Length != SlotCapacity)
            {
                var arr = new SlotData[SlotCapacity];
                if (slots != null)
                    for (int i = 0; i < slots.Length && i < SlotCapacity; i++) arr[i] = slots[i];
                slots = arr;
                fresh = true;
            }
            for (int i = 0; i < SlotCapacity; i++)
            {
                if (slots[i] == null) slots[i] = new SlotData { id = "", count = 0 };
                if (slots[i].count <= 0) { slots[i].id = ""; slots[i].count = 0; }
            }
            if (flags == null) flags = new string[0];
            if (curioStock == null) curioStock = new string[0];
            int prevVersion = saveVersion;
            if (fresh)
            {
                // 1.0 旧档 / 新档迁移：初始携带 木斧、木镐、木镰刀、麦饼×2、归庐钥匙，500 文、体力 100、24 格
                coins = 500;
                energy = maxEnergy;
                hp = maxHp;
                pendingBuffs = new string[0];
                backpackSlots = 24;
                selectedSlot = 0;
                axeTier = 0;
                pickTier = 0;
                restCount = 0;
                if (string.IsNullOrEmpty(slots[0].id))
                {
                    slots[0] = new SlotData { id = "TOOL_AXE", count = 1 };
                    slots[1] = new SlotData { id = "TOOL_HOE", count = 1 };
                    slots[2] = new SlotData { id = "TOOL_PICK", count = 1 };
                    slots[3] = new SlotData { id = "TOOL_SCYTHE", count = 1 };
                    slots[4] = new SlotData { id = "TOOL_CAN", count = 1 };
                    slots[5] = new SlotData { id = "CONS_BREAD", count = 2 };
                    slots[6] = new SlotData { id = "QST_HOME_KEY", count = 1 };
                }
                saveVersion = 3;
            }
            // v3 数组补齐
            if (chestSlots == null || chestSlots.Length != 16)
            {
                var cs = new SlotData[16];
                if (chestSlots != null) for (int i = 0; i < chestSlots.Length && i < 16; i++) cs[i] = chestSlots[i];
                chestSlots = cs;
            }
            for (int i = 0; i < 16; i++)
            {
                if (chestSlots[i] == null) chestSlots[i] = new SlotData { id = "", count = 0 };
                if (chestSlots[i].count <= 0) { chestSlots[i].id = ""; chestSlots[i].count = 0; }
            }
            if (affinity == null || affinity.Length != 15)
            {
                var af = new int[15];
                if (affinity != null) for (int i = 0; i < affinity.Length && i < 15; i++) af[i] = affinity[i];
                affinity = af;
            }
            if (lastTalkDay == null || lastTalkDay.Length != 15)
            {
                var lt = new int[15];
                if (lastTalkDay != null) for (int i = 0; i < lastTalkDay.Length && i < 15; i++) lt[i] = lastTalkDay[i];
                lastTalkDay = lt;
            }
            if (lastGiftDay == null || lastGiftDay.Length != 15)
            {
                var g = new int[15];
                if (lastGiftDay != null) for (int i = 0; i < lastGiftDay.Length && i < 15; i++) g[i] = lastGiftDay[i];
                lastGiftDay = g;
            }
            if (giftWeek == null || giftWeek.Length != 15)
            {
                var g = new int[15];
                if (giftWeek != null) for (int i = 0; i < giftWeek.Length && i < 15; i++) g[i] = giftWeek[i];
                giftWeek = g;
            }
            if (giftWeekCount == null || giftWeekCount.Length != 15)
            {
                var g = new int[15];
                if (giftWeekCount != null) for (int i = 0; i < giftWeekCount.Length && i < 15; i++) g[i] = giftWeekCount[i];
                giftWeekCount = g;
            }
            for (int i = 0; i < 15; i++) affinity[i] = Mathf.Clamp(affinity[i], 0, 250);
            if (farmTiles == null) farmTiles = new FarmTileData[0];
            if (day < 1) day = 1;
            // v2 → v3：补发锄头与水壶（放进快捷栏空位）
            if (prevVersion >= 2 && prevVersion < 3)
            {
                EnsureStarterTool("TOOL_HOE");
                EnsureStarterTool("TOOL_CAN");
            }
            // 五件工具统一排在行囊最前（快捷栏 1–5），避免旧档补发的锄头 / 水壶落到快捷栏之外
            if (!ToolsInHotbar()) ArrangeToolsToFront();
            // 背包里已有的物品记入图鉴
            for (int i = 0; i < SlotCapacity; i++)
            {
                var s = slots[i];
                if (s != null && !string.IsNullOrEmpty(s.id) && s.count > 0)
                {
                    string flag = "col_" + s.id;
                    bool has = false;
                    for (int k = 0; k < flags.Length; k++) if (flags[k] == flag) { has = true; break; }
                    if (!has)
                    {
                        var nf = new string[flags.Length + 1];
                        flags.CopyTo(nf, 0);
                        nf[flags.Length] = flag;
                        flags = nf;
                    }
                }
            }
            // v5：气血 / 特品增益 / 送礼（旧档自动迁移；取消基础卡、兽卡、卡组与道具卡，改为异兽助战）
            if (prevVersion < 5)
            {
                hp = maxHp;
                pendingBuffs = new string[0];
                for (int i = 0; i < 15; i++) { lastGiftDay[i] = 0; giftWeek[i] = 0; giftWeekCount[i] = 0; }
                // 已过序章却一只异兽都没有的旧档：补送初始异兽狌狌（直接读 flags，避免重入 EnsureDefaults）
                if (hasCompletedPrologue)
                {
                    bool anyBeast = false;
                    for (int k = 0; k < flags.Length; k++)
                        if (flags[k] != null && flags[k].StartsWith("beast_")) { anyBeast = true; break; }
                    if (!anyBeast)
                    {
                        var nf = new string[flags.Length + 1];
                        flags.CopyTo(nf, 0);
                        nf[flags.Length] = "beast_shixing";
                        flags = nf;
                    }
                }
                if (prevVersion >= 1)
                    Debug.Log("[山海经录] 存档 v" + prevVersion + " → v5 已迁移：气血 " + hp + "/" + maxHp + "，取消卡组与道具卡，改为异兽助战。");
            }
            // v6：时钟 / 委托 / 兽栏 / 料理增益 / 矿洞 / 独立木箱
            if (penBeasts == null || penBeasts.Length != PenSlotCount)
            {
                var pArr = new string[PenSlotCount];
                if (penBeasts != null) for (int i = 0; i < penBeasts.Length && i < PenSlotCount; i++) pArr[i] = penBeasts[i] ?? "";
                for (int i = 0; i < PenSlotCount; i++) if (pArr[i] == null) pArr[i] = "";
                penBeasts = pArr;
            }
            if (questDone == null) questDone = new string[0];
            if (aiJudgeDay == null || aiJudgeDay.Length != 15)
            {
                var a = new int[15];
                if (aiJudgeDay != null) for (int i = 0; i < aiJudgeDay.Length && i < 15; i++) a[i] = aiJudgeDay[i];
                aiJudgeDay = a;
            }
            if (aiJudgeDelta == null || aiJudgeDelta.Length != 15)
            {
                var a = new int[15];
                if (aiJudgeDelta != null) for (int i = 0; i < aiJudgeDelta.Length && i < 15; i++) a[i] = aiJudgeDelta[i];
                aiJudgeDelta = a;
            }
            if (aiJudgeCount == null || aiJudgeCount.Length != 15)
            {
                var a = new int[15];
                if (aiJudgeCount != null) for (int i = 0; i < aiJudgeCount.Length && i < 15; i++) a[i] = aiJudgeCount[i];
                aiJudgeCount = a;
            }
            if (foodBuff == null) foodBuff = "";
            if (chests == null) chests = new ChestData[0];
            if (prevVersion < 6)
            {
                minutes = 360;
                questDone = new string[0];
                penFeedDay = 0;
                penFeedCount = 0;
                foodBuff = "";
                foodBuffUntil = 0;
                mineDay = 0;
                mineDepth = 1;
                nextChestId = 0;
                // 旧版唯一木箱 chestSlots → 木箱 #0
                var list = new List<ChestData>();
                if (chests.Length > 0) list.AddRange(chests);
                if (list.Count == 0 || list.TrueForAll(c => c == null || c.id != "CRAFT_CHEST#0"))
                {
                    var c0 = new ChestData { id = "CRAFT_CHEST#0", slots = new SlotData[16] };
                    for (int i = 0; i < 16; i++)
                    {
                        var cs = chestSlots != null && i < chestSlots.Length ? chestSlots[i] : null;
                        c0.slots[i] = new SlotData { id = cs != null ? cs.id : "", count = cs != null ? cs.count : 0 };
                    }
                    list.RemoveAll(c => c == null || c.id == "CRAFT_CHEST#0");
                    list.Insert(0, c0);
                }
                chests = list.ToArray();
                if (prevVersion >= 1)
                    Debug.Log("[山海经录] 存档 v" + prevVersion + " → v6 已迁移：新增时钟、委托、兽栏、料理增益、矿洞与独立木箱。");
            }
            // 木箱列表校验：至少有一只 #0；编号递增；槽位按箱型补齐（普通 16 格 / 雕花 24 格）
            var chestList = new List<ChestData>();
            foreach (var c in chests)
            {
                if (c == null || string.IsNullOrEmpty(c.id)) continue;
                int cap = ChestManager.CapacityOf(c.id);
                if (c.slots == null || c.slots.Length != cap)
                {
                    var arr = new SlotData[cap];
                    if (c.slots != null) for (int i = 0; i < c.slots.Length && i < cap; i++) arr[i] = c.slots[i];
                    c.slots = arr;
                }
                for (int i = 0; i < cap; i++)
                {
                    if (c.slots[i] == null) c.slots[i] = new SlotData { id = "", count = 0 };
                    if (c.slots[i].count <= 0) { c.slots[i].id = ""; c.slots[i].count = 0; }
                }
                chestList.Add(c);
            }
            if (chestList.Count == 0) chestList.Add(new ChestData { id = "CRAFT_CHEST#0", slots = new SlotData[16] });
            for (int i = 0; i < 16; i++)
                if (chestList[0].slots[i] == null) chestList[0].slots[i] = new SlotData { id = "", count = 0 };
            chests = chestList.ToArray();
            if (nextChestId < 0) nextChestId = 0;
            for (int i = 0; i < chests.Length; i++)
            {
                int hash = chests[i].id.IndexOf('#');
                int n;
                if (hash >= 0 && int.TryParse(chests[i].id.Substring(hash + 1), out n) && n >= nextChestId)
                    nextChestId = n + 1;
            }
            // 旧档背包里的 "CRAFT_CHEST" → 木箱 #0（雕花木箱同理）
            for (int i = 0; i < SlotCapacity; i++)
            {
                var s = slots[i];
                if (s == null) continue;
                if (s.id == "CRAFT_CHEST") s.id = "CRAFT_CHEST#0";
                else if (s.id == "CRAFT_CHEST2") s.id = "CRAFT_CHEST2#0";
            }
            if (minutes < 0) minutes = 360;
            if (minutes > 1560) minutes = 1560;
            if (mineDay < 0) mineDay = 0;
            if (mineDepth < 1) mineDepth = 1;
            if (mineDepth > 15) mineDepth = 15;
            if (penFeedCount < 0) penFeedCount = 0;

            // 特品增益去重与校验
            var pb = new List<string>();
            if (pendingBuffs != null)
                foreach (var id in pendingBuffs)
                    if (BeastService.IsPendingBuff(id) && !pb.Contains(id)) pb.Add(id);
            pendingBuffs = pb.ToArray();
            if (battleWins < 0) battleWins = 0;
            if (battleLosses < 0) battleLosses = 0;
            if (battleFled < 0) battleFled = 0;
            saveVersion = 6;
            energy = Mathf.Clamp(energy, 0, maxEnergy);
            hp = Mathf.Clamp(hp, 1, maxHp);
            selectedSlot = Mathf.Clamp(selectedSlot, 0, 7);
            axeTier = Mathf.Clamp(axeTier, 0, 3);
            pickTier = Mathf.Clamp(pickTier, 0, 3);
            coins = Mathf.Max(0, coins);
        }

        /// <summary>五件基础工具的固定次序（与快捷栏 1–5 对应）。</summary>
        static readonly string[] StarterToolOrder = { "TOOL_AXE", "TOOL_HOE", "TOOL_PICK", "TOOL_SCYTHE", "TOOL_CAN" };

        static bool IsStarterTool(string id)
        {
            for (int i = 0; i < StarterToolOrder.Length; i++) if (StarterToolOrder[i] == id) return true;
            return false;
        }

        /// <summary>已有的基础工具是否都落在快捷栏（前 8 格）内。</summary>
        bool ToolsInHotbar()
        {
            if (slots == null) return true;
            for (int i = InventoryManager.HotbarSize; i < SlotCapacity; i++)
            {
                var s = slots[i];
                if (s != null && s.count > 0 && IsStarterTool(s.id)) return false;
            }
            return true;
        }

        /// <summary>把五件工具按固定次序挪到行囊最前，其余物品保持原有先后顺序。</summary>
        void ArrangeToolsToFront()
        {
            if (slots == null) return;
            var tools = new List<SlotData>();
            var others = new List<SlotData>();
            for (int i = 0; i < SlotCapacity; i++)
            {
                var s = slots[i];
                if (s == null || string.IsNullOrEmpty(s.id) || s.count <= 0) continue;
                if (IsStarterTool(s.id)) { if (!tools.Exists(t => t.id == s.id)) tools.Add(s); }
                else others.Add(s);
            }
            tools.Sort((a, b) => Array.IndexOf(StarterToolOrder, a.id).CompareTo(Array.IndexOf(StarterToolOrder, b.id)));
            int w = 0;
            for (int i = 0; i < tools.Count && w < SlotCapacity; i++) slots[w++] = tools[i];
            for (int i = 0; i < others.Count && w < SlotCapacity; i++) slots[w++] = others[i];
            for (; w < SlotCapacity; w++) slots[w] = new SlotData { id = "", count = 0 };
        }

        /// <summary>把一件初始工具放进行囊（已有则不重复给）。</summary>
        public void EnsureStarterTool(string id)
        {
            if (slots == null) return;
            for (int i = 0; i < SlotCapacity; i++)
                if (slots[i] != null && slots[i].id == id && slots[i].count > 0) return;
            for (int i = 0; i < InventoryManager.HotbarSize && i < SlotCapacity; i++)
            {
                if (slots[i] == null) slots[i] = new SlotData { id = "", count = 0 };
                if (string.IsNullOrEmpty(slots[i].id) || slots[i].count <= 0)
                {
                    slots[i].id = id; slots[i].count = 1; return;
                }
            }
            for (int i = InventoryManager.HotbarSize; i < SlotCapacity; i++)
            {
                if (slots[i] == null) slots[i] = new SlotData { id = "", count = 0 };
                if (string.IsNullOrEmpty(slots[i].id) || slots[i].count <= 0)
                {
                    slots[i].id = id; slots[i].count = 1; return;
                }
            }
        }

        public void Load()
        {
            try
            {
                if (!File.Exists(SavePath)) return;
                var json = File.ReadAllText(SavePath);
                var data = JsonUtility.FromJson<GameStateData>(json);
                if (data == null) return;
                Apply(data);
                Debug.Log("[山海经录] 已读取存档: " + SavePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[山海经录] 读取存档失败: " + e.Message);
            }
        }

        public void Save()
        {
            try
            {
                File.WriteAllText(SavePath, JsonUtility.ToJson(ToData(), true));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[山海经录] 保存失败: " + e.Message);
            }
            Changed?.Invoke();
        }

        public GameStateData ToData()
        {
            var d = new GameStateData
            {
                saveVersion = 6,
                hasSeenIntro = hasSeenIntro,
                isRegistered = isRegistered,
                hasCompletedPrologue = hasCompletedPrologue,
                nickname = string.IsNullOrWhiteSpace(nickname) ? "拾遗" : nickname.Trim(),
                gender = Mathf.Clamp(gender, 0, 1),
                skin = Mathf.Clamp(skin, 0, 2),
                hairStyle = Mathf.Clamp(hairStyle, 0, 3),
                hairColor = Mathf.Clamp(hairColor, 0, 7),
                outfitColor = Mathf.Clamp(outfitColor, 0, 7),
                coins = coins,
                energy = energy,
                maxEnergy = maxEnergy,
                backpackSlots = backpackSlots,
                selectedSlot = selectedSlot,
                axeTier = axeTier,
                pickTier = pickTier,
                restCount = restCount,
                slots = new SlotData[SlotCapacity],
                flags = flags ?? new string[0],
                curioStock = curioStock ?? new string[0],
                day = day,
                farmTiles = farmTiles ?? new FarmTileData[0],
                chestSlots = new SlotData[16],
                affinity = affinity ?? new int[15],
                lastTalkDay = lastTalkDay ?? new int[15],
                battleWins = battleWins,
                battleLosses = battleLosses,
                battleFled = battleFled,
                hp = hp,
                maxHp = maxHp,
                pendingBuffs = pendingBuffs ?? new string[0],
                lastGiftDay = lastGiftDay ?? new int[15],
                giftWeek = giftWeek ?? new int[15],
                giftWeekCount = giftWeekCount ?? new int[15],
                minutes = minutes,
                questDone = questDone ?? new string[0],
                penBeasts = penBeasts ?? new string[PenSlotCount],
                penFeedDay = penFeedDay,
                penFeedCount = penFeedCount,
                foodBuff = foodBuff ?? "",
                foodBuffUntil = foodBuffUntil,
                mineDay = mineDay,
                mineDepth = mineDepth,
                chests = new ChestData[0],
                nextChestId = nextChestId,
                aiJudgeDay = aiJudgeDay ?? new int[15],
                aiJudgeDelta = aiJudgeDelta ?? new int[15],
                aiJudgeCount = aiJudgeCount ?? new int[15]
            };
            var cds = new List<ChestData>();
            if (chests != null)
            {
                foreach (var c in chests)
                {
                    if (c == null) continue;
                    int cap = ChestManager.CapacityOf(c.id);
                    var cd = new ChestData { id = c.id, slots = new SlotData[cap] };
                    for (int i = 0; i < cap; i++)
                    {
                        var cs = c.slots != null && i < c.slots.Length ? c.slots[i] : null;
                        cd.slots[i] = new SlotData { id = cs != null ? cs.id : "", count = cs != null ? cs.count : 0 };
                    }
                    cds.Add(cd);
                }
            }
            d.chests = cds.ToArray();
            for (int i = 0; i < 16; i++)
            {
                var cs = chestSlots != null && i < chestSlots.Length ? chestSlots[i] : null;
                d.chestSlots[i] = new SlotData { id = cs != null ? cs.id : "", count = cs != null ? cs.count : 0 };
            }
            for (int i = 0; i < SlotCapacity; i++)
            {
                var s = slots != null && i < slots.Length ? slots[i] : null;
                d.slots[i] = new SlotData { id = s != null ? s.id : "", count = s != null ? s.count : 0 };
            }
            return d;
        }

        public void Apply(GameStateData data)
        {
            if (data == null) return;
            hasSeenIntro = data.hasSeenIntro;
            isRegistered = data.isRegistered;
            hasCompletedPrologue = data.hasCompletedPrologue;
            nickname = string.IsNullOrWhiteSpace(data.nickname) ? "拾遗" : data.nickname.Trim();
            gender = Mathf.Clamp(data.gender, 0, 1);
            skin = Mathf.Clamp(data.skin, 0, 2);
            hairStyle = Mathf.Clamp(data.hairStyle, 0, 3);
            hairColor = Mathf.Clamp(data.hairColor, 0, 7);
            outfitColor = Mathf.Clamp(data.outfitColor, 0, 7);
            saveVersion = data.saveVersion;
            coins = data.coins;
            energy = data.energy;
            maxEnergy = data.maxEnergy > 0 ? data.maxEnergy : 100;
            backpackSlots = data.backpackSlots;
            selectedSlot = data.selectedSlot;
            axeTier = data.axeTier;
            pickTier = data.pickTier;
            restCount = data.restCount;
            slots = data.slots;
            flags = data.flags ?? new string[0];
            curioStock = data.curioStock ?? new string[0];
            day = data.day;
            farmTiles = data.farmTiles ?? new FarmTileData[0];
            chestSlots = data.chestSlots ?? new SlotData[0];
            affinity = data.affinity ?? new int[0];
            lastTalkDay = data.lastTalkDay ?? new int[0];
            battleWins = data.battleWins;
            battleLosses = data.battleLosses;
            battleFled = data.battleFled;
            hp = data.hp;
            maxHp = data.maxHp;
            pendingBuffs = data.pendingBuffs ?? new string[0];
            lastGiftDay = data.lastGiftDay ?? new int[0];
            giftWeek = data.giftWeek ?? new int[0];
            giftWeekCount = data.giftWeekCount ?? new int[0];
            minutes = data.minutes;
            questDone = data.questDone ?? new string[0];
            penBeasts = data.penBeasts ?? new string[0];
            penFeedDay = data.penFeedDay;
            penFeedCount = data.penFeedCount;
            foodBuff = data.foodBuff ?? "";
            foodBuffUntil = data.foodBuffUntil;
            mineDay = data.mineDay;
            mineDepth = data.mineDepth > 0 ? data.mineDepth : 1;
            chests = data.chests ?? new ChestData[0];
            nextChestId = data.nextChestId;
            aiJudgeDay = data.aiJudgeDay ?? new int[0];
            aiJudgeDelta = data.aiJudgeDelta ?? new int[0];
            aiJudgeCount = data.aiJudgeCount ?? new int[0];
            EnsureDefaults();
            InventoryManager.RaiseChanged();
            Changed?.Invoke();
        }

        /// <summary>读取指定存档槽（标题页载入用）：切槽、清内存、读取并补齐默认值。</summary>
        public void LoadSlot(int slot)
        {
            slot = Mathf.Clamp(slot, 0, SaveSlots.SlotCount - 1);
            SaveSlots.CurrentSlot = slot;
            ResetFields();
            Load();
            EnsureDefaults();
            InventoryManager.RaiseChanged();
            Changed?.Invoke();
        }

        /// <summary>在指定存档槽开新档（标题页新建旅程用）：删掉旧文件、清内存、发放初始物品并立即保存。</summary>
        public void StartNewSlot(int slot)
        {
            slot = Mathf.Clamp(slot, 0, SaveSlots.SlotCount - 1);
            SaveSlots.CurrentSlot = slot;
            SaveSlots.DeleteSlot(slot);
            ResetFields();
            EnsureDefaults();
            Save();
            InventoryManager.RaiseChanged();
            Debug.Log("[山海经录] 已在存档槽 " + slot + " 新建旅程: " + SavePath);
        }

        [ContextMenu("删除存档并重置状态")]
        public void ResetProgress()
        {
            SaveSlots.DeleteSlot(SaveSlots.CurrentSlot);
            ResetFields();
            EnsureDefaults();
            InventoryManager.RaiseChanged();
            Changed?.Invoke();
            Debug.Log("[山海经录] 存档已删除，状态已重置。");
        }

        /// <summary>把内存中的状态字段清空为初始值（不读写文件）。</summary>
        void ResetFields()
        {
            hasSeenIntro = false;
            isRegistered = false;
            hasCompletedPrologue = false;
            nickname = "拾遗";
            gender = 0;
            skin = 0;
            hairStyle = 0;
            hairColor = 0;
            outfitColor = 0;
            saveVersion = 0;
            coins = 0;
            energy = 0;
            maxEnergy = 100;
            backpackSlots = 24;
            selectedSlot = 0;
            axeTier = 0;
            pickTier = 0;
            restCount = 0;
            slots = new SlotData[SlotCapacity];
            flags = new string[0];
            curioStock = new string[0];
            day = 1;
            farmTiles = new FarmTileData[0];
            chestSlots = new SlotData[0];
            affinity = new int[0];
            lastTalkDay = new int[0];
            battleWins = 0;
            battleLosses = 0;
            battleFled = 0;
            hp = 0;
            maxHp = 100;
            pendingBuffs = new string[0];
            lastGiftDay = new int[0];
            giftWeek = new int[0];
            giftWeekCount = new int[0];
            minutes = 360;
            questDone = new string[0];
            penBeasts = new string[0];
            penFeedDay = 0;
            penFeedCount = 0;
            foodBuff = "";
            foodBuffUntil = 0;
            mineDay = 0;
            mineDepth = 1;
            chests = new ChestData[0];
            nextChestId = 0;
            aiJudgeDay = new int[0];
            aiJudgeDelta = new int[0];
            aiJudgeCount = new int[0];
        }

        [ContextMenu("立即保存")]
        public void SaveMenu() => Save();

        [ContextMenu("发放一套初始物品")]
        public void GrantStarterKitMenu()
        {
            EnsureDefaults();
            if (string.IsNullOrEmpty(slots[0].id))
            {
                slots[0] = new SlotData { id = "TOOL_AXE", count = 1 };
                slots[1] = new SlotData { id = "TOOL_HOE", count = 1 };
                slots[2] = new SlotData { id = "TOOL_PICK", count = 1 };
                slots[3] = new SlotData { id = "TOOL_SCYTHE", count = 1 };
                slots[4] = new SlotData { id = "TOOL_CAN", count = 1 };
                slots[5] = new SlotData { id = "CONS_BREAD", count = 2 };
                slots[6] = new SlotData { id = "QST_HOME_KEY", count = 1 };
            }
            coins = 500;
            InventoryManager.RaiseChanged();
        }
    }
}
