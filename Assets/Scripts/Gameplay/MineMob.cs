using System.Collections.Generic;
using UnityEngine;

namespace Shanhai
{
    /// <summary>
    /// 矿洞实时小怪：不再进入回合制卡牌战斗。
    /// 玩家靠近会被发现并追击，贴身时撞你扣气血；手持武器按 F / 空格 / 左键挥击造成武器伤害。
    /// 击退、闪白、飘伤害字，倒下后掉落铜钱与 def.drops 里的物品。
    /// </summary>
    public class MineMob : MonoBehaviour
    {
        public string key = "";
        public BeastDef def;
        public int depth = 1;
        public int hp, maxHp;

        static readonly Dictionary<string, Color> Tints = new Dictionary<string, Color>
        {
            { "mine_slime", new Color(0.48f, 0.76f, 0.56f) },
            { "mine_bat", new Color(0.62f, 0.56f, 0.70f) },
            { "mine_wisp", new Color(0.96f, 0.72f, 0.42f) },
            { "mine_rat", new Color(0.78f, 0.66f, 0.52f) },
            { "mine_spider", new Color(0.44f, 0.48f, 0.62f) },
            { "mine_golem", new Color(0.62f, 0.56f, 0.48f) },
        };

        static readonly Dictionary<string, string> SpriteAlias = new Dictionary<string, string>
        {
            { "mine_rat", "shixing" },
            { "mine_spider", "mojing" },
            { "mine_golem", "shanjing" },
        };

        // 全场共用的玩家受伤保护（避免多只小怪同帧叠伤把玩家秒了）
        static float lastPlayerHurt = -10f;

        SpriteRenderer sr, hpFill;
        Transform spriteT;
        Color baseColor = Color.white;
        Vector2 home;
        float speed = 1.6f;
        float aggroRange = 4.2f;
        float nextAttack;
        float flashUntil;
        float knockUntil;
        Vector2 knockVel;
        bool alerted;
        int lineIdx = 1;
        float nextLine;
        float bobSeed;

        public bool Alive => hp > 0;

        public void Init(string mobKey, int roomDepth, Vector2 pos)
        {
            key = mobKey;
            def = BeastService.Get(mobKey);
            depth = roomDepth;
            home = pos;
            if (def == null)
            {
                def = new BeastDef { key = key, name = key, maxHp = 16, touchDmg = 3, coinMin = 6, coinMax = 12 };
            }
            int scale = Mathf.Max(0, depth - 1);
            maxHp = Mathf.Max(1, Mathf.RoundToInt(def.maxHp * (1f + Mathf.Min(scale, 10) * 0.05f)));
            hp = maxHp;
            speed = Mathf.Max(0.6f, def.moveSpeed);
            aggroRange = Mathf.Max(2.2f, def.aggroRange);
            bobSeed = Random.value * 6.28f;

            var t = transform;
            t.position = new Vector3(pos.x, pos.y, 0f);
            t.localScale = Vector3.one * 0.95f;

            var spriteGo = new GameObject("Sprite");
            spriteGo.transform.SetParent(t, false);
            spriteT = spriteGo.transform;
            sr = spriteGo.AddComponent<SpriteRenderer>();
            sr.sprite = LoadSprite(key);
            sr.sortingOrder = Mathf.RoundToInt(-pos.y * 100f) + 1;
            Color tint;
            if (!Tints.TryGetValue(key, out tint)) tint = Color.white;
            baseColor = tint;
            sr.color = tint;

            // 小血条（受伤后显示）
            var barGo = new GameObject("HpBar");
            barGo.transform.SetParent(t, false);
            barGo.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            barGo.transform.localScale = new Vector3(0.9f / 0.95f, 0.14f / 0.95f, 1f);
            var bgSr = barGo.AddComponent<SpriteRenderer>();
            bgSr.sprite = PixelArt.Hud("bar_bg");
            bgSr.color = new Color(0.12f, 0.10f, 0.10f, 0.85f);
            bgSr.sortingOrder = 5900;
            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(barGo.transform, false);
            fillGo.transform.localPosition = new Vector3(0f, 0f, 0f);
            hpFill = fillGo.AddComponent<SpriteRenderer>();
            hpFill.sprite = PixelArt.Hud("bar_fill");
            hpFill.color = new Color(0.86f, 0.36f, 0.30f, 1f);
            hpFill.sortingOrder = 5901;
            barGo.SetActive(false);
        }

        static Sprite LoadSprite(string k)
        {
            string alias;
            string resKey = SpriteAlias.TryGetValue(k, out alias) ? alias : k;
            var sp = Resources.Load<Sprite>("Art/Beasts/" + resKey);
            if (sp == null) sp = PixelArt.Prop("rock");
            return sp;
        }

        void Update()
        {
            var map = MapController.Instance;
            if (map == null || map.InputBlocked) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            float elapsed = Time.time;
            if (elapsed < flashUntil && sr != null)
            {
                bool on = ((int)(elapsed * 24f) & 1) == 0;
                sr.color = on ? Color.white : baseColor;
            }

            // 击退位移
            if (elapsed < knockUntil)
            {
                transform.position += (Vector3)(knockVel * dt);
                knockVel = Vector2.Lerp(knockVel, Vector2.zero, 10f * dt);
                ClampRoom();
                return;
            }

            // 待机 / 追击
            bobSeed += dt * 4f;
            if (spriteT != null)
                spriteT.localPosition = new Vector3(0f, Mathf.Sin(bobSeed) * 0.04f, 0f);

            var player = map.player;
            if (player == null) return;
            Vector2 me = transform.position;
            Vector2 pp = player.transform.position;
            Vector2 d = pp - me;
            float dist = d.magnitude;
            if (dist <= aggroRange)
            {
                if (!alerted)
                {
                    alerted = true;
                    SayLine();
                }
                if (dist > 0.82f)
                {
                    Vector2 dir = d / Mathf.Max(0.01f, dist);
                    Vector2 next = me + dir * speed * dt;
                    next = ClampToRoom(next);
                    transform.position = new Vector3(next.x, next.y, 0f);
                    if (sr != null) sr.flipX = dir.x < 0f;
                }
                if (sr != null) sr.sortingOrder = Mathf.RoundToInt(-transform.position.y * 100f) + 1;

                if (dist < 1.05f && elapsed >= nextAttack && elapsed - lastPlayerHurt > 0.75f)
                {
                    nextAttack = elapsed + 1.35f;
                    lastPlayerHurt = elapsed;
                    AttackPlayer(map, pp);
                }
            }
            else
            {
                alerted = false;
                // 缓慢游荡回巢附近
                if (Vector2.Distance(me, home) > 0.4f)
                {
                    Vector2 back = (home - me).normalized;
                    transform.position += (Vector3)(back * speed * 0.35f * dt);
                }
            }
        }

        Vector2 ClampToRoom(Vector2 p)
        {
            p.x = Mathf.Clamp(p.x, MineManager.CenterX - 10f, MineManager.CenterX + 10f);
            p.y = Mathf.Clamp(p.y, MineManager.CenterY - 5.7f, MineManager.CenterY + 5.7f);
            return p;
        }

        void ClampRoom()
        {
            Vector2 p = ClampToRoom(transform.position);
            transform.position = new Vector3(p.x, p.y, 0f);
        }

        void AttackPlayer(MapController map, Vector2 playerPos)
        {
            int dmg = def.touchDmg + Mathf.Clamp((depth - 1) / 5, 0, 2);
            dmg = Mathf.Max(1, Mathf.RoundToInt(dmg * GameSettings.EnemyDamageMul));
            PlayerStats.Hp = Mathf.Max(0, PlayerStats.Hp - dmg);
            AudioService.PlaySfx("sfx_hit", 0.75f);
            FxService.FloatText((Vector3)playerPos + Vector3.up * 1.0f, "-" + dmg, new Color(0.94f, 0.42f, 0.36f));
            FxService.Debris((Vector3)playerPos + Vector3.up * 0.4f, new Color(0.86f, 0.36f, 0.32f), 4, 0.6f);
            if (map.cameraFollow != null) map.cameraFollow.Shake(0.10f, 0.14f);
            if (PlayerStats.Hp <= 0)
                map.OnMineMobDefeat();
        }

        /// <summary>被玩家武器挥中。</summary>
        public void TakeHit(int dmg, Vector2 fromPos)
        {
            if (hp <= 0) return;
            dmg = Mathf.Max(1, dmg);
            hp -= dmg;
            flashUntil = Time.time + 0.18f;
            Vector2 away = ((Vector2)transform.position - fromPos);
            if (away.sqrMagnitude < 0.001f) away = Vector2.up;
            knockVel = away.normalized * 5.5f;
            knockUntil = Time.time + 0.14f;
            if (sr != null) sr.color = Color.white;
            FxService.FloatText(transform.position + Vector3.up * 0.7f, "-" + dmg, new Color(1f, 0.92f, 0.55f));
            if (hp > 0)
            {
                var bar = transform.Find("HpBar");
                if (bar != null && !bar.gameObject.activeSelf) bar.gameObject.SetActive(true);
                if (hpFill != null)
                {
                    float k = Mathf.Clamp01((float)hp / Mathf.Max(1, maxHp));
                    hpFill.transform.localScale = new Vector3(k, 1f, 1f);
                    hpFill.transform.localPosition = new Vector3(-0.5f * (1f - k), 0f, 0f);
                }
                if (Time.time >= nextLine)
                {
                    nextLine = Time.time + 2.2f;
                    string nm = def != null ? def.name : key;
                    FxService.FloatText(transform.position + Vector3.up * 1.15f, nm + "：" + LineText(), new Color(0.98f, 0.86f, 0.56f));
                }
            }
            else
            {
                Die();
            }
        }

        string LineText()
        {
            var lines = def != null ? def.lines : null;
            if (lines == null || lines.Length <= 1) return "……";
            int span = lines.Length - 1;
            int i = Mathf.Clamp(lineIdx % span, 0, span - 1);
            lineIdx = (i + 1) % span;
            return lines[i];
        }

        void SayLine()
        {
            var lines = def != null ? def.lines : null;
            if (lines == null || lines.Length == 0 || string.IsNullOrEmpty(lines[0])) return;
            string nm = def != null ? def.name : key;
            FxService.FloatText(transform.position + Vector3.up * 1.15f, nm + "：「" + lines[0] + "」", new Color(0.98f, 0.86f, 0.56f));
        }

        void Die()
        {
            var map = MapController.Instance;
            AudioService.PlaySfx("sfx_harvest", 0.85f);
            FxService.Debris(transform.position + Vector3.up * 0.3f, baseColor, 8, 0.9f);
            if (map != null && map.cameraFollow != null) map.cameraFollow.Shake(0.10f, 0.15f);

            int coins = def != null ? Random.Range(def.coinMin, def.coinMax + 1) : 0;
            if (coins > 0)
            {
                PlayerStats.AddCoins(coins);
                FxService.FloatText(transform.position + Vector3.up * 0.95f, "+" + coins + " 文", new Color(0.98f, 0.86f, 0.42f));
            }
            bool bagFull = false;
            if (def != null && def.drops != null)
            {
                foreach (var d in def.drops)
                {
                    if (d.chance < 1f && Random.value > d.chance) continue;
                    int cnt = Random.Range(d.min, d.max + 1);
                    if (cnt <= 0) continue;
                    if (InventoryManager.TryAdd(d.itemId, cnt))
                    {
                        if (map != null && map.hud != null) map.hud.ToastItem(d.itemId, cnt);
                        FxService.FloatText(transform.position + Vector3.up * 1.2f, "+" + ItemDatabase.FullName(d.itemId) + (cnt > 1 ? " ×" + cnt : ""), new Color(0.96f, 0.92f, 0.66f));
                    }
                    else bagFull = true;
                }
            }
            if (bagFull && map != null && map.hud != null)
                map.hud.Toast("背包已满，放不下" + (def != null ? def.name : "小怪") + "的掉落。");
            string nm2 = def != null ? def.name : key;
            FxService.FloatText(transform.position + Vector3.up * 1.35f, nm2 + "倒下了！", new Color(0.98f, 0.86f, 0.56f));
            if (map != null) map.RequestSave();
            Destroy(gameObject);
        }
    }
}
