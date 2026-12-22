using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Shanhai
{
    public enum NodeKind
    {
        Tree,       // 普通树（松 / 橡 / 白桦）
        Bamboo,     // 竹子（青竹 + 纤维）
        MiguTree,   // 迷谷树
        BigStump,   // 大木桩 / 倒木（一次性）
        Rock,       // 岩石
        BigRock,    // 大岩石（一次性）
        Weed,       // 杂草 / 蕨丛
        Forage      // 采集点（E 拾取）
    }

    [System.Serializable]
    public class NodeDrop
    {
        public string id;
        public int min = 1;
        public int max = 1;
        [Tooltip("掉落概率（1 = 必掉）。多种可能时逐一判定。")]
        public float chance = 1f;
    }

    /// <summary>
    /// 资源节点：树、竹、迷谷树、大木桩、岩石、大岩石、杂草、采集点。
    /// 直接挂在场景里的道具物体上（自身带 SpriteRenderer 与 Collider2D），可在 Inspector 里改耐久与掉落表。
    /// 采集点（Forage）由 MapController 的 E 键交互处理；其余节点由 ToolUseController 用工具敲击。
    /// </summary>
    public class ResourceNode : MonoBehaviour
    {
        static readonly List<ResourceNode> Active = new List<ResourceNode>();

        [Header("节点类型")]
        public NodeKind kind = NodeKind.Tree;
        [Tooltip("是否位于书内地图（青丘林 / 招摇村）：影响掉落替换（青檀木、青丘石、玄铁等）")]
        public bool inBook = false;
        [Tooltip("农田内的清理物：清掉后不再生")]
        public bool farmField = false;
        [Tooltip("普通树的树种：pine / oak / birch")]
        public string variant = "oak";

        [Header("耐久与再生")]
        public float hp = 4f;
        public float maxHp = 4f;
        [Tooltip("被采完后多少秒自动再生；0 = 只在归庐休息后再生。大木桩 / 大岩石 / 农田清理物永不再生。")]
        public float regrowSeconds = 300f;
        public bool harvested = false;

        [Header("掉落表（可用工具采完后结算）")]
        public List<NodeDrop> drops = new List<NodeDrop>();

        [Header("采集点（Forage）")]
        public string[] foragePool;
        [Tooltip("稀有物品概率（如狐祠的青丘狐毫笔 1%）")]
        public float rareChance;
        public string rareItem;

        [HideInInspector] public float respawnAt;

        // 古物池：青丘狐毫笔不在玉璞 / 大岩石池内（表 23 注）
        public static readonly string[] ArtifactPool =
        {
            "CURI_PAGE", "CURI_XUN", "CURI_DING", "CURI_JIA", "CURI_BI", "CURI_RUB", "CURI_CHESS",
            "CURI_DRUM", "CURI_BAMBOO", "CURI_ZONG", "CURI_PENDANT", "CURI_TALLY", "CURI_BONE",
            "CURI_BELL", "CURI_MIRROR"
        };

        SpriteRenderer sr;
        Collider2D col;

        void OnEnable()
        {
            if (!Active.Contains(this)) Active.Add(this);
        }

        void OnDisable()
        {
            Active.Remove(this);
        }

        // ------------------------------------------------------------ 类型属性
        public bool IsForage => kind == NodeKind.Forage;
        public bool NeedsTool => kind != NodeKind.Forage;
        public bool OneShot => farmField || kind == NodeKind.BigStump || kind == NodeKind.BigRock;

        public ToolKind RequiredTool
        {
            get
            {
                switch (kind)
                {
                    case NodeKind.Tree:
                    case NodeKind.Bamboo:
                    case NodeKind.MiguTree:
                    case NodeKind.BigStump: return ToolKind.Axe;
                    case NodeKind.Rock:
                    case NodeKind.BigRock: return ToolKind.Pick;
                    default: return ToolKind.Scythe;
                }
            }
        }

        public string RequiredToolId
        {
            get
            {
                switch (RequiredTool)
                {
                    case ToolKind.Axe: return "TOOL_AXE";
                    case ToolKind.Pick: return "TOOL_PICK";
                    default: return "TOOL_SCYTHE";
                }
            }
        }

        public string KindName
        {
            get
            {
                switch (kind)
                {
                    case NodeKind.Tree: return "树";
                    case NodeKind.Bamboo: return "竹子";
                    case NodeKind.MiguTree: return "迷谷树";
                    case NodeKind.BigStump: return variant == "log" ? "倒木" : "大木桩";
                    case NodeKind.Rock: return "岩石";
                    case NodeKind.BigRock: return "大岩石";
                    case NodeKind.Weed: return "杂草";
                    default: return "采集点";
                }
            }
        }

        // ------------------------------------------------------------ 默认配置
        /// <summary>按表 14 填入耐久、掉落与再生规则。烘焙时调用；之后可在 Inspector 里继续微调。</summary>
        public void ApplyDefaults()
        {
            drops = new List<NodeDrop>();
            float roll = 0.5f;
            switch (kind)
            {
                case NodeKind.Tree:
                    maxHp = hp = 4f;
                    regrowSeconds = 300f;
                    roll = Rnd(11);
                    if (inBook && roll < 0.4f) AddDrop("MAT_QINGTAN", 2, 4, 1f);
                    else AddDrop("MAT_WOOD", 2, 4, 1f);
                    AddDrop("MAT_SAP", 1, 1, 0.10f);
                    if (inBook && variant == "pine") AddDrop("MAT_SONGZHI", 1, 1, 0.15f);
                    break;
                case NodeKind.Bamboo:
                    maxHp = hp = 4f;
                    regrowSeconds = 300f;
                    AddDrop("MAT_BAMBOO", 2, 2, 1f);
                    AddDrop("MAT_FIBER", 1, 1, 1f);
                    break;
                case NodeKind.MiguTree:
                    maxHp = hp = 6f;
                    regrowSeconds = 0f;   // 只在休息后再生
                    AddDrop("MAT_MIGU_WOOD", 2, 2, 1f);
                    AddDrop("MAT_WOOD", 1, 1, 1f);
                    AddDrop("FRG_MIGU", 1, 1, 0.30f);
                    break;
                case NodeKind.BigStump:
                    maxHp = hp = 8f;
                    regrowSeconds = 0f;
                    AddDrop("MAT_HARDWOOD", 2, 2, 1f);
                    AddDrop("MAT_WOOD", 2, 2, 1f);
                    break;
                case NodeKind.Rock:
                    maxHp = hp = 3f;
                    regrowSeconds = 300f;
                    roll = Rnd(23);
                    if (inBook && roll < 0.4f) AddDrop("MAT_QINGQIU_STONE", 1, 3, 1f);
                    else AddDrop("MAT_STONE", 1, 3, 1f);
                    AddDrop("MIN_COPPER", 1, 1, inBook ? 0.40f : 0.15f);
                    AddDrop("MIN_COAL", 1, 1, 0.10f);
                    break;
                case NodeKind.BigRock:
                    maxHp = hp = 6f;
                    regrowSeconds = 0f;
                    AddDrop("MAT_STONE", 3, 5, 1f);
                    AddDrop("MIN_IRON", 1, 1, inBook ? 0.25f : 0.08f);
                    AddDrop("MIN_QUARTZ", 1, 1, 0.12f);
                    AddDrop("MIN_GOLD", 1, 1, 0.04f);
                    if (inBook)
                    {
                        AddDrop("MIN_WHITE_JADE", 1, 1, 0.04f);
                        AddDrop("MIN_GEODE", 1, 1, 0.12f);
                        AddDrop("MIN_FIVE_JADE", 1, 1, 0.005f);
                        AddDrop("@ARTIFACT", 1, 1, 0.008f);
                    }
                    else
                    {
                        AddDrop("MIN_GEODE", 1, 1, 0.08f);
                        AddDrop("MIN_AZURITE", 1, 1, 0.05f);
                        AddDrop("@ARTIFACT", 1, 1, 0.005f);
                    }
                    break;
                case NodeKind.Weed:
                    maxHp = hp = 1f;
                    regrowSeconds = 0f;   // 只在休息后再生
                    AddDrop("MAT_FIBER", 1, 2, 1f);
                    AddDrop("FRG_FERN", 1, 1, 0.06f);
                    AddDrop("FRG_MUSHROOM_B", 1, 1, 0.04f);
                    break;
                case NodeKind.Forage:
                    maxHp = hp = 1f;
                    regrowSeconds = 0f;
                    break;
            }
        }

        float Rnd(int salt)
        {
            var r = new System.Random(Mathf.RoundToInt(transform.position.x * 73f) * 31 + Mathf.RoundToInt(transform.position.y * 131f) + salt);
            return (float)r.NextDouble();
        }

        void AddDrop(string id, int min, int max, float chance)
        {
            drops.Add(new NodeDrop { id = id, min = min, max = max, chance = chance });
        }

        // ------------------------------------------------------------ 工具敲击
        /// <summary>
        /// 工具命中一次：扣耐久；耐久归零时结算掉落并直接入包。
        /// 返回 true 表示本次命中把节点采完了；bagFull = true 表示包满，节点停在 1 点耐久不消失。
        /// </summary>
        public bool Hit(int dmg, out bool bagFull, out List<SlotData> gained)
        {
            bagFull = false;
            gained = null;
            if (harvested || dmg <= 0) return false;
            hp -= dmg;
            if (hp > 0f)
            {
                PlayHitFeedback();
                return false;
            }

            var rolled = RollDrops();
            if (rolled.Count > 0 && !InventoryManager.TryAddMany(rolled))
            {
                hp = 1f;
                bagFull = true;
                PlayHitFeedback();
                return false;
            }
            gained = rolled;
            harvested = true;
            respawnAt = OneShot || regrowSeconds <= 0f ? 0f : Time.time + regrowSeconds;
            SetVisible(false);
            return true;
        }

        void PlayHitFeedback()
        {
            if (!isActiveAndEnabled) return;
            StartCoroutine(ShakeRoutine());
        }

        IEnumerator ShakeRoutine()
        {
            Vector3 basePos = transform.localPosition;
            if (col == null) col = GetComponent<Collider2D>();
            var box = col as BoxCollider2D;
            var circle = col as CircleCollider2D;
            Vector2 baseOff = box != null ? box.offset : (circle != null ? circle.offset : Vector2.zero);
            bool hasOffset = box != null || circle != null;
            float sx = Mathf.Max(0.0001f, Mathf.Abs(transform.localScale.x));
            float t = 0f;
            const float dur = 0.15f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float k = 1f - Mathf.Clamp01(t / dur);
                float off = Mathf.Sin(t * 90f) * 0.07f * k;
                transform.localPosition = basePos + new Vector3(off, 0f, 0f);
                // 只晃画面，碰撞箱留在原地，避免把贴着树的角色挤开
                if (hasOffset)
                {
                    Vector2 o = baseOff + new Vector2(-off / sx, 0f);
                    if (box != null) box.offset = o; else circle.offset = o;
                }
                yield return null;
            }
            transform.localPosition = basePos;
            if (hasOffset) { if (box != null) box.offset = baseOff; else circle.offset = baseOff; }
        }

        List<SlotData> RollDrops()
        {
            var res = new List<SlotData>();
            if (drops == null) return res;
            for (int i = 0; i < drops.Count; i++)
            {
                var d = drops[i];
                if (d == null || string.IsNullOrEmpty(d.id)) continue;
                if (d.chance < 1f && Random.value > Mathf.Clamp01(d.chance * FoodBuffService.GatherExtraMul)) continue;
                string id = d.id;
                if (id == "@ARTIFACT") id = ArtifactPool[Random.Range(0, ArtifactPool.Length)];
                int c = Random.Range(d.min, d.max + 1);
                if (c <= 0) continue;
                var found = res.Find(x => x.id == id);
                if (found != null) found.count += c;
                else res.Add(new SlotData { id = id, count = c });
            }
            return res;
        }

        // ------------------------------------------------------------ 采集点（Forage）
        public string RollForageItem()
        {
            if (!string.IsNullOrEmpty(rareItem) && rareChance > 0f && Random.value < Mathf.Clamp01(rareChance * FoodBuffService.GatherExtraMul)) return rareItem;
            if (foragePool != null && foragePool.Length > 0)
                return foragePool[Random.Range(0, foragePool.Length)];
            if (drops != null && drops.Count > 0) return drops[0].id;
            return null;
        }

        /// <summary>E 拾取采集点：返回拾取到的物品编号（包满 / 已采返回 null）。</summary>
        public string HarvestForage()
        {
            if (!IsForage || harvested) return null;
            string id = RollForageItem();
            if (string.IsNullOrEmpty(id)) return null;
            if (!InventoryManager.TryAdd(id, 1)) return null;
            harvested = true;
            respawnAt = 0f;
            SetVisible(false);
            return id;
        }

        // ------------------------------------------------------------ 显隐 / 再生
        public void SetVisible(bool visible)
        {
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            if (col == null) col = GetComponent<Collider2D>();
            if (sr != null) sr.enabled = visible;
            if (col != null) col.enabled = visible;
        }

        public void Respawn()
        {
            if (!harvested) return;
            harvested = false;
            respawnAt = 0f;
            hp = maxHp;
            SetVisible(true);
        }

        void Awake()
        {
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            if (col == null) col = GetComponent<Collider2D>();
            if (harvested) SetVisible(false);
        }

        /// <summary>每帧由 MapController 调用：处理 5 分钟自动再生。</summary>
        public static void Tick(float dt)
        {
            if (Active.Count == 0) return;
            float now = Time.time;
            for (int i = 0; i < Active.Count; i++)
            {
                var n = Active[i];
                if (n == null || !n.harvested) continue;
                if (n.OneShot || n.respawnAt <= 0f) continue;
                if (now >= n.respawnAt) n.Respawn();
            }
        }

        /// <summary>归庐休息后：所有非一次性节点（含采集点、迷谷树、杂草、大木桩以外）全部恢复。</summary>
        public static void RegrowAll()
        {
            for (int i = 0; i < Active.Count; i++)
            {
                var n = Active[i];
                if (n == null || !n.harvested || n.OneShot) continue;
                n.Respawn();
            }
        }
    }
}
