using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>
    /// 录师名帖（角色创建）：昵称、性别、发型、发色、衣色、肤色，左侧像素小人实时预览。
    /// 确认后写入 GameStateManager（isRegistered = true）并保存。
    /// 整套界面由 Build() 烘焙在 Main 场景的 UI Canvas 下，可在编辑器里直接改布局 / 颜色 / 文字。
    /// </summary>
    public class CreationScreen : MonoBehaviour
    {
        static readonly Color[] HairColors =
        {
            new Color32(43, 43, 51, 255), new Color32(107, 66, 38, 255), new Color32(232, 197, 106, 255),
            new Color32(192, 74, 58, 255), new Color32(127, 183, 217, 255), new Color32(138, 107, 181, 255),
            new Color32(95, 158, 110, 255), new Color32(232, 230, 223, 255)
        };
        static readonly string[] HairColorNames = { "墨黑", "栗棕", "麦金", "朱红", "霜蓝", "紫藤", "青苔", "雪白" };

        static readonly Color[] OutfitColors =
        {
            new Color32(62, 90, 138, 255), new Color32(184, 69, 47, 255), new Color32(63, 138, 122, 255),
            new Color32(122, 63, 99, 255), new Color32(201, 154, 63, 255), new Color32(79, 122, 69, 255),
            new Color32(232, 226, 212, 255), new Color32(58, 58, 68, 255)
        };
        static readonly string[] OutfitColorNames = { "靛青", "朱砂", "竹青", "梅紫", "秋香", "松绿", "素白", "玄墨" };

        static readonly Color[] SkinColors =
        {
            new Color32(242, 201, 160, 255), new Color32(214, 155, 108, 255), new Color32(168, 107, 69, 255)
        };
        static readonly string[] SkinColorNames = { "白皙", "小麦", "蜜色" };

        static readonly string[] HairStyleNames = { "短发", "波波头", "马尾", "长发" };
        static readonly int[] AnimSequence = { 1, 0, 2, 0 };

        [Header("界面引用（烘焙时已接好）")]
        [SerializeField] RectTransform root;
        [SerializeField] CanvasGroup group;
        [SerializeField] Image previewBody;
        [SerializeField] Image previewOutfit;
        [SerializeField] Image previewHair;
        [SerializeField] Text namePlateText;
        [SerializeField] InputField nameInput;
        [SerializeField] Button[] genderButtons;
        [SerializeField] Button[] hairButtons;
        [SerializeField] Image[] hairSwatches;
        [SerializeField] Image[] hairRings;
        [SerializeField] Image[] outfitSwatches;
        [SerializeField] Image[] outfitRings;
        [SerializeField] Image[] skinSwatches;
        [SerializeField] Image[] skinRings;
        [SerializeField] Text hairColorLabel;
        [SerializeField] Text outfitColorLabel;
        [SerializeField] Text skinColorLabel;
        [SerializeField] Button randomButton;
        [SerializeField] Button confirmButton;

        GameStateManager state;
        int gender, skin, hairStyle, hairColor, outfitColor;
        int animFrame, animStep;
        float animTimer;
        bool confirmed;
        bool bound;

        // ------------------------------------------------------------ 烘焙用：把整套界面搭出来
        public static CreationScreen Build(Transform canvas, Font uiFont, Font storyFont)
        {
            var rt = UIFactory.Rect(canvas, "CreationScreen", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var screen = rt.gameObject.AddComponent<CreationScreen>();
            screen.root = rt;
            screen.group = rt.gameObject.AddComponent<CanvasGroup>();
            screen.group.alpha = 1f;

            UIFactory.FullImage(rt, "Paper", PixelArt.UI("paper_bg"), Color.white, raycast: true);

            // 标题
            UIFactory.CenterImage(rt, "Title", PixelArt.UI("title_creation"), Color.white, new Vector2(0f, 448f), new Vector2(608f, 104f));
            UIFactory.CenterText(rt, "Subtitle", "写下名号，择定样貌 —— 这页名帖将随你走进山海", 28, Palette.InkSoft,
                TextAnchor.MiddleCenter, new Vector2(0f, 372f), new Vector2(1100f, 36f), uiFont, false);

            // 主面板
            var panel = UIFactory.Image(rt, "Panel", UIFactory.Sliced("UI/panel", new Vector4(12, 12, 12, 12)), Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -72f),
                new Vector2(1500f, 770f), raycast: true);
            panel.type = Image.Type.Sliced;

            screen.BuildPreview(panel.transform, uiFont);
            screen.BuildForm(panel.transform, uiFont);
            return screen;
        }

        void BuildPreview(Transform panel, Font uiFont)
        {
            var frame = UIFactory.CenterImage(panel, "PreviewFrame", PixelArt.UI("preview_frame"), Color.white,
                new Vector2(-500f, 8f), new Vector2(400f, 600f));

            UIFactory.CenterImage(frame.transform, "InkGlow", PixelArt.UI("ink_circle"), new Color(1f, 1f, 1f, 0.55f),
                new Vector2(0f, 36f), new Vector2(300f, 300f));
            UIFactory.CenterImage(frame.transform, "FootShadow", PixelArt.UI("ink_circle"), new Color(0.17f, 0.13f, 0.10f, 0.30f),
                new Vector2(0f, -198f), new Vector2(200f, 38f));

            const float scale = 12.5f;
            var size = new Vector2(16f * scale, 24f * scale);
            var pos = new Vector2(0f, -198f);
            var anchor = new Vector2(0.5f, 0.5f);
            var pivot = new Vector2(0.5f, 0f);

            previewBody = UIFactory.Image(frame.transform, "Body", null, Color.white, anchor, anchor, pivot, pos, size);
            previewOutfit = UIFactory.Image(frame.transform, "Outfit", null, Color.white, anchor, anchor, pivot, pos, size);
            previewHair = UIFactory.Image(frame.transform, "Hair", null, Color.white, anchor, anchor, pivot, pos, size);

            // 名牌
            var plate = UIFactory.Image(frame.transform, "NamePlate", UIFactory.Sliced("UI/name_plate", new Vector4(10, 10, 10, 10)),
                Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -264f), new Vector2(270f, 50f));
            plate.type = Image.Type.Sliced;
            namePlateText = UIFactory.StretchText(plate.transform, "Name", "拾遗", 28, Palette.GoldLight,
                TextAnchor.MiddleCenter, uiFont, new Vector4(12f, 2f, 12f, 2f), false, FontStyle.Bold);
            namePlateText.horizontalOverflow = HorizontalWrapMode.Wrap;
            namePlateText.resizeTextForBestFit = true;
            namePlateText.resizeTextMinSize = 16;
            namePlateText.resizeTextMaxSize = 28;
        }

        void BuildForm(Transform panel, Font uiFont)
        {
            const float labelX = -225f;

            // 名号
            AddLabel(panel, "名号", labelX, 300f, uiFont);
            nameInput = UIFactory.Input(panel, "NicknameInput", "拾遗", "请输入名号（最多 12 字）",
                new Vector2(760f, 64f), new Vector2(0.5f, 0.5f), new Vector2(310f, 300f), uiFont, 30);

            // 性别
            AddLabel(panel, "性别", labelX, 214f, uiFont);
            genderButtons = new Button[2];
            genderButtons[0] = UIFactory.Button(panel, "GenderMale", "男", new Vector2(190f, 56f), new Vector2(0.5f, 0.5f),
                new Vector2(25f, 214f), uiFont, 28, Palette.Ink, null, false, true);
            genderButtons[1] = UIFactory.Button(panel, "GenderFemale", "女", new Vector2(190f, 56f), new Vector2(0.5f, 0.5f),
                new Vector2(231f, 214f), uiFont, 28, Palette.Ink, null, false, true);

            // 发型
            AddLabel(panel, "发型", labelX, 130f, uiFont);
            hairButtons = new Button[4];
            for (int i = 0; i < 4; i++)
            {
                hairButtons[i] = UIFactory.Button(panel, "Hair" + i, HairStyleNames[i], new Vector2(178f, 54f),
                    new Vector2(0.5f, 0.5f), new Vector2(19f + i * 194f, 130f), uiFont, 26, Palette.Ink, null, false, true);
            }

            // 发色
            AddLabel(panel, "发色", labelX, 38f, uiFont);
            hairSwatches = new Image[8];
            hairRings = new Image[8];
            for (int i = 0; i < 8; i++)
                hairSwatches[i] = MakeSwatch(panel, "HairColor" + i, HairColors[i], SwatchPos(i, 38f), out hairRings[i]);
            hairColorLabel = UIFactory.CenterText(panel, "HairColorLabel", "", 28, Palette.InkSoft, TextAnchor.MiddleLeft,
                new Vector2(600f, 38f), new Vector2(180f, 48f), uiFont, false, FontStyle.Bold);

            // 衣色
            AddLabel(panel, "衣色", labelX, -52f, uiFont);
            outfitSwatches = new Image[8];
            outfitRings = new Image[8];
            for (int i = 0; i < 8; i++)
                outfitSwatches[i] = MakeSwatch(panel, "OutfitColor" + i, OutfitColors[i], SwatchPos(i, -52f), out outfitRings[i]);
            outfitColorLabel = UIFactory.CenterText(panel, "OutfitColorLabel", "", 28, Palette.InkSoft, TextAnchor.MiddleLeft,
                new Vector2(600f, -52f), new Vector2(180f, 48f), uiFont, false, FontStyle.Bold);

            // 肤色
            AddLabel(panel, "肤色", labelX, -142f, uiFont);
            skinSwatches = new Image[3];
            skinRings = new Image[3];
            for (int i = 0; i < 3; i++)
                skinSwatches[i] = MakeSwatch(panel, "SkinColor" + i, SkinColors[i], SwatchPos(i, -142f), out skinRings[i]);
            skinColorLabel = UIFactory.CenterText(panel, "SkinColorLabel", "", 28, Palette.InkSoft, TextAnchor.MiddleLeft,
                new Vector2(600f, -142f), new Vector2(180f, 48f), uiFont, false, FontStyle.Bold);

            // 分隔线
            UIFactory.CenterImage(panel, "Divider", PixelArt.UI("divider"), new Color(1f, 1f, 1f, 0.85f),
                new Vector2(200f, -196f), new Vector2(960f, 10f));

            // 底部按钮
            randomButton = UIFactory.Button(panel, "RandomButton", "随 机", new Vector2(220f, 64f), new Vector2(0.5f, 0.5f),
                new Vector2(170f, -300f), uiFont, 30, Palette.Ink, null, false);
            confirmButton = UIFactory.Button(panel, "ConfirmButton", "确认登记", new Vector2(320f, 70f), new Vector2(0.5f, 0.5f),
                new Vector2(490f, -300f), uiFont, 32, Palette.White, null, true, true);
        }

        Text AddLabel(Transform parent, string label, float x, float y, Font font)
            => UIFactory.CenterText(parent, "Label_" + label, label, 30, Palette.InkSoft, TextAnchor.MiddleLeft,
                new Vector2(x, y), new Vector2(120f, 48f), font, false, FontStyle.Bold);

        static Vector2 SwatchPos(int index, float y) => new Vector2(-42f + index * 70f, y);

        static Image MakeSwatch(Transform parent, string name, Color color, Vector2 pos, out Image ring)
        {
            var swatch = UIFactory.Image(parent, name, null, color, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), pos, new Vector2(56f, 56f), raycast: true);

            var btn = swatch.gameObject.AddComponent<Button>();
            btn.targetGraphic = swatch;
            btn.transition = Selectable.Transition.ColorTint;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.97f, 0.90f, 1f);
            colors.pressedColor = new Color(0.80f, 0.78f, 0.74f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.06f;
            colors.colorMultiplier = 1f;
            btn.colors = colors;

            var frame = UIFactory.FullImage(swatch.transform, "Frame", UIFactory.Sliced("UI/swatch_frame", new Vector4(6, 6, 6, 6)),
                new Color(1f, 1f, 1f, 0.9f));
            frame.type = Image.Type.Sliced;
            frame.raycastTarget = false;

            var ringSprite = UIFactory.Sliced("UI/swatch_frame", new Vector4(6, 6, 6, 6));
            ring = UIFactory.CenterImage(swatch.transform, "Ring", ringSprite, Palette.Gold, Vector2.zero, new Vector2(70f, 70f));
            ring.type = Image.Type.Sliced;
            ring.raycastTarget = false;
            ring.enabled = false;
            return swatch;
        }

        // ------------------------------------------------------------ 播放
        public IEnumerator Run()
        {
            if (root == null) yield break;
            state = GameStateManager.EnsureInstance();
            Bind();

            gender = Mathf.Clamp(state.gender, 0, 1);
            skin = Mathf.Clamp(state.skin, 0, 2);
            hairStyle = Mathf.Clamp(state.hairStyle, 0, 3);
            hairColor = Mathf.Clamp(state.hairColor, 0, 7);
            outfitColor = Mathf.Clamp(state.outfitColor, 0, 7);
            confirmed = false;
            animFrame = 0;
            animStep = 0;
            animTimer = 0f;

            root.gameObject.SetActive(true);
            group.alpha = 0f;
            string nick = string.IsNullOrWhiteSpace(state.nickname) ? "拾遗" : state.nickname;
            if (nameInput != null) nameInput.text = nick;
            UpdateNamePlate(nick);
            RefreshPreview();
            RefreshSelection();

            // 淡入
            float t = 0f;
            while (t < 0.3f)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(t / 0.3f);
                yield return null;
            }
            group.alpha = 1f;

            while (!confirmed) yield return null;

            // 淡出
            t = 0f;
            while (t < 0.25f)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = 1f - Mathf.Clamp01(t / 0.25f);
                yield return null;
            }
            group.alpha = 0f;
            root.gameObject.SetActive(false);
        }

        void Bind()
        {
            if (bound) return;
            bound = true;
            if (nameInput != null)
            {
                nameInput.onValueChanged.AddListener(UpdateNamePlate);
                nameInput.onEndEdit.AddListener(v => UpdateNamePlate(nameInput != null ? nameInput.text : v));
            }
            if (genderButtons != null)
            {
                for (int i = 0; i < genderButtons.Length; i++)
                {
                    int idx = i;
                    if (genderButtons[i] != null) genderButtons[i].onClick.AddListener(() => SelectGender(idx));
                }
            }
            if (hairButtons != null)
            {
                for (int i = 0; i < hairButtons.Length; i++)
                {
                    int idx = i;
                    if (hairButtons[i] != null) hairButtons[i].onClick.AddListener(() => SelectHair(idx));
                }
            }
            BindSwatches(hairSwatches, SelectHairColor);
            BindSwatches(outfitSwatches, SelectOutfitColor);
            BindSwatches(skinSwatches, SelectSkin);
            if (randomButton != null) randomButton.onClick.AddListener(Randomize);
            if (confirmButton != null) confirmButton.onClick.AddListener(Confirm);
        }

        static void BindSwatches(Image[] swatches, System.Action<int> onPick)
        {
            if (swatches == null) return;
            for (int i = 0; i < swatches.Length; i++)
            {
                int idx = i;
                var btn = swatches[i] != null ? swatches[i].GetComponent<Button>() : null;
                if (btn != null) btn.onClick.AddListener(() => onPick(idx));
            }
        }

        void SelectGender(int value) { gender = value; RefreshPreview(); RefreshSelection(); }
        void SelectHair(int value) { hairStyle = value; RefreshPreview(); RefreshSelection(); }
        void SelectHairColor(int value) { hairColor = value; RefreshPreview(); RefreshSelection(); }
        void SelectOutfitColor(int value) { outfitColor = value; RefreshPreview(); RefreshSelection(); }
        void SelectSkin(int value) { skin = value; RefreshPreview(); RefreshSelection(); }

        // ------------------------------------------------------------ 刷新
        void RefreshPreview()
        {
            if (previewBody == null) return;
            previewBody.sprite = PixelArt.Body(gender, skin, 0, animFrame);
            previewOutfit.sprite = PixelArt.Outfit(gender, outfitColor, 0, animFrame);
            previewHair.sprite = PixelArt.Hair(hairStyle, hairColor, 0);
        }

        void RefreshSelection()
        {
            if (genderButtons != null)
            {
                if (genderButtons.Length > 0) StyleButton(genderButtons[0], gender == 0);
                if (genderButtons.Length > 1) StyleButton(genderButtons[1], gender == 1);
            }
            if (hairButtons != null)
                for (int i = 0; i < hairButtons.Length && i < 4; i++) StyleButton(hairButtons[i], hairStyle == i);

            if (hairSwatches != null && hairRings != null)
                for (int i = 0; i < hairSwatches.Length; i++) SetSwatch(hairSwatches[i], hairRings[i], hairColor == i);
            if (outfitSwatches != null && outfitRings != null)
                for (int i = 0; i < outfitSwatches.Length; i++) SetSwatch(outfitSwatches[i], outfitRings[i], outfitColor == i);
            if (skinSwatches != null && skinRings != null)
                for (int i = 0; i < skinSwatches.Length; i++) SetSwatch(skinSwatches[i], skinRings[i], skin == i);

            if (hairColorLabel != null) hairColorLabel.text = HairColorNames[Mathf.Clamp(hairColor, 0, 7)];
            if (outfitColorLabel != null) outfitColorLabel.text = OutfitColorNames[Mathf.Clamp(outfitColor, 0, 7)];
            if (skinColorLabel != null) skinColorLabel.text = SkinColorNames[Mathf.Clamp(skin, 0, 2)];
        }

        static void StyleButton(Button btn, bool selected)
        {
            if (btn == null) return;
            var img = btn.targetGraphic as Image;
            if (img != null) img.sprite = UIFactory.Sliced(selected ? "UI/btn_primary" : "UI/btn", new Vector4(10, 10, 10, 10));
            var label = btn.GetComponentInChildren<Text>(true);
            if (label != null) label.color = selected ? Palette.White : Palette.Ink;
        }

        static void SetSwatch(Image swatch, Image ring, bool selected)
        {
            if (swatch == null) return;
            if (ring != null) ring.enabled = selected;
            swatch.rectTransform.localScale = Vector3.one * (selected ? 1.12f : 1f);
        }

        void UpdateNamePlate(string value)
        {
            if (namePlateText == null) return;
            string nick = string.IsNullOrWhiteSpace(value) ? "拾遗" : value.Trim();
            namePlateText.text = nick;
        }

        // ------------------------------------------------------------ 操作
        void Randomize()
        {
            gender = UnityEngine.Random.Range(0, 2);
            skin = UnityEngine.Random.Range(0, 3);
            hairStyle = UnityEngine.Random.Range(0, 4);
            hairColor = UnityEngine.Random.Range(0, 8);
            outfitColor = UnityEngine.Random.Range(0, 8);
            RefreshPreview();
            RefreshSelection();
        }

        void Confirm()
        {
            if (confirmed) return;
            state = state != null ? state : GameStateManager.EnsureInstance();
            string nick = nameInput != null ? nameInput.text.Trim() : "";
            if (string.IsNullOrEmpty(nick)) nick = "拾遗";

            confirmed = true;
            state.nickname = nick;
            state.gender = gender;
            state.skin = skin;
            state.hairStyle = hairStyle;
            state.hairColor = hairColor;
            state.outfitColor = outfitColor;
            state.hasSeenIntro = true;
            state.isRegistered = true;
            state.Save();
            if (nameInput != null) nameInput.DeactivateInputField();
        }

        void Update()
        {
            if (root == null || !root.gameObject.activeInHierarchy) return;

            // 预览小人原地踏步
            animTimer += Time.unscaledDeltaTime;
            if (animTimer >= 0.24f)
            {
                animTimer = 0f;
                animStep = (animStep + 1) % AnimSequence.Length;
                animFrame = AnimSequence[animStep];
                RefreshPreview();
            }

            if (!confirmed && nameInput != null && nameInput.isFocused &&
                (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
                Confirm();
        }
    }
}
