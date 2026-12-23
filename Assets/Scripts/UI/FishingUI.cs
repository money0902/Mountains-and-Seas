using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>B1 钓鱼小游戏：浮标在力度条上来回摆动，在判定区内提竿即钓中。</summary>
    public class FishingUI : MonoBehaviour
    {
        const float BarWidth = 660f;
        const float BarHeight = 46f;

        enum Phase { Idle, Playing, Result }

        MapController map;
        Font font;
        RectTransform root;
        Text titleText;
        Text stateText;
        Text hintText;
        Image marker;
        Image zone;
        Image fishPic;
        Text fishName;
        Text fishDesc;
        Button actionBtn;
        Text actionLabel;
        Button againBtn;
        Button closeBtn;

        Phase phase = Phase.Idle;
        string spotTag = "";
        string spotLabel = "";
        FishDef fish;
        bool usedBait;
        float zoneCenter;
        float zoneHalf;
        float markerPos;   // -1..1
        int openedFrame;

        public bool IsOpen => root != null && root.gameObject.activeSelf;

        public void Build(Transform parent)
        {
            font = AppFonts.UI;
            root = UIFactory.Rect(parent, "FishingPanel", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            UIFactory.FullImage(root, "Dim", null, new Color(0.04f, 0.07f, 0.10f, 0.55f), raycast: true);

            var panelImg = UIFactory.CenterImage(root, "Panel", UIFactory.Sliced("UI/panel", new Vector4(12, 12, 12, 12)), Color.white, Vector2.zero, new Vector2(840f, 480f), raycast: true);
            panelImg.type = Image.Type.Sliced;
            var panel = panelImg.rectTransform;

            titleText = UIFactory.Text(panel, "Title", "垂 钓", 40, Palette.Ink, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -22f), new Vector2(560f, 54f), font, false, FontStyle.Bold);
            UIFactory.Text(panel, "EscHint", "Esc 收竿", 19, Palette.InkSoft, TextAnchor.MiddleRight,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-48f, -36f), new Vector2(160f, 28f), font);

            stateText = UIFactory.CenterText(panel, "State", "", 28, Palette.Ink, TextAnchor.MiddleCenter, new Vector2(0f, 132f), new Vector2(720f, 40f), font, false, FontStyle.Bold);
            hintText = UIFactory.CenterText(panel, "Hint", "", 19, Palette.InkSoft, TextAnchor.MiddleCenter, new Vector2(0f, -72f), new Vector2(760f, 30f), font);

            // 力度条
            var bar = UIFactory.CenterImage(panel, "Bar", null, new Color(0.16f, 0.13f, 0.11f, 0.85f), new Vector2(0f, 64f), new Vector2(BarWidth + 12f, BarHeight + 12f));
            bar.raycastTarget = false;
            var inner = UIFactory.CenterImage(bar.transform, "Inner", null, new Color(0.42f, 0.44f, 0.40f, 0.9f), Vector2.zero, new Vector2(BarWidth, BarHeight));
            inner.raycastTarget = false;
            zone = UIFactory.CenterImage(bar.transform, "Zone", null, new Color(0.96f, 0.78f, 0.32f, 0.92f), Vector2.zero, new Vector2(100f, BarHeight + 6f));
            zone.raycastTarget = false;
            marker = UIFactory.CenterImage(bar.transform, "Marker", PixelArt.UI("divider"), Palette.Vermilion, Vector2.zero, new Vector2(10f, BarHeight + 26f));
            marker.raycastTarget = false;

            fishPic = UIFactory.CenterImage(panel, "FishPic", null, Color.white, new Vector2(-250f, -48f), new Vector2(76f, 76f));
            fishPic.preserveAspect = true;
            fishName = UIFactory.Text(panel, "FishName", "", 27, Palette.Ink, TextAnchor.MiddleLeft,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-200f, -30f), new Vector2(420f, 36f), font, false, FontStyle.Bold);
            fishDesc = UIFactory.Text(panel, "FishDesc", "", 19, Palette.InkSoft, TextAnchor.UpperLeft,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(-200f, -88f), new Vector2(560f, 60f), font, false, FontStyle.Normal, 1.15f);

            actionBtn = UIFactory.Button(panel, "Action", "提 竿！", new Vector2(220f, 64f), new Vector2(0.5f, 0f), new Vector2(0f, 100f), font, 30, Palette.Ink, OnAction, true);
            actionLabel = actionBtn.GetComponentInChildren<Text>();
            againBtn = UIFactory.Button(panel, "Again", "再钓一竿", new Vector2(170f, 48f), new Vector2(0.5f, 0f), new Vector2(-110f, 26f), font, 22, Palette.Ink, OnAgain, false);
            closeBtn = UIFactory.Button(panel, "CloseBtn", "收 竿", new Vector2(170f, 48f), new Vector2(0.5f, 0f), new Vector2(110f, 26f), font, 22, Palette.Ink, Close, false);

            root.gameObject.SetActive(false);
        }

        public void Bind(MapController controller) => map = controller;

        public void Open(string tag, string label, FishDef f, bool bait = false)
        {
            if (root == null) return;
            spotTag = tag ?? "";
            spotLabel = string.IsNullOrEmpty(label) ? "水边" : label;
            fish = f;
            usedBait = bait;
            phase = Phase.Playing;
            zoneHalf = FishingService.ZoneHalfOf(fish);
            float lim = Mathf.Max(0f, 1f - zoneHalf);
            zoneCenter = Random.Range(-lim, lim);
            markerPos = -1f;
            titleText.text = "垂 钓 · " + spotLabel + (bait ? " · 已挂鱼饵" : "");
            stateText.text = "浮标轻颤…… 看准时机提竿！";
            stateText.color = Palette.Ink;
            string hintLine = "金色区域就是鱼群所在，按 空格 / 回车 或点击「提 竿」";
            if (bait) hintLine += "　·　鱼饵生效：稀鱼更易上钩，还可能带起宝藏";
            if (FishingService.RodUpgraded) hintLine += "　·　鱼竿手感升级：判定区 +20%";
            hintText.text = hintLine;
            fishPic.enabled = false;
            fishName.text = "";
            fishDesc.text = "";
            actionLabel.text = "提 竿！";
            actionBtn.interactable = true;
            againBtn.gameObject.SetActive(false);
            actionBtn.gameObject.SetActive(true);
            closeBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 38f);
            hintText.rectTransform.anchoredPosition = new Vector2(0f, -72f);
            zone.rectTransform.anchoredPosition = new Vector2(zoneCenter * BarWidth * 0.5f, 0f);
            zone.rectTransform.sizeDelta = new Vector2(Mathf.Max(14f, zoneHalf * BarWidth), BarHeight + 6f);
            marker.rectTransform.anchoredPosition = new Vector2(-BarWidth * 0.5f, 0f);

            openedFrame = Time.frameCount;
            root.gameObject.SetActive(true);
            if (map != null) map.OnPanelChanged();
            AudioService.PlaySfx("sfx_splash");
        }

        public void Close()
        {
            if (root == null || !root.gameObject.activeSelf) return;
            phase = Phase.Idle;
            root.gameObject.SetActive(false);
            if (map != null) map.OnPanelChanged();
        }

        void Update()
        {
            if (phase != Phase.Playing || Time.frameCount <= openedFrame) return;
            float t = Mathf.PingPong(Time.unscaledTime * 2f / FishingService.BarTravelSeconds, 2f) - 1f;
            markerPos = t;
            marker.rectTransform.anchoredPosition = new Vector2(t * BarWidth * 0.5f, 0f);
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.F))
                OnAction();
        }

        void OnAction()
        {
            if (phase == Phase.Playing) Evaluate();
            else if (phase == Phase.Result) Close();
        }

        void OnAgain()
        {
            if (map == null) return;
            string tag = spotTag, label = spotLabel;
            Close();
            map.StartFishing(tag, label);
        }

        void Evaluate()
        {
            phase = Phase.Result;
            bool hit = Mathf.Abs(markerPos - zoneCenter) <= zoneHalf;
            var def = fish != null ? ItemDatabase.Find(fish.id) : null;
            string nm = def != null ? def.name : (fish != null ? fish.id : "鱼");
            if (hit)
            {
                if (InventoryManager.TryAdd(fish.id, 1))
                {
                    bool first = !FishingService.HasCaught(fish.id);
                    InventoryManager.SetFlag("fish_" + fish.id);
                    AudioService.PlaySfx("sfx_fish_catch");
                    stateText.text = "钓到了「" + nm + "」！";
                    stateText.color = new Color(0.16f, 0.44f, 0.24f);
                    hintText.text = def != null ? def.desc : "";
                    fishPic.sprite = PixelArt.Item(fish.id);
                    fishPic.enabled = fishPic.sprite != null;
                    fishName.text = ItemDatabase.FullName(fish.id) + (first ? "　（鱼谱新收录）" : "");
                    fishDesc.text = "可卖 " + def.price + " 文　·　" + fish.hint;
                    // 鱼饵宝藏：概率附赠一件古物
                    if (usedBait && Random.value < 0.3f)
                    {
                        string[] treasures = { "CURI_PAGE", "CURI_XUN", "CURI_DING", "CURI_BI", "CURI_BONE", "CURI_MIRROR", "CURI_BELL" };
                        string tid = treasures[Random.Range(0, treasures.Length)];
                        if (InventoryManager.TryAdd(tid, 1))
                        {
                            fishDesc.text += "\n还带起一件古物「" + ItemDatabase.FullName(tid) + "」×1！";
                            if (map != null && map.hud != null) map.hud.ToastItem(tid, 1);
                        }
                    }
                    if (map != null)
                    {
                        map.RequestSave();
                        if (map.hud != null)
                        {
                            map.hud.ToastItem(fish.id, 1);
                            var p = map.player != null ? map.player.transform.position : Vector3.zero;
                            map.hud.ShowFloatingText(p + Vector3.up * 1.6f, "钓到了 " + nm + "！", new Color(0.96f, 0.86f, 0.45f));
                        }
                    }
                }
                else
                {
                    stateText.text = "行囊已满，鱼脱钩跑掉了……";
                    stateText.color = Palette.Vermilion;
                    hintText.text = "整理一下行囊再来吧。";
                    AudioService.PlaySfx("sfx_fish_fail");
                }
            }
            else
            {
                stateText.text = "鱼脱钩了……";
                stateText.color = Palette.Vermilion;
                hintText.text = "别灰心，再试一竿吧。";
                AudioService.PlaySfx("sfx_fish_fail");
            }
            actionBtn.gameObject.SetActive(false);
            againBtn.gameObject.SetActive(true);
            closeBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(110f, 26f);
            hintText.rectTransform.anchoredPosition = new Vector2(0f, -148f);
        }
    }
}
