using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Restaurant;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Điểm đi loanh quanh của nhân viên: mọi ô sàn chính và sân (không phòng bếp) không có món nào (người đi loanh quanh không cắt tường ngăn).
    public class RestaurantSpotsWanderTests
    {
        private static PlacedFurniture Placed(string id, FurnitureKind kind, int w, int h, int col, int row) =>
            new(RestaurantTestData.Furniture(id, kind, w, h), 0, col, row, 0);

        // Sàn 10×10 + sân chữ L sâu 2 (24 + 20); lối vào vẫn là ô đi được.
        private const int WalkCells = FurnitureLayout.Size * FurnitureLayout.Size + 44;

        [Test]
        public void EmptyFloor_EveryCellOutsideTheKitchenIsAWanderSpot()
        {
            var spots = new RestaurantSpots();
            spots.Rebuild(new List<PlacedFurniture>());

            Assert.AreEqual(WalkCells, spots.WanderCount);
        }

        // Sàn 15×10 + sân sâu 3: 150 + 3 hàng × 18 cột + 3 cột × 10 hàng = 234 ô đi được.
        [Test]
        public void WideFloor_15x10_WanderCoversTheRectangle()
        {
            var spots = new RestaurantSpots();
            spots.Rebuild(new List<PlacedFurniture>(), 15, 3, 10);

            Assert.AreEqual(234, spots.WanderCount);
            var farRight = GridMath.CellToWorld(16.5f, 4.5f);
            Assert.IsTrue(Enumerable.Range(0, spots.WanderCount).Any(i => Vector2.Distance(spots.Wander(i), farRight) < 1e-3f), "right yard cell is walkable");
            var belowRows = GridMath.CellToWorld(5.5f, 14.5f);
            Assert.IsFalse(Enumerable.Range(0, spots.WanderCount).Any(i => Vector2.Distance(spots.Wander(i), belowRows) < 1e-3f), "row 14 is outside");
        }

        [Test]
        public void Furniture_RemovesItsCellsFromWander()
        {
            var spots = new RestaurantSpots();
            // Bàn 2×1 ngoài phòng bếp: 2 ô bị chiếm; bếp 3×1 nằm trong phòng bếp nên không đổi số điểm.
            spots.Rebuild(new List<PlacedFurniture>
            {
                Placed("table", FurnitureKind.Table, 2, 1, 3, 3),
                Placed("kitchen", FurnitureKind.Kitchen, 3, 1, -3, 1),
            });

            Assert.AreEqual(WalkCells - 2, spots.WanderCount);
            var taken = GridMath.CellToWorld(3.5f, 3.5f);
            for (var i = 0; i < spots.WanderCount; i++)
                Assert.Greater(Vector2.Distance(spots.Wander(i), taken), 1e-3f, "ô của bàn không được là điểm đi loanh quanh");
        }

        // Bếp/quầy xoay hoặc dời sát mép: điểm đứng lệch tính từ chân món có thể ra ngoài sàn, nên phải kẹp vào sàn.
        [Test]
        public void StationSpots_NearEdge_AreClampedInsideFloor()
        {
            var spots = new RestaurantSpots();
            var far = new[] { new Vector2(6f, 6f), new Vector2(-6f, -6f) };
            var kitchen = new PlacedFurniture(RestaurantTestData.Furniture("kitchen", FurnitureKind.Kitchen, 3, 1, spots: far, serveSpots: far), 0, 8, 9, 0);
            spots.Rebuild(new List<PlacedFurniture> { kitchen });

            var edge = FurnitureLayout.Size + FurnitureLayout.YardDepth;
            for (var i = 0; i < 2; i++)
                foreach (var world in new[] { spots.Cook(i), spots.Server(i) })
                {
                    var cell = GridMath.WorldToCell(world);
                    Assert.That(cell.x, Is.InRange(-FurnitureLayout.KitchenCols + 0.5f - 1e-3f, edge - 0.5f + 1e-3f), "cột trong ô ngoài cùng của quán");
                    Assert.That(cell.y, Is.InRange(0.5f - 1e-3f, edge - 0.5f + 1e-3f), "hàng trong ô ngoài cùng của quán");
                }

            // Cả hai bên mép (dương và âm) đều kẹp, và hai điểm khác nhau không bị gộp thành một chỗ cùng ô khi chúng vốn nằm khác ô trong sàn.
            Assert.AreNotEqual(spots.Cook(0), spots.Cook(1), "hai điểm ở hai phía sàn không gộp lại");
        }

        // Kẹp từng điểm làm các điểm của cùng một món dồn về một chỗ (hai người phục vụ chồng nhau): phải dời cả nhóm vào sàn, giữ khoảng cách.
        [Test]
        public void StationSpots_NearEdge_KeepTheirSpacing_WhenShiftedInside()
        {
            var spots = new RestaurantSpots();
            var line = new[] { new Vector2(0.5f, -1.5f), new Vector2(0.5f, -0.5f), new Vector2(0.5f, 0.5f) };
            var kitchen = new PlacedFurniture(RestaurantTestData.Furniture("kitchen", FurnitureKind.Kitchen, 3, 1, spots: line, serveSpots: line), 0, 2, 1, 0);
            spots.Rebuild(new List<PlacedFurniture> { kitchen });

            var a = spots.Server(0);
            var b = spots.Server(1);
            var c = spots.Server(2);
            Assert.AreNotEqual(a, b, "điểm 0 và 1 không gộp");
            Assert.AreNotEqual(b, c, "điểm 1 và 2 không gộp");
            Assert.AreNotEqual(a, c, "điểm 0 và 2 không gộp");
        }

        [Test]
        public void Wander_IndexIsClamped_AndNeverOutsideFloor()
        {
            var spots = new RestaurantSpots();
            spots.Rebuild(new List<PlacedFurniture>());

            var last = spots.Wander(spots.WanderCount - 1);
            Assert.AreEqual(last, spots.Wander(spots.WanderCount + 50));
            Assert.AreEqual(spots.Wander(0), spots.Wander(-3));
        }

        // Đi từ ô bếp ra sảnh phải qua cửa bếp (điểm giữa (0, 3)); cùng phía thì đi thẳng.
        [Test]
        public void Route_AcrossTheKitchenWall_GoesThroughTheDoor()
        {
            var inside = GridMath.CellToWorld(-1.5f, 2.5f);
            var hall = GridMath.CellToWorld(5.5f, 2.5f);
            Assert.IsTrue(RestaurantSpots.Route(inside, hall, out var via));
            Assert.AreEqual(GridMath.CellToWorld(0f, 3f), via);
            Assert.IsTrue(RestaurantSpots.Route(hall, inside, out _));
            Assert.IsFalse(RestaurantSpots.Route(hall, GridMath.CellToWorld(7.5f, 5.5f), out _));
            Assert.IsFalse(RestaurantSpots.Route(inside, GridMath.CellToWorld(-2.5f, 5.5f), out _));
            Assert.IsFalse(RestaurantSpots.Route(hall, GridMath.CellToWorld(5.5f, 11.5f), out _), "ra sân không qua cửa bếp");
        }

        // Sàn theo cấp: n×n + sân d; không điểm nào ở ô chưa mở (cỡ 8×8 + sân 2 = 64 + 32 + 16 ô, 10 và 11 là cỏ ngoài).
        [Test]
        public void WanderSpots_FollowFloorSizeAndYardDepth()
        {
            var spots = new RestaurantSpots();
            spots.Rebuild(new List<PlacedFurniture>(), 8, 2);
            Assert.AreEqual(8 * 8 + 2 * 10 + 8 * 2, spots.WanderCount, "main + bottom strip (10 wide) + right strip (8 tall)");
            for (var i = 0; i < spots.WanderCount; i++)
            {
                var cell = GridMath.WorldToCell(spots.Wander(i));
                Assert.Less(cell.x, 10f, $"{spots.Wander(i)} column opened");
                Assert.Less(cell.y, 10f, $"{spots.Wander(i)} row opened");
            }

            spots.Rebuild(new List<PlacedFurniture>(), 16, 6);
            Assert.AreEqual(16 * 16 + 6 * 22 + 16 * 6, spots.WanderCount);
        }
    }
}
