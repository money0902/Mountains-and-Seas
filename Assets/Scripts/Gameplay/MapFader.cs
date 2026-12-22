using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>
    /// 地图切换时的 1 秒黑屏转场。挂在每张地图的 Canvas 下（「Map Fade」物体），
    /// 由 MapController 调用：进场淡入、碰到出口时淡出并切换场景。
    /// </summary>
    public class MapFader : MonoBehaviour
    {
        [Header("界面引用（烘焙时已接好）")]
        public Image fadeImage;
        public Text captionText;
        [Tooltip("进入新地图后，从黑屏淡入所需时间（秒）")]
        public float fadeInDuration = 0.45f;

        void Awake()
        {
            if (fadeImage == null) fadeImage = GetComponentInChildren<Image>(true);
            if (fadeImage != null) fadeImage.raycastTarget = false;
            if (captionText != null) captionText.gameObject.SetActive(false);
        }

        public void SetOpaque()
        {
            if (fadeImage == null) return;
            var c = Color.black;
            c.a = 1f;
            fadeImage.color = c;
            fadeImage.raycastTarget = true;
        }

        public void ShowCaption(string text)
        {
            if (captionText == null) return;
            bool show = !string.IsNullOrEmpty(text);
            captionText.gameObject.SetActive(show);
            if (show) captionText.text = text;
        }

        public IEnumerator FadeIn(float duration = -1f)
        {
            if (fadeImage == null) yield break;
            float t = 0f;
            float d = Mathf.Max(0.01f, duration > 0f ? duration : fadeInDuration);
            while (t < d)
            {
                t += Time.unscaledDeltaTime;
                var c = Color.black;
                c.a = 1f - Mathf.Clamp01(t / d);
                fadeImage.color = c;
                yield return null;
            }
            var clear = Color.black;
            clear.a = 0f;
            fadeImage.color = clear;
            fadeImage.raycastTarget = false;
            ShowCaption(null);
        }

        /// <summary>淡出到黑屏（duration 秒，默认 1 秒），结束后保持全黑。</summary>
        public IEnumerator FadeOut(float duration = 1f)
        {
            if (fadeImage == null) yield break;
            fadeImage.raycastTarget = true;
            float t = 0f;
            float d = Mathf.Max(0.01f, duration);
            while (t < d)
            {
                t += Time.unscaledDeltaTime;
                var c = Color.black;
                c.a = Mathf.Clamp01(t / d);
                fadeImage.color = c;
                yield return null;
            }
            SetOpaque();
        }
    }
}
