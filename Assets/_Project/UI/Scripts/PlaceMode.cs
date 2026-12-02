using System;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Luật của chế độ đặt nội thất (spec Nội thất mục 6): chọn món, kéo bám lưới, thả ở ô hợp lệ mới lưu. Không biết gì về uGUI/Camera
    // (toạ độ vào là toạ độ thế giới) nên test được bằng EditMode. PlaceController nối con trỏ và nút vào lớp này.
    public sealed class PlaceMode
    {
        private readonly FurnitureService _service;
        private readonly RestaurantConfig _config;

        // Món chọn theo (Id, Index) vì vị trí trong Layout() có thể đổi sau mỗi lần ghi.
        private string _selectedId;
        private int _selectedIndex;
        private Vector2Int _grab;
        private bool _dragging;

        public PlaceMode(FurnitureService service, RestaurantConfig config)
        {
            _service = service ?? throw new ArgumentNullException(nameof(service));
            _config = config ?? throw new ArgumentNullException(nameof(config));
        }

        public event Action Changed;

        public bool Active { get; private set; }
        public bool HasSelection => _selectedId != null;
        public bool Dragging => _dragging;

        // Ô neo đang xem trước khi kéo; ngoài lúc kéo là ô thật của món.
        public Vector2Int PreviewCell { get; private set; }
        public bool PreviewValid { get; private set; } = true;

        public void Enter()
        {
            if (Active) return;
            Active = true;
            Changed.SafeInvoke();
        }

        public void Exit()
        {
            if (!Active) return;
            Active = false;
            Deselect();
        }

        // Vào chế độ đặt và chọn món mới đặt của loại `defId` (món cuối cùng của loại đó trong bố cục).
        public void EnterSelectingNewest(string defId)
        {
            Enter();
            var layout = _service.Layout();
            for (var i = layout.Count - 1; i >= 0; i--)
            {
                if (layout[i].Def.Id != defId) continue;
                Select(layout[i]);
                return;
            }

            Deselect();
        }

        public bool TryGetSelected(out PlacedFurniture piece, out int index)
        {
            piece = default;
            index = -1;
            if (_selectedId == null) return false;
            var layout = _service.Layout();
            for (var i = 0; i < layout.Count; i++)
            {
                if (layout[i].Def.Id != _selectedId || layout[i].Index != _selectedIndex) continue;
                piece = layout[i];
                index = i;
                return true;
            }

            return false;
        }

        // Cất kho chỉ cho món trang trí.
        public bool CanStore => TryGetSelected(out var piece, out _) && !piece.Def.IsFunctional;

        // Giữ tay lên một món khi chưa ở chế độ đặt thì vào chế độ đặt và chọn món đó: sắp xếp lại bàn/bếp/thu ngân hay cất đồ không cần mua gì.
        // Chạm thường ngoài chế độ đặt không làm gì (tránh vô tình vào).
        public void LongPress(Vector2 world)
        {
            var layout = _service.Layout();
            var cell = CellAt(world);
            for (var i = layout.Count - 1; i >= 0; i--)
            {
                if (!Contains(layout[i], cell)) continue;
                Active = true;
                Select(layout[i]);
                return;
            }
        }

        // Trong chế độ đặt: chạm món thì chọn nó; đang chọn một món mà chạm ô trống trong sàn thì món đi theo vào ô đó (đỏ và không đặt nếu chồng món khác).
        // Chạm ngoài sàn không có tác động gì (không mất lựa chọn).
        public void Tap(Vector2 world)
        {
            if (!Active) return;
            var layout = _service.Layout();
            var cell = CellAt(world);
            for (var i = layout.Count - 1; i >= 0; i--)
            {
                if (!Contains(layout[i], cell)) continue;
                if (layout[i].Def.Id == _selectedId && layout[i].Index == _selectedIndex) return;
                Select(layout[i]);
                return;
            }

            if (!InsideFloor(cell) || !TryGetSelected(out var piece, out var index)) return;

            var size = piece.Size;
            var anchor = ClampAnchor(cell - new Vector2Int(size.x / 2, size.y / 2), size);
            if (FurnitureLayout.CanPlace(layout, _config, piece.Def, anchor.x, anchor.y, piece.Rotation, index))
            {
                _service.Move(index, anchor.x, anchor.y);
                ResetPreview();
            }
            else
            {
                PreviewCell = anchor;
                PreviewValid = false;
            }

            Changed.SafeInvoke();
        }

        // true: cú kéo này dời món đang chọn (camera đứng yên). Kéo ngoài món thì false.
        public bool BeginDrag(Vector2 world)
        {
            if (!Active || !TryGetSelected(out var piece, out _)) return false;
            var cell = CellAt(world);
            if (!Contains(piece, cell)) return false;

            _grab = cell - new Vector2Int(piece.Col, piece.Row);
            _dragging = true;
            PreviewCell = new Vector2Int(piece.Col, piece.Row);
            PreviewValid = true;
            Changed.SafeInvoke();
            return true;
        }

        public void Drag(Vector2 world)
        {
            if (!_dragging || !TryGetSelected(out var piece, out var index)) return;
            var anchor = ClampAnchor(CellAt(world) - _grab, piece.Size); // không kéo ra khỏi sàn
            PreviewCell = anchor;
            PreviewValid = FurnitureLayout.CanPlace(_service.Layout(), _config, piece.Def, anchor.x, anchor.y, piece.Rotation, index);
            Changed.SafeInvoke();
        }

        // Thả ở ô xanh thì lưu ngay; ở ô đỏ thì món ở nguyên ô cũ, không bao giờ lưu trạng thái không hợp lệ.
        public FurnitureResult EndDrag(Vector2 world)
        {
            if (!_dragging) return null;
            Drag(world);
            _dragging = false;
            FurnitureResult result = null;
            if (PreviewValid && TryGetSelected(out var piece, out var index) && (PreviewCell.x != piece.Col || PreviewCell.y != piece.Row))
                result = _service.Move(index, PreviewCell.x, PreviewCell.y);
            ResetPreview();
            Changed.SafeInvoke();
            return result;
        }

        // Xoay không hợp lệ: món giữ nguyên, ô xem trước đỏ cho tới thao tác kế (spec §3).
        public FurnitureResult Rotate()
        {
            if (!TryGetSelected(out _, out var index)) return null;
            var result = Keep(_service.Rotate(index));
            if (result.Status != FurnitureStatus.InvalidPlacement) return result;

            PreviewValid = false;
            Changed.SafeInvoke();
            return result;
        }

        // Cất kho: món về kho, thoát chọn (vẫn trong chế độ đặt).
        public FurnitureResult Store()
        {
            if (!TryGetSelected(out _, out var index)) return null;
            var result = _service.Store(index);
            if (result.Status == FurnitureStatus.Success) Deselect();
            return result;
        }

        private FurnitureResult Keep(FurnitureResult result)
        {
            ResetPreview();
            Changed.SafeInvoke();
            return result;
        }

        private void Select(in PlacedFurniture piece)
        {
            _selectedId = piece.Def.Id;
            _selectedIndex = piece.Index;
            _dragging = false;
            ResetPreview();
            Changed.SafeInvoke();
        }

        private void Deselect()
        {
            _selectedId = null;
            _dragging = false;
            ResetPreview();
            Changed.SafeInvoke();
        }

        private void ResetPreview()
        {
            if (TryGetSelected(out var piece, out _)) PreviewCell = new Vector2Int(piece.Col, piece.Row);
            PreviewValid = true;
        }

        private static bool InsideFloor(Vector2Int cell) => cell.x >= 0 && cell.y >= 0 && cell.x < FurnitureLayout.Size && cell.y < FurnitureLayout.Size;

        private static Vector2Int ClampAnchor(Vector2Int anchor, Vector2Int size) =>
            new(Mathf.Clamp(anchor.x, 0, FurnitureLayout.Size - size.x), Mathf.Clamp(anchor.y, 0, FurnitureLayout.Size - size.y));

        private static Vector2Int CellAt(Vector2 world)
        {
            var cell = GridMath.WorldToCell(world);
            return new Vector2Int(Mathf.FloorToInt(cell.x), Mathf.FloorToInt(cell.y));
        }

        private static bool Contains(in PlacedFurniture piece, Vector2Int cell)
        {
            var size = piece.Size;
            return cell.x >= piece.Col && cell.x < piece.Col + size.x && cell.y >= piece.Row && cell.y < piece.Row + size.y;
        }
    }
}
