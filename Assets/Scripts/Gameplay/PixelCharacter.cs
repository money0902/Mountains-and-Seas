using UnityEngine;

namespace Shanhai
{
    /// <summary>
    /// 像素小人：玩家由「身体 + 衣服 + 头发」三层叠成；NPC 直接读整张 npcN 图。
    /// 精灵枢轴在脚底，按 Y 坐标做前后遮挡排序。
    /// 子物体（Visual/Body、Outfit、Hair、Shadow）在烘焙场景时已建好并存进场景，
    /// 运行时直接复用已有的子物体；如果没有（例如临时用代码创建），会自动补建。
    /// </summary>
    public class PixelCharacter : MonoBehaviour
    {
        [Header("外观（玩家用；NPC 忽略）")]
        public int gender = 0;
        public int skin = 0;
        public int hairStyle = 0;
        public int hairColor = 0;
        public int outfitColor = 0;

        [Header("NPC（-1 表示玩家；0~14 对应 npc1~npc15，其中 0~5 有立绘、6~11 店主、12~14 街坊）")]
        public int npcIndex = -1;

        [Header("异兽（非空时读取 Art/Pixel/Beasts/{beastKey}_{方向}，忽略 NPC/玩家外观）")]
        public string beastKey = "";

        [Header("朝向 / 帧（0 下，1 上，2 侧；帧 0 站立，1/2 行走）")]
        public int facing = 0;
        public int frame = 0;
        public bool flipX = false;

        [Header("子物体引用（烘焙后自动填好）")]
        [SerializeField] Transform visualRoot;
        [SerializeField] SpriteRenderer body;
        [SerializeField] SpriteRenderer outfit;
        [SerializeField] SpriteRenderer hair;
        [SerializeField] SpriteRenderer shadow;

        bool built;
        int lastDir = -1, lastFrame = -1;

        void Awake()
        {
            Build();
        }

        /// <summary>准备子物体并刷新贴图。可重复调用（已建好时只重新绑定引用）。</summary>
        public void Build()
        {
            if (visualRoot == null) visualRoot = transform.Find("Visual");
            if (visualRoot == null)
            {
                visualRoot = new GameObject("Visual").transform;
                visualRoot.SetParent(transform, false);
            }
            if (body == null) body = FindOrMakeRenderer(visualRoot, "Body", 0);
            if (outfit == null) outfit = FindOrMakeRenderer(visualRoot, "Outfit", 1);
            if (hair == null) hair = FindOrMakeRenderer(visualRoot, "Hair", 2);

            if (shadow == null)
            {
                var shadowT = transform.Find("Shadow");
                if (shadowT != null) shadow = shadowT.GetComponent<SpriteRenderer>();
            }
            if (shadow == null)
            {
                var shadowGo = new GameObject("Shadow");
                shadowGo.transform.SetParent(transform, false);
                shadowGo.transform.localPosition = new Vector3(0f, 0.02f, 0f);
                shadow = shadowGo.AddComponent<SpriteRenderer>();
                shadow.sprite = PixelArt.Prop("shadow");
                shadow.color = new Color(1f, 1f, 1f, 0.85f);
            }

            built = true;
            Refresh(true);
            UpdateSorting();
        }

        SpriteRenderer FindOrMakeRenderer(Transform parent, string name, int order)
        {
            var t = parent.Find(name);
            if (t != null)
            {
                var existing = t.GetComponent<SpriteRenderer>();
                if (existing != null) return existing;
            }
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = order;
            return sr;
        }

        public void SetLook(int gender, int skin, int hairStyle, int hairColor, int outfitColor)
        {
            this.gender = gender;
            this.skin = skin;
            this.hairStyle = hairStyle;
            this.hairColor = hairColor;
            this.outfitColor = outfitColor;
            if (!built) Build();
            Refresh(true);
        }

        public void SetNpc(int index, int dir = 0)
        {
            npcIndex = index;
            facing = dir;
            if (!built) Build();
            Refresh(true);
        }

        public void SetFrame(int dir, int f)
        {
            if (facing == dir && frame == f) return;
            facing = dir;
            frame = f;
            Refresh(false);
        }

        public void SetFacing(int dir)
        {
            facing = dir;
            Refresh(false);
        }

        public void SetFlip(bool flip)
        {
            if (flipX == flip) return;
            flipX = flip;
            ApplyFlip();
        }

        public int Facing() => facing;

        void ApplyFlip()
        {
            if (visualRoot == null) return;
            visualRoot.localScale = new Vector3(flipX ? -1f : 1f, 1f, 1f);
        }

        void Refresh(bool force)
        {
            if (!built) return;
            if (!force && facing == lastDir && frame == lastFrame) return;
            lastDir = facing;
            lastFrame = frame;

            int dir = Mathf.Clamp(facing, 0, 2);
            int frm = Mathf.Clamp(frame, 0, 2);

            if (!string.IsNullOrEmpty(beastKey))
            {
                body.sprite = PixelArt.Load("Pixel/Beasts/" + beastKey + "_" + PixelArt.DirNames[dir]);
                body.enabled = true;
                outfit.enabled = false;
                hair.enabled = false;
            }
            else if (npcIndex >= 0)
            {
                body.sprite = PixelArt.Npc(Mathf.Clamp(npcIndex, 0, 14), dir);
                body.enabled = true;
                outfit.enabled = false;
                hair.enabled = false;
            }
            else
            {
                body.enabled = true;
                outfit.enabled = true;
                hair.enabled = true;
                body.sprite = PixelArt.Body(gender, skin, dir, frm);
                outfit.sprite = PixelArt.Outfit(gender, outfitColor, dir, frm);
                hair.sprite = PixelArt.Hair(hairStyle, hairColor, dir);
            }
            ApplyFlip();
        }

        void LateUpdate()
        {
            if (!Application.isPlaying) return;
            UpdateSorting();
        }

        /// <summary>按脚底 Y 坐标计算遮挡顺序：越靠下越靠前。</summary>
        public void UpdateSorting()
        {
            if (!built || body == null) return;
            int order = 1000 + Mathf.RoundToInt(-transform.position.y * 100f);
            body.sortingOrder = order;
            if (outfit != null) outfit.sortingOrder = order + 1;
            if (hair != null) hair.sortingOrder = order + 2;
            if (shadow != null) shadow.sortingOrder = order - 1;
        }
    }
}
