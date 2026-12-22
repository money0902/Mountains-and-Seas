using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>E2 四季祭典面板：临川街心小广场，带齐指定物品即可参加，领奖励并提升全体好感。</summary>
    public class FestivalUI : MonoBehaviour
    {
        MapController map;
        Font font;
        RectTransform root;
        Text titleText;
        Text descText;
        Text taskText;
        Text progressText;
        Text rewardText;
        Text stateText;
        Button joinBtn;
        Text joinLabel;

        public bool IsOpen => root != null && root.gameObject.activeSelf;

        public void Build(Transform parent)
        {
            font = AppFonts.UI;
            root = UIFactory.Rect(parent, "FestivalPanel", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            UIFactory.FullImage(root, "Dim", null, new Color(0.05f, 0.04f, 0.03f, 0.62f), raycast: true);

            var panelImg = UIFactory.CenterImage(root, "Panel", UIFactory.Sliced("UI/panel", new Vector4(12, 12, 12, 12)), Color.white, Vector2.zero, new Vector2(780f, 600f), raycast: true);
            panelImg.type = Image.Type.Sliced;
            var panel = panelImg.rectTransform;

            titleText = UIFactory.Text(panel, "Title", "临 川 祭 典", 40, Palette.Ink, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -24f), new Vector2(560f, 54f), font, false, FontStyle.Bold);
            UIFactory.Text(panel, "Sub", "临川市 · 街心小广场 · 每季第 14 天 · 9:00–17:00", 21, Palette.InkSoft, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -78f), new Vector2(560f, 30f), font);
            UIFactory.Button(panel, "CloseButton", "×", new Vector2(52f, 52f), new Vector2(1f, 1f), new Vector2(-48f, -30f), font, 32, Palette.Ink, Close, false);

            descText = UIFactory.Text(panel, "Desc", "", 24, Palette.Ink, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(48f, -132f), new Vector2(-96f, 96f), font, false, FontStyle.Normal, 1.3f);

            UIFactory.CenterImage(panel, "Divider1", PixelArt.UI("divider"), Palette.WithAlpha(Palette.Gold, 0.7f), new Vector2(0f, 70f), new Vector2(684f, 4f));
            taskText = UIFactory.Text(panel, "Task", "", 25, Palette.Ink, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(48f, -236f), new Vector2(-96f, 36f), font, false, FontStyle.Bold);
            progressText = UIFactory.Text(panel, "Progress", "", 23, new Color(0.18f, 0.46f, 0.24f), TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(48f, -280f), new Vector2(-96f, 32f), font, false, FontStyle.Bold);
            rewardText = UIFactory.Text(panel, "Reward", "", 22, new Color(0.62f, 0.42f, 0.12f), TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(48f, -326f), new Vector2(-96f, 96f), font, false, FontStyle.Normal, 1.25f);

            stateText = UIFactory.Text(panel, "State", "", 21, Palette.InkSoft, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-110f, 40f), new Vector2(440f, 62f), font);
            joinBtn = UIFactory.Button(panel, "Join", "参 加 祭 典", new Vector2(210f, 58f), new Vector2(1f, 0f), new Vector2(-150f, 72f), font, 26, Palette.Ink, OnJoin, true);
            joinLabel = joinBtn.GetComponentInChildren<Text>();

            root.gameObject.SetActive(false);
        }

        public void Bind(MapController controller) => map = controller;

        public void Open()
        {
            if (root == null) return;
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
        }
    }
}
