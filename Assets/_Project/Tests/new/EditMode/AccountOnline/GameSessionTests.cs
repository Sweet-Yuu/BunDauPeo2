using System;
using System.IO;
using System.Text.RegularExpressions;
using BunDauPeo.Boot;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Gacha;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BunDauPeo.Tests
{
    public class GameSessionTests
    {
        private string _dir;
        private string _path;
        private SaveService _service;
        private CharacterCatalog _catalog;
        private NewGameConfig _config;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(_dir);
            _path = Path.Combine(_dir, "save.json");
            _service = new SaveService(_path);
            var a = TestData.Character("a");
            _catalog = TestData.Catalog(a);
            _config = TestData.Config(new[] { new CurrencyAmount(CurrencyType.Coin, 500) }, a);
        }

        [TearDown]
        public void TearDown()
        {
            GameLanguage.Current = Language.Vi;
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        [Test]
        public void NewGame_GrantsNothing_AndWritesFile()
        {
            var session = new GameSession(_service, _catalog, _config);
            Assert.IsTrue(session.IsNewGame);
            Assert.AreEqual(0, session.Wallet.Get(CurrencyType.Coin), "Coin comes from the server state");
            Assert.IsFalse(session.Roster.IsOwned("a"), "starters come from the server state");
            Assert.IsTrue(File.Exists(_path));
        }

        [Test]
        public void Reopen_DoesNotGrantStarterAgain()
        {
            var first = new GameSession(_service, _catalog, _config);
            first.Wallet.Grant(CurrencyType.Coin, 400);
            first.Persist();
            var second = new GameSession(_service, _catalog, _config);
            Assert.IsFalse(second.IsNewGame);
            Assert.AreEqual(400, second.Wallet.Get(CurrencyType.Coin));
        }

        [Test]
        public void CorruptSave_StartsNewGame_AndKeepsCopy()
        {
            File.WriteAllText(_path, "{broken");
            var session = new GameSession(_service, _catalog, _config);
            Assert.IsTrue(session.IsNewGame);
            Assert.IsTrue(File.Exists(_path + ".corrupt"));
        }

        [Test]
        public void ResetToDefaults_RestoresNewGameState_AndPersistsIt()
        {
            var session = new GameSession(_service, _catalog, _config);
            session.Wallet.Grant(CurrencyType.Coin, 200);
            session.Wallet.AddPendingCoin(30);
            session.Roster.Add("a");
            session.Roster.AddToTeam("a");

            Assert.IsTrue(session.ResetToDefaults());

            Assert.AreEqual((0L, 0L), (session.Wallet.Get(CurrencyType.Coin), session.Wallet.PendingCoin));
            CollectionAssert.IsEmpty(session.Roster.GetBattleTeam());
            Assert.IsFalse(session.Roster.IsOwned("a"), "the server hands the starter back (ApplyServerState)");
            var reopened = new GameSession(_service, _catalog, _config);
            Assert.IsFalse(reopened.IsNewGame);
            Assert.AreEqual(0, reopened.Wallet.Get(CurrencyType.Coin));
            CollectionAssert.IsEmpty(reopened.Roster.GetBattleTeam());
        }

        [Test]
        public void Reset_ClearsMailDeleted()
        {
            var session = new GameSession(_service, _catalog, _config);
            session.Save.MailDeleted.Add("gift:a");
            session.Save.MailRead.Add("gift:a");

            Assert.IsTrue(session.ResetToDefaults());

            Assert.AreEqual(0, session.Save.MailDeleted.Count, "the gift can come back after Reset (spec 4.2)");
            Assert.AreEqual(0, session.Save.MailRead.Count);
        }

        [Test]
        public void ResetToDefaults_ClearsEveryFieldOfTheSave()
        {
            // Dữ liệu mà NewGameConfig không cấp (Gem, Id lạ, cast) cũng phải biến mất: reset ghi đè cả PlayerSave chứ không xoá từng field.
            var session = new GameSession(_service, _catalog, _config);
            session.Save.Balances.Add(new CurrencyAmount(CurrencyType.Gem, 99));
            session.Save.OwnedCharacterIds.Add("ghost");
            session.Save.BattleTeam.Add("ghost");
            session.Save.RestaurantCast.Add("ghost");
            session.Save.RestaurantCastCustomized = true;
            session.Save.SetFragments("a", 3);
            session.Save.RewardMails.Add(new RewardMail { Id = "m1" });
            session.Save.GachaPity.Add(new PityEntry { BannerId = "b", Pulls = 7 });
            session.Save.GachaHistory.Add(new GachaHistoryEntry { BannerId = "b", Count = 1, CharacterIds = new[] { "a" } });
            session.Save.Language = "en";
            session.Save.StarUps.Add(new StarUpEntry { CharacterId = "a", Count = 3 });
            session.Save.CharacterListPrefs = new CharacterListPrefs { SortKey = CharacterSortKey.Name, Descending = true, RarityMask = 4, UpgradableOnly = true, IconInfo = CharacterIconInfo.Stars };

            Assert.IsTrue(session.ResetToDefaults());

            var prefs = session.Save.CharacterListPrefs;
            Assert.AreEqual((CharacterSortKey.Acquired, false, CharacterListPrefs.AllRarities, false, CharacterIconInfo.Name),
                (prefs.SortKey, prefs.Descending, prefs.RarityMask, prefs.UpgradableOnly, prefs.IconInfo), "list prefs reset (D-005)");
            Assert.AreEqual(0, session.Save.StarUps.Count);
            Assert.AreEqual(0, session.Wallet.Get(CurrencyType.Gem));
            Assert.IsFalse(session.Roster.IsOwned("ghost"));
            Assert.AreEqual(0, session.Save.BattleTeam.Count);
            Assert.AreEqual(0, session.Save.RestaurantCast.Count);
            Assert.IsFalse(session.Save.RestaurantCastCustomized);
            Assert.AreEqual((0, 0), (session.Save.Items.Count, session.Save.RewardMails.Count));
            Assert.AreEqual(0, session.Save.GachaPity.Count);
            Assert.AreEqual(0, session.Save.GachaHistory.Count);
            Assert.AreEqual(0, session.Roster.GetFragments("a"));
            Assert.AreEqual("", session.Save.Language);
        }

        [Test]
        public void ResetToDefaults_ClearsRestaurantFields()
        {
            var session = new GameSession(_service, _catalog, _config);
            session.Save.Upgrades.Add(new UpgradeLevel { UpgradeId = "up_tables", Level = 2 });
            session.Save.DailyPresence.Add(new DailyPresenceEntry { DayIndex = 7300, Seconds = 120.5 });
            session.Save.RecentServe.Add(0.2f);
            session.Save.Affinity.Add(new AffinityEntry { CustomerId = "mai", Points = 90, HighestLevel = 2, StorySeen = 1 });

            Assert.IsTrue(session.ResetToDefaults());

            Assert.AreEqual(0, session.Save.Upgrades.Count);
            Assert.AreEqual(0, session.Save.DailyPresence.Count);
            Assert.AreEqual(0, session.Save.RecentServe.Count);
            Assert.AreEqual(0, session.Save.Affinity.Count, "Reset clears affinity (D-005)");
        }

        [Test]
        public void ResetToDefaults_RaisesResetCompletedOnce_AfterWalletAndRosterChanged_BeforeFileWritten()
        {
            var session = new GameSession(_service, _catalog, _config);
            var events = new System.Collections.Generic.List<string>();
            var fileExistedInHandler = true;
            session.Wallet.Changed += () => events.Add("wallet");
            session.Roster.Changed += () => events.Add("roster");
            session.ResetCompleted += () =>
            {
                events.Add("reset");
                fileExistedInHandler = File.Exists(_path);
            };

            Assert.IsTrue(session.ResetToDefaults());

            Assert.AreEqual(1, events.FindAll(e => e == "reset").Count);
            Assert.AreEqual("reset", events[events.Count - 1]);
            Assert.GreaterOrEqual(events.IndexOf("wallet"), 0);
            Assert.GreaterOrEqual(events.IndexOf("roster"), 0);
            Assert.IsFalse(fileExistedInHandler);
            Assert.IsTrue(File.Exists(_path));
        }

        [Test]
        public void ResetCompleted_HandlerThrows_StillPersistsAndCallsOtherHandlers()
        {
            var session = new GameSession(_service, _catalog, _config);
            var secondCalled = false;
            session.ResetCompleted += () => throw new InvalidOperationException("boom");
            session.ResetCompleted += () => secondCalled = true;
            LogAssert.Expect(LogType.Exception, new Regex("boom"));

            Assert.IsTrue(session.ResetToDefaults());

            Assert.IsTrue(secondCalled);
            Assert.IsTrue(File.Exists(_path));
        }

        [Test]
        public void GachaService_AfterReset_SeesClearedPityAndFragments()
        {
            // Pity và mảnh nằm trong save (server giữ, áp vào máy); Reset phải xoá cả hai để service thấy bản mới.
            var session = new GameSession(_service, _catalog, _config);
            session.Roster.Add("a"); // nhân vật khởi đầu do server cấp
            _catalog.TryGet("a", out var a);
            session.Roster.AddFragments("a", 2);
            session.Save.GachaPity.Add(new PityEntry { BannerId = "b", Pulls = 2 });
            var gacha = new GachaService(session.Save, session.Wallet, _catalog, TestData.GachaCatalog(TestData.Banner("b", a)),
                new LocalGameServer(), new CommandGate(_ => new System.Threading.Tasks.TaskCompletionSource<bool>().Task), _ => true);
            Assert.AreEqual(2, gacha.GetPity("b"));
            Assert.AreEqual(2, session.Roster.GetFragments("a"));

            var rosterChanged = 0;
            session.Roster.Changed += () => rosterChanged++;
            Assert.IsTrue(session.ResetToDefaults());

            Assert.AreEqual(0, gacha.GetPity("b"));
            Assert.AreEqual(0, session.Roster.GetFragments("a"));
            Assert.GreaterOrEqual(rosterChanged, 1);
        }

        [Test]
        public void ResetToDefaults_RemovesBackups_SoNothingComesBack()
        {
            var session = new GameSession(_service, _catalog, _config);
            session.Wallet.Grant(CurrencyType.Coin, 100);
            session.Persist();
            File.WriteAllText(_path + ".corrupt", "x");

            Assert.IsTrue(session.ResetToDefaults());

            Assert.IsFalse(File.Exists(_path + ".bak"));
            Assert.IsFalse(File.Exists(_path + ".corrupt"));
            File.Delete(_path);
            Assert.IsNull(_service.Load());
        }

        [Test]
        public void ResetToDefaults_NotifiesViews_WithTheFinalState()
        {
            // Changed có thể bắn nhiều hơn một lần; thông báo cuối phải thấy trạng thái đã reset xong.
            var session = new GameSession(_service, _catalog, _config);
            session.Wallet.Grant(CurrencyType.Coin, 200);
            session.Roster.AddToTeam("a");
            long lastCoinSeen = -1;
            var lastTeamSizeSeen = -1;
            session.Wallet.Changed += () => lastCoinSeen = session.Wallet.Get(CurrencyType.Coin);
            session.Roster.Changed += () => lastTeamSizeSeen = session.Roster.GetBattleTeam().Count;

            session.ResetToDefaults();

            Assert.AreEqual(0, lastCoinSeen);
            Assert.AreEqual(0, lastTeamSizeSeen);
        }

        [Test]
        public void ResetToDefaults_WhenFilesLocked_ChangesNothing()
        {
            var session = new GameSession(_service, _catalog, _config);
            session.Wallet.Grant(CurrencyType.Coin, 300);
            LogAssert.Expect(LogType.Error, new Regex("Reset failed"));
            using (new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.None))
                Assert.IsFalse(session.ResetToDefaults());
            Assert.AreEqual(300, session.Wallet.Get(CurrencyType.Coin));
        }

        [Test]
        public void SetLanguage_Saved_ChangesSaveFileAndCurrent()
        {
            var session = new GameSession(_service, _catalog, _config);
            Assert.IsTrue(session.SetLanguage(Language.En));
            Assert.AreEqual("en", session.Save.Language);
            Assert.AreEqual(Language.En, GameLanguage.Current);

            var reopened = new GameSession(new SaveService(_path), _catalog, _config);
            Assert.AreEqual("en", reopened.Save.Language, "đã ghi xuống đĩa");
        }

        [Test]
        public void SetLanguage_WhenFileLocked_KeepsOldLanguage()
        {
            var session = new GameSession(_service, _catalog, _config);
            Assert.IsTrue(session.SetLanguage(Language.Vi));
            LogAssert.Expect(LogType.Error, new Regex("Save failed"));
            using (new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.None))
                Assert.IsFalse(session.SetLanguage(Language.En));
            Assert.AreEqual("vi", session.Save.Language);
            Assert.AreEqual(Language.Vi, GameLanguage.Current);
        }

        [Test]
        public void ApplyLanguage_UsesSavedChoiceElseEnglish()
        {
            var session = new GameSession(_service, _catalog, _config);
            GameLanguage.Current = Language.Vi;
            session.Save.Language = "";
            session.ApplyLanguage();
            Assert.AreEqual(Language.En, GameLanguage.Current, "chưa chọn thì tiếng Anh");
            session.Save.Language = "vi";
            session.ApplyLanguage();
            Assert.AreEqual(Language.Vi, GameLanguage.Current, "đã chọn Vi");
            session.Save.Language = "en";
            session.ApplyLanguage();
            Assert.AreEqual(Language.En, GameLanguage.Current, "đã chọn En");
        }

        // Reset về tiếng Anh, và đổi TRƯỚC ResetCompleted để view nạp lại thấy ngôn ngữ mới.
        [Test]
        public void ResetToDefaults_AfterChoosingVietnamese_IsEnglish()
        {
            var session = new GameSession(_service, _catalog, _config);
            Assert.IsTrue(session.SetLanguage(Language.Vi));
            Assert.AreEqual(Language.Vi, GameLanguage.Current);
            var seenInHandler = new System.Collections.Generic.List<Language>();
            session.ResetCompleted += () => seenInHandler.Add(GameLanguage.Current);

            Assert.IsTrue(session.ResetToDefaults());

            Assert.AreEqual("", session.Save.Language);
            Assert.AreEqual(Language.En, GameLanguage.Current);
            CollectionAssert.AreEqual(new[] { Language.En }, seenInHandler, "ngôn ngữ đã đổi trước khi ResetCompleted chạy");
        }

        // Cờ thanh quán đã bỏ (spec Xây dựng): save cũ còn khoá RestaurantBarOpen vẫn nạp được, field lạ bị bỏ qua, Reset ghi đè sạch.
        [Test]
        public void OldSaveWithRestaurantBarOpenKey_Loads_AndResetClearsIt()
        {
            File.WriteAllText(_path, "{\"RestaurantBarOpen\":true,\"PlayerName\":\"Mai\"}");
            var session = new GameSession(new SaveService(_path), _catalog, _config);
            Assert.AreEqual("Mai", session.Save.PlayerName, "phần còn lại của save cũ vẫn đọc được");

            Assert.IsTrue(session.ResetToDefaults());
            Assert.AreEqual("", new GameSession(new SaveService(_path), _catalog, _config).Save.PlayerName);
            StringAssert.DoesNotContain("RestaurantBarOpen", File.ReadAllText(_path), "file sau Reset không còn khoá cũ");
        }

        [Test]
        public void Profile_DefaultEmpty_PersistsAndResets()
        {
            var session = new GameSession(_service, _catalog, _config);
            Assert.AreEqual("", session.Save.PlayerName, "game mới: chưa đặt tên");
            Assert.AreEqual("", session.Save.AvatarCharacterId, "game mới: chưa chọn avatar");

            Assert.IsTrue(session.SetPlayerName("An"));
            Assert.IsTrue(session.SetAvatar("a"));
            var reopened = new GameSession(new SaveService(_path), _catalog, _config);
            Assert.AreEqual("An", reopened.Save.PlayerName, "đã ghi xuống đĩa");
            Assert.AreEqual("a", reopened.Save.AvatarCharacterId, "đã ghi xuống đĩa");

            Assert.IsTrue(session.ResetToDefaults());
            Assert.AreEqual("", session.Save.PlayerName);
            Assert.AreEqual("", session.Save.AvatarCharacterId);
            var afterReset = new GameSession(new SaveService(_path), _catalog, _config);
            Assert.AreEqual("", afterReset.Save.PlayerName, "file sau Reset cũng rỗng");
            Assert.AreEqual("", afterReset.Save.AvatarCharacterId, "file sau Reset cũng rỗng");
        }

        // Review Focus 4: save cũ thiếu field hay ghi null vẫn nạp được, người đọc thấy "".
        [Test]
        public void OldSave_WithoutOrNullProfileFields_LoadsAsEmpty()
        {
            File.WriteAllText(_path, "{\"Version\":1,\"Language\":\"vi\"}");
            var old = new GameSession(_service, _catalog, _config);
            Assert.IsFalse(old.IsNewGame, "save cũ hợp lệ không bị coi là hỏng");
            Assert.AreEqual("", old.Save.PlayerName);
            Assert.AreEqual("", old.Save.AvatarCharacterId);

            File.WriteAllText(_path, "{\"Version\":1,\"PlayerName\":null,\"AvatarCharacterId\":null}");
            var nulls = new GameSession(new SaveService(_path), _catalog, _config);
            Assert.IsFalse(nulls.IsNewGame);
            Assert.IsTrue(string.IsNullOrEmpty(nulls.Save.PlayerName));
            var profile = new PlayerProfile(() => nulls.Save.PlayerName, () => nulls.Save.AvatarCharacterId, nulls.SetPlayerName, nulls.SetAvatar);
            Assert.AreEqual("", profile.Name);
            Assert.AreEqual("", profile.AvatarId);
        }

        // Cờ giao diện như thanh quán: lưu lỗi vẫn giữ giá trị mới trong bộ nhớ.
        [Test]
        public void SetProfile_SaveFails_KeepsValueInMemory()
        {
            var session = new GameSession(_service, _catalog, _config);
            LogAssert.Expect(LogType.Error, new Regex("Save failed"));
            LogAssert.Expect(LogType.Error, new Regex("Save failed"));
            using (new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                Assert.IsFalse(session.SetPlayerName("An"));
                Assert.IsFalse(session.SetAvatar("x"));
            }
            Assert.AreEqual("An", session.Save.PlayerName);
            Assert.AreEqual("x", session.Save.AvatarCharacterId);

            Assert.IsTrue(session.Persist(), "khoá đã nhả, lần lưu sau ghi lại được");
            var reopened = new GameSession(new SaveService(_path), _catalog, _config);
            Assert.AreEqual("An", reopened.Save.PlayerName);
            Assert.AreEqual("x", reopened.Save.AvatarCharacterId);
        }

        [Test]
        public void ConfigWithBadEntries_DoesNotThrow()
        {
            var config = TestData.Config(new[] { new CurrencyAmount(CurrencyType.Coin, -5) }, new CharacterDefinition[] { null });
            var session = new GameSession(_service, _catalog, config);
            Assert.AreEqual(0, session.Wallet.Get(CurrencyType.Coin));
        }

        [Test]
        public void ResetToDefaults_ClearsCombatFields()
        {
            var session = new GameSession(_service, _catalog, _config);
            session.Save.ClearedStages.Add("st_1_1");
            session.Save.Stamina.Current = 5;
            session.Save.Stamina.AnchorUtcTicks = 638_000_000_000_000_000;

            Assert.IsTrue(session.ResetToDefaults());

            Assert.AreEqual(0, session.Save.ClearedStages.Count);
            Assert.IsNotNull(session.Save.Stamina);
            Assert.AreEqual((0, 0L), (session.Save.Stamina.Current, session.Save.Stamina.AnchorUtcTicks), "anchor 0 reads as a full bar");
        }

        [Test]
        public void FromServer_UsesServerSave_WritesCache_NoNewGameGrant()
        {
            // Bản đệm khác bản server: server là bản chính (spec 5.3), bản đệm bị ghi đè.
            var stale = new PlayerSave();
            stale.Balances.Add(new CurrencyAmount(CurrencyType.Coin, 999));
            _service.Save(stale);
            var fromServer = new PlayerSave();
            fromServer.Balances.Add(new CurrencyAmount(CurrencyType.Coin, 5));

            var session = new GameSession(_service, _catalog, _config, fromServer);

            Assert.IsFalse(session.IsNewGame);
            Assert.AreEqual(5, session.Wallet.Get(CurrencyType.Coin));
            Assert.IsFalse(session.Roster.IsOwned("a"), "server save must not get the starter grant");
            Assert.AreEqual(5, new Wallet(new SaveService(_path).Load()).Get(CurrencyType.Coin));
        }

        [Test]
        public void FromServer_OldJsonMissingFields_LoadsWithDefaults()
        {
            Assert.IsTrue(OnlineStartup.TryParseSave("{\"Version\":1,\"Balances\":[{\"Type\":0,\"Amount\":5}]}", out var old));

            var session = new GameSession(_service, _catalog, _config, old);

            Assert.AreEqual(0, session.Save.SaveRevision);
            Assert.AreEqual("", session.Save.PlayerName);
            Assert.IsNotNull(session.Save.Stamina);
            Assert.IsFalse(session.IsNewGame);
            Assert.AreEqual(5, session.Wallet.Get(CurrencyType.Coin), "no starting currency added on top");
            Assert.IsFalse(session.Roster.IsOwned("a"));
            Assert.IsFalse(OnlineStartup.TryParseSave("{broken", out _));
            Assert.IsFalse(OnlineStartup.TryParseSave("", out _));
        }

        // Coin, Gem và nhân vật khởi đầu là của server: game mới và Reset trên máy không cấp gì.
        [Test]
        public void ResetToDefaults_NoCurrencyNoStarters()
        {
            var a = TestData.Character("a");
            var config = TestData.Config(new[] { new CurrencyAmount(CurrencyType.Coin, 500), new CurrencyAmount(CurrencyType.Gem, 100) }, a);
            var session = new GameSession(_service, TestData.Catalog(a), config);
            Assert.AreEqual(0, session.Wallet.Get(CurrencyType.Gem), "new game: no Gem from the device");
            Assert.IsFalse(session.Roster.IsOwned("a"), "new game: no starter from the device");
            Assert.AreEqual(0, session.Wallet.Get(CurrencyType.Coin), "new game: no Coin from the device");

            session.Wallet.Grant(CurrencyType.Coin, 9);
            Assert.IsTrue(session.ResetToDefaults());

            Assert.AreEqual(0, session.Wallet.Get(CurrencyType.Gem));
            Assert.IsFalse(session.Roster.IsOwned("a"));
            Assert.AreEqual(0, session.Wallet.Get(CurrencyType.Coin));
        }

        // Task 8: Reset online lấy game mới từ server (Gem khởi đầu của server, không cộng thêm của máy).
        [Test]
        public void ResetAsync_AppliesServerNewGame()
        {
            var a = TestData.Character("a");
            var config = TestData.Config(new[] { new CurrencyAmount(CurrencyType.Coin, 500), new CurrencyAmount(CurrencyType.Gem, 100) }, a);
            var data = new GameData
            {
                NewGame = new NewGameData { StartingGem = 300, StartingCoin = 700, StarterCharacterIds = { "a" } },
                Stamina = new StaminaData { Max = 100, RegenSeconds = 300 },
            };
            var server = new LocalGameServer(data);
            Assert.AreEqual(OnlineStatus.Ok, server.SignInAsync().Result);
            var boot = server.BootstrapAsync().Result.Value;
            var session = new GameSession(_service, TestData.Catalog(a), config, null);
            session.ApplyServerState(boot.State);
            server.DevAddGemAsync("r1", 50).Wait();
            var sync = new CloudSync(server, () => ServerStateApplier.ToUploadJson(session.Save), () => session.Save.SaveRevision++,
                () => boot.SessionId);
            session.Persisted += sync.MarkDirty;
            // Máy đang có Gem lệch với server: Reset phải lấy đúng Gem của server.
            ServerStateApplier.Apply(session.Save, new ServerState { Gem = 400 });
            var resets = 0;
            session.ResetCompleted += () => resets++;

            var reset = session.ResetToDefaultsAsync(server, sync);

            Assert.IsTrue(reset.IsCompleted);
            Assert.AreEqual(OnlineStatus.Ok, reset.Result);
            Assert.AreEqual(1, resets);
            Assert.AreEqual(300, session.Wallet.Get(CurrencyType.Gem), "the server's new game, not 300 + the device's 100");
            Assert.IsTrue(session.Roster.IsOwned("a"), "starter comes from the server state");
            Assert.AreEqual(700, session.Wallet.Get(CurrencyType.Coin), "StartingCoin of the server, not the device config");
            Assert.AreEqual((300L, 700L), (server.State.Gem, server.State.Coin));
        }

        // Session như Boot dựng: save trên server, CloudSync nghe Persisted.
        private (GameSession Session, LocalGameServer Server, CloudSync Sync) OnlineSession(Func<DateTime> now = null)
        {
            var server = new LocalGameServer(now ?? (() => DateTime.UtcNow),
                new GameData { NewGame = new NewGameData { StartingCoin = 500 }, RestaurantCoinPerMinuteCap = 6000,
                    FurniturePrices = { new FurniturePriceData { Id = "plant", CoinCost = 10 } } });
            Assert.AreEqual(OnlineStatus.Ok, server.SignInAsync().Result);
            var session = new GameSession(_service, _catalog, _config, null);
            session.Roster.Add("a"); // như bản server đã cấp
            var sync = new CloudSync(server, () => JsonUtility.ToJson(session.Save), () => session.Save.SaveRevision++, () => "");
            session.Persisted += sync.MarkDirty;
            session.Wallet.Grant(CurrencyType.Coin, 5);
            Assert.IsTrue(session.Persist());
            Assert.IsTrue(sync.FlushAsync().IsCompleted);
            return (session, server, sync);
        }

        // Review Focus 2 (spec 5.8): server lỗi thì không xoá gì: bộ nhớ, bản đệm, server giữ nguyên; đẩy save chạy lại.
        [Test]
        public void Reset_ServerFails_KeepsEverything()
        {
            var (session, server, sync) = OnlineSession();
            var stored = server.StoredSave;
            var cache = File.ReadAllText(_path);
            var resets = 0;
            session.ResetCompleted += () => resets++;

            server.FailNext(OnlineStatus.ServerError);
            var reset = session.ResetToDefaultsAsync(server, sync);

            Assert.IsTrue(reset.IsCompleted);
            Assert.AreEqual(OnlineStatus.ServerError, reset.Result);
            Assert.AreEqual(5, session.Wallet.Get(CurrencyType.Coin), "memory kept");
            Assert.IsTrue(session.Roster.IsOwned("a"));
            Assert.AreEqual(cache, File.ReadAllText(_path), "cache file kept");
            Assert.AreEqual(stored, server.StoredSave, "server save kept");
            Assert.AreEqual(0, resets, "ResetCompleted not raised");

            session.Wallet.Grant(CurrencyType.Coin, 1);
            session.Persist();
            Assert.IsTrue(sync.FlushAsync().IsCompleted);
            Assert.AreEqual(6, new Wallet(JsonUtility.FromJson<PlayerSave>(server.StoredSave)).Get(CurrencyType.Coin), "sync runs again after the failed reset");
        }

        // Reset xong trên server nhưng mất trả lời: không được đẩy save cũ lên đè dữ liệu vừa Reset; Thử lại Reset xong mới đẩy tiếp.
        [Test]
        public void Reset_LostReply_DoesNotPushOldSave_RetryFinishes()
        {
            var (session, server, sync) = OnlineSession();
            session.Wallet.Grant(CurrencyType.Coin, 7);
            session.Persist();
            var uploads = server.UploadCalls;
            server.LoseNextResetReply();

            var first = session.ResetToDefaultsAsync(server, sync);
            session.Wallet.Grant(CurrencyType.Coin, 1);
            session.Persist();
            sync.Tick(CloudSync.DebounceSeconds + 1f);
            Assert.IsTrue(sync.FlushAsync().IsCompleted);

            Assert.AreEqual(OnlineStatus.NetworkError, first.Result);
            Assert.IsNull(server.StoredSave, "the old save did not come back after the server reset");
            Assert.AreEqual(uploads, server.UploadCalls, "nothing was uploaded while the Reset is unresolved");

            var retry = session.ResetToDefaultsAsync(server, sync);
            Assert.AreEqual(OnlineStatus.Ok, retry.Result);
            Assert.AreEqual(500, new Wallet(JsonUtility.FromJson<PlayerSave>(server.StoredSave)).Get(CurrencyType.Coin), "the server holds the new game");
        }

        // Reset mất trả lời rồi Thử lại gặp server lỗi: vẫn chưa biết server đã xoá chưa, nên save cũ vẫn không được đẩy lên.
        [Test]
        public void Reset_LostReply_ThenServerError_StillDoesNotPushOldSave()
        {
            var (session, server, sync) = OnlineSession();
            server.LoseNextResetReply();
            Assert.AreEqual(OnlineStatus.NetworkError, session.ResetToDefaultsAsync(server, sync).Result);
            var uploads = server.UploadCalls;
            server.FailNext(OnlineStatus.ServerError);

            Assert.AreEqual(OnlineStatus.NetworkError, session.ResetToDefaultsAsync(server, sync).Result, "the box keeps asking to retry");
            session.Persist();
            sync.Tick(CloudSync.DebounceSeconds + 1f);
            Assert.IsTrue(sync.FlushAsync().IsCompleted);
            Assert.AreEqual(uploads, server.UploadCalls);
            Assert.IsNull(server.StoredSave);

            Assert.AreEqual(OnlineStatus.Ok, session.ResetToDefaultsAsync(server, sync).Result);
            Assert.AreEqual(500, new Wallet(JsonUtility.FromJson<PlayerSave>(server.StoredSave)).Get(CurrencyType.Coin));
            session.Wallet.Grant(CurrencyType.Coin, 1);
            session.Persist();
            Assert.IsTrue(sync.FlushAsync().IsCompleted);
            Assert.AreEqual(501, new Wallet(JsonUtility.FromJson<PlayerSave>(server.StoredSave)).Get(CurrencyType.Coin), "sync runs again");
        }

        // User chốt 2026-12-24 (D-005): server Reset xong nhưng xoá bản đệm lỗi thì save cũ không được quay lại server, kể cả sau khi mở lại;
        // người chơi được báo lỗi. Mua lại đúng món cũ vẫn về máy đúng một lần (review I-c).
        [Test]
        public void Reset_ServerOk_CacheDeleteFails_OldSaveNeverComesBack()
        {
            var (session, server, sync) = OnlineSession();
            Assert.IsTrue(server.BootstrapAsync().Result.Ok);
            server.State.FurnitureBought.Add(new ItemCount("plant", 1));
            session.ApplyServerState(server.State.Clone());
            session.Save.PlayerName = "Peo";
            session.Save.UnsentWin = new UnsentWin { Ticket = "t1" };
            Assert.IsTrue(session.Persist());
            var resets = 0;
            session.ResetCompleted += () => resets++;

            LogAssert.Expect(LogType.Error, new Regex("Reset failed"));
            LogAssert.Expect(LogType.Error, new Regex("Save failed"));
            System.Threading.Tasks.Task<OnlineStatus> reset;
            using (new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.None))
                reset = session.ResetToDefaultsAsync(server, sync);

            Assert.AreEqual(OnlineStatus.ServerError, reset.Result, "the player is told");
            Assert.AreEqual(1, resets, "running services reset too");
            Assert.AreEqual((500L, "", 0, ""), (session.Wallet.Get(CurrencyType.Coin), session.Save.PlayerName, session.Save.Furniture.Owned.Count, session.Save.UnsentWin.Ticket));
            var onServer = JsonUtility.FromJson<PlayerSave>(server.StoredSave);
            Assert.AreEqual(("", 0), (onServer.PlayerName, onServer.Furniture.Owned.Count), "the pushed save is the new game");

            var reopened = new GameSession(_service, _catalog, _config, JsonUtility.FromJson<PlayerSave>(server.LoadSaveAsync().Result.Value));
            Assert.AreEqual("", reopened.Save.PlayerName, "after reopening");
            Assert.AreEqual("", new SaveService(_path).Load().PlayerName, "the stale cache is overwritten");

            session.ApplyServerState(server.BuyFurnitureAsync("rebuy", "plant").Result.Value.State);
            Assert.AreEqual(1, session.Save.Furniture.Owned[0].Count, "the new purchase arrived once");
        }

        // Trọng tâm D-005 của Item v2: Coin, Item, thư, EXP, cấp và Coin quán đang chờ đều mất; Coin về StartingCoin của server.
        [Test]
        public void ResetToDefaultsAsync_ClearsInventoryMailsCoinLevels()
        {
            var (session, server, sync) = OnlineSession();
            Assert.IsTrue(server.BootstrapAsync().Result.Ok);
            server.State.Coin = 4321;
            server.State.Items.Add(new ItemCount("item_farm", 7));
            server.State.RewardMails.Add(new RewardMail { Id = "m1" });
            server.State.PlayerExp = 999;
            server.State.CharacterLevels.Add(new CharacterLevelEntry { CharacterId = "a", Level = 9 });
            server.State.FurnitureBought.Add(new ItemCount("plant", 2));
            session.ApplyServerState(server.State.Clone());
            Assert.AreEqual(1, session.Save.Furniture.Owned.Count, "setup");
            var coins = new RestaurantCoinQueue(server, new CommandGate(_ => new System.Threading.Tasks.TaskCompletionSource<bool>().Task), session.Wallet, session.ApplyServerState);
            coins.Add(50);
            Assert.AreEqual((4371L, 7L, 1), (session.Wallet.Get(CurrencyType.Coin), session.Inventory.Count("item_farm"), session.Inventory.Mails.Count));
            var inventoryChanged = 0;
            session.Inventory.Changed += () => inventoryChanged++;

            Assert.AreEqual(OnlineStatus.Ok, session.ResetToDefaultsAsync(server, sync, coins).Result);
            Assert.IsTrue(coins.FlushAsync().IsCompleted);

            Assert.AreEqual((500L, 0L), (session.Wallet.Get(CurrencyType.Coin), coins.Pending));
            Assert.AreEqual((0, 0), (session.Inventory.All.Count, session.Inventory.Mails.Count));
            Assert.AreEqual((0L, 0), (session.Save.PlayerExp, session.Save.CharacterLevels.Count));
            Assert.AreEqual((500L, 0, 0, 0L, 0), (server.State.Coin, server.State.Items.Count, server.State.RewardMails.Count, server.State.PlayerExp, server.State.CharacterLevels.Count));
            Assert.Greater(inventoryChanged, 0, "an open Inventory page redraws");
            Assert.AreEqual((0, 0, 0), (session.Save.Furniture.Owned.Count, session.Save.Furniture.BoughtReceived.Count, server.State.FurnitureBought.Count));
        }

        // Reset lúc một lượt báo Coin quán đang bay: lượt đó tới server trước hay sau Reset thì game mới vẫn đúng StartingCoin (D-005).
        [Test]
        public void Reset_WhileCoinReportInFlight_OldCoinNeverEntersTheNewGame([Values] bool reportArrivesAfterReset)
        {
            var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var (session, server, sync) = OnlineSession(() => now);
            Assert.IsTrue(server.BootstrapAsync().Result.Ok);
            session.ApplyServerState(server.State.Clone());
            var timeout = new System.Threading.Tasks.TaskCompletionSource<bool>();
            var coins = new RestaurantCoinQueue(server, new CommandGate(_ => timeout.Task), session.Wallet, session.ApplyServerState);
            var hold = new System.Threading.Tasks.TaskCompletionSource<bool>();
            server.DelayNext(hold);
            coins.Add(50);
            _ = coins.FlushAsync();

            var reset = session.ResetToDefaultsAsync(server, sync, coins);
            Assert.IsFalse(reset.IsCompleted, "waits for the report in flight");
            if (reportArrivesAfterReset) timeout.SetResult(true);
            else hold.SetResult(true);
            Assert.AreEqual(OnlineStatus.Ok, reset.Sync());
            if (reportArrivesAfterReset) hold.SetResult(true);
            coins.FlushAsync().Sync();

            Assert.AreEqual((500L, 500L, 0L), (server.State.Coin, session.Wallet.Get(CurrencyType.Coin), coins.Pending));
        }

        // Inventory phát Changed mỗi lần áp state, để trang đang mở vẽ lại.
        [Test]
        public void Inventory_Changed_FiresOnApply()
        {
            var session = new GameSession(_service, _catalog, _config);
            long seen = -1;
            session.Inventory.Changed += () => seen = session.Inventory.Count("item_farm");
            session.ApplyServerState(new ServerState { Items = { new ItemCount("item_farm", 3) } });
            Assert.AreEqual(3, seen, "handlers already see the new copy");
        }

        [Test]
        public void Reset_Ok_ClearsCacheAndServer_KeepsId()
        {
            var (session, server, sync) = OnlineSession();
            var id = server.PlayerId;
            session.Save.PlayerName = "Peo";
            session.Persist();
            var backup = Path.Combine(_dir, "playtest-backup");
            Directory.CreateDirectory(backup);
            File.WriteAllText(Path.Combine(backup, "save.json"), "{}");
            File.WriteAllText(_path + ".corrupt", "x");
            var resets = 0;
            session.ResetCompleted += () => resets++;

            var reset = session.ResetToDefaultsAsync(server, sync);

            Assert.IsTrue(reset.IsCompleted);
            Assert.AreEqual(OnlineStatus.Ok, reset.Result);
            Assert.AreEqual(1, resets);
            Assert.AreEqual(500, session.Wallet.Get(CurrencyType.Coin), "new game currency only");
            Assert.AreEqual("", session.Save.PlayerName);
            Assert.IsFalse(File.Exists(_path + ".corrupt"));
            Assert.IsTrue(File.Exists(Path.Combine(backup, "save.json")), "playtest-backup kept (D-009)");
            var onServer = JsonUtility.FromJson<PlayerSave>(server.StoredSave);
            Assert.AreEqual(500, new Wallet(onServer).Get(CurrencyType.Coin), "server holds the new game");
            Assert.AreEqual("", onServer.PlayerName);
            Assert.AreEqual(id, server.PlayerId, "player id kept");
        }
    }
}
