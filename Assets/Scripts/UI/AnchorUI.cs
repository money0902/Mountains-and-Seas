using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>驿站锚点面板：列出已到过的其他驿站，付 5 文由引路人带路前往。</summary>
    public class AnchorUI : MonoBehaviour
    {
        MapController map;
        Font font;
        RectTransform root;
        Text infoText;
        readonly List<Button> btns = new List<Button>();
        readonly List<Text> labels = new List<Text>();
        readonly List<GameObject> btnRoots = new List<GameObject>();
        readonly List<string> targets = new List<string>();
        string fromMap = "";

        public bool IsOpen => root != null && root.gameObject.activeSelf;

        public void Build(Transform parent)
        {
            font = AppFonts.UI;
            root = UIFactory.Rect(parent, "AnchorPanel", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            UIFactory.FullImage(root, "Dim", null, new Color(0.05f, 0.04f, 0.03f, 0.62f), raycast: true);

            var panelImg = UIFactory.CenterImage(root, "Panel", UIFactory.Sliced("UI/panel", new Vector4(12, 12, 12, 12)), Color.white, Vector2.zero, new Vector2(700f, 620f), raycast: true);
            panelImg.type = Image.Type.Sliced;
            var panel = panelImg.rectTransform;

            UIFactory.Text(panel, "Title", "驿 站 · 锚 点 传 送", 36, Palette.Ink, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(44f, -22f), new Vector2(480f, 52f), font, false, FontStyle.Bold);
            UIFactory.Button(panel, "CloseButton", "×", new Vector2(52f, 52f), new Vector2(1f, 1f), new Vector2(-44f, -28f), font, 32, Palette.Ink, Close, false);

            infoText = UIFactory.Text(panel, "Info", "", 19, Palette.InkSoft, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(44f, -86f), new Vector2(-88f, 68f), font, false, FontStyle.Normal, 1.2f);

            for (int i = 0; i < 5; i++)
            {
                var b = UIFactory.Button(panel, "Dest" + i, "", new Vector2(520f, 50f), new Vector2(0.5f, 1f), new Vector2(0f, -166f - i * 60f), font, 22, Palette.Ink, null, true);
                int idx = i;
                b.onClick.RemoveAllListeners();
                b.onClick.AddListener(() => { AudioService.PlaySfx("sfx_click", 0.7f); OnPick(idx); });
                btns.Add(b);
                labels.Add(b.GetComponentInChildren<Text>());
                btnRoots.Add(b.gameObject);
            }

            root.gameObject.SetActive(false);
        }

        public void Bind(MapController controller) => map = controller;

        public void Open(string fromMapId)
        {
            if (root == null) return;
            fromMap = fromMapId ?? "";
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

        void OnPick(int idx)
        {
            if (idx < 0 || idx >= targets.Count) return;
            string to = targets[idx];
            if (!AnchorService.CanTeleport(fromMap, to, out string reason))
            {
                infoText.text = reason;
                AudioService.PlaySfx("sfx_error", 0.7f);
                Refresh();
                return;
            }
            Close();
            if (map != null) map.StartAnchorTravel(fromMap, to);
        }

        public void Refresh()
        {
            if (root == null || !root.gameObject.activeSelf) return;
            targets.Clear();
            var from = AnchorService.Find(fromMap);
            for (int i = 0; i < AnchorService.All.Length; i++)
            {
                var a = AnchorService.All[i];
                if (a.mapId == fromMap) continue;
                targets.Add(a.mapId);
            }

            int cost = AnchorService.Cost(fromMap, "village");
            if (from != null)
                infoText.text = "引路人「" + from.keeper + "」守在" + from.name + "旁。\n每次带路传送 " + cost + " 文，可前往曾到过的驿站；现有铜钱 " + PlayerStats.Coins + " 文。";
            else
                infoText.text = "每次带路传送 " + cost + " 文，可前往曾到过的驿站；现有铜钱 " + PlayerStats.Coins + " 文。";

            for (int i = 0; i < btns.Count; i++)
            {
                bool on = i < targets.Count;
                btnRoots[i].SetActive(on);
                if (!on) continue;
                var a = AnchorService.Find(targets[i]);
                if (a == null) { btnRoots[i].SetActive(false); continue; }
                bool unlocked = AnchorService.Unlocked(a.mapId);
                if (unlocked)
                {
                    int c = AnchorService.Cost(fromMap, a.mapId);
                    labels[i].text = "前往 · " + a.name + "（" + a.mapTitle + "）　" + c + " 文";
                    btns[i].interactable = PlayerStats.Coins >= c;
                }
                else
                {
                    labels[i].text = "？？？（尚未到过 " + a.mapTitle + "）";
                    btns[i].interactable = false;
                }
            }
        }
    }
}
