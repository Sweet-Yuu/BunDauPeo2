using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace BunDauPeo.UI
{
    // Camera của quán (spec Nội thất 5.2): kéo trên lớp WorldDrag (Image trong suốt dưới mọi HUD) dời tâm camera, kẹp trong hộp quanh sàn.
    public class RestaurantCamera : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler, IPointerDownHandler, IPointerUpHandler, IScrollHandler
    {
        // Chế độ đặt nội thất: nhận chạm và kéo trước camera. BeginDrag trả true nếu kéo này dời món (camera đứng yên).
        public interface IWorldPointer
        {
            void Tap(Vector2 world);
            bool BeginDrag(Vector2 world);
            void Drag(Vector2 world);
            void EndDrag(Vector2 world);
        }

        // shortcut: giới hạn zoom là hằng số theo cỡ camera mặc định, chưa đưa vào RestaurantConfig; đưa vào khi cần chỉnh theo asset.
        public const float ZoomInFactor = 0.5f;
        public const float ZoomOutFactor = 1.2f;

        private bool _draggingPiece;
        private float _baseSize;
        private float _lastPinch;
        private int _piecePointer;

        // Nội dung cần thấy theo chiều dọc quanh sàn: phía trên = tường (1,05) + chỗ hàng chờ trước cổng (0,6); phía dưới = mép sàn.
        public const float ContentAboveFloor = 1.65f;
        public const float ContentBelowFloor = 0.1f;
        // Phần màn dùng được (khung tham chiếu 1080): từ trên thanh nav (120 px) tới 30 px dưới mép trên = 1,73 lần cỡ camera, tâm lệch +45 px so với tâm màn.
        private const float UsableHeightPerSize = 1.73f;
        // Tâm dời xuống theo tỉ lệ cỡ camera (không phải hằng số) để sàn lớn (12, 16) vẫn cao hơn thanh nav.
        private const float UsableCentreLiftPerSize = 0.095f;

        // Tâm mặc định: giữa nội dung (sàn + tường + hàng chờ), dời xuống nửa phần lệch của vùng dùng được; ngang là giữa hộp bao sàn (hình nghiêng nên lệch gốc).
        public static Vector2 HomeFor(int floorSize, int yardDepth = FurnitureLayout.YardDepth, int floorRows = 0)
        {
            var floor = GridMath.RestaurantBoundsFor(floorSize, yardDepth, floorRows);
            var middle = (floor.yMin - ContentBelowFloor + floor.yMax + ContentAboveFloor) * 0.5f;
            return new Vector2(floor.center.x, middle - UsableCentreLiftPerSize * FitHeight(floor));
        }

        public static readonly Vector2 Home = HomeFor(FurnitureLayout.Size);
        private const float CameraZ = -10f;

        [SerializeField] private Camera _camera;
        // Mặc định khi chưa có RestaurantConfig (test); OnEnable lấy từ config.
        [SerializeField] private float _panLimit = 3f;

        // Cỡ camera mặc định theo tỉ lệ màn: đủ rộng để thấy cả bề ngang sàn (FloorFitWidth = nửa bề ngang cần thấy của sàn mặc định, tỉ lệ theo hộp bao khi sàn khác cỡ)
        // và đủ cao để thấy tường, sàn và hàng chờ trên thanh nav; không nhỏ hơn MinCameraSize.
        public static float DefaultSize(float aspect, RestaurantConfig config, int floorSize = FurnitureLayout.Size, int yardDepth = FurnitureLayout.YardDepth, int floorRows = 0)
        {
            var floor = GridMath.RestaurantBoundsFor(floorSize, yardDepth, floorRows);
            var fitWidth = config.FloorFitWidth * floor.width / GridMath.RestaurantBounds.width / Mathf.Max(aspect, 0.01f);
            return Mathf.Max(config.MinCameraSize, fitWidth, FitHeight(floor));
        }

        private static float FitHeight(Rect floor) => (floor.height + ContentBelowFloor + ContentAboveFloor) / UsableHeightPerSize;

        public Camera Camera => _camera;
        public Vector2 Center => _camera.transform.position;

        public static Vector2 Clamp(Vector2 center, float limit) =>
            new(Mathf.Clamp(center.x, Home.x - limit, Home.x + limit), Mathf.Clamp(center.y, Home.y - limit, Home.y + limit));

        private void OnEnable()
        {
            try
            {
                var config = ServiceLocator.Get<RestaurantService>().Config;
                _config = config;
                _panLimit = config.PanLimit;
                ApplyDefaultSize();
                SubscribeFloor();
            }
            catch (System.InvalidOperationException)
            {
                // Không có dịch vụ (test dựng tay): giữ giá trị trong scene.
            }

            MoveTo(_home);
        }

        // Tâm mặc định của sàn theo cấp hiện tại (Home là của sàn mặc định 10×10, dùng khi chưa có dịch vụ).
        public Vector2 HomePoint => _home;

        private Vector2 _home = Home;
        private FurnitureService _floorSource;
        private int _floorN = -1;
        private int _floorD = -1;
        private int _floorRows = -1;

        private void SubscribeFloor()
        {
            UnsubscribeFloor();
            try
            {
                _floorSource = ServiceLocator.Get<RestaurantService>().Furniture;
            }
            catch (System.InvalidOperationException)
            {
                _floorSource = null;
            }

            if (_floorSource != null) _floorSource.Changed += OnFloorChanged;
        }

        private void UnsubscribeFloor()
        {
            if (_floorSource != null) _floorSource.Changed -= OnFloorChanged;
            _floorSource = null;
        }

        // Lên cấp làm sàn/sân lớn thêm: đặt lại cỡ và tâm mặc định cho vừa sàn mới.
        private void OnFloorChanged()
        {
            if (_floorSource == null || (_floorSource.MainSize == _floorN && _floorSource.YardDepth == _floorD && _floorSource.MainRows == _floorRows)) return;

            ApplyDefaultSize();
            MoveTo(_home);
        }

        private RestaurantConfig _config;
        private float _appliedAspect;

        // Đặt cỡ mặc định theo tỉ lệ hiện tại (cũng là cỡ zoom-out gốc); gọi lúc bật và khi tỉ lệ đổi.
        private void ApplyDefaultSize()
        {
            _appliedAspect = _camera.aspect;
            var floor = ServiceFloor();
            _floorN = floor.x;
            _floorD = floor.y;
            _floorRows = floor.z;
            _home = HomeFor(_floorN, _floorD, _floorRows);
            _baseSize = DefaultSize(_appliedAspect, _config, _floorN, _floorD, _floorRows);
            _camera.orthographicSize = _baseSize;
        }

        // (cột, độ sâu sân, hàng) của sàn theo cấp người chơi; không có dịch vụ thì sàn mặc định.
        private static Vector3Int ServiceFloor()
        {
            try
            {
                var furniture = ServiceLocator.Get<RestaurantService>().Furniture;
                if (furniture != null) return new Vector3Int(furniture.MainSize, furniture.YardDepth, furniture.MainRows);
            }
            catch (System.InvalidOperationException)
            {
            }

            return new Vector3Int(FurnitureLayout.Size, FurnitureLayout.YardDepth, FurnitureLayout.Size);
        }

        private IWorldPointer _pointer;

        // Đổi hoặc gỡ con trỏ (hub tắt LobbyHud) thì bỏ cú kéo món đang dở.
        public IWorldPointer Pointer
        {
            get => _pointer;
            set
            {
                if (_pointer != value) _draggingPiece = false;
                _pointer = value;
            }
        }

        public Vector2 ScreenToWorld(Vector2 screen) => _camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 0f));

        // Số ngón đang chạm TRÊN lớp này (WorldDrag): trang hay popup mở thì chạm rơi vào chúng, không vào đây, nên không chụm-zoom quán phía sau.
        // Mỗi nấc lăn phóng to ~12.7%.
        private const float WheelZoomPerTick = 1.127f;

        public int WorldTouches { get; private set; }

        // pointerId của chuột/bút là deviceId (dương), của chạm là (deviceId<<24)+touchId (có thể âm): chỉ kiểu con trỏ mới phân biệt được.
        private static bool IsTouch(PointerEventData e) => e is ExtendedPointerEventData { pointerType: UIPointerType.Touch };

        public void OnPointerDown(PointerEventData eventData)
        {
            if (IsTouch(eventData)) WorldTouches++;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (IsTouch(eventData) && WorldTouches > 0) WorldTouches--;
        }

        private void OnDisable()
        {
            WorldTouches = 0;
            UnsubscribeFloor();
        }

        // Lăn chuột: uGUI chỉ chuyển cú lăn tới đây khi lớp này là thứ trên cùng dưới con trỏ (không có trang/popup/HUD che).
        public void OnScroll(PointerEventData eventData)
        {
            // scrollDelta của uGUI đã tính theo nấc × scrollDeltaPerTick (cảnh đặt 6), không phải số thô: đổi lại về nấc.
            var module = eventData.currentInputModule;
            var ticks = module != null ? module.ConvertPointerEventScrollDeltaToTicks(eventData.scrollDelta).y : 0f;
            if (ticks != 0f) ZoomBy(Mathf.Pow(WheelZoomPerTick, ticks));
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_draggingPiece) return; // ngón thứ hai không giành cú kéo món đang dở
            _draggingPiece = Pointer != null && Pointer.BeginDrag(ScreenToWorld(eventData.pressPosition));
            _piecePointer = eventData.pointerId;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_draggingPiece)
            {
                if (_lastPinch <= 0f) Pan(eventData.delta); // hai ngón đang zoom thì không kéo camera
            }
            else if (eventData.pointerId == _piecePointer) Pointer?.Drag(ScreenToWorld(eventData.position));
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (!_draggingPiece || eventData.pointerId != _piecePointer) return;
            _draggingPiece = false;
            Pointer?.EndDrag(ScreenToWorld(eventData.position));
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!eventData.dragging) Pointer?.Tap(ScreenToWorld(eventData.position));
        }

        public static float ClampZoom(float size, float baseSize) => Mathf.Clamp(size, baseSize * ZoomInFactor, baseSize * ZoomOutFactor);

        // factor > 1 phóng to (kích thước camera nhỏ lại), kẹp giữa [cỡ mặc định × ZoomInFactor, cỡ mặc định × ZoomOutFactor].
        public void ZoomBy(float factor)
        {
            if (_baseSize <= 0f) _baseSize = _camera.orthographicSize;
            _camera.orthographicSize = ClampZoom(_camera.orthographicSize / factor, _baseSize);
            MoveTo(Center);
        }

        // Hai ngón chụm/giãn (chỉ khi cả hai ngón chạm trên lớp này). Không cấp phát: đọc thẳng thiết bị.
        private void Update()
        {
            if (_config != null && !Mathf.Approximately(_camera.aspect, _appliedAspect))
            {
                ApplyDefaultSize(); // đổi tỉ lệ: về cỡ mặc định của tỉ lệ mới
                MoveTo(Center);
            }

            var touch = Touchscreen.current;
            if (WorldTouches >= 2 && touch != null && touch.touches[0].isInProgress && touch.touches[1].isInProgress)
            {
                var span = Vector2.Distance(touch.touches[0].position.ReadValue(), touch.touches[1].position.ReadValue());
                if (_lastPinch > 0f && span > 0f) ZoomBy(span / _lastPinch);
                _lastPinch = span;
            }
            else _lastPinch = 0f;
        }

        // Module có thể xoá con trỏ chạm mà không gọi OnPointerUp: không để đếm vượt số ngón thật.
        // Phải ở LateUpdate: OnPointerUp được gửi trong EventSystem.Update (cùng thứ tự 0 với Update này), kẹp trước nó thì hạ đếm hai lần cho một ngón nhấc.
        private void LateUpdate()
        {
            if (WorldTouches == 0) return;
            var touch = Touchscreen.current;
            var fingers = 0;
            if (touch != null)
                for (var i = 0; i < touch.touches.Count; i++)
                    if (touch.touches[i].isInProgress) fingers++;
            if (WorldTouches > fingers) WorldTouches = fingers;
        }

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
            var clamped = new Vector2(Mathf.Clamp(center.x, _home.x - _panLimit, _home.x + _panLimit), Mathf.Clamp(center.y, _home.y - _panLimit, _home.y + _panLimit));
            _camera.transform.position = new Vector3(clamped.x, clamped.y, CameraZ);
        }
    }
}
