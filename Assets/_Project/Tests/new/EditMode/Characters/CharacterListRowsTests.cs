using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    public class CharacterListRowsTests
    {
        private PlayerSave _save;
        private Roster _roster;
        private StarService _stars;

        [SetUp]
        public void SetUp()
        {
            var a = CombatTestData.Hero("a", hp: 1000, attack: 100);
            var b = CombatTestData.Hero("b");
            var catalog = TestData.Catalog(a, b);
            _save = new PlayerSave();
            _roster = new Roster(_save, catalog);
            _roster.Add("a");
            _roster.Add("b");
            _stars = ServerRig.IdleStars(_save, _roster, catalog, ScriptableObject.CreateInstance<StarConfig>());
        }

        [Test]
        public void Build_OwnedOrder_AndValues()
        {
            _roster.AddFragments("a", 3);

            var rows = CharacterListRows.Build(_roster, _stars);

            Assert.AreEqual("a", rows[0].Character.Id);
            Assert.AreEqual("b", rows[1].Character.Id);
            Assert.AreEqual(_stars.GetStars("a"), rows[0].Stars);
            Assert.AreEqual(3, rows[0].Fragments);
            Assert.AreEqual(2, rows[0].NextCost);
            Assert.IsTrue(rows[0].CanStarUp);
            Assert.IsFalse(rows[0].IsMax);
            Assert.AreEqual(1000, rows[0].Now.HP);
            Assert.AreEqual(1100, rows[0].Next.HP);
        }

        [Test]
        public void Rows_IncludeEffectiveLevel()
        {
            var config = ScriptableObject.CreateInstance<LevelConfig>();
            var starConfig = ScriptableObject.CreateInstance<StarConfig>();
            var catalog = TestData.Catalog(TestData.Character("a"), TestData.Character("b"));
            // Người chơi Lv1: cấp nhân vật không còn kẹp theo cấp người chơi (spec Item 7.2).
            _save.CharacterLevels.Add(new CharacterLevelEntry { CharacterId = "a", Level = 9 });
            var levels = ServerRig.IdleLevels(_save, _roster, new Wallet(_save), catalog);

            var rows = CharacterListRows.Build(_roster, _stars, levels, config, starConfig);

            Assert.AreEqual(9, rows[0].Level);
            Assert.AreEqual(1, rows[1].Level);
            Assert.AreEqual(1160, rows[0].Now.HP, "Lv9 = +16% on 1000");
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(starConfig);
        }

        // Ví do test nạp.
        private (CharacterLevelService Levels, Wallet Wallet, LevelConfig Config, StarConfig StarConfig) LevelRig()
        {
            var config = ScriptableObject.CreateInstance<LevelConfig>();
            var catalog = TestData.Catalog(TestData.Character("a"), TestData.Character("b"));
            var wallet = new Wallet(_save);
            var levels = ServerRig.IdleLevels(_save, _roster, wallet, catalog);
            return (levels, wallet, config, ScriptableObject.CreateInstance<StarConfig>());
        }

        // Đủ lọ và đủ Coin cho đúng một cấp.
        private void Fund(CharacterLevelService levels, Wallet wallet, string id)
        {
            _save.Items.Add(new ItemCount("item_exp_s", 2));
            wallet.Grant(CurrencyType.Coin, levels.GetNextCost(id));
        }

        [Test]
        public void CanLevelUp_NeedsPotionsCoinAndRoomUnderCap()
        {
            var (levels, wallet, config, starConfig) = LevelRig();

            Assert.IsFalse(CharacterListRows.Build(_roster, _stars, levels, config, starConfig)[0].CanLevelUp, "nothing");
            wallet.Grant(CurrencyType.Coin, 1000);
            Assert.IsFalse(CharacterListRows.Build(_roster, _stars, levels, config, starConfig)[0].CanLevelUp, "coin but no potion");
            _save.Balances.Clear();
            _save.Items.Add(new ItemCount("item_exp_s", 2));
            wallet.Grant(CurrencyType.Coin, levels.GetNextCost("a") - 1);
            Assert.IsFalse(CharacterListRows.Build(_roster, _stars, levels, config, starConfig)[0].CanLevelUp, "one coin short");
            wallet.Grant(CurrencyType.Coin, 1);
            var rows = CharacterListRows.Build(_roster, _stars, levels, config, starConfig);
            Assert.IsTrue(rows[0].CanLevelUp, "enough coin, Lv1 < cap");
            Assert.IsFalse(rows[0].CanStarUp, "coin only: no star-up dot");
            Assert.IsFalse(CharacterListRows.Build(_roster, _stars)[0].CanLevelUp, "no level service: no dot");

            _save.CharacterLevels.Add(new CharacterLevelEntry { CharacterId = "b", Level = 20 });
            Fund(levels, wallet, "b");
            Assert.AreEqual(20, levels.GetLevel("b"));
            Assert.IsFalse(CharacterListRows.Build(_roster, _stars, levels, config, starConfig)[1].CanLevelUp, "already at the cap");
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(starConfig);
        }

        // Chấm tab Nhân vật: có ít nhất một nhân vật sở hữu đủ mảnh nâng sao (đủ Coin nâng cấp không tính).
        [Test]
        public void AnyCanStarUp_TrueOnlyWithEnoughFragments_NotForCoinOrMax()
        {
            var (levels, wallet, config, starConfig) = LevelRig();
            Assert.IsFalse(CharacterListRows.AnyCanStarUp(_roster, _stars), "nothing");
            Fund(levels, wallet, "a");
            Assert.IsFalse(CharacterListRows.AnyCanStarUp(_roster, _stars), "coin only");
            _roster.AddFragments("a", 2);
            Assert.IsTrue(CharacterListRows.AnyCanStarUp(_roster, _stars), "fragments for a star");
            _save.SetFragments("a", 0); _roster.NotifyChanged();
            Assert.IsFalse(CharacterListRows.AnyCanStarUp(_roster, _stars), "spent again");
            _save.StarUps.Add(new StarUpEntry { CharacterId = "b", Count = 9 });
            _roster.AddFragments("b", 50);
            Assert.IsFalse(CharacterListRows.AnyCanStarUp(_roster, _stars), "max star");
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(starConfig);
        }

        [Test]
        public void CanStarUp_OnlyFragments_CoinAloneDoesNotCount_NotMaxed()
        {
            var (levels, wallet, config, starConfig) = LevelRig();

            CharacterListRow RowOf(int i) => CharacterListRows.Build(_roster, _stars, levels, config, starConfig)[i];

            Assert.IsFalse(RowOf(0).CanStarUp, "nothing");
            _roster.AddFragments("a", 2);
            Assert.IsTrue(RowOf(0).CanStarUp);
            Assert.IsFalse(RowOf(0).CanLevelUp);
            Assert.IsTrue(RowOf(0).CanStarUp, "fragments only");

            _save.SetFragments("a", 0); _roster.NotifyChanged();
            Fund(levels, wallet, "a");
            Assert.IsFalse(RowOf(0).CanStarUp, "coin only: no dot");
            Assert.IsTrue(RowOf(0).CanLevelUp);

            _roster.AddFragments("a", 2);
            Assert.IsTrue(RowOf(0).CanStarUp && RowOf(0).CanLevelUp, "both");

            _save.StarUps.Add(new StarUpEntry { CharacterId = "b", Count = 9 });
            _save.CharacterLevels.Add(new CharacterLevelEntry { CharacterId = "b", Level = 3 });
            _roster.AddFragments("b", 50);
            Fund(levels, wallet, "b");
            Assert.IsTrue(RowOf(1).IsMax);
            Assert.IsFalse(RowOf(1).CanStarUp, "max star: no dot even with fragments and potion");
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(starConfig);
        }

        [Test]
        public void Build_ShortOrMax_CannotStarUp()
        {
            _roster.AddFragments("a", 1);
            Assert.IsFalse(CharacterListRows.Build(_roster, _stars)[0].CanStarUp, "1 fragment < cost 2");

            _save.StarUps.Add(new StarUpEntry { CharacterId = "b", Count = 9 });
            _roster.AddFragments("b", 50);
            var max = CharacterListRows.Build(_roster, _stars)[1];
            Assert.AreEqual(5, max.Stars);
            Assert.IsTrue(max.IsMax);
            Assert.AreEqual(0, max.NextCost);
            Assert.IsFalse(max.CanStarUp, "plenty of fragments but already 5 stars");
            Assert.AreEqual(max.Now.HP, max.Next.HP);
        }
    }
}
