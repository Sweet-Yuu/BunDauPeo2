using System;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace BunDauPeo.UI
{
    // Camera của quán mới (spec Quán 3.6), nằm trên lớp kéo trong suốt dưới mọi nút: vuốt để đi quanh sân, dừng ở mép sân; chụm hoặc lăn để zoom.
    public class CafeCamera : MonoBehaviour, IDragHandler, IPointerClickHandler, IPointerDownHandler, IPointerUpHandler, IScrollHandler
    {
        // Khung A của ảnh mô phỏng: 13,5 đơn vị chiều cao, sàn và tường nằm giữa thanh trên và thanh dưới.
        private const float FitHeightSize = 6.75f;
        // Sàn 16 ô rộng 16 đơn vị, chừa mép.
        private const float FitWidth = 17f;
        public const float MinSize = 3f;
        private const float WheelZoomPerTick = 1.127f;
        private const float CameraZ = -10f;
        // Góc trên của sàn nằm trên tâm màn bấy nhiêu.
        private const float FloorTopAboveCenter = 3.8f;

        [SerializeField] private Camera _camera;

        private float _lastPinch;
        private int _touches;

        // Chạm (không kéo) vào sân hoặc quán, toạ độ thế giới.
        public event Action<Vector2> Tapped;

        public Camera Camera => _camera;
        // Thu nhỏ tối đa: vừa cả quán.
        public float MaxSize => MaxSizeFor(_camera.aspect);
        public static float MaxSizeFor(float aspect) => Mathf.Max(FitHeightSize, FitWidth * 0.5f / Mathf.Max(aspect, 0.01f));

        public static Vector2 Home
        {
            get
            {
                var top = CafeLayout.ToWorld(CafeLayout.FloorOrigin.x, CafeLayout.FloorOrigin.y);
                return new Vector2(top.x, top.y - FloorTopAboveCenter);
            }
        }

        // Hộp bao của sân 48×48. Khung nhìn lớn hơn sân ở chiều nào thì đứng giữa chiều đó.
        public static Rect YardBounds
        {
            get
            {
                const int size = CafeLayout.YardSize;
                var left = CafeLayout.ToWorld(0, size).x;
                var bottom = CafeLayout.ToWorld(size, size).y;
                return new Rect(left, bottom, -left * 2f, -bottom);
            }
        }

        public static Vector2 ClampToYard(Vector2 center, float size, float aspect)
        {
            var yard = YardBounds;
            return new Vector2(ClampAxis(center.x, yard.xMin, yard.xMax, size * aspect), ClampAxis(center.y, yard.yMin, yard.yMax, size));
        }

        private static float ClampAxis(float value, float min, float max, float half) =>
            max - min <= half * 2f ? (min + max) * 0.5f : Mathf.Clamp(value, min + half, max - half);

        private void OnEnable()
        {
            _camera.orthographicSize = MaxSize;
            MoveTo(Home);
        }

        private void OnDisable()
        {
            _touches = 0;
            _lastPinch = 0f;
        }

        public void FocusOn(Vector2 world) => MoveTo(world);

        public void ZoomBy(float factor)
        {
            _camera.orthographicSize = Mathf.Clamp(_camera.orthographicSize / factor, MinSize, MaxSize);
            MoveTo(_camera.transform.position);
        }

        private void MoveTo(Vector2 center)
        {
            var clamped = ClampToYard(center, _camera.orthographicSize, _camera.aspect);
            _camera.transform.position = new Vector3(clamped.x, clamped.y, CameraZ);
        }

        public void OnDrag(PointerEventData eventData)
        {
            // Hai ngón đang zoom thì không kéo.
            if (_lastPinch > 0f) return;
            var perPixel = 2f * _camera.orthographicSize / Mathf.Max(1, _camera.pixelHeight);
            MoveTo((Vector2)_camera.transform.position - eventData.delta * perPixel);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!eventData.dragging) Tapped.SafeInvoke(_camera.ScreenToWorldPoint(eventData.position));
        }

        // scrollDelta của uGUI tính theo nấc × scrollDeltaPerTick: đổi lại về nấc.
        public void OnScroll(PointerEventData eventData)
        {
            var module = eventData.currentInputModule;
            var ticks = module != null ? module.ConvertPointerEventScrollDeltaToTicks(eventData.scrollDelta).y : 0f;
            if (ticks != 0f) ZoomBy(Mathf.Pow(WheelZoomPerTick, ticks));
        }

        // Chỉ đếm ngón chạm trên lớp này: popup mở thì chụm trên popup không zoom quán.
        public void OnPointerDown(PointerEventData eventData)
        {
            if (IsTouch(eventData)) _touches++;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (IsTouch(eventData) && _touches > 0) _touches--;
        }

        private static bool IsTouch(PointerEventData e) => e is ExtendedPointerEventData { pointerType: UIPointerType.Touch };

        private void Update()
        {
            // Đổi tỉ lệ màn thì cỡ tối đa đổi theo.
            if (_camera.orthographicSize > MaxSize) ZoomBy(1f);

            var touch = Touchscreen.current;
            if (_touches >= 2 && touch != null && touch.touches[0].isInProgress && touch.touches[1].isInProgress)
            {
                var span = Vector2.Distance(touch.touches[0].position.ReadValue(), touch.touches[1].position.ReadValue());
                if (_lastPinch > 0f && span > 0f) ZoomBy(span / _lastPinch);
                _lastPinch = span;
            }
            else _lastPinch = 0f;
        }

        // Module có thể bỏ một ngón mà không gọi OnPointerUp. Ở LateUpdate vì OnPointerUp được gửi trong Update của EventSystem.
        private void LateUpdate()
        {
            if (_touches == 0) return;
            var touch = Touchscreen.current;
            var fingers = 0;
            if (touch != null)
                for (var i = 0; i < touch.touches.Count; i++)
                    if (touch.touches[i].isInProgress) fingers++;
            if (_touches > fingers) _touches = fingers;
        }
    }
}
