using System;
using System.Collections.Generic;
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
        private GameData _data;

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
            _data = data;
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

        // Tải save lỗi rồi Thử lại: máy khác có thể vừa chơi, nên state cũng phải lấy lại.
        [Test]
        public async Task SaveLoadFails_RetryTakesFreshState()
        {
            _server.FailNextOn(nameof(IGameServer.LoadSaveAsync), OnlineStatus.NetworkError);
            Assert.AreEqual(OnlineStatus.NetworkError, await _startup.StartAsync());
            _server.State.Coin = 123;

            Assert.AreEqual(OnlineStatus.Ok, await _startup.StartAsync());

            Assert.AreEqual(123, ServiceLocator.Get<Wallet>().Get(CurrencyType.Coin));
        }

        // Thắng trận, mất mạng rồi tắt game (user chốt 2026-12-24 "Có, gửi lại"): mở lại thì gửi, thưởng đúng một lần.
        // Trả về Gem của server trước khi gửi; máy đã đóng game với trận chờ gửi trên đĩa.
        private async Task<(OnlineStartup startup, LocalGameServer server, long gem)> CloseWithUnsentWin(Action<List<ChessMove>> edit = null)
        {
            var data = ChessTestData.Data();
            var stage = ChessTestData.EasyStage("s1");
            stage.StaminaCost = 10;
            stage.FirstClear = new RewardData { Gem = 100 };
            stage.Repeat = new RewardData { Gem = 10 };
            data.Stages = new List<StageData> { stage };
            data.Stamina = new StaminaData { Max = 100, RegenSeconds = 300 };
            var team = ChessTestData.Team();
            data.NewGame = new NewGameData { StartingGem = 300, StarterCharacterIds = team.Select(t => t.CharacterId).ToList() };
            var heroes = data.NewGame.StarterCharacterIds.Select(id => TestData.Character(id)).ToArray();
            var server = new LocalGameServer(data);
            var startup = new OnlineStartup(server, new ServerTime(), Path.Combine(_dir, "win.json"),
                TestData.Catalog(heroes), TestData.Config(new[] { new CurrencyAmount(CurrencyType.Coin, 500) }, heroes),
                TestData.GachaCatalog(TestData.Banner("b", heroes)), RestaurantTestData.Config(), CombatTestData.Config(),
                ScriptableObject.CreateInstance<StarConfig>(), data, _host);
            ServiceLocator.Clear();
            startup.RegisterBase();
            Assert.AreEqual(OnlineStatus.Ok, await startup.StartAsync());

            var enter = await server.EnterStageAsync("enter", "s1", team, ChessReplay.DataMark(data));
            Assert.AreEqual((int)CommandCode.Ok, enter.Value.Code, "setup: entered");
            var battle = server.State.PendingBattle;
            var game = ChessTestData.PlayOut(data, stage, battle.Team, battle.Seed);
            Assert.AreEqual(ChessReplayStatus.Won, ChessReplay.Run(data, stage, battle.Team, battle.Seed, game.PlayerMoves).Status, "setup: won");
            edit?.Invoke(game.PlayerMoves);
            startup.Session.Save.UnsentWin = new UnsentWin { Ticket = server.State.PendingTicket, Moves = game.PlayerMoves };
            Assert.IsTrue(startup.Session.Persist());
            await startup.Sync.FlushAsync();
            startup.Shutdown();
            return (startup, server, server.State.Gem);
        }

        private static void AssertPaidOnce(OnlineStartup startup, LocalGameServer server, long gem, string label)
        {
            Assert.AreEqual((gem + 110, gem + 110), (server.State.Gem, ServiceLocator.Get<Wallet>().Get(CurrencyType.Gem)), label);
            CollectionAssert.AreEqual(new[] { "s1" }, startup.Session.Save.ClearedStages, label);
            Assert.AreEqual("", startup.Session.Save.UnsentWin.Ticket, label);
        }

        [Test]
        public async Task UnsentWin_SentOnNextStart_PaidOnce()
        {
            var (startup, server, gem) = await CloseWithUnsentWin();

            for (var restart = 0; restart < 2; restart++)
            {
                Assert.AreEqual(OnlineStatus.Ok, await startup.StartAsync());
                AssertPaidOnce(startup, server, gem, $"restart {restart}");
                startup.Shutdown();
            }
        }

        // Vẫn mất mạng, hoặc server đã trao mà trả lời mất: Tiêu đề hiện Thử lại, chưa vào game nên bản đệm chưa bị ghi đè.
        [Test]
        public async Task UnsentWin_NetworkLost_RetryPaysOnce([Values] bool serverGotIt)
        {
            var (startup, server, gem) = await CloseWithUnsentWin();
            if (serverGotIt) server.LoseNextReply();
            else server.FailNextOn(nameof(IGameServer.CompleteStageAsync), OnlineStatus.NetworkError);

            Assert.AreEqual(OnlineStatus.NetworkError, await startup.StartAsync());
            Assert.AreEqual(OnlineStatus.Ok, await startup.StartAsync());

            AssertPaidOnce(startup, server, gem, "after retry");
        }

        // Server lỗi ở đúng lệnh này không được khoá người chơi ngoài cửa; trận vẫn nằm chờ lần mở sau.
        [Test]
        public async Task UnsentWin_ServerError_EntersGame_PaidNextStart()
        {
            var (startup, server, gem) = await CloseWithUnsentWin();
            server.FailNextOn(nameof(IGameServer.CompleteStageAsync), OnlineStatus.ServerError);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("unsent win"));

            Assert.AreEqual(OnlineStatus.Ok, await startup.StartAsync());
            Assert.AreEqual(gem, server.State.Gem);
            Assert.AreNotEqual("", startup.Session.Save.UnsentWin.Ticket);

            startup.Shutdown();
            Assert.AreEqual(OnlineStatus.Ok, await startup.StartAsync());
            AssertPaidOnce(startup, server, gem, "next start");
        }

        // Máy khác giành phiên giữa Bootstrap và lúc gửi: lệnh chưa chạy nên không được bỏ trận.
        [Test]
        public async Task UnsentWin_OtherDeviceTookSession_Kept_PaidNextStart()
        {
            var (startup, server, gem) = await CloseWithUnsentWin();
            server.LoadGate = new TaskCompletionSource<bool>();
            var starting = startup.StartAsync();
            server.SimulateOtherDeviceBootstrap();
            var gate = server.LoadGate;
            server.LoadGate = null;
            gate.SetResult(true);

            Assert.AreEqual(OnlineStatus.Ok, await starting);
            Assert.AreEqual(gem, server.State.Gem);
            Assert.AreNotEqual("", startup.Session.Save.UnsentWin.Ticket);

            startup.Shutdown();
            Assert.AreEqual(OnlineStatus.Ok, await startup.StartAsync());
            AssertPaidOnce(startup, server, gem, "next start");
        }

        // Bản đệm hỏng hoặc bị khoá: chỉ mất trận chờ, vẫn vào được game.
        [Test]
        public async Task UnsentWin_CacheCorrupt_StillEntersGame()
        {
            var (startup, server, gem) = await CloseWithUnsentWin();
            foreach (var file in Directory.GetFiles(_dir, "win.json*")) File.WriteAllText(file, "{broken");

            Assert.AreEqual(OnlineStatus.Ok, await startup.StartAsync());

            Assert.AreEqual((gem, ""), (server.State.Gem, startup.Session.Save.UnsentWin.Ticket));
        }

        // Server không công nhận trận (sai nước, hoặc số liệu đã đổi): bỏ hẳn, không gửi lại mãi. Số liệu đổi thì được hoàn thể lực.
        [Test]
        public async Task UnsentWin_Refused_Dropped([Values] bool outdated)
        {
            var (startup, server, gem) = await CloseWithUnsentWin(moves => moves.Clear());
            if (outdated) server.State.PendingBattle.DataMark = "older";

            Assert.AreEqual(OnlineStatus.Ok, await startup.StartAsync());
            Assert.AreEqual((gem, "", ""), (server.State.Gem, server.State.PendingTicket, startup.Session.Save.UnsentWin.Ticket));
            Assert.AreEqual(outdated ? 100 : 90, startup.Session.Save.Stamina.Current);

            startup.Shutdown();
            server.FailNextOn(nameof(IGameServer.CompleteStageAsync), OnlineStatus.NetworkError);
            Assert.AreEqual(OnlineStatus.Ok, await startup.StartAsync(), "nothing is sent again");
        }

        // Đã vào trận khác (vé mới), Reset hoặc đổi tài khoản: vé cũ không còn khớp thì bỏ, không gửi.
        [Test]
        public async Task UnsentWin_TicketReplaced_Dropped_NothingSent()
        {
            var (startup, server, gem) = await CloseWithUnsentWin();
            server.State.PendingTicket = "newer";
            // Có gửi thì lần mở này lỗi mạng.
            server.FailNextOn(nameof(IGameServer.CompleteStageAsync), OnlineStatus.NetworkError);

            Assert.AreEqual(OnlineStatus.Ok, await startup.StartAsync());

            Assert.AreEqual((gem, "newer"), (server.State.Gem, server.State.PendingTicket));
            Assert.AreEqual("", startup.Session.Save.UnsentWin.Ticket);
        }

        // Server đã trừ Coin và ghi món, trả lời mất, app bị tắt: mở lại phải có món, Coin chỉ trừ một lần. gifted: số món cùng loại đã được tặng.
        [Test]
        public async Task BuyFurniture_ReplyLost_AppClosed_ItemIsThereAfterRestart([Values(0, 1)] int gifted)
        {
            Assert.AreEqual(OnlineStatus.Ok, await _startup.StartAsync());
            for (var i = 0; i < gifted; i++) Assert.IsTrue(_startup.Restaurant.Furniture.Grant("plant"));
            await _startup.Sync.FlushAsync();

            _server.LoseNextReply();
            Assert.AreEqual(FurnitureStatus.Offline, (await _startup.Restaurant.Furniture.BuyAsync("plant", false)).Status);
            Assert.AreEqual(gifted, _startup.Restaurant.Furniture.OwnedCount("plant"), "setup: the client does not know yet");

            for (var restart = 0; restart < 2; restart++)
            {
                _startup.Shutdown();
                Assert.AreEqual(OnlineStatus.Ok, await _startup.StartAsync());
                Assert.AreEqual(gifted + 1, _startup.Restaurant.Furniture.OwnedCount("plant"), $"restart {restart}");
                Assert.AreEqual((300L, 300L), (_server.State.Coin, ServiceLocator.Get<Wallet>().Get(CurrencyType.Coin)));
            }
        }

        // Máy B mua món rồi đẩy save; máy A (đang mở từ trước, state cũ) khởi động lại: món chỉ được tính một lần dù mở lại nhiều lần.
        [Test]
        public async Task TwoDevices_BuyOnOther_ThenRestartHere_ItemCountedOnce()
        {
            Assert.AreEqual(OnlineStatus.Ok, await _startup.StartAsync());
            await _startup.Sync.FlushAsync();
            var hostB = new GameObject("OnlineStartupTests-B");
            try
            {
                var a = TestData.Character("a");
                var other = new OnlineStartup(_server, new ServerTime(), Path.Combine(_dir, "other.json"),
                    TestData.Catalog(a), TestData.Config(new[] { new CurrencyAmount(CurrencyType.Coin, 500) }, a),
                    TestData.GachaCatalog(TestData.Banner("b", a)), RestaurantTestData.Config(), CombatTestData.Config(),
                    ScriptableObject.CreateInstance<StarConfig>(), _data, hostB);
                Assert.AreEqual(OnlineStatus.Ok, await other.StartAsync());
                Assert.AreEqual(FurnitureStatus.Success, (await other.Restaurant.Furniture.BuyAsync("plant", false)).Status);
                await other.Sync.FlushAsync();
                other.Shutdown();
                ServiceLocator.Clear();
                _startup.RegisterBase();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(hostB);
            }

            Assert.AreEqual(1, _server.State.FurnitureBought.Single(b => b.Id == "plant").Count, "setup: the server sold one");
            for (var restart = 0; restart < 3; restart++)
            {
                _startup.Shutdown();
                Assert.AreEqual(OnlineStatus.Ok, await _startup.StartAsync());
                Assert.AreEqual(1, _startup.Restaurant.Furniture.OwnedCount("plant"), $"restart {restart}");
                await _startup.Sync.FlushAsync();
            }
        }

        // Build ném lỗi sau khi state đã áp (nhà chứa bị huỷ): lần Thử lại dựng lại từ cùng bản đã tải, món server bán không được cộng thêm lần hai.
        [Test]
        public async Task BuildThrows_Retry_DoesNotAddFurnitureTwice()
        {
            await _server.SignInAsync();
            await _server.BootstrapAsync();
            _server.State.FurnitureBought.Add(new ItemCount("plant", 1));
            var hostField = typeof(OnlineStartup).GetField("_host", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var dead = new GameObject("dead");
            UnityEngine.Object.DestroyImmediate(dead);
            hostField.SetValue(_startup, dead);
            LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex(".*"));

            Assert.AreEqual(OnlineStatus.ServerError, await _startup.StartAsync(), "Build threw");

            hostField.SetValue(_startup, _host);
            Assert.AreEqual(OnlineStatus.Ok, await _startup.StartAsync());
            Assert.AreEqual(1, _startup.Restaurant.Furniture.OwnedCount("plant"));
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
