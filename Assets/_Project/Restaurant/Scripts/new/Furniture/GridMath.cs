using UnityEngine;

namespace BunDauPeo.Restaurant
{
    // Ô ↔ toạ độ thế giới của sàn hình chữ nhật nghiêng (spec Thiết kế lại quán 5.6, số đo từ ảnh Catmart shell).
    // Gốc (0,0) là góc trên-trái của sàn; c đi sang phải và hơi xuống (TiltY), r đi xuống phía trước và dịch trái (RowShearX, RowDropY).
    public static class GridMath
    {
        public const float CellWidth = 1f;
        // Chỗ duy nhất định nghĩa ba số đo hình học (user chốt 2026-12-09).
        public const float TiltY = 0.153f;
        public const float RowShearX = 0.26f;
        public const float RowDropY = 0.585f;

        // Hai cạnh của một ô (dùng với IsoShapes.Face và để vẽ ảnh khớp lưới).
        public static readonly Vector2 CAxis = new(CellWidth, -TiltY);
        public static readonly Vector2 RAxis = new(-RowShearX, -RowDropY);

        // Nhận toạ độ ô lẻ: (c + 0,5, r + 0,5) là tâm ô.
        public static Vector2 CellToWorld(float c, float r) => new(c * CellWidth - r * RowShearX, -c * TiltY - r * RowDropY);

        public static Vector2 WorldToCell(Vector2 world)
        {
            // Nghịch đảo ma trận [[W, −Shear], [−Tilt, −Drop]]; định thức khác 0 nên ổn định.
            var det = -CellWidth * RowDropY - RowShearX * TiltY;
            return new Vector2((-RowDropY * world.x + RowShearX * world.y) / det, (world.y + TiltY * world.x / CellWidth) / det);
        }

        // Lớn hơn = gần phía trước hơn = vẽ sau (đè lên): −y / RowDropY, hàng sau nhỏ hơn, cùng hàng cột phải lớn hơn.
        public static float DepthKey(float c, float r) => r + TiltY / RowDropY * c;

        // Hộp bao của sàn chính size×size: rộng size·(W+RowShearX), cao size·(TiltY+RowDropY).
        public static Rect FloorBoundsFor(int size) =>
            new(-size * RowShearX, -size * (TiltY + RowDropY), size * (CellWidth + RowShearX), size * (TiltY + RowDropY));

        public static Rect FloorBounds => FloorBoundsFor(FurnitureLayout.Size);

        // Hộp bao của cả quán (spec Thiết kế lại quán 5.6.1): hợp sàn chính N×N, phòng bếp (cột −3..−1, hàng 0..5) và sân chữ L sâu D (tạo thành hình vuông (N+D)²).
        // Hợp các hình lồi nên hộp bao là hộp bao của mọi đỉnh.
        public static Rect RestaurantBoundsFor(int n, int d, int rows = 0)
        {
            if (rows <= 0) rows = n; // n = số cột; rows = số hàng (0 = vuông)
            var corners = new[]
            {
                CellToWorld(-FurnitureLayout.KitchenCols, 0f), CellToWorld(-FurnitureLayout.KitchenCols, FurnitureLayout.KitchenRows), CellToWorld(0f, FurnitureLayout.KitchenRows),
                CellToWorld(0f, 0f), CellToWorld(n + d, 0f), CellToWorld(0f, rows + d), CellToWorld(n + d, rows + d),
            };
            var min = corners[0];
            var max = corners[0];
            foreach (var corner in corners)
            {
                min = Vector2.Min(min, corner);
                max = Vector2.Max(max, corner);
            }

            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        public static Rect RestaurantBounds => RestaurantBoundsFor(FurnitureLayout.Size, FurnitureLayout.YardDepth);

        // Hộp bao của dấu chân fw×fh ô có góc trên-trái ở ô (c, r) (ảnh nội thất rộng/cao đúng bằng hộp này, thêm chiều cao món ở phía trên).
        public static Rect FootprintBounds(int c, int r, int fw, int fh)
        {
            var origin = CellToWorld(c, r);
            var width = fw * CellWidth + fh * RowShearX;
            var height = fw * TiltY + fh * RowDropY;
            return new Rect(origin.x - fh * RowShearX, origin.y - height, width, height);
        }
    }
}
