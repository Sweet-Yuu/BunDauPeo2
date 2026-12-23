using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Task 4 redesign: sàn chính N = 8 + ⌊Lv/5⌋, sân sâu D = 2 + ⌊Lv/10⌋ nối vào FurnitureService theo cấp người chơi (spec 5.3, 5.6.1).
    public class FurnitureFloorTests
    {
        private sealed class Fixture
        {
            public FurnitureService Service;
            public PlayerSave Save;
            public Wallet Wallet;
            public int Level = 1;
            public int Changes;
        }

        private static Fixture Make(params FurnitureDefinition[] extra)
        {
            var save = new PlayerSave();
            var wallet = new Wallet(save);
            wallet.Grant(CurrencyType.Coin, 100000);
            var config = RestaurantTestData.Config();
            TestData.SetRef(config, "_furniture", RestaurantTestData.FurnitureCatalog(extra));
            var f = new Fixture { Save = save, Wallet = wallet };
            f.Service = new FurnitureService(save, wallet, config, () => 3, () => true, () => f.Level, wallet.PayFrom(config, save));
            f.Service.Changed += () => f.Changes++;
            return f;
        }

        [TestCase(1, 8, 2)]
        [TestCase(4, 8, 2)]
        [TestCase(5, 9, 2)]
        [TestCase(10, 10, 3)]
        [TestCase(14, 10, 3)]
        [TestCase(15, 15, 3)]
        [TestCase(20, 15, 4)]
        [TestCase(40, 15, 6)]
        public void SizeFollowsPlayerLevel(int level, int main, int yard)
        {
            var f = Make();
            f.Level = level;

            Assert.AreEqual(main, f.Service.MainSize);
            Assert.AreEqual(yard, f.Service.YardDepth);
            Assert.AreEqual(level >= 15 ? 10 : main, f.Service.MainRows, "rows: 10 from Lv15, else square");
        }

        [Test]
        public void DefaultThreeTables_FitInside8x8()
        {
            var f = Make();
            f.Level = 1;

            var layout = f.Service.Layout();

            foreach (var p in layout)
            {
                var size = p.Size;
                if (p.Def.Kind == FurnitureKind.Kitchen) continue;
                Assert.LessOrEqual(p.Col + size.x, 8, $"{p.Def.Id} #{p.Index} cột");
                Assert.LessOrEqual(p.Row + size.y, 8, $"{p.Def.Id} #{p.Index} hàng");
            }

            Assert.AreEqual(3, layout.FindAll(p => p.Def.Kind == FurnitureKind.Table).Count);
        }

        [Test]
        public void Move_OutsideCurrentFloor_IsInvalid_UntilLevelOpensIt()
        {
            var f = Make();
            f.Level = 1;
            f.Service.BuyAsync("plant", place: true).Sync();
            var index = f.Service.Layout().FindIndex(p => p.Def.Id == "plant");

            // Lv1: N=8, D=2 → cột 8..9 là sân phải, cột 10 chưa mở. Lv10: N=10, D=3 → sân phải cột 10..12.
            Assert.AreEqual(FurnitureStatus.Success, f.Service.Move(index, 9, 0).Status, "sân phải đã mở ở Lv1");
            Assert.AreEqual(FurnitureStatus.InvalidPlacement, f.Service.Move(index, 10, 0).Status, "cột 10 chưa mở ở Lv1");

            f.Level = 10;
            Assert.AreEqual(FurnitureStatus.Success, f.Service.Move(index, 10, 0).Status, "sân sâu thêm 1 ở Lv10");
        }

        [Test]
        public void YardDeepensWithLevel()
        {
            var f = Make();
            f.Service.BuyAsync("plant", place: true).Sync();
            var index = f.Service.Layout().FindIndex(p => p.Def.Id == "plant");
            f.Level = 1;

            // Lv1: N=8, D=2 → sân dưới là hàng 8..9; hàng 10 chưa mở.
            Assert.AreEqual(FurnitureStatus.Success, f.Service.Move(index, 1, 9).Status);
            Assert.AreEqual(FurnitureStatus.InvalidPlacement, f.Service.Move(index, 1, 10).Status);

            f.Level = 10;
            Assert.AreEqual(FurnitureStatus.Success, f.Service.Move(index, 1, 12).Status, "N=10, D=3 → hàng 10..12");
        }

        [Test]
        public void ShrunkFloor_SendsFurnitureToStorage_WithoutLosingIt()
        {
            var f = Make();
            f.Level = 10;
            f.Service.BuyAsync("plant", place: true).Sync();
            var index = f.Service.Layout().FindIndex(p => p.Def.Id == "plant");
            Assert.AreEqual(FurnitureStatus.Success, f.Service.Move(index, 12, 0).Status);

            f.Level = 1;

            Assert.AreEqual(1, f.Service.OwnedCount("plant"));
            Assert.AreEqual(0, f.Service.PlacedCount("plant"));
            Assert.AreEqual(1, f.Service.StorageCount("plant"));

            f.Level = 10;
            Assert.AreEqual(1, f.Service.PlacedCount("plant"), "mở lại thì đồ về chỗ cũ");
        }

        [Test]
        public void Buy_BelowRequiredPlayerLevel_IsLevelTooLow()
        {
            var lamp = RestaurantTestData.Furniture("lamp", FurnitureKind.Decor, 1, 1, 3, 100, 2, requiredLevel: 5);
            var f = Make(lamp);
            f.Level = 4;

            var result = f.Service.BuyAsync("lamp", place: false).Sync();

            Assert.AreEqual(FurnitureStatus.LevelTooLow, result.Status);
            Assert.AreEqual(100000, f.Wallet.Get(CurrencyType.Coin));
            Assert.AreEqual(0, f.Service.OwnedCount("lamp"));

            f.Level = 5;
            Assert.AreEqual(FurnitureStatus.Success, f.Service.BuyAsync("lamp", place: false).Sync().Status);
        }

        [Test]
        public void ServiceWithoutPlayerLevel_KeepsLegacyFloor()
        {
            var save = new PlayerSave();
            var service = new FurnitureService(save, new Wallet(save), RestaurantTestData.Config(), () => 3, () => true);

            Assert.AreEqual(FurnitureLayout.Size, service.MainSize);
            Assert.AreEqual(FurnitureLayout.YardDepth, service.YardDepth);
        }

        [Test]
        public void RestaurantService_PlayerLevelChange_RefreshesFurniture()
        {
            var save = new PlayerSave();
            var wallet = new Wallet(save);
            var levelConfig = UnityEngine.ScriptableObject.CreateInstance<BunDauPeo.Characters.LevelConfig>();
            var player = new BunDauPeo.Characters.PlayerLevelService(save, levelConfig, () => true);
            var service = new RestaurantService(RestaurantTestData.Config(), save, wallet,
                new Roster(save, TestData.Catalog()), new System.Random(1), new FakeClock(), levelConfig, () => true, player);
            var changes = 0;
            service.Furniture.Changed += () => changes++;

            player.GainExp(save, 10_000_000);

            Assert.Greater(changes, 0, "lên cấp phải báo view vẽ lại sàn");
        }
    }
}
