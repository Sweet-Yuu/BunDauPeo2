using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BunDauPeo.Tests
{
    // Chụm ngón chỉ zoom khi cả hai ngón chạm trên lớp WorldDrag: đếm ngón qua OnPointerDown/Up (chuột, pointerId âm, không tính).
    public class RestaurantCameraZoomTests
    {
        private GameObject _host;
        private RestaurantCamera _camera;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("RestaurantCameraZoomTests");
            _host.SetActive(false); // OnEnable cần camera và dịch vụ; chỉ thử bộ đếm ngón nên giữ tắt.
            _camera = _host.AddComponent<RestaurantCamera>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_host);

        private static PointerEventData Pointer(int id) => new(null) { pointerId = id };

        [Test]
        public void TouchesOnWorld_AreCounted_AndReleased()
        {
            _camera.OnPointerDown(Pointer(0));
            _camera.OnPointerDown(Pointer(1));
            Assert.AreEqual(2, _camera.WorldTouches);

            _camera.OnPointerUp(Pointer(1));
            Assert.AreEqual(1, _camera.WorldTouches);
            _camera.OnPointerUp(Pointer(0));
            _camera.OnPointerUp(Pointer(0));
            Assert.AreEqual(0, _camera.WorldTouches, "không âm");
        }

        [Test]
        public void MouseButtons_DoNotCountAsPinchTouches()
        {
            _camera.OnPointerDown(Pointer(-1));
            Assert.AreEqual(0, _camera.WorldTouches);
        }
    }
}
