using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Bất biến nền của AFK (spec 4.2): thu nhập thật không vượt công thức lý thuyết, và không thấp hơn lý thuyết × hệ số AFK cố định. Có hệ số chất lượng (0/50/100) thì cả mô phỏng lẫn lý thuyết dùng cùng hệ số khách đến.
    // Đỏ nghĩa là thuật toán mô phỏng hoặc công thức đã đổi; không đổi seed hay dung sai để xanh.
    public class RestaurantInvariantTests
    {
        private const int Seconds = 7200;
        private const float TickStep = 0.5f;
        private static readonly int[] Seeds = { 1, 2, 3 };

        // Số của spec 3.2: ba món, ba loại khách.
        private static RestaurantConfig Sample(float arrivalInterval = 15f, UpgradeCatalog upgrades = null)
        {
            var config = RestaurantTestData.Config(upgrades);
            RestaurantTestData.SetList(config, "_dishes", RestaurantTestData.Dish(20, 6), RestaurantTestData.Dish(15, 4), RestaurantTestData.Dish(25, 5));
            RestaurantTestData.SetList(config, "_customers",
                RestaurantTestData.Customer(6, 40, 1.0f), RestaurantTestData.Customer(3, 30, 1.5f), RestaurantTestData.Customer(1, 20, 1.2f));
            TestData.Edit(config, so => so.FindProperty("_baseArrivalInterval").floatValue = arrivalInterval);
            return config;
        }

        // perRole người mỗi vai, cùng một chỉ số; hồ sơ cắt theo số ô của save.
        private static RestaurantProfile Staffed(RestaurantConfig config, PlayerSave save, int perRole, int stat)
        {
            var characters = new CharacterDefinition[perRole * 3];
            for (var i = 0; i < characters.Length; i++) characters[i] = RestaurantTestData.Worker($"c{i}", stat, stat, stat);
            var roster = new Roster(save, TestData.Catalog(characters));
            for (var i = 0; i < characters.Length; i++)
            {
                roster.Add(characters[i].Id);
                roster.AddToCast(characters[i].Id);
            }

            return RestaurantProfile.Build(config, save, roster);
        }

        // Chơi thật phải đạt ít nhất phần này của lý thuyết.
        private const double MinRealShare = 0.3;

        private static void AssertRealIncomeWithinBounds(RestaurantConfig config, RestaurantProfile profile, QualityEffect? effect = null)
        {
            var applied = effect ?? QualityEffect.Neutral;
            var theory = IncomeCalculator.Estimate(config, profile, effect).CoinsPerSecond;
            Assert.Greater(theory, 0, "state must have all three roles staffed");

            var sum = 0.0;
            foreach (var seed in Seeds)
            {
                var sim = new RestaurantSimulation(config, new System.Random(seed));
                var coins = 0L;
                sim.CustomerPaid += (_, paid) => coins += paid;
                sim.ArrivalQuality = applied.ArrivalInterval;
                sim.PatienceQuality = applied.Patience;
                sim.CoinBonus = applied.CoinBonus;
                sim.SetProfile(profile);
                for (var t = 0f; t < Seconds; t += TickStep) sim.Tick(TickStep);
                sum += coins / (double)Seconds;
            }

            var real = sum / Seeds.Length;
            // Bonus Coin chỉ có ở chơi thật nên được cộng vào trần.
            Assert.LessOrEqual(real, theory * (1 + applied.CoinBonus) * 1.10, $"real {real:F4}/s must not exceed theory {theory:F4}/s by more than 10% (+bonus)");
            Assert.GreaterOrEqual(real, theory * MinRealShare, $"real {real:F4}/s must be at least theory {theory:F4}/s x {MinRealShare}");
        }

        [Test]
        public void FreshRestaurant_RealIncomeIsWithinTheoryBounds()
        {
            var config = Sample();
            AssertRealIncomeWithinBounds(config, Staffed(config, new PlayerSave(), 1, 30));
        }

        [Test]
        public void FullyStaffedHighStats_RealIncomeIsWithinTheoryBounds()
        {
            var config = Sample();
            AssertRealIncomeWithinBounds(config, Staffed(config, new PlayerSave(), 1, 100));
        }

        [Test]
        public void AfterUpgrades_RealIncomeIsWithinTheoryBounds()
        {
            var catalog = RestaurantTestData.UpgradeCatalog(
                RestaurantTestData.Upgrade("up_tables", UpgradeEffect.Tables, RestaurantTestData.Level(8, 1)),
                RestaurantTestData.Upgrade("up_cook_slots", UpgradeEffect.CookSlots, RestaurantTestData.Level(2, 1)),
                RestaurantTestData.Upgrade("up_serve_slots", UpgradeEffect.ServeSlots, RestaurantTestData.Level(2, 1)),
                RestaurantTestData.Upgrade("up_cashier_slots", UpgradeEffect.CashierSlots, RestaurantTestData.Level(2, 1)),
                RestaurantTestData.Upgrade("up_arrivals", UpgradeEffect.ArrivalInterval, RestaurantTestData.Level(0.59f, 1)),
                RestaurantTestData.Upgrade("up_prices", UpgradeEffect.DishPrice, RestaurantTestData.Level(1.5f, 1)));
            var config = Sample(upgrades: catalog);
            var save = new PlayerSave();
            foreach (var upgrade in catalog.Items) save.Upgrades.Add(new UpgradeLevel { UpgradeId = upgrade.Id, Level = 1 });

            var profile = Staffed(config, save, 2, 50);
            Assert.AreEqual(8, profile.Tables);
            Assert.AreEqual(2, profile.Workers(StationRole.Cook).Count);
            AssertRealIncomeWithinBounds(config, profile);
        }

        [Test]
        public void Overloaded_RealIncomeIsWithinTheoryBounds()
        {
            // Khách đến mỗi 3 giây trên 3 bàn: hàng chờ luôn đầy, một phần khách bỏ về.
            var config = Sample(arrivalInterval: 3f);
            AssertRealIncomeWithinBounds(config, Staffed(config, new PlayerSave(), 1, 30));
        }

        // Ba mức chất lượng của spec 4.3: thu nhập thật vẫn trong khoảng ở 0, 50 và 100.
        [TestCase(0)]
        [TestCase(50)]
        [TestCase(100)]
        public void QualityScores_RealIncomeIsWithinTheoryBounds(double score)
        {
            var config = Sample();
            RestaurantTestData.SetTiers(config, RestaurantTestData.SpecTiers());
            AssertRealIncomeWithinBounds(config, Staffed(config, new PlayerSave(), 1, 30), QualityEffect.At(config.QualityTiers, score));
        }

        // Mô phỏng 240 phút × 4 seed ở ba mức chất lượng (kế hoạch Task 1/2): khách tới khớp bảng ×1,4 / ×1,0 / ×0,7 (khoảng cách), và ghi bảng số vào log để báo user duyệt.
        [Test]
        public void QualityScores_FourHours_FourSeeds_ArrivalsMatchTable_AndReportNumbers()
        {
            const int minutes = 240;
            var seeds = new[] { 1, 2, 3, 4 };
            var config = Sample();
            RestaurantTestData.SetTiers(config, RestaurantTestData.SpecTiers());
            var profile = Staffed(config, new PlayerSave(), 1, 30);
            var arrivals = new double[3];
            var lines = new System.Text.StringBuilder("Mô phỏng 240 phút, 4 seed (1-4), quán mới (3 bàn, 1 người mỗi vai, chỉ số 30), cấu hình mẫu spec 3.2\n");
            lines.AppendLine("điểm | khách tới | phục vụ | bỏ về | Coin thật | Coin/giờ thật | Coin/giờ lý thuyết");
            var scores = new[] { 0.0, 50.0, 100.0 };
            for (var s = 0; s < scores.Length; s++)
            {
                var effect = QualityEffect.At(config.QualityTiers, scores[s]);
                double came = 0, served = 0, gone = 0, coins = 0;
                foreach (var seed in seeds)
                {
                    var sim = new RestaurantSimulation(config, new System.Random(seed))
                    {
                        ArrivalQuality = effect.ArrivalInterval,
                        PatienceQuality = effect.Patience,
                        CoinBonus = effect.CoinBonus,
                    };
                    var paid = 0L;
                    sim.CustomerPaid += (_, c) => paid += c;
                    sim.SetProfile(profile);
                    for (var t = 0f; t < minutes * 60; t += TickStep) sim.Tick(TickStep);
                    came += sim.Served + sim.Abandoned + sim.Customers.Count;
                    served += sim.Served;
                    gone += sim.Abandoned;
                    coins += paid;
                }

                arrivals[s] = came / seeds.Length;
                var perHour = coins / seeds.Length / (minutes / 60.0);
                var theory = IncomeCalculator.Estimate(config, profile, effect).CoinsPerSecond * 3600;
                lines.AppendLine($"{scores[s]:0} | {arrivals[s]:0} | {served / seeds.Length:0} | {gone / seeds.Length:0} | {coins / seeds.Length:0} | {perHour:0} | {theory:0}");
            }

            Debug.Log(lines.ToString());
            Assert.AreEqual(1.0 / 1.4, arrivals[0] / arrivals[1], 0.05, "điểm 0: khoảng cách ×1,4");
            Assert.AreEqual(1.0 / 0.7, arrivals[2] / arrivals[1], 0.08, "điểm 100: khoảng cách ×0,7");
        }
    }
}
