using System;
using System.IO;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using NUnit.Framework;
using UnityEngine;

// IncidentScores đã xoá khỏi PlayerSave (Phiên 5): JsonUtility bỏ qua field lạ nên save cũ vẫn đọc được.
#pragma warning disable CS0618
namespace BunDauPeo.Tests
{
    // JsonUtility lưu enum dưới dạng số, nên chèn một giá trị vào giữa sẽ làm save cũ lệch sang giá trị khác.
    public class SaveCompatibilityTests
    {
        [Test]
        public void PlayerSave_JsonRoundTrip_KeepsStorySeenBitmask()
        {
            var save = new PlayerSave();
            save.Affinity.Add(new AffinityEntry { CustomerId = "mai", Points = 90, HighestLevel = 2, StorySeen = 0b0101 });
            var loaded = JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(save));
            Assert.AreEqual(0b0101, loaded.Affinity[0].StorySeen);
        }

        [Test]
        public void PlayerSave_OldAffinityWithoutStorySeen_LoadsAsNothingSeen()
        {
            var loaded = JsonUtility.FromJson<PlayerSave>("{\"Version\":1,\"Affinity\":[{\"CustomerId\":\"mai\",\"Points\":90,\"HighestLevel\":2}]}");
            Assert.AreEqual(0, loaded.Affinity[0].StorySeen);
            Assert.AreEqual(2, loaded.Affinity[0].HighestLevel);
        }

        [Test]
        public void PlayerSave_NewGame_FurnitureIsEmpty()
        {
            var save = new PlayerSave();
            Assert.IsNotNull(save.Furniture);
            Assert.AreEqual(0, save.Furniture.Placed.Count);
            Assert.AreEqual(0, save.Furniture.Owned.Count);
        }

        [Test]
        public void PlayerSave_OldJsonWithoutUnsentWin_LoadsEmpty()
        {
            var save = UnityEngine.JsonUtility.FromJson<PlayerSave>("{\"PlayerName\":\"Peo\"}");

            Assert.AreEqual("", save.UnsentWin.Ticket);
            Assert.IsEmpty(save.UnsentWin.Moves);
        }

        [Test]
        public void PlayerSave_OldJsonWithoutFurniture_LoadsEmpty()
        {
            var save = JsonUtility.FromJson<PlayerSave>("{\"Version\":1}");
            Assert.IsNotNull(save.Furniture);
            Assert.AreEqual(0, save.Furniture.Placed.Count);
            Assert.AreEqual(0, save.Furniture.Owned.Count);
        }

        [Test]
        public void PlayerSave_JsonRoundTrip_KeepsFurniture()
        {
            var save = new PlayerSave();
            save.Furniture.Owned.Add(new FurnitureOwned { DefId = "plant", Count = 3 });
            save.Furniture.Placed.Add(new FurniturePlacement { DefId = "plant", Index = 1, Col = 5, Row = 6, Rotation = 1 });

            var loaded = JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(save));

            Assert.AreEqual(3, loaded.Furniture.Owned[0].Count);
            Assert.AreEqual("plant", loaded.Furniture.Placed[0].DefId);
            Assert.AreEqual((1, 5, 6, 1), (loaded.Furniture.Placed[0].Index, loaded.Furniture.Placed[0].Col, loaded.Furniture.Placed[0].Row, loaded.Furniture.Placed[0].Rotation));
        }

        [Test]
        public void CurrencyType_Values_ArePinned()
        {
            Assert.AreEqual(0, (int)CurrencyType.Coin);
            Assert.AreEqual(1, (int)CurrencyType.Gem);
        }

        [Test]
        public void OldSave_WithoutLevelFields_LoadsAsLevel1()
        {
            var loaded = JsonUtility.FromJson<PlayerSave>("{\"Version\":1,\"OwnedCharacterIds\":[\"a\"]}");
            Assert.AreEqual(0, loaded.PlayerExp);
            Assert.IsNotNull(loaded.CharacterLevels);
            Assert.AreEqual(0, loaded.CharacterLevels.Count);
        }

        // Save trước Kattery v2 còn AFK, mảnh cũ, Material (2) và thuốc (3): đọc không lỗi, phần thừa biến mất ở lần áp state đầu.
        [Test]
        public void OldSave_WithAfkFragmentsMaterial_Loads_ExtrasGoneAfterApply()
        {
            var loaded = JsonUtility.FromJson<PlayerSave>("{\"Version\":1,\"PlayerName\":\"Peo\",\"Balances\":[{\"Type\":0,\"Amount\":5},{\"Type\":2,\"Amount\":7},{\"Type\":3,\"Amount\":9}]," +
                "\"Fragments\":[{\"CharacterId\":\"a\",\"Count\":3}],\"Afk\":{\"LastActiveUtcTicks\":1},\"AfkCollected\":true}");
            Assert.AreEqual("Peo", loaded.PlayerName);

            ServerStateApplier.Apply(loaded, new ServerState { Coin = 8 });

            Assert.AreEqual(1, loaded.Balances.Count);
            Assert.AreEqual(8, new Wallet(loaded).Get(CurrencyType.Coin));
        }

        [Test]
        public void StationRole_Values_ArePinned()
        {
            Assert.AreEqual(0, (int)StationRole.Cook);
            Assert.AreEqual(1, (int)StationRole.Server);
            Assert.AreEqual(2, (int)StationRole.Cashier);
        }

        // Save cũ không có field cast: đọc được, chưa tuỳ chỉnh, cast rỗng (Roster tự lấy theo thứ tự nhận).
        [Test]
        public void OldSave_WithoutCastFields_LoadsNotCustomized()
        {
            var loaded = JsonUtility.FromJson<PlayerSave>("{\"Version\":1,\"OwnedCharacterIds\":[\"a\"]}");
            Assert.IsNotNull(loaded.RestaurantCast);
            Assert.AreEqual(0, loaded.RestaurantCast.Count);
            Assert.IsFalse(loaded.RestaurantCastCustomized);
        }

        // Save cũ còn "Staff": JsonUtility vẫn đọc được (struct Obsolete chỉ để di trú), Roster chép sang RestaurantCast.
        [Test]
        public void OldSave_WithStaff_IsReadable()
        {
            var loaded = JsonUtility.FromJson<PlayerSave>("{\"Staff\":[{\"CharacterId\":\"a\",\"Role\":2}]}");
#pragma warning disable CS0618
            Assert.AreEqual("a", loaded.Staff[0].CharacterId);
            Assert.AreEqual((int)StationRole.Cashier, (int)loaded.Staff[0].Role);
#pragma warning restore CS0618
        }

        [Test]
        public void OldSave_WithoutItemsAndPity_LoadsWithEmptyLists()
        {
            var loaded = JsonUtility.FromJson<PlayerSave>(
                "{\"Version\":1,\"Balances\":[{\"Type\":1,\"Amount\":5}],\"OwnedCharacterIds\":[\"a\"]}");
            Assert.AreEqual(5, loaded.Balances[0].Amount);
            Assert.AreEqual("a", loaded.OwnedCharacterIds[0]);
            Assert.IsNotNull(loaded.Items);
            Assert.IsNotNull(loaded.RewardMails);
            Assert.IsNotNull(loaded.GachaPity);
            Assert.IsEmpty(loaded.Items);
            Assert.IsEmpty(loaded.GachaPity);
        }

        [Test]
        public void OldSave_WithoutLanguage_LoadsEmpty()
        {
            var loaded = JsonUtility.FromJson<PlayerSave>("{\"Version\":1,\"OwnedCharacterIds\":[\"a\"]}");
            Assert.AreEqual("", loaded.Language);
        }

        [Test]
        public void OldSave_WithoutStarUps_LoadsEmpty()
        {
            var loaded = JsonUtility.FromJson<PlayerSave>("{\"Version\":1,\"OwnedCharacterIds\":[\"a\"]}");
            Assert.IsNotNull(loaded.StarUps);
            Assert.AreEqual(0, loaded.StarUps.Count);
        }

        [Test]
        public void StarUps_RoundTripThroughSaveService()
        {
            var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(dir);
            try
            {
                var service = new SaveService(Path.Combine(dir, "save.json"));
                var save = new PlayerSave();
                save.StarUps.Add(new StarUpEntry { CharacterId = "a", Count = 2 });
                Assert.IsTrue(service.Save(save));
                var loaded = service.Load();
                Assert.AreEqual(1, loaded.StarUps.Count);
                Assert.AreEqual("a", loaded.StarUps[0].CharacterId);
                Assert.AreEqual(2, loaded.StarUps[0].Count);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Test]
        public void ItemsAndPity_RoundTripThroughSaveService()
        {
            var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(dir);
            try
            {
                var service = new SaveService(Path.Combine(dir, "save.json"));
                var save = new PlayerSave();
                save.SetFragments("a", 3);
                save.GachaPity.Add(new PityEntry { BannerId = "banner", Pulls = 7 });
                Assert.IsTrue(service.Save(save));
                var loaded = service.Load();
                Assert.AreEqual(3, loaded.Items[0].Count);
                Assert.AreEqual(7, loaded.GachaPity[0].Pulls);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Test]
        public void OldSave_WithoutGachaHistory_LoadsWithEmptyList()
        {
            var loaded = JsonUtility.FromJson<PlayerSave>("{\"Version\":1,\"Balances\":[],\"OwnedCharacterIds\":[]}");
            Assert.IsNotNull(loaded.GachaHistory);
            Assert.IsEmpty(loaded.GachaHistory);
        }

        [Test]
        public void OldSave_WithoutRestaurantFields_LoadsWithDefaults()
        {
            var loaded = JsonUtility.FromJson<PlayerSave>(
                "{\"Version\":1,\"Balances\":[{\"Type\":1,\"Amount\":5}],\"OwnedCharacterIds\":[\"a\"]}");
            Assert.AreEqual(5, loaded.Balances[0].Amount);
            Assert.IsNotNull(loaded.Upgrades);
            Assert.IsNotNull(loaded.DailyPresence);
            Assert.IsNotNull(loaded.RecentServe);
            Assert.IsEmpty(loaded.RecentServe);
            Assert.IsEmpty(loaded.Upgrades);
            Assert.IsEmpty(loaded.DailyPresence);
        }

        [Test]
        public void RestaurantFields_RoundTripThroughSaveService()
        {
            var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(dir);
            try
            {
                var service = new SaveService(Path.Combine(dir, "save.json"));
                var save = new PlayerSave();
                save.Upgrades.Add(new UpgradeLevel { UpgradeId = "up_tables", Level = 2 });
                save.DailyPresence.Add(new DailyPresenceEntry { DayIndex = 7300, Seconds = 120.5 });
                save.RecentServe.AddRange(new[] { 0.25f, 1f });
                Assert.IsTrue(service.Save(save));

                var loaded = service.Load();

                Assert.AreEqual("up_tables", loaded.Upgrades[0].UpgradeId);
                Assert.AreEqual(2, loaded.Upgrades[0].Level);
                Assert.AreEqual(7300, loaded.DailyPresence[0].DayIndex);
                Assert.AreEqual(120.5, loaded.DailyPresence[0].Seconds);
                CollectionAssert.AreEqual(new[] { 0.25f, 1f }, loaded.RecentServe);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Test]
        public void GachaHistory_RoundTripsThroughSaveService()
        {
            var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(dir);
            try
            {
                var service = new SaveService(Path.Combine(dir, "save.json"));
                var save = new PlayerSave();
                save.GachaHistory.Add(new GachaHistoryEntry { Utc = 1, BannerId = "b", Count = 2, CharacterIds = new[] { "a", "b" } });
                Assert.IsTrue(service.Save(save));
                var loaded = service.Load();
                Assert.AreEqual(2, loaded.GachaHistory[0].Count);
                Assert.AreEqual("b", loaded.GachaHistory[0].CharacterIds[1]);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Test]
        public void OldSave_WithoutCombatFields_LoadsWithDefaults()
        {
            var loaded = JsonUtility.FromJson<PlayerSave>(
                "{\"Version\":1,\"Balances\":[{\"Type\":0,\"Amount\":7}],\"OwnedCharacterIds\":[\"a\"],\"IncidentScores\":[2,1]}");

            Assert.IsNotNull(loaded.ClearedStages);
            Assert.IsEmpty(loaded.ClearedStages);
            Assert.IsNotNull(loaded.Stamina);
            Assert.AreEqual(0L, loaded.Stamina.AnchorUtcTicks, "anchor 0 means a full bar");
            Assert.AreEqual(7, loaded.Balances[0].Amount);
            Assert.AreEqual("a", loaded.OwnedCharacterIds[0]);
        }

        [Test]
        public void CombatFields_RoundTripThroughSaveService()
        {
            var dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(dir);
            try
            {
                var service = new SaveService(Path.Combine(dir, "save.json"));
                var save = new PlayerSave();
                save.ClearedStages.Add("st_1_1");
                save.ClearedStages.Add("lạ");
                save.Stamina = new StaminaState { Current = 37, AnchorUtcTicks = 638_000_000_000_000_000 };
                Assert.IsTrue(service.Save(save));

                var loaded = service.Load();

                CollectionAssert.AreEqual(new[] { "st_1_1", "lạ" }, loaded.ClearedStages);
                Assert.AreEqual(37, loaded.Stamina.Current);
                Assert.AreEqual(638_000_000_000_000_000, loaded.Stamina.AnchorUtcTicks, "a 64-bit tick count survives JsonUtility");
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }
    }
}
