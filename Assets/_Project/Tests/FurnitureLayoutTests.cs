using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Bàn 2×1, bếp 3×1, thu ngân 2×1, chậu 1×1, kệ 2×1; bố cục mặc định theo spec Nội thất 3.
    public class FurnitureLayoutTests
    {
        private RestaurantConfig _config;
        private FurnitureCatalog _catalog;
        private FurnitureDefinition _table, _kitchen, _cashier, _plant, _shelf;

        [SetUp]
        public void SetUp()
        {
            _config = RestaurantTestData.Config();
            _catalog = _config.Furniture;
            _table = _catalog.OfKind(FurnitureKind.Table);
            _kitchen = _catalog.OfKind(FurnitureKind.Kitchen);
            _cashier = _catalog.OfKind(FurnitureKind.Cashier);
            _catalog.TryGet("plant", out _plant);
            _catalog.TryGet("shelf", out _shelf);
        }

        private List<PlacedFurniture> Resolve(PlayerSave save = null, int tables = 3) =>
            FurnitureLayout.Resolve(save ?? new PlayerSave(), _config, _catalog, tables);

        private static void Place(PlayerSave save, string id, int index, int col, int row, int rotation = 0) =>
            save.Furniture.Placed.Add(new FurniturePlacement { DefId = id, Index = index, Col = col, Row = row, Rotation = rotation });

        private static void Own(PlayerSave save, string id, int count) =>
            save.Furniture.Owned.Add(new FurnitureOwned { DefId = id, Count = count });

        [Test]
        public void Footprint_Rotated90_SwapsWidthAndHeight()
        {
            Assert.AreEqual(new Vector2Int(3, 1), FurnitureLayout.Footprint(_kitchen, 0));
            Assert.AreEqual(new Vector2Int(1, 3), FurnitureLayout.Footprint(_kitchen, 1));
        }

        [Test]
        public void Point_Rotated90_UsesFormula()
        {
            // Dấu chân 3×1: (x, y) → (y, 3 − x).
            Assert.AreEqual(new Vector2(0, 3), FurnitureLayout.RotatePoint(new Vector2(0, 0), 3, 1));
            Assert.AreEqual(new Vector2(0, 0), FurnitureLayout.RotatePoint(new Vector2(3, 0), 3, 1));
            Assert.AreEqual(new Vector2(1, 3), FurnitureLayout.RotatePoint(new Vector2(0, 1), 3, 1));
            Assert.AreEqual(new Vector2(1, 0), FurnitureLayout.RotatePoint(new Vector2(3, 1), 3, 1));
            // Dấu chân 1×1.
            Assert.AreEqual(new Vector2(0, 1), FurnitureLayout.RotatePoint(new Vector2(0, 0), 1, 1));
            Assert.AreEqual(new Vector2(1, 0), FurnitureLayout.RotatePoint(new Vector2(1, 1), 1, 1));
            Assert.AreEqual(new Vector2(0.5f, 0.5f), FurnitureLayout.RotatePoint(new Vector2(0.5f, 0.5f), 1, 1));
            Assert.AreEqual(new Vector2(0.4f, 0.2f), FurnitureLayout.RotatePoint(new Vector2(0.4f, 0.2f), 1, 0));
        }

        [Test]
        public void CanPlace_InsideEmptyFloor_True() =>
            Assert.IsTrue(FurnitureLayout.CanPlace(new List<PlacedFurniture>(), _config, _shelf, 3, 3, 0));

        [TestCase(-1, 0, 0)]
        [TestCase(0, -1, 0)]
        [TestCase(10, 0, 0)]
        [TestCase(0, 10, 0)]
        [TestCase(9, 0, 0)] // kệ 2×1 tràn cột 10
        [TestCase(0, 9, 1)] // xoay 90° thành 1×2 tràn hàng 10
        public void CanPlace_OutsideFloor_False(int col, int row, int rotation) =>
            Assert.IsFalse(FurnitureLayout.CanPlace(new List<PlacedFurniture>(), _config, _shelf, col, row, rotation));

        [Test]
        public void Size_IsTenWith96UsableCells()
        {
            Assert.AreEqual(10, FurnitureLayout.Size);
            var usable = 0;
            for (var row = 0; row < FurnitureLayout.Size; row++)
                for (var col = 0; col < FurnitureLayout.Size; col++)
                    if (FurnitureLayout.CanPlace(new List<PlacedFurniture>(), _config, _plant, col, row, 0)) usable++;
            Assert.AreEqual(96, usable, "100 ô trừ 4 ô sảnh cửa");
        }

        [TestCase(8, 8, 0)]
        [TestCase(8, 9, 0)]
        [TestCase(8, 0, 0)]
        [TestCase(0, 9, 0)]
        [TestCase(8, 8, 1)]
        public void CanPlace_NewRowsAndColumns8And9_True(int col, int row, int rotation) =>
            Assert.IsTrue(FurnitureLayout.CanPlace(new List<PlacedFurniture>(), _config, _shelf, col, row, rotation));

        [Test]
        public void OldEightByEightSave_KeepsPositions()
        {
            var save = new PlayerSave();
            Own(save, "shelf", 1);
            Own(save, "plant", 1);
            Place(save, "shelf", 0, 6, 6);
            Place(save, "plant", 0, 7, 7);
            var layout = Resolve(save);
            var shelf = layout.Find(p => p.Def == _shelf);
            var plant = layout.Find(p => p.Def == _plant);
            Assert.AreEqual((6, 6), (shelf.Col, shelf.Row));
            Assert.AreEqual((7, 7), (plant.Col, plant.Row));
        }

        [Test]
        public void CanPlace_OverlapsOtherPiece_False()
        {
            var layout = new List<PlacedFurniture> { new(_shelf, 0, 3, 3, 0) };
            Assert.IsFalse(FurnitureLayout.CanPlace(layout, _config, _plant, 4, 3, 0));
        }

        [Test]
        public void CanPlace_ExactlyAdjacent_True()
        {
            var layout = new List<PlacedFurniture> { new(_shelf, 0, 3, 3, 0) };
            Assert.IsTrue(FurnitureLayout.CanPlace(layout, _config, _plant, 5, 3, 0));
            Assert.IsTrue(FurnitureLayout.CanPlace(layout, _config, _plant, 3, 4, 0));
        }

        [TestCase(0, 5)]
        [TestCase(0, 6)]
        [TestCase(1, 5)]
        [TestCase(1, 6)]
        public void CanPlace_InDoorLobby_False(int col, int row) =>
            Assert.IsFalse(FurnitureLayout.CanPlace(new List<PlacedFurniture>(), _config, _plant, col, row, 0));

        [Test]
        public void CanPlace_IgnoreIndex_DoesNotCollideWithItself()
        {
            var layout = new List<PlacedFurniture> { new(_shelf, 0, 3, 3, 0) };
            Assert.IsFalse(FurnitureLayout.CanPlace(layout, _config, _shelf, 3, 3, 0));
            Assert.IsTrue(FurnitureLayout.CanPlace(layout, _config, _shelf, 3, 3, 0, ignore: 0));
        }

        [Test]
        public void TryRotate_Valid_Rotates()
        {
            var layout = new List<PlacedFurniture> { new(_shelf, 0, 3, 3, 0) };
            Assert.IsTrue(FurnitureLayout.TryRotate(layout, _config, 0));
            Assert.AreEqual(1, layout[0].Rotation);
            Assert.IsTrue(FurnitureLayout.TryRotate(layout, _config, 0));
            Assert.AreEqual(0, layout[0].Rotation);
        }

        [Test]
        public void TryRotate_Invalid_KeepsPlacement()
        {
            // Kệ ở hàng 9: xoay thành 1×2 sẽ tràn sàn; ở cạnh chậu cây: xoay chồng chậu.
            var edge = new List<PlacedFurniture> { new(_shelf, 0, 3, 9, 0) };
            Assert.IsFalse(FurnitureLayout.TryRotate(edge, _config, 0));
            Assert.AreEqual(0, edge[0].Rotation);

            var blocked = new List<PlacedFurniture> { new(_shelf, 0, 3, 3, 0), new(_plant, 0, 3, 4, 0) };
            Assert.IsFalse(FurnitureLayout.TryRotate(blocked, _config, 0));
            Assert.AreEqual(0, blocked[0].Rotation);
        }

        [Test]
        public void DefaultLayout_PlacesKitchenCashierAndEightTables_NoOverlap()
        {
            var layout = Resolve(tables: 8);

            Assert.AreEqual(10, layout.Count);
            var kitchen = layout.Find(p => p.Def == _kitchen);
            Assert.AreEqual((2, 0, 0), (kitchen.Col, kitchen.Row, kitchen.Rotation));
            var cashier = layout.Find(p => p.Def == _cashier);
            Assert.AreEqual((0, 2, 1), (cashier.Col, cashier.Row, cashier.Rotation));
            var expected = new[] { (3, 3), (6, 3), (3, 5), (6, 5), (3, 7), (6, 7), (6, 1), (0, 0) };
            for (var n = 0; n < 8; n++)
            {
                var table = layout.Find(p => p.Def == _table && p.Index == n);
                Assert.AreEqual(expected[n], (table.Col, table.Row), $"table {n + 1}");
            }

            // Từng món hợp lệ khi đặt vào bố cục của các món còn lại.
            for (var i = 0; i < layout.Count; i++)
                Assert.IsTrue(FurnitureLayout.CanPlace(layout, _config, layout[i].Def, layout[i].Col, layout[i].Row, layout[i].Rotation, i), $"piece {i}");
        }

        [Test]
        public void DefaultLayout_Spots_InsideFloorAndNotInsideOtherFootprints()
        {
            var layout = Resolve(tables: 8);
            for (var i = 0; i < layout.Count; i++)
            {
                var piece = layout[i];
                var spots = new List<Vector2>(piece.Def.Spots);
                spots.AddRange(piece.Def.ServeSpots);
                foreach (var spot in spots)
                {
                    var cell = FurnitureLayout.SpotCell(piece, spot);
                    Assert.IsTrue(cell.x >= 0 && cell.x <= FurnitureLayout.Size && cell.y >= 0 && cell.y <= FurnitureLayout.Size, $"{piece.Def.Id} spot {spot} → {cell} outside the floor");
                    for (var j = 0; j < layout.Count; j++)
                    {
                        if (j == i) continue;
                        var o = layout[j];
                        var inside = cell.x >= o.Col && cell.x < o.Col + o.Size.x && cell.y >= o.Row && cell.y < o.Row + o.Size.y;
                        Assert.IsFalse(inside, $"{piece.Def.Id} spot {spot} → {cell} is inside {o.Def.Id}");
                    }
                }
            }
        }

        [Test]
        public void Resolve_SavedValidFunctionalPlacement_IsKept()
        {
            var save = new PlayerSave();
            Place(save, "kitchen", 0, 4, 4, 1);

            var kitchen = Resolve(save).Find(p => p.Def == _kitchen);

            Assert.AreEqual((4, 4, 1), (kitchen.Col, kitchen.Row, kitchen.Rotation));
        }

        [Test]
        public void Resolve_InvalidFunctionalPlacement_FallsBackToDefaultThenFirstFree()
        {
            var save = new PlayerSave();
            Place(save, "kitchen", 0, 9, 9); // tràn sàn → ô mặc định (2,0)
            var kitchen = Resolve(save).Find(p => p.Def == _kitchen);
            Assert.AreEqual((2, 0), (kitchen.Col, kitchen.Row));

            // Món chức năng khác đã đứng đúng ô mặc định của bếp: bếp sang ô trống đầu tiên quét theo hàng.
            var save2 = new PlayerSave();
            Place(save2, "kitchen", 0, 9, 9);
            Place(save2, "table", 0, 2, 0);
            var layout = Resolve(save2);
            kitchen = layout.Find(p => p.Def == _kitchen);
            // Hàng 0: bàn chiếm cột 2–3, nên bếp 3 ô sang (4,0).
            Assert.AreEqual((4, 0), (kitchen.Col, kitchen.Row));
            var table = layout.Find(p => p.Def == _table && p.Index == 0);
            Assert.AreEqual((2, 0), (table.Col, table.Row));
        }

        [Test]
        public void Resolve_InvalidFunctionalPlacementInDoorLobby_FallsBackToDefault()
        {
            var save = new PlayerSave();
            Place(save, "table", 0, 0, 5);
            var table = Resolve(save).Find(p => p.Def == _table && p.Index == 0);
            Assert.AreEqual((3, 3), (table.Col, table.Row));
        }

        [Test]
        public void Resolve_InvalidDecor_GoesToStorage()
        {
            var save = new PlayerSave();
            Own(save, "plant", 2);
            Place(save, "table", 0, 3, 3);
            Place(save, "plant", 0, 3, 3); // chồng bàn 1 (3,3)
            Place(save, "plant", 1, 5, 5); // hợp lệ

            var layout = Resolve(save);

            var plants = layout.FindAll(p => p.Def == _plant);
            Assert.AreEqual(1, plants.Count);
            Assert.AreEqual((5, 5), (plants[0].Col, plants[0].Row));
            Assert.AreEqual(0, plants[0].Index, "the surviving plant is renumbered from 0");
        }

        [Test]
        public void Resolve_UnknownDefinitionId_IsKept_NotPlaced()
        {
            var save = new PlayerSave();
            Place(save, "removed_item", 0, 5, 5);

            var layout = Resolve(save);

            Assert.AreEqual(5, layout.Count);
            Assert.AreEqual(1, save.Furniture.Placed.Count, "Resolve does not write the save");
            Assert.AreEqual("removed_item", save.Furniture.Placed[0].DefId);
        }

        [Test]
        public void Resolve_MorePlacedThanOwned_DropsExtras()
        {
            var save = new PlayerSave();
            Own(save, "plant", 1);
            Place(save, "plant", 0, 5, 5);
            Place(save, "plant", 1, 5, 6);

            var plants = Resolve(save).FindAll(p => p.Def == _plant);

            Assert.AreEqual(1, plants.Count);
            Assert.AreEqual((5, 5), (plants[0].Col, plants[0].Row));
        }

        [Test]
        public void Resolve_TableCountGrows_NewTableTakesDefaultSlotOrFirstFree()
        {
            var save = new PlayerSave();
            Own(save, "plant", 1);
            Place(save, "plant", 0, 6, 3); // đúng ô mặc định của bàn 2

            var three = Resolve(save, 3);
            var four = Resolve(save, 4);

            Assert.AreEqual(0, three.FindAll(p => p.Def == _table && p.Index == 3).Count, "only three tables");
            var table2 = four.Find(p => p.Def == _table && p.Index == 1);
            Assert.AreNotEqual((6, 3), (table2.Col, table2.Row), "the decor keeps its cell");
            Assert.AreEqual(1, four.FindAll(p => p.Def == _plant).Count, "decor is not evicted while there is room");
            // Bàn 4 mặc định (6,5) trống nên lấy ô mặc định.
            var fourth = Resolve(save, 4).Find(p => p.Def == _table && p.Index == 3);
            Assert.AreEqual((6, 5), (fourth.Col, fourth.Row));
        }

        [Test]
        public void Resolve_TableCountAbove8_CapsAtDefaultSlots() =>
            Assert.AreEqual(8, Resolve(tables: 12).FindAll(p => p.Def == _table).Count);

        [Test]
        public void Resolve_NoRoomForFunctional_StoresOneDecorAndRetries()
        {
            // Sàn kín chậu cây (96 ô dùng được): mọi món chức năng đều phải giành chỗ bằng cách cất bớt chậu đặt sau cùng.
            var save = new PlayerSave();
            Own(save, "plant", 96);
            var n = 0;
            for (var row = 0; row < FurnitureLayout.Size; row++)
                for (var col = 0; col < FurnitureLayout.Size; col++)
                    if (FurnitureLayout.CanPlace(new List<PlacedFurniture>(), _config, _plant, col, row, 0)) Place(save, "plant", n++, col, row);
            Assert.AreEqual(96, n);

            var layout = Resolve(save, 3);

            Assert.AreEqual(1, layout.FindAll(p => p.Def == _kitchen).Count);
            Assert.AreEqual(1, layout.FindAll(p => p.Def == _cashier).Count);
            Assert.AreEqual(3, layout.FindAll(p => p.Def == _table).Count);
            Assert.Less(layout.FindAll(p => p.Def == _plant).Count, 96, "some plants went to storage");
            for (var i = 0; i < layout.Count; i++)
                Assert.IsTrue(FurnitureLayout.CanPlace(layout, _config, layout[i].Def, layout[i].Col, layout[i].Row, layout[i].Rotation, i), $"piece {i} overlaps");
            Assert.AreEqual((0, 0), (layout.Find(p => p.Def == _plant).Col, layout.Find(p => p.Def == _plant).Row), "the earliest plants stay");
        }

        [Test]
        public void FirstFreeNear_CenterIsPreferred()
        {
            Assert.IsTrue(FurnitureLayout.TryFirstFreeNear(new List<PlacedFurniture>(), _config, _plant, 0, out var cell));
            Assert.AreEqual(new Vector2Int(4, 4), cell, "ô gần tâm sàn nhất, hoà thì hàng nhỏ rồi cột nhỏ");
        }

        [Test]
        public void FirstFreeNear_NoRoom_ReturnsFalse()
        {
            var layout = new List<PlacedFurniture>();
            for (var row = 0; row < FurnitureLayout.Size; row++)
                for (var col = 0; col < FurnitureLayout.Size; col++)
                    if (FurnitureLayout.CanPlace(layout, _config, _plant, col, row, 0)) layout.Add(new PlacedFurniture(_plant, 0, col, row, 0));

            Assert.AreEqual(96, layout.Count, "100 ô trừ 4 ô sảnh cửa");
            Assert.IsFalse(FurnitureLayout.TryFirstFreeNear(layout, _config, _plant, 0, out _));
        }

        [Test]
        public void DecorPoints_SumsOwnedPlacedDecor_CappedAtDecorMax()
        {
            var save = new PlayerSave();
            Own(save, "plant", 5);
            Own(save, "shelf", 5);
            Assert.AreEqual(0, FurnitureLayout.DecorPoints(save, _config));

            for (var i = 0; i < 3; i++) Place(save, "plant", i, 5, i);
            Assert.AreEqual(9, FurnitureLayout.DecorPoints(save, _config));

            Place(save, "shelf", 0, 4, 6);
            Place(save, "shelf", 1, 4, 7);
            Place(save, "shelf", 2, 6, 6);
            Assert.AreEqual(20, FurnitureLayout.DecorPoints(save, _config), "9 + 15 = 24 → trần 20");
        }
    }
}
