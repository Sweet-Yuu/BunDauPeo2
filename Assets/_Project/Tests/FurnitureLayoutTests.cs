using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Bàn 2×1, bếp 3×1, thu ngân 2×1, chậu 1×1, kệ 2×1; bố cục mặc định, lối vào, phòng bếp 3×6 ngoài sàn (cột âm) và sân chữ L theo spec Thiết kế lại quán 5.6.1.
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
            Assert.IsTrue(FurnitureLayout.CanPlace(new List<PlacedFurniture>(), _config, _shelf, 6, 6, 0));

        [TestCase(-1, 0, 0)] // kệ không vào phòng bếp
        [TestCase(0, -1, 0)]
        [TestCase(12, 0, 0)] // ngoài sân phải
        [TestCase(0, 12, 0)] // ngoài sân dưới
        [TestCase(11, 0, 0)] // kệ 2×1 tràn cột 12
        [TestCase(0, 11, 1)] // xoay 90° thành 1×2 tràn hàng 12
        [TestCase(-4, 8, 0)] // cột âm dưới phòng bếp không thuộc vùng nào
        public void CanPlace_OutsideFloor_False(int col, int row, int rotation) =>
            Assert.IsFalse(FurnitureLayout.CanPlace(new List<PlacedFurniture>(), _config, _shelf, col, row, rotation));

        // Mọi ô (c, r) của hộp bao quán (phòng bếp + sàn + sân).
        private static IEnumerable<Vector2Int> AllCells()
        {
            for (var row = 0; row < FurnitureLayout.Size + FurnitureLayout.YardDepth; row++)
                for (var col = -FurnitureLayout.KitchenCols; col < FurnitureLayout.Size + FurnitureLayout.YardDepth; col++)
                    yield return new Vector2Int(col, row);
        }

        [Test]
        public void Size_IsTen_PlantFitsIn138Cells()
        {
            Assert.AreEqual(10, FurnitureLayout.Size);
            var usable = 0;
            foreach (var cell in AllCells())
                if (FurnitureLayout.CanPlace(new List<PlacedFurniture>(), _config, _plant, cell.x, cell.y, 0)) usable++;
            Assert.AreEqual(138, usable, "sàn 100 − 6 lối vào + sân chữ L 24 + 20; phòng bếp không nhận chậu");
        }

        [Test]
        public void ZoneOf_ClassifiesEveryRegion()
        {
            const int n = 10, d = 2;
            Assert.AreEqual(Zone.Main, FurnitureLayout.ZoneOf(0, 0, n, d));
            Assert.AreEqual(Zone.Main, FurnitureLayout.ZoneOf(9, 9, n, d));
            Assert.AreEqual(Zone.Kitchen, FurnitureLayout.ZoneOf(-3, 0, n, d));
            Assert.AreEqual(Zone.Kitchen, FurnitureLayout.ZoneOf(-1, 5, n, d));
            Assert.AreEqual(Zone.None, FurnitureLayout.ZoneOf(-1, 6, n, d), "dưới phòng bếp");
            Assert.AreEqual(Zone.None, FurnitureLayout.ZoneOf(-4, 0, n, d), "ngoài tường trái bếp");
            Assert.AreEqual(Zone.YardBottom, FurnitureLayout.ZoneOf(0, 10, n, d));
            Assert.AreEqual(Zone.YardBottom, FurnitureLayout.ZoneOf(11, 11, n, d), "góc chữ L thuộc dải dưới");
            Assert.AreEqual(Zone.YardRight, FurnitureLayout.ZoneOf(10, 0, n, d));
            Assert.AreEqual(Zone.YardRight, FurnitureLayout.ZoneOf(11, 9, n, d));
            Assert.AreEqual(Zone.None, FurnitureLayout.ZoneOf(12, 0, n, d));
            Assert.AreEqual(Zone.None, FurnitureLayout.ZoneOf(0, 12, n, d));
            Assert.AreEqual(Zone.Entrance, FurnitureLayout.ZoneOf(3, 0, n, d));
            Assert.AreEqual(Zone.Entrance, FurnitureLayout.ZoneOf(4, 1, n, d));
            Assert.AreEqual(Zone.Entrance, FurnitureLayout.ZoneOf(0, 2, n, d), "trước cửa bếp (phía sàn chính)");
            Assert.AreEqual(Zone.Entrance, FurnitureLayout.ZoneOf(0, 3, n, d));
            Assert.AreEqual(Zone.Main, FurnitureLayout.ZoneOf(0, 4, n, d));
        }

        // Bất biến tăng trưởng: ô đặt được bàn/trang trí ở cấp L vẫn đặt được ở cấp L+1 (N, D chỉ tăng).
        [Test]
        public void Growth_PlaceableCellsNeverBecomeInvalid_Levels1To40()
        {
            bool Open(Zone z) => z == Zone.Main || z == Zone.YardBottom || z == Zone.YardRight;
            for (var level = 1; level < 40; level++)
            {
                int n = FurnitureLayout.MainSizeForLevel(level), d = FurnitureLayout.YardDepthForLevel(level), rows = FurnitureLayout.MainRowsForLevel(level);
                int n2 = FurnitureLayout.MainSizeForLevel(level + 1), d2 = FurnitureLayout.YardDepthForLevel(level + 1), rows2 = FurnitureLayout.MainRowsForLevel(level + 1);
                Assert.GreaterOrEqual(n2, n, $"cols at {level}");
                Assert.GreaterOrEqual(rows2, rows, $"rows at {level}");
                Assert.GreaterOrEqual(d2, d, $"D at {level}");
                for (var r = 0; r < rows + d; r++)
                    for (var c = -FurnitureLayout.KitchenCols; c < n + d; c++)
                        if (Open(FurnitureLayout.ZoneOf(c, r, n, d, rows)))
                            Assert.IsTrue(Open(FurnitureLayout.ZoneOf(c, r, n2, d2, rows2)), $"({c},{r}) valid at Lv{level} but not at Lv{level + 1}");
            }
        }

        [Test]
        public void LevelFormulas_MatchTheApprovedScale()
        {
            Assert.AreEqual((8, 2), (FurnitureLayout.MainSizeForLevel(1), FurnitureLayout.YardDepthForLevel(1)));
            Assert.AreEqual((10, 3), (FurnitureLayout.MainSizeForLevel(10), FurnitureLayout.YardDepthForLevel(10)));
            Assert.AreEqual((15, 6), (FurnitureLayout.MainSizeForLevel(40), FurnitureLayout.YardDepthForLevel(40)));
        }

        // Sàn 15×10 từ Lv15 (user chốt 2026-12-10, D-020): dưới Lv15 vẫn vuông; tới Lv20 và hơn không mở thêm.
        [TestCase(1, 8, 8)]
        [TestCase(10, 10, 10)]
        [TestCase(14, 10, 10)]
        [TestCase(15, 15, 10)]
        [TestCase(20, 15, 10)]
        [TestCase(40, 15, 10)]
        public void FloorForLevel_Is15x10FromLevel15(int level, int cols, int rows) =>
            Assert.AreEqual((cols, rows), (FurnitureLayout.MainSizeForLevel(level), FurnitureLayout.MainRowsForLevel(level)));

        [Test]
        public void ZoneOf_RectangularFloor_RowsAndColsAreIndependent()
        {
            Assert.AreEqual(Zone.Main, FurnitureLayout.ZoneOf(14, 9, 15, 3, 10));
            Assert.AreEqual(Zone.YardBottom, FurnitureLayout.ZoneOf(14, 10, 15, 3, 10), "row 10 is yard when rows = 10");
            Assert.AreEqual(Zone.YardRight, FurnitureLayout.ZoneOf(15, 9, 15, 3, 10));
            Assert.AreEqual(Zone.YardBottom, FurnitureLayout.ZoneOf(17, 12, 15, 3, 10), "bottom-right corner");
            Assert.AreEqual(Zone.None, FurnitureLayout.ZoneOf(14, 13, 15, 3, 10), "below the yard");
            Assert.AreEqual(Zone.Main, FurnitureLayout.ZoneOf(9, 9, 10, 3), "rows default to n");
        }

        // Đồ đặt ở sân phải Lv14 (c ∈ [10,13)) thành sàn chính ở Lv15: vẫn hợp lệ, không văng về kho.
        [Test]
        public void Resolve_FurniturePlacedInOldRightYard_StaysAfterLevel15()
        {
            var catalog = RestaurantTestData.Config().Furniture;
            Assert.IsTrue(FurnitureLayout.CanPlace(new List<PlacedFurniture>(), RestaurantTestData.Config(), catalog.OfKind(FurnitureKind.Table), 11, 4, 0, -1, 15, 3, 10));
            Assert.IsFalse(FurnitureLayout.CanPlace(new List<PlacedFurniture>(), RestaurantTestData.Config(), catalog.OfKind(FurnitureKind.Cashier), 11, 4, 0, -1, 10, 3, 10), "cashier is not allowed in the Lv14 yard");
            Assert.IsTrue(FurnitureLayout.CanPlace(new List<PlacedFurniture>(), RestaurantTestData.Config(), catalog.OfKind(FurnitureKind.Cashier), 11, 4, 0, -1, 15, 3, 10), "…but is on the Lv15 floor");
        }

        [TestCase(8, 8, 0)]
        [TestCase(8, 9, 0)]
        [TestCase(8, 0, 0)]
        [TestCase(0, 9, 0)]
        [TestCase(8, 8, 1)]
        [TestCase(10, 0, 0)] // sân phải
        [TestCase(10, 10, 0)] // sân dưới, qua góc chữ L
        [TestCase(0, 10, 1)]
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
            var layout = new List<PlacedFurniture> { new(_shelf, 0, 6, 6, 0) };
            Assert.IsFalse(FurnitureLayout.CanPlace(layout, _config, _plant, 7, 6, 0));
        }

        [Test]
        public void CanPlace_ExactlyAdjacent_True()
        {
            var layout = new List<PlacedFurniture> { new(_shelf, 0, 6, 6, 0) };
            Assert.IsTrue(FurnitureLayout.CanPlace(layout, _config, _plant, 8, 6, 0));
            Assert.IsTrue(FurnitureLayout.CanPlace(layout, _config, _plant, 6, 7, 0));
        }

        // Lối vào: hai ô sau cổng + hai ô kế + hai ô trước cửa bếp phía sàn chính (RestaurantConfig.DoorLobby mặc định).
        [TestCase(3, 0)]
        [TestCase(4, 0)]
        [TestCase(3, 1)]
        [TestCase(4, 1)]
        [TestCase(0, 2)]
        [TestCase(0, 3)]
        public void CanPlace_InEntrance_False(int col, int row) =>
            Assert.IsFalse(FurnitureLayout.CanPlace(new List<PlacedFurniture>(), _config, _plant, col, row, 0));

        // Phòng bếp c ∈ [−3, 0), r ∈ [0, 6) chỉ nhận bếp (Q-W); bàn, đồ trang trí không vào; bếp không ra ngoài.
        [TestCase(-3, 0)]
        [TestCase(-1, 5)]
        [TestCase(-2, 3)]
        public void CanPlace_PlantInKitchenRoom_False(int col, int row) =>
            Assert.IsFalse(FurnitureLayout.CanPlace(new List<PlacedFurniture>(), _config, _plant, col, row, 0));

        [Test]
        public void CanPlace_TableAcrossTheKitchenWall_False() =>
            Assert.IsFalse(FurnitureLayout.CanPlace(new List<PlacedFurniture>(), _config, _table, -1, 4, 0), "bàn 2×1 ở (−1,4) lấn ô (−1,4) của phòng bếp");

        [Test]
        public void CanPlace_KitchenOnlyInsideItsRoom()
        {
            var empty = new List<PlacedFurniture>();
            Assert.IsTrue(FurnitureLayout.CanPlace(empty, _config, _kitchen, -3, 1, 1), "dọc tường trái, trong phòng");
            Assert.IsTrue(FurnitureLayout.CanPlace(empty, _config, _kitchen, -3, 5, 0), "nằm ngang sát tường dưới, trong phòng");
            Assert.IsFalse(FurnitureLayout.CanPlace(empty, _config, _kitchen, 5, 5, 0), "bếp ngoài phòng bếp");
            Assert.IsFalse(FurnitureLayout.CanPlace(empty, _config, _kitchen, -2, 4, 1), "dấu chân 1×3 chui qua tường dưới (r = 6)");
            Assert.IsFalse(FurnitureLayout.CanPlace(empty, _config, _kitchen, -1, 0, 0), "một nửa ra sàn chính");
            Assert.IsFalse(FurnitureLayout.CanPlace(empty, _config, _cashier, -3, 0, 0), "thu ngân chỉ ở sàn chính");
        }

        [Test]
        public void CanPlace_IgnoreIndex_DoesNotCollideWithItself()
        {
            var layout = new List<PlacedFurniture> { new(_shelf, 0, 6, 6, 0) };
            Assert.IsFalse(FurnitureLayout.CanPlace(layout, _config, _shelf, 6, 6, 0));
            Assert.IsTrue(FurnitureLayout.CanPlace(layout, _config, _shelf, 6, 6, 0, ignore: 0));
        }

        [Test]
        public void TryRotate_Valid_Rotates()
        {
            var layout = new List<PlacedFurniture> { new(_shelf, 0, 6, 6, 0) };
            Assert.IsTrue(FurnitureLayout.TryRotate(layout, _config, 0));
            Assert.AreEqual(1, layout[0].Rotation);
            Assert.IsTrue(FurnitureLayout.TryRotate(layout, _config, 0));
            Assert.AreEqual(0, layout[0].Rotation);
        }

        [Test]
        public void TryRotate_Invalid_KeepsPlacement()
        {
            // Kệ ở hàng cuối của sân: xoay thành 1×2 sẽ tràn sàn; ở cạnh chậu cây: xoay chồng chậu.
            var edge = new List<PlacedFurniture> { new(_shelf, 0, 3, FurnitureLayout.Size + FurnitureLayout.YardDepth - 1, 0) };
            Assert.IsFalse(FurnitureLayout.TryRotate(edge, _config, 0));
            Assert.AreEqual(0, edge[0].Rotation);

            var blocked = new List<PlacedFurniture> { new(_shelf, 0, 6, 6, 0), new(_plant, 0, 6, 7, 0) };
            Assert.IsFalse(FurnitureLayout.TryRotate(blocked, _config, 0));
            Assert.AreEqual(0, blocked[0].Rotation);
        }

        [Test]
        public void DefaultLayout_PlacesKitchenCashierAndEightTables_NoOverlap()
        {
            var layout = Resolve(tables: 8);

            Assert.AreEqual(10, layout.Count);
            var kitchen = layout.Find(p => p.Def == _kitchen);
            Assert.AreEqual((-3, 1, 1), (kitchen.Col, kitchen.Row, kitchen.Rotation), "dọc tường trái trong phòng bếp ngoài sàn");
            var cashier = layout.Find(p => p.Def == _cashier);
            Assert.AreEqual((5, 0, 0), (cashier.Col, cashier.Row, cashier.Rotation), "sát tường sau bên phải cổng");
            var expected = new[] { (4, 3), (6, 3), (4, 5), (6, 5), (3, 6), (6, 6), (3, 7), (6, 7) };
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
                    Assert.IsTrue(cell.x >= -FurnitureLayout.KitchenCols && cell.x <= FurnitureLayout.Size + FurnitureLayout.YardDepth && cell.y >= 0 && cell.y <= FurnitureLayout.Size + FurnitureLayout.YardDepth, $"{piece.Def.Id} spot {spot} → {cell} outside the restaurant");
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
            Place(save, "kitchen", 0, -3, 2, 1);

            var kitchen = Resolve(save).Find(p => p.Def == _kitchen);

            Assert.AreEqual((-3, 2, 1), (kitchen.Col, kitchen.Row, kitchen.Rotation));
        }

        [TestCase(12, 12)] // ngoài quán
        [TestCase(5, 5)] // ngoài phòng bếp
        [TestCase(0, 1)] // save cũ (Phiên 2c): bếp nằm trong sàn
        public void Resolve_InvalidKitchenPlacement_FallsBackToDefault(int col, int row)
        {
            var save = new PlayerSave();
            Place(save, "kitchen", 0, col, row);
            var kitchen = Resolve(save).Find(p => p.Def == _kitchen);
            Assert.AreEqual((-3, 1, 1), (kitchen.Col, kitchen.Row, kitchen.Rotation), "ô mặc định trong phòng bếp");
        }

        [TestCase(-2, 3)] // trong phòng bếp
        [TestCase(3, 0)] // trong lối vào
        public void Resolve_TableInKitchenOrEntrance_FallsBackToDefault(int col, int row)
        {
            var save = new PlayerSave();
            Place(save, "table", 0, col, row);
            var table = Resolve(save).Find(p => p.Def == _table && p.Index == 0);
            Assert.AreEqual((4, 3), (table.Col, table.Row));
        }

        [Test]
        public void Resolve_InvalidDecor_GoesToStorage()
        {
            var save = new PlayerSave();
            Own(save, "plant", 2);
            Place(save, "table", 0, 4, 3);
            Place(save, "plant", 0, 4, 3); // chồng bàn 1 (4,3)
            Place(save, "plant", 1, 8, 8); // hợp lệ

            var layout = Resolve(save);

            var plants = layout.FindAll(p => p.Def == _plant);
            Assert.AreEqual(1, plants.Count);
            Assert.AreEqual((8, 8), (plants[0].Col, plants[0].Row));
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
            Place(save, "plant", 0, 8, 8);
            Place(save, "plant", 1, 8, 9);

            var plants = Resolve(save).FindAll(p => p.Def == _plant);

            Assert.AreEqual(1, plants.Count);
            Assert.AreEqual((8, 8), (plants[0].Col, plants[0].Row));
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
            // Quán kín chậu cây (138 ô dùng được): mọi món chức năng đều phải giành chỗ bằng cách cất bớt chậu đặt sau cùng.
            var save = new PlayerSave();
            Own(save, "plant", 138);
            var n = 0;
            foreach (var cell in AllCells())
                if (FurnitureLayout.CanPlace(new List<PlacedFurniture>(), _config, _plant, cell.x, cell.y, 0)) Place(save, "plant", n++, cell.x, cell.y);
            Assert.AreEqual(138, n);

            var layout = Resolve(save, 3);

            Assert.AreEqual(1, layout.FindAll(p => p.Def == _kitchen).Count);
            Assert.AreEqual(1, layout.FindAll(p => p.Def == _cashier).Count);
            Assert.AreEqual(3, layout.FindAll(p => p.Def == _table).Count);
            Assert.Less(layout.FindAll(p => p.Def == _plant).Count, 138, "some plants went to storage");
            for (var i = 0; i < layout.Count; i++)
                Assert.IsTrue(FurnitureLayout.CanPlace(layout, _config, layout[i].Def, layout[i].Col, layout[i].Row, layout[i].Rotation, i), $"piece {i} overlaps");
            Assert.AreEqual((0, 0), (layout.Find(p => p.Def == _plant).Col, layout.Find(p => p.Def == _plant).Row), "the earliest plants stay (first usable cell scanning rows)");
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
            foreach (var cell in AllCells())
                if (FurnitureLayout.CanPlace(layout, _config, _plant, cell.x, cell.y, 0)) layout.Add(new PlacedFurniture(_plant, 0, cell.x, cell.y, 0));

            Assert.AreEqual(138, layout.Count, "sàn 94 ô + sân 44 ô");
            Assert.IsFalse(FurnitureLayout.TryFirstFreeNear(layout, _config, _plant, 0, out _));
        }

        [Test]
        public void PlacedPoints_SumsOwnedPlacedDecor_OnlyForTheAskedCategory()
        {
            var save = new PlayerSave();
            Own(save, "plant", 5);
            Own(save, "shelf", 5);
            Assert.AreEqual(0, FurnitureLayout.PlacedPoints(save, _config, QualityCategory.Decor));

            for (var i = 0; i < 3; i++) Place(save, "plant", i, 5, i);
            Assert.AreEqual(9, FurnitureLayout.PlacedPoints(save, _config, QualityCategory.Decor));
            Assert.AreEqual(0, FurnitureLayout.PlacedPoints(save, _config, QualityCategory.Safety), "decor does not count for Safety");

            Place(save, "shelf", 0, 4, 6);
            Place(save, "shelf", 1, 4, 7);
            Place(save, "shelf", 2, 6, 6);
            Assert.AreEqual(24, FurnitureLayout.PlacedPoints(save, _config, QualityCategory.Decor), "9 + 15 = 24, dưới trần 100");
        }
    }
}
