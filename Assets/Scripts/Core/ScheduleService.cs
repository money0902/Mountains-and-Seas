using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Shanhai
{
    public class SchedSlot
    {
        public string map = "";      // 空 = 不在场（歇息）
        public Vector2 pos;
        public bool useBaked;        // true = 沿用场景里烘焙好的站位
        public string place = "";
    }

    public class NpcSched
    {
        public SchedSlot[] slots = new SchedSlot[4]; // 0 清晨 / 1 白天 / 2 黄昏 / 3 夜晚
    }

    /// <summary>
    /// C2 村民行程：15 位村民按时段（清晨 / 白天 / 黄昏 / 夜晚）出现在各自该在的地方；
    /// 烘焙在多个场景的重复 NPC（阿绯、岑伯）由行程统一决定去留，不再重复出现。
    /// </summary>
    public static class ScheduleService
    {
        static SchedSlot P(string map, float x, float y, string place)
            => new SchedSlot { map = map, pos = new Vector2(x, y), place = place };
        static SchedSlot B(string map, string place)
            => new SchedSlot { map = map, useBaked = true, place = place };
        static SchedSlot Away(string place) => new SchedSlot { map = "", place = place };

        static readonly int[] FestivalVisitors = { 0, 2, 3, 5, 12, 13, 14 };

        static Vector2 FestPos(int i)
        {
            switch (i)
            {
                case 0: return new Vector2(16.6f, 4.8f);
                case 2: return new Vector2(23.4f, 5.2f);
                case 3: return new Vector2(23.4f, 1.0f);
                case 5: return new Vector2(18.6f, 5.4f);
                case 12: return new Vector2(16.4f, 0.2f);
                case 13: return new Vector2(19.0f, 0.0f);
                default: return new Vector2(23.8f, 3.0f);
            }
        }

        public static readonly NpcSched[] All =
        {
            new NpcSched { slots = new[] { // 0 阿禾
                P("village", -14.5f, 6.8f, "招摇村 · 田埂"), P("village", -14.5f, 6.8f, "招摇村 · 田埂"),
                P("village", -10.0f, 2.0f, "招摇村 · 村口老井旁"), Away("已回屋歇下") } },
            new NpcSched { slots = new[] { // 1 岑伯
                P("forest", 22.6f, 15.8f, "青丘林 · 古树空地"), P("forest", 22.6f, 15.8f, "青丘林 · 古树空地"),
                P("forest", 6.0f, -2.0f, "青丘林 · 石圈遗迹边"), Away("已回林中小屋歇下") } },
            new NpcSched { slots = new[] { // 2 阿桑
                P("village", -14.2f, -5.0f, "招摇村 · 自家院前"), P("forest", 18.4f, -10.0f, "青丘林 · 迷谷林采药"),
                P("village", -14.2f, -5.0f, "招摇村 · 自家院前"), Away("已回家歇下") } },
            new NpcSched { slots = new[] { // 3 柳先生
                P("village", 13.8f, 6.5f, "招摇村 · 村塾"), P("village", 13.8f, 6.5f, "招摇村 · 村塾"),
                P("village", 9.0f, 0.4f, "招摇村 · 村塾外散步"), P("village", 13.8f, 6.5f, "招摇村 · 村塾夜读") } },
            new NpcSched { slots = new[] { // 4 阿绯（仅青丘林）
                Away("在狐祠歇息"), P("forest", -24.2f, -15.2f, "青丘林 · 狐祠"),
                P("forest", -24.2f, -15.2f, "青丘林 · 狐祠"), P("forest", -24.2f, -15.2f, "青丘林 · 狐祠（月下）") } },
            new NpcSched { slots = new[] { // 5 阿满
                P("village", 21.2f, 13.4f, "招摇村 · 花圃"), P("city", 20.0f, 3.6f, "临川市 · 街心广场卖花"),
                P("village", 21.2f, 13.4f, "招摇村 · 花圃"), Away("已回家歇下") } },
            new NpcSched { slots = new[] { // 6 柳婶
                B("city", "临川市 · 拾穗杂货"), B("city", "临川市 · 拾穗杂货"), B("city", "临川市 · 拾穗杂货"), Away("杂货店打烊歇下了") } },
            new NpcSched { slots = new[] { // 7 铁叔
                B("city", "临川市 · 铁匠铺"), B("city", "临川市 · 铁匠铺"), B("city", "临川市 · 铁匠铺"), Away("铁匠铺熄火歇下了") } },
            new NpcSched { slots = new[] { // 8 鲁师傅
                B("city", "临川市 · 木工坊"), B("city", "临川市 · 木工坊"), B("city", "临川市 · 木工坊"), Away("木工坊收工歇下了") } },
            new NpcSched { slots = new[] { // 9 沈先生
                B("city", "临川市 · 博古斋"), B("city", "临川市 · 博古斋"), B("city", "临川市 · 博古斋"), Away("博古斋闭门歇下了") } },
            new NpcSched { slots = new[] { // 10 苏先生
                B("city", "临川市 · 回春堂"), B("city", "临川市 · 回春堂"), B("city", "临川市 · 回春堂"), Away("回春堂闭馆歇下了") } },
            new NpcSched { slots = new[] { // 11 阿蘅
                B("city", "临川市 · 食肆"), B("city", "临川市 · 食肆"), B("city", "临川市 · 食肆"), B("city", "临川市 · 食肆夜市") } },
            new NpcSched { slots = new[] { // 12 街坊·阿伯
                B("city", "临川市 · 东门老街"), B("city", "临川市 · 东门老街"), P("city", 20.0f, 4.8f, "临川市 · 街心小广场"), Away("已回家歇下") } },
            new NpcSched { slots = new[] { // 13 街坊·小满
                B("city", "临川市 · 东门老街"), B("city", "临川市 · 东门老街"), P("city", 22.6f, 0.6f, "临川市 · 街心小广场"), Away("已回家歇下") } },
            new NpcSched { slots = new[] { // 14 街坊·茶客
                P("city", 20.4f, 5.0f, "临川市 · 街心广场茶座"), P("city", 20.4f, 5.0f, "临川市 · 街心广场茶座"),
                B("city", "临川市 · 东门老街"), Away("已回家歇下") } },
        };

        static readonly Dictionary<int, Vector3> basePos = new Dictionary<int, Vector3>();

        public static bool IsFestivalVisitor(int npcIndex)
        {
            for (int i = 0; i < FestivalVisitors.Length; i++) if (FestivalVisitors[i] == npcIndex) return true;
            return false;
        }

        public static SchedSlot Current(int npcIndex)
        {
            if (npcIndex < 0 || npcIndex >= All.Length) return Away("云游在外");
            int phase = Mathf.Clamp(TimeService.Phase, 0, 3);
            var fest = FestivalService.Today;
            if (fest != null && phase == 1 && IsFestivalVisitor(npcIndex))
            {
                return new SchedSlot
                {
                    map = FestivalService.PlazaMapId,
                    pos = FestPos(npcIndex),
                    place = "临川市 · 街心广场（" + fest.name + "）",
                };
            }
            // 村长阿禾：按主线进度主动出现在指引点（包括夜里也在等）
            if (npcIndex == 0 && VillageQuestService.TryGuideSlot(phase, out SchedSlot guide, out bool atNotice)) return guide;
            return All[npcIndex].slots[phase] ?? Away("歇下了");
        }

        /// <summary>此刻在哪（给手札好感页用）。</summary>
        public static string WhereText(int npcIndex)
        {
            var s = Current(npcIndex);
            return string.IsNullOrEmpty(s.map) ? s.place : s.place;
        }

        static void MoveLabel(MapController map, int npcIndex, Vector2 worldPos, bool visible)
        {
            var labels = map.transform.Find("WorldLabels");
            if (labels == null) return;
            string[] names = { "NPC" + (npcIndex + 1) + "Tag", "NPCR_" + (npcIndex + 1) + "Tag" };
            for (int n = 0; n < names.Length; n++)
            {
                var t = labels.Find(names[n]);
                if (t == null) continue;
                if (t.gameObject.activeSelf != visible) t.gameObject.SetActive(visible);
                if (!visible) continue;
                var ui = t.GetComponent<Text>();
                if (ui != null)
                {
                    string nm = VillagerService.Get(npcIndex).name;
                    if (ui.text != nm) ui.text = nm;
                }
                var rt = t as RectTransform;
                if (rt != null) rt.anchoredPosition = (worldPos + new Vector2(0f, 1.55f)) / 0.02f;
                else t.position = new Vector3(worldPos.x, worldPos.y + 1.55f, 0f);
            }
        }

        static void SpawnRuntimeNpc(MapController map, int npcIndex, Vector2 pos)
        {
            var prof = VillagerService.Get(npcIndex);
            var go = new GameObject("RuntimeNPC_" + npcIndex);
            go.transform.SetParent(map.transform, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.SetActive(false);
            var pc = go.AddComponent<PixelCharacter>();
            pc.npcIndex = npcIndex;
            pc.facing = 0;
            pc.frame = 0;
            go.SetActive(true);   // Awake → Build

            var chatGo = new GameObject("RuntimeChat_" + npcIndex);
            chatGo.transform.SetParent(go.transform, false);
            chatGo.transform.position = new Vector3(pos.x, pos.y + 0.2f, 0f);
            var it = chatGo.AddComponent<Interactable>();
            it.kind = InteractKind.Chat;
            it.npcIndex = npcIndex;
            it.prompt = "交谈 · " + prof.name;
            it.title = prof.name;
            it.radius = 2.0f;

            var labels = map.transform.Find("WorldLabels");
            if (labels != null)
            {
                var txt = UIFactory.CenterText(labels, "NPCR_" + (npcIndex + 1) + "Tag", prof.name, 34, Palette.ParchmentLight,
                    TextAnchor.MiddleCenter, Vector2.zero, new Vector2(520f, 90f), AppFonts.UI, shadow: true);
                txt.fontStyle = FontStyle.Bold;
                txt.rectTransform.anchoredPosition = (pos + new Vector2(0f, 1.55f)) / 0.02f;
            }
        }

        /// <summary>按当前时段与节日，把本场景里的村民、交谈点与名字标签摆到该在的位置（缺失的补生成）。</summary>
        public static void Apply(MapController map)
        {
            if (map == null) return;
            var seen = new HashSet<int>();

            var labelRoot = map.transform.Find("WorldLabels");
            if (labelRoot != null)
            {
                for (int i = 0; i < VillagerService.Count; i++)
                {
                    var tag = labelRoot.Find("NPC" + (i + 1) + "Tag");
                    if (tag != null && tag.gameObject.activeSelf) tag.gameObject.SetActive(false);
                }
            }

            var chars = UnityEngine.Object.FindObjectsOfType<PixelCharacter>(true);
            for (int c = 0; c < chars.Length; c++)
            {
                var pc = chars[c];
                if (pc == null || pc.npcIndex < 0 || pc.npcIndex >= VillagerService.Count) continue;
                if (!string.IsNullOrEmpty(pc.beastKey)) continue;
                int i = pc.npcIndex;
                var slot = Current(i);
                bool here = slot.map == map.mapId;
                if (pc.gameObject.activeSelf != here) pc.gameObject.SetActive(here);
                if (!here) continue;
                bool runtime = pc.gameObject.name.StartsWith("RuntimeNPC_");
                Vector2 pos;
                if (slot.useBaked && !runtime)
                {
                    int id = pc.GetInstanceID();
                    if (!basePos.TryGetValue(id, out Vector3 bp)) { bp = pc.transform.position; basePos[id] = bp; }
                    pos = bp;
                }
                else pos = slot.pos;
                pc.transform.position = new Vector3(pos.x, pos.y, 0f);
                MoveLabel(map, i, pos, true);
                seen.Add(i);
            }

            var its = UnityEngine.Object.FindObjectsOfType<Interactable>(true);
            for (int c = 0; c < its.Length; c++)
            {
                var it = its[c];
                if (it == null || it.kind != InteractKind.Chat) continue;
                int i = it.npcIndex;
                if (i < 0 || i >= VillagerService.Count) continue;
                var slot = Current(i);
                bool here = slot.map == map.mapId;
                if (it.gameObject.activeSelf != here) it.gameObject.SetActive(here);
                if (!here) continue;
                bool runtime = it.gameObject.name.StartsWith("RuntimeChat_");
                Vector2 pos;
                if (slot.useBaked && !runtime)
                {
                    if (!it.schedHasBase) { it.schedHasBase = true; it.schedBasePos = it.transform.position; }
                    pos = it.schedBasePos;
                }
                else pos = slot.pos + new Vector2(0f, 0.2f);
                it.transform.position = new Vector3(pos.x, pos.y, 0f);
            }

            for (int i = 0; i < VillagerService.Count; i++)
            {
                var slot = Current(i);
                if (slot.map != map.mapId) continue;
                if (seen.Contains(i)) continue;
                Vector2 pos = slot.useBaked ? new Vector2(20f, 2f) : slot.pos;
                SpawnRuntimeNpc(map, i, pos);
                MoveLabel(map, i, pos, true);
            }

            // 祭典交互点：只在祭典当天出现
            bool festDay = FestivalService.Today != null;
            for (int c = 0; c < its.Length; c++)
            {
                var it = its[c];
                if (it == null || it.kind != InteractKind.Festival) continue;
                if (it.gameObject.activeSelf != festDay) it.gameObject.SetActive(festDay);
            }
        }
    }
}
