using System;
using System.Linq;
using BunDauPeo.Characters;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    public class LevelConfigTests
    {
        private LevelConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<LevelConfig>();

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_config);

        private void Set(string field, int value) => TestData.Edit(_config, so => so.FindProperty(field).intValue = value);

        [Test]
        public void Defaults_AreValid()
        {
            Assert.IsEmpty(_config.Validate());
            Assert.AreEqual(30, _config.MaxPlayerLevel);
            Assert.AreEqual((10L, 560L), (_config.ExpToNext(1), _config.ExpToNext(29)));
        }

        [Test]
        public void ExpToNext_OutsideTable_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _config.ExpToNext(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => _config.ExpToNext(30), "no step after the last level");
        }

        [Test]
        public void Validate_RejectsEmptyExpStep()
        {
            TestData.Edit(_config, so => so.FindProperty("_expToNext.Array.data[3]").longValue = 0);
            Assert.IsTrue(_config.Validate().Any(e => e.StartsWith("ExpToNext")));
        }

        [Test]
        public void ToData_IsDeepCopy()
        {
            var data = _config.ToData();
            Assert.AreEqual((30, 200L, 20, 3), (data.MaxPlayerLevel, data.LevelUpRewardCoinPerLevel, data.ExpPerTargetLevel, data.CoinPerExp));
            Assert.AreEqual((29, 3, 3, 2), (data.ExpToNext.Count, data.LevelRewards.Count, data.CharacterLevelCaps.Count, data.Ascensions.Count));
            data.Ascensions[0].Coin = 1;
            Assert.AreEqual(2000, _config.ToData().Ascensions[0].Coin);
        }

        [Test]
        public void Validate_RejectsNegativeCostsAndRewards()
        {
            Set("_coinPerExp", -1);
            Set("_levelUpRewardCoinPerLevel", -1);
            var errors = _config.Validate();
            foreach (var name in new[] { "CoinPerExp", "LevelUpRewardCoinPerLevel" })
                Assert.IsTrue(errors.Any(e => e.StartsWith(name)), name);
        }

        [Test]
        public void Validate_CapsMustMatchAscensions_AndRise()
        {
            Set("_characterLevelCaps.Array.data[1]", 20);
            Assert.IsTrue(_config.Validate().Any(e => e.StartsWith("CharacterLevelCaps: line 2")));
            Set("_characterLevelCaps.Array.data[1]", 30);
            Set("_ascensions.Array.size", 1);
            Assert.IsTrue(_config.Validate().Any(e => e.StartsWith("CharacterLevelCaps: needs 2")));
        }
    }
}
