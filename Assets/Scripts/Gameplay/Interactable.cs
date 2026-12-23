using System.Collections.Generic;
using UnityEngine;

namespace Shanhai
{
    public enum InteractKind
    {
        Dialogue,   // 公告栏 / 街坊闲聊 / 长椅 / 老水井等：底部提示条显示一段文字
        DoorRoom,   // 店门 / 归庐大门：进入同场景房间（RoomDef）
        Shop,       // 店铺柜台：打开商店面板
        Rest,       // 归庐床铺：休息（黑屏 0.8 秒，气血与体力回满，进入下一天，刷新节点与回流柜）
        BookDesk,   // 归庐书桌：翻开《山海经录》→ 前往招摇村
        Chat,       // 村民：按 F 聊天（npcIndex 对应 15 位村民之一）；手持礼物右键可送礼
        Battle,     // 异兽：进入回合战斗（异兽助战 + 挥击；beastKey 对应 BeastService 定义）
        Fishing,    // B1 钓鱼点：arg = 水域标签（farm / forest / lili），title = 钓点名
        Kitchen,    // B2 灶台：打开做菜面板
        BeastPen,   // B4 异兽栏：打开归庐养异兽面板
        QuestBoard, // A4 公告栏：查看每日委托
        Festival,   // E2 祭典：临川街心小广场，祭典当天出现
        MineEntrance, // B3 堂庭矿洞入口
        MineLadder, // 矿洞内：下一层
        MineExit,   // 矿洞内：离开矿洞
        MineElevator, // 矿洞内：矿洞电梯（直达已解锁的电梯层）
        MineChest,  // 矿洞内：宝箱（arg = 层数，每日 1 次）
        Anchor,     // 驿站锚点引路人：arg = 当前地图 mapId，打开锚点传送面板
        DoorErrand, // 归庐门口小竹篮：查看今日门口小托付
        ErrandDrop  // 村民住宅门口的托付竹篮：arg = 住宅 houseId
    }

    /// <summary>
    /// 场景交互点：玩家靠近后屏幕底部出现提示，按 F（或空格）触发。
    /// 烘焙进场景，可在 Inspector 里改提示文字、半径、标题与内容。
    /// </summary>
    public class Interactable : MonoBehaviour
    {
        static readonly List<Interactable> All = new List<Interactable>();

        [Header("交互")]
        public InteractKind kind = InteractKind.Dialogue;
        [Tooltip("底部提示文字，例如「推门进入 · 归庐」")]
        public string prompt = "查看";
        [Tooltip("可触发的距离（世界单位）")]
        public float radius = 1.9f;

        [Header("Dialogue 用")]
        public string title = "";
        [TextArea(2, 4)]
        public string text = "";

        [Header("DoorRoom / Shop 用")]
        public RoomDef room;
        public string shopId = "";

        [Header("Chat 用")]
        [Tooltip("村民编号 0–14（对应 VillagerService / 像素小人 npc1–npc15）")]
        public int npcIndex = 0;

        [Header("Battle 用")]
        [Tooltip("异兽编号（BeastService.All 的 key，如 shixing / jiuweihu）")]
        public string beastKey = "";

        [Header("Fishing 等用")]
        [Tooltip("附加参数：钓鱼点传水域标签 farm / forest / lili")]
        public string arg = "";

        [Header("Rest 用")]
        public string restTitle = "归庐 · 休息";
        public string restToast = "一觉醒来，气血与体力已回满。";

        [Header("BookDesk 用")]
        [Tooltip("首次交互赠送的物品（录师手札）")]
        public string grantItem = "";
        public string grantItem2 = "";
        [Tooltip("首次赠送标记（写入 flags，只赠一次）")]
        public string grantFlag = "";
        public string targetScene = "Village";
        public string targetSpawnId = "FromHome";
        public string caption = "翻开了《山海经录》…";

        void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
        }

        void OnDisable()
        {
            All.Remove(this);
        }

        public bool Available
        {
            get
            {
                if (!isActiveAndEnabled) return false;
                if (kind == InteractKind.DoorRoom && room == null) return false;
                // 已收服且不再刷新的异兽（非 BOSS）：交互点随兽一同失效
                if (kind == InteractKind.Battle && !string.IsNullOrEmpty(beastKey))
                {
                    var def = BeastService.Get(beastKey);
                    if (def != null && def.Caught && !def.repeatable) return false;
                }
                if (kind == InteractKind.Festival && FestivalService.Today == null) return false;
                if (kind == InteractKind.MineLadder && MineManager.CurrentDepth >= MineManager.MaxDepth) return false;
                if (kind == InteractKind.MineElevator && MineManager.CurrentDepth <= 1 && MineManager.HighestElevator() <= 0) return false;
                if (kind == InteractKind.MineChest)
                {
                    int d;
                    if (!int.TryParse(arg, out d)) return false;
                    var s = GameStateManager.Instance;
                    int day = s != null ? s.day : 1;
                    if (InventoryManager.HasFlag(MineManager.ChestFlag(d, day))) return false;
                }
                return true;
            }
        }

        // C2 村民行程：记录烘焙站位（运行时使用，不存盘）
        [HideInInspector] public bool schedHasBase;
        [HideInInspector] public Vector3 schedBasePos;
        [HideInInspector] public string schedBasePrompt;
        [HideInInspector] public string schedBaseTitle;
        [HideInInspector] public string schedBaseText;

        /// <summary>在玩家附近找一个最合适的交互点（距离近、且在面向一侧的优先）。</summary>
        public static Interactable FindNearest(Vector2 pos, Vector2 facing)
        {
            Interactable best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < All.Count; i++)
            {
                var it = All[i];
                if (it == null || !it.Available) continue;
                Vector2 d = (Vector2)it.transform.position - pos;
                float dist = d.magnitude;
                if (dist > it.radius) continue;
                float dot = dist > 0.05f ? Vector2.Dot(d / dist, facing) : 1f;
                float score = dist - dot * 0.4f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = it;
                }
            }
            return best;
        }

        /// <summary>找身边可送礼的村民（仅 Chat 交互点；面朝要求较宽松，贴得很近时不看朝向）。</summary>
        public static Interactable FindNearestChat(Vector2 pos, Vector2 facing)
        {
            Interactable best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < All.Count; i++)
            {
                var it = All[i];
                if (it == null || !it.Available || it.kind != InteractKind.Chat) continue;
                Vector2 d = (Vector2)it.transform.position - pos;
                float dist = d.magnitude;
                if (dist > it.radius) continue;
                if (dist > 1.0f)
                {
                    float dot = dist > 0.05f ? Vector2.Dot(d / dist, facing) : 1f;
                    if (dot < -0.25f) continue;
                }
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = it;
                }
            }
            return best;
        }

        public void Trigger(MapController map)
        {
            if (map == null) return;
            switch (kind)
            {
                case InteractKind.Dialogue:
                    map.ShowNotice(title, text);
                    break;
                case InteractKind.DoorRoom:
                    map.EnterRoom(room);
                    break;
                case InteractKind.Shop:
                    map.OpenShop(shopId);
                    break;
                case InteractKind.Rest:
                    map.RequestRest(restToast);
                    break;
                case InteractKind.Chat:
                    map.OpenChat(npcIndex);
                    break;
                case InteractKind.Battle:
                    map.OpenBattle(beastKey);
                    break;
                case InteractKind.Fishing:
                    map.StartFishing(arg, title);
                    break;
                case InteractKind.Kitchen:
                    map.OpenKitchen();
                    break;
                case InteractKind.BeastPen:
                    map.OpenBeastPen();
                    break;
                case InteractKind.QuestBoard:
                    map.OpenQuestBoard();
                    break;
                case InteractKind.Festival:
                    map.OpenFestival();
                    break;
                case InteractKind.Anchor:
                    map.OpenAnchor(arg);
                    break;
                case InteractKind.DoorErrand:
                    VillageLifeService.ShowErrandBasket(map);
                    break;
                case InteractKind.ErrandDrop:
                    VillageLifeService.TryDeliver(map, arg);
                    break;
                case InteractKind.MineEntrance:
                    map.EnterMine(1);
                    break;
                case InteractKind.MineLadder:
                    map.MineDescend();
                    break;
                case InteractKind.MineExit:
                    map.ExitMine();
                    break;
                case InteractKind.MineElevator:
                    map.MineUseElevator();
                    break;
                case InteractKind.MineChest:
                    {
                        int d;
                        if (int.TryParse(arg, out d)) map.MineOpenChest(d);
                    }
                    break;
                case InteractKind.BookDesk:
                    if (!string.IsNullOrEmpty(grantFlag) && !InventoryManager.HasFlag(grantFlag))
                    {
                        InventoryManager.SetFlag(grantFlag);
                        if (!string.IsNullOrEmpty(grantItem) && InventoryManager.TryAdd(grantItem, 1))
                            map.hud.ToastItem(grantItem, 1);
                        if (!string.IsNullOrEmpty(grantItem2) && InventoryManager.TryAdd(grantItem2, 1))
                            map.hud.ToastItem(grantItem2, 1);
                    }
                    map.RequestTransitionTo(targetScene, targetSpawnId, caption, 0.8f);
                    break;
            }
        }
    }
}
