using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Shanhai
{
    /// <summary>
    /// 工具 / 快捷栏操作：F / 空格 / 鼠标左键 → 先判定农田（锄地、播种、浇水、收获），再找资源节点采集；
    /// 1–8、滚轮与鼠标点击快捷栏切换选中格；手持消耗品时直接食用；手持木箱时打开箱笼。
    /// 自动匹配工具：即使当前手持的不是对应工具，只要背包带着就会自动切换到合适的那把。
    /// </summary>
    public class ToolUseController : MonoBehaviour
    {
        [Header("采集参数")]
        [Tooltip("以玩家为圆心寻找资源节点的范围")]
        public float range = 1.45f;
        [Tooltip("两次挥击之间的冷却（秒）")]
        public float cooldown = 0.35f;
        [Tooltip("挥击停顿时间（秒）")]
        public float swingTime = 0.15f;

        PlayerController player;
        MapController map;
        float nextReady;
        float nextEatReady;

        void Awake()
        {
            player = GetComponent<PlayerController>();
        }

        void Update()
        {
            map = MapController.Instance;
            if (map == null) return;
            if (map.InputBlocked) return;

            // 快捷栏：1–8 与滚轮
            for (int i = 0; i < InventoryManager.HotbarSize; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) InventoryManager.SelectedIndex = i;
            }
            float wheel = Input.GetAxisRaw("Mouse ScrollWheel");
            if (wheel > 0.01f)
                InventoryManager.SelectedIndex = (InventoryManager.SelectedIndex + InventoryManager.HotbarSize - 1) % InventoryManager.HotbarSize;
            else if (wheel < -0.01f)
                InventoryManager.SelectedIndex = (InventoryManager.SelectedIndex + 1) % InventoryManager.HotbarSize;

            if (!Input.GetKeyDown(KeyCode.F) && !Input.GetKeyDown(KeyCode.Space) && !Input.GetMouseButtonDown(0)) return;
            // F / 空格优先用于交互与采摘（由 MapController 处理）
            if ((Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Space)) && map.NearInteractableOrForage) return;
            if (Time.time < nextReady) return;
            TryUse();
        }

        void TryUse()
        {
            var selSlot = InventoryManager.GetSlot(InventoryManager.SelectedIndex);
            string selId = selSlot != null ? selSlot.id : null;

            // 手持木箱：打开箱笼
            if (selId == "CRAFT_CHEST")
            {
                if (map != null) map.OpenChest();
                return;
            }

            // 农田：锄地 / 播种 / 浇水 / 收获
            var farming = FarmingManager.Instance;
            if (farming != null && farming.TryAct(selId, out bool did))
            {
                if (did) nextReady = Time.time + cooldown * 0.6f;
                return;
            }

            // 手持消耗品：直接食用 / 使用
            var sel = InventoryManager.SelectedDef;
            if (sel != null && sel.usable && !sel.IsTool)
            {
                if (Time.time < nextEatReady) return;
                nextEatReady = Time.time + 0.4f;
                if (ShopService.UseItem(InventoryManager.SelectedIndex, out string useMsg))
                {
                    map.hud.Toast(useMsg);
                    map.RequestSave();
                }
                else if (!string.IsNullOrEmpty(useMsg)) map.hud.Toast(useMsg);
                return;
            }

            var node = FindTarget();
            if (node == null) return;

            ToolKind tool = node.RequiredTool;
            string toolId = node.RequiredToolId;
            if (InventoryManager.CountOf(toolId) <= 0)
            {
                map.hud.Toast("需要" + ToolName(tool) + "才能采集" + node.KindName + "。");
                return;
            }

            int cost = PlayerStats.EnergyCost(tool);
            if (PlayerStats.Energy < cost)
            {
                map.hud.Toast("太累了，先吃点东西，或回归庐歇一会儿。");
                return;
            }

            nextReady = Time.time + cooldown;
            PlayerStats.SpendEnergy(cost);
            StartCoroutine(SwingRoutine(node, tool));
        }

        ResourceNode FindTarget()
        {
            Vector2 p = transform.position;
            Vector2 facing = player != null ? player.FacingDir : Vector2.down;
            ResourceNode best = null;
            float bestScore = float.MaxValue;
            var all = FindObjectsOfType<ResourceNode>();
            for (int i = 0; i < all.Length; i++)
            {
                var n = all[i];
                if (n == null || n.harvested || !n.NeedsTool) continue;
                Vector2 d = (Vector2)n.transform.position - p;
                float dist = d.magnitude;
                if (dist > range) continue;
                float dot = dist > 0.05f ? Vector2.Dot(d / dist, facing) : 1f;
                // 距离大于 0.5 时必须位于面向的一侧
                if (dist > 0.5f && dot < 0.1f) continue;
                float score = dist - dot * 0.45f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = n;
                }
            }
            return best;
        }

        static string ToolName(ToolKind tool)
        {
            switch (tool)
            {
                case ToolKind.Axe: return "斧";
                case ToolKind.Pick: return "镐";
                case ToolKind.Scythe: return "镰刀";
            }
            return "工具";
        }

        IEnumerator SwingRoutine(ResourceNode node, ToolKind tool)
        {
            if (player != null) player.HoldFor(swingTime);
            // 面向目标
            if (node != null)
            {
                Vector2 d = (Vector2)node.transform.position - (Vector2)transform.position;
                if (player != null && player.visual != null)
                {
                    if (Mathf.Abs(d.x) >= Mathf.Abs(d.y))
                    {
                        player.visual.SetFrame(2, 0);
                        player.visual.SetFlip(d.x < 0f);
                    }
                    else
                    {
                        player.visual.SetFrame(d.y > 0f ? 1 : 0, 0);
                        player.visual.SetFlip(false);
                    }
                }
            }
            yield return new WaitForSeconds(swingTime);
            if (node == null || node.harvested) yield break;

            int dmg = tool == ToolKind.Scythe ? 1 : PlayerStats.ToolDamage(tool);
            bool done = node.Hit(dmg, out bool bagFull, out List<SlotData> gained);
            if (bagFull)
            {
                map.hud.Toast("背包已满，放不下" + node.KindName + "的掉落。");
                yield break;
            }
            if (done && gained != null)
            {
                for (int i = 0; i < gained.Count; i++)
                    map.hud.ToastItem(gained[i].id, gained[i].count);
                map.RequestSave();
            }
        }
    }
}
