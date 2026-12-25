using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    public class GrowthStatsTests
    {
        [Test]
        public void Level1NoStar_ReturnsBase()
        {
            var c = CombatTestData.Hero("x", 1000, 110);
            var s = GrowthStats.Get(c, 0, 1, 10, 2);
            Assert.AreEqual((1000, 110), (s.HP, s.Attack));
        }

        [Test]
        public void Level1_MatchesStarServiceFormula()
        {
            var c = CombatTestData.Hero("x", 1000, 110);
            var config = ScriptableObject.CreateInstance<StarConfig>();
            var catalog = TestData.Catalog(c);
            var save = new BunDauPeo.Core.PlayerSave();
            var stars = ServerRig.IdleStars(save, new Roster(save, catalog), catalog, config);
            for (var n = 0; n <= 4; n++)
            {
                var expected = stars.GetCombatStats(c, n);
                var actual = GrowthStats.Get(c, n, 1, config.StatPercentPerStar, 2);
                Assert.AreEqual((expected.HP, expected.Attack),
                    (actual.HP, actual.Attack), $"starUps {n}");
            }
        }

        [Test]
        public void MamTomOneStarUpLevel5_AddsBothPercents()
        {
            var c = CombatTestData.Hero("x", 1000, 110);
            var s = GrowthStats.Get(c, 1, 5, 10, 2);
            Assert.AreEqual((1180, 130), (s.HP, s.Attack));
        }

        [Test]
        public void RoundsHalfUp()
        {
            var c = CombatTestData.Hero("x", 5, 5);
            Assert.AreEqual(6, GrowthStats.Get(c, 1, 1, 10, 2).HP);
        }

        [Test]
        public void NegativeInputs_ClampedToBase()
        {
            var c = CombatTestData.Hero("x", 1000, 110);
            var s = GrowthStats.Get(c, -3, -5, 10, 2);
            Assert.AreEqual((1000, 110), (s.HP, s.Attack));
        }
    }
}
