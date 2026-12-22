using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BunDauPeo.UI
{
    // Nối sự kiện quán → điểm hiệu ứng ở scene Quán (gắn cùng FxLayer): bụi khi đặt/nhấc nội thất (tại chỗ vừa chạm), vòng sáng khách iconic ở cửa.
    // Mưa không qua đây: nó là con của lớp mưa WeatherTint_PH (D-023 mục 8.3). Dựng lại scene khi RestaurantService đổi (đăng nhập lại) thì nối lại, như SoundTriggers.
    public class FxHooks : MonoBehaviour
    {
        private RestaurantService _attachedTo;
        [SerializeField] private FxSpot _iconicFx;
        [SerializeField] private FxSpot _placeFx;

        private void Update()
        {
            if (!ServiceLocator.TryGet<RestaurantService>(out var r) || r == _attachedTo) return;
            _attachedTo = r;
            if (r.Furniture != null) r.Furniture.Acted += OnFurniture;
            if (r.Iconic != null) r.Iconic.GuestArrived += _ => OnIconicArrived();
        }

        private void OnIconicArrived()
        {
            var cam = Camera.main;
            if (_iconicFx != null && cam != null) _iconicFx.PlayAt(cam.WorldToScreenPoint(RestaurantSpots.DoorSpot));
        }

        // Bụi tại điểm chạm cuối (đặt bằng kéo thả hoặc nút trong Kho/Cửa hàng); không có con trỏ thì giữa màn.
        private void OnFurniture(FurnitureAction action)
        {
            if (action == FurnitureAction.Bought) return;
            var pointer = Pointer.current;
            var screen = pointer != null ? pointer.position.ReadValue() : new Vector2(Screen.width / 2f, Screen.height / 2f);
            if (_placeFx != null) _placeFx.PlayAt(screen);
        }
    }
}
