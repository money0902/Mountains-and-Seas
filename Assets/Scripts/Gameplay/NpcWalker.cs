using UnityEngine;

namespace Shanhai
{
    /// <summary>
    /// 村民小人走路（v0.6）：沿时间表给出的航点步行或直线走到目标点；
    /// v0.8：停驻时按 act 做小动作（扫地 / 晾晒 / 垂钓 / 打拳…），雨雪与春季有对应表现（撑伞、雪天慢步）。
    /// </summary>
    public class NpcWalker : MonoBehaviour
    {
        public float speed = 3.0f;
        public float dwellSeconds = 1.1f;

        MapController map;
        PixelCharacter pc;
        int npcIndex;
        Interactable chat;
        Transform visual;
        Vector3 visualBase;
        Vector2[] route;
        bool routeLoop;
        int routeIdx;
        Vector2 target;
        bool hasTarget;
        bool walking;
        float dwell;
        float animT;
        float actT;
        float idleT;
        bool ready;
        string curKey;
        string curRoomId = "";
        string curMap = "";
        string curAct = "";
        bool sleeping;

        GameObject umbrella;
        SpriteRenderer umbSr;
        static Sprite umbrellaSprite;

        public int NpcIndex => npcIndex;
        public bool Sleeping => sleeping;

        public void Init(MapController ownerMap, PixelCharacter character, int index, SchedSlot slot)
        {
            map = ownerMap;
            pc = character;
            npcIndex = index;
            visual = transform.Find("Visual");
            if (visual != null) visualBase = visual.localPosition;
            chat = ScheduleService.FindNearestChat(npcIndex, transform.position);
            ready = true;
            SetSlot(slot, true);
        }

        /// <summary>切换当前时间段的目标；teleport=true 表示直接放到起点（首次出现 / 进出房屋 / 换房间）。</summary>
        public void SetSlot(SchedSlot slot, bool teleport)
        {
            if (slot == null) return;
            string key = ScheduleService.SlotKey(slot);
            if (!teleport && key == curKey) return;
            curKey = key;
            string room = slot.roomId ?? "";
            string mp = slot.map ?? "";
            if (room != curRoomId || mp != curMap) teleport = true;   // 室内外 / 换房间 / 换地图直接落点
            curRoomId = room;
            curMap = mp;
            string act = slot.act ?? "";
            if (act != curAct) { actT = 0f; curAct = act; }
            sleeping = slot.sleeping;
            route = null;
            routeLoop = false;
            routeIdx = 0;
            dwell = 0f;
            if (slot.useBaked)
            {
                hasTarget = false;
                walking = false;
                UpdateVisual(false);
                Sync();
                return;
            }
            if (slot.route != null && slot.route.Length > 0)
            {
                route = slot.route;
                routeLoop = slot.loop;
                if (teleport)
                {
                    transform.position = new Vector3(route[0].x, route[0].y, 0f);
                    routeIdx = 1;
                    if (routeIdx < route.Length)
                    {
                        target = route[routeIdx++];
                        hasTarget = true;
                    }
                    else hasTarget = false;
                }
                else
                {
                    target = route[0];
                    routeIdx = 1;
                    hasTarget = true;
                }
            }
            else
            {
                target = slot.pos;
                if (teleport)
                {
                    transform.position = new Vector3(target.x, target.y, 0f);
                    hasTarget = false;
                }
                else
                {
                    hasTarget = Vector2.Distance(transform.position, target) > 0.05f;
                }
            }
            if (!hasTarget) walking = false;
            Sync();
        }

        bool Sheltered
        {
            get { return curRoomId != "" || string.IsNullOrEmpty(curMap) || transform.position.x > 400f; }
        }

        void Update()
        {
            if (!ready || map == null) return;
            float dt = Time.deltaTime;
            idleT += dt;
            bool canMove = !map.InputBlocked && !map.EventPlaying;
            var w = SeasonWeatherService.Weather;
            bool sheltered = Sheltered;
            bool snowy = !sheltered && w == WeatherKind.Snow;
            bool spring = !sheltered && SeasonWeatherService.SeasonIndex == 0;

            if (canMove && hasTarget)
            {
                Vector2 p = transform.position;
                Vector2 d = target - p;
                float dist = d.magnitude;
                float spd = speed * (snowy ? 1.22f : 1f);
                if (dist > 0.05f)
                {
                    Vector2 step = d / dist * Mathf.Min(dist, spd * dt);
                    Vector2 np = p + step;
                    transform.position = new Vector3(np.x, np.y, 0f);
                    SetWalkFacing(step);
                    walking = true;
                    animT += dt;
                }
                else
                {
                    transform.position = new Vector3(target.x, target.y, 0f);
                    if (route != null && route.Length > 0)
                    {
                        if (dwell <= 0f) { dwell = dwellSeconds + (spring ? 0.5f : 0f); walking = false; }
                        else
                        {
                            dwell -= dt;
                            if (dwell <= 0f)
                            {
                                dwell = 0f;
                                if (routeIdx >= route.Length)
                                {
                                    if (routeLoop) routeIdx = 0;
                                    else { hasTarget = false; walking = false; }
                                }
                                if (hasTarget)
                                {
                                    target = route[routeIdx++];
                                    hasTarget = true;
                                }
                            }
                        }
                    }
                    else
                    {
                        hasTarget = false;
                        walking = false;
                    }
                }
            }
            else if (!canMove)
            {
                // 剧情 / 对话 / 休息中：原地停住，步态复位
            }
            else walking = false;

            bool acting = !walking && !hasTarget && !sleeping && curAct != "";
            if (acting) actT += dt;
            UpdateVisual(canMove && walking);
            UpdateUmbrella(!sheltered && CalendarUtil.IsRainyWeather(w) && !sleeping);
            Sync();
        }

        void SetWalkFacing(Vector2 step)
        {
            if (pc == null) return;
            bool flip = pc.flipX;
            int dir;
            if (Mathf.Abs(step.x) >= Mathf.Abs(step.y) * 0.9f)
            {
                dir = 2;
                flip = step.x < 0f;
            }
            else
            {
                dir = step.y > 0f ? 1 : 0;
            }
            pc.SetFrame(dir, 0);
            pc.SetFlip(flip);
        }

        void ResetVisual()
        {
            if (visual == null) return;
            if (visual.localPosition != visualBase) visual.localPosition = visualBase;
            if (visual.localRotation != Quaternion.identity) visual.localRotation = Quaternion.identity;
        }

        void UpdateVisual(bool moving)
        {
            if (visual == null) return;
            if (map != null && map.EventPlaying) { ResetVisual(); return; }
            if (moving)
            {
                bool snowy = !Sheltered && SeasonWeatherService.Weather == WeatherKind.Snow;
                float freq = snowy ? 13.5f : 9.5f;
                float amp = snowy ? 0.11f : 0.08f;
                float bob = Mathf.Abs(Mathf.Sin(animT * freq)) * amp;
                visual.localPosition = visualBase + new Vector3(0f, bob, 0f);
                if (visual.localRotation != Quaternion.identity) visual.localRotation = Quaternion.identity;
                return;
            }
            if (!sleeping && curAct != "" && !hasTarget)
            {
                ActPose(actT, curAct);
                return;
            }
            if (!sleeping && SeasonWeatherService.SeasonIndex == 0 && !Sheltered && SeasonWeatherService.Weather == WeatherKind.Sunny)
            {
                // 春日晴好：闲站时微微仰头看天
                float s = Mathf.Sin(idleT * 1.5f);
                visual.localPosition = visualBase + new Vector3(0f, Mathf.Abs(s) * 0.02f, 0f);
                visual.localRotation = Quaternion.Euler(0f, 0f, s * 2.5f);
                return;
            }
            ResetVisual();
        }

        void ActPose(float t, string act)
        {
            float bob = 0f, ox = 0f, rot = 0f;
            switch (act)
            {
                case "sweep": bob = Mathf.Abs(Mathf.Sin(t * 5.5f)) * 0.05f; ox = Mathf.Sin(t * 5.5f) * 0.16f; rot = -14f + Mathf.Sin(t * 5.5f) * 12f; break;
                case "dry": ox = Mathf.Sin(t * 3.6f) * 0.20f; bob = Mathf.Abs(Mathf.Sin(t * 3.6f)) * 0.03f; break;
                case "fish": bob = Mathf.Sin(t * 1.8f) * 0.015f; rot = Mathf.Sin(t * 1.8f) * 2.5f; break;
                case "sell": bob = Mathf.Abs(Mathf.Sin(t * 3.2f)) * 0.06f; ox = Mathf.Sin(t * 3.2f) * 0.05f; break;
                case "exercise": bob = Mathf.Abs(Mathf.Sin(t * 6.0f)) * 0.16f; break;
                case "work": bob = Mathf.Abs(Mathf.Sin(t * 4.4f)) * 0.05f; ox = Mathf.Sin(t * 2.2f) * 0.10f; break;
                case "chess": bob = Mathf.Sin(t * 1.4f) * 0.015f; ox = Mathf.Sin(t * 1.1f) * 0.04f; break;
                case "cards": bob = Mathf.Abs(Mathf.Sin(t * 2.6f)) * 0.04f; ox = Mathf.Sin(t * 4.0f) * 0.07f; rot = Mathf.Sin(t * 2.0f) * 5f; break;
                case "chat": ox = Mathf.Sin(t * 1.3f) * 0.06f; bob = Mathf.Abs(Mathf.Sin(t * 2.4f)) * 0.03f; rot = Mathf.Sin(t * 1.3f) * 3f; break;
                case "play": bob = Mathf.Abs(Mathf.Sin(t * 5.2f)) * 0.11f; ox = Mathf.Sin(t * 2.6f) * 0.22f; break;
                case "read": bob = Mathf.Sin(t * 1.7f) * 0.015f; rot = Mathf.Sin(t * 0.9f) * 2.5f; break;
            }
            visual.localPosition = visualBase + new Vector3(ox, bob, 0f);
            visual.localRotation = Quaternion.Euler(0f, 0f, rot);
        }

        // ------------------------------------------------------------ 雨天小伞
        static Sprite UmbrellaSprite()
        {
            if (umbrellaSprite != null) return umbrellaSprite;
            const int S = 16;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            var clear = new Color(0f, 0f, 0f, 0f);
            for (int i = 0; i < S * S; i++) tex.SetPixel(i % S, i / S, clear);
            Color canopy = new Color(0.80f, 0.18f, 0.16f, 1f);
            Color dark = new Color(0.55f, 0.10f, 0.10f, 1f);
            Color hi = new Color(0.94f, 0.34f, 0.27f, 1f);
            Color pole = new Color(0.42f, 0.30f, 0.18f, 1f);
            for (int y = 8; y <= 14; y++)
            {
                int dx = y >= 13 ? 4 : (y >= 11 ? 6 : 7);
                for (int x = 8 - dx; x <= 7 + dx; x++)
                {
                    if (x < 0 || x >= S) continue;
                    Color c = canopy;
                    if (y == 8) c = dark;
                    else if (x >= 5 && x <= 9 && y >= 11) c = hi;
                    else if (x == 8 - dx || x == 7 + dx) c = dark;
                    tex.SetPixel(x, y, c);
                }
            }
            for (int y = 9; y <= 13; y++) { tex.SetPixel(4, y, dark); tex.SetPixel(11, y, dark); }
            for (int y = 2; y <= 8; y++) tex.SetPixel(8, y, pole);
            tex.SetPixel(7, 1, pole); tex.SetPixel(6, 1, pole); tex.SetPixel(6, 2, pole);
            tex.Apply();
            umbrellaSprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.1f), 16f);
            umbrellaSprite.name = "RuntimeUmbrella";
            return umbrellaSprite;
        }

        void UpdateUmbrella(bool show)
        {
            if (!show)
            {
                if (umbrella != null && umbrella.activeSelf) umbrella.SetActive(false);
                return;
            }
            if (umbrella == null)
            {
                umbrella = new GameObject("Umbrella");
                umbrella.transform.SetParent(transform, false);
                umbrella.transform.localPosition = new Vector3(0.38f, 1.15f, 0f);
                umbrella.transform.localScale = new Vector3(0.9f, 0.9f, 1f);
                umbSr = umbrella.AddComponent<SpriteRenderer>();
                umbSr.sprite = UmbrellaSprite();
            }
            if (!umbrella.activeSelf) umbrella.SetActive(true);
            umbSr.sortingOrder = 1000 + Mathf.RoundToInt(-transform.position.y * 100f) + 30;
        }

        void Sync()
        {
            if (map == null) return;
            if (chat == null || !chat.Available) chat = ScheduleService.FindNearestChat(npcIndex, transform.position);
            ScheduleService.SyncNpcAttachments(map, npcIndex, transform.position, chat, sleeping);
        }
    }
}
