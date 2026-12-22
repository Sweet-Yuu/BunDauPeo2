using BunDauPeo.Characters;
using BunDauPeo.Core;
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
            var a = CombatTestData.Hero("a", hp: 1000, attack: 100, defense: 50, speed: 110);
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
            Assert.AreEqual(110, rows[0].Next.Speed);
        }

        [Test]
        public void Rows_IncludeEffectiveLevel()
        {
            var config = ScriptableObject.CreateInstance<LevelConfig>();
            var starConfig = ScriptableObject.CreateInstance<StarConfig>();
            var catalog = TestData.Catalog(TestData.Character("a"), TestData.Character("b"));
            // Người chơi Lv3 (tổng EXP của hai bậc đầu); "a" lưu Lv9 nhưng cấp hiệu lực kẹp ở 3.
            _save.PlayerExp = config.ExpToNext(1) + config.ExpToNext(2);
            _save.CharacterLevels.Add(new CharacterLevelEntry { CharacterId = "a", Level = 9 });
            var player = new PlayerLevelService(_save, new Wallet(_save), config, () => true);
            var levels = new CharacterLevelService(_save, _roster, new Wallet(_save), catalog, config, player, () => true);

            var rows = CharacterListRows.Build(_roster, _stars, levels, config, starConfig);

            Assert.AreEqual(3, rows[0].Level);
            Assert.AreEqual(1, rows[1].Level);
            Assert.AreEqual(1040, rows[0].Now.HP, "Lv3 = +4% on 1000");
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(starConfig);
        }

        // Dựng cấp cho người chơi Lv3 (tổng EXP hai bậc đầu); ví do test nạp.
        private (CharacterLevelService Levels, Wallet Wallet, LevelConfig Config, StarConfig StarConfig) LevelRig()
        {
            var config = ScriptableObject.CreateInstance<LevelConfig>();
            var catalog = TestData.Catalog(TestData.Character("a"), TestData.Character("b"));
            _save.PlayerExp = config.ExpToNext(1) + config.ExpToNext(2);
            var wallet = new Wallet(_save);
            var player = new PlayerLevelService(_save, wallet, config, () => true);
            var levels = new CharacterLevelService(_save, _roster, wallet, catalog, config, player, () => true);
            return (levels, wallet, config, ScriptableObject.CreateInstance<StarConfig>());
        }

        private void Fund(CharacterLevelService levels, Wallet wallet, string id, bool potion = true, bool coin = true)
        {
            var (p, c) = levels.GetNextCost(id);
            if (potion) wallet.Add(CurrencyType.ExpPotion, p);
            if (coin) wallet.Add(CurrencyType.Coin, c);
        }

        [Test]
        public void CanLevelUp_NeedsPotionCoinAndRoomUnderPlayerLevel()
        {
            var (levels, wallet, config, starConfig) = LevelRig();

            Assert.IsFalse(CharacterListRows.Build(_roster, _stars, levels, config, starConfig)[0].CanLevelUp, "empty wallet");
            Fund(levels, wallet, "a", coin: false);
            Assert.IsFalse(CharacterListRows.Build(_roster, _stars, levels, config, starConfig)[0].CanLevelUp, "potion but no coin");
            wallet.Add(CurrencyType.Coin, levels.GetNextCost("a").Coin);
            var rows = CharacterListRows.Build(_roster, _stars, levels, config, starConfig);
            Assert.IsTrue(rows[0].CanLevelUp, "potion + coin, Lv1 < player Lv3");
            Assert.IsFalse(rows[0].CanStarUp, "potion + coin only: no star-up dot");
            Assert.IsFalse(CharacterListRows.Build(_roster, _stars)[0].CanLevelUp, "no level service: no dot");

            _save.CharacterLevels.Add(new CharacterLevelEntry { CharacterId = "b", Level = 3 });
            Fund(levels, wallet, "b");
            Assert.AreEqual(3, levels.GetLevel("b"));
            Assert.IsFalse(CharacterListRows.Build(_roster, _stars, levels, config, starConfig)[1].CanLevelUp, "already at player level");
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(starConfig);
        }

        // Chấm tab Nhân vật: có ít nhất một nhân vật sở hữu đủ mảnh nâng sao (đủ thuốc không tính).
        [Test]
        public void AnyCanStarUp_TrueOnlyWithEnoughFragments_NotForPotionOrMax()
        {
            var (levels, wallet, config, starConfig) = LevelRig();
            Assert.IsFalse(CharacterListRows.AnyCanStarUp(_roster, _stars), "nothing");
            Fund(levels, wallet, "a");
            Assert.IsFalse(CharacterListRows.AnyCanStarUp(_roster, _stars), "potion + coin only");
            _roster.AddFragments("a", 2);
            Assert.IsTrue(CharacterListRows.AnyCanStarUp(_roster, _stars), "fragments for a star");
            _roster.SpendFragments("a", 2);
            Assert.IsFalse(CharacterListRows.AnyCanStarUp(_roster, _stars), "spent again");
            _save.StarUps.Add(new StarUpEntry { CharacterId = "b", Count = 9 });
            _roster.AddFragments("b", 50);
            Assert.IsFalse(CharacterListRows.AnyCanStarUp(_roster, _stars), "max star");
            Object.DestroyImmediate(config);
            Object.DestroyImmediate(starConfig);
        }

        [Test]
        public void CanStarUp_OnlyFragments_PotionAloneDoesNotCount_NotMaxed()
        {
            var (levels, wallet, config, starConfig) = LevelRig();

            CharacterListRow RowOf(int i) => CharacterListRows.Build(_roster, _stars, levels, config, starConfig)[i];

            Assert.IsFalse(RowOf(0).CanStarUp, "nothing");
            _roster.AddFragments("a", 2);
            Assert.IsTrue(RowOf(0).CanStarUp);
            Assert.IsFalse(RowOf(0).CanLevelUp);
            Assert.IsTrue(RowOf(0).CanStarUp, "fragments only");

            _roster.SpendFragments("a", 2);
            Fund(levels, wallet, "a");
            Assert.IsFalse(RowOf(0).CanStarUp, "potion + coin only: no dot");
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
