using UnityEngine;

namespace Shanhai
{
    /// <summary>
    /// 场景里的异兽：带像素小人（PixelCharacter.beastKey）、随机游走，
    /// 靠近按 F 触发回合战斗（异兽助战 + 挥击）。收服后（BOSS 除外）在 Start 时自毁，并支持战斗结束时即时消失。
    /// </summary>
    public class BeastEntity : MonoBehaviour
    {
        public string beastKey = "shixing";

        PixelCharacter pc;
        Vector2 home;
        Vector2 target;
        float waitTimer;
        bool moving;
        float animTimer;
        int animFrame;

        static readonly System.Collections.Generic.List<BeastEntity> Active = new System.Collections.Generic.List<BeastEntity>();

        void OnEnable()
        {
            if (!Active.Contains(this)) Active.Add(this);
        }

        void OnDisable()
        {
            Active.Remove(this);
        }

        void Start()
        {
            var def = BeastService.Get(beastKey);
            if (def == null)
            {
                Destroy(gameObject);
                return;
            }
            if (def.Caught && !def.repeatable)
            {
                Destroy(gameObject);
                return;
            }
            pc = GetComponent<PixelCharacter>();
            home = transform.position;
            target = home;
            waitTimer = Random.Range(0.5f, 2.5f);
        }

        void Update()
        {
            if (pc == null) return;
            animTimer += Time.deltaTime;
            if (animTimer > 0.35f)
            {
                animTimer = 0f;
                animFrame = (animFrame + 1) % 2;
                pc.SetFrame(pc.Facing(), moving ? animFrame : 0);
            }

            if (moving)
            {
                var p = (Vector2)transform.position;
                var d = target - p;
                if (d.magnitude < 0.08f)
                {
                    moving = false;
                    waitTimer = Random.Range(1.2f, 3.2f);
                    pc.SetFrame(pc.Facing(), 0);
                    return;
                }
                var step = d.normalized * (0.75f * Time.deltaTime);
                transform.position = p + step;
                int dir;
                if (Mathf.Abs(d.x) > Mathf.Abs(d.y)) { dir = 2; pc.SetFlip(d.x < 0f); }
                else dir = d.y > 0f ? 1 : 0;
                if (pc.Facing() != dir) pc.SetFacing(dir);
            }
            else
            {
                waitTimer -= Time.deltaTime;
                if (waitTimer <= 0f)
                {
                    var next = home + new Vector2(Random.Range(-2.4f, 2.4f), Random.Range(-1.4f, 1.4f));
                    target = next;
                    moving = true;
                }
            }
        }

        /// <summary>战斗收服后：让场景中的该兽立即消失（BOSS 除外）。</summary>
        public static void DespawnCaught(string beastKey)
        {
            var def = BeastService.Get(beastKey);
            bool despawn = def != null && !def.repeatable;
            if (!despawn) return;
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                var e = Active[i];
                if (e != null && e.beastKey == beastKey) Destroy(e.gameObject);
            }
        }
    }
}
