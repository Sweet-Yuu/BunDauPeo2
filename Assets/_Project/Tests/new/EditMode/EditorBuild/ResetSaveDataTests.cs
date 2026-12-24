using System;
using System.IO;
using BunDauPeo.Boot;
using BunDauPeo.Core;
using BunDauPeo.EditorTools;
using BunDauPeo.Rules;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    public class ResetSaveDataTests
    {
        private string _dir;
        private string _path;
        private SaveService _service;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(_dir);
            _path = Path.Combine(_dir, "save.json");
            _service = new SaveService(_path);
            _service.Save(new PlayerSave());
        }

        [TearDown]
        public void TearDown()
        {
            // Run_Confirmed_WithLiveSession...: ResetToDefaults đưa GameLanguage.Current về En.
            GameLanguage.Current = Language.Vi;
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        [Test]
        public void Run_NotConfirmed_DeletesNothing()
        {
            var asked = false;
            Assert.IsFalse(ResetSaveData.Run(() => { asked = true; return false; }, _service, null));
            Assert.IsTrue(asked);
            Assert.IsTrue(File.Exists(_path));
        }

        [Test]
        public void Run_Confirmed_DeletesTheSave()
        {
            Assert.IsTrue(ResetSaveData.Run(() => true, _service, null));
            Assert.IsFalse(File.Exists(_path));
        }

        [Test]
        public void Run_Confirmed_WithLiveSession_ResetsItToDefaults()
        {
            var a = TestData.Character("a");
            var config = TestData.Config(new[] { new CurrencyAmount(CurrencyType.Coin, 500) }, a);
            var live = new GameSession(_service, TestData.Catalog(a), config);
            live.Wallet.Grant(CurrencyType.Coin, 200);

            Assert.IsTrue(ResetSaveData.Run(() => true, _service, live));

            Assert.AreEqual(0, live.Wallet.Get(CurrencyType.Coin), "StartingCoin comes with the server state");
        }

        [Test]
        public void Reset_ClearsFurniture()
        {
            var a = TestData.Character("a");
            var config = TestData.Config(new[] { new CurrencyAmount(CurrencyType.Coin, 500) }, a);
            var live = new GameSession(_service, TestData.Catalog(a), config);
            live.Save.Furniture.Owned.Add(new FurnitureOwned { DefId = "plant", Count = 2 });
            live.Save.Furniture.Placed.Add(new FurniturePlacement { DefId = "plant", Index = 0, Col = 4, Row = 5 });

            Assert.IsTrue(ResetSaveData.Run(() => true, _service, live));

            Assert.AreEqual(0, live.Save.Furniture.Owned.Count);
            Assert.AreEqual(0, live.Save.Furniture.Placed.Count);
        }

        [Test]
        public void Reset_ClearsPlayerExpCharacterLevelsItemsMailsPendingCoin()
        {
            var a = TestData.Character("a");
            var config = TestData.Config(new[] { new CurrencyAmount(CurrencyType.Coin, 500) }, a);
            var live = new GameSession(_service, TestData.Catalog(a), config);
            live.Save.PlayerExp = 77;
            live.Save.CharacterLevels.Add(new CharacterLevelEntry { CharacterId = "a", Level = 5 });
            live.Save.Items.Add(new ItemCount("item_farm", 9));
            live.Save.RewardMails.Add(new RewardMail { Id = "m1" });
            live.Wallet.AddPendingCoin(9);

            Assert.IsTrue(ResetSaveData.Run(() => true, _service, live));

            Assert.AreEqual(0, live.Save.PlayerExp);
            Assert.AreEqual(0, live.Save.CharacterLevels.Count);
            Assert.AreEqual((0, 0), (live.Save.Items.Count, live.Save.RewardMails.Count));
            Assert.AreEqual(0, live.Wallet.PendingCoin);
        }

        // D-005: sao màn (bản chép của server, Combat 2) cũng bị xoá ở máy.
        [Test]
        public void Reset_ClearsStageStars()
        {
            var a = TestData.Character("a");
            var config = TestData.Config(new[] { new CurrencyAmount(CurrencyType.Coin, 500) }, a);
            var live = new GameSession(_service, TestData.Catalog(a), config);
            live.Save.StageStars.Add(new StageStar { Id = "s1", Stars = 3 });

            Assert.IsTrue(ResetSaveData.Run(() => true, _service, live));

            Assert.IsEmpty(live.Save.StageStars);
        }

        // D-005: trận thắng chờ gửi cũng bị xoá, nếu không lần mở sau gửi thưởng cũ vào save mới.
        [Test]
        public void ResetSave_ClearsUnsentWin()
        {
            var a = TestData.Character("king");
            var live = new GameSession(_service, TestData.Catalog(a), TestData.Config(new[] { new CurrencyAmount(CurrencyType.Coin, 500) }, a));
            live.Save.UnsentWin = new UnsentWin { Ticket = "t1", Moves = { new ChessMove { To = 3 } } };
            Assert.IsTrue(live.Persist());

            Assert.IsTrue(ResetSaveData.Run(() => true, _service, live));

            Assert.AreEqual("", live.Save.UnsentWin.Ticket);
            Assert.IsEmpty(live.Save.UnsentWin.Moves);
            Assert.AreEqual("", _service.Load().UnsentWin.Ticket, "on disk too");
        }

        // D-005: đội hình trận cờ (Trận cờ, Task 8) cũng bị xoá, cả trong màn Đội hình đang giữ bản nháp.
        [Test]
        public void ResetSave_ClearsFormation()
        {
            var a = TestData.Character("king");
            var config = TestData.Config(new[] { new CurrencyAmount(CurrencyType.Coin, 500) }, a);
            var live = new GameSession(_service, TestData.Catalog(a), config);
            live.Save.Formation.Add(new ChessPlacement { CharacterId = "king", Cell = 3 });

            Assert.IsTrue(ResetSaveData.Run(() => true, _service, live));

            Assert.IsEmpty(live.Save.Formation);
        }

        // Review O1 mục 1: chế độ UGS mà chưa có session (chưa Play, hay còn ở Tiêu đề) không với tới save trên server; chỉ xoá bản đệm
        // thì Play lại tiến độ về như cũ (D-005). Từ chối, báo cần vào game, không hỏi và không xoá gì.
        [Test]
        public void Run_UgsWithoutSession_RefusesAndDeletesNothing()
        {
            var asked = false;
            var told = 0;
            Assert.IsFalse(ResetSaveData.Run(() => { asked = true; return true; }, _service, null, useUgs: true, needsPlay: () => told++));
            Assert.IsFalse(asked, "nothing to confirm");
            Assert.AreEqual(1, told, "tells the user to enter the game first");
            Assert.IsTrue(File.Exists(_path), "the cache is kept");
        }
    }
}
