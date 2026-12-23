using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>矿洞电梯面板：选择已解锁的电梯层（5 / 10 / 15 层）或回到第 1 层入口。</summary>
    public class MineElevatorUI : MonoBehaviour
    {
        MapController map;
        Font font;
        RectTransform root;
        Text infoText;
        readonly List<Button> btns = new List<Button>();
        readonly List<Text> labels = new List<Text>();
        readonly List<GameObject> btnRoots = new List<GameObject>();
        readonly List<int> floors = new List<int>();

        public bool IsOpen => root != null && root.gameObject.activeSelf;

        public void Build(Transform parent)
        {
            font = AppFonts.UI;
            root = UIFactory.Rect(parent, "MineElevatorPanel", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;
            UIFactory.FullImage(root, "Dim", null, new Color(0.05f, 0.04f, 0.03f, 0.62f), raycast: true);

            var panelImg = UIFactory.CenterImage(root, "Panel", UIFactory.Sliced("UI/panel", new Vector4(12, 12, 12, 12)), Color.white, Vector2.zero, new Vector2(560f, 520f), raycast: true);
            panelImg.type = Image.Type.Sliced;
            var panel = panelImg.rectTransform;

            UIFactory.Text(panel, "Title", "矿 洞 电 梯", 38, Palette.Ink, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(44f, -22f), new Vector2(360f, 52f), font, false, FontStyle.Bold);
            UIFactory.Button(panel, "CloseButton", "×", new Vector2(52f, 52f), new Vector2(1f, 1f), new Vector2(-44f, -28f), font, 32, Palette.Ink, Close, false);

            infoText = UIFactory.Text(panel, "Info", "", 20, Palette.InkSoft, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(44f, -88f), new Vector2(-88f, 64f), font, false, FontStyle.Normal, 1.2f);

            for (int i = 0; i < 5; i++)
            {
                var b = UIFactory.Button(panel, "Floor" + i, "", new Vector2(380f, 56f), new Vector2(0.5f, 1f), new Vector2(0f, -178f - i * 68f), font, 24, Palette.Ink, null, true);
                int idx = i;
                b.onClick.RemoveAllListeners();
                b.onClick.AddListener(() => { AudioService.PlaySfx("sfx_click", 0.7f); OnFloor(idx); });
                btns.Add(b);
                labels.Add(b.GetComponentInChildren<Text>());
                btnRoots.Add(b.gameObject);
            }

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

        void OnFloor(int idx)
        {
            if (idx < 0 || idx >= floors.Count) return;
            int d = floors[idx];
            Close();
            if (map != null) map.MineRideElevator(d);
        }

        public void Refresh()
        {
            if (root == null || !root.gameObject.activeSelf) return;
            floors.Clear();
            var unlocked = MineManager.UnlockedElevators();
            for (int i = unlocked.Count - 1; i >= 0; i--) floors.Add(unlocked[i]);
            if (MineManager.CurrentDepth != 1) floors.Add(1);

            if (unlocked.Count == 0)
                infoText.text = "电梯井里还没有通上灵火。一路向下挖到第 " + MineManager.ElevatorStep + " 层，就能唤醒这部电梯。";
            else
                infoText.text = "已解锁电梯层：" + string.Join(" / ", System.Array.ConvertAll(unlocked.ToArray(), x => "第 " + x + " 层"))
                    + (MineManager.CurrentDepth > 0 ? "　（当前位于第 " + MineManager.CurrentDepth + " 层）" : "");

            for (int i = 0; i < btns.Count; i++)
            {
                bool on = i < floors.Count;
                btnRoots[i].SetActive(on);
                if (!on) continue;
                int d = floors[i];
                labels[i].text = d == 1 ? "回到入口（第 1 层）" : "直达 第 " + d + " 层（电梯层）";
                btns[i].interactable = d != MineManager.CurrentDepth;
            }
        }
    }
}
