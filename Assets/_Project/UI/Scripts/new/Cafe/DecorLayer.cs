using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using UnityEngine;

namespace BunDauPeo.UI
{
    // Đồ trang trí người chơi đã đặt ở quán mới. Mỗi món một SpriteRenderer chép từ _template; hình lấy ở FurnitureDefinition.Picture.
    public class DecorLayer : MonoBehaviour
    {
        // Cũng là hình của món chưa có tranh, để không có đồ vô hình chặn đường.
        [SerializeField] private SpriteRenderer _template;

        private readonly List<SpriteRenderer> _pieces = new();
        // Vị trí trong home.Placed của từng hình; -1 là món mới đang cầm.
        private readonly List<int> _placed = new();

        public int Count => _placed.Count;
        public SpriteRenderer Piece(int i) => _pieces[i];
        public SpriteRenderer Held { get; private set; }

        // hold null: ngoài chế độ Xây.
        public void Show(HomeState home, FurnitureCatalog catalog, bool secondFloor, BuildMode hold)
        {
            _placed.Clear();
            Held = null;
            for (var i = 0; i < home.Placed.Count; i++)
            {
                var placed = home.Placed[i];
                if (placed.Area == (int)CafeArea.Floor2 != secondFloor || !catalog.TryGet(placed.DefId, out var def)) continue;
                if (hold != null && hold.HeldDecor != null && hold.HeldIndex == i) Held = Draw(i, hold.HeldDecor, hold.Area, hold.Cells, hold.Rotation);
                else Draw(i, def, (CafeArea)placed.Area, CafeLayout.CellsOf(placed, def), placed.Rotation);
            }

            if (hold != null && hold.HeldDecor != null && hold.HeldIndex < 0) Held = Draw(-1, hold.HeldDecor, hold.Area, hold.Cells, hold.Rotation);
            for (var i = _placed.Count; i < _pieces.Count; i++) _pieces[i].gameObject.SetActive(false);
        }

        // Món nằm trên cùng dưới điểm chạm, là vị trí trong home.Placed; -1 khi không trúng món nào. Trúng dấu chân thì thắng món chỉ trúng khung hình.
        public int Hit(Vector2 world, HomeState home, FurnitureCatalog catalog)
        {
            var best = -1;
            var bestOrder = 0;
            var bestFoot = false;
            var cell = CafeLayout.ToCell(world);
            for (var i = 0; i < _placed.Count; i++)
            {
                if (_placed[i] < 0) continue;
                var placed = home.Placed[_placed[i]];
                var foot = catalog.TryGet(placed.DefId, out var def) && CafeLayout.CellsOf(placed, def).Contains(cell - CafeLayout.OriginOf((CafeArea)placed.Area));
                var bounds = _pieces[i].bounds;
                if (!foot && (world.x < bounds.min.x || world.x > bounds.max.x || world.y < bounds.min.y || world.y > bounds.max.y)) continue;
                var order = _pieces[i].sortingOrder;
                if (best >= 0 && (bestFoot && !foot || bestFoot == foot && order <= bestOrder)) continue;
                best = _placed[i];
                bestOrder = order;
                bestFoot = foot;
            }

            return best;
        }

        private SpriteRenderer Draw(int placedIndex, FurnitureDefinition def, CafeArea area, RectInt cells, int rotation)
        {
            if (_placed.Count == _pieces.Count) _pieces.Add(Instantiate(_template, _template.transform.parent));
            var piece = _pieces[_placed.Count];
            _placed.Add(placedIndex);
            cells.position += CafeLayout.OriginOf(area);
            piece.sprite = def.Picture != null ? def.Picture : _template.sprite;
            // Xoay 90° trên lưới thoi = lật ngang hình.
            piece.flipX = rotation % 2 != 0;
            piece.color = Color.white;
            piece.transform.position = CafeSorting.SpriteCenter(cells, piece.sprite);
            piece.sortingOrder = CafeSorting.OrderOf(CafeSorting.CenterOf(cells));
            piece.gameObject.SetActive(true);
            return piece;
        }
    }
}
