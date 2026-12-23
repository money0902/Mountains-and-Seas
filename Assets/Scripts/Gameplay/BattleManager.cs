using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Shanhai
{
    /// <summary>
    /// 异兽回合制战斗引擎（v0.4）：
    /// 玩家回合：灵力可召唤已收服的异兽助战（每只每场限一次，耗灵力）+「挥击」（每回合一次，不耗灵力）→ 结束回合
    /// → 敌方每回合攻击扣玩家「气血」→ 气血归零即败；气血归零前击败对手才算胜利，剩余气血带入下一场。
    /// 五行顺克 ×1.5、被克 ×0.75；护盾先吸收伤害；眩晕 / 魅惑跳过下一回合。
    /// 经文特品不在战斗中使用：战斗外食用 → 下一场战斗开局生效（同种刷新不叠加，战后清空）。
    /// </summary>
    public static class BattleManager
    {
        public enum Phase { Player, Enemy, Won, Lost, Fled }

        public class StatusInst
        {
            public string id;
            public int turns;
        }

        public class EnemyInst
        {
            public BeastDef def;
            public string name;
            public int hp, maxHp;
            public int anger;
            public int moveIdx;
            public int dodge;          // 伏行闪避：闪避率 %
            public int dodgeTurns;
            public int phase = 1;      // 九尾狐：1 / 2 / 3 阶段
            public int exhaust;        // 力竭：剩余无法行动的回合（放完怒气大招后）
            public int lineIdx = 1;    // 战斗台词轮换（0 为开场白）
            public BeastMove intent;
            public readonly List<StatusInst> fx = new List<StatusInst>();
            public bool Alive => hp > 0;
        }

        public class RewardLine
        {
            public string itemId, name;
            public int count;
            public bool lost;          // 行囊已满未能放入
        }

        public class State
        {
            public readonly List<EnemyInst> enemies = new List<EnemyInst>();
            public int target;
            public Phase phase = Phase.Player;
            public int playerHp, playerHpMax;          // 气血
            public int shield;
            public readonly List<StatusInst> playerFx = new List<StatusInst>();
            public int turn, lingshi;
            public readonly List<string> beastsUsed = new List<string>();   // 本场已助战的异兽 key
            public bool normalAttackUsed;              // 本回合是否已挥击
            public readonly List<string> log = new List<string>();

            public bool firstCatch, newSkillUnlocked;
            public string newSkillKey;
            public int coinsGained;
            public readonly List<RewardLine> rewards = new List<RewardLine>();

            public EnemyInst First => enemies[0];
            public BeastDef Def => enemies.Count > 0 ? enemies[0].def : null;
            public bool BeastUsed(string key) => beastsUsed != null && beastsUsed.Contains(key);
        }

        public static State Cur { get; private set; }

        // ------------------------------------------------------------ 状态名
        public static string StatusName(string id)
        {
            switch (id)
            {
                case "poison": return "中毒";
                case "burnP": return "灼烧";
                case "stun": return "眩晕";
                case "charm": return "魅惑";
                case "atkup": return "奋气";
                case "atkdown": return "气散";
                case "hitup": return "不迷";
                case "buhuo": return "不惑";
                case "hitdown": return "目盲";
                case "dodge": return "善走";
                case "buwei": return "不畏";
                case "bugu": return "不蛊";
            }
            return id;
        }

        public static string FxSummary(List<StatusInst> fx)
        {
            if (fx == null || fx.Count == 0) return "";
            var sb = new StringBuilder();
            foreach (var s in fx)
            {
                if (sb.Length > 0) sb.Append("　");
                sb.Append(StatusName(s.id)).Append("·").Append(s.turns);
            }
            return sb.ToString();
        }

        // ------------------------------------------------------------ 开始
        public static State Begin(string beastKey)
        {
            var def = BeastService.Get(beastKey);
            return def != null ? Begin(def) : null;
        }

        public static State Begin(BeastDef def)
        {
            var st = new State();
            st.playerHpMax = PlayerStats.MaxHp;
            st.playerHp = Mathf.Clamp(PlayerStats.Hp, 1, st.playerHpMax);

            int n = Mathf.Max(1, def.pairCount);
            for (int i = 0; i < n; i++)
            {
                var e = new EnemyInst
                {
                    def = def,
                    maxHp = def.maxHp,
                    hp = def.maxHp,
                    name = n > 1 ? def.name + "·" + (i == 0 ? "其一" : "其二") : def.name,
                };
                e.intent = PickIntent(e);
                st.enemies.Add(e);
            }
            st.turn = 1;
            st.lingshi = BeastService.LingshiStart;
            Cur = st;

            string names = n > 1 ? def.name + " ×" + n : def.name;
            AddLog(st, names + "拦在了面前！（" + WuXingUtil.Colored(def.element)
                + " · 弱" + WuXingUtil.Names[(int)WuXingUtil.CounterOf(def.element)] + "）");
            AddLog(st, "当前难度：" + GameSettings.BattleDifficultyName + (GameSettings.IsEasy ? "（异兽伤害降低、落败不扣铜钱）" : "（原版规则）") + "。");
            if (def.lines != null && def.lines.Length > 0)
                AddLog(st, "<color=#E8C060>" + def.name + "：「" + def.lines[0] + "」</color>");
            if (def.elite) AddLog(st, def.name + "是精英异兽：体力过半后会换招。");
            if (def.key == "jiuweihu")
                AddLog(st, def.name + "三阶段：体力 67% 与 34% 时蜕变，怒满将放出「九尾天狐」；残血时会分出狐影。");
            else if (def.boss) AddLog(st, def.name + "怒意深沉：怒气满时将放出「" + def.BigMove.name + "」！");

            // 特品增益：开战时一次性结算并清空（无论胜负，下一场需重新食用）
            var pending = PlayerStats.PendingBuffs;
            if (pending != null && pending.Length > 0)
            {
                var buffs = (string[])pending.Clone();
                PlayerStats.ClearPendingBuffs();
                foreach (var id in buffs) ApplyPendingBuff(st, id);
                GameStateManager.EnsureInstance().Save();
            }

            AddLog(st, "—— 第 1 回合 · 灵力 " + st.lingshi + " ——");
            return st;
        }

        static void ApplyPendingBuff(State st, string id)
        {
            switch (id)
            {
                case "atk":
                    AddFx(st.playerFx, "atkup", 2);
                    AddLog(st, "<color=#F2D48E>特品·桂枝</color>生效：奋气——攻击 +2（2 回合）。");
                    break;
                case "hitup":
                    AddFx(st.playerFx, "hitup", 2);
                    AddLog(st, "<color=#F2D48E>特品·迷谷枝</color>生效：不迷——命中 +30%、可破闪避（2 回合）。");
                    break;
                case "ypei":
                    st.shield += 8;
                    CleansePlayer(st);
                    AddLog(st, "<color=#F2D48E>特品·育沛</color>生效：驱散负面状态，获得 8 点护盾（共 " + st.shield + "）。");
                    break;
                case "buhuo":
                    AddFx(st.playerFx, "buhuo", 2);
                    AddLog(st, "<color=#F2D48E>特品·灌灌羽</color>生效：不惑——命中 +30%、可破闪避、不受目盲（2 回合）。");
                    break;
                case "guard":
                    st.shield += 12;
                    AddLog(st, "<color=#F2D48E>赤铜护心镜</color>生效：护心——开局获得 12 点护盾（共 " + st.shield + "）。");
                    break;
            }
        }

        public static void Clear() { Cur = null; }

        // ------------------------------------------------------------ 状态工具
        static bool HasFx(List<StatusInst> fx, string id)
        {
            for (int i = 0; i < fx.Count; i++) if (fx[i].id == id) return true;
            return false;
        }

        static void AddFx(List<StatusInst> fx, string id, int turns)
        {
            foreach (var s in fx)
                if (s.id == id) { s.turns = Mathf.Max(s.turns, turns); return; }
            fx.Add(new StatusInst { id = id, turns = turns });
        }

        static int AtkMod(State st)
        {
            int m = 0;
            foreach (var s in st.playerFx)
            {
                if (s.id == "atkup") m += 2;
                else if (s.id == "atkdown") m -= 2;
            }
            return m;
        }

        static int DodgeOf(State st)
        {
            int d = 0;
            foreach (var s in st.playerFx) if (s.id == "dodge") d += 25;
            return d;
        }

        static int CleansePlayer(State st)
        {
            int n = 0;
            for (int i = st.playerFx.Count - 1; i >= 0; i--)
            {
                string id = st.playerFx[i].id;
                if (id == "poison" || id == "burnP" || id == "atkdown" || id == "hitdown" || id == "stun" || id == "charm")
                {
                    st.playerFx.RemoveAt(i);
                    n++;
                }
            }
            return n;
        }

        static bool IsNegative(string id)
        {
            return id == "poison" || id == "burnP" || id == "atkdown" || id == "hitdown" || id == "stun" || id == "charm";
        }

        // ------------------------------------------------------------ 意图
        public static int AngerMaxOf(EnemyInst e)
        {
            if (e == null || e.def == null) return 0;
            return e.def.angerMax;
        }

        /// <summary>当前阶段可用的大招（九尾狐一阶段「婴儿啼」、三阶段「九尾天狐」）。</summary>
        public static BeastMove BigMoveOf(EnemyInst e)
        {
            if (e == null || e.def == null || e.def.moves == null) return null;
            BeastMove best = null;
            foreach (var m in e.def.moves)
            {
                if (!m.big) continue;
                if (m.phase > e.phase) continue;
                if (best == null || m.phase >= best.phase) best = m;
            }
            return best ?? e.def.BigMove;
        }

        public static string BigNameOf(EnemyInst e)
        {
            var bm = BigMoveOf(e);
            return bm != null ? bm.name : "绝招";
        }

        static int PhaseFor(EnemyInst e)
        {
            var def = e.def;
            if (def.key == "jiuweihu")
            {
                if (e.maxHp <= 0) return 1;
                float pct = e.hp * 100f / e.maxHp;
                if (pct <= 34f) return 3;
                if (pct <= 67f) return 2;
                return 1;
            }
            if (def.elite && e.hp * 2 <= e.maxHp) return 2;
            return 1;
        }

        /// <summary>体力跌破阶段线（九尾狐 67% / 34%）时切换阶段、换招并插入过场。</summary>
        static void CheckPhase(State st, EnemyInst e)
        {
            if (e == null || !e.Alive || e.def == null) return;
            if (e.def.key != "jiuweihu") return;
            int np = PhaseFor(e);
            if (np <= e.phase) return;
            e.phase = np;
            if (np == 2)
            {
                e.moveIdx = 0;
                AddLog(st, "<color=#E06A5A>九尾狐气息陡变！墨气与狐火缠作一团——「……你竟能把我逼到这一步。」</color>");
                AddLog(st, "九尾狐进入第二阶段：每回合自回 2 点体力，招式附带中毒与魅惑。");
            }
            else if (np == 3)
            {
                e.moveIdx = 0;
                e.anger = 0;
                AddLog(st, "<color=#E06A5A>九尾齐张，赤霞漫过狐祠——「青丘之主，岂容凡人录名！」</color>");
                AddLog(st, "九尾狐进入第三阶段：怒气条启用，满怒将放出「九尾天狐」（14 伤并眩晕），随后力竭一回合。");
                bool hasEcho = false;
                foreach (var o in st.enemies) if (o.Alive && o.def != null && o.def.key == "jiuweihu_echo") { hasEcho = true; break; }
                if (!hasEcho && st.enemies.Count < 2)
                {
                    var echoDef = BeastService.Get("jiuweihu_echo");
                    if (echoDef != null)
                    {
                        var echo = new EnemyInst { def = echoDef, maxHp = echoDef.maxHp, hp = echoDef.maxHp, name = echoDef.name };
                        echo.intent = PickIntent(echo);
                        st.enemies.Add(echo);
                        AddLog(st, "<color=#E8C060>九尾狐长嚎一声，一道狐影自墨气中分出身来！</color>");
                    }
                }
            }
            e.intent = PickIntent(e);
        }

        static BeastMove PickIntent(EnemyInst e)
        {
            var def = e.def;
            if (def.boss && def.angerMax > 0 && e.anger >= def.angerMax)
            {
                var big = BigMoveOf(e);
                if (big != null) return big;
            }
            bool low = def.elite && e.hp * 2 <= e.maxHp;
            int curPhase = def.key == "jiuweihu" ? e.phase : 1;
            var pool = new List<BeastMove>();
            foreach (var m in def.moves)
            {
                if (m.big) continue;
                if (def.key == "jiuweihu")
                {
                    if (m.phase == 1 && curPhase == 2) continue;   // 二阶段起换成新招
                    if (m.phase == 2 && curPhase < 2) continue;
                    if (m.phase > curPhase) continue;
                }
                else
                {
                    if (m.phase == 2 && !low) continue;
                }
                pool.Add(m);
            }
            if (pool.Count == 0) return def.moves[0];
            var mv = pool[e.moveIdx % pool.Count];
            e.moveIdx++;
            return mv;
        }

        // ------------------------------------------------------------ 玩家行动：异兽助战 / 挥击
        public static EnemyInst TargetOf(State st)
        {
            if (st.target >= 0 && st.target < st.enemies.Count && st.enemies[st.target].Alive) return st.enemies[st.target];
            for (int i = 0; i < st.enemies.Count; i++)
                if (st.enemies[i].Alive) { st.target = i; return st.enemies[i]; }
            return null;
        }

        public static void SelectTarget(int index)
        {
            var st = Cur;
            if (st == null) return;
            if (index >= 0 && index < st.enemies.Count && st.enemies[index].Alive) st.target = index;
        }

        static bool AnyAlive(State st)
        {
            foreach (var e in st.enemies) if (e.Alive) return true;
            return false;
        }

        /// <summary>该异兽当前能否助战（已收服、本场未用过、灵力足够）。</summary>
        public static bool CanUseBeast(string beastKey, out string reason)
        {
            reason = null;
            var st = Cur;
            if (st == null || st.phase != Phase.Player) { reason = "现在不能助战。"; return false; }
            var def = BeastService.Get(beastKey);
            if (def == null) { reason = "没有这只异兽。"; return false; }
            if (!def.Caught) { reason = "尚未收服「" + def.name + "」，无法助战。"; return false; }
            var card = BeastService.CardOfBeast(beastKey);
            if (card == null) { reason = def.name + "还未能助战。"; return false; }
            if (st.BeastUsed(beastKey)) { reason = "「" + def.name + "」本场已经助战过了（每场限一次）。"; return false; }
            if (card.cost > st.lingshi) { reason = "灵力不足（需要 " + card.cost + "，剩余 " + st.lingshi + "）。"; return false; }
            return true;
        }

        /// <summary>召唤已收服的异兽助战：耗灵力，每场每只限一次。</summary>
        public static bool UseBeast(string beastKey, out string reason)
        {
            if (!CanUseBeast(beastKey, out reason)) return false;
            var st = Cur;
            var def = BeastService.Get(beastKey);
            var card = BeastService.CardOfBeast(beastKey);
            st.lingshi -= card.cost;
            st.beastsUsed.Add(beastKey);
            ResolveCard(st, card, "异兽「" + def.name + "」·「" + card.name + "」");
            if (!AnyAlive(st)) Win(st);
            else TargetOf(st);
            return true;
        }

        /// <summary>当前我方攻击加成（奋气/气散）下「挥击」的实际伤害，供界面显示。</summary>
        public static int NormalAttackDamageNow
        {
            get
            {
                int v = BeastService.NormalAttackDamage;
                if (Cur != null) v += AtkMod(Cur);
                return Mathf.Max(1, v);
            }
        }

        public static bool CanNormalAttack(out string reason)
        {
            reason = null;
            var st = Cur;
            if (st == null || st.phase != Phase.Player) { reason = "现在不能出手。"; return false; }
            if (st.normalAttackUsed) { reason = "本回合已经挥击过了（每回合限一次）。"; return false; }
            return true;
        }

        /// <summary>自带普通攻击「挥击」：不耗灵力，每回合一次，造成 4 点伤害。</summary>
        public static bool NormalAttack(out string reason)
        {
            if (!CanNormalAttack(out reason)) return false;
            var st = Cur;
            st.normalAttackUsed = true;
            ResolveCard(st, BeastService.NormalAttack, "挥击");
            if (!AnyAlive(st)) Win(st);
            else TargetOf(st);
            return true;
        }

        static void ResolveCard(State st, CardDef card, string who)
        {
            if (card.heal > 0)
            {
                int before = st.playerHp;
                st.playerHp = Mathf.Min(st.playerHpMax, st.playerHp + card.heal);
                AddLog(st, who + "：回复 " + (st.playerHp - before) + " 点气血（" + st.playerHp + "/" + st.playerHpMax + "）。");
            }
            if (card.shield > 0)
            {
                st.shield += card.shield;
                AddLog(st, who + "：获得 " + card.shield + " 点护盾（共 " + st.shield + "）。");
            }
            if (card.cleanse)
            {
                int n = CleansePlayer(st);
                if (n > 0) AddLog(st, who + "：驱散了 " + n + " 个负面状态。");
            }
            if (!string.IsNullOrEmpty(card.selfBuff))
                ApplySelfBuff(st, card.selfBuff, card.selfBuffTurns, who);

            bool attack = (card.type == CardType.Attack || card.type == CardType.Beast) && card.value > 0 && card.target != CardTarget.Self;
            if (!attack) return;

            var targets = new List<EnemyInst>();
            if (card.target == CardTarget.All)
            {
                foreach (var e in st.enemies) if (e.Alive) targets.Add(e);
            }
            else
            {
                var t = TargetOf(st);
                if (t != null) targets.Add(t);
            }
            foreach (var e in targets) AttackEnemy(st, e, card, who);
        }

        static void ApplySelfBuff(State st, string buff, int turns, string who)
        {
            switch (buff)
            {
                case "dodge":
                    AddFx(st.playerFx, "dodge", turns);
                    AddLog(st, who + "：善走加身——闪避 +25%（" + turns + " 回合）。");
                    break;
                case "buhuo":
                    AddFx(st.playerFx, "buhuo", turns);
                    AddLog(st, who + "：不惑——命中 +30%、可破闪避、不受目盲（" + turns + " 回合）。");
                    break;
                case "hitup":
                    AddFx(st.playerFx, "hitup", turns);
                    AddLog(st, who + "：不迷——命中 +30%、可破闪避（" + turns + " 回合）。");
                    break;
                case "buwei":
                    AddFx(st.playerFx, "buwei", turns);
                    AddLog(st, who + "：不畏——免疫眩晕与魅惑（" + turns + " 回合）。");
                    break;
                case "bugu":
                    AddFx(st.playerFx, "bugu", turns);
                    AddLog(st, who + "：不蛊——免疫魅惑（" + turns + " 回合）。");
                    break;
                case "atk":
                    AddFx(st.playerFx, "atkup", turns);
                    AddLog(st, who + "：奋气——攻击 +2（" + turns + " 回合）。");
                    break;
            }
        }

        public static int HitBonus(List<StatusInst> fx)
        {
            int m = 0;
            bool good = false;
            foreach (var s in fx)
            {
                if (s.id == "hitup" || s.id == "buhuo") good = true;
                else if (s.id == "hitdown") m -= 30;
            }
            if (good) m += 30;
            if (m < 0 && HasFx(fx, "buhuo")) m = 0;
            return m;
        }

        static bool RollHit(State st, EnemyInst e)
        {
            int hitBonus = HitBonus(st.playerFx);
            int chance = 100 + hitBonus;
            if (e.dodge > 0 && hitBonus < 30) chance -= e.dodge;
            chance = Mathf.Clamp(chance, 15, 100);
            return Random.Range(0, 100) < chance;
        }

        static void AttackEnemy(State st, EnemyInst e, CardDef card, string who)
        {
            if (!e.Alive) return;
            int hits = Mathf.Max(1, card.hits);
            int atk = AtkMod(st);
            float f = WuXingUtil.Factor(card.element, e.def.element);
            int total = 0, landed = 0, missed = 0;

            for (int i = 0; i < hits && e.Alive; i++)
            {
                if (!RollHit(st, e)) { missed++; continue; }
                int raw = Mathf.Max(1, card.value + atk);
                int dmg = Mathf.Max(1, Mathf.RoundToInt(raw * f));
                e.hp = Mathf.Max(0, e.hp - dmg);
                total += dmg;
                landed++;
            }

            var sb = new StringBuilder();
            sb.Append(who).Append("→").Append(e.name).Append("：");
            if (landed == 0)
            {
                sb.Append("被闪开了，未命中。");
            }
            else
            {
                sb.Append("造成 <color=#F2D48E>").Append(total).Append("</color> 点伤害");
                if (hits > 1) sb.Append("（").Append(landed).Append(" 段命中").Append(missed > 0 ? "，" + missed + " 段落空" : "").Append("）");
                if (f > 1.01f) sb.Append("　<color=#E8C060>五行克制 ×1.5</color>");
                else if (f < 0.99f) sb.Append("　<color=#9A9A9A>被克 ×0.75</color>");
                sb.Append("（").Append(e.name).Append(" 体力 ").Append(e.hp).Append("/").Append(e.maxHp).Append("）");
            }
            AddLog(st, sb.ToString());

            if (e.hp <= 0)
            {
                AddLog(st, "<color=#E8C060>" + e.name + "倒下了！</color>");
                SayLine(st, e, true);
                return;
            }
            CheckPhase(st, e);
            if (landed > 0 && !string.IsNullOrEmpty(card.fx))
            {
                switch (card.fx)
                {
                    case "stun":
                        AddFx(e.fx, "stun", 1);
                        AddLog(st, e.name + "被震得眩晕，将错过下一次行动。");
                        break;
                    case "charm":
                        AddFx(e.fx, "charm", 1);
                        AddLog(st, e.name + "被魅惑了，神思恍惚。");
                        break;
                    case "poison":
                        AddFx(e.fx, "poison", 3);
                        AddLog(st, e.name + "中毒了（3 回合，每回合 -5% 体力）。");
                        break;
                    case "burn":
                        AddFx(e.fx, "burn", 2);
                        AddLog(st, e.name + "被点燃了（2 回合）。");
                        break;
                }
            }
        }

        // ------------------------------------------------------------ 回合流转
        public static void EndTurn()
        {
            var st = Cur;
            if (st == null || st.phase != Phase.Player) return;
            RunEnemyTurn(st);
            if (st.phase != Phase.Player) return;
            NextRound(st);
        }

        static void NextRound(State st)
        {
            st.turn++;
            st.lingshi = Mathf.Min(BeastService.LingshiCap, st.lingshi + BeastService.LingshiRegen);
            st.normalAttackUsed = false;

            var ctrl = st.playerFx.Find(x => x.id == "stun" || x.id == "charm");
            if (ctrl != null)
            {
                st.playerFx.Remove(ctrl);
                AddLog(st, ctrl.id == "charm"
                    ? "你被魅惑，神思不属，错过了这一回合……"
                    : "你被震得眩晕，错过了这一回合……");
                RunEnemyTurn(st);
                if (st.phase != Phase.Player) return;
                NextRound(st);
                return;
            }
            AddLog(st, "—— 第 " + st.turn + " 回合 · 灵力 " + st.lingshi + " ——");
        }

        static void RunEnemyTurn(State st)
        {
            st.phase = Phase.Enemy;

            foreach (var e in st.enemies)
            {
                if (!e.Alive) continue;
                EnemyAct(st, e);
                if (st.playerHp <= 0) { Lose(st); return; }
            }

            // 敌方持续伤害结算
            foreach (var e in st.enemies)
            {
                if (!e.Alive) continue;
                TickEnemyDots(st, e);
            }
            if (!AnyAlive(st)) { Win(st); return; }

            // 玩家持续伤害结算
            if (TickPlayerDots(st)) { Lose(st); return; }

            // 回合衰减：增益 / 减益 -1 回合
            DecayPlayerFx(st);
            foreach (var e in st.enemies)
            {
                if (e.dodgeTurns <= 0) continue;
                e.dodgeTurns--;
                if (e.dodgeTurns == 0 && e.dodge > 0)
                {
                    e.dodge = 0;
                    AddLog(st, e.name + "的「伏行闪避」失效了。");
                }
            }
            st.phase = Phase.Player;
        }

        static void EnemyAct(State st, EnemyInst e)
        {
            var def = e.def;
            var mv = e.intent ?? PickIntent(e);

            var ctrl = e.fx.Find(x => x.id == "stun" || x.id == "charm");
            if (ctrl != null)
            {
                e.fx.Remove(ctrl);
                AddLog(st, e.name + (ctrl.id == "charm" ? "被魅惑，呆立原地，无法行动。" : "眩晕未醒，错过了行动。"));
                e.intent = PickIntent(e);
                return;
            }

            if (e.exhaust > 0)
            {
                e.exhaust--;
                AddLog(st, e.name + "力竭未复，喘息一回合。");
                e.intent = PickIntent(e);
                return;
            }

            SayLine(st, e);

            if (mv.healSelf > 0)
            {
                int before = e.hp;
                e.hp = Mathf.Min(e.maxHp, e.hp + mv.healSelf);
                AddLog(st, e.name + "使出「" + mv.name + "」，回复 " + (e.hp - before) + " 点体力。");
            }
            if (mv.selfDodgeTurns > 0)
            {
                e.dodge = 40;
                e.dodgeTurns = mv.selfDodgeTurns;
                AddLog(st, e.name + "使出「" + mv.name + "」，伏低身形，闪避提升（" + mv.selfDodgeTurns + " 回合）。");
            }
            if (mv.dmg > 0)
            {
                int hits = Mathf.Max(1, mv.hits);
                int dodge = DodgeOf(st);
                int total = 0, landed = 0, dodged = 0;
                for (int i = 0; i < hits && st.playerHp > 0; i++)
                {
                    if (dodge > 0 && Random.Range(0, 100) < dodge) { dodged++; continue; }
                    int dmg = Mathf.Max(1, Mathf.RoundToInt(mv.dmg * GameSettings.EnemyDamageMul));
                    if (st.shield > 0)
                    {
                        int absorbed = Mathf.Min(st.shield, dmg);
                        st.shield -= absorbed;
                        dmg -= absorbed;
                    }
                    if (dmg > 0)
                    {
                        st.playerHp = Mathf.Max(0, st.playerHp - dmg);
                        total += dmg;
                    }
                    landed++;
                }

                string head = e.name + "使出「" + mv.name + "」" + (hits > 1 ? "（" + hits + " 段）" : "") + "：";
                if (landed == 0 && dodged > 0) AddLog(st, head + "你侧身避开，毫发无伤。");
                else if (landed == 0) AddLog(st, head + "护盾尽数挡下。");
                else
                {
                    var sb = new StringBuilder(head);
                    sb.Append("你受到 <color=#E06A5A>").Append(total).Append("</color> 点伤害");
                    if (dodged > 0) sb.Append("（善走闪开 ").Append(dodged).Append(" 段）");
                    sb.Append("，气血 ").Append(st.playerHp).Append("/").Append(st.playerHpMax).Append("。");
                    AddLog(st, sb.ToString());
                }

                if (st.playerHp > 0 && landed > 0 && !string.IsNullOrEmpty(mv.hitStatus))
                    ApplyPlayerStatus(st, mv.hitStatus);
            }

            if (def.boss && def.angerMax > 0)
            {
                if (mv.big)
                {
                    e.anger = 0;
                    AddLog(st, e.name + "的怒气宣泄一空。");
                    if (def.key == "jiuweihu" && mv.phase >= 3)
                    {
                        e.exhaust = 1;
                        AddLog(st, e.name + "放出「" + mv.name + "」后力竭，下一回合无法行动！");
                    }
                }
                else
                {
                    e.anger = Mathf.Min(def.angerMax, e.anger + 1);
                    if (e.anger >= def.angerMax)
                    {
                        var bm = BigMoveOf(e);
                        if (bm != null) AddLog(st, "<color=#E06A5A>" + e.name + "怒气已满，下一招将是「" + bm.name + "」！</color>");
                    }
                }
            }
            // 九尾狐二阶段：每回合自回 2 点体力
            if (def.key == "jiuweihu" && e.phase == 2 && e.Alive && e.hp > 0 && e.hp < e.maxHp)
            {
                int before = e.hp;
                e.hp = Mathf.Min(e.maxHp, e.hp + 2);
                if (e.hp > before) AddLog(st, e.name + "在墨气中回气，回复 " + (e.hp - before) + " 点体力。");
            }
            e.intent = PickIntent(e);
        }

        static void ApplyPlayerStatus(State st, string id)
        {
            switch (id)
            {
                case "poison":
                    AddFx(st.playerFx, "poison", 3);
                    AddLog(st, "你中毒了（3 回合，每回合 -5% 气血）。");
                    break;
                case "burnP":
                    AddFx(st.playerFx, "burnP", 2);
                    AddLog(st, "狐火燎身，你被灼烧了（2 回合，每回合 -6 气血）。");
                    break;
                case "stun":
                    if (HasFx(st.playerFx, "buwei")) { AddLog(st, "不畏：震音不入你心，眩晕无效。"); break; }
                    AddFx(st.playerFx, "stun", 1);
                    AddLog(st, "你被震得眩晕，下回合无法行动！");
                    break;
                case "charm":
                    if (HasFx(st.playerFx, "buwei") || HasFx(st.playerFx, "bugu")) { AddLog(st, "不蛊：魅惑不入你心，婴儿啼无效。"); break; }
                    AddFx(st.playerFx, "charm", 1);
                    AddLog(st, "你被婴儿啼魅惑，下回合无法行动！");
                    break;
                case "atkdown":
                    AddFx(st.playerFx, "atkdown", 3);
                    AddLog(st, "歌音扰心，你攻击 -2（3 回合）。");
                    break;
                case "hitdown":
                    if (HasFx(st.playerFx, "buhuo")) { AddLog(st, "不惑：目盲无效。"); break; }
                    AddFx(st.playerFx, "hitdown", 3);
                    AddLog(st, "视物不清，你命中 -30%（3 回合）。");
                    break;
            }
        }

        static void TickEnemyDots(State st, EnemyInst e)
        {
            for (int i = e.fx.Count - 1; i >= 0; i--)
            {
                var s = e.fx[i];
                if (s.id != "poison" && s.id != "burn") continue;
                if (!e.Alive) break;
                int dmg = s.id == "poison" ? Mathf.Max(1, Mathf.RoundToInt(e.maxHp * 0.05f)) : 6;
                e.hp = Mathf.Max(0, e.hp - dmg);
                AddLog(st, e.name + "受「" + StatusName(s.id) + "」折磨，损失 " + dmg + " 点体力。");
                s.turns--;
                if (s.turns <= 0)
                {
                    e.fx.RemoveAt(i);
                    AddLog(st, e.name + "的「" + StatusName(s.id) + "」消退了。");
                }
                if (e.hp <= 0)
                {
                    AddLog(st, "<color=#E8C060>" + e.name + "倒下了！</color>");
                    SayLine(st, e, true);
                    break;
                }
                CheckPhase(st, e);
            }
        }

        /// <summary>结算玩家持续伤害；返回 true 表示玩家气血耗尽倒下。</summary>
        static bool TickPlayerDots(State st)
        {
            for (int i = st.playerFx.Count - 1; i >= 0; i--)
            {
                var s = st.playerFx[i];
                if (s.id != "poison" && s.id != "burnP") continue;
                int dmg = s.id == "poison" ? Mathf.Max(1, Mathf.RoundToInt(st.playerHpMax * 0.05f)) : 6;
                dmg = Mathf.Max(1, Mathf.RoundToInt(dmg * GameSettings.EnemyDamageMul));
                st.playerHp = Mathf.Max(0, st.playerHp - dmg);
                AddLog(st, "你受「" + StatusName(s.id) + "」折磨，损失 " + dmg + " 点气血（" + st.playerHp + "/" + st.playerHpMax + "）。");
                s.turns--;
                if (s.turns <= 0)
                {
                    st.playerFx.RemoveAt(i);
                    AddLog(st, "你的「" + StatusName(s.id) + "」消退了。");
                }
                if (st.playerHp <= 0) return true;
            }
            return false;
        }

        static void DecayPlayerFx(State st)
        {
            for (int i = st.playerFx.Count - 1; i >= 0; i--)
            {
                var s = st.playerFx[i];
                if (IsNegative(s.id)) continue;     // 负面状态在 DOT / 控制消费时自行倒计时
                s.turns--;
                if (s.turns <= 0)
                {
                    st.playerFx.RemoveAt(i);
                    AddLog(st, "「" + StatusName(s.id) + "」效果消退。");
                }
            }
        }

        // ------------------------------------------------------------ 逃跑
        /// <summary>逃跑：基础 70%，精英 50%，BOSS 35%。失败则敌方立刻行动一次。</summary>
        public static bool TryFlee()
        {
            var st = Cur;
            if (st == null || st.phase != Phase.Player) return false;
            float chance = 0.7f;
            foreach (var e in st.enemies)
            {
                if (!e.Alive) continue;
                if (e.def.boss) chance = Mathf.Min(chance, 0.35f);
                else if (e.def.elite) chance = Mathf.Min(chance, 0.5f);
            }
            if (Random.value < chance)
            {
                st.phase = Phase.Fled;
                GameStateManager.EnsureInstance().battleFled++;
                AddLog(st, "你抽身退走，脱出了战斗。");
                return true;
            }
            AddLog(st, "退路被挡住了！趁你慌乱，对方抢先进攻——");
            RunEnemyTurn(st);
            if (st.phase == Phase.Player) NextRound(st);
            return false;
        }

        // ------------------------------------------------------------ 胜负
        static void Win(State st)
        {
            if (st.phase == Phase.Won) return;
            st.phase = Phase.Won;
            var def = st.Def;
            var gs = GameStateManager.EnsureInstance();

            bool first = !def.mob && !def.Caught;
            if (!def.mob)
            {
                InventoryManager.SetFlag(def.FlagKey);
                st.firstCatch = first;
            }

            if (def.mob)
            {
                AddLog(st, "你击退了" + def.name + "。");
            }
            else if (first)
            {
                var card = BeastService.CardOfBeast(def.key);
                if (card != null)
                {
                    st.newSkillUnlocked = true;
                    st.newSkillKey = card.key;
                }
                AddLog(st, "<color=#E8C060>山海经录 · " + def.name + "之名已录！可在战斗中作为异兽助战。</color>");
            }
            else
            {
                AddLog(st, "你再次战胜了" + def.name + "。");
            }

            int n = st.enemies.Count;
            foreach (var e in st.enemies)
            {
                if (e.def.drops == null) continue;
                foreach (var d in e.def.drops)
                {
                    if (d.chance < 1f && Random.value > d.chance) continue;
                    int cnt = Random.Range(d.min, d.max + 1);
                    if (cnt <= 0) continue;
                    var idef = ItemDatabase.Find(d.itemId);
                    string nm = idef != null ? ItemDatabase.DisplayName(idef) : d.itemId;
                    bool ok = InventoryManager.TryAdd(d.itemId, cnt);
                    var line = st.rewards.Find(r => r.itemId == d.itemId);
                    if (line != null)
                    {
                        if (ok) line.count += cnt;
                        line.lost |= !ok;
                    }
                    else
                    {
                        st.rewards.Add(new RewardLine { itemId = d.itemId, name = nm, count = ok ? cnt : 0, lost = !ok });
                    }
                }
            }

            int coins = Random.Range(def.coinMin, def.coinMax + 1) * n;
            if (coins > 0)
            {
                PlayerStats.AddCoins(coins);
                st.coinsGained = coins;
            }
            // 胜利只结算「气血」：剩余气血带入下一场战斗（带伤下场）
            PlayerStats.Hp = Mathf.Clamp(st.playerHp, 1, st.playerHpMax);
            gs.battleWins++;
            AddLog(st, "战斗胜利！气血保留 " + PlayerStats.Hp + "/" + st.playerHpMax + "。");
        }

        static void Lose(State st)
        {
            if (st.phase == Phase.Lost) return;
            st.phase = Phase.Lost;
            GameStateManager.EnsureInstance().battleLosses++;
            int remain = Mathf.Max(10, Mathf.FloorToInt(st.playerHpMax * (GameSettings.IsEasy ? 0.5f : 0.3f)));
            st.playerHp = 0;
            PlayerStats.Hp = remain;
            AddLog(st, "你眼前一黑，倒了下去……醒来时气血只剩 " + remain + "/" + st.playerHpMax + "。");
        }

        static void SayLine(State st, EnemyInst e, bool death = false)
        {
            var lines = e != null && e.def != null ? e.def.lines : null;
            if (lines == null || lines.Length == 0) return;
            string line;
            if (death) line = lines[lines.Length - 1];
            else
            {
                int span = Mathf.Max(1, lines.Length - 1);
                int idx = e.lineIdx % span;
                line = lines[idx];
                e.lineIdx = (idx + 1) % span;
            }
            if (!string.IsNullOrEmpty(line))
                AddLog(st, "<color=#E8C060>" + e.name + "：「" + line + "」</color>");
        }

        public static void AddLog(State st, string line)
        {
            if (st == null) return;
            st.log.Add(line);
            while (st.log.Count > 80) st.log.RemoveAt(0);
        }
    }
}
