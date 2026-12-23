using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Quà nội thất mức 4 của khách quen (Phiên 5d): nhận đúng một lần khi mở đoạn 4, vào Kho, không mua được, save cũ đọc được.
    public class StoryGiftTests
    {
        private PlayerSave _save;
        private Wallet _wallet;
        private IconicCustomerDefinition _mai;
        private FurnitureService _furniture;
        private AffinityService _affinity;

        [SetUp]
        public void SetUp()
        {
            _save = new PlayerSave();
            _wallet = new Wallet(_save);
            _mai = IconicTestData.Def("mai", giftId: "gift_pot");
            var pot = RestaurantTestData.Furniture("gift_pot", FurnitureKind.Decor, 1, 1, points: 8, max: 1, storyGift: true);
            var config = RestaurantTestData.Config(null, pot);
            _furniture = new FurnitureService(_save, _wallet, config, () => 3, () => true);
            _affinity = new AffinityService(_save, _wallet, IconicTestData.Config(_mai), () => true, _furniture.Grant);
        }

        private void WinTo(int level)
        {
            var needed = new[] { 0, 3, 8, 16, 28 }[level];
            for (var i = 0; i < needed; i++) _affinity.Win(_mai);
        }

        [Test]
        public void ReachingLevel4_GrantsGiftOnce_IntoStorage()
        {
            WinTo(3);
            Assert.AreEqual(0, _furniture.OwnedCount("gift_pot"), "no gift before level 4");
            Assert.IsFalse(_affinity.IsGiftGranted("mai"));

            for (var i = 0; i < 12; i++) _affinity.Win(_mai); // 16 -> 28 wins reaches level 4, extra wins past the cap must not repeat it
            Assert.AreEqual(4, _affinity.Level("mai"));
            Assert.AreEqual(1, _furniture.OwnedCount("gift_pot"));
            Assert.AreEqual(1, _furniture.StorageCount("gift_pot"), "in storage until placed");
            Assert.IsTrue(_affinity.IsGiftGranted("mai"));

            for (var i = 0; i < 5; i++) _affinity.Win(_mai);
            Assert.AreEqual(1, _furniture.OwnedCount("gift_pot"), "never twice");
        }

        [Test]
        public void Gift_IsNotForSale_AndCostsNothing()
        {
            _furniture.Grant("gift_pot");
            _wallet.Grant(CurrencyType.Coin, 100000);
            Assert.AreEqual(FurnitureStatus.NotForSale, _furniture.BuyAsync("gift_pot", false).Sync().Status);
            Assert.AreEqual(1, _furniture.OwnedCount("gift_pot"));
            Assert.AreEqual(100000, _wallet.Get(CurrencyType.Coin));
        }

        [Test]
        public void Grant_UnknownOrFunctional_IsRejected_AndRespectsMaxOwned()
        {
            Assert.IsFalse(_furniture.Grant("nope"));
            Assert.IsFalse(_furniture.Grant("table"));
            Assert.IsTrue(_furniture.Grant("gift_pot"));
            Assert.IsFalse(_furniture.Grant("gift_pot"), "MaxOwned 1");
            Assert.AreEqual(1, _furniture.OwnedCount("gift_pot"));
        }

        [Test]
        public void OldSave_AlreadyAtLevel4_ClaimsGiftOnceOnLoad()
        {
            _save.Affinity.Add(new AffinityEntry { CustomerId = "mai", Points = 280, HighestLevel = 4 }); // saved before the gift existed
            Assert.AreEqual(0, _furniture.OwnedCount("gift_pot"));

            _affinity.ClaimPendingGifts();
            _affinity.ClaimPendingGifts();
            Assert.AreEqual(1, _furniture.OwnedCount("gift_pot"));
        }

        [Test]
        public void GiftFlag_SurvivesSaveRoundTrip_AndOldSaveReadsAsNotGranted()
        {
            WinTo(4);
            var json = JsonUtility.ToJson(_save);
            var loaded = JsonUtility.FromJson<PlayerSave>(json);
            Assert.IsTrue(loaded.Affinity.Single(e => e.CustomerId == "mai").GiftGranted);
            Assert.AreEqual(1, loaded.Furniture.Owned.Single(e => e.DefId == "gift_pot").Count);

            var old = JsonUtility.FromJson<PlayerSave>("{\"Affinity\":[{\"CustomerId\":\"mai\",\"Points\":10,\"HighestLevel\":1}]}");
            Assert.IsFalse(old.Affinity[0].GiftGranted);
        }

        [Test]
        public void Reset_FreshSave_HasNoGiftAndNoFlag()
        {
            WinTo(4);
            var fresh = new PlayerSave();
            Assert.AreEqual(0, fresh.Affinity.Count);
            Assert.AreEqual(0, fresh.Furniture.Owned.Count);
        }

        [Test]
        public void GiftDecor_CanBePlacedInMainAndYard_AndCountsDecorPoints()
        {
            WinTo(4);
            Assert.AreEqual(FurnitureStatus.Success, _furniture.Place("gift_pot").Status);
            Assert.AreEqual(8f, _furniture.DecorPoints, 0.001f);
            var cell = _furniture.Layout().First(p => p.Def.Id == "gift_pot");
            Assert.AreEqual(FurnitureStatus.Success, _furniture.Move(_furniture.Layout().IndexOf(cell), 0, _furniture.MainSize + 1).Status, "yard strip");
        }

        [Test]
        public void Shop_HidesGift_StorageShowsWhenOwned()
        {
            var catalog = _furniture.Catalog;
            Assert.IsFalse(FurnitureViewText.ShopItems(catalog).Any(d => d.Id == "gift_pot"));
            Assert.IsFalse(FurnitureViewText.StorageItems(catalog, _furniture.OwnedCount).Any(d => d.Id == "gift_pot"));
            _furniture.Grant("gift_pot");
            Assert.IsTrue(FurnitureViewText.StorageItems(catalog, _furniture.OwnedCount).Any(d => d.Id == "gift_pot"));
        }

        [Test]
        public void Validate_AllowsFreeGiftOnly()
        {
            Assert.IsEmpty(RestaurantTestData.Furniture("g", FurnitureKind.Decor, 1, 1, points: 8, max: 1, storyGift: true).Validate());
            Assert.IsNotEmpty(RestaurantTestData.Furniture("s", FurnitureKind.Decor, 1, 1, points: 8, max: 1).Validate(), "a normal decor for sale still needs a price");
        }
    }
}
