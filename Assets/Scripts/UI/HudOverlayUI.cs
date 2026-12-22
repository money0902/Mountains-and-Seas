using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>
    /// 探索 HUD（运行时在 UI Canvas 下生成）：
    /// 底部居中 8 格快捷栏、左上体力条、右上铜钱、右侧获得提示队列、底部交互提示、左下提示条、区域名横幅。
    /// </summary>
    public class HudOverlayUI : MonoBehaviour
    {
        class SlotView
        {
            public RectTransform rt;
            public Image bg;
            public Image icon;
            public Text count;
            public Text key;
        }

        class ToastEntry
        {
            public RectTransform rt;
            public CanvasGroup group;
            public float born;
            public float life = 2.4f;
            public float h = 46f;
        }

        const float SlotSize = 64f;
        const float SlotGap = 8f;

        Font font;
        RectTransform root;
        SlotView[] hotSlots;

        Image energyFill;
        Text energyText;
        Image hpFill;
        Text hpText;
        Text dateText;
        Text coinText;
        Text clockText;
        Text buffText;
        int lastEnergyForWarn = -1;

        // 飘字 / 换日横幅
        class FloatEntry
        {
            public RectTransform rt;
            public CanvasGroup group;
            public float born;
            public Vector2 start;
        }
        RectTransform floatRoot;
        readonly List<FloatEntry> floats = new List<FloatEntry>();
        GameObject dayBannerGo;
        CanvasGroup dayBannerGroup;
        Text dayBannerTitle;
        Text dayBannerSub;
        float dayBannerStart = -99f;
        const float DayBannerDuration = 3.4f;
        Color weatherBase = new Color(0f, 0f, 0f, 0f);
        bool weatherIndoor;

        // ---------- 天气粒子（程序生成，纯装饰，不挡操作）
        class FxParticle
        {
            public RectTransform rt;
            public Image img;
            public Vector2 pos;
            public float speed;
            public float drift;
            public float amp;
            public float phase;
        }
        RectTransform weatherRoot;
        Image weatherTint;
        FxParticle[] rainFx;
        FxParticle[] snowFx;
        FxParticle[] windFx;
        int weatherKey = -999;
        int weatherDay = -1;
        System.Random fxRng;

        RectTransform toastRoot;
        readonly List<ToastEntry> toasts = new List<ToastEntry>();

        GameObject promptGo;
        Image promptBg;
        Text promptText;

        GameObject noticeGo;
        Text noticeTitle;
        Text noticeText;
        float noticeUntil;

        // 右侧小任务面板（点击打开任务日志）
        RectTransform trackerRoot;
        Text trackerTitle;
        Text trackerObj;
        Text trackerProgress;
        Text trackerLine2;
        Text trackerLine3;
        string trackerSig = "";
        float trackerNextRefresh;

        Text areaTitle;
        CanvasGroup areaGroup;
        float areaStart = -99f;
        const float AreaDuration = 2.6f;
        MapController map;

        bool built;
        bool lowEnergyBlink;
        bool lowHpBlink;

        // ------------------------------------------------------------ 构建
        public void Build(Transform parent)
        {
            if (built) return;
            built = true;
            font = AppFonts.UI;
            root = UIFactory.Rect(parent, "HudOverlay", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            BuildWeather();
            BuildEnergy();
            BuildCoins();
            BuildQuestTracker();
            BuildHotbar();
            BuildPrompt();
            BuildToasts();
            BuildNotice();
            BuildAreaTitle();
            BuildDayBanner();
            floatRoot = UIFactory.Rect(root, "FloatRoot", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            floatRoot.offsetMin = Vector2.zero;
            floatRoot.offsetMax = Vector2.zero;
            floatRoot.SetAsLastSibling();
        }

        // ------------------------------------------------------------ 天气（雨丝 / 雷雨 / 飘雪 / 风线）
        void BuildWeather()
        {
            weatherRoot = UIFactory.Rect(root, "Weather", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            weatherRoot.offsetMin = Vector2.zero;
            weatherRoot.offsetMax = Vector2.zero;
            weatherRoot.SetAsFirstSibling();
            weatherTint = UIFactory.FullImage(weatherRoot, "Tint", null, new Color(0.2f, 0.26f, 0.36f, 0f), raycast: false);

            fxRng = new System.Random(20261222);
            rainFx = BuildParticles("Rain", 110, new Vector2(3f, 26f), new Color(0.74f, 0.84f, 0.96f, 0.42f), 14f);
            windFx = BuildParticles("Wind", 20, new Vector2(84f, 2.5f), new Color(0.95f, 0.94f, 0.86f, 0.16f), 0f);
            snowFx = BuildParticles("Snow", 64, new Vector2(7f, 7f), new Color(0.97f, 0.98f, 1f, 0.80f), 0f);
            SetActive(rainFx, false);
            SetActive(windFx, false);
            SetActive(snowFx, false);
        }

        FxParticle[] BuildParticles(string prefix, int count, Vector2 size, Color color, float rotZ)
        {
            var arr = new FxParticle[count];
            for (int i = 0; i < count; i++)
            {
                var rt = UIFactory.CenterRect(weatherRoot, prefix + i, Vector2.zero, size);
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                var img = rt.gameObject.AddComponent<Image>();
                img.color = color;
                img.raycastTarget = false;
                rt.localRotation = Quaternion.Euler(0f, 0f, rotZ);
                var p = new FxParticle { rt = rt, img = img };
                ResetParticle(p, prefix == "Rain" || prefix == "Wind", true);
                arr[i] = p;
            }
            return arr;
        }

        void ResetParticle(FxParticle p, bool anywhereY, bool randomX)
        {
            float x = (float)(fxRng.NextDouble() * 1960.0 - 980.0);
            float y = (float)(fxRng.NextDouble() * 1120.0 - 560.0);
            if (!anywhereY) y = 560f;
            if (!randomX) x = -980f;
            p.pos = new Vector2(x, y);
            p.amp = 18f + (float)fxRng.NextDouble() * 30f;
            p.phase = (float)(fxRng.NextDouble() * 6.283);
            p.rt.anchoredPosition = p.pos;
        }

        void SetActive(FxParticle[] arr, bool on)
        {
            if (arr == null) return;
            for (int i = 0; i < arr.Length; i++)
                if (arr[i] != null && arr[i].rt.gameObject.activeSelf != on) arr[i].rt.gameObject.SetActive(on);
        }

        /// <summary>按当前天气（室内隐藏）切换粒子与天色。天气或日子变了才重建。</summary>
        void RefreshWeather()
        {
            if (weatherRoot == null) return;
            int day = SeasonWeatherService.Day;
            var w = SeasonWeatherService.Weather;
            bool indoor = map != null && map.CurrentRoom != null;
            bool holo = map != null && map.battleUI != null && map.battleUI.IsOpen;
            int key = (int)w + (indoor ? 100 : 0) + (holo ? 200 : 0);
            if (key == weatherKey && day == weatherDay) return;
            weatherKey = key;
            weatherDay = day;

            if (indoor || holo)
            {
                weatherBase = new Color(0f, 0f, 0f, 0f);
                weatherIndoor = true;
                weatherTint.color = TimeService.PhaseTint(true);
                SetActive(rainFx, false);
                SetActive(windFx, false);
                SetActive(snowFx, false);
                return;
            }

            weatherIndoor = false;
            bool rain = w == WeatherKind.Rain || w == WeatherKind.Storm;
            bool heavy = w == WeatherKind.Storm;
            bool snow = w == WeatherKind.Snow;
            bool windy = w == WeatherKind.Wind;

            // 天色
            switch (w)
            {
                case WeatherKind.Rain: weatherBase = new Color(0.22f, 0.30f, 0.42f, 0.10f); break;
                case WeatherKind.Storm: weatherBase = new Color(0.12f, 0.16f, 0.28f, 0.22f); break;
                case WeatherKind.Snow: weatherBase = new Color(0.78f, 0.84f, 0.92f, 0.08f); break;
                case WeatherKind.Wind: weatherBase = new Color(0.62f, 0.62f, 0.48f, 0.05f); break;
                default: weatherBase = new Color(0.2f, 0.26f, 0.36f, 0f); break;
            }
            weatherTint.color = TimeService.Blend(weatherBase, TimeService.PhaseTint(false));

            // 雨丝
            SetActive(rainFx, rain);
            if (rain && rainFx != null)
            {
                int n = heavy ? rainFx.Length : Mathf.Min(72, rainFx.Length);
                for (int i = 0; i < rainFx.Length; i++)
                {
                    var p = rainFx[i];
                    p.rt.gameObject.SetActive(i < n);
                    if (i >= n) continue;
                    p.speed = heavy ? 1320f + (float)fxRng.NextDouble() * 420f : 900f + (float)fxRng.NextDouble() * 340f;
                    p.drift = heavy ? 260f : 170f;
                    p.rt.sizeDelta = heavy ? new Vector2(3.4f, 34f) : new Vector2(2.6f, 24f);
                    p.img.color = heavy ? new Color(0.74f, 0.84f, 0.97f, 0.50f) : new Color(0.74f, 0.84f, 0.96f, 0.40f);
                    p.rt.localRotation = Quaternion.Euler(0f, 0f, heavy ? 16f : 13f);
                }
            }

            // 飘雪
            SetActive(snowFx, snow);
            if (snow && snowFx != null)
            {
                for (int i = 0; i < snowFx.Length; i++)
                {
                    var p = snowFx[i];
                    p.speed = 52f + (float)fxRng.NextDouble() * 78f;
                    p.drift = 22f + (float)fxRng.NextDouble() * 26f;
                    float sz = 5f + (float)fxRng.NextDouble() * 5f;
                    p.rt.sizeDelta = new Vector2(sz, sz);
                }
            }

            // 风线（大风天 / 雷雨伴随）
            SetActive(windFx, windy || heavy);
            if ((windy || heavy) && windFx != null)
            {
                int n = windy ? windFx.Length : 9;
                for (int i = 0; i < windFx.Length; i++)
                {
                    var p = windFx[i];
                    p.rt.gameObject.SetActive(i < n);
                    if (i >= n) continue;
                    p.speed = 620f + (float)fxRng.NextDouble() * 520f;
                    p.img.color = new Color(0.96f, 0.95f, 0.88f, windy ? 0.18f : 0.10f);
                    p.rt.sizeDelta = new Vector2(60f + (float)fxRng.NextDouble() * 70f, 2.4f);
                }
            }
        }

        void AnimateWeather()
        {
            if (weatherRoot == null) return;
            RefreshWeather();
            if (weatherTint != null) weatherTint.color = TimeService.Blend(weatherBase, TimeService.PhaseTint(weatherIndoor));
            float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
            float now = Time.unscaledTime;

            if (rainFx != null)
            {
                bool on = rainFx.Length > 0 && rainFx[0].rt.gameObject.activeInHierarchy;
                if (on)
                {
                    for (int i = 0; i < rainFx.Length; i++)
                    {
                        var p = rainFx[i];
                        if (!p.rt.gameObject.activeSelf) continue;
                        p.pos.y -= p.speed * dt;
                        p.pos.x -= p.drift * dt;
                        if (p.pos.y < -580f)
                        {
                            p.pos.y += 1160f;
                            p.pos.x = (float)(fxRng.NextDouble() * 1960.0 - 980.0) + p.drift * 0.4f;
                        }
                        if (p.pos.x < -990f) p.pos.x += 1980f;
                        p.rt.anchoredPosition = p.pos;
                    }
                }
            }
            if (snowFx != null)
            {
                bool on = snowFx.Length > 0 && snowFx[0].rt.gameObject.activeInHierarchy;
                if (on)
                {
                    for (int i = 0; i < snowFx.Length; i++)
                    {
                        var p = snowFx[i];
                        p.pos.y -= p.speed * dt;
                        p.pos.x += p.drift * dt;
                        if (p.pos.y < -560f) { p.pos.y = 560f; p.pos.x = (float)(fxRng.NextDouble() * 1960.0 - 980.0); }
                        if (p.pos.x > 990f) p.pos.x -= 1980f;
                        p.rt.anchoredPosition = new Vector2(p.pos.x + Mathf.Sin(now * 1.15f + p.phase) * p.amp, p.pos.y);
                    }
                }
            }
            if (windFx != null)
            {
                bool on = windFx.Length > 0 && windFx[0].rt.gameObject.activeInHierarchy;
                if (on)
                {
                    for (int i = 0; i < windFx.Length; i++)
                    {
                        var p = windFx[i];
                        if (!p.rt.gameObject.activeSelf) continue;
                        p.pos.x += p.speed * dt;
                        if (p.pos.x > 1040f)
                        {
                            p.pos.x = -1040f;
                            p.pos.y = (float)(fxRng.NextDouble() * 1060.0 - 530.0);
                        }
                        p.rt.anchoredPosition = new Vector2(p.pos.x, p.pos.y + Mathf.Sin(now * 2.2f + p.phase) * 6f);
                    }
                }
            }
        }

        void BuildEnergy()
        {
            var panel = UIFactory.Image(root, "EnergyPanel", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -84f), new Vector2(404f, 92f));
            panel.type = Image.Type.Sliced;
            panel.raycastTarget = false;

            // 气血（上排，红条）
            var hpBg = UIFactory.Image(panel.transform, "HpBg", PixelArt.Hud("bar_bg"), Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 21f), new Vector2(190f, 16f));
            hpBg.type = Image.Type.Sliced;
            hpBg.raycastTarget = false;

            var hpFillRt = UIFactory.Rect(hpBg.transform, "HpFill", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(2f, 0f), new Vector2(186f, -4f));
            hpFill = hpFillRt.gameObject.AddComponent<Image>();
            hpFill.sprite = PixelArt.Hud("bar_fill");
            hpFill.color = new Color(0.82f, 0.32f, 0.27f, 1f);
            hpFill.type = Image.Type.Filled;
            hpFill.fillMethod = Image.FillMethod.Horizontal;
            hpFill.fillAmount = 1f;
            hpFill.raycastTarget = false;

            hpText = UIFactory.Text(panel.transform, "HpText", "气血 100 / 100", 23, new Color(1f, 0.78f, 0.72f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(224f, 21f), new Vector2(170f, 34f), font, shadow: true);

            // 体力（下排，绿条）
            var bg = UIFactory.Image(panel.transform, "EnergyBg", PixelArt.Hud("bar_bg"), Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, -21f), new Vector2(190f, 16f));
            bg.type = Image.Type.Sliced;
            bg.raycastTarget = false;

            var fillRt = UIFactory.Rect(bg.transform, "EnergyFill", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
                new Vector2(2f, 0f), new Vector2(186f, -4f));
            energyFill = fillRt.gameObject.AddComponent<Image>();
            energyFill.sprite = PixelArt.Hud("bar_fill");
            energyFill.color = new Color(0.56f, 0.78f, 0.42f, 1f);
            energyFill.type = Image.Type.Filled;
            energyFill.fillMethod = Image.FillMethod.Horizontal;
            energyFill.fillAmount = 1f;
            energyFill.raycastTarget = false;

            energyText = UIFactory.Text(panel.transform, "EnergyText", "体力 100 / 100", 23, Palette.GoldLight, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(224f, -21f), new Vector2(170f, 34f), font, shadow: true);

            // 日期 · 季节 · 天气（深色底条保证在室内亮墙前也清晰）
            var dateBack = UIFactory.Image(root, "DateBacking", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), new Color(1f, 1f, 1f, 0.86f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -176f), new Vector2(570f, 74f));
            dateBack.type = Image.Type.Sliced;
            dateBack.raycastTarget = false;
            dateText = UIFactory.Text(root, "DateText", "", 21, Palette.GoldLight, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(44f, -184f), new Vector2(520f, 30f), font, shadow: true);
            buffText = UIFactory.Text(root, "BuffText", "", 20, new Color(0.98f, 0.86f, 0.55f), TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(44f, -214f), new Vector2(640f, 28f), font, shadow: true);

            // A1 时钟（顶部居中）
            var clockBox = UIFactory.Image(root, "ClockBox", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(250f, 54f));
            clockBox.type = Image.Type.Sliced;
            clockBox.raycastTarget = false;
            clockText = UIFactory.StretchText(clockBox.transform, "ClockText", "06:00 · 清晨", 27, Palette.GoldLight, TextAnchor.MiddleCenter, font,
                Vector4.zero, shadow: true, style: FontStyle.Bold);
        }

        void BuildCoins()
        {
            var box = UIFactory.Image(root, "CoinBox", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), Color.white,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-156f, -28f), new Vector2(170f, 52f));
            box.type = Image.Type.Sliced;
            box.raycastTarget = false;

            var icon = UIFactory.Image(box.transform, "CoinIcon", PixelArt.Hud("icon_coin"), Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(34f, 34f));
            icon.raycastTarget = false;

            coinText = UIFactory.Text(box.transform, "CoinText", "500 文", 24, Palette.GoldLight, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, 0.5f), new Vector2(54f, 0f), new Vector2(108f, 40f), font, shadow: true);
        }

        void BuildQuestTracker()
        {
            var bg = UIFactory.Image(root, "QuestTracker", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), new Color(1f, 1f, 1f, 0.94f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -92f), new Vector2(372f, 214f), raycast: true);
            bg.type = Image.Type.Sliced;
            trackerRoot = bg.rectTransform;
            var btn = bg.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.ColorTint;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.95f, 0.84f, 1f);
            colors.pressedColor = new Color(0.82f, 0.76f, 0.66f, 1f);
            colors.selectedColor = Color.white;
            btn.colors = colors;
            btn.onClick.AddListener(() => { AudioService.PlaySfx("sfx_click", 0.7f); if (map != null) map.OpenQuestLog(); });

            UIFactory.Text(trackerRoot, "TrackerHead", "任 务 追 踪　·　点击查看全部（J）", 19, Palette.GoldLight, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -10f), new Vector2(342f, 26f), font, shadow: true, style: FontStyle.Bold);
            trackerTitle = UIFactory.Text(trackerRoot, "TrackerTitle", "", 20, Palette.ParchmentLight, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -40f), new Vector2(342f, 28f), font, shadow: true, style: FontStyle.Bold);
            trackerObj = UIFactory.Text(trackerRoot, "TrackerObj", "", 18, Palette.ParchmentLight, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -72f), new Vector2(340f, 54f), font, lineSpacing: 1.15f);
            trackerProgress = UIFactory.Text(trackerRoot, "TrackerProgress", "", 17, new Color(0.98f, 0.86f, 0.55f), TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -128f), new Vector2(340f, 24f), font);
            trackerLine2 = UIFactory.Text(trackerRoot, "TrackerLine2", "", 17, Palette.ParchmentLight, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -154f), new Vector2(340f, 24f), font);
            trackerLine3 = UIFactory.Text(trackerRoot, "TrackerLine3", "", 17, new Color(0.98f, 0.86f, 0.55f), TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -180f), new Vector2(340f, 24f), font);
        }

        public void RefreshQuestTracker()
        {
            if (trackerRoot == null) return;
            var d = QuestLogService.BuildTracker();
            string sig = d.mainTitle + "|" + d.mainObjective + "|" + d.mainProgress + "|" + d.mainReady + "|" + d.line2 + "|" + d.line3;
            if (sig == trackerSig && trackerRoot.gameObject.activeSelf) return;
            trackerSig = sig;
            trackerTitle.text = d.mainTitle;
            trackerObj.text = d.mainObjective;
            trackerProgress.text = d.mainProgress;
            if (d.mainReady)
            {
                float a = 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f));
                trackerTitle.color = new Color(1f, 0.86f, 0.45f, a);
            }
            else trackerTitle.color = Palette.ParchmentLight;
            trackerLine2.text = d.line2;
            trackerLine3.text = d.line3;

            // 按实际换行高度依次向下排，面板高度随内容伸缩，避免多行目标 / 进度互相重叠
            const float w = 340f;
            float y = -72f;
            float objH = Mathf.Max(26f, trackerObj.preferredHeight);
            trackerObj.rectTransform.anchoredPosition = new Vector2(16f, y);
            trackerObj.rectTransform.sizeDelta = new Vector2(w, objH);
            y -= objH + 4f;
            bool hasProg = !string.IsNullOrEmpty(d.mainProgress);
            trackerProgress.gameObject.SetActive(hasProg);
            if (hasProg)
            {
                float ph = Mathf.Max(24f, trackerProgress.preferredHeight);
                trackerProgress.rectTransform.anchoredPosition = new Vector2(16f, y);
                trackerProgress.rectTransform.sizeDelta = new Vector2(w, ph);
                y -= ph + 6f;
            }
            float l2h = Mathf.Max(24f, trackerLine2.preferredHeight);
            trackerLine2.rectTransform.anchoredPosition = new Vector2(16f, y);
            trackerLine2.rectTransform.sizeDelta = new Vector2(w, l2h);
            y -= l2h + 2f;
            float l3h = Mathf.Max(24f, trackerLine3.preferredHeight);
            trackerLine3.rectTransform.anchoredPosition = new Vector2(16f, y);
            trackerLine3.rectTransform.sizeDelta = new Vector2(w, l3h);
            y -= l3h + 14f;
            trackerRoot.sizeDelta = new Vector2(372f, Mathf.Max(214f, -y));
        }

        void BuildHotbar()
        {
            float total = InventoryManager.HotbarSize * SlotSize + (InventoryManager.HotbarSize - 1) * SlotGap;
            var bar = UIFactory.Rect(root, "Hotbar", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 26f), new Vector2(total, SlotSize + 10f));
            hotSlots = new SlotView[InventoryManager.HotbarSize];
            for (int i = 0; i < InventoryManager.HotbarSize; i++)
            {
                var sv = new SlotView();
                sv.rt = UIFactory.Rect(bar, "Slot" + i, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                    new Vector2(i * (SlotSize + SlotGap), 0f), new Vector2(SlotSize, SlotSize));
                sv.bg = sv.rt.gameObject.AddComponent<Image>();
                sv.bg.sprite = PixelArt.Hud("slot");
                sv.bg.type = Image.Type.Sliced;
                sv.bg.color = Color.white;
                sv.bg.raycastTarget = true;
                var h = sv.rt.gameObject.AddComponent<SlotClickHandler>();
                h.index = i;
                h.onClick = OnHotbarClick;
                h.onHover = null;

                sv.icon = UIFactory.Image(sv.rt, "Icon", null, Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), new Vector2(46f, 46f));
                sv.icon.raycastTarget = false;
                sv.icon.preserveAspect = true;

                sv.count = UIFactory.Text(sv.rt, "Count", "", 20, Palette.Ink, TextAnchor.LowerRight,
                    new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(-6f, 2f), new Vector2(56f, 24f), font, shadow: false, style: FontStyle.Bold);

                sv.key = UIFactory.Text(sv.rt, "Key", (i + 1).ToString(), 16, Palette.WithAlpha(Palette.InkLight, 0.9f), TextAnchor.UpperLeft,
                    new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(7f, -4f), new Vector2(30f, 20f), font);

                hotSlots[i] = sv;
            }
        }

        void BuildPrompt()
        {
            var rt = UIFactory.Rect(root, "Prompt", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 118f), new Vector2(660f, 50f));
            promptGo = rt.gameObject;
            promptBg = rt.gameObject.AddComponent<Image>();
            promptBg.sprite = UIFactory.Sliced("UI/prompt_bg", new Vector4(8, 8, 8, 8));
            promptBg.type = Image.Type.Sliced;
            promptBg.color = Color.white;
            promptBg.raycastTarget = false;

            promptText = UIFactory.StretchText(rt, "PromptText", "", 26, Palette.Ink, TextAnchor.MiddleCenter, font,
                new Vector4(18f, 2f, 18f, 2f), shadow: false, style: FontStyle.Bold);
            promptGo.SetActive(false);
        }

        void BuildToasts()
        {
            toastRoot = UIFactory.Rect(root, "Toasts", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-36f, 92f), new Vector2(330f, 320f));
        }

        void BuildNotice()
        {
            var rt = UIFactory.Rect(root, "Notice", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(40f, 106f), new Vector2(660f, 132f));
            noticeGo = rt.gameObject;
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10));
            bg.type = Image.Type.Sliced;
            bg.raycastTarget = false;

            noticeTitle = UIFactory.Text(rt, "NoticeTitle", "", 24, Palette.GoldLight, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(22f, -12f), new Vector2(-44f, 30f), font, shadow: true, style: FontStyle.Bold);
            noticeText = UIFactory.Text(rt, "NoticeText", "", 21, Palette.ParchmentLight, TextAnchor.UpperLeft,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(22f, -46f), new Vector2(-44f, -58f), font, lineSpacing: 1.2f);
            noticeText.rectTransform.offsetMin = new Vector2(22f, 12f);
            noticeText.rectTransform.offsetMax = new Vector2(-22f, -46f);
            noticeGo.SetActive(false);
        }

        void BuildDayBanner()
        {
            var panelImg = UIFactory.CenterImage(root, "DayBanner", UIFactory.Sliced("UI/panel_dark", new Vector4(10, 10, 10, 10)), new Color(1f, 1f, 1f, 0.94f),
                new Vector2(0f, 92f), new Vector2(960f, 156f));
            panelImg.type = Image.Type.Sliced;
            panelImg.raycastTarget = false;
            dayBannerGo = panelImg.gameObject;
            dayBannerGroup = dayBannerGo.AddComponent<CanvasGroup>();
            dayBannerGroup.alpha = 0f;
            dayBannerGroup.blocksRaycasts = false;
            dayBannerGroup.interactable = false;
            dayBannerTitle = UIFactory.CenterText(panelImg.transform, "Title", "", 50, Palette.GoldLight, TextAnchor.MiddleCenter, new Vector2(0f, 28f), new Vector2(900f, 64f), font, shadow: true, style: FontStyle.Bold);
            dayBannerSub = UIFactory.CenterText(panelImg.transform, "Sub", "", 24, Palette.ParchmentLight, TextAnchor.MiddleCenter, new Vector2(0f, -34f), new Vector2(900f, 40f), font, shadow: true);
        }

        void BuildAreaTitle()
        {
            var rt = UIFactory.Rect(root, "AreaTitle", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -86f), new Vector2(1000f, 76f));
            areaGroup = rt.gameObject.AddComponent<CanvasGroup>();
            areaGroup.alpha = 0f;
            areaGroup.blocksRaycasts = false;
            areaGroup.interactable = false;
            areaTitle = UIFactory.StretchText(rt, "AreaTitleText", "", 48, Palette.GoldLight, TextAnchor.MiddleCenter, font,
                Vector4.zero, shadow: true, style: FontStyle.Bold);
        }

        // ------------------------------------------------------------ 绑定
        void OnHotbarClick(int index, int button)
        {
            if (index < 0 || index >= InventoryManager.HotbarSize) return;
            if (button == 1)
            {
                // 右键：食用/使用，或打开木箱
                if (InventoryManager.IsEmpty(index)) return;
                var slot = InventoryManager.GetSlot(index);
                if (slot.id.StartsWith("CRAFT_CHEST"))
                {
                    ChestManager.Open(slot.id);
                    if (map != null) map.OpenChest();
                    return;
                }
                if (ShopService.UseItem(index, out string msg))
                {
                    Toast(msg);
                    if (map != null) map.RequestSave();
                }
                else if (!string.IsNullOrEmpty(msg))
                {
                    Toast(msg);
                }
                return;
            }
            InventoryManager.SelectedIndex = index;
        }

        public void Bind(MapController controller)
        {
            map = controller;
            InventoryManager.OnChanged -= RefreshHotbar;
            InventoryManager.OnChanged += RefreshHotbar;
            InventoryManager.OnSelectedChanged -= OnSelectedChanged;
            InventoryManager.OnSelectedChanged += OnSelectedChanged;
            PlayerStats.OnChanged -= RefreshStats;
            PlayerStats.OnChanged += RefreshStats;
            RefreshAll();
        }

        void OnDestroy()
        {
            InventoryManager.OnChanged -= RefreshHotbar;
            InventoryManager.OnSelectedChanged -= OnSelectedChanged;
            PlayerStats.OnChanged -= RefreshStats;
        }

        public void RefreshAll()
        {
            RefreshHotbar();
            RefreshStats();
            trackerSig = "";
            RefreshQuestTracker();
        }

        void OnSelectedChanged(int idx)
        {
            RefreshHotbar();
        }

        public void RefreshHotbar()
        {
            if (hotSlots == null) return;
            int sel = InventoryManager.SelectedIndex;
            for (int i = 0; i < hotSlots.Length; i++)
            {
                var sv = hotSlots[i];
                var slot = InventoryManager.GetSlot(i);
                bool empty = slot == null || string.IsNullOrEmpty(slot.id) || slot.count <= 0;
                var def = empty ? null : ItemDatabase.Find(slot.id);
                bool selected = i == sel;
                sv.bg.sprite = PixelArt.Hud(selected ? "slot_sel" : "slot");
                sv.rt.anchoredPosition = new Vector2(i * (SlotSize + SlotGap), selected ? 8f : 0f);
                if (empty)
                {
                    sv.icon.enabled = false;
                    sv.count.text = "";
                }
                else
                {
                    var sp = PixelArt.Item(slot.id);
                    sv.icon.enabled = sp != null;
                    sv.icon.sprite = sp;
                    sv.count.text = slot.count > 1 ? slot.count.ToString() : "";
                }
            }
        }

        public void RefreshStats()
        {
            if (energyFill == null) return;
            int e = PlayerStats.Energy, max = PlayerStats.MaxEnergy;
            float ratio = max > 0 ? Mathf.Clamp01((float)e / max) : 0f;
            energyFill.fillAmount = ratio;
            lowEnergyBlink = e <= 20;
            if (!lowEnergyBlink) energyFill.color = new Color(0.56f, 0.78f, 0.42f, 1f);
            energyText.text = "体力 " + e + " / " + max;

            int hp = PlayerStats.Hp, hmax = PlayerStats.MaxHp;
            float hratio = hmax > 0 ? Mathf.Clamp01((float)hp / hmax) : 0f;
            hpFill.fillAmount = hratio;
            lowHpBlink = hp <= 25;
            if (!lowHpBlink) hpFill.color = new Color(0.82f, 0.32f, 0.27f, 1f);
            hpText.text = "气血 " + hp + " / " + hmax;

            if (lastEnergyForWarn >= 0 && e <= 20 && lastEnergyForWarn > 20)
                Toast("体力所剩无几，吃点东西，或回归庐歇一会儿吧。");
            lastEnergyForWarn = e;

            if (dateText != null) dateText.text = SeasonWeatherService.DateWeatherText;
            coinText.text = PlayerStats.Coins + " 文";
            RefreshClock();
        }

        void RefreshClock()
        {
            if (clockText != null) clockText.text = TimeService.ClockText + " · " + TimeService.PhaseName;
            if (buffText != null)
            {
                string bt = FoodBuffService.ActiveText;
                buffText.text = string.IsNullOrEmpty(bt) ? "" : "料理增益：" + bt;
            }
        }

        void Update()
        {
            // 低体力 / 低气血闪烁
            if (lowEnergyBlink && energyFill != null)
            {
                float a = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f));
                energyFill.color = new Color(Palette.Vermilion.r, Palette.Vermilion.g, Palette.Vermilion.b, a);
            }
            if (lowHpBlink && hpFill != null)
            {
                float a = 0.5f + 0.5f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f));
                hpFill.color = new Color(0.94f, 0.24f, 0.20f, a);
            }

            AnimateWeather();

            // 任务追踪面板：节流刷新
            if (trackerRoot != null && Time.unscaledTime >= trackerNextRefresh)
            {
                trackerNextRefresh = Time.unscaledTime + 0.35f;
                bool hide = map != null && map.battleUI != null && map.battleUI.IsOpen;
                if (trackerRoot.gameObject.activeSelf == hide) trackerRoot.gameObject.SetActive(!hide);
                if (!hide)
                {
                    RefreshQuestTracker();
                    if (trackerTitle != null && trackerTitle.color.a < 0.999f)
                    {
                        var c = trackerTitle.color;
                        c.a = 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f));
                        trackerTitle.color = c;
                    }
                }
            }

            // 提示条计时
            if (noticeGo != null && noticeGo.activeSelf && Time.unscaledTime >= noticeUntil)
                noticeGo.SetActive(false);

            // 时钟与料理增益（每帧刷新）
            RefreshClock();

            // 换日横幅
            if (dayBannerGroup != null && dayBannerStart > 0f)
            {
                float bt = Time.unscaledTime - dayBannerStart;
                if (bt >= DayBannerDuration) { dayBannerGroup.alpha = 0f; dayBannerStart = -99f; }
                else
                {
                    float a = bt < 0.35f ? bt / 0.35f : (bt > DayBannerDuration - 0.55f ? (DayBannerDuration - bt) / 0.55f : 1f);
                    dayBannerGroup.alpha = Mathf.Clamp01(a);
                }
            }

            // 飘字
            if (floats.Count > 0)
            {
                float nowF = Time.unscaledTime;
                const float flife = 1.1f;
                for (int i = floats.Count - 1; i >= 0; i--)
                {
                    var f = floats[i];
                    float age = nowF - f.born;
                    if (age >= flife) { Destroy(f.rt.gameObject); floats.RemoveAt(i); continue; }
                    f.rt.anchoredPosition = f.start + new Vector2(0f, 46f * age);
                    f.group.alpha = age < 0.7f ? 1f : Mathf.Clamp01((flife - age) / 0.4f);
                }
            }

            // 区域名淡入淡出
            if (areaGroup != null && areaGroup.alpha > 0.001f || (areaTitle != null && !string.IsNullOrEmpty(areaTitle.text)))
            {
                float t = Time.unscaledTime - areaStart;
                if (t >= 0f && t < AreaDuration)
                {
                    float a = t < 0.25f ? t / 0.25f : (t > AreaDuration - 0.6f ? (AreaDuration - t) / 0.6f : 1f);
                    areaGroup.alpha = Mathf.Clamp01(a);
                }
                else
                {
                    areaGroup.alpha = 0f;
                }
            }

            // 获得提示队列
            if (toasts.Count > 0)
            {
                float now = Time.unscaledTime;
                for (int i = toasts.Count - 1; i >= 0; i--)
                {
                    var t = toasts[i];
                    float age = now - t.born;
                    if (age >= t.life)
                    {
                        Destroy(t.rt.gameObject);
                        toasts.RemoveAt(i);
                        continue;
                    }
                    float fade = age > t.life - 0.4f ? (t.life - age) / 0.4f : 1f;
                    t.group.alpha = Mathf.Clamp01(fade);
                }
            }
        }

        // ------------------------------------------------------------ 对外接口
        public void SetPrompt(string text)
        {
            if (promptGo == null) return;
            bool show = !string.IsNullOrEmpty(text);
            if (promptGo.activeSelf != show) promptGo.SetActive(show);
            if (show)
            {
                promptText.text = text;
                promptBg.rectTransform.sizeDelta = new Vector2(Mathf.Max(260f, promptText.preferredWidth + 64f), 50f);
            }
        }

        public void Toast(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            AddToast(null, text);
        }

        public void ToastItem(string itemId, int count)
        {
            var def = ItemDatabase.Find(itemId);
            if (def == null) return;
            string label = ItemDatabase.FullName(itemId) + (count > 1 ? " ×" + count : "");
            AddToast(PixelArt.Item(itemId), label);
        }

        void AddToast(Sprite icon, string text)
        {
            if (toastRoot == null) return;
            // 最多同时显示 6 条
            while (toasts.Count >= 6)
            {
                Destroy(toasts[0].rt.gameObject);
                toasts.RemoveAt(0);
            }
            const float toastW = 430f;
            float textLeft = icon != null ? 54f : 16f;
            float avail = toastW - textLeft - 14f;
            int perLine = Mathf.Max(1, Mathf.FloorToInt(avail / 23f));
            int lines = Mathf.Clamp(Mathf.CeilToInt(text.Length / (float)perLine), 1, 3);
            float h = lines * 29f + 18f;

            var rt = UIFactory.Rect(toastRoot, "Toast", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                Vector2.zero, new Vector2(toastW, h));
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = UIFactory.Sliced("UI/toast_bg", new Vector4(8, 8, 8, 8));
            bg.type = Image.Type.Sliced;
            bg.raycastTarget = false;
            var group = rt.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;

            if (icon != null)
            {
                var img = UIFactory.Image(rt, "Icon", icon, Color.white,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(13f, 0f), new Vector2(34f, 34f));
                img.preserveAspect = true;
                img.raycastTarget = false;
            }
            UIFactory.Text(rt, "Text", text, 22, Palette.ParchmentLight, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2((textLeft - 10f) * 0.5f, 0f), new Vector2(-(textLeft + 10f), -10f), font, shadow: true, lineSpacing: 1.02f);

            toasts.Add(new ToastEntry { rt = rt, group = group, born = Time.unscaledTime, h = h });
            LayoutToasts();
        }

        void LayoutToasts()
        {
            float y = 0f;
            for (int i = 0; i < toasts.Count; i++)
            {
                var t = toasts[i];
                t.rt.anchoredPosition = new Vector2(0f, y);
                y += t.h + 6f;
            }
        }

        public void ShowNotice(string title, string text)
        {
            if (noticeGo == null) return;
            bool hasTitle = !string.IsNullOrEmpty(title);
            noticeTitle.text = title ?? "";
            noticeText.text = text ?? "";
            noticeTitle.gameObject.SetActive(hasTitle);
            float titleH = hasTitle ? 34f : 0f;
            noticeText.rectTransform.offsetMin = new Vector2(22f, 12f);
            noticeText.rectTransform.offsetMax = new Vector2(-22f, -(12f + titleH));
            var rt = (RectTransform)noticeGo.transform;
            float textH = noticeText.preferredHeight;
            rt.sizeDelta = new Vector2(660f, 12f + titleH + textH + 14f);
            noticeGo.SetActive(true);
            noticeUntil = Time.unscaledTime + 7f;
        }

        public void ShowAreaTitle(string title)
        {
            if (areaTitle == null || string.IsNullOrEmpty(title)) return;
            areaTitle.text = title;
            areaStart = Time.unscaledTime;
            areaGroup.alpha = 0f;
        }

        /// <summary>世界坐标处飘出一行字（采集 / 钓鱼 / 战斗反馈用）。</summary>
        public void ShowFloatingText(Vector3 worldPos, string text, Color color)
        {
            if (floatRoot == null || Camera.main == null || string.IsNullOrEmpty(text)) return;
            Vector3 sp = Camera.main.WorldToScreenPoint(worldPos);
            if (sp.z < 0f) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(floatRoot, sp, null, out Vector2 local);
            var t = UIFactory.CenterText(floatRoot, "Float", text, 28, color, TextAnchor.MiddleCenter, local, new Vector2(460f, 40f), font, shadow: true, style: FontStyle.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var g = t.gameObject.AddComponent<CanvasGroup>();
            g.blocksRaycasts = false;
            g.interactable = false;
            floats.Add(new FloatEntry { rt = t.rectTransform, group = g, born = Time.unscaledTime, start = local });
        }

        /// <summary>换日横幅：大标题 + 副标题（生辰 / 祭典提示）。</summary>
        public void ShowDayBanner(string title, string sub)
        {
            if (dayBannerGo == null) return;
            dayBannerTitle.text = title ?? "";
            dayBannerSub.text = sub ?? "";
            dayBannerSub.gameObject.SetActive(!string.IsNullOrEmpty(sub));
            dayBannerStart = Time.unscaledTime;
            dayBannerGroup.alpha = 0f;
        }
    }
}
