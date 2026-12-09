using UnityEngine;

namespace BunDauPeo.Restaurant
{
    // Ô ↔ toạ độ thế giới của sàn hình bình hành đáy ngang (spec Thiết kế lại quán 5.5).
    // Gốc (0,0) là góc trên-trái của sàn; c đi ngang sang phải,
    // r đi xuống phía trước, mỗi hàng dịch sang trái một đoạn Shear (dx/dy = Shear/CellHeight = 0,5).
    public static class GridMath
    {
        public const float CellWidth = 1f;
        public const float CellHeight = 0.5f;
        // Độ xiên mỗi hàng; chỗ duy nhất định nghĩa (user chốt 2026-12-09).
        public const float Shear = 0.25f;
        // Hai cạnh của một ô: c đi ngang, r đi xuống và lệch trái (dùng với IsoShapes.Face).
        public static readonly Vector2 CAxis = new(CellWidth, 0f);
        public static readonly Vector2 RAxis = new(-Shear, -CellHeight);
        // Sàn mở rộng tối đa 16×16 (spec 5.3); DepthKey cần hệ số lớn hơn.
        private const float MaxSide = 32f;

        // Nhận toạ độ ô lẻ: (c + 0,5, r + 0,5) là tâm ô.
        public static Vector2 CellToWorld(float c, float r) => new(c * CellWidth - r * Shear, -r * CellHeight);

        public static Vector2 WorldToCell(Vector2 world)
        {
            var r = -world.y / CellHeight;
            return new Vector2((world.x + r * Shear) / CellWidth, r);
        }

        // Lớn hơn = gần phía trước hơn = vẽ sau (đè lên): theo hàng r, hoà thì c tăng.
        public static float DepthKey(float c, float r) => r * MaxSide + c;

        // Hộp bao của cả sàn size×size: rộng size·(W+Shear), cao size·H.
        public static Rect FloorBoundsFor(int size) =>
            new(-size * Shear, -size * CellHeight, size * (CellWidth + Shear), size * CellHeight);

        public static Rect FloorBounds => FloorBoundsFor(FurnitureLayout.Size);
    }
}
