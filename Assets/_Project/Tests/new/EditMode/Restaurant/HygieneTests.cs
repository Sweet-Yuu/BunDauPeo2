using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Task 4 redesign: độ bẩn D (spec 4.4). Số trong RestaurantConfig đang là đề xuất chờ user duyệt.
    public class HygieneTests
    {
        private static (HygieneModel Model, PlayerSave Save) Make()
        {
            var save = new PlayerSave();
            return (new HygieneModel(save, RestaurantTestData.Config()), save);
        }

        [Test]
        public void StartsAt20_AndScoreIs100MinusDirt()
        {
            var (model, _) = Make();

            Assert.AreEqual(20, model.Dirt, 1e-6);
            Assert.AreEqual(80, model.Score, 1e-6);
        }

        [Test]
        public void EachCustomerLeaving_Adds1Point5()
        {
            var (model, _) = Make();

            model.CustomerLeft(raining: false, badWeatherScore: 0);
            model.CustomerLeft(raining: false, badWeatherScore: 100);

            Assert.AreEqual(23, model.Dirt, 1e-6);
        }

        [Test]
        public void Rain_AddsOneMore_UnlessBadWeatherScoreReachesThreshold()
        {
            var (model, _) = Make();

            model.CustomerLeft(raining: true, badWeatherScore: 49.9);
            Assert.AreEqual(22.5, model.Dirt, 1e-6, "mưa, Thời tiết xấu < 50: +1,5 +1");

            model.CustomerLeft(raining: true, badWeatherScore: 50);
            Assert.AreEqual(24, model.Dirt, 1e-6, "đủ 50: chỉ +1,5");
        }

        [Test]
        public void Tick_ReducesByRateTimesSeconds_AndIgnoresZeroRate()
        {
            var (model, _) = Make();

            model.Tick(10, 0.05 + 0.15 + 0.10);
            Assert.AreEqual(17, model.Dirt, 1e-4);

            model.Tick(100, 0);
            Assert.AreEqual(17, model.Dirt, 1e-4);
        }

        [Test]
        public void Dirt_IsClampedTo0And100()
        {
            var (model, save) = Make();

            model.Tick(1000, 1);
            Assert.AreEqual(0, model.Dirt);
            Assert.AreEqual(100, model.Score);

            save.RestaurantDirt = 99f;
            model.CustomerLeft(true, 0);
            Assert.AreEqual(100, model.Dirt);
            Assert.AreEqual(0, model.Score);
        }

        [Test]
        public void SaveWithOutOfRangeDirt_ReadsClamped()
        {
            var (model, save) = Make();

            save.RestaurantDirt = -5f;
            Assert.AreEqual(0, model.Dirt);
            save.RestaurantDirt = 500f;
            Assert.AreEqual(100, model.Dirt);
        }

        [Test]
        public void NewSave_HasDirt20()
        {
            Assert.AreEqual(20f, new PlayerSave().RestaurantDirt);
        }

        [Test]
        public void Config_RejectsNegativeDirtNumbers()
        {
            var config = RestaurantTestData.Config();
            TestData.Edit(config, so => so.FindProperty("_dirtPerCustomer").floatValue = -1f);

            Assert.That(config.Validate(), Has.Some.StartWith("DirtPerCustomer"));
        }

        // ---- Qua RestaurantService ----

        private static (RestaurantService Service, PlayerSave Save, Wallet Wallet) MakeService(params FurnitureDefinition[] extra)
        {
            var save = new PlayerSave();
            var catalog = TestData.Catalog(
                RestaurantTestData.Worker("cook0", 0, 0, 0),
                RestaurantTestData.Worker("serve0", 0, 0, 0),
                RestaurantTestData.Worker("cashier0", 0, 0, 0));
            var roster = new Roster(save, catalog);
            foreach (var id in new[] { "cook0", "serve0", "cashier0" })
            {
                roster.Add(id);
                roster.AddToCast(id);
            }

            var wallet = new Wallet(save);
            wallet.Grant(CurrencyType.Coin, 100000);
            var config = RestaurantTestData.Config();
            TestData.SetRef(config, "_furniture", RestaurantTestData.FurnitureCatalog(extra));
            var service = new RestaurantService(config, save, wallet, roster, new System.Random(1), new FakeClock(),
                ScriptableObject.CreateInstance<LevelConfig>(), () => true, payFurniture: wallet.PayFrom(config, save));
            return (service, save, wallet);
        }

        [Test]
        public void Service_CustomerPaid_RaisesDirt_AndQualityHygieneFollows()
        {
            var (service, save, _) = MakeService();

            for (var i = 0; i < 2000; i++) service.Update(0.1f);

            Assert.Greater(service.Simulation.Served, 0);
            Assert.AreEqual(20 + 1.5 * service.Simulation.Served, save.RestaurantDirt, 1e-3);
            Assert.AreEqual(100 - service.Hygiene.Dirt, service.Quality.Hygiene, 1e-6);
        }

        [Test]
        public void Service_PlacedBroom_CleansEverySecond()
        {
            var broom = RestaurantTestData.Furniture("broom", FurnitureKind.Decor, 1, 1, cost: 100, max: 1,
                category: QualityCategory.Hygiene, qualityPoints: 40, cleaning: 1f);
            var (service, save, _) = MakeService(broom);
            Assert.AreEqual(FurnitureStatus.Success, service.Furniture.BuyAsync("broom", place: true).Sync().Status);
            Assert.AreEqual(1.0, service.Furniture.CleaningPerSecond, 1e-6);
            save.RestaurantDirt = 60f;

            service.Update(0.1f);
            var served = service.Simulation.Served;
            for (var i = 1; i < 100; i++) service.Update(0.1f);

            var expected = 60 - 1.0 * 10 + 1.5 * (service.Simulation.Served - served) + 0.0;
            Assert.AreEqual(expected, save.RestaurantDirt, 0.3, "100 khung 0,1 giây = 10 giây dọn");
        }

        [Test]
        public void Service_StoredBroom_DoesNotClean()
        {
            var broom = RestaurantTestData.Furniture("broom", FurnitureKind.Decor, 1, 1, cost: 100, max: 1, cleaning: 1f);
            var (service, _, _) = MakeService(broom);
            service.Furniture.BuyAsync("broom", place: false).Sync();

            Assert.AreEqual(0.0, service.Furniture.CleaningPerSecond, 1e-9);
        }

        [Test]
        public void Dirt_DoesNotMove_WhenNobodyCallsUpdate()
        {
            var (service, save, _) = MakeService();
            save.RestaurantDirt = 55f;

            service.OnAppPause();
            service.OnAppResume();

            Assert.AreEqual(55f, save.RestaurantDirt, "offline đứng yên: không phạt, không thưởng");
        }
    }
}
