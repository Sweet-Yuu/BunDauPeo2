using System;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.UI
{
    // Nối PlaceMode với màn: nhận chạm/kéo từ RestaurantCamera, vẽ ô xanh/đỏ + viền vàng, ba nút nổi (Xoay, Cất kho, Xong) neo trên món chọn,
    // thanh trên "Trang trí x/20" thay InfoBar, hàng nút dưới màn (Cửa hàng, Kho, Xong) và lưới ô hiện lúc đặt, ẩn dấu "!" bằng trạng thái view. Nằm trong LobbyHud:
    // hub tắt LobbyHud (mở trang khác) thì OnDisable thoát chế độ đặt.
    public class PlaceController : MonoBehaviour, RestaurantCamera.IWorldPointer
    {
        private const int FillOrder = 1000;
        private const int OutlineOrder = 999;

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
        // Xong ở thanh Build (hàng dưới): chốt cuối, thoát; xám khoá khi món đang chọn bị đỏ.
        [SerializeField] private Button _doneButton;
        // Hai nút nổi mới (phương án B): Huỷ vứt nháp, Xong lưu nháp (xám khoá khi đỏ) nhưng ở lại Xây dựng.
        [SerializeField] private Button _cancelButton;
        [SerializeField] private Button _floatDoneButton;
        [SerializeField] private Transform _ghostRoot;
        [SerializeField] private Sprite _sprite;
        // Nút Xây dựng ngoài Lobby (không bắt buộc): vào chế độ đặt không chọn món nào.
        [SerializeField] private Button _buildButton;
        // Cả HUD (Lobby, thanh tài nguyên, thanh dưới, nút Thông báo) mờ hẳn lúc xây dựng để dễ trang trí; không bắt buộc.
        [SerializeField] private CanvasGroup[] _hud;
        // Nút mắt góc dưới-trái (không bắt buộc): ẩn/hiện cả HUD để ngắm quán, bằng đúng cơ chế _hud của xây dựng. Không lưu; tắt lúc xây dựng.
        [SerializeField] private Button _hudToggle;
        [SerializeField] private Sprite _showHudSprite;
        [SerializeField] private Sprite _hideHudSprite;

        private RestaurantService _service;
        private PlaceMode _mode;
        private GameObject _fill;
        private GameObject _outline;
        private Vector2Int _drawnCell;
        private Vector2Int _drawnSize;
        private bool _drawnValid;
        private Vector2 _controlsWorld;
        private Vector2 _controlsBelowWorld;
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
            _service.RuntimeReset += Abandon;
            _camera.Pointer = this;
            _rotateButton.onClick.AddListener(OnRotate);
            _storeButton.onClick.AddListener(OnStore);
            _doneButton.onClick.AddListener(OnDone);
            _cancelButton.onClick.AddListener(OnCancel);
            _floatDoneButton.onClick.AddListener(OnConfirm);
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

            _mode.Abandon();
            // Đổi màn hay tắt view thì HUD hiện lại.
            _userHidden = false;
            ApplyHud(false);
            _mode.Changed -= Refresh;
            _service.Furniture.Changed -= Refresh;
            _service.RuntimeReset -= Abandon;
            if (_camera.Pointer == (RestaurantCamera.IWorldPointer)this) _camera.Pointer = null;
            _rotateButton.onClick.RemoveListener(OnRotate);
            _storeButton.onClick.RemoveListener(OnStore);
            _doneButton.onClick.RemoveListener(OnDone);
            _cancelButton.onClick.RemoveListener(OnCancel);
            _floatDoneButton.onClick.RemoveListener(OnConfirm);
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
                     && _controls != null && _rotateButton != null && _storeButton != null && _doneButton != null && _cancelButton != null && _floatDoneButton != null && _ghostRoot != null && _sprite != null;
            if (!ok) Debug.LogError($"{nameof(PlaceController)}: a serialized reference is not assigned.", this);
            return ok;
        }

        // Cửa hàng "Mua và đặt" / Kho "Đặt": món vừa thêm vào bố cục được chọn sẵn.
        public void BeginPlace(string defId) => _mode?.EnterSelectingNewest(defId);

        // Xong ở thanh Build: bị chặn (trả false) khi món đang chọn đỏ.
        public bool Exit() => _mode == null || _mode.Exit();

        // Thoát bắt buộc, bỏ nháp (Reset save).
        public void Abandon() => _mode?.Abandon();

        public void Tap(Vector2 world) => _mode?.Tap(world);


        public bool BeginDrag(Vector2 world) => _mode != null && _mode.BeginDrag(world);

        public void Drag(Vector2 world) => _mode?.Drag(world);

        public void EndDrag(Vector2 world) => _mode?.EndDrag(world);

        private void OnBuild() => _mode.Enter();

        // Nút Mua ở màn Chất lượng: vào chế độ Xây dựng (nếu chưa) để mua rồi đặt ngay.
        public void EnterBuild()
        {
            if (_mode != null && !_mode.Active) _mode.Enter();
        }

        private void OnDone() => _mode.Exit();

        private void OnCancel() => _mode.Cancel();

        private void OnConfirm() => _mode.Confirm();

        private void OnRotate() => _mode.Rotate();

        private void OnStore() => _mode.Store();

        // Thanh nổi mặc định nằm trên món; đỉnh chạm vùng HUD trên (UiTuning Layout, 176 đơn vị canvas) thì lật xuống dưới,
        // trừ khi đáy lại chạm hàng nút dưới (230 từ đáy): khi đó ở lại trên.
        public static float HudTopLimit => UiTuning.Current.Layout.PlaceHudTopLimit;
        public static float BuildRowLimit => UiTuning.Current.Layout.PlaceBuildRowLimit;

        public static bool FlipBelow(float aboveTopFromTop, float belowBottomFromBottom) =>
            aboveTopFromTop < HudTopLimit && belowBottomFromBottom >= BuildRowLimit;

        // Nút nổi bám món (nháp) khi camera dời; không cấp phát: neo thế giới đã tính ở Refresh.
        private void LateUpdate()
        {
            if (!_hasControlsAnchor) return;
            var camera = _camera.Camera;
            var above = camera.WorldToScreenPoint(new Vector3(_controlsWorld.x, _controlsWorld.y, 0f));
            var below = camera.WorldToScreenPoint(new Vector3(_controlsBelowWorld.x, _controlsBelowWorld.y, 0f));
            var scale = Mathf.Max(_controls.lossyScale.y, 0.0001f);
            var height = _controls.rect.height * scale;
            var flip = FlipBelow((Screen.height - (above.y + height)) / scale, (below.y - height) / scale);
            var pivot = new Vector2(0.5f, flip ? 1f : 0f);
            if (_controls.pivot != pivot) _controls.pivot = pivot;
            var at = flip ? below : above;
            _controls.position = new Vector3(at.x, at.y, 0f);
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

            var max = (int)QualityScore.Max;
            var selected = _mode.TryGetSelected(out var piece, out _);
            _infoText.text = selected
                ? FurnitureViewText.PlacePiece(piece.Def, piece.Size, _service.Furniture.DecorPoints, max)
                : FurnitureViewText.PlaceNone(_service.Furniture.DecorPoints, max);

            _controls.gameObject.SetActive(selected);
            _hasControlsAnchor = selected;
            // Xong ở thanh Build bị khoá khi món đang chọn đỏ; Xong nổi khoá theo nháp.
            _doneButton.interactable = !selected || _mode.DraftValid;
            if (!selected)
            {
                ClearGhost();
                return;
            }

            _floatDoneButton.interactable = _mode.DraftValid;
            _storeButton.gameObject.SetActive(!piece.Def.IsFunctional);
            var size = FurnitureLayout.Footprint(piece.Def, _mode.DraftRotation);
            var cell = _mode.DraftCell;
            _controlsWorld = GridMath.CellToWorld(cell.x + size.x / 2f, cell.y + size.y / 2f) + new Vector2(0f, piece.Def.BlockHeight + 0.45f);
            _controlsBelowWorld = GridMath.CellToWorld(cell.x + size.x, cell.y + size.y) + new Vector2(0f, -0.2f);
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
                //_hudToggle.targetGraphic.canvasRenderer.SetAlpha(_userHidden ? 0.6f : 1f);

                UpdateHudToggleSprite();
            }

            // Như popup Xếp nhân vật: dấu "!" ẩn thì không sinh sự cố, kẻo hết hạn ghi Missed oan.
            // Sự cố đang chạy cũng đứng đồng hồ (kể cả khi có nhân vật trong quán, như HubNav khi panel che quán; popup Xếp nhân vật chỉ chặn sinh mới để họ vẫn tự xử lý): "!" bị ẩn thì không thể kịp xử lý, bỏ lỡ là phạt oan.
            if (_hudInfoBar != null) _hudInfoBar.SetActive(!active);
            if (_infoRoot != null) _infoRoot.SetActive(active);
        }

        // Món đang chọn hiện ở chỗ nháp (kể cả ô đỏ) và trượt ~0,15 giây tới đó mỗi lần nháp đổi; Huỷ (hay bỏ chọn khi nháp lệch chỗ đã lưu) trượt về chỗ đã lưu.
        // Chỉ dựng lại thế giới khi nháp đổi. Trạng thái nháp đổi ngay, trượt chỉ là hình.
        private void SyncWorld()
        {
            var world = _view.World;
            if (world == null) return;

            var layout = _service.Furniture.Layout();
            if (_mode.Active && _mode.TryGetSelected(out var piece, out var index))
            {
                var cell = _mode.DraftCell;
                var rotation = _mode.DraftRotation;
                var dirty = cell.x != piece.Col || cell.y != piece.Row || rotation != piece.Rotation;
                if (!dirty && !_previewShown) return;
                if (_previewShown && _previewCell == cell && _previewRotation == rotation && _previewId == piece.Def.Id && _previewIndex == piece.Index) return;
                var from = _previewShown ? _previewCenter : CenterOf(piece);
                var shown = piece.At(cell.x, cell.y, rotation);
                layout[index] = shown;
                world.Sync(layout);
                world.Slide(index, from - CenterOf(shown), UiTuning.Current.Restaurant.FurnitureSlideSeconds);
                _previewShown = dirty;
                _previewCell = cell;
                _previewRotation = rotation;
                _previewId = piece.Def.Id;
                _previewIndex = piece.Index;
                _previewCenter = CenterOf(shown);
            }
            else if (_previewShown)
            {
                // Bỏ chọn: về bố cục đã lưu; món vừa Huỷ trượt từ chỗ nháp về chỗ cũ.
                world.Sync(layout);
                for (var i = 0; i < layout.Count; i++)
                    if (layout[i].Def.Id == _previewId && layout[i].Index == _previewIndex)
                    {
                        world.Slide(i, _previewCenter - CenterOf(layout[i]), UiTuning.Current.Restaurant.FurnitureSlideSeconds);
                        break;
                    }

                _previewShown = false;
            }
        }

        private bool _previewShown;
        private Vector2Int _previewCell;
        private int _previewRotation;
        private string _previewId;
        private int _previewIndex;
        private Vector2 _previewCenter;

        private static Vector2 CenterOf(in PlacedFurniture piece)
        {
            var size = piece.Size;
            return GridMath.CellToWorld(piece.Col + size.x / 2f, piece.Row + size.y / 2f);
        }

        private void DrawGhost(in PlacedFurniture piece)
        {
            var size = FurnitureLayout.Footprint(piece.Def, _mode.DraftRotation);
            var cell = _mode.DraftCell; // ô nháp: món, viền vàng và ô xanh/đỏ đều ở đó (không còn ô thật khác ô xem trước)
            var valid = _mode.DraftValid;
            if (_fill != null && cell == _drawnCell && size == _drawnSize && valid == _drawnValid) return;

            ClearGhost();
            _drawnCell = cell;
            _drawnSize = size;
            _drawnValid = valid;
            var cAxis = GridMath.CAxis;
            var rAxis = GridMath.RAxis;
            // Viền và ô phủ nháp dùng màu gốc của hình, không tô màu báo trạng thái.
            var pad = 0.08f;
            var outline = IsoShapes.Face(_ghostRoot, "Outline_PH", _sprite, GridMath.CellToWorld(cell.x - pad, cell.y - pad),
                cAxis * (size.x + pad * 2f), rAxis * (size.y + pad * 2f), Color.white, OutlineOrder);
            _outline = outline.transform.parent.gameObject;
            var fill = IsoShapes.Face(_ghostRoot, "Cells_PH", _sprite, GridMath.CellToWorld(cell.x, cell.y), cAxis * size.x, rAxis * size.y, Color.white, FillOrder);
            _fill = fill.transform.parent.gameObject;
        }

        private void ClearGhost()
        {
            Kill(ref _fill);
            Kill(ref _outline);
        }

        private static void Kill(ref GameObject go)
        {
            if (go == null) return;
            if (Application.isPlaying) Destroy(go);
            else DestroyImmediate(go);
            go = null;
        }
        private void UpdateHudToggleSprite()
        {
            if (_hudToggle == null) return;

            Image image = _hudToggle.targetGraphic as Image;
            if (image == null) return;

            // HUD đang ẩn → hiện icon Hide HUD
            // HUD đang hiện → hiện icon Show HUD
            image.sprite = _userHidden ? _hideHudSprite : _showHudSprite;
        }
    }
}
