using System.Collections.Generic;
using UnityEngine;

namespace Shanhai
{
    /// <summary>五行：木 土 水 火 金，顺位相克 木→土→水→火→金→木。</summary>
    public enum WuXing { None = -1, Wood = 0, Earth = 1, Water = 2, Fire = 3, Metal = 4 }

    public static class WuXingUtil
    {
        public static readonly string[] Names = { "木", "土", "水", "火", "金" };
        public static readonly string[] Colors = { "#7BA05B", "#B08A5A", "#5E8EA8", "#C4654A", "#B8B4A8" };

        /// <summary>a 克 b：倍率 1.5；a 被 b 克：0.75；其余 1.0。</summary>
        public static float Factor(WuXing a, WuXing b)
        {
            if (a == WuXing.None || b == WuXing.None) return 1f;
            int ia = (int)a, ib = (int)b;
            if ((ia + 1) % 5 == ib) return 1.5f;   // 顺位下一格被克
            if ((ib + 1) % 5 == ia) return 0.75f;
            return 1f;
        }

        /// <summary>克制 e 的五行（即 e 的弱点）。</summary>
        public static WuXing CounterOf(WuXing e) => e == WuXing.None ? WuXing.None : (WuXing)(((int)e + 4) % 5);

        /// <summary>被 e 克制的五行（即 e 的抗性）。</summary>
        public static WuXing BeatenBy(WuXing e) => e == WuXing.None ? WuXing.None : (WuXing)(((int)e + 1) % 5);

        public static Color ColorOf(WuXing e)
        {
            if (e == WuXing.None) return Color.white;
            ColorUtility.TryParseHtmlString(Colors[(int)e], out var c);
            return c;
        }

        public static string Colored(WuXing e)
        {
            if (e == WuXing.None) return "无";
            int i = (int)e;
            return "<color=" + Colors[i] + ">" + Names[i] + "</color>";
        }
    }

    /// <summary>异兽一式（AI 用）。phase = 1 常驻；phase = 2 只在精英 HP 过半后解锁。</summary>
    public class BeastMove
    {
        public string name;
        public int dmg;                // 每段基础伤害
        public int hits = 1;           // 段数
        public string hitStatus;       // 命中玩家附带状态：poison / stun / atkdown / hitdown / burnP / charm
        public int healSelf;           // 自我回复
        public int selfDodgeTurns;     // 自身闪避（伏行闪避）
        public bool big;               // BOSS 怒气大招
        public int phase = 1;
        public string desc;

        public BeastMove(string name, int dmg, string hitStatus = null, int healSelf = 0, string desc = "",
            int hits = 1, int selfDodgeTurns = 0, int phase = 1, bool big = false)
        {
            this.name = name; this.dmg = dmg; this.hitStatus = hitStatus; this.healSelf = healSelf; this.desc = desc;
            this.hits = hits; this.selfDodgeTurns = selfDodgeTurns; this.phase = phase; this.big = big;
        }
    }

    public class BeastDrop
    {
        public string itemId;
        public int min = 1, max = 1;
        public float chance = 1f;
        public BeastDrop(string itemId, int min, int max, float chance = 1f)
        {
            this.itemId = itemId; this.min = min; this.max = max; this.chance = chance;
        }
    }

    /// <summary>异兽定义（全部取自《山海经·南山经》，山精 / 墨精为原设敌手）。</summary>
    public class BeastDef
    {
        public string key, name, mountain, quote, locText, dropsText, cardDesc;
        public WuXing element = WuXing.None;
        public int maxHp = 30;
        public bool repeatable = false;     // true = 收服后仍留在原地（BOSS）
        public bool boss = false;
        public bool elite = false;          // 精英：HP 过半后换招
        public bool mob = false;            // 矿洞小怪：不入《山海经录》图鉴、不录名、可反复遭遇
        public int pairCount = 1;           // 一次遭遇几只（灌灌成对）
        public int angerMax = 0;            // BOSS 怒气条上限（满怒放绝招）
        public int coinMin, coinMax;
        public BeastMove[] moves;
        public BeastDrop[] drops;
        public string[] lines;              // 战斗台词：开场 / 行动 / 倒下轮换
        // 实时小怪（矿洞）参数
        public float moveSpeed = 1.6f;
        public int touchDmg = 4;
        public float aggroRange = 4.2f;

        public string FlagKey => "beast_" + key;
        public bool Caught => InventoryManager.HasFlag(FlagKey);

        public BeastMove BigMove
        {
            get
            {
                if (moves == null) return null;
                foreach (var m in moves) if (m.big) return m;
                return moves.Length > 0 ? moves[moves.Length - 1] : null;
            }
        }
    }

    public enum CardType { Attack, Defense, Skill, Beast }
    public enum CardTarget { Self, Single, All }

    /// <summary>战斗招式定义：异兽助战技（每场每兽一次，耗灵力）与玩家「挥击」（每回合一次，不耗灵力）。</summary>
    public class CardDef
    {
        public string key, name, desc, beastKey;
        public CardType type = CardType.Beast;
        public CardTarget target = CardTarget.Single;
        public WuXing element = WuXing.None;
        public int cost = 2;           // 灵力消耗
        public int value;              // 攻击：每段伤害
        public int heal;               // 回复气血
        public int shield;             // 获得护盾
        public int hits = 1;           // 攻击段数
        public string fx;              // 命中附带（对敌）：burn / stun / poison / charm
        public string selfBuff;        // 自身增益：dodge 善走 / buhuo 不惑 / buwei 不畏 / bugu 不蛊 / atk 奋气(攻+2) / hitup 不迷
        public int selfBuffTurns = 2;
        public bool cleanse;           // 驱散己方负面状态
        public bool isBeast => type == CardType.Beast;

        public string TypeName
        {
            get
            {
                switch (type)
                {
                    case CardType.Attack: return "挥击";
                    case CardType.Defense: return "防御";
                    case CardType.Skill: return "术法";
                    case CardType.Beast: return "异兽助战";
                }
                return "招式";
            }
        }

        public string TargetName
        {
            get
            {
                if (target == CardTarget.All) return "横扫";
                if (target == CardTarget.Single) return "单体";
                return "";
            }
        }
    }

    public static class BeastService
    {
        public const int LingshiCap = 10;
        public const int LingshiRegen = 3;
        public const int LingshiStart = 4;
        public const int NormalAttackDamage = 4;

        // ------------------------------------------------------------ 异兽（9）
        public static readonly BeastDef[] All =
        {
            new BeastDef
            {
                key = "shixing", name = "狌狌", mountain = "招摇之山",
                quote = "有兽焉，其状如禺而白耳，伏行人走，其名曰狌狌，食之善走。",
                locText = "招摇村 · 麦田西缘（收服后消失）",
                dropsText = "狌狌果、铜钱 · 录名解锁助战「伏行扑击」",
                element = WuXing.Wood, maxHp = 30, coinMin = 20, coinMax = 34,
                cardDesc = "灵巧的白耳猿。收服后习得闪避之技。",
                moves = new[]
                {
                    new BeastMove("扑击", 6, null, 0, "近身扑打"),
                    new BeastMove("果掷", 4, null, 0, "掷出野果"),
                    new BeastMove("伏行闪避", 0, null, 0, "伏低身形，下次闪避提升", 1, 1),
                },
                drops = new[] { new BeastDrop("CONS_XINGXINGGUO", 1, 2) },
                lines = new[] { "吱吱！此路是我开！", "（白耳一抖，伏身蓄势）", "吱……算你厉害……" }
            },
            new BeastDef
            {
                key = "guanguan", name = "灌灌", mountain = "青丘之山",
                quote = "有鸟焉，其状如鸠，其音若呵，名曰灌灌，佩之不惑。",
                locText = "青丘林 · 古树空地（成对出没，收服后消失）",
                dropsText = "灌灌羽、铜钱 · 录名解锁助战「呵声夺魄」",
                element = WuXing.Metal, maxHp = 22, pairCount = 2, coinMin = 16, coinMax = 26,
                cardDesc = "啼声如人呵斥的怪鸠。收服后习得夺魄之音。",
                moves = new[]
                {
                    new BeastMove("啄击", 4, null, 0, "利喙连啄"),
                    new BeastMove("呵声", 2, "stun", 0, "呵声震人，令人眩晕一回合"),
                },
                drops = new[] { new BeastDrop("MAT_GUANYU", 1, 2) },
                lines = new[] { "呵！何方生人！", "呵——呵——！", "（振翅，啼声渐弱）" }
            },
            new BeastDef
            {
                key = "chiru", name = "赤鱬", mountain = "青丘之山 · 英水",
                quote = "英水出焉……其中多赤鱬，其状如鱼而人面，其音如鸳鸯，食之不疥。",
                locText = "青丘林清池 / 丽麂水泽（收服后消失）",
                dropsText = "赤鱬、铜钱 · 录名解锁助战「人面吟」",
                element = WuXing.Water, maxHp = 26, coinMin = 24, coinMax = 36,
                cardDesc = "人面鱼身的赤鱬，声如鸳鸯。收服后习得愈伤之吟。",
                moves = new[]
                {
                    new BeastMove("摆尾", 5, null, 0, "甩尾拍水"),
                    new BeastMove("水雾", 2, "hitdown", 0, "喷吐水雾，命中下降"),
                    new BeastMove("潜息", 0, null, 5, "潜入水底回气"),
                },
                drops = new[] { new BeastDrop("FSH_CHIRU", 1, 1) },
                lines = new[] { "呜……如鸳鸯相和。", "（摆尾拍起一片水花）", "（沉入水底，不再出声）" }
            },
            new BeastDef
            {
                key = "baiyuan", name = "白猿", mountain = "堂庭之山",
                quote = "又东三百里，曰堂庭之山，多棪木，多白猿，多水玉，多黄金。",
                locText = "堂庭山道（收服后消失）",
                dropsText = "水玉（石英）、铜钱 · 录名解锁助战「猿捷连击」",
                element = WuXing.Metal, maxHp = 38, elite = true, coinMin = 36, coinMax = 50,
                cardDesc = "堂庭群山里的白猿，臂长身捷。收服后习得连击之技。",
                moves = new[]
                {
                    new BeastMove("猿臂", 7, null, 0, "长臂横扫"),
                    new BeastMove("掷石", 5, null, 0, "抛下山石"),
                    new BeastMove("腾跃", 0, null, 6, "攀枝回气", 1, 0, 1),
                    new BeastMove("白猿怒臂", 9, null, 0, "怒而双臂连挥", 1, 0, 2),
                },
                drops = new[] { new BeastDrop("MIN_QUARTZ", 1, 2) },
                lines = new[] { "嗷——！", "山石可不管你是谁！", "（长臂垂下，喘着粗气）" }
            },
            new BeastDef
            {
                key = "lushu", name = "鹿蜀", mountain = "杻阳之山",
                quote = "有兽焉，其状如马而白首，其文如虎而赤尾，其音如谣，其名曰鹿蜀，佩之宜子孙。",
                locText = "堂庭山道深处（收服后消失）",
                dropsText = "鹿蜀鬃、金砂 · 录名解锁助战「谣音奋武」",
                element = WuXing.Fire, maxHp = 55, elite = true, coinMin = 55, coinMax = 80,
                cardDesc = "白首虎纹的鹿蜀，鸣声如歌。收服后习得奋武之歌。",
                moves = new[]
                {
                    new BeastMove("蹄踏", 8, null, 0, "扬蹄踏击"),
                    new BeastMove("谣音", 5, "atkdown", 0, "歌音扰心，攻击下降"),
                    new BeastMove("长嘶", 0, null, 8, "仰天长嘶回气", 1, 0, 1),
                    new BeastMove("赤尾连蹄", 5, null, 0, "赤尾扫过，连踢两记", 2, 0, 2),
                },
                drops = new[] { new BeastDrop("MAT_LUSHU_MANE", 1, 1), new BeastDrop("MIN_GOLD", 1, 1, 0.6f) },
                lines = new[] { "呦——呦——如歌如谣。", "蹄下风声，你可跟得上？", "（赤尾低垂，歌声渐止）" }
            },
            new BeastDef
            {
                key = "xuangui", name = "旋龟", mountain = "杻阳之山 · 怪水",
                quote = "怪水出焉……其中多玄龟，其状如龟而鸟首虺尾，其名曰旋龟，其音如判木，佩之不聋。",
                locText = "丽麂水泽（收服后消失）",
                dropsText = "旋龟甲、铜钱 · 录名解锁助战「玄甲不聋」",
                element = WuXing.Water, maxHp = 58, elite = true, coinMin = 50, coinMax = 72,
                cardDesc = "鸟首蛇尾的玄龟，声如劈木。收服后习得玄甲之守。",
                moves = new[]
                {
                    new BeastMove("咬喙", 7, null, 0, "鸟喙猛咬"),
                    new BeastMove("缩甲", 0, null, 8, "缩壳蓄势回气", 1, 0, 1),
                    new BeastMove("判木音", 4, "stun", 0, "劈木之声震耳，令人眩晕"),
                    new BeastMove("旋甲冲撞", 10, null, 0, "旋身甲撞", 1, 0, 2),
                },
                drops = new[] { new BeastDrop("MAT_XUANGUI_SHELL", 1, 1) },
                lines = new[] { "咔……咔……（如判木之声）", "缩甲！你奈我何？", "（缓缓沉入泽中）" }
            },
            new BeastDef
            {
                key = "shanjing", name = "山精", mountain = "山野",
                quote = "山有灵，木有魂。山精者，山之精气所结。",
                locText = "堂庭山道（收服后消失）",
                dropsText = "山精、铜钱 · 录名解锁助战「山骨嶙峋」",
                element = WuXing.Earth, maxHp = 45, elite = true, coinMin = 40, coinMax = 58,
                cardDesc = "山之精气凝成的石灵。收服后习得山骨之守。",
                moves = new[]
                {
                    new BeastMove("石拳", 8, null, 0, "挥石拳砸落"),
                    new BeastMove("荆棘", 4, "poison", 0, "荆棘缠身染毒"),
                    new BeastMove("崩石", 11, null, 0, "崩落山石", 1, 0, 2),
                },
                drops = new[] { new BeastDrop("MAT_SPIRIT", 1, 1) },
                lines = new[] { "山……在……看着你。", "石拳如山，落下便无回头！", "（山石化散，归于尘土）" }
            },
            new BeastDef
            {
                key = "mojing", name = "墨精", mountain = "书外之物",
                quote = "蚀影者，自墨中来。墨之所蚀，字迹无存。",
                locText = "青丘林 · 石圈遗迹（收服后消失）",
                dropsText = "墨精（墨核）、铜钱 · 录名解锁助战「墨箭蚀影」",
                element = WuXing.Water, maxHp = 50, elite = true, coinMin = 46, coinMax = 64,
                cardDesc = "序章里蚀去字迹的墨影。收服后习得墨箭之术。",
                moves = new[]
                {
                    new BeastMove("墨箭", 7, null, 0, "凝墨成箭射出"),
                    new BeastMove("蚀影", 4, "hitdown", 0, "墨影蚀目，视物不清"),
                    new BeastMove("墨雨", 6, "poison", 0, "泼墨成雨，沾之染毒", 1, 0, 2),
                },
                drops = new[] { new BeastDrop("MAT_INK_ESSENCE", 1, 1) },
                lines = new[] { "墨……能蚀去你的名字。", "（墨影翻涌，凝成箭矢）", "（墨迹散开，字迹重归纸上）" }
            },
            new BeastDef
            {
                key = "jiuweihu", name = "九尾狐", mountain = "青丘之山",
                quote = "有兽焉，其状如狐而九尾，其音如婴儿，能食人；食者不蛊。",
                locText = "青丘林 · 狐祠深处（BOSS · 收服后仍在，可反复切磋）",
                dropsText = "九尾狐灵尾、青丘狐毫笔（首次） · 录名解锁助战「青丘九尾」",
                element = WuXing.Fire, maxHp = 160, repeatable = true, boss = true, angerMax = 3, coinMin = 120, coinMax = 180,
                cardDesc = "青丘之主，九尾摇曳，其音如婴儿。收服后习得青丘九尾之大招。",
                moves = new[]
                {
                    new BeastMove("狐火", 11, "burnP", 0, "吐出幽幽狐火，灼烧"),
                    new BeastMove("九尾连击", 5, null, 0, "九尾连环抽打", 3),
                    new BeastMove("婴儿啼", 16, "charm", 0, "怒极而啼，闻者被魅惑", 1, 0, 1, true),
                    new BeastMove("狐影连舞", 5, null, 0, "狐影重重，连环扑击", 2, 0, 2),
                    new BeastMove("媚骨香", 6, "charm", 0, "异香惑心，闻者失神", 1, 0, 2),
                    new BeastMove("毒火", 7, "poison", 0, "狐火淬毒，沾之染毒", 1, 0, 2),
                    new BeastMove("九尾天狐", 14, "stun", 0, "九尾齐张，天狐降世——14 伤并眩晕", 1, 0, 3, true),
                },
                drops = new[] { new BeastDrop("MAT_FOX_TAIL", 1, 1), new BeastDrop("CURI_BRUSH", 1, 1, 0.5f) },
                lines = new[] { "呵呵……又来了一位想录我名字的人。", "九尾齐张，你可接得住？", "（狐火明明灭灭，似笑非笑）", "（九尾缓缓伏下）" }
            },
        };

        /// <summary>矿洞小怪（不入 9 兽图鉴，可反复遭遇；战胜得矿石与铜钱）。</summary>
        public static readonly BeastDef[] MineBeasts =
        {
            new BeastDef
            {
                key = "mine_slime", name = "矿泥史莱姆", mountain = "堂庭矿洞",
                quote = "矿道积水里凝出的泥团，白日也敢拦路。",
                locText = "堂庭矿洞 · 浅层", dropsText = "铜钱、石块、赤铜矿",
                element = WuXing.Water, maxHp = 26, repeatable = true, mob = true, coinMin = 12, coinMax = 22,
                moves = new[]
                {
                    new BeastMove("黏液拍击", 5, null, 0, "甩出一团黏稠矿泥"),
                    new BeastMove("酸液", 3, "poison", 0, "溅出带酸的泥浆"),
                },
                drops = new[] { new BeastDrop("MAT_STONE", 1, 2), new BeastDrop("MIN_COPPER", 1, 2, 0.6f) },
                lines = new[] { "咕叽……咕叽……", "（黏泥甩了一地）", "咕……（摊成一滩）" },
                moveSpeed = 1.25f, touchDmg = 3, aggroRange = 3.6f
            },
            new BeastDef
            {
                key = "mine_rat", name = "矿鼠", mountain = "堂庭矿洞",
                quote = "在废弃矿道里窜来窜去的灰毛小鼠，专偷矿工的干粮。",
                locText = "堂庭矿洞 · 浅层", dropsText = "铜钱、石块、赤铜矿",
                element = WuXing.Earth, maxHp = 14, repeatable = true, mob = true, coinMin = 8, coinMax = 14,
                moves = new[] { new BeastMove("啃咬", 3, null, 0, "扑上来咬一口") },
                drops = new[] { new BeastDrop("MAT_STONE", 1, 1), new BeastDrop("MIN_COPPER", 1, 1, 0.4f) },
                lines = new[] { "唧唧！", "（一溜烟窜了过来）", "唧……（缩回石缝）" },
                moveSpeed = 2.25f, touchDmg = 2, aggroRange = 4.6f
            },
            new BeastDef
            {
                key = "mine_spider", name = "矿蛛", mountain = "堂庭矿洞",
                quote = "伏在矿道暗处的灰背蜘蛛，毒牙上沾着矿尘。",
                locText = "堂庭矿洞 · 中层", dropsText = "铜钱、赤铜矿、玄铁矿",
                element = WuXing.Earth, maxHp = 20, repeatable = true, mob = true, coinMin = 14, coinMax = 24,
                moves = new[] { new BeastMove("毒牙", 5, "poison", 0, "毒牙咬击"), new BeastMove("吐丝", 3, null, 0, "弹出蛛丝") },
                drops = new[] { new BeastDrop("MIN_COPPER", 1, 2, 0.6f), new BeastDrop("MIN_IRON", 1, 1, 0.25f) },
                lines = new[] { "嘶——", "（蛛丝从暗处弹出）", "（八足蜷起，缩回矿道顶）" },
                moveSpeed = 1.7f, touchDmg = 4, aggroRange = 4.4f
            },
            new BeastDef
            {
                key = "mine_golem", name = "矿傀", mountain = "堂庭矿洞",
                quote = "矿脉灵气凝成的岩石傀儡，步子沉，拳头更沉。",
                locText = "堂庭矿洞 · 深层", dropsText = "铜钱、玄铁矿、石英",
                element = WuXing.Earth, maxHp = 44, repeatable = true, mob = true, coinMin = 32, coinMax = 48,
                moves = new[] { new BeastMove("岩拳", 9, null, 0, "沉重的岩石拳头"), new BeastMove("碎石崩落", 6, null, 0, "震落头顶碎石") },
                drops = new[] { new BeastDrop("MIN_IRON", 1, 2, 0.7f), new BeastDrop("MIN_QUARTZ", 1, 1, 0.4f) },
                lines = new[] { "轰……隆……", "（岩拳重重砸落）", "（矿傀碎成一地矿石）" },
                moveSpeed = 0.95f, touchDmg = 6, aggroRange = 3.8f
            },
            new BeastDef
            {
                key = "mine_bat", name = "石蝠", mountain = "堂庭矿洞",
                quote = "栖在矿洞穹顶的石翼小兽，闻声即扑。",
                locText = "堂庭矿洞 · 中层", dropsText = "铜钱、赤铜矿、玄铁矿",
                element = WuXing.Metal, maxHp = 22, repeatable = true, mob = true, coinMin = 14, coinMax = 24,
                moves = new[]
                {
                    new BeastMove("俯冲", 6, null, 0, "自穹顶直扑而下"),
                    new BeastMove("尖啸", 3, "hitdown", 0, "尖啸刺耳，令人目眩"),
                },
                drops = new[] { new BeastDrop("MIN_COPPER", 1, 2, 0.7f), new BeastDrop("MIN_IRON", 1, 1, 0.35f) },
                lines = new[] { "吱——！", "（自穹顶俯冲而下）", "（跌落在碎石堆里）" },
                moveSpeed = 2.0f, touchDmg = 3, aggroRange = 4.8f
            },
            new BeastDef
            {
                key = "mine_wisp", name = "矿灵", mountain = "堂庭矿洞",
                quote = "矿脉深处一点游走的灵火，见人则燃。",
                locText = "堂庭矿洞 · 深层", dropsText = "铜钱、玄铁矿、石英",
                element = WuXing.Fire, maxHp = 32, repeatable = true, mob = true, coinMin = 20, coinMax = 34,
                moves = new[]
                {
                    new BeastMove("矿火", 7, "burnP", 0, "喷出幽蓝矿火"),
                    new BeastMove("灵石砸落", 8, null, 0, "掷下灼热的矿石"),
                },
                drops = new[] { new BeastDrop("MIN_IRON", 1, 2, 0.6f), new BeastDrop("MIN_QUARTZ", 1, 1, 0.3f) },
                lines = new[] { "……（幽火一明一灭）", "（火星四溅）", "（灵火渐熄，只余一缕青烟）" },
                moveSpeed = 1.5f, touchDmg = 5, aggroRange = 4.2f
            },
            new BeastDef
            {
                key = "jiuweihu_echo", name = "九尾狐影", mountain = "青丘之山",
                quote = "九尾之一尾所化之影，替主拦路。",
                locText = "—", dropsText = "九尾狐灵尾（概率）",
                element = WuXing.Fire, maxHp = 18, repeatable = true, mob = true, coinMin = 0, coinMax = 0,
                moves = new[] { new BeastMove("影扑", 5, null, 0, "狐影扑咬") },
                drops = new[] { new BeastDrop("MAT_FOX_TAIL", 1, 1, 0.5f) },
                lines = new[] { "……（沉默地挡在路前）", "（狐影一闪，扑了上来）", "（影散如烟）" }
            },
        };

        /// <summary>图鉴里的 9 只异兽（不含矿洞小怪 / 狐影）。</summary>
        public static readonly BeastDef[] Story = All;

        public static int Total => All.Length;

        public static BeastDef Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            foreach (var b in All) if (b.key == key) return b;
            foreach (var b in MineBeasts) if (b.key == key) return b;
            return null;
        }

        public static bool IsMob(BeastDef def) => def != null && def.mob;

        public static int CaughtCount
        {
            get
            {
                int n = 0;
                foreach (var b in All) if (b.Caught) n++;
                return n;
            }
        }

        // ------------------------------------------------------------ 招式：九只异兽的助战技（战胜录名后可用，每场每兽限一次，耗灵力）
        public static readonly CardDef[] Cards =
        {
            // 异兽助战（首次战胜录名后解锁；只能使用已收服的异兽，未收服不可用）
            new CardDef { key="CARD_SHIXING", name="伏行扑击", type=CardType.Beast, target=CardTarget.Single, beastKey="shixing", element=WuXing.Wood, cost=2, value=7,
                selfBuff="dodge", selfBuffTurns=2,
                desc="伏行如猿：7 点伤害，自身获得善走 2 回合（闪避 +25%）。" },
            new CardDef { key="CARD_GUANGUAN", name="呵声夺魄", type=CardType.Beast, target=CardTarget.Single, beastKey="guanguan", element=WuXing.Metal, cost=2, value=4,
                fx="stun", selfBuff="buhuo", selfBuffTurns=2,
                desc="呵声震敌：4 点伤害并眩晕 1 回合；自身不惑 2 回合（命中 +30%、破闪）。" },
            new CardDef { key="CARD_CHIRU", name="人面吟", type=CardType.Beast, target=CardTarget.Self, beastKey="chiru", element=WuXing.Water, cost=2, heal=16,
                cleanse=true,
                desc="其音如鸳鸯：回复 16 点气血，并驱散自身中毒与灼烧。" },
            new CardDef { key="CARD_BAIYUAN", name="猿捷连击", type=CardType.Beast, target=CardTarget.Single, beastKey="baiyuan", element=WuXing.Metal, cost=3, value=4, hits=3,
                desc="白猿腾跃：造成 4 点伤害 × 3 段。" },
            new CardDef { key="CARD_LUSHU", name="谣音奋武", type=CardType.Beast, target=CardTarget.Self, beastKey="lushu", element=WuXing.Fire, cost=2,
                selfBuff="atk", selfBuffTurns=2,
                desc="其音如谣：自身攻击 +2（2 回合）。" },
            new CardDef { key="CARD_XUANGUI", name="玄甲不聋", type=CardType.Beast, target=CardTarget.Self, beastKey="xuangui", element=WuXing.Earth, cost=2, shield=12,
                selfBuff="buwei", selfBuffTurns=2,
                desc="佩之不聋：获得 12 点护盾，自身不畏 2 回合（免疫眩晕与魅惑）。" },
            new CardDef { key="CARD_SHANJING", name="山骨嶙峋", type=CardType.Beast, target=CardTarget.Self, beastKey="shanjing", element=WuXing.Earth, cost=2, shield=10,
                desc="化作山石：获得 10 点护盾。" },
            new CardDef { key="CARD_MOJING", name="墨箭蚀影", type=CardType.Beast, target=CardTarget.Single, beastKey="mojing", element=WuXing.Water, cost=2, value=9,
                fx="poison", desc="凝墨成箭：9 点伤害，令目标中毒 3 回合（每回合 -5% 体力）。" },
            new CardDef { key="CARD_JIUWEIHU", name="青丘九尾", type=CardType.Beast, target=CardTarget.All, beastKey="jiuweihu", element=WuXing.Fire, cost=3, value=12,
                fx="charm", selfBuff="bugu", selfBuffTurns=2,
                desc="魅惑系大招：横扫所有敌人 12 点伤害并魅惑 1 回合；自身不蛊 2 回合（免疫魅惑）。" },
        };

        /// <summary>不耗灵力的普通攻击「挥击」，每回合限一次。</summary>
        public static readonly CardDef NormalAttack = new CardDef
        {
            key = "ATK_BASIC", name = "挥击", type = CardType.Attack, target = CardTarget.Single, element = WuXing.None,
            cost = 0, value = NormalAttackDamage,
            desc = "不耗灵力，每回合限一次：造成 4 点伤害。"
        };

        /// <summary>经文特品（只能出售、送礼或食用，不能带进战斗当道具卡）。顺序即经文特品栏顺序。</summary>
        public static readonly string[] SpecialtyIds = { "FRG_ZHUYU", "FRG_MIGU", "MAT_YPEI", "MAT_CASSIA", "MAT_GUANYU" };

        /// <summary>经文特品食用后在「下一场战斗」生效的增益 id。</summary>
        public static readonly string[] PendingBuffIds = { "atk", "hitup", "ypei", "buhuo", "guard" };

        public static CardDef Card(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (key == NormalAttack.key) return NormalAttack;
            foreach (var c in Cards) if (c.key == key) return c;
            return null;
        }

        public static CardDef CardOfBeast(string beastKey)
        {
            foreach (var c in Cards) if (c.beastKey == beastKey) return c;
            return null;
        }

        /// <summary>经文引文（用于「山海经」页经文特品栏）。</summary>
        public static string QuoteOfItem(string itemId)
        {
            switch (itemId)
            {
                case "FRG_ZHUYU": return "食之不饥。";
                case "FRG_MIGU": return "佩之不迷。";
                case "MAT_YPEI": return "佩之无瘕疾。";
                case "MAT_CASSIA": return "招摇之山多桂。";
                case "MAT_GUANYU": return "佩之不惑。";
            }
            return "";
        }

        // ------------------------------------------------------------ 经文特品：食用效果（战斗外食用，下场战斗生效）
        public static bool IsSpecialty(string itemId) => !string.IsNullOrEmpty(itemId) && System.Array.IndexOf(SpecialtyIds, itemId) >= 0;

        /// <summary>特品食用后挂起的增益 id；祝余草为立即回复，返回空串。</summary>
        public static string SpecialtyBuffId(string itemId)
        {
            switch (itemId)
            {
                case "MAT_CASSIA": return "atk";
                case "FRG_MIGU": return "hitup";
                case "MAT_YPEI": return "ypei";
                case "MAT_GUANYU": return "buhuo";
                case "CONS_GUARD": return "guard";
            }
            return "";
        }

        public static bool IsPendingBuff(string id) => !string.IsNullOrEmpty(id) && System.Array.IndexOf(PendingBuffIds, id) >= 0;

        public static string SpecialtyBuffName(string buffId)
        {
            switch (buffId)
            {
                case "atk": return "奋气（攻击 +2，2 回合）";
                case "hitup": return "不迷（命中 +30%、可破闪避，2 回合）";
                case "ypei": return "育沛加护（开局驱散负面状态，护盾 +8）";
                case "buhuo": return "不惑（命中 +30%、可破闪避、免疫目盲，2 回合）";
                case "guard": return "护心（开局护盾 +12）";
            }
            return buffId;
        }

        /// <summary>特品的食用效果（山海经页详情 / 物品收藏用）。</summary>
        public static string SpecialtyEffectText(string itemId)
        {
            switch (itemId)
            {
                case "FRG_ZHUYU": return "立即回复 30 点气血与 30 点体力（不占战斗增益）。";
                case "FRG_MIGU": return "回复 20 点气血与体力；下一场战斗「不迷」：命中 +30%、可破闪避（2 回合）。";
                case "MAT_YPEI": return "下一场战斗开局驱散全部负面状态，并获得 8 点护盾。";
                case "MAT_CASSIA": return "下一场战斗「奋气」：攻击 +2（2 回合）。";
                case "MAT_GUANYU": return "下一场战斗「不惑」：命中 +30%、可破闪避、免疫目盲（2 回合）。";
                case "CONS_GUARD": return "下一场战斗开局获得 12 点护盾（不叠加）。";
            }
            return "";
        }

        public static string SpecialtyEffectShort(string itemId)
        {
            switch (itemId)
            {
                case "FRG_ZHUYU": return "立即回气血体力 30";
                case "FRG_MIGU": return "下场战斗：不迷";
                case "MAT_YPEI": return "下场战斗：开局护盾 +8";
                case "MAT_CASSIA": return "下场战斗：奋气";
                case "MAT_GUANYU": return "下场战斗：不惑";
                case "CONS_GUARD": return "下场战斗：开局护盾 +12";
            }
            return "";
        }
    }
}
