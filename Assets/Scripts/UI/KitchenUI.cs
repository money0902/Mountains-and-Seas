using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>B2 归庐灶台：按已学会的配方把食材做成料理，料理吃下附带半天增益。支持分页；新菜谱在村民 8 心事件中习得。</summary>
    public class KitchenUI : MonoBehaviour
    {
        const int PageSize = 6;

        class Card
        {
            public GameObject go;
            public Image icon;
            public Text nameText;
            public Text ingText;
            public Text buffText;
            public Button btn;
            public Text btnLabel;
        }

        MapController map;
        Font font;
        RectTransform root;
        Text buffText;
        Text pageText;
        Text progressText;
        Button prevBtn, nextBtn;
        readonly Card[] cards = new Card[PageSize];
        readonly List<int> visible = new List<int>();
        int page;

        public bool IsOpen => root != null && root.gameObject.activeSelf;

        public void Build(Transform parent)
        {
            font = AppFonts.UI;
            root = UIFactory.Rect(parent, "KitchenPanel", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            UIFactory.FullImage(root, "Dim", null, new Color(0.05f, 0.04f, 0.03f, 0.62f), raycast: true);

            var panelImg = UIFactory.CenterImage(root, "Panel", UIFactory.Sliced("UI/panel", new Vector4(12, 12, 12, 12)), Color.white, Vector2.zero, new Vector2(920f, 780f), raycast: true);
            panelImg.type = Image.Type.Sliced;
            var panel = panelImg.rectTransform;

            UIFactory.Text(panel, "Title", "归 庐 灶 台", 42, Palette.Ink, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -22f), new Vector2(280f, 54f), font, false, FontStyle.Bold);
            UIFactory.Text(panel, "Sub", "用山野食材做菜 · 吃完得半天增益", 20, Palette.InkSoft, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(290f, -38f), new Vector2(340f, 32f), font);
            progressText = UIFactory.Text(panel, "Progress", "", 20, new Color(0.62f, 0.42f, 0.12f), TextAnchor.MiddleRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-110f, -36f), new Vector2(220f, 30f), font, false, FontStyle.Bold);
            UIFactory.Button(panel, "CloseButton", "×", new Vector2(52f, 52f), new Vector2(1f, 1f), new Vector2(-48f, -30f), font, 32, Palette.Ink, Close, false);

            const float cw = 400f, ch = 156f, gx = 20f, gy = 156f;
            float x0 = -(cw + gx) * 0.5f, y0 = 170f;
            for (int i = 0; i < cards.Length; i++)
            {
                int col = i % 2, row = i / 2;
                var c = new Card();
                var bg = UIFactory.Image(panel, "Recipe" + i, PixelArt.Hud("slot"), new Color(1f, 1f, 1f, 0.55f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x0 + col * (cw + gx), y0 - row * gy), new Vector2(cw, ch));
                bg.type = Image.Type.Sliced;
                c.go = bg.gameObject;
                var t = bg.transform;
                c.icon = UIFactory.Image(t, "Icon", null, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-160f, 34f), new Vector2(56f, 56f));
                c.icon.preserveAspect = true;
                c.nameText = UIFactory.Text(t, "Name", "", 25, Palette.Ink, TextAnchor.MiddleLeft,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(106f, -10f), new Vector2(220f, 34f), font, false, FontStyle.Bold);
                c.ingText = UIFactory.Text(t, "Ing", "", 18, Palette.InkSoft, TextAnchor.UpperLeft,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(106f, -46f), new Vector2(270f, 44f), font, false, FontStyle.Normal, 1.12f);
                c.buffText = UIFactory.Text(t, "Buff", "", 17, new Color(0.55f, 0.36f, 0.12f), TextAnchor.UpperLeft,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -94f), new Vector2(250f, 44f), font, false, FontStyle.Normal, 1.12f);
                c.btn = UIFactory.Button(t, "Cook", "烹 饪", new Vector2(100f, 40f), new Vector2(1f, 0f), new Vector2(-64f, 34f), font, 20, Palette.Ink, OnCook, true);
                c.btnLabel = c.btn.GetComponentInChildren<Text>();
                int idx = i;
                c.btn.onClick.RemoveAllListeners();
                c.btn.onClick.AddListener(() => OnCookSlot(idx));
                cards[i] = c;
            }

            prevBtn = UIFactory.Button(panel, "Prev", "‹ 上一页", new Vector2(140f, 40f), new Vector2(0.5f, 0.5f), new Vector2(-140f, -262f), font, 21, Palette.Ink, () => TurnPage(-1), false);
            nextBtn = UIFactory.Button(panel, "Next", "下一页 ›", new Vector2(140f, 40f), new Vector2(0.5f, 0.5f), new Vector2(140f, -262f), font, 21, Palette.Ink, () => TurnPage(1), false);
            pageText = UIFactory.CenterText(panel, "Page", "", 21, Palette.InkSoft, TextAnchor.MiddleCenter, new Vector2(0f, -262f), new Vector2(200f, 30f), font);

            buffText = UIFactory.Text(panel, "BuffNow", "", 20, Palette.Ink, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(48f, 26f), new Vector2(680f, 30f), font);
            UIFactory.Text(panel, "CloseHint", "Esc 关闭", 19, Palette.InkSoft, TextAnchor.MiddleRight,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-48f, 26f), new Vector2(160f, 28f), font);

            root.gameObject.SetActive(false);
        }

        public void Bind(MapController controller) => map = controller;

        public void Open()
        {
            if (root == null) return;
            root.gameObject.SetActive(true);
            page = 0;
            Refresh();
            if (map != null) map.OnPanelChanged();
        }

        public void Close()
        {
            if (root == null) return;
            root.gameObject.SetActive(false);
            if (map != null) map.OnPanelChanged();
        }

        void OnCook() { }

        void TurnPage(int delta)
        {
            int pageCount = Mathf.Max(1, Mathf.CeilToInt(visible.Count / (float)PageSize));
            int np = Mathf.Clamp(page + delta, 0, pageCount - 1);
            if (np == page) return;
            page = np;
            Refresh();
        }

        void OnCookSlot(int slot)
        {
            int vi = page * PageSize + slot;
            if (vi < 0 || vi >= visible.Count) return;
            var r = KitchenService.Recipes[visible[vi]];
            if (KitchenService.TryCook(r, out string msg))
            {
                Toast(msg);
                if (map != null) map.RequestSave();
            }
            else Toast(msg);
            Refresh();
        }

        void Toast(string msg)
        {
            if (map != null && map.hud != null) map.hud.Toast(msg);
        }

        public void Refresh()
        {
            if (root == null || !root.gameObject.activeSelf) return;
            visible.Clear();
            for (int i = 0; i < KitchenService.Recipes.Length; i++)
                if (KitchenService.IsUnlocked(KitchenService.Recipes[i])) visible.Add(i);
            int pageCount = Mathf.Max(1, Mathf.CeilToInt(visible.Count / (float)PageSize));
            page = Mathf.Clamp(page, 0, pageCount - 1);

            for (int i = 0; i < cards.Length; i++)
            {
                int vi = page * PageSize + i;
                bool show = vi < visible.Count;
                if (cards[i].go.activeSelf != show) cards[i].go.SetActive(show);
                if (!show) continue;
                var r = KitchenService.Recipes[visible[vi]];
                var c = cards[i];
                c.icon.sprite = PixelArt.Item(r.outId);
                c.icon.enabled = c.icon.sprite != null;
                var def = ItemDatabase.Find(r.outId);
                c.nameText.text = def != null ? ItemDatabase.DisplayName(def) : r.outId;
                string ing = KitchenService.IngredientText(r, out bool enough);
                c.ingText.text = ing;
                c.ingText.color = enough ? new Color(0.18f, 0.46f, 0.24f) : Palette.Vermilion;
                c.buffText.text = r.buffDesc;
                bool space = InventoryManager.CanAdd(r.outId, 1);
                c.btn.interactable = enough && space;
                c.btnLabel.text = enough ? (space ? "烹 饪" : "行囊已满") : "缺食材";
            }

            pageText.text = "第 " + (page + 1) + " / " + pageCount + " 页";
            prevBtn.interactable = page > 0;
            nextBtn.interactable = page < pageCount - 1;
            progressText.text = "已掌勺 " + KitchenService.UnlockedCount() + " / " + KitchenService.Recipes.Length + " 道";
            buffText.text = string.IsNullOrEmpty(FoodBuffService.ActiveText) ? "当前没有生效的料理增益。" : "当前增益：" + FoodBuffService.ActiveText;
        }
    }
}
