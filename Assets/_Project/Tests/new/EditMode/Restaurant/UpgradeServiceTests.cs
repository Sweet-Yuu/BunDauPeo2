using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // 6 nâng cấp quán tạm ngừng bán (kế hoạch Item Task 7): cấp đã có vẫn đọc được, mua luôn thất bại và không trừ gì.
    public class UpgradeServiceTests
    {
        private static (UpgradeService Service, PlayerSave Save, Wallet Wallet) Make(long coin = 5000)
        {
            var save = new PlayerSave();
            var wallet = new Wallet(save);
            wallet.Grant(CurrencyType.Coin, coin);
            var catalog = RestaurantTestData.UpgradeCatalog(
                RestaurantTestData.Upgrade("up_tables", UpgradeEffect.Tables, RestaurantTestData.Level(4, 300), RestaurantTestData.Level(5, 600)),
                RestaurantTestData.Upgrade("up_broken", UpgradeEffect.DishPrice, RestaurantTestData.Level(1.1f, 0)));
            return (new UpgradeService(save, wallet, catalog), save, wallet);
        }

        [Test]
        public void TryBuy_AffordableUpgrade_IsUnavailable_AndSpendsNothing()
        {
            var (service, save, wallet) = Make();

            UpgradeBuyResult result = null;
            Assert.DoesNotThrow(() => result = service.TryBuy("up_tables"));

            Assert.AreEqual((UpgradeBuyStatus.Unavailable, 0), (result.Status, result.NewLevel));
            Assert.AreEqual((5000L, 0L), (wallet.Get(CurrencyType.Coin), wallet.PendingCoin));
            Assert.AreEqual(0, save.Upgrades.Count);
        }

        [Test]
        public void TryBuy_OtherFailures_KeepTheirReason()
        {
            var (service, save, wallet) = Make(coin: 299);
            Assert.AreEqual(UpgradeBuyStatus.NotEnoughCurrency, service.TryBuy("up_tables").Status);
            Assert.AreEqual(UpgradeBuyStatus.InvalidUpgrade, service.TryBuy("up_broken").Status);
            foreach (var id in new[] { "up_missing", "", null })
                Assert.AreEqual(UpgradeBuyStatus.UnknownUpgrade, service.TryBuy(id).Status, id ?? "null");

            save.Upgrades.Add(new UpgradeLevel { UpgradeId = "up_tables", Level = 2 });
            var max = service.TryBuy("up_tables");
            Assert.AreEqual((UpgradeBuyStatus.MaxLevel, 2), (max.Status, max.NewLevel));
            Assert.AreEqual(299, wallet.Get(CurrencyType.Coin));
        }
    }
}
