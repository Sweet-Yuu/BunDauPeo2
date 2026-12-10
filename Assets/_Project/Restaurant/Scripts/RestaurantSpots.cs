using System;
using System.Collections.Generic;
using UnityEngine;

namespace BunDauPeo.Restaurant
{
    // Điểm đứng trong thế giới (đơn vị thế giới) suy ra từ bố cục nội thất (spec Nội thất 3): view chỉ đọc, không giữ luật.
    // Dựng lại khi bố cục đổi (Rebuild cấp phát); tra cứu mỗi khung thì không.
    public sealed class RestaurantSpots
    {
        // Khách xuất hiện ngay ngoài cổng (tường sau, giữa hai ô sảnh cột 3-4) rồi đi vào; hàng chờ dồn lên phía trên cổng (spec Thiết kế lại quán 5.6.1).
        public static readonly Vector2 DoorCell = new(4f, -0.8f);
        // Điểm giữa cửa phòng bếp (tường trái sàn chính c = 0, hàng r ∈ [KitchenDoorRow, KitchenDoorRow + 2)): người đi giữa bếp và sảnh phải qua đây.
        public static readonly Vector2 KitchenDoorCell = new(0f, FurnitureLayout.KitchenDoorRow + 1f);

        private Vector2[] _cook = Array.Empty<Vector2>();
        private Vector2[] _serve = Array.Empty<Vector2>();
        private Vector2[] _cashier = Array.Empty<Vector2>();
        private Vector2[] _table = Array.Empty<Vector2>();
        private Vector2[] _wander = Array.Empty<Vector2>();

        public static Vector2 DoorSpot => GridMath.CellToWorld(DoorCell.x, DoorCell.y);

        // Hai điểm khác phía tường bếp thì phải đi vòng qua cửa bếp; trả false khi đi thẳng được.
        public static bool Route(Vector2 from, Vector2 to, out Vector2 via)
        {
            var a = GridMath.WorldToCell(from);
            var b = GridMath.WorldToCell(to);
            via = GridMath.CellToWorld(KitchenDoorCell.x, KitchenDoorCell.y);
            return FurnitureLayout.InKitchen(Mathf.FloorToInt(a.x), Mathf.FloorToInt(a.y)) != FurnitureLayout.InKitchen(Mathf.FloorToInt(b.x), Mathf.FloorToInt(b.y));
        }
        public int TableCount => _table.Length;
        // Ô sàn không có món nào: nơi nhân viên đi loanh quanh (chỉ phần nhìn).
        public int WanderCount => _wander.Length;

        private int _n = FurnitureLayout.Size;
        private int _rows = FurnitureLayout.Size;

        // n, d: sàn chính và sân theo cấp người chơi (mặc định = cỡ cũ): điểm đi loanh quanh và điểm đứng không vào ô chưa mở.
        public void Rebuild(IReadOnlyList<PlacedFurniture> layout, int n = FurnitureLayout.Size, int d = FurnitureLayout.YardDepth, int rows = 0)
        {
            if (rows <= 0) rows = n; // n = cột, rows = hàng (0 = vuông)
            _n = n;
            _rows = rows;
            var cook = new List<Vector2>();
            var serve = new List<Vector2>();
            var cashier = new List<Vector2>();
            var tables = new List<(int Index, Vector2 Spot)>();
            var extent = n + d;
            var rowExtent = rows + d;
            var left = -FurnitureLayout.KitchenCols;
            var taken = new bool[extent - left, rowExtent];
            for (var i = 0; i < layout.Count; i++)
            {
                var placed = layout[i];
                var footprint = placed.Size;
                for (var c = placed.Col; c < placed.Col + footprint.x; c++)
                    for (var r = placed.Row; r < placed.Row + footprint.y; r++)
                        if (c >= left && r >= 0 && c < extent && r < rowExtent) taken[c - left, r] = true;
                switch (placed.Def.Kind)
                {
                    case FurnitureKind.Kitchen:
                        AddSpots(cook, placed, placed.Def.Spots, extent, rowExtent);
                        AddSpots(serve, placed, placed.Def.ServeSpots, extent, rowExtent);
                        break;
                    case FurnitureKind.Cashier:
                        AddSpots(cashier, placed, placed.Def.Spots, extent, rowExtent);
                        break;
                    case FurnitureKind.Table:
                        var size = placed.Size;
                        tables.Add((placed.Index, GridMath.CellToWorld(placed.Col + size.x / 2f, placed.Row + size.y / 2f)));
                        break;
                }
            }

            var wander = new List<Vector2>();
            // Đi loanh quanh ở sàn chính, lối vào và sân; không vào phòng bếp (không cắt tường ngăn).
            for (var c = left; c < extent; c++)
                for (var r = 0; r < rowExtent; r++)
                {
                    var zone = FurnitureLayout.ZoneOf(c, r, n, d, rows);
                    if (zone != Zone.None && zone != Zone.Kitchen && !taken[c - left, r]) wander.Add(GridMath.CellToWorld(c + 0.5f, r + 0.5f));
                }

            _wander = wander.ToArray();
            _cook = cook.ToArray();
            _serve = serve.ToArray();
            _cashier = cashier.ToArray();
            tables.Sort((a, b) => a.Index.CompareTo(b.Index));
            _table = new Vector2[tables.Count];
            for (var i = 0; i < tables.Count; i++) _table[i] = tables[i].Spot;
        }

        // Số ô vượt số điểm thì dùng chung điểm cuối (chỉ ảnh hưởng hình); chưa có điểm nào thì giữa sàn.
        public Vector2 Cook(int index) => Pick(_cook, index);
        public Vector2 Server(int index) => Pick(_serve, index);
        public Vector2 Cashier(int index) => Pick(_cashier, index);
        public Vector2 Table(int index) => Pick(_table, index);
        // Không còn ô trống thì giữa sàn như các điểm khác.
        public Vector2 Wander(int index) => Pick(_wander, index);

        private Vector2 Pick(Vector2[] spots, int index) =>
            spots.Length == 0 ? GridMath.CellToWorld(_n / 2f, _rows / 2f) : spots[Mathf.Clamp(index, 0, spots.Length - 1)];

        private static void AddSpots(List<Vector2> into, in PlacedFurniture placed, IReadOnlyList<Vector2> locals, int extent, int rowExtent)
        {
            if (locals.Count == 0) return;
            var cells = new Vector2[locals.Count];
            Vector2 min = new(float.MaxValue, float.MaxValue), max = new(float.MinValue, float.MinValue);
            for (var i = 0; i < cells.Length; i++)
            {
                cells[i] = FurnitureLayout.SpotCell(placed, locals[i]);
                min = Vector2.Min(min, cells[i]);
                max = Vector2.Max(max, cells[i]);
            }

            // Xoay/dời món sát mép làm điểm đứng lệch ra ngoài quán (phòng bếp + sàn + sân): dời CẢ nhóm vào trong (giữ khoảng cách để người không chồng nhau); nhóm rộng hơn sàn thì kẹp từng điểm.
            var loC = -FurnitureLayout.KitchenCols + 0.5f;
            var loR = 0.5f;
            var hi = extent - 0.5f;
            var hiR = rowExtent - 0.5f;
            var shift = new Vector2(Shift(min.x, max.x, loC, hi), Shift(min.y, max.y, loR, hiR));
            foreach (var cell in cells)
                into.Add(GridMath.CellToWorld(Mathf.Clamp(cell.x + shift.x, loC, hi), Mathf.Clamp(cell.y + shift.y, loR, hiR)));
        }

        private static float Shift(float min, float max, float lo, float hi) => min < lo ? lo - min : max > hi ? hi - max : 0f;
    }
}
