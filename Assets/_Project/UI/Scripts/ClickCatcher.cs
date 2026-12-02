using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BunDauPeo.UI
{
    // Lớp trong suốt phủ cả màn nhận cú bấm ra ngoài (menu Quản lý). Không phải Button: các test bố cục quét mọi Button của HUD
    // (không đè vạch 120 px, nút Thông báo, dấu "!"), mà lớp này phủ kín màn.
    public class ClickCatcher : MonoBehaviour, IPointerClickHandler
    {
        public event Action Clicked;

        public void OnPointerClick(PointerEventData eventData) => Clicked?.Invoke();
    }
}
