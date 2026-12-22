using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Shanhai
{
    /// <summary>背包 / 商店格子的鼠标事件转发：左键、右键、悬停。</summary>
    public class SlotClickHandler : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public Action<int, int> onClick;   // (index, button: 0 左键 / 1 右键)
        public Action<int> onHover;        // index；-1 表示移出
        public int index;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData == null) return;
            if (eventData.button == PointerEventData.InputButton.Left) onClick?.Invoke(index, 0);
            else if (eventData.button == PointerEventData.InputButton.Right) onClick?.Invoke(index, 1);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            onHover?.Invoke(index);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            onHover?.Invoke(-1);
        }
    }
}
