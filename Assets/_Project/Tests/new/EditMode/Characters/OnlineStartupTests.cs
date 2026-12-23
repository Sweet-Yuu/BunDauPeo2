using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BunDauPeo.Boot;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BunDauPeo.Tests
{
    public class OnlineStartupTests
    {
        private string _dir;
        private GameObject _host;
        private LocalGameServer _server;
        private OnlineStartup _startup;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(_dir);
            _host = new GameObject("OnlineStartupTests");
            var data = new GameData
            {
                NewGame = new NewGameData { StartingGem = 300, StartingCoin = 500, StarterCharacterIds = { "a" } },
                Stamina = new StaminaData { Max = 100, RegenSeconds = 300 },
                FurniturePrices = { new FurniturePriceData { Id = "plant", CoinCost = 200 } },
            };
            _server = new LocalGameServer(data);
            var a = TestData.Character("a");
            _startup = new OnlineStartup(_server, new ServerTime(), Path.Combine(_dir, "save.json"),
                TestData.Catalog(a), TestData.Config(new[] { new CurrencyAmount(CurrencyType.Coin, 500) }, a),
                TestData.GachaCatalog(TestData.Banner("b", a)), RestaurantTestData.Config(), CombatTestData.Config(),
                ScriptableObject.CreateInstance<StarConfig>(), data, _host);
            ServiceLocator.Clear();
            _startup.RegisterBase();
        }

        [TearDown]
        public void TearDown()
        {
            ServiceLocator.Clear();
            UnityEngine.Object.DestroyImmediate(_host);
            GameLanguage.Current = Language.Vi;
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        // Review Focus 3: save đợt 1 thật (Gem 5000, nhân vật gacha x trong owned, đội, nhân viên, avatar) mở bằng bản đợt 2.
        [Test]
        public async Task Start_Phase1Save_ServerFieldsFromState_PrunesUnowned()
        {
            var old = new PlayerSave();
            old.Balances.Add(new CurrencyAmount(CurrencyType.Coin, 50));
            old.Balances.Add(new CurrencyAmount(CurrencyType.Gem, 5000));
            old.OwnedCharacterIds.AddRange(new[] { "a", "x" });
            old.BattleTeam.AddRange(new[] { "a", "x" });
            old.RestaurantCast.Add("x");
            old.RestaurantCastCustomized = true;
            old.AvatarCharacterId = "x";
            await _server.SignInAsync();
            await _server.UploadSaveAsync(JsonUtility.ToJson(old));

            Assert.AreEqual(OnlineStatus.Ok, await _startup.StartAsync());

            var save = _startup.Session.Save;
            Assert.AreEqual(300, ServiceLocator.Get<Wallet>().Get(CurrencyType.Gem), "Gem comes from state, not the old save");
            CollectionAssert.AreEqual(new[] { "a" }, save.OwnedCharacterIds, "x is not owned by the server");
            CollectionAssert.AreEqual(new[] { "a" }, save.BattleTeam);
            Assert.AreEqual(0, save.RestaurantCast.Count, "x is pruned from the cast too");
            Assert.AreEqual("", save.AvatarCharacterId);
            Assert.AreEqual(500, ServiceLocator.Get<Wallet>().Get(CurrencyType.Coin), "Coin comes from state too, not the old save");
        }

        // Save cũ có 6 nhân viên (ô nâng cấp tới 3 mỗi vai): di trú sang cast giữ đủ 6 id (không mất ai), nhưng quán chỉ hiện MaxCast người đầu.
        [Test]
        public async Task Start_OldSaveWithSixStaff_MigratesToCast_KeepsAllIds_ShowsMaxCast()
        {
            var ids = new[] { "s1", "s2", "s3", "s4", "s5", "s6" };
            var data = new GameData
            {
                NewGame = new NewGameData { StartingGem = 300 },
                Stamina = new StaminaData { Max = 100, RegenSeconds = 300 },
            };
            data.NewGame.StarterCharacterIds.AddRange(ids);
            var server = new LocalGameServer(data);
            var characters = new CharacterDefinition[ids.Length];
            for (var i = 0; i < ids.Length; i++) characters[i] = TestData.Character(ids[i]);
            var restaurantConfig = RestaurantTestData.Config();
            var startup = new OnlineStartup(server, new ServerTime(), Path.Combine(_dir, "trim.json"),
                TestData.Catalog(characters), TestData.Config(new[] { new CurrencyAmount(CurrencyType.Coin, 500) }, characters),
                TestData.GachaCatalog(TestData.Banner("b", characters)), restaurantConfig, CombatTestData.Config(),
                ScriptableObject.CreateInstance<StarConfig>(), data, _host);
            ServiceLocator.Clear();
            startup.RegisterBase();

            var json = JsonUtility.ToJson(new PlayerSave { OwnedCharacterIds = ids.ToList() });
            json = json.Replace("\"Staff\":[]", "\"Staff\":[" + string.Join(",", ids.Select(id => "{\"CharacterId\":\"" + id + "\",\"Role\":0}")) + "]");
            await server.SignInAsync();
            await server.UploadSaveAsync(json);

            Assert.AreEqual(OnlineStatus.Ok, await startup.StartAsync());

            var save = startup.Session.Save;
            CollectionAssert.AreEqual(ids, save.RestaurantCast, "không mất ai");
            Assert.AreEqual(0, save.Staff.Count);
            Assert.AreEqual(restaurantConfig.MaxCast, startup.Session.Roster.GetCast(restaurantConfig.MaxCast).Count);
        }

        [Test]
        public async Task Start_NewPlayer_GemAndCoinFromServer()
        {
            Assert.AreEqual(OnlineStatus.Ok, await _startup.StartAsync());

            Assert.AreEqual(300, ServiceLocator.Get<Wallet>().Get(CurrencyType.Gem), "granted once, by the server");
            Assert.AreEqual(500, ServiceLocator.Get<Wallet>().Get(CurrencyType.Coin));
            Assert.IsTrue(ServiceLocator.Get<Roster>().IsOwned("a"), "starter from server state");
        }

        // Coin trừ trên server, món nằm trong save: mua xong phải lên server ngay, không chờ gộp lượt 5 giây.
        [Test]
        public async Task BuyFurniture_UploadsSaveAtOnce()
        {
            Assert.AreEqual(OnlineStatus.Ok, await _startup.StartAsync());

            var bought = await _startup.Restaurant.Furniture.BuyAsync("plant", false);

            Assert.AreEqual(FurnitureStatus.Success, bought.Status);
            Assert.AreEqual(300, _server.State.Coin);
            StringAssert.Contains("\"plant\"", _server.StoredSave);
        }

        [Test]
        public async Task Bootstrap_RegistersLevelServices()
        {
            Assert.AreEqual(OnlineStatus.Ok, await _startup.StartAsync());

            Assert.IsNotNull(ServiceLocator.Get<PlayerLevelService>());
            Assert.IsNotNull(ServiceLocator.Get<CharacterLevelService>());
            Assert.IsNotNull(ServiceLocator.Get<LevelConfig>());
        }

        [Test]
        public async Task Start_DataHashMismatch_LogsWarning_StillStarts()
        {
            _server.DataHash = "not-the-same";
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("differs"));

            Assert.AreEqual(OnlineStatus.Ok, await _startup.StartAsync());
            Assert.IsTrue(_startup.IsStarted);
        }

        [Test]
        public async Task Shutdown_ThenStart_RebuildsFromServer()
        {
            Assert.AreEqual(OnlineStatus.Ok, await _startup.StartAsync());
            Assert.IsTrue(_startup.IsStarted);
            Assert.AreEqual(500, ServiceLocator.Get<Wallet>().Get(CurrencyType.Coin), "empty server = new game");

            var session = _startup.Session;
            _server.State.Coin += 200;
            session.ApplyServerState(_server.State);
            await _server.UploadSaveAsync(JsonUtility.ToJson(session.Save));
            // Đổi sau lần đẩy và chỉ ghi bản đệm: dựng lại phải lấy bản server, không lấy bộ nhớ hay bản đệm.
            session.Wallet.Grant(CurrencyType.Coin, 1000);
            session.Persist();

            _startup.Shutdown();
            Assert.IsFalse(_startup.IsStarted);
            Assert.IsNull(_startup.Session);
            Assert.Throws<InvalidOperationException>(() => ServiceLocator.Get<Wallet>());
            Assert.AreSame(_startup, ServiceLocator.Get<IGameStarter>(), "base services stay registered");
            Assert.AreSame(_server, ServiceLocator.Get<IGameServer>());
            Assert.IsNotNull(ServiceLocator.Get<ServerTime>());

            Assert.AreEqual(OnlineStatus.Ok, await _startup.StartAsync());
            Assert.AreEqual(700, ServiceLocator.Get<Wallet>().Get(CurrencyType.Coin));
            Assert.AreNotSame(session, _startup.Session);
            Assert.AreEqual(1, _host.GetComponents<RestaurantRunner>().Length);
            Assert.AreEqual(2, _server.BootstrapCalls, "each start asks the server again");
        }

        // Review O1 mục 4: UGS xoá dữ liệu (ResetPlayer) rồi mới xoá tài khoản; bước sau lỗi thì server đã trống mà tài khoản còn.
        // Save trong bộ nhớ phải được đẩy lại ngay, kẻo tắt app lúc đó thì mở lại cùng ID là game mới.
        [Test]
        public async Task DeleteAccount_FailsAfterServerWiped_PushesSaveAgain()
        {
            Assert.AreEqual(OnlineStatus.Ok, await _startup.StartAsync());
            await _startup.Sync.FlushAsync();
            Assert.IsNotNull(_server.StoredSave, "the new game is on the server");

            _server.Seed(null);
            _server.FailNextOn(nameof(IGameServer.DeleteAccountAsync), OnlineStatus.NetworkError);
            Assert.AreEqual(OnlineStatus.NetworkError, await ServiceLocator.Get<AccountDeleter>().DeleteAsync());
            Assert.IsTrue(_startup.IsStarted, "the game keeps running");

            await _startup.Sync.FlushAsync();
            Assert.IsNotNull(_server.StoredSave, "the save is pushed back");
        }
    }
}
