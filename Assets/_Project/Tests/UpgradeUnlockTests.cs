using BunDauPeo.Characters;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Task 3 redesign: nâng cấp theo cấp người chơi, 3 Tốc độ, Khu chờ, Thực đơn mở món (spec 5.1).
    public class UpgradeUnlockTests
    {
        private static readonly float[] Speed = { 0.9f, 0.8f, 0.7f, 0.6f, 0.5f };
        private static readonly int[] Gate = { 2, 6, 10, 14, 18 };

        private static UpgradeDefinition FiveLevels(string id, UpgradeEffect effect, params float[] values)
        {
            var levels = new UpgradeLevelDef[values.Length];
            for (var i = 0; i < values.Length; i++)
                levels[i] = RestaurantTestData.Level(values[i], 300L << i, 5L * (i + 1), Gate[i]);
            return RestaurantTestData.Upgrade(id, effect, levels);
        }

        private static (UpgradeService Service, PlayerSave Save, Wallet Wallet) Make(int playerLevel)
        {
            var save = new PlayerSave();
            var wallet = new Wallet(save);
            wallet.Add(CurrencyType.Coin, 100000);
            wallet.Add(CurrencyType.Material, 1000);
            var catalog = RestaurantTestData.UpgradeCatalog(FiveLevels("up_cook_speed", UpgradeEffect.CookSpeed, Speed));
            return (new UpgradeService(save, wallet, catalog, () => true, () => playerLevel), save, wallet);
        }

        [Test]
        public void Buy_BelowRequiredPlayerLevel_IsLevelTooLow_AndChangesNothing()
        {
            var (service, _, wallet) = Make(playerLevel: 1);

            var result = service.TryBuy("up_cook_speed");

            Assert.AreEqual(UpgradeBuyStatus.LevelTooLow, result.Status);
            Assert.AreEqual(0, service.GetLevel("up_cook_speed"));
            Assert.AreEqual(100000, wallet.Get(CurrencyType.Coin));
            Assert.AreEqual(1000, wallet.Get(CurrencyType.Material));
        }

        [Test]
        public void Buy_FiveLevelsOpenAtLv2_6_10_14_18()
        {
            var level = 1;
            var save = new PlayerSave();
            var wallet = new Wallet(save);
            wallet.Add(CurrencyType.Coin, 100000);
            wallet.Add(CurrencyType.Material, 1000);
            var service = new UpgradeService(save, wallet, RestaurantTestData.UpgradeCatalog(FiveLevels("u", UpgradeEffect.CookSpeed, Speed)),
                () => true, () => level);

            for (var i = 0; i < 5; i++)
            {
                level = Gate[i] - 1;
                Assert.AreEqual(UpgradeBuyStatus.LevelTooLow, service.TryBuy("u").Status, $"cấp {i + 1} khi Lv{level}");
                level = Gate[i];
                Assert.AreEqual(UpgradeBuyStatus.Success, service.TryBuy("u").Status, $"cấp {i + 1} khi Lv{level}");
            }

            Assert.AreEqual(UpgradeBuyStatus.MaxLevel, service.TryBuy("u").Status);
        }

        [Test]
        public void Buy_WithoutPlayerLevelSource_IsNotGated()
        {
            var save = new PlayerSave();
            var wallet = new Wallet(save);
            wallet.Add(CurrencyType.Coin, 100000);
            wallet.Add(CurrencyType.Material, 1000);
            var service = new UpgradeService(save, wallet, RestaurantTestData.UpgradeCatalog(FiveLevels("u", UpgradeEffect.CookSpeed, Speed)), () => true);

            Assert.AreEqual(UpgradeBuyStatus.Success, service.TryBuy("u").Status);
        }

        [Test]
        public void Validate_RejectsNegativeRequiredPlayerLevel()
        {
            var upgrade = RestaurantTestData.Upgrade("u", UpgradeEffect.CookSpeed, RestaurantTestData.Level(0.9f, 1, 1, -1));

            Assert.That(upgrade.Validate(), Has.Some.StartWith("Levels[0].RequiredPlayerLevel"));
        }

        [Test]
        public void Validate_WaitingLineAndMenuDishesNeedWholeNumbers()
        {
            Assert.That(RestaurantTestData.Upgrade("u", UpgradeEffect.WaitingLine, RestaurantTestData.Level(6.5f, 1, 1)).Validate(), Has.Some.Contains("whole number"));
            Assert.That(RestaurantTestData.Upgrade("u", UpgradeEffect.MenuDishes, RestaurantTestData.Level(4.5f, 1, 1)).Validate(), Has.Some.Contains("whole number"));
            CollectionAssert.IsEmpty(RestaurantTestData.Upgrade("u", UpgradeEffect.CookSpeed, RestaurantTestData.Level(0.9f, 1, 1)).Validate());
        }

        [Test]
        public void EffectEnumValues_ArePinnedAtTheEnd()
        {
            Assert.AreEqual(5, (int)UpgradeEffect.DishPrice);
            Assert.AreEqual(6, (int)UpgradeEffect.CookSpeed);
            Assert.AreEqual(7, (int)UpgradeEffect.ServeSpeed);
            Assert.AreEqual(8, (int)UpgradeEffect.CashierSpeed);
            Assert.AreEqual(9, (int)UpgradeEffect.WaitingLine);
            Assert.AreEqual(10, (int)UpgradeEffect.MenuDishes);
        }

        // ---- Hồ sơ ----

        private static RestaurantConfig ConfigWith(params UpgradeDefinition[] upgrades) =>
            RestaurantTestData.Config(RestaurantTestData.UpgradeCatalog(upgrades));

        private static PlayerSave SaveAt(string id, int level)
        {
            var save = new PlayerSave();
            save.Upgrades.Add(new UpgradeLevel { UpgradeId = id, Level = level });
            return save;
        }

        private static RestaurantProfile Build(RestaurantConfig config, PlayerSave save) =>
            RestaurantProfile.Build(config, save, new Roster(save, TestData.Catalog()));

        [Test]
        public void Profile_DefaultsAreNeutral()
        {
            var profile = Build(RestaurantTestData.Config(), new PlayerSave());

            Assert.AreEqual(1f, profile.TimeMultiplier(StationRole.Cook));
            Assert.AreEqual(1f, profile.TimeMultiplier(StationRole.Server));
            Assert.AreEqual(1f, profile.TimeMultiplier(StationRole.Cashier));
            Assert.AreEqual(4, profile.MaxWaitingLine);
            Assert.AreEqual(3, profile.MenuDishes);
        }

        [Test]
        public void Profile_SpeedUpgradesScaleOnlyTheirOwnStation()
        {
            var config = ConfigWith(FiveLevels("c", UpgradeEffect.CookSpeed, Speed), FiveLevels("s", UpgradeEffect.ServeSpeed, Speed),
                FiveLevels("p", UpgradeEffect.CashierSpeed, Speed));
            var save = SaveAt("c", 5);
            save.Upgrades.Add(new UpgradeLevel { UpgradeId = "s", Level = 2 });

            var profile = Build(config, save);

            Assert.AreEqual(0.5f, profile.TimeMultiplier(StationRole.Cook), 1e-5f);
            Assert.AreEqual(0.8f, profile.TimeMultiplier(StationRole.Server), 1e-5f);
            Assert.AreEqual(1f, profile.TimeMultiplier(StationRole.Cashier), 1e-5f);
        }

        [Test]
        public void Profile_WaitingLineAndMenuDishesFollowTheirUpgrades()
        {
            var config = ConfigWith(FiveLevels("w", UpgradeEffect.WaitingLine, 6, 8, 10, 12, 14), FiveLevels("m", UpgradeEffect.MenuDishes, 4, 5, 6));
            var save = SaveAt("w", 3);
            save.Upgrades.Add(new UpgradeLevel { UpgradeId = "m", Level = 2 });

            var profile = Build(config, save);

            Assert.AreEqual(10, profile.MaxWaitingLine);
            Assert.AreEqual(5, profile.MenuDishes);
        }

        [Test]
        public void Estimate_MenuDishes_AveragesOnlyOpenDishes()
        {
            var config = ConfigWith(FiveLevels("m", UpgradeEffect.MenuDishes, 4, 5, 6));
            RestaurantTestData.SetList(config, "_dishes", RestaurantTestData.Dish(10, 5), RestaurantTestData.Dish(20, 5),
                RestaurantTestData.Dish(30, 5), RestaurantTestData.Dish(100, 5));

            var basic = IncomeCalculator.Estimate(config, Build(config, new PlayerSave())).CoinsPerSecond;
            var opened = IncomeCalculator.Estimate(config, Build(config, SaveAt("m", 1))).CoinsPerSecond;

            Assert.AreEqual(opened / basic, 40.0 / 20.0, 1e-6, "trung bình giá món: (10+20+30)/3 = 20 → (10+20+30+100)/4 = 40");
        }

        [Test]
        public void Estimate_CookSpeed_NeverLowersIncome()
        {
            var config = ConfigWith(FiveLevels("c", UpgradeEffect.CookSpeed, Speed));

            var basic = IncomeCalculator.Estimate(config, Build(config, new PlayerSave())).CoinsPerSecond;
            var faster = IncomeCalculator.Estimate(config, Build(config, SaveAt("c", 5))).CoinsPerSecond;

            Assert.GreaterOrEqual(faster, basic);
        }

        // ---- Mô phỏng ----

        private sealed class Run
        {
            public int Served;
            public int Abandoned;
            public int TurnedAway;
            public int Fast;
            public int Rated;
            public double FastShare => Rated == 0 ? 1 : (double)Fast / Rated;
        }

        // Quán chật khách: 1 người mỗi trạm chỉ số 0, khách đến mỗi ~4 giây, bếp nấu 5 giây là nút cổ chai.
        private static Run Simulate(RestaurantConfig config, PlayerSave save, float interval = 4f, int seed = 7, double minutes = 120)
        {
            TestData.Edit(config, so => so.FindProperty("_baseArrivalInterval").floatValue = interval);
            var sim = new RestaurantSimulation(config, new System.Random(seed));
            sim.SetProfile(Build(config, save));
            var run = new Run();
            sim.ServeRated += ratio =>
            {
                run.Rated++;
                if (ratio < config.FastServeRatio) run.Fast++;
            };
            for (var i = 0; i < (int)(minutes * 600); i++) sim.Tick(0.1f);
            run.Served = sim.Served;
            run.Abandoned = sim.Abandoned;
            run.TurnedAway = sim.TurnedAway;
            return run;
        }

        [Test]
        public void Simulation_CookSpeedLevel5_RaisesFastServiceAndServesMore()
        {
            var config = ConfigWith(FiveLevels("c", UpgradeEffect.CookSpeed, Speed));

            // Kiên nhẫn 16 giây: ngưỡng "nhanh" là 8 giây chờ món (nấu 5 + bưng 4 = 9 ở cấp 0, 6,5 ở cấp 5); tải vừa để hàng chờ không ăn hết kiên nhẫn.
            TestData.Edit(config.Customers[0], so => so.FindProperty("_patienceSeconds").floatValue = 16f);
            var slow = Simulate(config, new PlayerSave(), 8f);
            var fast = Simulate(config, SaveAt("c", 5), 8f);

            TestContext.Out.WriteLine($"cook speed: base served {slow.Served} abandoned {slow.Abandoned} fast {slow.FastShare:0.00}; lv5 served {fast.Served} abandoned {fast.Abandoned} fast {fast.FastShare:0.00}");
            Assert.Greater(fast.FastShare, slow.FastShare, "điểm Phục vụ nhanh tăng");
            Assert.GreaterOrEqual(fast.Served, slow.Served);
        }

        [Test]
        public void Simulation_WaitingLineLevel5_TurnsFewerCustomersAway()
        {
            var config = ConfigWith(FiveLevels("w", UpgradeEffect.WaitingLine, 6, 8, 10, 12, 14));

            // Đếm khách bị từ chối ở cửa (hàng đầy). Quá tải kéo dài thì hàng dài chỉ đổi thành "hết kiên nhẫn trong hàng", nên không so Abandoned tổng.
            var small = Simulate(config, new PlayerSave(), 4f);
            var large = Simulate(config, SaveAt("w", 5), 4f);

            TestContext.Out.WriteLine($"waiting line: base turned away {small.TurnedAway} (abandoned {small.Abandoned}/{small.Served}); lv5 turned away {large.TurnedAway} (abandoned {large.Abandoned}/{large.Served})");
            Assert.Greater(small.TurnedAway, 0);
            Assert.Less(large.TurnedAway, small.TurnedAway);
            Assert.Greater(large.Served, small.Served * 0.9, "hàng dài không làm phục vụ sụp (kiên nhẫn làm lại khi xếp bàn)");
        }

        [Test]
        public void Simulation_MenuDishes_OnlyServesOpenDishes()
        {
            var config = RestaurantTestData.Config();
            RestaurantTestData.SetList(config, "_dishes", RestaurantTestData.Dish(10, 5), RestaurantTestData.Dish(20, 5),
                RestaurantTestData.Dish(30, 5), RestaurantTestData.Dish(500, 5));
            var sim = new RestaurantSimulation(config, new System.Random(3));
            sim.SetProfile(Build(config, new PlayerSave()));
            var seen = new HashSet<long>();

            for (var i = 0; i < 6000; i++)
            {
                sim.Tick(0.1f);
                foreach (var c in sim.Customers) seen.Add(c.Dish.BasePrice);
            }

            CollectionAssert.DoesNotContain(seen, 500L, "món thứ 4 chưa mở (thực đơn gốc 3 món)");
            Assert.AreEqual(3, seen.Count);
        }
    }
}
