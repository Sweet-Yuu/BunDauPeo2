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

        // Nháp của món đang chọn (spec Xong ở món, phương án B): kéo, chạm chỗ khác, Xoay chỉ đổi nháp, không lưu. Chỉ Confirm (nháp hợp lệ) mới lưu một lần; Cancel vứt nháp.
        // Ngoài lúc chọn món, nháp là chỗ thật của món.
        public Vector2Int DraftCell { get; private set; }
        public int DraftRotation { get; private set; }
        public bool DraftValid { get; private set; } = true;

        public void Enter()
        {
            if (Active) return;
            Active = true;
            Changed.SafeInvoke();
        }

        // Xong ở thanh Build: nháp hợp lệ thì lưu rồi thoát; nháp đang chèn/sai thì CHẶN, không thoát (trả false). Chưa chọn món thì thoát.
        public bool Exit()
        {
            if (!Active) return true;
            if (HasSelection)
            {
                if (!DraftValid) return false;
                Confirm();
            }

            Abandon();
            return true;
        }

        // Thoát bắt buộc, bỏ nháp (Reset save, HUD tắt vì trang khác mở): dữ liệu là bản đã lưu lần Xong trước.
        public void Abandon()
        {
            if (!Active) return;
            Active = false;
            Deselect();
        }

        // Xong ở món: nháp hợp lệ thì lưu vị trí + hướng một lần rồi bỏ chọn (ở lại chế độ đặt). Nháp sai thì không làm gì.
        public FurnitureResult Confirm()
        {
            if (!Active || !TryGetSelected(out var piece, out var index) || !DraftValid) return null;
            FurnitureResult result = null;
            if (DraftCell.x != piece.Col || DraftCell.y != piece.Row || DraftRotation != piece.Rotation)
                result = _service.Reposition(index, DraftCell.x, DraftCell.y, DraftRotation);
            Deselect();
            return result;
        }

        // Huỷ ở món: vứt nháp, món về chỗ và hướng đã lưu, bỏ chọn (ở lại chế độ đặt).
        public void Cancel()
        {
            if (!Active || !HasSelection) return;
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

        // Chưa chọn món: chạm món thì chọn nó (nháp = chỗ hiện tại). Đang chọn một món: chạm ô nào trong sàn (kể cả ô của món khác) thì NHÁP bay tới đó, không đổi chọn
        // (đỏ nếu chèn); chạm chính món đang chọn hoặc ngoài sàn không làm gì.
        public void Tap(Vector2 world)
        {
            if (!Active) return;
            var layout = _service.Layout();
            var cell = CellAt(world);
            if (!TryGetSelected(out var piece, out _))
            {
                for (var i = layout.Count - 1; i >= 0; i--)
                {
                    if (!Contains(layout[i], cell)) continue;
                    Select(layout[i]);
                    return;
                }

                return;
            }

            if (!InsideFloor(cell) || DraftContains(cell)) return;
            var size = FurnitureLayout.Footprint(piece.Def, DraftRotation);
            DraftCell = ClampAnchor(cell - new Vector2Int(size.x / 2, size.y / 2), size);
            Validate();
            Changed.SafeInvoke();
        }

        // true: cú kéo này dời nháp của món đang chọn (camera đứng yên). Kéo ngoài món thì false.
        public bool BeginDrag(Vector2 world)
        {
            if (!Active || !HasSelection) return false;
            var cell = CellAt(world);
            if (!DraftContains(cell)) return false;

            _grab = cell - DraftCell;
            _dragging = true;
            Changed.SafeInvoke();
            return true;
        }

        public void Drag(Vector2 world)
        {
            if (!_dragging || !TryGetSelected(out var piece, out _)) return;
            DraftCell = ClampAnchor(CellAt(world) - _grab, FurnitureLayout.Footprint(piece.Def, DraftRotation)); // không kéo ra khỏi sàn
            Validate();
            Changed.SafeInvoke();
        }

        // Thả không lưu: chỉ nháp đổi (xanh hoặc đỏ); Xong mới lưu.
        public void EndDrag(Vector2 world)
        {
            if (!_dragging) return;
            Drag(world);
            _dragging = false;
            Changed.SafeInvoke();
        }

        // Xoay nháp quanh neo hiện tại; không vừa sàn hoặc chèn thì đỏ (không lưu).
        public void Rotate()
        {
            if (!HasSelection) return;
            DraftRotation = 1 - DraftRotation;
            Validate();
            Changed.SafeInvoke();
        }

        // Cất kho: lưu ngay, món về kho, bỏ nháp, bỏ chọn (vẫn trong chế độ đặt).
        public FurnitureResult Store()
        {
            if (!TryGetSelected(out _, out var index)) return null;
            var result = _service.Store(index);
            if (result.Status == FurnitureStatus.Success) Deselect();
            return result;
        }

        private void Validate()
        {
            if (!TryGetSelected(out var piece, out var index)) return;
            DraftValid = FurnitureLayout.CanPlace(_service.Layout(), _config, piece.Def, DraftCell.x, DraftCell.y, DraftRotation, index,
                _service.MainSize, _service.YardDepth, _service.MainRows);
        }

        private bool DraftContains(Vector2Int cell)
        {
            if (!TryGetSelected(out var piece, out _)) return false;
            var size = FurnitureLayout.Footprint(piece.Def, DraftRotation);
            return cell.x >= DraftCell.x && cell.x < DraftCell.x + size.x && cell.y >= DraftCell.y && cell.y < DraftCell.y + size.y;
        }

        private void Select(in PlacedFurniture piece)
        {
            _selectedId = piece.Def.Id;
            _selectedIndex = piece.Index;
            _dragging = false;
            ResetDraft();
            Changed.SafeInvoke();
        }

        private void Deselect()
        {
            _selectedId = null;
            _dragging = false;
            ResetDraft();
            Changed.SafeInvoke();
        }

        private void ResetDraft()
        {
            if (TryGetSelected(out var piece, out _))
            {
                DraftCell = new Vector2Int(piece.Col, piece.Row);
                DraftRotation = piece.Rotation;
            }

            DraftValid = true;
        }

        // Chạm ngoài mọi vùng (cột âm dưới phòng bếp, góc ngoài sân, ngoài quán) thì bỏ qua.
        private bool InsideFloor(Vector2Int cell) => FurnitureLayout.ZoneOf(cell.x, cell.y, _service.MainSize, _service.YardDepth, _service.MainRows) != Zone.None;

        private Vector2Int ClampAnchor(Vector2Int anchor, Vector2Int size)
        {
            var edge = _service.MainSize + _service.YardDepth;
            var edgeRow = _service.MainRows + _service.YardDepth;
            return new(Mathf.Clamp(anchor.x, -FurnitureLayout.KitchenCols, edge - size.x), Mathf.Clamp(anchor.y, 0, edgeRow - size.y));
        }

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
