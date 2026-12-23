using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>
    /// 星露谷式任务日志：HUD 右侧小任务面板点击（或按 J）打开。
    /// 分类：全部 / 主线 / 委托 / 异兽 / 好感 / 食谱；左侧分页列表，右侧详情卡。
    /// </summary>
    public class QuestLogUI : MonoBehaviour
    {
        const int PageSize = 7;
        const float DetailHeight = 612f;

        class Row
        {
            public GameObject go;
            public Image bg;
            public Text title;
            public Text cat;
            public Text status;
            public Button btn;
        }

        MapController map;
        Font font;
        RectTransform root;
        RectTransform listRoot;
        RectTransform detail;
        Text pageText;
        Text catText;
        Text titleText;
        Text descText;
        Text objLabel;
        Text objText;
        Text hintText;
        Text statusText;
        Button prevBtn, nextBtn;
        readonly Row[] rows = new Row[PageSize];
        readonly List<Button> tabBtns = new List<Button>();

        string category = QuestLogService.CatAll;
        int page;
        int selected;
        List<QuestEntry> filtered = new List<QuestEntry>();

        public bool IsOpen => root != null && root.gameObject.activeSelf;

        public void Build(Transform parent)
        {
            font = AppFonts.UI;
            root = UIFactory.Rect(parent, "QuestLogPanel", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            UIFactory.FullImage(root, "Dim", null, new Color(0.05f, 0.04f, 0.03f, 0.62f), raycast: true);

            var panelImg = UIFactory.CenterImage(root, "Panel", UIFactory.Sliced("UI/panel", new Vector4(12, 12, 12, 12)),
                Color.white, Vector2.zero, new Vector2(1360f, 820f), raycast: true);
            panelImg.type = Image.Type.Sliced;
            var panel = panelImg.rectTransform;

            UIFactory.Text(panel, "Title", "任务日志", 40, Palette.Ink, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -14f), new Vector2(220f, 50f), font, false, FontStyle.Bold);
            UIFactory.Text(panel, "Sub", "剧情 · 村长托付 · 公告栏委托 · 异兽 · 心事件 · 食谱 —— 点条目看详情，按 J / Esc 关闭", 19, Palette.InkSoft, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(272f, -26f), new Vector2(980f, 30f), font);
            UIFactory.Button(panel, "CloseButton", "×", new Vector2(52f, 52f), new Vector2(1f, 1f), new Vector2(-48f, -30f), font, 32, Palette.Ink, Close, false);

            // 分类页签
            for (int i = 0; i < QuestLogService.Categories.Length; i++)
            {
                string cat = QuestLogService.Categories[i];
                var b = UIFactory.Button(panel, "Tab_" + cat, QuestLogService.CategoryNames[i], new Vector2(136f, 44f),
                    new Vector2(0f, 1f), new Vector2(116f + i * 146f, -100f), font, 24, Palette.Ink, () => SetCategory(cat), false);
                tabBtns.Add(b);
            }

            // 左侧列表
            listRoot = UIFactory.Rect(panel, "List", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            listRoot.offsetMin = new Vector2(44f, 88f);
            listRoot.offsetMax = new Vector2(-756f, -150f);

            for (int i = 0; i < rows.Length; i++)
            {
                var r = new Row();
                var bg = UIFactory.Image(listRoot, "Row" + i, PixelArt.Hud("slot"), new Color(1f, 1f, 1f, 0.55f),
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -i * 79f), new Vector2(0f, 72f));
                bg.type = Image.Type.Sliced;
                bg.raycastTarget = true;
                r.bg = bg;
                r.btn = bg.gameObject.AddComponent<Button>();
                r.btn.targetGraphic = bg;
                r.btn.transition = Selectable.Transition.ColorTint;
                var colors = r.btn.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1f, 0.95f, 0.84f, 1f);
                colors.pressedColor = new Color(0.82f, 0.76f, 0.66f, 1f);
                colors.selectedColor = Color.white;
                r.btn.colors = colors;
                int idx = i;
                r.btn.onClick.AddListener(() => { AudioService.PlaySfx("sfx_click", 0.7f); SelectRow(idx); });
                r.go = bg.gameObject;
                r.title = UIFactory.Text(bg.transform, "Title", "", 26, Palette.Ink, TextAnchor.MiddleLeft,
                    new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(22f, 10f), new Vector2(-130f, -14f), font, false, FontStyle.Bold);
                r.title.rectTransform.offsetMin = new Vector2(22f, 8f);
                r.title.rectTransform.offsetMax = new Vector2(-190f, -10f);
                r.cat = UIFactory.Text(bg.transform, "Cat", "", 19, Palette.InkSoft, TextAnchor.MiddleRight,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-114f, 0f), new Vector2(60f, 30f), font);
                r.status = UIFactory.Text(bg.transform, "Status", "", 18, Palette.InkSoft, TextAnchor.MiddleRight,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(94f, 30f), font, false, FontStyle.Bold);
                rows[i] = r;
            }

            prevBtn = UIFactory.Button(listRoot, "Prev", "‹ 上一页", new Vector2(140f, 38f), new Vector2(0f, 0f), new Vector2(84f, 19f), font, 21, Palette.Ink, () => TurnPage(-1), false);
            nextBtn = UIFactory.Button(listRoot, "Next", "下一页 ›", new Vector2(140f, 38f), new Vector2(1f, 0f), new Vector2(-84f, 19f), font, 21, Palette.Ink, () => TurnPage(1), false);
            pageText = UIFactory.Text(listRoot, "Page", "", 21, Palette.InkSoft, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 19f), new Vector2(260f, 30f), font);

            // 右侧详情卡
            var detailImg = UIFactory.Image(panel, "Detail", PixelArt.Hud("slot"), new Color(1f, 1f, 1f, 0.55f),
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, raycast: false);
            detailImg.type = Image.Type.Sliced;
            detail = detailImg.rectTransform;
            detail.offsetMin = new Vector2(628f, 64f);
            detail.offsetMax = new Vector2(-44f, -144f);

            catText = UIFactory.Text(detail, "Cat", "", 22, Palette.InkSoft, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -22f), new Vector2(320f, 30f), font);
            statusText = UIFactory.Text(detail, "Status", "", 24, Palette.InkSoft, TextAnchor.MiddleRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -22f), new Vector2(200f, 34f), font, false, FontStyle.Bold);
            titleText = UIFactory.Text(detail, "Title", "", 34, Palette.Ink, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -58f), new Vector2(612f, 84f), font, false, FontStyle.Bold, 1.15f);
            descText = UIFactory.Text(detail, "Desc", "", 23, Palette.InkSoft, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -150f), new Vector2(612f, 128f), font, false, FontStyle.Normal, 1.3f);
            objLabel = UIFactory.Text(detail, "ObjLabel", "目标与进度", 23, new Color(0.62f, 0.42f, 0.12f), TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -288f), new Vector2(612f, 30f), font, false, FontStyle.Bold);
            objText = UIFactory.Text(detail, "Obj", "", 24, Palette.Ink, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36f, -324f), new Vector2(612f, 118f), font, false, FontStyle.Normal, 1.3f);
            hintText = UIFactory.Text(detail, "Hint", "", 22, Palette.InkSoft, TextAnchor.UpperLeft,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(36f, 30f), new Vector2(612f, 110f), font, false, FontStyle.Normal, 1.3f);

            root.gameObject.SetActive(false);
        }

        public void Bind(MapController controller) => map = controller;

        public void Open()
        {
            if (root == null) return;
            root.SetAsLastSibling();
            root.gameObject.SetActive(true);
            Refresh();
            if (map != null) map.OnPanelChanged();
        }

        public void Close()
        {
            if (root == null) return;
            root.gameObject.SetActive(false);
            if (map != null) map.OnPanelChanged();
        }

        public void SetCategory(string cat)
        {
            category = cat;
            page = 0;
            selected = 0;
            Refresh();
        }

        void SelectRow(int rowIndex)
        {
            int entryIndex = page * PageSize + rowIndex;
            if (entryIndex < 0 || entryIndex >= filtered.Count) return;
            selected = entryIndex;
            RefreshDetail();
            RefreshRowColors();
        }

        void TurnPage(int delta)
        {
            int pageCount = Mathf.Max(1, Mathf.CeilToInt(filtered.Count / (float)PageSize));
            int np = Mathf.Clamp(page + delta, 0, pageCount - 1);
            if (np == page) return;
            page = np;
            selected = page * PageSize;
            Refresh();
        }

        public void Refresh()
        {
            if (root == null || !root.gameObject.activeSelf) return;

            var all = QuestLogService.BuildAll();
            filtered = QuestLogService.Filter(all, category);
            int pageCount = Mathf.Max(1, Mathf.CeilToInt(filtered.Count / (float)PageSize));
            page = Mathf.Clamp(page, 0, pageCount - 1);
            if (selected < page * PageSize || selected >= Mathf.Min(filtered.Count, (page + 1) * PageSize))
                selected = Mathf.Min(page * PageSize, Mathf.Max(0, filtered.Count - 1));

            for (int i = 0; i < tabBtns.Count; i++)
            {
                bool active = QuestLogService.Categories[i] == category;
                var c = tabBtns[i].colors;
                Color tint = active ? new Color(0.93f, 0.78f, 0.46f, 1f) : Color.white;
                c.normalColor = tint;
                c.selectedColor = tint;
                c.highlightedColor = active ? tint : new Color(1f, 0.95f, 0.84f, 1f);
                tabBtns[i].colors = c;
                if (tabBtns[i].targetGraphic != null) tabBtns[i].targetGraphic.CrossFadeColor(tint, 0f, true, true);
            }

            for (int i = 0; i < rows.Length; i++)
            {
                int entryIndex = page * PageSize + i;
                bool show = entryIndex < filtered.Count;
                if (rows[i].go.activeSelf != show) rows[i].go.SetActive(show);
                if (!show) continue;
                var e = filtered[entryIndex];
                rows[i].title.text = e.title;
                rows[i].cat.text = e.categoryName;
                rows[i].status.text = e.statusText;
                rows[i].status.color = StatusColor(e.status);
            }

            pageText.text = filtered.Count == 0 ? "暂无条目" : "第 " + (page + 1) + " / " + pageCount + " 页　·　共 " + filtered.Count + " 条";
            prevBtn.interactable = page > 0;
            nextBtn.interactable = page < pageCount - 1;

            RefreshRowColors();
            RefreshDetail();
        }

        void RefreshRowColors()
        {
            for (int i = 0; i < rows.Length; i++)
            {
                int entryIndex = page * PageSize + i;
                bool sel = entryIndex == selected && entryIndex < filtered.Count;
                var btn = rows[i].btn;
                if (btn == null) continue;
                Color tint = sel ? new Color(1f, 0.90f, 0.66f, 1f) : Color.white;
                var c = btn.colors;
                c.normalColor = tint;
                c.selectedColor = tint;
                btn.colors = c;
                if (btn.targetGraphic != null) btn.targetGraphic.CrossFadeColor(tint, 0f, true, true);
            }
        }

        static Color StatusColor(int status)
        {
            switch (status)
            {
                case 3: return new Color(0.36f, 0.50f, 0.30f);
                case 2: return new Color(0.72f, 0.38f, 0.14f);
                case 0: return Palette.InkLight;
                default: return new Color(0.40f, 0.36f, 0.30f);
            }
        }

        void RefreshDetail()
        {
            const float x = 36f, w = 612f;
            if (selected < 0 || selected >= filtered.Count)
            {
                titleText.text = "暂无任务";
                descText.text = "";
                objLabel.text = "";
                objText.text = "";
                hintText.text = "";
                catText.text = "";
                statusText.text = "";
                return;
            }
            var e = filtered[selected];
            catText.text = e.categoryName;
            titleText.text = e.title;
            descText.text = e.desc;
            objLabel.text = "目标与进度";
            objText.text = e.objective;
            hintText.text = string.IsNullOrEmpty(e.hint) ? "" : "提示：" + e.hint;
            statusText.text = e.statusText;
            statusText.color = StatusColor(e.status);

            // 按实际换行高度依次往下排：标题 → 描述 → 目标与进度；提示固定在底部，长文案不再重叠
            float titleH = Mathf.Max(44f, titleText.preferredHeight);
            titleText.rectTransform.anchoredPosition = new Vector2(x, -58f);
            titleText.rectTransform.sizeDelta = new Vector2(w, titleH);

            float y = -58f - titleH - 6f;
            float descH = string.IsNullOrEmpty(e.desc) ? 0f : Mathf.Max(30f, descText.preferredHeight);
            descText.rectTransform.anchoredPosition = new Vector2(x, y);
            descText.rectTransform.sizeDelta = new Vector2(w, descH);
            y -= descH + 12f;

            objLabel.rectTransform.anchoredPosition = new Vector2(x, y);
            objLabel.rectTransform.sizeDelta = new Vector2(w, 32f);
            y -= 36f;

            float hintH = string.IsNullOrEmpty(hintText.text) ? 0f : Mathf.Max(28f, hintText.preferredHeight);
            hintText.rectTransform.anchoredPosition = new Vector2(x, 20f);
            hintText.rectTransform.sizeDelta = new Vector2(w, hintH);
            float bottomLimit = 20f + hintH + 12f;
            float maxObjH = Mathf.Max(40f, DetailHeight - bottomLimit - (-y));

            objText.fontSize = 24;
            float objH = Mathf.Max(30f, objText.preferredHeight);
            if (objH > maxObjH)
            {
                objText.fontSize = Mathf.Clamp(Mathf.FloorToInt(24f * maxObjH / objH), 16, 24);
                objH = Mathf.Max(30f, objText.preferredHeight);
            }
            objText.rectTransform.anchoredPosition = new Vector2(x, y);
            objText.rectTransform.sizeDelta = new Vector2(w, Mathf.Min(objH, maxObjH));
        }
    }
}
