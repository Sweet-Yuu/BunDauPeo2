using System.Reflection;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;

namespace BunDauPeo.Tests
{
    // Chụm ngón chỉ zoom khi cả hai ngón chạm trên lớp WorldDrag. Với InputSystemUIInputModule: pointerId chuột/bút là deviceId (DƯƠNG),
    // chạm là (deviceId << 24) + touchId; loại con trỏ nằm ở ExtendedPointerEventData.pointerType, nên đếm theo loại chứ không theo dấu pointerId.
    public class RestaurantCameraZoomTests
    {
        private GameObject _host;
        private RestaurantCamera _camera;
        private EventSystem _eventSystem;

        [SetUp]
        public void SetUp()
        {
            _host = new GameObject("RestaurantCameraZoomTests");
            _eventSystem = _host.AddComponent<EventSystem>();
            _host.SetActive(false); // OnEnable cần camera; mỗi test tự bật khi cần.
            _camera = _host.AddComponent<RestaurantCamera>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_host);

        private PointerEventData Pointer(int id, UIPointerType type) => new ExtendedPointerEventData(_eventSystem) { pointerId = id, pointerType = type };

        [Test]
        public void TouchesOnWorld_AreCounted_AndReleased()
        {
            var first = (1 << 24) + 0;
            var second = (1 << 24) + 1;
            _camera.OnPointerDown(Pointer(first, UIPointerType.Touch));
            _camera.OnPointerDown(Pointer(second, UIPointerType.Touch));
            Assert.AreEqual(2, _camera.WorldTouches);

            _camera.OnPointerUp(Pointer(second, UIPointerType.Touch));
            Assert.AreEqual(1, _camera.WorldTouches);
            _camera.OnPointerUp(Pointer(first, UIPointerType.Touch));
            _camera.OnPointerUp(Pointer(first, UIPointerType.Touch));
            Assert.AreEqual(0, _camera.WorldTouches, "không âm");
        }

        // Chuột có pointerId DƯƠNG (deviceId): giữ trái rồi phải không được thành "hai ngón".
        [Test]
        public void Mouse_WithPositivePointerId_IsNotATouch()
        {
            _camera.OnPointerDown(Pointer(7, UIPointerType.MouseOrPen));
            _camera.OnPointerDown(Pointer(7, UIPointerType.MouseOrPen));
            Assert.AreEqual(0, _camera.WorldTouches);
        }

        // Chạm có thể có pointerId ÂM khi deviceId ≥ 128 ((128 << 24) tràn int): vẫn là chạm.
        [Test]
        public void Touch_WithNegativePointerId_StillCounts()
        {
            _camera.OnPointerDown(Pointer(int.MinValue + 5, UIPointerType.Touch));
            Assert.AreEqual(1, _camera.WorldTouches);
        }

        private Camera EnableWithCamera()
        {
            var cam = new GameObject("Cam").AddComponent<Camera>();
            var so = new UnityEditor.SerializedObject(_camera);
            so.FindProperty("_camera").objectReferenceValue = cam;
            so.ApplyModifiedPropertiesWithoutUndo();
            _host.SetActive(true);
            return cam;
        }

        // Module xoá con trỏ chạm mà không gửi OnPointerUp (FilterPointerStatesByType, ResetPointers): đếm không được kẹt, Update kẹp theo số ngón thật.
        [Test]
        public void StuckTouches_AreClampedToRealFingers_OnUpdate()
        {
            var cam = EnableWithCamera();
            try
            {
                _camera.OnPointerDown(Pointer((1 << 24) + 0, UIPointerType.Touch));
                _camera.OnPointerDown(Pointer((1 << 24) + 1, UIPointerType.Touch));
                Assert.AreEqual(2, _camera.WorldTouches);

                Run("LateUpdate");

                Assert.AreEqual(0, _camera.WorldTouches, "không còn ngón nào chạm thật nên đếm về 0");
            }
            finally { Object.DestroyImmediate(cam.gameObject); }
        }

        private void Run(string method) => typeof(RestaurantCamera).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(_camera, null);

        // Kẹp phải chạy SAU EventSystem.Update (nơi OnPointerUp được gửi): kẹp ở Update (cùng thứ tự 0) có thể hạ đếm trước, rồi OnPointerUp hạ tiếp lần nữa khi ngón kia vẫn chạm.
        [Test]
        public void Update_DoesNotClampTouches()
        {
            var cam = EnableWithCamera();
            try
            {
                _camera.OnPointerDown(Pointer((1 << 24) + 0, UIPointerType.Touch));
                _camera.OnPointerDown(Pointer((1 << 24) + 1, UIPointerType.Touch));

                Run("Update");

                Assert.AreEqual(2, _camera.WorldTouches, "Update không được đụng tới đếm ngón");
            }
            finally { Object.DestroyImmediate(cam.gameObject); }
        }

        // Nhấc một trong hai ngón (một ngón còn chạm thật): đếm đúng 1, không âm, và ngón thứ hai đặt lại thì đủ 2 để chụm.
        [Test]
        public void LiftOneOfTwoFingers_KeepsTheOther_AndRepinches()
        {
            var cam = EnableWithCamera();
            var screen = InputSystem.AddDevice<Touchscreen>();
            try
            {
                var a = (1 << 24) + 0;
                var b = (1 << 24) + 1;
                InputSystem.QueueStateEvent(screen, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Began, position = new Vector2(10, 10) });
                InputSystem.Update();
                _camera.OnPointerDown(Pointer(a, UIPointerType.Touch));
                _camera.OnPointerDown(Pointer(b, UIPointerType.Touch));

                _camera.OnPointerUp(Pointer(b, UIPointerType.Touch)); // EventSystem.Update chạy trước
                Run("LateUpdate");
                Assert.AreEqual(1, _camera.WorldTouches, "ngón A vẫn chạm");

                _camera.OnPointerDown(Pointer(b, UIPointerType.Touch));
                Assert.AreEqual(2, _camera.WorldTouches);
            }
            finally
            {
                InputSystem.RemoveDevice(screen);
                Object.DestroyImmediate(cam.gameObject);
            }
        }

        [Test]
        public void Disable_ResetsTouches()
        {
            var cam = EnableWithCamera();
            try
            {
                _camera.OnPointerDown(Pointer((1 << 24) + 0, UIPointerType.Touch));
                Assert.AreEqual(1, _camera.WorldTouches);

                // EditMode không chạy OnDisable của MonoBehaviour: gọi trực tiếp.
                typeof(RestaurantCamera).GetMethod("OnDisable", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(_camera, null);

                Assert.AreEqual(0, _camera.WorldTouches);
            }
            finally { Object.DestroyImmediate(cam.gameObject); }
        }
    }
}
