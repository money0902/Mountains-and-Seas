using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>
    /// 标题页（星露谷式）：显示 4 个互相独立的存档槽位，可新建旅程 / 读取存档 / 删除存档。
    /// 运行时构建在 Main 场景的 UI Canvas 下，选择结果由 GameBootstrap 读取。
    /// </summary>
    public class TitleScreenUI : MonoBehaviour
    {
        class CardRefs
        {
            public int slot;
            public Text title;
            public Text info;
            public Button mainBtn;
            public Text mainLabel;
            public Button delBtn;
            public Text delLabel;
            public Image cardImg;
        }

        Font uiFont;
        Font storyFont;
        RectTransform root;
        readonly CardRefs[] cards = new CardRefs[SaveSlots.SlotCount];
        int pendingDelete = -1;
        bool chosen;

        public int ChosenSlot { get; private set; }
        public bool ChosenNew { get; private set; }

        public static TitleScreenUI Create(Transform canvas)
        {
            var go = new GameObject("TitleScreenUI");
            go.transform.SetParent(canvas, false);
            FontResolver.Apply(go.transform, AppFonts.UI, AppFonts.Story);
            var ts = go.AddComponent<TitleScreenUI>();
            ts.Build(go.transform);
            return ts;
        }

        void Build(Transform parent)
        {
            uiFont = AppFonts.UI;
            storyFont = AppFonts.Story;
            root = UIFactory.Rect(parent, "TitleRoot", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            UIFactory.FullImage(root, "BgDark", null, new Color(0.075f, 0.065f, 0.06f, 1f), raycast: true);
            // 墨色远山层叠
            UIFactory.CenterImage(root, "Band1", null, new Color(0.13f, 0.12f, 0.16f, 0.9f), new Vector2(0f, -330f), new Vector2(2600f, 460f));
            UIFactory.CenterImage(root, "Band2", null, new Color(0.10f, 0.115f, 0.12f, 0.95f), new Vector2(0f, -410f), new Vector2(2600f, 380f));
            UIFactory.CenterImage(root, "BandGold", null, new Color(0.56f, 0.44f, 0.26f, 0.35f), new Vector2(0f, -215f), new Vector2(2600f, 3f));

            // 题字
            var title = UIFactory.CenterText(root, "Title", "山 海 经 录", 128, Palette.GoldLight, TextAnchor.MiddleCenter,
                new Vector2(0f, 392f), new Vector2(1200f, 170f), storyFont, shadow: true, style: FontStyle.Bold);
            title.color = new Color(0.93f, 0.80f, 0.52f, 1f);
            UIFactory.CenterText(root, "SubTitle", "南 山 卷 · 录 师 手 札", 34, Palette.ParchmentLight, TextAnchor.MiddleCenter,
                new Vector2(0f, 288f), new Vector2(900f, 46f), storyFont, shadow: true);
            UIFactory.CenterText(root, "Intro", "一册旧书，一座归庐，十五位乡邻——择一处安放你的旅程。", 24, Palette.WithAlpha(Palette.Parchment, 0.72f), TextAnchor.MiddleCenter,
                new Vector2(0f, 240f), new Vector2(1100f, 38f), uiFont);

            // 2×2 存档卡
            float[] xs = { -372f, 372f };
            float[] ys = { 92f, -122f };
            for (int s = 0; s < SaveSlots.SlotCount; s++)
            {
                float x = xs[s % 2];
                float y = ys[s / 2];
                BuildCard(s, x, y);
            }

            UIFactory.CenterText(root, "FooterHint", "多存档互相独立 · 每日睡觉 / 过天 / 2:00 未睡晕倒时都会自动存档", 20, Palette.WithAlpha(Palette.Parchment, 0.6f), TextAnchor.MiddleCenter,
                new Vector2(0f, -272f), new Vector2(1200f, 30f), uiFont);

            UIFactory.Button(root, "QuitButton", "退 出 游 戏", new Vector2(230f, 60f), new Vector2(0.5f, 0.5f), new Vector2(0f, -388f), uiFont, 26, Palette.ParchmentLight, QuitGame, false, true);

            root.gameObject.SetActive(false);
        }

        void BuildCard(int slot, float x, float y)
        {
            var c = new CardRefs { slot = slot };
            var img = UIFactory.CenterImage(root, "SlotCard" + slot, UIFactory.Sliced("UI/panel", new Vector4(12, 12, 12, 12)), Color.white, new Vector2(x, y), new Vector2(712f, 200f), raycast: true);
            img.type = Image.Type.Sliced;
            c.cardImg = img;

            // 左侧编号印章
            var seal = UIFactory.CenterImage(img.transform, "Seal", null, new Color(0.66f, 0.22f, 0.17f, 0.92f), new Vector2(-292f, 0f), new Vector2(78f, 130f));
            seal.raycastTarget = false;
            UIFactory.CenterText(seal.transform, "SealLabel", SaveSlots.SlotNames[Mathf.Clamp(slot, 0, SaveSlots.SlotNames.Length - 1)], 46, Palette.ParchmentLight, TextAnchor.MiddleCenter,
                Vector2.zero, new Vector2(76f, 78f), storyFont, false, FontStyle.Bold);

            c.title = UIFactory.CenterText(img.transform, "Title", "", 30, Palette.Ink, TextAnchor.MiddleLeft, new Vector2(-24f, 52f), new Vector2(452f, 40f), uiFont, false, FontStyle.Bold);
            c.title.rectTransform.anchoredPosition = new Vector2(26f, 52f);
            c.info = UIFactory.CenterText(img.transform, "Info", "", 21, Palette.InkSoft, TextAnchor.UpperLeft, new Vector2(26f, -18f), new Vector2(452f, 76f), uiFont, false, FontStyle.Normal, 1.22f);

            c.mainBtn = UIFactory.Button(img.transform, "MainBtn", "读取旅程", new Vector2(168f, 56f), new Vector2(0.5f, 0.5f), new Vector2(252f, 36f), uiFont, 23, Palette.White, () => OnMain(slot), true, true);
            c.mainLabel = c.mainBtn.GetComponentInChildren<Text>();
            c.delBtn = UIFactory.Button(img.transform, "DelBtn", "删除", new Vector2(168f, 42f), new Vector2(0.5f, 0.5f), new Vector2(252f, -30f), uiFont, 19, Palette.InkSoft, () => OnDelete(slot), false);
            c.delLabel = c.delBtn.GetComponentInChildren<Text>();
            cards[slot] = c;
        }

        public void Show()
        {
            pendingDelete = -1;
            root.gameObject.SetActive(true);
            Refresh();
            AudioService.PlayBgm("bgm_spring_day");
        }

        public void Hide()
        {
            if (root != null) root.gameObject.SetActive(false);
        }

        void Refresh()
        {
            for (int s = 0; s < SaveSlots.SlotCount; s++)
            {
                var c = cards[s];
                if (c == null) continue;
                var d = SaveSlots.Peek(s);
                if (d == null)
                {
                    c.title.text = "空 存 档";
                    c.info.text = "还没有录师在这里留下足迹。\n从这里开始一段新的《山海经录》旅程。";
                    c.mainLabel.text = "开始新的旅程";
                    c.delBtn.gameObject.SetActive(false);
                    c.cardImg.color = new Color(0.94f, 0.92f, 0.88f, 0.92f);
                }
                else
                {
                    string nm = string.IsNullOrWhiteSpace(d.nickname) ? "拾遗" : d.nickname.Trim();
                    c.title.text = nm + " 的旅途";
                    VillagerService.SeasonDayOf(Mathf.Max(1, d.day), out int season, out int dos);
                    int beasts = 0;
                    if (d.flags != null)
                        for (int i = 0; i < d.flags.Length; i++)
                            if (d.flags[i] != null && d.flags[i].StartsWith("beast_")) beasts++;
                    string stage = d.isRegistered && d.hasCompletedPrologue
                        ? ("第 " + Mathf.Max(1, d.day) + " 天 · " + SeasonWeatherService.SeasonNames[Mathf.Clamp(season, 0, 3)] + "季第 " + dos + " 天　铜钱 " + Mathf.Max(0, d.coins) + " 文")
                        : "新旅程尚未启程";
                    c.info.text = stage + "\n已录异兽 " + beasts + " / 9　·　保存于 " + SaveSlots.SavedTimeText(s);
                    c.mainLabel.text = "读取旅程";
                    c.delBtn.gameObject.SetActive(true);
                    c.delLabel.text = pendingDelete == s ? "再点一次确认删除" : "删除";
                    c.delLabel.fontSize = pendingDelete == s ? 15 : 19;
                    c.delLabel.color = pendingDelete == s ? Palette.Vermilion : Palette.InkSoft;
                    c.cardImg.color = Color.white;
                }
            }
        }

        void OnMain(int slot)
        {
            if (chosen) return;
            pendingDelete = -1;
            ChosenSlot = slot;
            ChosenNew = !SaveSlots.Exists(slot);
            chosen = true;
            AudioService.PlaySfx("sfx_click");
        }

        void OnDelete(int slot)
        {
            if (chosen) return;
            if (pendingDelete != slot)
            {
                pendingDelete = slot;
                AudioService.PlaySfx("sfx_click", 0.7f);
                Refresh();
                return;
            }
            SaveSlots.DeleteSlot(slot);
            pendingDelete = -1;
            AudioService.PlaySfx("sfx_error", 0.5f);
            Refresh();
        }

        void QuitGame()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>在 GameBootstrap 里 yield return Run()，直到玩家选择了某个槽位。</summary>
        public IEnumerator Run()
        {
            if (root == null) Build(transform);
            chosen = false;
            ChosenSlot = 0;
            ChosenNew = true;
            Show();
            while (!chosen) yield return null;
            AudioService.PlaySfx("sfx_click");
            Hide();
        }
    }
}
