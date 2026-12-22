using UnityEngine;

namespace Shanhai
{
    /// <summary>
    /// WASD / 方向键移动，限制在地图（画布）范围内，碰到房屋、树木、水面会被挡住。
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("移动")]
        public float moveSpeed = 4.2f;
        [Tooltip("可活动范围（世界坐标）。地图是 60×34，四周留一点边，避免走到画框下面。")]
        public Vector2 boundsMin = new Vector2(-27.2f, -14.2f);
        public Vector2 boundsMax = new Vector2(27.2f, 14.2f);

        [Header("引用")]
        public PixelCharacter visual;

        Rigidbody2D rb;
        Vector2 input;
        float animTime;
        int facing = 0;
        bool moving;
        bool inputEnabled = true;

        /// <summary>当前朝向：0 下 / 1 上 / 2 侧。</summary>
        public int Facing => facing;

        /// <summary>当前面向的单位向量（使用工具、寻找交互目标时用）。</summary>
        public Vector2 FacingDir
        {
            get
            {
                if (facing == 1) return Vector2.up;
                if (facing == 0) return Vector2.down;
                bool flip = visual != null && visual.flipX;
                return flip ? Vector2.left : Vector2.right;
            }
        }

        public bool Moving => moving;

        float holdUntil;

        /// <summary>挥击时短暂停顿（这段时间内不会移动，但仍然朝向当前方向）。</summary>
        public void HoldFor(float seconds)
        {
            holdUntil = Mathf.Max(holdUntil, Time.time + seconds);
            input = Vector2.zero;
        }

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.drag = 0f;
            rb.angularDrag = 0f;
        }

        public void SetPaused(bool paused)
        {
            inputEnabled = !paused;
            if (paused)
            {
                input = Vector2.zero;
                if (rb != null) rb.velocity = Vector2.zero;
                if (visual != null) visual.SetFrame(facing, 0);
            }
        }

        /// <summary>把小人瞬移到指定位置（切场景 / 出生点用）。</summary>
        public void Teleport(Vector2 pos)
        {
            if (rb == null) rb = GetComponent<Rigidbody2D>();
            transform.position = new Vector3(pos.x, pos.y, 0f);
            if (rb != null)
            {
                rb.position = pos;
                rb.velocity = Vector2.zero;
            }
            input = Vector2.zero;
            moving = false;
            animTime = 0f;
            holdUntil = 0f;
            if (visual != null) visual.SetFrame(facing, 0);
        }

        void Update()
        {
            if (!inputEnabled || Time.time < holdUntil)
            {
                input = Vector2.zero;
                return;
            }

            input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (input.sqrMagnitude > 1f) input.Normalize();
            moving = input.sqrMagnitude > 0.01f;

            if (visual == null) return;

            if (moving)
            {
                if (Mathf.Abs(input.x) >= Mathf.Abs(input.y))
                {
                    facing = 2; // 侧面
                    visual.SetFlip(input.x < 0f);
                }
                else
                {
                    facing = input.y > 0f ? 1 : 0; // 上 / 下
                    visual.SetFlip(false);
                }

                animTime += Time.deltaTime;
                int step = Mathf.FloorToInt(animTime * 8f) % 4;
                int frame = step == 0 ? 0 : (step == 1 ? 1 : (step == 2 ? 0 : 2));
                visual.SetFrame(facing, frame);
            }
            else
            {
                animTime = 0f;
                visual.SetFrame(facing, 0);
            }
        }

        void FixedUpdate()
        {
            if (rb == null) return;
            if (Time.time < holdUntil)
            {
                rb.velocity = Vector2.zero;
                return;
            }
            rb.velocity = input * moveSpeed * FoodBuffService.SpeedMul;

            // 边界限制：不让小人走出地图 / 画布
            Vector2 p = rb.position;
            p.x = Mathf.Clamp(p.x, boundsMin.x, boundsMax.x);
            p.y = Mathf.Clamp(p.y, boundsMin.y, boundsMax.y);
            if (p != rb.position) rb.position = p;
        }
    }
}
