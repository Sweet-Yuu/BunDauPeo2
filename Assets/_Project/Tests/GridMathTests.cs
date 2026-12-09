using BunDauPeo.Restaurant;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Sàn hình bình hành đáy ngang (spec Thiết kế lại quán 5.5): x = c·W − r·Shear, y = −r·H.
    public class GridMathTests
    {
        [Test]
        public void CellToWorld_WorldToCell_RoundTrip()
        {
            for (var r = 0; r < FurnitureLayout.Size; r++)
            {
                for (var c = 0; c < FurnitureLayout.Size; c++)
                {
                    foreach (var offset in new[] { 0f, 0.5f, 0.37f })
                    {
                        var back = GridMath.WorldToCell(GridMath.CellToWorld(c + offset, r + offset));
                        Assert.AreEqual(c + offset, back.x, 1e-4f, $"({c},{r})+{offset} col");
                        Assert.AreEqual(r + offset, back.y, 1e-4f, $"({c},{r})+{offset} row");
                    }
                }
            }
        }

        [Test]
        public void CellToWorld_Formula()
        {
            Assert.AreEqual(Vector2.zero, GridMath.CellToWorld(0, 0), "gốc");
            Assert.AreEqual(new Vector2(GridMath.CellWidth, 0f), GridMath.CellToWorld(1, 0), "c đi ngang sang phải");
            Assert.AreEqual(new Vector2(-GridMath.Shear, -GridMath.CellHeight), GridMath.CellToWorld(0, 1), "r đi xuống, lệch trái Shear");
        }

        [Test]
        public void Shear_IsQuarter_And_SlantRatioIsHalf()
        {
            Assert.AreEqual(0.25f, GridMath.Shear, 1e-6f);
            Assert.AreEqual(0.5f, GridMath.Shear / GridMath.CellHeight, 1e-6f, "dx/dy = 0,5");
        }

        [Test]
        public void DepthKey_RowThenColumn()
        {
            Assert.Less(GridMath.DepthKey(0, 0), GridMath.DepthKey(1, 0), "cùng hàng: c tăng vẽ sau");
            Assert.Less(GridMath.DepthKey(9, 0), GridMath.DepthKey(0, 1), "hàng r lớn hơn luôn vẽ sau");
            Assert.Less(GridMath.DepthKey(7, 6), GridMath.DepthKey(0, 7));
        }

        [Test]
        public void FloorBounds_IsSizeTimes_WidthPlusShear_By_Height()
        {
            foreach (var size in new[] { 8, 10, 12, 16 })
            {
                var bounds = GridMath.FloorBoundsFor(size);
                Assert.AreEqual(size * (GridMath.CellWidth + GridMath.Shear), bounds.width, 1e-4f, $"rộng {size}");
                Assert.AreEqual(size * GridMath.CellHeight, bounds.height, 1e-4f, $"cao {size}");
                foreach (var corner in new[] { new Vector2(0, 0), new Vector2(size, 0), new Vector2(0, size), new Vector2(size, size) })
                {
                    var p = GridMath.CellToWorld(corner.x, corner.y);
                    Assert.IsTrue(p.x >= bounds.xMin - 1e-4f && p.x <= bounds.xMax + 1e-4f && p.y >= bounds.yMin - 1e-4f && p.y <= bounds.yMax + 1e-4f, $"{size}: {corner}");
                }
            }
            Assert.AreEqual(GridMath.FloorBoundsFor(FurnitureLayout.Size), GridMath.FloorBounds);
        }
    }
}
