using System;
using System.Collections.Generic;
using UnityEngine;

namespace BunDauPeo.Restaurant
{
    // Điểm đứng trong thế giới (đơn vị thế giới) suy ra từ bố cục nội thất (spec Nội thất 3): view chỉ đọc, không giữ luật.
    // Dựng lại khi bố cục đổi (Rebuild cấp phát); tra cứu mỗi khung thì không.
    public sealed class RestaurantSpots
    {
        // Khách xuất hiện ở đây (spec Nội thất 3, mục Cửa).
        public static readonly Vector2 DoorCell = new(0.5f, 5.5f);

        private Vector2[] _cook = Array.Empty<Vector2>();
        private Vector2[] _serve = Array.Empty<Vector2>();
        private Vector2[] _cashier = Array.Empty<Vector2>();
        private Vector2[] _table = Array.Empty<Vector2>();
        private Vector2[] _wander = Array.Empty<Vector2>();

        public static Vector2 DoorSpot => GridMath.CellToWorld(DoorCell.x, DoorCell.y);
        public int TableCount => _table.Length;
        // Ô sàn không có món nào: nơi nhân viên đi loanh quanh (chỉ phần nhìn).
        public int WanderCount => _wander.Length;

        public void Rebuild(IReadOnlyList<PlacedFurniture> layout)
        {
            var cook = new List<Vector2>();
            var serve = new List<Vector2>();
            var cashier = new List<Vector2>();
            var tables = new List<(int Index, Vector2 Spot)>();
            var taken = new bool[FurnitureLayout.Size, FurnitureLayout.Size];
            for (var i = 0; i < layout.Count; i++)
            {
                var placed = layout[i];
                var footprint = placed.Size;
                for (var c = placed.Col; c < placed.Col + footprint.x; c++)
                    for (var r = placed.Row; r < placed.Row + footprint.y; r++)
                        if (c >= 0 && r >= 0 && c < FurnitureLayout.Size && r < FurnitureLayout.Size) taken[c, r] = true;
                switch (placed.Def.Kind)
                {
                    case FurnitureKind.Kitchen:
                        AddSpots(cook, placed, placed.Def.Spots);
                        AddSpots(serve, placed, placed.Def.ServeSpots);
                        break;
                    case FurnitureKind.Cashier:
                        AddSpots(cashier, placed, placed.Def.Spots);
                        break;
                    case FurnitureKind.Table:
                        var size = placed.Size;
                        tables.Add((placed.Index, GridMath.CellToWorld(placed.Col + size.x / 2f, placed.Row + size.y / 2f)));
                        break;
                }
            }

            var wander = new List<Vector2>();
            for (var c = 0; c < FurnitureLayout.Size; c++)
                for (var r = 0; r < FurnitureLayout.Size; r++)
                    if (!taken[c, r]) wander.Add(GridMath.CellToWorld(c + 0.5f, r + 0.5f));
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

        private static Vector2 Pick(Vector2[] spots, int index) =>
            spots.Length == 0 ? GridMath.CellToWorld(FurnitureLayout.Size / 2f, FurnitureLayout.Size / 2f) : spots[Mathf.Clamp(index, 0, spots.Length - 1)];

        private static void AddSpots(List<Vector2> into, in PlacedFurniture placed, IReadOnlyList<Vector2> locals)
        {
            for (var i = 0; i < locals.Count; i++)
            {
                var cell = FurnitureLayout.SpotCell(placed, locals[i]);
                // Xoay/dời món sát mép làm điểm đứng lệch ra ngoài sàn: kẹp vào giữa ô ngoài cùng (như Wander) để người không đứng đúng mép và các điểm không dồn một chỗ.
                into.Add(GridMath.CellToWorld(Mathf.Clamp(cell.x, 0.5f, FurnitureLayout.Size - 0.5f), Mathf.Clamp(cell.y, 0.5f, FurnitureLayout.Size - 0.5f)));
            }
        }
    }
}
