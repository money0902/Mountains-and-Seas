using UnityEngine;

namespace Shanhai
{
    /// <summary>D2 轻量特效：收获 / 挖矿碎屑粒子 + 世界坐标飘字（转给 HUD 显示）。</summary>
    public static class FxService
    {
        static Sprite dot;

        public static void Debris(Vector3 worldPos, Color color, int count = 8, float power = 1f)
        {
            if (dot == null) dot = PixelArt.Load("UI/ink_dot");
            if (dot == null) return;
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("FxDot");
                go.transform.position = worldPos + new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(-0.1f, 0.2f), 0f);
                float s = Random.Range(0.55f, 0.95f);
                go.transform.localScale = new Vector3(s, s, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = dot;
                sr.color = color;
                sr.sortingOrder = 6000;
                var p = go.AddComponent<FxParticle>();
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float sp = Random.Range(1.2f, 3.2f) * power;
                p.vel = new Vector2(Mathf.Cos(ang) * sp, Mathf.Sin(ang) * sp * 0.7f + 2.2f * power);
                p.life = Random.Range(0.28f, 0.5f);
            }
        }

        public static void FloatText(Vector3 worldPos, string text, Color color)
        {
            var map = MapController.Instance;
            if (map != null && map.hud != null) map.hud.ShowFloatingText(worldPos, text, color);
        }
    }

    public class FxParticle : MonoBehaviour
    {
        public Vector2 vel;
        public float life = 0.4f;
        float age;
        SpriteRenderer sr;
        float baseScale = 1f;

        void Start()
        {
            sr = GetComponent<SpriteRenderer>();
            baseScale = transform.localScale.x;
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age >= life) { Destroy(gameObject); return; }
            vel.y -= 9.5f * Time.deltaTime;
            transform.position += (Vector3)vel * Time.deltaTime;
            float k = 1f - age / life;
            transform.localScale = Vector3.one * baseScale * (0.35f + 0.65f * k);
            if (sr != null)
            {
                var c = sr.color;
                c.a = k;
                sr.color = c;
            }
        }
    }
}
