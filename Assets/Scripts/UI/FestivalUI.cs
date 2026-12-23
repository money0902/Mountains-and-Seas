using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>E2 四季祭典面板：临川街心小广场，带齐指定物品即可参加；另有 30 秒投壶小游戏与祭券限定兑换。</summary>
    public class FestivalUI : MonoBehaviour
    {
        const float MgBarWidth = 600f;
        const float MgBarHeight = 40f;

        MapController map;
        Font font;
        RectTransform root;
        RectTransform panel;
        Text titleText;
        Text descText;
        Text taskText;
        Text progressText;
        Text rewardText;
        Text stateText;
        Text mgInfo;
        Button joinBtn;
        Text joinLabel;
        Button mgBtn;
        Text mgLabel;
        Button exBtn;
        RectTransform exRoot;
        Text exTitle;
        Text exTicket;
        readonly Button[] exBtns = new Button[2];
        readonly Text[] exLabels = new Text[2];
        Text exState;

        // 小游戏覆盖层
        RectTransform mgRoot;
        Text mgHead;
        Text mgSub;
        Text mgTimer;
        Text mgScore;
        Text mgResult;
        Image mgZone;
        Image mgMarker;
        Button mgActionBtn;
        Button mgBackBtn;
        Text mgBackLabel;
        bool mgActive;
        float mgStarted;
        float mgZoneCenter;
        float mgZoneHalf;
        float mgMarkerPos;
        int mgScoreVal;
        int openedFrame;

        public bool IsOpen => root != null && root.gameObject.activeSelf;

        public void Build(Transform parent)
        {
            font = AppFonts.UI;
            root = UIFactory.Rect(parent, "FestivalPanel", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            UIFactory.FullImage(root, "Dim", null, new Color(0.05f, 0.04f, 0.03f, 0.62f), raycast: true);

            var panelImg = UIFactory.CenterImage(root, "Panel", UIFactory.Sliced("UI/panel", new Vector4(12, 12, 12, 12)), Color.white, Vector2.zero, new Vector2(780f, 760f), raycast: true);
            panelImg.type = Image.Type.Sliced;
            panel = panelImg.rectTransform;

            titleText = UIFactory.Text(panel, "Title", "临 川 祭 典", 40, Palette.Ink, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -22f), new Vector2(560f, 54f), font, false, FontStyle.Bold);
            UIFactory.Text(panel, "Sub", "临川市 · 街心小广场 · 每季第 14 天 · 9:00–17:00", 21, Palette.InkSoft, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -76f), new Vector2(560f, 30f), font);
            UIFactory.Button(panel, "CloseButton", "×", new Vector2(52f, 52f), new Vector2(1f, 1f), new Vector2(-48f, -28f), font, 32, Palette.Ink, Close, false);

            descText = UIFactory.Text(panel, "Desc", "", 22, Palette.Ink, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(48f, -116f), new Vector2(-96f, 86f), font, false, FontStyle.Normal, 1.25f);

            UIFactory.CenterImage(panel, "Divider1", PixelArt.UI("divider"), Palette.WithAlpha(Palette.Gold, 0.7f), new Vector2(0f, 148f), new Vector2(684f, 4f));
            taskText = UIFactory.Text(panel, "Task", "", 24, Palette.Ink, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(48f, -240f), new Vector2(-96f, 34f), font, false, FontStyle.Bold);
            progressText = UIFactory.Text(panel, "Progress", "", 22, new Color(0.18f, 0.46f, 0.24f), TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(48f, -280f), new Vector2(-96f, 30f), font, false, FontStyle.Bold);
            rewardText = UIFactory.Text(panel, "Reward", "", 21, new Color(0.62f, 0.42f, 0.12f), TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(48f, -318f), new Vector2(-96f, 88f), font, false, FontStyle.Normal, 1.22f);

            UIFactory.CenterImage(panel, "Divider2", PixelArt.UI("divider"), Palette.WithAlpha(Palette.Gold, 0.55f), new Vector2(0f, -44f), new Vector2(684f, 3f));
            mgInfo = UIFactory.Text(panel, "MgInfo", "", 21, Palette.Ink, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -94f), new Vector2(690f, 76f), font, false, FontStyle.Normal, 1.25f);

            mgBtn = UIFactory.Button(panel, "MiniGame", "祭典小游戏", new Vector2(250f, 52f), new Vector2(0f, 0f), new Vector2(170f, 94f), font, 23, Palette.Ink, OnMgStart, true);
            mgLabel = mgBtn.GetComponentInChildren<Text>();
            exBtn = UIFactory.Button(panel, "Exchange", "限定兑换", new Vector2(250f, 46f), new Vector2(0f, 0f), new Vector2(170f, 34f), font, 21, Palette.Ink, OnExOpen, false);

            stateText = UIFactory.Text(panel, "State", "", 20, Palette.InkSoft, TextAnchor.MiddleRight,
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-48f, 140f), new Vector2(420f, 34f), font);
            joinBtn = UIFactory.Button(panel, "Join", "参 加 祭 典", new Vector2(210f, 58f), new Vector2(1f, 0f), new Vector2(-150f, 72f), font, 26, Palette.Ink, OnJoin, true);
            joinLabel = joinBtn.GetComponentInChildren<Text>();

            BuildExchangeOverlay();
            BuildMiniGameOverlay();
            root.gameObject.SetActive(false);
        }

        void BuildExchangeOverlay()
        {
            var bg = UIFactory.FullImage(panel, "ExchangeOverlay", null, new Color(0.96f, 0.90f, 0.78f, 0.98f), raycast: true);
            exRoot = bg.rectTransform;
            exRoot.anchorMin = Vector2.zero;
            exRoot.anchorMax = Vector2.one;
            exRoot.offsetMin = new Vector2(10f, 10f);
            exRoot.offsetMax = new Vector2(-10f, -10f);

            exTitle = UIFactory.Text(exRoot, "ExTitle", "祭 典 限 定 兑 换", 36, Palette.Ink, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -26f), new Vector2(520f, 50f), font, false, FontStyle.Bold);
            UIFactory.Button(exRoot, "ExClose", "返回", new Vector2(110f, 44f), new Vector2(1f, 1f), new Vector2(-72f, -34f), font, 21, Palette.Ink, OnExClose, false);
            exTicket = UIFactory.Text(exRoot, "ExTicket", "", 23, new Color(0.62f, 0.42f, 0.12f), TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(42f, -92f), new Vector2(660f, 34f), font, false, FontStyle.Bold);
            UIFactory.Text(exRoot, "ExHint", "限定兑换只在祭典当天 9:00–17:00 开放，每件每年限兑 1 次。临川祭券来自祭典小游戏。", 19, Palette.InkSoft, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(42f, -134f), new Vector2(-84f, 56f), font, false, FontStyle.Normal, 1.2f);
            for (int i = 0; i < 2; i++)
            {
                var b = UIFactory.Button(exRoot, "ExItem" + i, "", new Vector2(560f, 62f), new Vector2(0.5f, 1f), new Vector2(0f, -246f - i * 80f), font, 23, Palette.Ink, null, true);
                int idx = i;
                b.onClick.RemoveAllListeners();
                b.onClick.AddListener(() => { AudioService.PlaySfx("sfx_click", 0.7f); OnExchange(idx); });
                exBtns[i] = b;
                exLabels[i] = b.GetComponentInChildren<Text>();
            }
            exState = UIFactory.Text(exRoot, "ExState", "", 21, Palette.InkSoft, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 86f), new Vector2(680f, 34f), font);
            exRoot.gameObject.SetActive(false);
        }

        void BuildMiniGameOverlay()
        {
            var bg = UIFactory.FullImage(panel, "MiniGameOverlay", null, new Color(0.10f, 0.08f, 0.07f, 0.985f), raycast: true);
            mgRoot = bg.rectTransform;
            mgRoot.anchorMin = Vector2.zero;
            mgRoot.anchorMax = Vector2.one;
            mgRoot.offsetMin = new Vector2(10f, 10f);
            mgRoot.offsetMax = new Vector2(-10f, -10f);

            mgHead = UIFactory.CenterText(mgRoot, "MgHead", "祭 典 小 游 戏 · 投 壶", 38, Palette.GoldLight, TextAnchor.MiddleCenter, new Vector2(0f, 276f), new Vector2(640f, 52f), font, false, FontStyle.Bold);
            mgSub = UIFactory.CenterText(mgRoot, "MgSub", "", 21, Palette.ParchmentLight, TextAnchor.MiddleCenter, new Vector2(0f, 224f), new Vector2(660f, 32f), font);
            mgTimer = UIFactory.CenterText(mgRoot, "MgTimer", "", 30, Palette.GoldLight, TextAnchor.MiddleCenter, new Vector2(0f, 170f), new Vector2(660f, 40f), font, false, FontStyle.Bold);
            mgScore = UIFactory.CenterText(mgRoot, "MgScore", "", 26, Palette.ParchmentLight, TextAnchor.MiddleCenter, new Vector2(0f, 122f), new Vector2(660f, 38f), font, false, FontStyle.Bold);

            var bar = UIFactory.CenterImage(mgRoot, "MgBar", null, new Color(0.20f, 0.17f, 0.15f, 0.95f), new Vector2(0f, 40f), new Vector2(MgBarWidth + 12f, MgBarHeight + 12f));
            bar.raycastTarget = false;
            var inner = UIFactory.CenterImage(bar.transform, "Inner", null, new Color(0.42f, 0.44f, 0.40f, 0.9f), Vector2.zero, new Vector2(MgBarWidth, MgBarHeight));
            inner.raycastTarget = false;
            mgZone = UIFactory.CenterImage(bar.transform, "Zone", null, new Color(0.96f, 0.78f, 0.32f, 0.92f), Vector2.zero, new Vector2(100f, MgBarHeight + 6f));
            mgZone.raycastTarget = false;
            mgMarker = UIFactory.CenterImage(bar.transform, "Marker", PixelArt.UI("divider"), Palette.Vermilion, Vector2.zero, new Vector2(10f, MgBarHeight + 24f));
            mgMarker.raycastTarget = false;

            mgResult = UIFactory.CenterText(mgRoot, "MgResult", "", 22, Palette.ParchmentLight, TextAnchor.UpperCenter, new Vector2(0f, -66f), new Vector2(650f, 96f), font, false, FontStyle.Normal, 1.35f);

            mgActionBtn = UIFactory.Button(mgRoot, "MgAction", "出 手！（空格 / 点击）", new Vector2(320f, 60f), new Vector2(0.5f, 0f), new Vector2(0f, 128f), font, 25, Palette.White, MgAction, true, true);
            mgBackBtn = UIFactory.Button(mgRoot, "MgBack", "收 手", new Vector2(180f, 46f), new Vector2(0.5f, 0f), new Vector2(0f, 48f), font, 21, Palette.ParchmentLight, OnMgBack, false);
            mgBackLabel = mgBackBtn.GetComponentInChildren<Text>();
            mgRoot.gameObject.SetActive(false);
        }

        public void Bind(MapController controller) => map = controller;

        public void Open()
        {
            if (root == null) return;
            root.gameObject.SetActive(true);
            mgActive = false;
            if (exRoot != null) exRoot.gameObject.SetActive(false);
            if (mgRoot != null) mgRoot.gameObject.SetActive(false);
            openedFrame = Time.frameCount;
            Refresh();
            if (map != null) map.OnPanelChanged();
        }

        public void Close()
        {
            if (root == null) return;
            mgActive = false;
            if (exRoot != null) exRoot.gameObject.SetActive(false);
            if (mgRoot != null) mgRoot.gameObject.SetActive(false);
            root.gameObject.SetActive(false);
            if (map != null) map.OnPanelChanged();
        }

        void OnJoin()
        {
            var f = FestivalService.Today;
            if (f == null) { Close(); return; }
            if (FestivalService.TryJoin(f, out string msg))
            {
                Toast(msg);
                if (map != null)
                {
                    map.RequestSave();
                    if (map.hud != null) map.hud.ShowFloatingText(map.player != null ? map.player.transform.position + Vector3.up * 1.8f : Vector3.zero, "祭典圆满完成！", new Color(0.96f, 0.82f, 0.36f));
                }
            }
            else Toast(msg);
            Refresh();
        }

        // ------------------------------------------------------------ 小游戏
        void OnMgStart()
        {
            var f = FestivalService.Today;
            if (!FestivalService.CanPlayMiniGame(f, out string reason))
            {
                Toast(reason);
                return;
            }
            mgActive = true;
            mgScoreVal = 0;
            mgStarted = Time.unscaledTime + 0.35f;
            mgZoneHalf = 0.16f;
            mgMarkerPos = -1f;
            float lim = Mathf.Max(0f, 1f - mgZoneHalf);
            mgZoneCenter = Random.Range(-lim, lim);
            mgZone.rectTransform.anchoredPosition = new Vector2(mgZoneCenter * MgBarWidth * 0.5f, 0f);
            mgZone.rectTransform.sizeDelta = new Vector2(Mathf.Max(24f, mgZoneHalf * MgBarWidth), MgBarHeight + 6f);
            mgMarker.rectTransform.anchoredPosition = new Vector2(-MgBarWidth * 0.5f, 0f);
            mgSub.text = f.name + " · 30 秒内看准金色壶口出手，命中越多祭券越多（最多 3 张）";
            mgTimer.text = "剩余 30 秒";
            mgScore.text = "命中 0 箭";
            mgResult.text = "";
            mgActionBtn.gameObject.SetActive(true);
            mgBackLabel.text = "收 手";
            mgRoot.gameObject.SetActive(true);
            mgRoot.SetAsLastSibling();
            AudioService.PlaySfx("sfx_splash");
        }

        void MgAction()
        {
            if (!mgActive) return;
            if (Time.unscaledTime < mgStarted) return;
            bool hit = Mathf.Abs(mgMarkerPos - mgZoneCenter) <= mgZoneHalf;
            if (hit)
            {
                mgScoreVal++;
                AudioService.PlaySfx("sfx_fest", 0.8f);
                float lim = Mathf.Max(0f, 1f - mgZoneHalf);
                mgZoneCenter = Random.Range(-lim, lim);
                mgZone.rectTransform.anchoredPosition = new Vector2(mgZoneCenter * MgBarWidth * 0.5f, 0f);
            }
            else
            {
                AudioService.PlaySfx("sfx_error", 0.6f);
            }
            mgScore.text = "命中 " + mgScoreVal + " 箭";
        }

        void EndMiniGame()
        {
            mgActive = false;
            var f = FestivalService.Today;
            bool ok = FestivalService.TryBonus(f, mgScoreVal, out string msg);
            mgResult.text = msg;
            if (ok)
            {
                Toast(msg);
                if (map != null) map.RequestSave();
            }
            mgActionBtn.gameObject.SetActive(false);
            mgBackLabel.text = "关 闭";
            Refresh();
        }

        void OnMgBack()
        {
            if (mgActive) { mgActive = false; mgRoot.gameObject.SetActive(false); Refresh(); return; }
            mgRoot.gameObject.SetActive(false);
            Refresh();
        }

        void Update()
        {
            if (!mgActive || Time.frameCount <= openedFrame) return;
            if (Input.GetKeyDown(KeyCode.Escape) && mgRoot != null && mgRoot.gameObject.activeSelf) { OnMgBack(); return; }
            float elapsed = Time.unscaledTime - mgStarted;
            float remain = FestivalService.MiniGameSeconds - elapsed;
            if (remain <= 0f) { EndMiniGame(); return; }
            if (elapsed < 0f) return;
            mgTimer.text = "剩余 " + Mathf.CeilToInt(remain) + " 秒";
            float t = Mathf.PingPong(Time.unscaledTime * 2f / 0.95f, 2f) - 1f;
            mgMarkerPos = t;
            mgMarker.rectTransform.anchoredPosition = new Vector2(t * MgBarWidth * 0.5f, 0f);
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.F))
                MgAction();
        }

        // ------------------------------------------------------------ 限定兑换
        int ExSeason => FestivalService.Today != null ? FestivalService.Today.season : SeasonWeatherService.SeasonIndex;

        void OnExOpen()
        {
            if (exRoot == null) return;
            exRoot.gameObject.SetActive(true);
            exRoot.SetAsLastSibling();
            RefreshExchange();
        }

        void OnExClose()
        {
            if (exRoot != null) exRoot.gameObject.SetActive(false);
        }

        void OnExchange(int idx)
        {
            int sea = ExSeason;
            if (FestivalService.TryExchange(sea, idx, out string msg))
            {
                Toast(msg);
                if (map != null) map.RequestSave();
            }
            else Toast(msg);
            RefreshExchange();
        }

        void RefreshExchange()
        {
            if (exRoot == null || !exRoot.gameObject.activeSelf) return;
            int sea = ExSeason;
            exTicket.text = "现有临川祭券：" + InventoryManager.CountOf("FEST_TICKET") + " 张";
            var arr = FestivalService.ExchangeOf(sea);
            exState.text = "";
            for (int i = 0; i < exBtns.Length; i++)
            {
                if (i >= arr.Length) { exBtns[i].gameObject.SetActive(false); continue; }
                ExBtnsOn(i, sea, arr[i]);
            }
        }

        void ExBtnsOn(int i, int sea, (string itemId, int count, int cost) ex)
        {
            exBtns[i].gameObject.SetActive(true);
            string nm = ItemDatabase.FullName(ex.itemId);
            bool done = FestivalService.ExDone(sea, i);
            bool can = FestivalService.CanExchange(sea, i, out string reason);
            exLabels[i].text = done
                ? nm + " ×" + ex.count + "　（今年已兑换）"
                : nm + " ×" + ex.count + "　—　" + ex.cost + " 张祭券";
            exBtns[i].interactable = can;
            if (!can && !done) exState.text = reason;
        }

        void Toast(string msg)
        {
            if (map != null && map.hud != null) map.hud.Toast(msg);
        }

        public void Refresh()
        {
            if (root == null || !root.gameObject.activeSelf) return;
            var f = FestivalService.Today;
            if (f == null)
            {
                titleText.text = "临 川 祭 典";
                descText.text = "今日小广场上没有祭典。每季第 14 天，这里都会办一场热闹的集会。";
                taskText.text = "";
                progressText.text = "";
                rewardText.text = FestivalService.NextText();
                stateText.text = "";
                joinBtn.gameObject.SetActive(false);
                mgBtn.gameObject.SetActive(false);
                exBtn.gameObject.SetActive(false);
                mgInfo.text = "";
                return;
            }
            titleText.text = "临 川 祭 典 · " + f.name;
            descText.text = f.desc;
            taskText.text = "今日题目：" + f.taskText;
            progressText.text = FestivalService.TaskProgressText(f) + (FestivalService.IsOpenNow ? "　（祭典进行中）" : "　（祭典 9:00–17:00 开放）");
            rewardText.text = FestivalService.RewardText(f);
            joinBtn.gameObject.SetActive(true);
            if (FestivalService.Done(f))
            {
                stateText.text = "今年的" + f.name + "已经参加过了，明年再来吧。";
                joinLabel.text = "已 参 加";
                joinBtn.interactable = false;
            }
            else
            {
                bool can = FestivalService.CanJoin(f, out string reason);
                joinBtn.interactable = can;
                joinLabel.text = can ? "参 加 祭 典" : "条件未齐";
                stateText.text = can ? "" : reason;
            }

            // 小游戏与限定兑换入口
            mgBtn.gameObject.SetActive(true);
            exBtn.gameObject.SetActive(true);
            bool mgDone = FestivalService.MgDone(f);
            bool mgOpen = FestivalService.CanPlayMiniGame(f, out string mgReason);
            mgBtn.interactable = mgOpen;
            mgLabel.text = mgDone ? "小游戏已领奖" : "祭典小游戏（30 秒投壶）";
            int tickets = InventoryManager.CountOf("FEST_TICKET");
            string mgLine = mgDone
                ? "今年" + f.name + "的小游戏奖励已领取。"
                : (mgOpen ? "小游戏：30 秒投壶，命中越多铜钱与祭券越多（每日最多 3 张祭券）。" : mgReason);
            mgInfo.text = mgLine + "\n临川祭券 ×" + tickets + "　·　可在「限定兑换」换取本季限定物品";
        }
    }
}
