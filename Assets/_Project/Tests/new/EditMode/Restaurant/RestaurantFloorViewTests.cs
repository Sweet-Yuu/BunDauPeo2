using BunDauPeo.Restaurant;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Sàn lớn dần theo cấp (Task 6): ô nào mở, vệt bẩn, robot, hàng rào theo mép.
    public class RestaurantFloorViewTests
    {
        private GameObject _root;

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        private FloorPart Part(string name, FloorPartKind kind, int col, int row)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root.transform, false);
            go.AddComponent<SpriteRenderer>();
            var part = go.AddComponent<FloorPart>();
            part.Kind = kind;
            part.Col = col;
            part.Row = row;
            return part;
        }

        [Test]
        public void CellKind_RectangularFloor_15x10()
        {
            Assert.AreEqual(1, RestaurantFloorView.CellKind(14, 9, 15, 3, 10));
            Assert.AreEqual(2, RestaurantFloorView.CellKind(14, 10, 15, 3, 10), "bottom yard");
            Assert.AreEqual(2, RestaurantFloorView.CellKind(15, 4, 15, 3, 10), "right yard");
            Assert.AreEqual(0, RestaurantFloorView.CellKind(14, 13, 15, 3, 10));
            Assert.AreEqual(1, RestaurantFloorView.CellKind(12, 4, 15, 3, 10), "former right yard is floor from Lv15");
        }

        [Test]
        public void CellKind_FloorGrowsWithN_AndYardIsLShaped()
        {
            Assert.AreEqual(1, RestaurantFloorView.CellKind(7, 7, 8, 2));
            Assert.AreEqual(2, RestaurantFloorView.CellKind(8, 3, 8, 2), "right yard strip");
            Assert.AreEqual(2, RestaurantFloorView.CellKind(3, 9, 8, 2), "bottom yard strip");
            Assert.AreEqual(2, RestaurantFloorView.CellKind(9, 9, 8, 2), "L corner");
            Assert.AreEqual(0, RestaurantFloorView.CellKind(10, 3, 8, 2), "outside the yard");
            Assert.AreEqual(1, RestaurantFloorView.CellKind(8, 3, 10, 2), "level-up turns the strip into floor");
        }

        [Test]
        public void DirtStains_AppearAbove40_60_80()
        {
            Assert.AreEqual(0, RestaurantFloorView.DirtStains(40f));
            Assert.AreEqual(1, RestaurantFloorView.DirtStains(41f));
            Assert.AreEqual(2, RestaurantFloorView.DirtStains(61f));
            Assert.AreEqual(3, RestaurantFloorView.DirtStains(81f));
        }

        [Test]
        public void Apply_ShowsOnlyOpenCells_AndMovesFencePostsWithTheEdge()
        {
            _root = new GameObject("World");
            var inside = Part("in", FloorPartKind.Floor, 7, 7);
            var strip = Part("strip", FloorPartKind.Floor, 8, 3);
            var outside = Part("out", FloorPartKind.Floor, 12, 3);
            var post = Part("post", FloorPartKind.PostRight, 0, 0);
            var view = _root.AddComponent<RestaurantFloorView>();
            FurnitureUiRig.Call(view, "OnEnable");

            view.Apply(8, 2);
            Assert.IsTrue(inside.gameObject.activeSelf);
            Assert.IsTrue(strip.gameObject.activeSelf, "yard cell is shown (as grass)");
            Assert.IsFalse(outside.gameObject.activeSelf);
            var small = post.transform.localPosition;

            view.Apply(12, 2);
            Assert.IsTrue(outside.gameObject.activeSelf, "opened by level-up, no dimming");
            Assert.AreNotEqual(small, post.transform.localPosition, "fence follows the new edge");
        }

        [Test]
        public void Robot_OnlyWhenACleaningItemOfRobotStrengthIsPlaced()
        {
            var broom = RestaurantTestData.Furniture("broom", FurnitureKind.Decor, 1, 1, cleaning: 0.05f);
            var robot = RestaurantTestData.Furniture("robot", FurnitureKind.Decor, 1, 1, cleaning: 0.15f);
            Assert.IsFalse(VacuumRobotView.HasRobot(new[] { new PlacedFurniture(broom, 0, 0, 0, 0) }));
            Assert.IsTrue(VacuumRobotView.HasRobot(new[] { new PlacedFurniture(robot, 0, 0, 0, 0) }));
        }
    }
}
