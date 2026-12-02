using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BunDauPeo.UI
{
    // Camera của quán (spec Nội thất 5.2): kéo trên lớp WorldDrag (Image trong suốt dưới mọi HUD) dời tâm camera, kẹp trong hộp quanh sàn.
    public class RestaurantCamera : MonoBehaviour, IDragHandler
    {
        // Tâm mặc định: giữa sàn hơi lên trên để thấy hai tường, dời 0,4 sang phải để sàn không chạm thanh quán đang mở ở 16:10.
        public static readonly Vector2 Home = new(0.4f, -1.6f);
        private const float CameraZ = -10f;

        [SerializeField] private Camera _camera;
        // Mặc định khi chưa có RestaurantConfig (test); OnEnable lấy từ config.
        [SerializeField] private float _panLimit = 3f;

        public Camera Camera => _camera;
        public Vector2 Center => _camera.transform.position;

        public static Vector2 Clamp(Vector2 center, float limit) =>
            new(Mathf.Clamp(center.x, Home.x - limit, Home.x + limit), Mathf.Clamp(center.y, Home.y - limit, Home.y + limit));

        private void OnEnable()
        {
            try
            {
                var config = ServiceLocator.Get<RestaurantService>().Config;
                _camera.orthographicSize = config.CameraSize;
                _panLimit = config.PanLimit;
            }
            catch (System.InvalidOperationException)
            {
                // Không có dịch vụ (test dựng tay): giữ giá trị trong scene.
            }

            MoveTo(Home);
        }

        public void OnDrag(PointerEventData eventData) => Pan(eventData.delta);

        // Kéo `screenDelta` pixel: thế giới đi theo ngón tay nên tâm đi ngược lại.
        public void Pan(Vector2 screenDelta)
        {
            var perPixel = 2f * _camera.orthographicSize / Mathf.Max(1, _camera.pixelHeight);
            MoveTo(Center - screenDelta * perPixel);
        }

        // Đưa điểm thế giới ra giữa màn (kẹp trong hộp kéo).
        public void FocusOn(Vector2 world) => MoveTo(world);

        private void MoveTo(Vector2 center)
        {
            var clamped = Clamp(center, _panLimit);
            _camera.transform.position = new Vector3(clamped.x, clamped.y, CameraZ);
        }
    }
}
