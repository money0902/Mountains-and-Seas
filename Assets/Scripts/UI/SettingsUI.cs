using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>Esc 设置页（星露谷式）：音量、全屏、文本速度、自动播放，以及继续游戏 / 回到标题 / 退出游戏。</summary>
    public class SettingsUI : MonoBehaviour
    {
        MapController map;
        Font font;
        RectTransform root;
        Slider bgmSlider;
        Slider sfxSlider;
        Text bgmValue;
        Text sfxValue;
        Text fullscreenLabel;
        Text textSpeedLabel;
        Text autoLabel;
        Text aiGiftLabel;
        Text battleDiffLabel;

        public bool IsOpen => root != null && root.gameObject.activeSelf;

        public void Bind(MapController controller) => map = controller;

        public void Build(Transform parent)
        {
            font = AppFonts.UI;
            root = UIFactory.Rect(parent, "SettingsPanel", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            var dim = UIFactory.FullImage(root, "Dim", null, new Color(0.05f, 0.04f, 0.03f, 0.62f), raycast: true);
            var dimBtn = dim.gameObject.AddComponent<Button>();
            dimBtn.transition = Selectable.Transition.None;
            dimBtn.onClick.AddListener(Close);

            var panelImg = UIFactory.CenterImage(root, "Panel", UIFactory.Sliced("UI/panel", new Vector4(12, 12, 12, 12)), Color.white,
                Vector2.zero, new Vector2(960f, 920f), raycast: true);
            panelImg.type = Image.Type.Sliced;
            var panel = panelImg.rectTransform;

            UIFactory.Text(panel, "Title", "设 置", 42, Palette.Ink, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(56f, -26f), new Vector2(520f, 54f), font, false, FontStyle.Bold);
            UIFactory.CenterImage(panel, "TitleDivider", PixelArt.UI("divider"), Palette.WithAlpha(Palette.Gold, 0.7f), new Vector2(0f, 406f), new Vector2(860f, 4f));
            UIFactory.Button(panel, "CloseButton", "×", new Vector2(52f, 52f), new Vector2(1f, 1f), new Vector2(-54f, -38f), font, 32, Palette.Ink, Close, false);

            // 音量
            MakeRowLabel(panel, "背 景 音 乐", 338f);
            bgmSlider = MakeSlider(panel, new Vector2(160f, 338f), 420f, v =>
            {
                GameSettings.BgmVolume = v;
                if (bgmValue != null) bgmValue.text = Mathf.RoundToInt(v * 100f) + "%";
            });
            bgmValue = UIFactory.CenterText(panel, "BgmValue", "", 24, Palette.Ink, TextAnchor.MiddleRight, new Vector2(338f, 338f), new Vector2(90f, 34f), font);

            MakeRowLabel(panel, "音 效 音 量", 262f);
            sfxSlider = MakeSlider(panel, new Vector2(160f, 262f), 420f, v =>
            {
                GameSettings.SfxVolume = v;
                if (sfxValue != null) sfxValue.text = Mathf.RoundToInt(v * 100f) + "%";
            });
            sfxValue = UIFactory.CenterText(panel, "SfxValue", "", 24, Palette.Ink, TextAnchor.MiddleRight, new Vector2(338f, 262f), new Vector2(90f, 34f), font);

            UIFactory.CenterImage(panel, "Rule1", PixelArt.UI("divider"), Palette.WithAlpha(Palette.Gold, 0.35f), new Vector2(0f, 220f), new Vector2(820f, 2f));

            // 开关行
            MakeRowLabel(panel, "全 屏 模 式", 180f);
            var fsBtn = UIFactory.Button(panel, "FullscreenBtn", "全屏：开", new Vector2(280f, 52f), new Vector2(0.5f, 0.5f), new Vector2(218f, 180f), font, 23, Palette.Ink, ToggleFullscreen, false);
            fullscreenLabel = fsBtn.GetComponentInChildren<Text>();

            MakeRowLabel(panel, "文本速度", 108f);
            var tsBtn = UIFactory.Button(panel, "TextSpeedBtn", "中", new Vector2(280f, 52f), new Vector2(0.5f, 0.5f), new Vector2(218f, 108f), font, 23, Palette.Ink, CycleTextSpeed, false);
            textSpeedLabel = tsBtn.GetComponentInChildren<Text>();

            MakeRowLabel(panel, "文游自动播放", 36f);
            var autoBtn = UIFactory.Button(panel, "AutoBtn", "自动播放：关", new Vector2(280f, 52f), new Vector2(0.5f, 0.5f), new Vector2(218f, 36f), font, 23, Palette.Ink, ToggleAuto, false);
            autoLabel = autoBtn.GetComponentInChildren<Text>();

            MakeRowLabel(panel, "AI 礼物台词", -36f);
            var giftBtn = UIFactory.Button(panel, "AiGiftBtn", "AI 礼物台词：关", new Vector2(280f, 52f), new Vector2(0.5f, 0.5f), new Vector2(218f, -36f), font, 21, Palette.Ink, ToggleAiGift, false);
            aiGiftLabel = giftBtn.GetComponentInChildren<Text>();
            UIFactory.CenterText(panel, "AiGiftHint", "（可选：送礼时让 AI 生成一句回应，需配置 ai_chat.json）", 18, Palette.InkSoft, TextAnchor.MiddleCenter,
                new Vector2(60f, -74f), new Vector2(700f, 26f), font);

            UIFactory.CenterImage(panel, "Rule2", PixelArt.UI("divider"), Palette.WithAlpha(Palette.Gold, 0.35f), new Vector2(0f, -108f), new Vector2(820f, 2f));

            // 战斗难度
            MakeRowLabel(panel, "战 斗 难 度", -150f);
            var diffBtn = UIFactory.Button(panel, "BattleDiffBtn", "难度：普通", new Vector2(280f, 52f), new Vector2(0.5f, 0.5f), new Vector2(218f, -150f), font, 23, Palette.Ink, ToggleBattleDifficulty, false);
            battleDiffLabel = diffBtn.GetComponentInChildren<Text>();
            UIFactory.CenterText(panel, "BattleDiffHint", "轻松：异兽伤害降低、落败不散失铜钱；普通：原版规则（落败散失一成铜钱）。", 18, Palette.InkSoft, TextAnchor.MiddleCenter,
                new Vector2(60f, -190f), new Vector2(820f, 26f), font);

            UIFactory.CenterImage(panel, "Rule3", PixelArt.UI("divider"), Palette.WithAlpha(Palette.Gold, 0.35f), new Vector2(0f, -228f), new Vector2(820f, 2f));
            UIFactory.CenterText(panel, "SaveHint", "每日睡醒、过天与 2:00 未睡晕倒后都会自动存档到当前存档槽。", 20, Palette.InkSoft, TextAnchor.MiddleCenter,
                new Vector2(0f, -256f), new Vector2(820f, 28f), font);

            UIFactory.Button(panel, "ResumeBtn", "继 续 游 戏", new Vector2(230f, 62f), new Vector2(0.5f, 0.5f), new Vector2(-250f, -360f), font, 27, Palette.White, Close, true, true);
            UIFactory.Button(panel, "TitleBtn", "回 到 标 题", new Vector2(230f, 62f), new Vector2(0.5f, 0.5f), new Vector2(0f, -360f), font, 27, Palette.Ink, ReturnToTitle, false);
            UIFactory.Button(panel, "QuitBtn", "退 出 游 戏", new Vector2(230f, 62f), new Vector2(0.5f, 0.5f), new Vector2(250f, -360f), font, 27, Palette.Ink, QuitGame, false);

            root.gameObject.SetActive(false);
        }

        void MakeRowLabel(Transform panel, string text, float y)
        {
            var t = UIFactory.CenterText(panel, "Label_" + text, text, 26, Palette.Ink, TextAnchor.MiddleLeft, new Vector2(-310f, y), new Vector2(240f, 40f), font, false, FontStyle.Bold);
            t.rectTransform.anchoredPosition = new Vector2(-300f, y);
        }

        Slider MakeSlider(Transform panel, Vector2 pos, float width, System.Action<float> onChange)
        {
            var sliderRt = UIFactory.CenterRect(panel, "Slider", pos, new Vector2(width, 30f));
            var bg = UIFactory.Rect(sliderRt, "Background", new Vector2(0f, 0.3f), new Vector2(1f, 0.7f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var bgImg = bg.gameObject.AddComponent<Image>();
            bgImg.color = new Color(0.35f, 0.29f, 0.22f, 0.55f);
            bgImg.raycastTarget = false;

            var fillArea = UIFactory.Rect(sliderRt, "Fill Area", new Vector2(0f, 0.3f), new Vector2(1f, 0.7f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            fillArea.offsetMin = new Vector2(6f, 0f);
            fillArea.offsetMax = new Vector2(-16f, 0f);
            var fill = UIFactory.Rect(fillArea, "Fill", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var fillImg = fill.gameObject.AddComponent<Image>();
            fillImg.color = new Color(0.73f, 0.57f, 0.29f, 0.95f);
            fillImg.raycastTarget = false;

            var handleArea = UIFactory.Rect(sliderRt, "Handle Slide Area", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            handleArea.offsetMin = new Vector2(10f, 0f);
            handleArea.offsetMax = new Vector2(-10f, 0f);
            var handle = UIFactory.Rect(handleArea, "Handle", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28f, 0f));
            var handleImg = handle.gameObject.AddComponent<Image>();
            handleImg.color = new Color(0.95f, 0.88f, 0.72f, 1f);
            handleImg.raycastTarget = true;

            var s = sliderRt.gameObject.AddComponent<Slider>();
            s.fillRect = fill;
            s.handleRect = handle;
            s.targetGraphic = handleImg;
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = 0f;
            s.maxValue = 1f;
            s.wholeNumbers = false;
            s.onValueChanged.AddListener(v => onChange(v));
            return s;
        }

        public void Open()
        {
            if (root == null) return;
            GameSettings.Load();
            root.gameObject.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            if (root == null || !root.gameObject.activeSelf) return;
            GameSettings.Save();
            root.gameObject.SetActive(false);
            if (map != null) map.OnSettingsClosed();
        }

        void Refresh()
        {
            var d = GameSettings.Data;
            if (bgmSlider != null) bgmSlider.SetValueWithoutNotify(d.bgmVolume);
            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(d.sfxVolume);
            if (bgmValue != null) bgmValue.text = Mathf.RoundToInt(d.bgmVolume * 100f) + "%";
            if (sfxValue != null) sfxValue.text = Mathf.RoundToInt(d.sfxVolume * 100f) + "%";
            if (fullscreenLabel != null) fullscreenLabel.text = d.fullscreen ? "全屏：开" : "全屏：关";
            if (textSpeedLabel != null) textSpeedLabel.text = "文本速度：" + GameSettings.TextSpeedName;
            if (autoLabel != null) autoLabel.text = d.autoPlay ? "自动播放：开" : "自动播放：关";
            if (aiGiftLabel != null) aiGiftLabel.text = d.aiGiftLines ? "AI 礼物台词：开" : "AI 礼物台词：关";
            if (battleDiffLabel != null) battleDiffLabel.text = "难度：" + GameSettings.BattleDifficultyName;
        }

        void ToggleFullscreen()
        {
            var d = GameSettings.Data;
            d.fullscreen = !d.fullscreen;
            GameSettings.ApplyDisplay();
            GameSettings.Save();
            Refresh();
        }

        void CycleTextSpeed()
        {
            GameSettings.TextSpeed = (GameSettings.Data.textSpeed + 1) % 3;
            Refresh();
        }

        void ToggleAuto()
        {
            GameSettings.AutoPlay = !GameSettings.AutoPlay;
            Refresh();
        }

        void ToggleAiGift()
        {
            GameSettings.AiGiftLines = !GameSettings.AiGiftLines;
            Refresh();
        }

        void ToggleBattleDifficulty()
        {
            GameSettings.BattleDifficulty = GameSettings.BattleDifficulty == 0 ? 1 : 0;
            Refresh();
        }

        void ReturnToTitle()
        {
            GameSettings.Save();
            root.gameObject.SetActive(false);
            if (map != null) map.ReturnToTitle();
        }

        void QuitGame()
        {
            GameSettings.Save();
            root.gameObject.SetActive(false);
            if (map != null) map.QuitFromSettings();
        }
    }
}
