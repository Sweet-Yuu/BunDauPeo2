using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Restaurant;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Điểm đi loanh quanh của nhân viên: mọi ô sàn 10×10 không có món nào.
    public class RestaurantSpotsWanderTests
    {
        private static PlacedFurniture Placed(string id, FurnitureKind kind, int w, int h, int col, int row) =>
            new(RestaurantTestData.Furniture(id, kind, w, h), 0, col, row, 0);

        [Test]
        public void EmptyFloor_EveryCellIsAWanderSpot()
        {
            var spots = new RestaurantSpots();
            spots.Rebuild(new List<PlacedFurniture>());

            Assert.AreEqual(FurnitureLayout.Size * FurnitureLayout.Size, spots.WanderCount);
        }

        [Test]
        public void Furniture_RemovesItsCellsFromWander()
        {
            var spots = new RestaurantSpots();
            // Bàn 2×1 và bếp 3×1: 5 ô bị chiếm.
            spots.Rebuild(new List<PlacedFurniture>
            {
                Placed("table", FurnitureKind.Table, 2, 1, 3, 3),
                Placed("kitchen", FurnitureKind.Kitchen, 3, 1, 2, 0),
            });

            Assert.AreEqual(FurnitureLayout.Size * FurnitureLayout.Size - 5, spots.WanderCount);
            var taken = GridMath.CellToWorld(3.5f, 3.5f);
            for (var i = 0; i < spots.WanderCount; i++)
                Assert.Greater(Vector2.Distance(spots.Wander(i), taken), 1e-3f, "ô của bàn không được là điểm đi loanh quanh");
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
    }
}
