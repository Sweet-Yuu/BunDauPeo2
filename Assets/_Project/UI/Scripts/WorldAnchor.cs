using UnityEngine;

namespace BunDauPeo.UI
{
    // Giữ một RectTransform của HUD (Canvas Overlay) trên quầy thu ngân trong thế giới: chữ tiền bay ra từ máy tính tiền dù camera đã kéo.
    public class WorldAnchor : MonoBehaviour
    {
        [SerializeField] private Camera _camera;
        [SerializeField] private FurnitureWorldView _furniture;
        [SerializeField] private float _lift = 0.6f;

        private void LateUpdate()
        {
            var cashier = _furniture.Spots.Cashier(0);
            var screen = _camera.WorldToScreenPoint(new Vector3(cashier.x, cashier.y + _lift, 0f));
            transform.position = new Vector3(screen.x, screen.y, 0f);
        }
    }
}
