using UnityEngine;
using UnityEngine.EventSystems;

namespace BunDauPeo.UI
{
    // Lớp trong suốt phủ màn khi Menu quán mở: chạm vào đây chỉ đóng Menu. Không phải Button để các test bố cục nút không coi nó là nút.
    public class MenuBlocker : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private RestaurantMenu _menu;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_menu != null) _menu.Close();
        }
    }
}
