using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Rules;
using NUnit.Framework;
using static BunDauPeo.Tests.CafeTestData;

namespace BunDauPeo.Tests
{
    // Thực đơn và cá được giá suy từ số ngày (spec Quán 3.2, 3.4).
    public class MenuRulesTests
    {
        private static readonly long Today = MissionRules.DayIndex(At(0, 12, 0));

        private static CafeData Menu(int commons, int trends)
        {
            var cafe = Data().Cafe;
            cafe.Dishes.Clear();
            for (var i = 0; i < commons; i++) cafe.Dishes.Add(new DishData { Id = "c" + i });
            for (var i = 0; i < trends; i++) cafe.Dishes.Add(new DishData { Id = "t" + i, Trend = true });
            return cafe;
        }

        private static void AssertMenu(CafeData cafe, int days, string label)
        {
            var seen = new HashSet<string>();
            string last = null;
            for (var day = Today; day < Today + days; day++)
            {
                var hot = MenuRules.HotDishes(cafe, day);
                Assert.AreEqual(3, hot.Distinct().Count(), label + " day " + day);
                Assert.AreEqual(new[] { false, false, true }, hot.Select(id => cafe.Dishes.Find(d => d.Id == id).Trend).ToArray(), label + ": trend last");
                Assert.AreNotEqual(last, hot[2], label + " day " + day + ": the trend repeats");
                last = hot[2];
                seen.UnionWith(hot);
            }

            Assert.AreEqual(cafe.Dishes.Count, seen.Count, label + ": every dish gets its day");
        }

        [Test]
        public void Hot_TwoCommonsOneTrend_30Days() => AssertMenu(Data().Cafe, 30, "spec");

        [Test]
        public void Trend_NeverSameTwoDaysInARow_30Days()
        {
            for (var trends = 2; trends <= 6; trends++) AssertMenu(Menu(3, trends), 30, trends + " trends");
        }

        [Test]
        public void Hot_WorksWithOtherCounts()
        {
            AssertMenu(Menu(5, 4), 60, "5 + 4");
            AssertMenu(Menu(2, 2), 60, "2 + 2");
            Assert.AreEqual(new[] { "c0" }, MenuRules.HotDishes(Menu(1, 0), Today).ToArray(), "too few dishes: no repeat, no crash");
            Assert.AreEqual("t0", MenuRules.HotDishes(Menu(2, 1), Today)[2]);
            Assert.IsEmpty(MenuRules.HotDishes(new CafeData { HotCommons = 2, HotTrends = 1 }, Today));
        }

        [Test]
        public void Hot_SameForSameDay()
        {
            var cafe = Data().Cafe;
            CollectionAssert.AreEqual(MenuRules.HotDishes(cafe, MissionRules.DayIndex(At(3, 0, 0))), MenuRules.HotDishes(cafe, MissionRules.DayIndex(At(3, 23, 59))));
            CollectionAssert.AreNotEqual(MenuRules.HotDishes(cafe, MissionRules.DayIndex(At(3, 23, 59))), MenuRules.HotDishes(cafe, MissionRules.DayIndex(At(4, 0, 0))));
        }

        [Test]
        public void HotFish_ChangesDaily_NeverLegendary()
        {
            var cafe = Data().Cafe;
            var seen = new HashSet<string>();
            string last = null;
            for (var day = Today; day < Today + 30; day++)
            {
                var fish = MenuRules.HotFish(cafe, day);
                Assert.AreNotEqual(last, fish, "day " + day);
                last = fish;
                seen.Add(fish);
            }

            CollectionAssert.AreEquivalent(new[] { Silver, Perch, Koi, Puffer }, seen);
            Assert.AreEqual("", MenuRules.HotFish(new CafeData(), Today));
        }
    }
}
