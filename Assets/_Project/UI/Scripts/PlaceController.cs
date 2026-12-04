using System;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Nối PlaceMode với màn: nhận chạm/kéo từ RestaurantCamera, vẽ ô xanh/đỏ + viền vàng, ba nút nổi (Xoay, Cất kho, Xong) neo trên món chọn,
    // thanh trên "Trang trí x/20" thay InfoBar, hàng nút dưới màn (Cửa hàng, Kho, Nâng cấp, Xong) và lưới ô hiện lúc đặt, ẩn dấu "!" bằng trạng thái view. Nằm trong LobbyHud:
    // hub tắt LobbyHud (mở trang khác) thì OnDisable thoát chế độ đặt.
    public class PlaceController : MonoBehaviour, RestaurantCamera.IWorldPointer
    {
        private const int FillOrder = 1000;
        private const int OutlineOrder = 999;
        private static readonly Color Valid = new(0.25f, 0.85f, 0.35f, 0.65f);
        private static readonly Color Invalid = new(0.95f, 0.25f, 0.25f, 0.65f);
        private static readonly Color Outline = new(1f, 0.85f, 0.2f, 0.95f);

        [SerializeField] private RestaurantCamera _camera;
        [SerializeField] private RestaurantView _view;
        // Hàng nút dưới màn và lưới ô sàn: chỉ hiện lúc xây dựng (HUD và thanh dưới đã ẩn bằng _hud).
        [SerializeField] private GameObject _buildRow;
        [SerializeField] private GameObject _grid;
        // InfoBar thường của HUD: ẩn lúc đặt; _infoRoot là thanh "Trang trí" cùng chỗ.
        [SerializeField] private GameObject _hudInfoBar;
        [SerializeField] private GameObject _infoRoot;
        [SerializeField] private Text _infoText;
        [SerializeField] private RectTransform _controls;
        [SerializeField] private Button _rotateButton;
        [SerializeField] private Button _storeButton;
        [SerializeField] private Button _doneButton;
        [SerializeField] private Transform _ghostRoot;
        [SerializeField] private Sprite _sprite;
        // Nút Xây dựng ngoài Lobby (không bắt buộc): vào chế độ đặt không chọn món nào.
        [SerializeField] private Button _buildButton;
        // Cả HUD (Lobby, thanh tài nguyên, thanh dưới, nút Thông báo) mờ hẳn lúc xây dựng để dễ trang trí; không bắt buộc.
        [SerializeField] private CanvasGroup[] _hud;
        // Nút mắt góc dưới-trái (không bắt buộc): ẩn/hiện cả HUD để ngắm quán, bằng đúng cơ chế _hud của xây dựng. Không lưu; tắt lúc xây dựng.
        [SerializeField] private Button _hudToggle;

        private RestaurantService _service;
        private PlaceMode _mode;
        private GameObject _fill;
        private GameObject _outline;
        private Vector2Int _drawnCell;
        private Vector2Int _drawnSize;
        private int _drawnOutlineCol = -1;
        private int _drawnOutlineRow;
        private bool _drawnValid;
        private Vector2 _controlsWorld;
        private bool _hasControlsAnchor;
        private bool _userHidden;

        public bool Active => _mode != null && _mode.Active;
        public PlaceMode Mode => _mode;

        private void OnEnable()
        {
            if (!HasAllReferences()) return;

            try
            {
                _service = ServiceLocator.Get<RestaurantService>();
            }
            catch (InvalidOperationException e)
            {
                Debug.LogError($"{nameof(PlaceController)}: {e.Message}", this);
                _service = null;
                return;
            }

            if (_service.Furniture == null) return;

            _mode = new PlaceMode(_service.Furniture, _service.Config);
            _mode.Changed += Refresh;
            _service.Furniture.Changed += Refresh;
            _service.RuntimeReset += Exit;
            _camera.Pointer = this;
            _rotateButton.onClick.AddListener(OnRotate);
            _storeButton.onClick.AddListener(OnStore);
            _doneButton.onClick.AddListener(Exit);
            if (_buildButton != null) _buildButton.onClick.AddListener(OnBuild);
            if (_hudToggle != null)
            {
                _hudToggle.onClick.AddListener(OnHudToggle);
                // Tint của Button sẽ ghi đè alpha 60% khi bấm thật.
                _hudToggle.transition = Selectable.Transition.None;
            }

            Refresh();
        }

        private void OnDisable()
        {
            if (_mode == null) return;

            _mode.Exit();
            // Đổi màn hay tắt view thì HUD hiện lại.
            _userHidden = false;
            ApplyHud(false);
            _mode.Changed -= Refresh;
            _service.Furniture.Changed -= Refresh;
            _service.RuntimeReset -= Exit;
            if (_camera.Pointer == (RestaurantCamera.IWorldPointer)this) _camera.Pointer = null;
            _rotateButton.onClick.RemoveListener(OnRotate);
            _storeButton.onClick.RemoveListener(OnStore);
            _doneButton.onClick.RemoveListener(Exit);
            if (_buildButton != null) _buildButton.onClick.RemoveListener(OnBuild);
            if (_hudToggle != null)
            {
                _hudToggle.onClick.RemoveListener(OnHudToggle);
                // Nút nằm ngoài LobbyHud: trang kín màn mở thì không để nút chết nổi đè lên.
                _hudToggle.gameObject.SetActive(false);
            }

            ClearGhost();
            _mode = null;
            _service = null;
        }

        private bool HasAllReferences()
        {
            var ok = _camera != null && _view != null && _buildRow != null && _grid != null && _hudInfoBar != null && _infoRoot != null && _infoText != null
                     && _controls != null && _rotateButton != null && _storeButton != null && _doneButton != null && _ghostRoot != null && _sprite != null;
            if (!ok) Debug.LogError($"{nameof(PlaceController)}: a serialized reference is not assigned.", this);
            return ok;
        }

        // Cửa hàng "Mua và đặt" / Kho "Đặt": món vừa thêm vào bố cục được chọn sẵn.
        public void BeginPlace(string defId) => _mode?.EnterSelectingNewest(defId);

        public void Exit() => _mode?.Exit();

        public void Tap(Vector2 world) => _mode?.Tap(world);

        public void LongPress(Vector2 world) => _mode?.LongPress(world);

        public bool BeginDrag(Vector2 world) => _mode != null && _mode.BeginDrag(world);

        public void Drag(Vector2 world) => _mode?.Drag(world);

        public void EndDrag(Vector2 world) => _mode?.EndDrag(world);

        private void OnBuild() => _mode.Enter();

        private void OnRotate() => _mode.Rotate();

        private void OnStore() => _mode.Store();

        // Nút nổi bám món khi camera dời; không cấp phát: neo thế giới đã tính ở Refresh.
        private void LateUpdate()
        {
            if (!_hasControlsAnchor) return;
            var screen = _camera.Camera.WorldToScreenPoint(new Vector3(_controlsWorld.x, _controlsWorld.y, 0f));
            _controls.position = new Vector3(screen.x, screen.y, 0f);
        }

        private void Refresh()
        {
            if (_mode == null) return;

            var active = _mode.Active;
            ApplyHud(active);
            SyncWorld();
            if (!active)
            {
                _controls.gameObject.SetActive(false);
                _hasControlsAnchor = false;
                ClearGhost();
                return;
            }

            var max = Mathf.RoundToInt(_service.Config.DecorMax);
            var selected = _mode.TryGetSelected(out var piece, out _);
            _infoText.text = selected
                ? FurnitureViewText.PlacePiece(piece.Def, piece.Size, _service.Furniture.DecorPoints, max)
                : FurnitureViewText.PlaceNone(_service.Furniture.DecorPoints, max);

            _controls.gameObject.SetActive(selected);
            _hasControlsAnchor = selected;
            if (!selected)
            {
                ClearGhost();
                return;
            }

            _storeButton.gameObject.SetActive(!piece.Def.IsFunctional);
            var size = piece.Size;
            _controlsWorld = GridMath.CellToWorld(piece.Col + size.x / 2f, piece.Row + size.y / 2f) + new Vector2(0f, piece.Def.BlockHeight + 0.45f);
            DrawGhost(piece);
        }

        private void OnHudToggle()
        {
            _userHidden = !_userHidden;
            ApplyHud(_mode != null && _mode.Active);
        }

        // Ra nền rồi quay lại: HUD luôn hiện.
        private void OnApplicationPause(bool paused)
        {
            if (!paused || !_userHidden || _mode == null) return;
            _userHidden = false;
            ApplyHud(_mode.Active);
        }

        private void ApplyHud(bool active)
        {
            var hide = active || _userHidden;
            // Lúc dỡ scene các object này có thể đã bị huỷ trước OnDisable của ta.
            if (_buildRow != null) _buildRow.SetActive(active);
            if (_grid != null) _grid.SetActive(active);
            if (_view != null) _view.IncidentHidden = active;
            if (_view != null) _view.ActorsHidden = active;
            if (_hud != null)
                foreach (var group in _hud)
                {
                    if (group == null) continue;
                    group.alpha = hide ? 0f : 1f;
                    group.interactable = !hide;
                    group.blocksRaycasts = !hide;
                }

            if (_hudToggle != null)
            {
                _hudToggle.gameObject.SetActive(!active);
                // Mờ 60% khi HUD đang ẩn.
                _hudToggle.targetGraphic.canvasRenderer.SetAlpha(_userHidden ? 0.6f : 1f);
            }

            // Như popup Xếp nhân vật: dấu "!" ẩn thì không sinh sự cố, kẻo hết hạn ghi Missed oan.
            _service?.Incidents.SetSpawnBlocked(this, active);
            // Sự cố đang chạy cũng đứng đồng hồ (kể cả khi có nhân vật trong quán, như HubNav khi panel che quán; popup Xếp nhân vật chỉ chặn sinh mới để họ vẫn tự xử lý): "!" bị ẩn thì không thể kịp xử lý, bỏ lỡ là phạt oan.
            _service?.Incidents.SetClockPaused(this, active);
            if (_hudInfoBar != null) _hudInfoBar.SetActive(!active);
            if (_infoRoot != null) _infoRoot.SetActive(active);
        }

        // Lúc kéo, chính món hiện ở ô đang kéo tới (kể cả ô đỏ); thả xong dựng lại theo bố cục đã lưu.
        private void SyncWorld()
        {
            var world = _view.World;
            if (world == null) return;

            if (_mode.Active && _mode.Dragging && _mode.TryGetSelected(out var piece, out var index))
            {
                if (_previewShown && _previewCell == _mode.PreviewCell) return;
                var layout = _service.Furniture.Layout();
                layout[index] = piece.At(_mode.PreviewCell.x, _mode.PreviewCell.y, piece.Rotation);
                world.Sync(layout);
                _previewShown = true;
                _previewCell = _mode.PreviewCell;
            }
            else if (_previewShown)
            {
                world.Sync(_service.Furniture.Layout());
                _previewShown = false;
            }
        }

        private bool _previewShown;
        private Vector2Int _previewCell;

        private void DrawGhost(in PlacedFurniture piece)
        {
            var size = piece.Size;
            var cell = _mode.PreviewCell; // ô thật của món khi không kéo; ô xem trước khi kéo hoặc khi chạm ô bị chặn
            var valid = _mode.PreviewValid;
            if (_fill != null && cell == _drawnCell && size == _drawnSize && valid == _drawnValid && piece.Col == _drawnOutlineCol && piece.Row == _drawnOutlineRow) return;

            ClearGhost();
            _drawnCell = cell;
            _drawnSize = size;
            _drawnValid = valid;
            _drawnOutlineCol = piece.Col;
            _drawnOutlineRow = piece.Row;
            var cAxis = new Vector2(0.5f, -0.25f);
            var rAxis = new Vector2(-0.5f, -0.25f);
            // Viền vàng ở ô thật của món (to hơn dấu chân một chút), ô xanh/đỏ ở ô xem trước.
            var pad = 0.08f;
            var outline = IsoShapes.Face(_ghostRoot, "Outline_PH", _sprite, GridMath.CellToWorld(piece.Col - pad, piece.Row - pad),
                cAxis * (size.x + pad * 2f), rAxis * (size.y + pad * 2f), Outline, OutlineOrder);
            _outline = outline.transform.parent.gameObject;
            var fill = IsoShapes.Face(_ghostRoot, "Cells_PH", _sprite, GridMath.CellToWorld(cell.x, cell.y), cAxis * size.x, rAxis * size.y, valid ? Valid : Invalid, FillOrder);
            _fill = fill.transform.parent.gameObject;
        }

        private void ClearGhost()
        {
            Kill(ref _fill);
            Kill(ref _outline);
            _drawnOutlineCol = -1;
        }

        private static void Kill(ref GameObject go)
        {
            if (go == null) return;
            if (Application.isPlaying) Destroy(go);
            else DestroyImmediate(go);
            go = null;
        }
    }
}
