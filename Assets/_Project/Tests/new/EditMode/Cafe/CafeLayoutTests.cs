using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Bố cục và luật đặt đồ của quán mới (spec Quán 3.6).
    public class CafeLayoutTests
    {
        private FurnitureDefinition _plant;
        private FurnitureDefinition _tree;
        private FurnitureCatalog _catalog;
        private BuildingDefinition _pond;
        private HomeState _home;

        [SetUp]
        public void SetUp()
        {
            _plant = RestaurantTestData.Furniture("plant", FurnitureKind.Decor, 1, 1);
            _tree = RestaurantTestData.Furniture("tree", FurnitureKind.Decor, 1, 1);
            TestData.Edit(_tree, so => so.FindProperty("_place").enumValueIndex = (int)FurniturePlace.Yard);
            _catalog = RestaurantTestData.FurnitureCatalog(_plant, _tree);
            _pond = ScriptableObject.CreateInstance<BuildingDefinition>();
            TestData.Edit(_pond, so =>
            {
                so.FindProperty("_id").stringValue = "pond";
                so.FindProperty("_defaultCell").vector2IntValue = new Vector2Int(15, 9);
            });
            _home = new HomeState();
        }

        private bool Free(CafeArea area, int x, int y, int w = 1, int h = 1) =>
            CafeLayout.CanPlace(_home, area, new RectInt(x, y, w, h), -1, _catalog);

        [Test]
        public void FixedFurniture_CannotBeCovered()
        {
            Assert.IsFalse(Free(CafeArea.Floor1, 1, 6), "quầy đầu");
            Assert.IsFalse(Free(CafeArea.Floor1, 1, 9), "quầy cuối");
            Assert.IsFalse(Free(CafeArea.Floor1, 0, 7), "mèo thu ngân");
            Assert.AreEqual(12, CafeLayout.Tables.Count);
            foreach (var table in CafeLayout.Tables)
            {
                Assert.IsFalse(Free(CafeArea.Floor1, table.x, table.y), $"bàn {table}");
                Assert.IsFalse(Free(CafeArea.Floor1, table.x + 1, table.y), $"ghế trước {table}");
            }

            Assert.IsTrue(Free(CafeArea.Floor1, 7, 7), "giữa quán còn trống");
            Assert.IsTrue(Free(CafeArea.Floor2, 5, 2), "tầng 2 không có bàn");
            Assert.IsFalse(Free(CafeArea.Floor1, 15, 15, 2), "ra ngoài sàn");
        }

        [Test]
        public void StairsFoot_ForbiddenOnBothFloors()
        {
            for (var x = 0; x < 3; x++)
            {
                Assert.IsFalse(Free(CafeArea.Floor1, x, 3), $"tầng 1, ô {x}");
                Assert.IsFalse(Free(CafeArea.Floor2, x, 3), $"tầng 2, ô {x}");
            }

            Assert.IsTrue(Free(CafeArea.Floor1, 3, 3));
        }

        [Test]
        public void Door_Forbidden()
        {
            Assert.IsFalse(Free(CafeArea.Floor1, 15, 7));
            Assert.IsFalse(Free(CafeArea.Floor1, 15, 8));
            Assert.IsTrue(Free(CafeArea.Floor1, 15, 9));
        }

        [Test]
        public void Ring3Cells_AroundRestaurant_Forbidden()
        {
            Assert.IsFalse(Free(CafeArea.Yard, 21, 13));
            Assert.IsFalse(Free(CafeArea.Yard, 42, 34));
            Assert.IsTrue(Free(CafeArea.Yard, 20, 13));
            Assert.IsTrue(Free(CafeArea.Yard, 21, 12));
            Assert.IsTrue(Free(CafeArea.Yard, 43, 34));
            Assert.IsTrue(Free(CafeArea.Yard, 42, 35));
        }

        [Test]
        public void GuestLane_Forbidden()
        {
            Assert.IsFalse(Free(CafeArea.Yard, 47, 23));
            Assert.IsFalse(Free(CafeArea.Yard, 43, 24));
            Assert.IsTrue(Free(CafeArea.Yard, 47, 22));
            Assert.IsTrue(Free(CafeArea.Yard, 47, 25));
        }

        [Test]
        public void Building_4x4_InsideYard()
        {
            Assert.IsTrue(Free(CafeArea.Yard, 44, 44, 4, 4));
            Assert.IsFalse(Free(CafeArea.Yard, 45, 44, 4, 4));
            Assert.IsFalse(Free(CafeArea.Yard, -1, 0, 4, 4));
            Assert.IsFalse(Free(CafeArea.Yard, 18, 13, 4, 4), "chạm vành quanh quán");
            Assert.IsTrue(Free(CafeArea.Yard, 17, 13, 4, 4));
        }

        [Test]
        public void Decor_CannotOverlapBuilding()
        {
            _home.Buildings.Add(new BuildingSpot { BuildingId = "pond", Col = 5, Row = 5 });
            var tree = new HomePlacement { DefId = "tree", Area = (int)CafeArea.Yard, Col = 8, Row = 8 };

            Assert.IsFalse(CafeLayout.CanPlaceDecor(_home, tree, _tree, -1, _catalog, 100));
            tree.Col = 9;
            Assert.IsTrue(CafeLayout.CanPlaceDecor(_home, tree, _tree, -1, _catalog, 100));
            _home.Placed.Add(tree);
            Assert.IsFalse(CafeLayout.CanPlaceDecor(_home, tree, _tree, -1, _catalog, 100), "đè cây khác");
            Assert.IsTrue(CafeLayout.CanPlaceDecor(_home, tree, _tree, 0, _catalog, 100), "chính nó đang kéo");
        }

        [Test]
        public void Decor_OnlyInItsOwnPlace()
        {
            var plant = new HomePlacement { DefId = "plant", Area = (int)CafeArea.Yard, Col = 2, Row = 2 };
            Assert.IsFalse(CafeLayout.CanPlaceDecor(_home, plant, _plant, -1, _catalog, 100), "đồ trong nhà ra sân");
            var tree = new HomePlacement { DefId = "tree", Area = (int)CafeArea.Floor1, Col = 7, Row = 7 };
            Assert.IsFalse(CafeLayout.CanPlaceDecor(_home, tree, _tree, -1, _catalog, 100), "cây sân vào nhà");
            plant.Area = (int)CafeArea.Floor2;
            plant.Col = 7;
            Assert.IsTrue(CafeLayout.CanPlaceDecor(_home, plant, _plant, -1, _catalog, 100));
        }

        [Test]
        public void YardDecor_Limit100()
        {
            for (var i = 0; i < 100; i++) _home.Placed.Add(new HomePlacement { DefId = "tree", Area = (int)CafeArea.Yard, Col = i % 20, Row = i / 20 });
            var next = new HomePlacement { DefId = "tree", Area = (int)CafeArea.Yard, Col = 0, Row = 10 };

            Assert.IsFalse(CafeLayout.CanPlaceDecor(_home, next, _tree, -1, _catalog, 100));
            Assert.IsTrue(CafeLayout.CanPlaceDecor(_home, next, _tree, 0, _catalog, 100), "dời món đã có thì được");
            _home.Placed.RemoveAt(0);
            Assert.IsTrue(CafeLayout.CanPlaceDecor(_home, next, _tree, -1, _catalog, 100));
        }

        [Test]
        public void Storage_CountsPlacedInAllAreas()
        {
            var owned = new FurnitureState();
            owned.Owned.Add(new FurnitureOwned { DefId = "plant", Count = 3 });
            _home.Placed.Add(new HomePlacement { DefId = "plant", Area = (int)CafeArea.Floor1, Col = 7, Row = 7 });
            _home.Placed.Add(new HomePlacement { DefId = "plant", Area = (int)CafeArea.Floor2, Col = 7, Row = 7 });

            Assert.AreEqual(1, CafeLayout.InStorage(owned, _home, "plant"));
            Assert.AreEqual(0, CafeLayout.InStorage(owned, _home, "tree"));
        }

        [Test]
        public void MissingSpot_UsesDefaultCell()
        {
            Assert.AreEqual(new Vector2Int(15, 9), CafeLayout.SpotOf(_home, _pond, _catalog));
            _home.Buildings.Add(new BuildingSpot { BuildingId = "pond", Col = 2, Row = 3 });
            Assert.AreEqual(new Vector2Int(2, 3), CafeLayout.SpotOf(_home, _pond, _catalog));
        }

        [Test]
        public void DefaultSpot_Occupied_FindsNearest()
        {
            _home.Placed.Add(new HomePlacement { DefId = "tree", Area = (int)CafeArea.Yard, Col = 15, Row = 12 });

            var spot = CafeLayout.SpotOf(_home, _pond, _catalog);

            Assert.AreEqual(1, (spot - _pond.DefaultCell).sqrMagnitude, "lệch đúng 1 ô");
            Assert.IsTrue(Free(CafeArea.Yard, spot.x, spot.y, 4, 4));
        }

        [Test]
        public void OldFurniture10x10_AllBackInStorage()
        {
            var save = new PlayerSave();
            save.Furniture.Owned.Add(new FurnitureOwned { DefId = "plant", Count = 2 });
            save.Furniture.Placed.Add(new FurniturePlacement { DefId = "plant", Col = 1, Row = 1 });
            var loaded = JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(save));

            Assert.AreEqual(0, loaded.Home.Placed.Count);
            Assert.AreEqual(2, CafeLayout.InStorage(loaded.Furniture, loaded.Home, "plant"));
        }

        [Test]
        public void FillBlocked_FurnitureAndTables_DoorOpen()
        {
            _home.Placed.Add(new HomePlacement { DefId = "plant", Area = (int)CafeArea.Floor1, Col = 7, Row = 7 });
            _home.Placed.Add(new HomePlacement { DefId = "plant", Area = (int)CafeArea.Floor2, Col = 8, Row = 8 });
            var blocked = new bool[CafeLayout.FloorSize * CafeLayout.FloorSize];

            CafeLayout.FillBlocked(_home, _catalog, blocked);

            Assert.IsTrue(blocked[7 * 16 + 7], "chậu cây");
            Assert.IsFalse(blocked[8 * 16 + 8], "đồ tầng 2 không chặn tầng 1");
            Assert.IsTrue(blocked[2 * 16 + 5], "bàn");
            Assert.IsTrue(blocked[6 * 16 + 1], "quầy");
            Assert.IsFalse(blocked[7 * 16 + 15], "cửa");
            Assert.IsFalse(blocked[7 * 16 + 2], "trước quầy");
        }
    }
}
