using UnityEngine;

namespace BunDauPeo.Restaurant
{
    // Ô ↔ toạ độ thế giới của sàn thoi (spec Nội thất 3, 5.1). Ô (0,0) là đỉnh trên; c đi xuống-phải, r đi xuống-trái.
    // Ô thoi rộng CellWidth, cao CellHeight (Grid Isometric cell size (1, 0.5)).
    public static class GridMath
    {
        public const float CellWidth = 1f;
        public const float CellHeight = 0.5f;

        // Nhận toạ độ ô lẻ: (c + 0,5, r + 0,5) là tâm ô.
        public static Vector2 CellToWorld(float c, float r) =>
            new((c - r) * CellWidth * 0.5f, -(c + r) * CellHeight * 0.5f);

        public static Vector2 WorldToCell(Vector2 world) =>
            new(world.x / CellWidth - world.y / CellHeight, -world.x / CellWidth - world.y / CellHeight);

        // Lớn hơn = gần góc trước hơn = vẽ sau (đè lên).
        public static float DepthKey(float c, float r) => c + r;

        // Hộp bao của cả sàn Size×Size.
        public static Rect FloorBounds
        {
            get
            {
                var half = FurnitureLayout.Size * CellWidth * 0.5f;
                return new Rect(-half, -FurnitureLayout.Size * CellHeight, half * 2f, FurnitureLayout.Size * CellHeight);
            }
        }
    }
}
