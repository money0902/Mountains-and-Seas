using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>开场：夜色远山 → 古书浮现 → 题字 → 点击翻开。</summary>
    public class IntroScreen : MonoBehaviour
    {
        [SerializeField] RectTransform root;
        [SerializeField] CanvasGroup group;
        [SerializeField] Image cover;
        [SerializeField] Image logo;
        [SerializeField] Image divider;
        [SerializeField] Text subtitle;
        [SerializeField] Text prompt;

        bool promptVisible;
        readonly List<RectTransform> particles = new List<RectTransform>();
        readonly List<float> speeds = new List<float>();
        readonly List<float> baseAlphas = new List<float>();

        // ------------------------------------------------------------ 烘焙用：把整套界面搭出来
        public static IntroScreen Build(Transform canvas, Font uiFont, Font storyFont)
        {
            var rt = UIFactory.Rect(canvas, "IntroScreen", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var screen = rt.gameObject.AddComponent<IntroScreen>();
            screen.root = rt;
            screen.group = rt.gameObject.AddComponent<CanvasGroup>();
            screen.group.alpha = 1f;

            UIFactory.FullImage(rt, "Bg", PixelArt.UI("intro_bg"), Color.white);

            // 墨点粒子（用固定种子，保证每次烘焙位置一致）
            var rnd = new System.Random(20261222);
            for (int i = 0; i < 26; i++)
            {
                float size = 4f + (float)rnd.NextDouble() * 7f;
                float x = -940f + (float)rnd.NextDouble() * 1880f;
                float y = -540f + (float)rnd.NextDouble() * 1080f;
                float a = 0.12f + (float)rnd.NextDouble() * 0.26f;
                var dot = UIFactory.CenterImage(rt, "InkDot" + i, PixelArt.UI("ink_dot"), new Color(0.86f, 0.80f, 0.66f, a),
                    new Vector2(x, y), new Vector2(size, size));
                dot.raycastTarget = false;
            }

            // 古书封面
            screen.cover = UIFactory.CenterImage(rt, "BookCover", PixelArt.UI("book_cover"), Color.white, new Vector2(0f, -12f), new Vector2(960f, 640f));
            screen.cover.raycastTarget = false;

            // 题字
            screen.logo = UIFactory.CenterImage(rt, "TitleLogo", PixelArt.UI("title_logo"), Color.white, new Vector2(0f, 58f), new Vector2(780f, 225f));
            screen.logo.raycastTarget = false;

            screen.divider = UIFactory.CenterImage(rt, "Divider", PixelArt.UI("divider"), Color.white, new Vector2(0f, -158f), new Vector2(420f, 10f));
            screen.divider.raycastTarget = false;

            screen.subtitle = UIFactory.CenterText(rt, "Subtitle", "一页山海 · 万灵可录", 34, new Color(0.93f, 0.86f, 0.72f, 1f),
                TextAnchor.MiddleCenter, new Vector2(0f, -205f), new Vector2(900f, 50f), storyFont, shadow: true);
            screen.subtitle.GetComponent<FontMarker>().story = true;

            screen.prompt = UIFactory.CenterText(rt, "Prompt", "— 点击 / 空格 翻开书页 —", 30, new Color(0.86f, 0.78f, 0.60f, 1f),
                TextAnchor.MiddleCenter, new Vector2(0f, -372f), new Vector2(700f, 50f), uiFont, shadow: true);
            return screen;
        }

        // ------------------------------------------------------------ 播放
        public IEnumerator Run()
        {
            if (root == null) yield break;
            root.gameObject.SetActive(true);

            // 收集墨点（作为 root 的子物体，烘焙后已在场景里；调整位置/显隐后运行时自动读取）
            particles.Clear();
            speeds.Clear();
            baseAlphas.Clear();
            var rnd = new System.Random(11);
            foreach (Transform child in root)
            {
                if (!child.name.StartsWith("InkDot")) continue;
                var dotRt = child as RectTransform;
                if (dotRt == null) continue;
                var img = child.GetComponent<Image>();
                particles.Add(dotRt);
                speeds.Add(8f + (float)rnd.NextDouble() * 18f);
                baseAlphas.Add(img != null ? img.color.a : 0.2f);
            }

            // 重置到动画起点（场景里保存的是完全显示的状态，方便在编辑器里编辑）
            group.alpha = 1f;
            if (cover != null)
            {
                cover.color = new Color(1f, 1f, 1f, 0f);
                cover.rectTransform.localScale = Vector3.one * 0.92f;
            }
            if (logo != null)
            {
                logo.color = new Color(1f, 1f, 1f, 0f);
                logo.rectTransform.anchoredPosition = new Vector2(0f, 34f);
            }
            if (divider != null) divider.color = new Color(1f, 1f, 1f, 0f);
            if (subtitle != null) subtitle.color = new Color(0.93f, 0.86f, 0.72f, 0f);
            if (prompt != null) prompt.color = new Color(0.86f, 0.78f, 0.60f, 0f);
            promptVisible = false;

            yield return AnimateIn();

            float wait = 0f;
            while (true)
            {
                wait += Time.unscaledDeltaTime;
                bool clicked = Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) ||
                               Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
                if (wait > 0.45f && clicked) break;
                yield return null;
            }

            yield return AnimateOut();
            root.gameObject.SetActive(false);
        }

        IEnumerator AnimateIn()
        {
            // 古书浮现
            float t = 0f;
            while (t < 0.9f)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / 0.9f);
                float e = 1f - Mathf.Pow(1f - k, 3f);
                if (cover != null)
                {
                    cover.color = new Color(1f, 1f, 1f, e);
                    cover.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, e);
                }
                yield return null;
            }
            if (cover != null)
            {
                cover.color = Color.white;
                cover.rectTransform.localScale = Vector3.one;
            }

            // 题字落墨
            t = 0f;
            while (t < 0.75f)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / 0.75f);
                float e = 1f - Mathf.Pow(1f - k, 3f);
                if (logo != null)
                {
                    logo.color = new Color(1f, 1f, 1f, e);
                    logo.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Lerp(34f, 58f, e));
                }
                yield return null;
            }
            if (logo != null)
            {
                logo.color = Color.white;
                logo.rectTransform.anchoredPosition = new Vector2(0f, 58f);
            }

            // 副题
            t = 0f;
            while (t < 0.55f)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / 0.55f);
                if (divider != null) divider.color = new Color(1f, 1f, 1f, k * 0.85f);
                if (subtitle != null) subtitle.color = new Color(0.93f, 0.86f, 0.72f, k);
                yield return null;
            }
            if (divider != null) divider.color = new Color(1f, 1f, 1f, 0.85f);
            if (subtitle != null) subtitle.color = new Color(0.93f, 0.86f, 0.72f, 1f);

            promptVisible = true;
            yield return new WaitForSecondsRealtime(0.15f);
        }

        IEnumerator AnimateOut()
        {
            promptVisible = false;
            float t = 0f;
            while (t < 0.5f)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / 0.5f);
                group.alpha = 1f - k;
                if (cover != null) cover.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 1.05f, k);
                yield return null;
            }
            group.alpha = 0f;
        }

        void Update()
        {
            if (root == null || !root.gameObject.activeInHierarchy) return;
            float dt = Time.unscaledDeltaTime;

            // 墨点缓缓上浮
            for (int i = 0; i < particles.Count; i++)
            {
                var rt = particles[i];
                if (rt == null) continue;
                var p = rt.anchoredPosition;
                p.y += speeds[i] * dt;
                if (p.y > 560f)
                {
                    p.y = -560f;
                    p.x = Random.Range(-940f, 940f);
                }
                rt.anchoredPosition = p;
                float twinkle = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 1.7f + i * 0.9f);
                var img = rt.GetComponent<Image>();
                if (img != null) img.color = new Color(0.86f, 0.80f, 0.66f, baseAlphas[i] * twinkle);
            }

            // 提示呼吸
            if (promptVisible && prompt != null)
            {
                float a = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3.2f);
                prompt.color = new Color(0.86f, 0.78f, 0.60f, a);
            }
        }
    }
}
