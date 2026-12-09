using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Restaurant;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Điểm đi loanh quanh của nhân viên: mọi ô sàn 10×10 không có món nào và không thuộc phòng bếp (người đi loanh quanh không cắt tường ngăn).
    public class RestaurantSpotsWanderTests
    {
        private static PlacedFurniture Placed(string id, FurnitureKind kind, int w, int h, int col, int row) =>
            new(RestaurantTestData.Furniture(id, kind, w, h), 0, col, row, 0);

        private const int KitchenCells = FurnitureLayout.KitchenCols * FurnitureLayout.KitchenRows;

        [Test]
        public void EmptyFloor_EveryCellOutsideTheKitchenIsAWanderSpot()
        {
            var spots = new RestaurantSpots();
            spots.Rebuild(new List<PlacedFurniture>());

            Assert.AreEqual(FurnitureLayout.Size * FurnitureLayout.Size - KitchenCells, spots.WanderCount);
        }

        [Test]
        public void Furniture_RemovesItsCellsFromWander()
        {
            var spots = new RestaurantSpots();
            // Bàn 2×1 ngoài phòng bếp: 2 ô bị chiếm; bếp 3×1 nằm trong phòng bếp nên không đổi số điểm.
            spots.Rebuild(new List<PlacedFurniture>
            {
                Placed("table", FurnitureKind.Table, 2, 1, 3, 3),
                Placed("kitchen", FurnitureKind.Kitchen, 3, 1, 0, 1),
            });

            Assert.AreEqual(FurnitureLayout.Size * FurnitureLayout.Size - KitchenCells - 2, spots.WanderCount);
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

            var size = FurnitureLayout.Size;
            for (var i = 0; i < 2; i++)
                foreach (var world in new[] { spots.Cook(i), spots.Server(i) })
                {
                    var cell = GridMath.WorldToCell(world);
                    Assert.That(cell.x, Is.InRange(0.5f - 1e-3f, size - 0.5f + 1e-3f), "cột trong ô ngoài cùng");
                    Assert.That(cell.y, Is.InRange(0.5f - 1e-3f, size - 0.5f + 1e-3f), "hàng trong ô ngoài cùng");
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

        // Đi từ ô bếp ra sảnh phải qua cửa bếp (điểm giữa (3, 3)); cùng phía thì đi thẳng.
        [Test]
        public void Route_AcrossTheKitchenWall_GoesThroughTheDoor()
        {
            var inside = GridMath.CellToWorld(1.5f, 2.5f);
            var hall = GridMath.CellToWorld(5.5f, 2.5f);
            Assert.IsTrue(RestaurantSpots.Route(inside, hall, out var via));
            Assert.AreEqual(GridMath.CellToWorld(3f, 3f), via);
            Assert.IsTrue(RestaurantSpots.Route(hall, inside, out _));
            Assert.IsFalse(RestaurantSpots.Route(hall, GridMath.CellToWorld(7.5f, 5.5f), out _));
            Assert.IsFalse(RestaurantSpots.Route(inside, GridMath.CellToWorld(0.5f, 5.5f), out _));
        }
    }
}
