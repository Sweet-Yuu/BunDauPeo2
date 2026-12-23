using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Catalog mẫu: chậu 1×1 (3 điểm, 200 Coin), kệ 2×1 (5 điểm, 450 Coin), mỗi món mua tối đa 5; 3 bàn.
    public class FurnitureServiceTests
    {
        private sealed class Fixture
        {
            public FurnitureService Service;
            public PlayerSave Save;
            public Wallet Wallet;
            public int Persists;
            public int Changes;
            public int Tables = 3;
            public RestaurantConfig Config;
        }

        private static Fixture Make(long coin = 10000, Func<bool> persist = null, int plantMax = 5,
            Func<string, Task<FurnitureStatus>> pay = null)
        {
            var save = new PlayerSave();
            var wallet = new Wallet(save);
            wallet.Grant(CurrencyType.Coin, coin);
            var config = RestaurantTestData.Config();
            config.Furniture.TryGet("plant", out var plant);
            TestData.Edit(plant, so => so.FindProperty("_maxOwned").intValue = plantMax);
            var f = new Fixture { Save = save, Wallet = wallet, Config = config };
            f.Service = new FurnitureService(save, wallet, config, () => f.Tables, persist ?? (() => { f.Persists++; return true; }),
                pay: pay ?? wallet.PayFrom(config, save));
            f.Service.Changed += () => f.Changes++;
            return f;
        }

        private static void AssertNothingChanged(Fixture f, long coin)
        {
            Assert.AreEqual(coin, f.Wallet.Get(CurrencyType.Coin), "coin");
            Assert.AreEqual(0, f.Save.Furniture.Owned.Count, "owned");
            Assert.AreEqual(0, f.Save.Furniture.Placed.Count, "placed");
            Assert.AreEqual(0, f.Persists, "persist");
            Assert.AreEqual(0, f.Changes, "changed");
        }

        private static int IndexOf(Fixture f, string id) => f.Service.Layout().FindIndex(p => p.Def.Id == id);

        [Test]
        public void Buy_EnoughCoin_AddsOwnedAndSpends()
        {
            var f = Make();

            var result = f.Service.BuyAsync("plant", place: false).Sync();

            Assert.AreEqual(FurnitureStatus.Success, result.Status);
            Assert.IsTrue(result.Saved);
            Assert.AreEqual(9800, f.Wallet.Get(CurrencyType.Coin));
            Assert.AreEqual(1, f.Service.OwnedCount("plant"));
            Assert.AreEqual(1, f.Service.StorageCount("plant"));
            Assert.AreEqual(0, f.Service.PlacedCount("plant"));
            Assert.AreEqual((1, 1), (f.Persists, f.Changes));
        }

        [Test]
        public void FurnitureService_Buy_AddsOnlyAfterServerOk()
        {
            var reply = new TaskCompletionSource<FurnitureStatus>();
            Fixture f = null;
            f = Make(pay: async id =>
            {
                var status = await reply.Task;
                f.Save.ReceiveBought(id);
                return status;
            });

            var buying = f.Service.BuyAsync("plant", place: true);
            AssertNothingChanged(f, 10000);

            reply.SetResult(FurnitureStatus.Success);
            Assert.AreEqual(FurnitureStatus.Success, buying.Sync().Status);
            Assert.AreEqual((1, 1), (f.Service.OwnedCount("plant"), f.Service.PlacedCount("plant")));
        }

        // Đi hết đường thật: FurnitureService → FurniturePurchase → LocalGameServer giữ Coin.
        [Test]
        public async Task FurnitureService_ServerRejects_NoFurniture()
        {
            var data = new GameData();
            data.FurniturePrices.Add(new FurniturePriceData { Id = "plant", CoinCost = 200 });
            var rig = await ServerRig.CreateAsync(data);
            rig.Server.State.Coin = 199;
            Fixture f = null;
            var pay = new FurniturePurchase(rig.Server, rig.Gate, state =>
            {
                ServerStateApplier.Apply(f.Save, state);
                return true;
            });
            f = Make(pay: pay.PayAsync);

            // Máy tưởng còn 10000 Coin, server chỉ có 199.
            var refused = await f.Service.BuyAsync("plant", place: true);

            Assert.AreEqual(FurnitureStatus.NotEnoughCurrency, refused.Status);
            AssertNothingChanged(f, 10000);

            rig.Server.State.Coin = 500;
            Assert.AreEqual(FurnitureStatus.Success, (await f.Service.BuyAsync("plant", place: true)).Status);
            Assert.AreEqual((300L, 300L, 1), (rig.Server.State.Coin, f.Wallet.Get(CurrencyType.Coin), f.Service.OwnedCount("plant")));
        }

        // Đã được tặng 1, trần 1, vẫn có món đã trả tiền từ lượt mất phản hồi: món đã mua luôn được nhận, chỉ chặn mua tiếp.
        [Test]
        public void BoughtItem_AboveMaxOwned_IsStillReceived_ThenBuyIsBlocked()
        {
            var f = Make(plantMax: 1);
            Assert.IsTrue(f.Service.Grant("plant"));

            f.Save.ReceiveBought("plant");

            Assert.AreEqual(2, f.Service.OwnedCount("plant"));
            Assert.AreEqual(FurnitureStatus.MaxOwned, f.Service.CheckBuy("plant"));
        }

        [Test]
        public void Buy_NotEnoughCoin_ChangesNothing()
        {
            var f = Make(coin: 199);

            var result = f.Service.BuyAsync("plant", place: true).Sync();

            Assert.AreEqual(FurnitureStatus.NotEnoughCurrency, result.Status);
            Assert.IsFalse(result.Saved);
            AssertNothingChanged(f, 199);
        }

        [Test]
        public void Buy_AtMaxOwned_Rejected()
        {
            var f = Make();
            for (var i = 0; i < 5; i++) Assert.AreEqual(FurnitureStatus.Success, f.Service.BuyAsync("plant", false).Sync().Status);
            var coin = f.Wallet.Get(CurrencyType.Coin);
            var persists = f.Persists;

            var result = f.Service.BuyAsync("plant", false).Sync();

            Assert.AreEqual(FurnitureStatus.MaxOwned, result.Status);
            Assert.AreEqual(coin, f.Wallet.Get(CurrencyType.Coin));
            Assert.AreEqual(5, f.Service.OwnedCount("plant"));
            Assert.AreEqual(persists, f.Persists);
        }

        [TestCase("nope", FurnitureStatus.UnknownFurniture)]
        [TestCase("", FurnitureStatus.UnknownFurniture)]
        [TestCase("table", FurnitureStatus.Functional)]
        [TestCase("kitchen", FurnitureStatus.Functional)]
        public void Buy_UnknownOrFunctionalId_Rejected(string id, FurnitureStatus expected)
        {
            var f = Make();

            Assert.AreEqual(expected, f.Service.BuyAsync(id, true).Sync().Status);
            AssertNothingChanged(f, 10000);
        }

        [Test]
        public void Buy_PersistFails_StillAppliedAndSavedFalse()
        {
            var f = Make(persist: () => false);

            var result = f.Service.BuyAsync("plant", true).Sync();

            Assert.AreEqual(FurnitureStatus.Success, result.Status);
            Assert.IsFalse(result.Saved);
            Assert.AreEqual(9800, f.Wallet.Get(CurrencyType.Coin));
            Assert.AreEqual(1, f.Service.PlacedCount("plant"));
        }

        [Test]
        public void BuyAndPlace_PlacesAtFreeCell_InStorageWhenFloorFull()
        {
            var f = Make(coin: 1000000, plantMax: 200);
            var result = f.Service.BuyAsync("plant", place: true).Sync();
            Assert.AreEqual(FurnitureStatus.Success, result.Status);
            var plant = f.Service.Layout().Find(p => p.Def.Id == "plant");
            Assert.AreEqual((4, 4), (plant.Col, plant.Row), "ô trống gần tâm sàn 10×10 nhất");
            Assert.AreEqual((1, 0), (f.Service.PlacedCount("plant"), f.Service.StorageCount("plant")));

            // Lấp mọi ô còn trống bằng chậu cây (đã mua đủ), rồi mua thêm một chậu.
            var layout = f.Service.Layout();
            f.Config.Furniture.TryGet("plant", out var def);
            for (var row = 0; row < FurnitureLayout.Size + FurnitureLayout.YardDepth; row++)
                for (var col = -FurnitureLayout.KitchenCols; col < FurnitureLayout.Size + FurnitureLayout.YardDepth; col++)
                    if (FurnitureLayout.CanPlace(layout, f.Config, def, col, row, 0)) layout.Add(new PlacedFurniture(def, 0, col, row, 0));
            var plants = 0;
            f.Save.Furniture.Placed.Clear();
            foreach (var p in layout)
            {
                f.Save.Furniture.Placed.Add(new FurniturePlacement { DefId = p.Def.Id, Index = p.Index, Col = p.Col, Row = p.Row, Rotation = p.Rotation });
                if (p.Def == def) plants++;
            }

            f.Save.Furniture.Owned.Clear();
            f.Save.Furniture.Owned.Add(new FurnitureOwned { DefId = "plant", Count = plants });
            var coin = f.Wallet.Get(CurrencyType.Coin);

            var full = f.Service.BuyAsync("plant", place: true).Sync();

            Assert.AreEqual(FurnitureStatus.NoRoom, full.Status);
            Assert.AreEqual(coin - 200, f.Wallet.Get(CurrencyType.Coin), "vẫn mua được, vào kho");
            Assert.AreEqual(1, f.Service.StorageCount("plant"));
        }

        [Test]
        public void Place_FromStorage_UsesOwnedMinusPlaced()
        {
            var f = Make();
            f.Service.BuyAsync("plant", false).Sync();
            f.Service.BuyAsync("plant", false).Sync();

            var first = f.Service.Place("plant");
            var second = f.Service.Place("plant");
            var third = f.Service.Place("plant");

            Assert.AreEqual(FurnitureStatus.Success, first.Status);
            Assert.AreEqual(FurnitureStatus.Success, second.Status);
            Assert.AreEqual(FurnitureStatus.NoneInStorage, third.Status);
            Assert.AreEqual(2, f.Service.PlacedCount("plant"));
        }

        [Test]
        public void Place_WhenStorageEmpty_Rejected()
        {
            var f = Make();

            Assert.AreEqual(FurnitureStatus.NoneInStorage, f.Service.Place("plant").Status);
            Assert.AreEqual(FurnitureStatus.UnknownFurniture, f.Service.Place("nope").Status);
            Assert.AreEqual(FurnitureStatus.Functional, f.Service.Place("table").Status);
            AssertNothingChanged(f, 10000);
        }

        [Test]
        public void Move_ToValidCell_Persists()
        {
            var f = Make();
            f.Service.BuyAsync("plant", true).Sync();
            var persists = f.Persists;
            var index = IndexOf(f, "plant");

            var result = f.Service.Move(index, 5, 1);

            Assert.AreEqual(FurnitureStatus.Success, result.Status);
            var plant = f.Service.Layout().Find(p => p.Def.Id == "plant");
            Assert.AreEqual((5, 1), (plant.Col, plant.Row));
            Assert.AreEqual(persists + 1, f.Persists);
            Assert.IsTrue(f.Save.Furniture.Placed.Exists(p => p.DefId == "plant" && p.Col == 5 && p.Row == 1));
        }

        [Test]
        public void Move_FunctionalPiece_IsSavedAndKept()
        {
            var f = Make();

            var kitchen = IndexOf(f, "kitchen");
            Assert.AreEqual(FurnitureStatus.Success, f.Service.Move(kitchen, -3, 2).Status); // vẫn trong phòng bếp

            var moved = f.Service.Layout().Find(p => p.Def.Id == "kitchen");
            Assert.AreEqual((-3, 2), (moved.Col, moved.Row));
        }

        [Test]
        public void Move_ToInvalidCell_Rejected_KeepsOld()
        {
            var f = Make();
            f.Service.BuyAsync("plant", true).Sync();
            var before = f.Service.Layout().Find(p => p.Def.Id == "plant");
            var persists = f.Persists;
            var changes = f.Changes;

            var onTable = f.Service.Move(IndexOf(f, "plant"), 4, 3); // bàn 1
            var outside = f.Service.Move(IndexOf(f, "plant"), FurnitureLayout.Size + FurnitureLayout.YardDepth, 0);
            var door = f.Service.Move(IndexOf(f, "plant"), 3, 0); // lối vào

            Assert.AreEqual(FurnitureStatus.InvalidPlacement, onTable.Status);
            Assert.AreEqual(FurnitureStatus.InvalidPlacement, outside.Status);
            Assert.AreEqual(FurnitureStatus.InvalidPlacement, door.Status);
            var after = f.Service.Layout().Find(p => p.Def.Id == "plant");
            Assert.AreEqual((before.Col, before.Row), (after.Col, after.Row));
            Assert.AreEqual((persists, changes), (f.Persists, f.Changes));
        }

        [Test]
        public void Rotate_Valid_TogglesRotation()
        {
            var f = Make();
            f.Service.BuyAsync("shelf", true).Sync();
            Assert.AreEqual(FurnitureStatus.Success, f.Service.Move(IndexOf(f, "shelf"), 7, 1).Status); // chỗ trống, xoay không chạm gì
            var index = IndexOf(f, "shelf");

            Assert.AreEqual(FurnitureStatus.Success, f.Service.Rotate(index).Status);
            Assert.AreEqual(1, f.Service.Layout().Find(p => p.Def.Id == "shelf").Rotation);
            Assert.AreEqual(FurnitureStatus.Success, f.Service.Rotate(IndexOf(f, "shelf")).Status);
            Assert.AreEqual(0, f.Service.Layout().Find(p => p.Def.Id == "shelf").Rotation);
        }

        [Test]
        public void Rotate_Invalid_KeepsPlacement()
        {
            var f = Make();
            f.Service.BuyAsync("shelf", true).Sync();
            Assert.AreEqual(FurnitureStatus.Success, f.Service.Move(IndexOf(f, "shelf"), 4, FurnitureLayout.Size + FurnitureLayout.YardDepth - 1).Status);
            var persists = f.Persists;

            var result = f.Service.Rotate(IndexOf(f, "shelf")); // 1×2 tràn hàng 10

            Assert.AreEqual(FurnitureStatus.InvalidPlacement, result.Status);
            Assert.AreEqual(0, f.Service.Layout().Find(p => p.Def.Id == "shelf").Rotation);
            Assert.AreEqual(persists, f.Persists);
        }

        [Test]
        public void Store_Decor_ReturnsToStorage_LosesPoints()
        {
            var f = Make();
            f.Service.BuyAsync("shelf", true).Sync();
            Assert.AreEqual(5, f.Service.DecorPoints);

            var result = f.Service.Store(IndexOf(f, "shelf"));

            Assert.AreEqual(FurnitureStatus.Success, result.Status);
            Assert.AreEqual(0, f.Service.DecorPoints);
            Assert.AreEqual((0, 1), (f.Service.PlacedCount("shelf"), f.Service.StorageCount("shelf")));
        }

        [Test]
        public void Store_Functional_Rejected()
        {
            var f = Make();

            Assert.AreEqual(FurnitureStatus.Functional, f.Service.Store(IndexOf(f, "kitchen")).Status);
            Assert.AreEqual(FurnitureStatus.UnknownFurniture, f.Service.Store(99).Status);
            AssertNothingChanged(f, 10000);
        }

        [Test]
        public void StoreAllDecor_LeavesFunctionalInPlace()
        {
            var f = Make();
            f.Service.BuyAsync("plant", true).Sync();
            f.Service.BuyAsync("shelf", true).Sync();
            var functional = f.Service.Layout().FindAll(p => p.Def.IsFunctional).Count;

            var result = f.Service.StoreAllDecor();

            Assert.AreEqual(FurnitureStatus.Success, result.Status);
            Assert.AreEqual(functional, f.Service.Layout().Count);
            Assert.AreEqual(0, f.Service.DecorPoints);
            Assert.AreEqual(1, f.Service.StorageCount("plant"));
        }

        [Test]
        public void StoreAllDecor_WhenNoneDecor_ReturnsNone()
        {
            var f = Make();

            Assert.AreEqual(FurnitureStatus.NothingToStore, f.Service.StoreAllDecor().Status);
            AssertNothingChanged(f, 10000);
        }

        [Test]
        public void DecorPoints_SumsPlaced_SumsAll()
        {
            var f = Make(coin: 100000);
            for (var i = 0; i < 5; i++) f.Service.BuyAsync("plant", true).Sync();
            Assert.AreEqual(15, f.Service.DecorPoints);

            for (var i = 0; i < 5; i++) f.Service.BuyAsync("shelf", true).Sync();

            Assert.AreEqual(40, f.Service.DecorPoints, "5 chậu + 5 kệ = 40, dưới trần 100");
        }

        [Test]
        public void Changed_FiresOnEveryMutation_AndOnRefresh()
        {
            var f = Make();
            f.Service.BuyAsync("plant", true).Sync();
            f.Service.Move(IndexOf(f, "plant"), 5, 1);
            f.Service.Rotate(IndexOf(f, "plant"));
            f.Service.Store(IndexOf(f, "plant"));
            f.Service.Place("plant");
            f.Service.StoreAllDecor();
            Assert.AreEqual(6, f.Changes);

            f.Service.Refresh();

            Assert.AreEqual(7, f.Changes);
        }

        [Test]
        public void Layout_ReadsSaveEachTime()
        {
            var f = Make();
            f.Save.Furniture.Owned.Add(new FurnitureOwned { DefId = "shelf", Count = 1 });
            f.Save.Furniture.Placed.Add(new FurniturePlacement { DefId = "shelf", Index = 0, Col = 5, Row = 6, Rotation = 1 });

            var shelf = f.Service.Layout().Find(p => p.Def.Id == "shelf");

            Assert.AreEqual((5, 6, 1), (shelf.Col, shelf.Row, shelf.Rotation));
            Assert.AreEqual(5, f.Service.DecorPoints);

            f.Save.Furniture.Placed.Clear();
            Assert.AreEqual(0, f.Service.DecorPoints);
            Assert.IsFalse(f.Service.Layout().Exists(p => p.Def.Id == "shelf"));
        }

        [Test]
        public void Commit_KeepsPlacementsOfUnknownDefinitions()
        {
            var f = Make();
            f.Save.Furniture.Placed.Add(new FurniturePlacement { DefId = "removed_item", Index = 0, Col = 5, Row = 5 });

            f.Service.BuyAsync("plant", true).Sync();

            Assert.IsTrue(f.Save.Furniture.Placed.Exists(p => p.DefId == "removed_item"));
        }

        [Test]
        public void Layout_TableCountChange_AddsTableWithoutService()
        {
            var f = Make();
            Assert.AreEqual(3, f.Service.Layout().FindAll(p => p.Def.Id == "table").Count);

            f.Tables = 5;

            var tables = f.Service.Layout().FindAll(p => p.Def.Id == "table");
            Assert.AreEqual(5, tables.Count);
            Assert.IsTrue(tables.Exists(t => t.Index == 4 && (t.Col, t.Row) == (3, 6)));
        }
    

        // Review S4: handler Changed ném lỗi không được làm Mua/Đặt hỏng (SafeInvoke), và tiền/save vẫn đúng.
        [Test]
        public void Buy_WithThrowingChangedHandler_StillSucceeds()
        {
            var f = Make();
            f.Service.Changed += () => throw new InvalidOperationException("boom");
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            try
            {
                var result = f.Service.BuyAsync("plant", place: true).Sync();
                Assert.AreEqual(FurnitureStatus.Success, result.Status);
                Assert.AreEqual(1, f.Service.OwnedCount("plant"));
            }
            finally
            {
                UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
            }
        }
    }
}
