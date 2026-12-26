using System;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Trò câu cá (spec Quán 3.4). Số mặc định của FishingConfig là số thật.
    public class FishingGameTests
    {
        private FishingConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<FishingConfig>();

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_config);

        private FishingGame Game(ItemRarity rarity = ItemRarity.Common, int seed = 5) => new(_config, rarity, new System.Random(seed));

        private void Edit(string field, float value) => TestData.Edit(_config, so => so.FindProperty(field).floatValue = value);

        [Test]
        public void Hold_ZoneRises_Release_Falls()
        {
            var game = Game();
            game.Step(0.2f, true);
            var held = game.ZonePosition;
            Assert.Greater(held, 0.5f);
            game.Step(0.6f, false);
            Assert.Less(game.ZonePosition, held);
        }

        [Test]
        public void FishInZone_FillsIn15Seconds()
        {
            // Vùng xanh phủ cả thanh: cá luôn nằm trong.
            Edit("_zoneSize", 1f);
            var game = Game();
            var seconds = 0f;
            while (game.Result == FishingResult.Playing && seconds < 60f)
            {
                game.Step(1f / 60f, false);
                seconds += 1f / 60f;
            }

            Assert.AreEqual(FishingResult.Caught, game.Result);
            Assert.AreEqual(15f, seconds, 1f);
        }

        [Test]
        public void FishOutside_DrainsToLost()
        {
            Edit("_zoneSize", 0.001f);
            var game = Game();
            for (var i = 0; i < 60 * 60 && game.Result == FishingResult.Playing; i++) game.Step(1f / 60f, false);
            Assert.AreEqual(FishingResult.Lost, game.Result);
            Assert.AreEqual(0f, game.Progress);
        }

        [Test]
        public void RarerFish_MovesFaster()
        {
            float Travel(ItemRarity rarity)
            {
                Edit("_zoneSize", 1f);
                var game = Game(rarity);
                var (total, last) = (0f, game.FishPosition);
                for (var i = 0; i < 600; i++)
                {
                    game.Step(1f / 120f, false);
                    total += Math.Abs(game.FishPosition - last);
                    last = game.FishPosition;
                }

                return total;
            }

            Assert.Less(Travel(ItemRarity.Common), Travel(ItemRarity.Rare));
            Assert.Less(Travel(ItemRarity.Rare), Travel(ItemRarity.Legendary));
        }

        [Test]
        public void SameSeed_SameFish_AnyFrameRate()
        {
            var (slow, fast) = (Game(), Game());
            for (var second = 0; second < 4; second++)
            {
                var hold = second % 2 == 0;
                for (var i = 0; i < 30; i++) slow.Step(1f / 30f, hold);
                for (var i = 0; i < 60; i++) fast.Step(1f / 60f, hold);
            }

            Assert.AreEqual(slow.FishPosition, fast.FishPosition, 0.01f);
            Assert.AreEqual(slow.ZonePosition, fast.ZonePosition, 0.01f);
            Assert.AreEqual(slow.Progress, fast.Progress, 0.01f);
        }
    }
}
