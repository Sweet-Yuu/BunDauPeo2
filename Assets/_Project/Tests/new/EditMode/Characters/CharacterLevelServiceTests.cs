using System;
using System.Threading.Tasks;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    public class CharacterLevelServiceTests
    {
        private PlayerSave _save;
        private Wallet _wallet;
        private Roster _roster;
        private LevelConfig _config;
        private CharacterCatalog _catalog;
        private int _applyCalls;
        private bool _applyResult;

        [SetUp]
        public void SetUp()
        {
            _catalog = TestData.Catalog(TestData.Character("a"), TestData.Character("c"));
            _save = new PlayerSave();
            _wallet = new Wallet(_save);
            _roster = new Roster(_save, _catalog);
            _config = ScriptableObject.CreateInstance<LevelConfig>();
            _applyCalls = 0;
            _applyResult = true;
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_config);

        private bool Apply(ServerState state)
        {
            _applyCalls++;
            ServerStateApplier.Apply(_save, state);
            return _applyResult;
        }

        private static GameData Data()
        {
            var data = new GameData { Leveling = new LevelingData { CharacterLevelCap = 20, CoinPerTargetLevel = 100 } };
            data.Characters.Add(new CharacterData { Id = "a", BaseStars = 1 });
            data.Characters.Add(new CharacterData { Id = "c", BaseStars = 1 });
            return data;
        }

        // Server giữ nhân vật "a" cấp levelOfA và Coin; máy khớp server như lúc mở app.
        private (ServerRig Rig, CharacterLevelService Service) Make(long coin, int levelOfA = 1, Action stage = null)
        {
            var rig = ServerRig.CreateAsync(Data(), s =>
            {
                s.OwnedCharacterIds.Add("a");
                s.Balances.Add(new CurrencyAmount(CurrencyType.Coin, coin));
                if (levelOfA > 1) s.CharacterLevels.Add(new CharacterLevelEntry { CharacterId = "a", Level = levelOfA });
            }).Sync();
            rig.ApplyTo(_save);
            return (rig, new CharacterLevelService(_save, _roster, _wallet, _catalog, _config, rig.Server, rig.Gate, Apply, stage));
        }

        // Từ chối ở máy: không gửi lệnh, save không đổi.
        private void AssertRejectedLocally(ServerRig rig, CharacterLevelService service, string id, LevelUpStatus expected)
        {
            var before = JsonUtility.ToJson(_save);
            Assert.AreEqual(expected, service.TryLevelUpAsync(id).Sync().Status);
            Assert.IsFalse(service.CanLevelUp(id));
            Assert.AreEqual(before, JsonUtility.ToJson(_save));
            Assert.AreEqual((0, 0), (_applyCalls, rig.Server.CommandCalls));
        }

        [Test]
        public void CharacterLevelService_LevelUp_CallsServer_NoLocalSpend()
        {
            var (rig, service) = Make(coin: 1000);
            var gate = new TaskCompletionSource<bool>();
            rig.Server.DelayNext(gate);

            var task = service.TryLevelUpAsync("a");
            Assert.IsFalse(task.IsCompleted);
            Assert.AreEqual((1000L, 1), (_wallet.Get(CurrencyType.Coin), service.GetLevel("a")), "nothing changes before the server answers");

            gate.SetResult(true);
            var result = task.Sync();

            Assert.AreEqual((LevelUpStatus.Success, 2, true), (result.Status, result.LevelAfter, result.Saved));
            Assert.AreEqual((800L, 2), (_wallet.Get(CurrencyType.Coin), service.GetLevel("a")));
            Assert.AreEqual((800L, 1, 1), (rig.Server.State.Coin, rig.Server.CommandCalls, _applyCalls));
        }

        [Test]
        public void CharacterLevelService_Cap20()
        {
            var (rig, service) = Make(coin: 1_000_000, levelOfA: 19);

            Assert.AreEqual(20, service.TryLevelUpAsync("a").Sync().LevelAfter, "the player level does not cap it (player is Lv1)");

            _applyCalls = 0;
            var calls = rig.Server.CommandCalls;
            var coin = _wallet.Get(CurrencyType.Coin);
            Assert.AreEqual(LevelUpStatus.MaxLevel, service.TryLevelUpAsync("a").Sync().Status);
            Assert.AreEqual((20, coin, calls, 0), (service.GetLevel("a"), _wallet.Get(CurrencyType.Coin), rig.Server.CommandCalls, _applyCalls));
        }

        [Test]
        public void TryLevelUp_UnknownId_Unknown()
        {
            var (rig, service) = Make(coin: 1000);
            AssertRejectedLocally(rig, service, "nope", LevelUpStatus.Unknown);
            AssertRejectedLocally(rig, service, null, LevelUpStatus.Unknown);
        }

        [Test]
        public void TryLevelUp_NotOwned_NotOwned()
        {
            var (rig, service) = Make(coin: 1000);
            AssertRejectedLocally(rig, service, "c", LevelUpStatus.NotOwned);
        }

        [Test]
        public void TryLevelUp_NotEnoughCoin()
        {
            var (rig, service) = Make(coin: 199);
            AssertRejectedLocally(rig, service, "a", LevelUpStatus.NotEnoughCoin);
        }

        [Test]
        public void TryLevelUp_InvalidConfig_InvalidConfig()
        {
            TestData.Edit(_config, so => so.FindProperty("_characterLevelCap").intValue = 0);
            var (rig, service) = Make(coin: 1000);
            Assert.IsFalse(service.IsConfigValid);
            AssertRejectedLocally(rig, service, "a", LevelUpStatus.InvalidConfig);
        }

        [Test]
        public void TryLevelUp_ServerRejects_MapsStatus_NoChange()
        {
            // Máy tưởng có 1000 Coin nhưng server chỉ có 50: server là bản chính.
            var (rig, service) = Make(coin: 1000);
            rig.Server.State.Coin = 50;

            Assert.AreEqual(LevelUpStatus.NotEnoughCoin, service.TryLevelUpAsync("a").Sync().Status);
            Assert.AreEqual((1, 0, 1), (rig.Server.CommandCalls, _applyCalls, service.GetLevel("a")));
        }

        [Test]
        public void TryLevelUp_Offline_NoChange()
        {
            var (rig, service) = Make(coin: 1000);
            rig.Server.FailNext(OnlineStatus.NetworkError);

            var result = service.TryLevelUpAsync("a").Sync();

            Assert.AreEqual((LevelUpStatus.Offline, 1), (result.Status, result.LevelAfter));
            Assert.AreEqual((1000L, 0), (_wallet.Get(CurrencyType.Coin), _applyCalls));
        }

        [Test]
        public void ApplyFailure_SavedFalse_KeepsMemory()
        {
            var (_, service) = Make(coin: 1000);
            _applyResult = false;

            var result = service.TryLevelUpAsync("a").Sync();

            Assert.AreEqual((LevelUpStatus.Success, false, 2), (result.Status, result.Saved, service.GetLevel("a")));
        }

        // Coin quán chưa gửi phải tới server trước lệnh tiêu Coin, nhưng chỉ khi lệnh thật sự được gửi.
        [Test]
        public void PendingCoin_StagedOnlyWhenACommandIsSent()
        {
            var staged = 0;
            var (_, service) = Make(coin: 1000, stage: () => staged++);
            service.TryLevelUpAsync("nope").Sync();
            Assert.AreEqual(0, staged);
            service.TryLevelUpAsync("a").Sync();
            Assert.AreEqual(1, staged);
        }

        [Test]
        public void GetLevel_ClampedToCap_StoredLevelKept()
        {
            var (_, service) = Make(coin: 0, levelOfA: 99);
            Assert.AreEqual(20, service.GetLevel("a"));
            Assert.AreEqual(99, _save.CharacterLevels[0].Level, "stored level is never overwritten");
            Assert.AreEqual(1, service.GetLevel("nope"));
            Assert.AreEqual(1, service.GetLevel(null));
        }

        [Test]
        public void GetNextCost_UsesTargetLevel()
        {
            var (_, service) = Make(coin: 0, levelOfA: 4);
            Assert.AreEqual(500, service.GetNextCost("a"));
        }
    }
}
