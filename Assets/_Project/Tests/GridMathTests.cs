using BunDauPeo.Restaurant;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Sàn hình chữ nhật nghiêng (spec Thiết kế lại quán 5.6): x = c − 0,26·r, y = −0,153·c − 0,585·r.
    public class GridMathTests
    {
        [Test]
        public void CellToWorld_WorldToCell_RoundTrip()
        {
            foreach (var size in new[] { 8, 10, 12, 16 })
                for (var r = 0; r < size; r++)
                    for (var c = 0; c < size; c++)
                        foreach (var offset in new[] { 0f, 0.5f, 0.37f })
                        {
                            var back = GridMath.WorldToCell(GridMath.CellToWorld(c + offset, r + offset));
                            Assert.AreEqual(c + offset, back.x, 1e-4f, $"({c},{r})+{offset} col");
                            Assert.AreEqual(r + offset, back.y, 1e-4f, $"({c},{r})+{offset} row");
                        }
        }

        [Test]
        public void CellToWorld_Formula()
        {
            Assert.AreEqual(Vector2.zero, GridMath.CellToWorld(0, 0), "gốc");
            Assert.AreEqual(new Vector2(1f, -0.153f), GridMath.CellToWorld(1, 0), "c đi sang phải, thấp dần");
            Assert.AreEqual(new Vector2(-0.26f, -0.585f), GridMath.CellToWorld(0, 1), "r đi xuống, lệch trái");
            Assert.AreEqual(GridMath.CAxis, GridMath.CellToWorld(1, 0));
            Assert.AreEqual(GridMath.RAxis, GridMath.CellToWorld(0, 1));
        }

        [Test]
        public void Constants_AreTheMeasuredOnes()
        {
            Assert.AreEqual(0.153f, GridMath.TiltY, 1e-6f);
            Assert.AreEqual(0.26f, GridMath.RowShearX, 1e-6f);
            Assert.AreEqual(0.585f, GridMath.RowDropY, 1e-6f);
        }

        [Test]
        public void DepthKey_RowThenColumn_EqualsMinusYOverRowDrop()
        {
            Assert.Less(GridMath.DepthKey(0, 0), GridMath.DepthKey(1, 0), "cùng hàng: c tăng vẽ sau");
            Assert.Less(GridMath.DepthKey(9, 0), GridMath.DepthKey(9, 1), "hàng sau nhỏ hơn hàng trước");
            Assert.AreEqual(0.262f, GridMath.DepthKey(1, 0), 1e-3f, "r + 0,262·c");
            foreach (var (c, r) in new[] { (0f, 0f), (3.5f, 2f), (7f, 7f), (1f, 9f) })
                Assert.AreEqual(-GridMath.CellToWorld(c, r).y / GridMath.RowDropY, GridMath.DepthKey(c, r), 1e-4f);
        }

        [Test]
        public void FloorBounds_IsSizeTimes_1_26_By_0_738()
        {
            foreach (var size in new[] { 8, 10, 12, 16 })
            {
                var bounds = GridMath.FloorBoundsFor(size);
                Assert.AreEqual(1.26f * size, bounds.width, 1e-4f, $"rộng {size}");
                Assert.AreEqual(0.738f * size, bounds.height, 1e-4f, $"cao {size}");
                foreach (var corner in new[] { new Vector2(0, 0), new Vector2(size, 0), new Vector2(0, size), new Vector2(size, size) })
                {
                    var p = GridMath.CellToWorld(corner.x, corner.y);
                    Assert.IsTrue(p.x >= bounds.xMin - 1e-4f && p.x <= bounds.xMax + 1e-4f && p.y >= bounds.yMin - 1e-4f && p.y <= bounds.yMax + 1e-4f, $"{size}: {corner}");
                }
            }

            Assert.AreEqual(GridMath.FloorBoundsFor(FurnitureLayout.Size), GridMath.FloorBounds);
        }

        [Test]
        public void FootprintBounds_CoversFootprintCorners()
        {
            var box = GridMath.FootprintBounds(2, 3, 2, 1);
            foreach (var (c, r) in new[] { (2, 3), (4, 3), (2, 4), (4, 4) })
            {
                var p = GridMath.CellToWorld(c, r);
                Assert.IsTrue(p.x >= box.xMin - 1e-4f && p.x <= box.xMax + 1e-4f && p.y >= box.yMin - 1e-4f && p.y <= box.yMax + 1e-4f, $"({c},{r})");
            }
            Assert.AreEqual(2f + 0.26f, box.width, 1e-4f);
            Assert.AreEqual(2 * 0.153f + 0.585f, box.height, 1e-4f);
        }

        // Hộp bao cả quán 8×8 D=2: bếp nhô trái 3 cột, sân thêm 2 ô dưới và phải (spec 5.6.1).
        [Test]
        public void RestaurantBoundsFor_RectangularFloor_WiderThanTallerThanSquare()
        {
            var square = GridMath.RestaurantBoundsFor(10, 3);
            var wide = GridMath.RestaurantBoundsFor(15, 3, 10);
            Assert.Greater(wide.width, square.width, "five more columns");
            Assert.Less(wide.height, GridMath.RestaurantBoundsFor(15, 3, 15).height, "fewer rows than a 15×15 floor");
            Assert.AreEqual(GridMath.RestaurantBoundsFor(10, 3).size, GridMath.RestaurantBoundsFor(10, 3, 10).size, "rows = 0 means square");
        }

        [Test]
        public void RestaurantBoundsFor_UnionsKitchenFloorAndYard()
        {
            var b = GridMath.RestaurantBoundsFor(8, 2);
            Assert.AreEqual(GridMath.CellToWorld(-3, 6).x, b.xMin, 1e-4f, "góc trái-dưới của phòng bếp");
            Assert.AreEqual(GridMath.CellToWorld(10, 0).x, b.xMax, 1e-4f, "góc phải-trên của sân phải");
            Assert.AreEqual(GridMath.CellToWorld(10, 10).y, b.yMin, 1e-4f, "góc phải-dưới của sân");
            Assert.AreEqual(GridMath.CellToWorld(-3, 0).y, b.yMax, 1e-4f, "đỉnh là góc trên-trái của phòng bếp");
            Assert.AreEqual(14.56f, b.width, 0.01f);
            var big = GridMath.RestaurantBoundsFor(16, 6);
            Assert.Greater(big.width, b.width);
            Assert.Greater(big.height, b.height);
        }

        [Test]
        public void CellRoundTrip_NegativeColumns()
        {
            foreach (var (c, r) in new[] { (-3f, 0f), (-2.5f, 4.5f), (-0.5f, 5.5f) })
            {
                var cell = GridMath.WorldToCell(GridMath.CellToWorld(c, r));
                Assert.AreEqual(c, cell.x, 1e-4f);
                Assert.AreEqual(r, cell.y, 1e-4f);
            }
        }
    }
}
