using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BunDauPeo.UI
{
    // Nối sự kiện quán → hiệu ứng ở scene Quán (gắn cùng FxLayer): bụi khi đặt/nhấc nội thất (tại chỗ vừa chạm), vòng sáng khách iconic ở cửa,
    // mưa (lặp cho tới khi tạnh). Dựng lại scene khi RestaurantService đổi (đăng nhập lại) thì nối lại, như SoundTriggers.
    public class FxHooks : MonoBehaviour
    {
        private RestaurantService _attachedTo;
        private bool _rainOn;

        private void Update()
        {
            if (!ServiceLocator.TryGet<RestaurantService>(out var r) || r == _attachedTo) return;
            _attachedTo = r;
            if (r.Furniture != null) r.Furniture.Acted += OnFurniture;
            if (r.Iconic != null) r.Iconic.GuestArrived += _ => Fx.BurstWorld(FxId.IconicArrive, RestaurantSpots.DoorSpot);
            if (r.Weather != null)
            {
                r.Weather.Changed += () => OnWeather(r.Weather.IsRaining);
                OnWeather(r.Weather.IsRaining);
            }
        }

        // Bụi tại điểm chạm cuối (đặt bằng kéo thả hoặc nút trong Kho/Cửa hàng); không có con trỏ thì giữa màn.
        private void OnFurniture(FurnitureAction action)
        {
            if (action == FurnitureAction.Bought) return;
            var pointer = Pointer.current;
            var screen = pointer != null ? pointer.position.ReadValue() : new Vector2(Screen.width / 2f, Screen.height / 2f);
            if (FxLayer.Current != null) FxLayer.Current.PlayAtScreen(FxId.PlacePuff, screen);
        }

        private void OnWeather(bool raining)
        {
            if (raining == _rainOn || FxLayer.Current == null) return;
            _rainOn = raining;
            if (raining) FxLayer.Current.PlayAtScreen(FxId.Rain, new Vector2(Screen.width / 2f, Screen.height));
            else FxLayer.Current.StopAll(FxId.Rain);
        }
    }
}
