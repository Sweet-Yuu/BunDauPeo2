using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Phần tính của màn quán mới (Task 7): camera, thứ tự đè, điều kiện nâng, đồng hồ, số phần nấu.
    public class CafeScreenLogicTests
    {
        private Language _language;

        [SetUp]
        public void SetUp()
        {
            _language = GameLanguage.Current;
            GameLanguage.Current = Language.Vi;
        }

        [TearDown]
        public void TearDown() => GameLanguage.Current = _language;

        private static Rect View(Vector2 center, float size, float aspect) =>
            new(center.x - size * aspect, center.y - size, size * aspect * 2f, size * 2f);

        [Test]
        public void Camera_MaxSize_ShowsWholeFloor()
        {
            foreach (var aspect in new[] { 16f / 9f, 20f / 9f, 1.6f, 4f / 3f })
            {
                var size = CafeCamera.MaxSizeFor(aspect);
                var view = View(CafeCamera.ClampToYard(CafeCamera.Home, size, aspect), size, aspect);
                // Thanh dưới 120 px và thanh trên 110 px của khung 1080.
                view = Rect.MinMaxRect(view.xMin, view.yMin + size * 2f * 120f / 1080f, view.xMax, view.yMax - size * 2f * 110f / 1080f);
                var o = CafeLayout.FloorOrigin;
                const int n = CafeLayout.FloorSize;
                foreach (var corner in new[] { CafeLayout.ToWorld(o.x, o.y), CafeLayout.ToWorld(o.x + n, o.y), CafeLayout.ToWorld(o.x, o.y + n), CafeLayout.ToWorld(o.x + n, o.y + n) })
                    Assert.IsTrue(view.Contains(corner), $"{aspect:0.00}: floor corner {corner} outside {view}");
                Assert.IsTrue(view.Contains(CafeLayout.ToWorld(o.x, o.y) + Vector2.up * 1.5f), $"{aspect:0.00}: top of the walls");
            }
        }

        [Test]
        public void Camera_ClampsAtYardEdge()
        {
            const float size = 5f, aspect = 16f / 9f;
            var yard = CafeCamera.YardBounds;
            Assert.AreEqual(new Rect(-24, -24, 48, 24), yard);
            foreach (var far in new[] { new Vector2(-999, 999), new Vector2(999, -999) })
            {
                var view = View(CafeCamera.ClampToYard(far, size, aspect), size, aspect);
                Assert.GreaterOrEqual(view.xMin, yard.xMin - 1e-3f);
                Assert.LessOrEqual(view.xMax, yard.xMax + 1e-3f);
                Assert.GreaterOrEqual(view.yMin, yard.yMin - 1e-3f);
                Assert.LessOrEqual(view.yMax, yard.yMax + 1e-3f);
            }

            Assert.AreEqual(CafeCamera.Home, CafeCamera.ClampToYard(CafeCamera.Home, size, aspect), "the home view is not pushed");
            Assert.AreEqual(-12f, CafeCamera.ClampToYard(new Vector2(3, -1), 20f, aspect).y, 1e-3f, "a view taller than the yard sits in the middle");
        }

        [Test]
        public void Sorting_LowerRowInFront()
        {
            // Hàng dưới một bậc luôn thắng, dù ở tận mép phải.
            var upperLeft = CafeLayout.ToWorld(0, 46);
            var lowerRight = CafeLayout.ToWorld(47, 0);
            Assert.Less(lowerRight.y, upperLeft.y);
            Assert.Greater(CafeSorting.OrderOf(lowerRight), CafeSorting.OrderOf(upperLeft));
            Assert.Greater(CafeSorting.OrderOf(CafeLayout.ToWorld(0, 0)), CafeSorting.Ground + 100, "everything with a foot is above the ground");
            Assert.Less(CafeSorting.OrderOf(CafeLayout.ToWorld(48, 48)), 10000, "and under the canvas while capturing");
        }

        [Test]
        public void Sorting_SameRow_LeftInFront()
        {
            var left = CafeLayout.ToWorld(3, 8);
            var right = CafeLayout.ToWorld(8, 3);
            Assert.AreEqual(left.y, right.y);
            Assert.Greater(CafeSorting.OrderOf(left), CafeSorting.OrderOf(right));
        }

        [Test]
        public void Popup_MissingRequirement_ButtonOff_WithReason()
        {
            var next = new BuildingLevelData { PlayerLevel = 9, Coin = 2000, BlueprintId = "bp", BlueprintCount = 1 };
            List<UpgradeNeed> Needs(int level, long blueprints, long coin, bool full) =>
                CafeViewText.Needs(next, level, blueprints, "Bản thiết kế cấp 2", coin, "Kho còn chỗ để thu", full ? "thiếu 5" : "đủ", full);

            Assert.IsTrue(CafeViewText.AllMet(Needs(9, 1, 2000, false)));
            var cases = new[] { (Needs(8, 1, 2000, false), 0, "8/9"), (Needs(9, 0, 2000, false), 1, "0/1"), (Needs(9, 1, 1999, false), 2, "1.999/2.000"), (Needs(9, 1, 2000, true), 3, "thiếu 5") };
            foreach (var (needs, missing, value) in cases)
            {
                Assert.AreEqual(4, needs.Count);
                Assert.IsFalse(CafeViewText.AllMet(needs), value);
                for (var i = 0; i < needs.Count; i++) Assert.AreEqual(i != missing, needs[i].Ok, $"{value}: row {i}");
                Assert.AreEqual(value, needs[missing].Value);
                Assert.IsNotEmpty(needs[missing].Label);
            }

            next.BlueprintCount = 0;
            Assert.AreEqual(3, Needs(9, 0, 2000, false).Count, "no blueprint row when none is needed");
        }

        [Test]
        public void Popup_CountdownText()
        {
            Assert.AreEqual("12:40", CafeViewText.Clock(760));
            Assert.AreEqual("0:01", CafeViewText.Clock(0.2), "rounded up: never 0:00 while it runs");
            Assert.AreEqual("0:00", CafeViewText.Clock(-5));
            Assert.AreEqual(UiText.Format("cafe.clock_h", 1, 52), CafeViewText.Clock(3600 + 52 * 60));
            Assert.AreEqual(UiText.Format("cafe.time_hm", 2, 18), CafeViewText.Duration(2 * 3600 + 18 * 60));
            Assert.AreEqual(UiText.Format("cafe.time_h", 4), CafeViewText.Duration(4 * 3600));
            Assert.AreEqual(UiText.Format("cafe.time_h", 1), CafeViewText.Duration(3599), "59:59 rounds up to an hour, not to 60 minutes");
            Assert.AreEqual(UiText.Format("cafe.time_m", 2), CafeViewText.Duration(61));
            Assert.AreEqual(UiText.Format("cafe.time_s", 59), CafeViewText.Duration(59));
        }

        [Test]
        public void Kitchen_MaxPortions_ByIngredientsAndLevel()
        {
            var dish = new DishData { Ingredients = { new ItemCount("milk", 1), new ItemCount("tea", 2) } };
            var have = new Dictionary<string, long> { ["milk"] = 34, ["tea"] = 22 };
            Assert.AreEqual(10, CafeViewText.MaxPortions(dish, 10, id => have[id]), "kitchen level");
            Assert.AreEqual(11, CafeViewText.MaxPortions(dish, 15, id => have[id]), "tea: 22 / 2");
            have["milk"] = 0;
            Assert.AreEqual(0, CafeViewText.MaxPortions(dish, 10, id => have[id]));
        }
    }
}
