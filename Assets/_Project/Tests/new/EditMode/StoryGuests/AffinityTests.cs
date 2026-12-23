using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Thân thiết 5 mức (spec redesign 6.3): thắng +10, thua −8, không tụt dưới sàn của mức đã đạt; lên mức mở quà một lần.
    public class AffinityTests
    {
        private PlayerSave _save;
        private Wallet _wallet;
        private IconicCustomerDefinition _def;
        private AffinityService _service;
        private int _persisted;

        [SetUp]
        public void SetUp()
        {
            _save = new PlayerSave();
            _persisted = 0;
            _wallet = new Wallet(_save);
            _def = IconicTestData.Def("mai");
            _service = new AffinityService(_save, _wallet, IconicTestData.Config(_def), () => { _persisted++; return true; });
        }

        private void Seed(int points, int level) => _save.Affinity.Add(new AffinityEntry { CustomerId = "mai", Points = points, HighestLevel = level });

        [Test]
        public void NewCustomer_IsStrangerWithNoBonus()
        {
            Assert.AreEqual((0, 0, 1.0, 0), (_service.Level("mai"), _service.Points("mai"), _service.RewardMultiplier("mai"), _service.StoryUnlocked("mai")));
            Assert.AreEqual(0, _service.Level("unknown"));
        }

        [Test]
        public void Win_AddsPoints_AndReachesEachLevelAtItsThreshold()
        {
            var expected = new[] { (3, 1), (8, 2), (16, 3), (28, 4) };
            var wins = 0;
            foreach (var (needed, level) in expected)
            {
                while (wins < needed - 1) { _service.Win(_def); wins++; }
                Assert.AreEqual(level - 1, _service.Level("mai"), $"before win {needed}");
                _service.Win(_def);
                wins++;
                Assert.AreEqual(level, _service.Level("mai"), $"after win {needed}");
            }
            Assert.AreEqual(280, _service.Points("mai"));
        }

        [Test]
        public void Lose_SubtractsPoints_ButNotBelowFloorOfReachedLevel()
        {
            Seed(33, 1);
            var change = _service.Lose("mai");
            Assert.AreEqual(30, _service.Points("mai"), "33-8 clamps to the Quen threshold");
            Assert.AreEqual(1, _service.Level("mai"));
            Assert.AreEqual(30, change.Points);
            _service.Lose("mai");
            Assert.AreEqual(30, _service.Points("mai"), "stays on the floor");
        }

        [Test]
        public void Lose_AtStranger_FloorsAtZero()
        {
            Seed(5, 0);
            _service.Lose("mai");
            Assert.AreEqual(0, _service.Points("mai"));
        }

        [Test]
        public void Lose_AbovePoints_SubtractsExactly()
        {
            Seed(50, 1);
            _service.Lose("mai");
            Assert.AreEqual(42, _service.Points("mai"));
        }

        [Test]
        public void LevelUp_PaysThatLevelsGiftOnce_AndReports()
        {
            Seed(20, 0);
            var change = _service.Win(_def);
            Assert.AreEqual((0, 1), (change.OldLevel, change.NewLevel));
            Assert.AreEqual(100, _wallet.Get(CurrencyType.Coin), "level 1 gift = Coin");
            _service.Lose("mai");
            _service.Win(_def);
            Assert.AreEqual(100, _wallet.Get(CurrencyType.Coin), "level 1 reached again but gift is one-time");
        }

        [Test]
        public void LevelUp_SkippingTwoLevels_PaysBothGifts()
        {
            TestData.Edit(_def, so => so.FindProperty("_levelGifts").GetArrayElementAtIndex(1).FindPropertyRelative("Amount").longValue = 50);
            Seed(79, 0);
            _service.Win(_def);
            Assert.AreEqual(2, _service.Level("mai"));
            Assert.AreEqual(100 + 50, _wallet.Get(CurrencyType.Coin), "level 1 gift + level 2 gift");
        }

        [Test]
        public void RewardMultiplier_FollowsLevel()
        {
            var expected = new[] { 1.0, 1.2, 1.5, 2.0, 2.5 };
            for (var level = 0; level < expected.Length; level++)
            {
                _save.Affinity.Clear();
                if (level > 0) Seed(new[] { 0, 30, 80, 160, 280 }[level], level);
                Assert.AreEqual(expected[level], _service.RewardMultiplier("mai"), 1e-6, $"level {level}");
            }
        }

        [Test]
        public void StoryUnlocked_EqualsHighestLevel_AndNeverShrinks()
        {
            Seed(160, 3);
            Assert.AreEqual(3, _service.StoryUnlocked("mai"));
            _service.Lose("mai");
            Assert.AreEqual(3, _service.StoryUnlocked("mai"));
        }

        [Test]
        public void Win_AndLose_Persist()
        {
            _service.Win(_def);
            _service.Lose("mai");
            Assert.AreEqual(2, _persisted);
        }

        [Test]
        public void SaveRoundTrip_KeepsAffinity()
        {
            _service.Win(_def);
            _service.Win(_def);
            var copy = JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(_save));
            var again = new AffinityService(copy, new Wallet(copy), IconicTestData.Config(_def), () => true);
            Assert.AreEqual(20, again.Points("mai"));
        }

        // --- Cốt truyện: cờ đã xem + đoạn mở khoá (spec redesign 8.1) ---

        [Test]
        public void StoryOpened_FiresOncePerLevelReached_WithTheMatchingSegment()
        {
            var seen = new System.Collections.Generic.List<(string, int)>();
            _service.StoryOpened += u => seen.Add((u.CustomerId, u.Index));
            for (var i = 0; i < 3; i++) _service.Win(_def);
            CollectionAssert.AreEqual(new[] { ("mai", 0) }, seen, "3 wins = Quen opens segment 1");
            for (var i = 0; i < 5; i++) _service.Win(_def);
            CollectionAssert.AreEqual(new[] { ("mai", 0), ("mai", 1) }, seen, "8 wins = Than opens segment 2");
        }

        [Test]
        public void StoryOpened_DoesNotFireWithoutALevelUp()
        {
            var fired = 0;
            _service.StoryOpened += _ => fired++;
            _service.Win(_def);
            _service.Win(_def);
            Assert.AreEqual(0, fired);
            _service.Lose("mai");
            Assert.AreEqual(0, fired);
        }

        [Test]
        public void MarkStorySeen_SetsOneBit_PersistsAndOnlyForUnlockedSegments()
        {
            Seed(80, 2);
            Assert.IsFalse(_service.IsStorySeen("mai", 1));
            var before = _persisted;
            _service.MarkStorySeen("mai", 1);
            Assert.IsTrue(_service.IsStorySeen("mai", 1));
            Assert.IsFalse(_service.IsStorySeen("mai", 0));
            Assert.AreEqual(2, _save.Affinity[0].StorySeen, "bit 1");
            Assert.Greater(_persisted, before);
            _service.MarkStorySeen("mai", 3);
            Assert.IsFalse(_service.IsStorySeen("mai", 3), "segment 4 is still locked");
            _service.MarkStorySeen("nobody", 0);
            Assert.AreEqual(1, _save.Affinity.Count, "unknown guest creates no entry");
        }

        [Test]
        public void Unseen_CountsOpenSegmentsNotYetSeen_AndFirstUnseenPointsAtTheEarliest()
        {
            Seed(160, 3);
            Assert.AreEqual(3, _service.UnseenCount("mai"));
            Assert.AreEqual(3, _service.UnseenTotal());
            _service.MarkStorySeen("mai", 0);
            Assert.AreEqual(2, _service.UnseenCount("mai"));
            var first = _service.FirstUnseen();
            Assert.AreEqual(("mai", 1), (first.Value.CustomerId, first.Value.Index));
            _service.MarkStorySeen("mai", 1);
            _service.MarkStorySeen("mai", 2);
            Assert.AreEqual(0, _service.UnseenTotal());
            Assert.IsNull(_service.FirstUnseen());
        }

        [Test]
        public void StrangerHasNothingUnseen()
        {
            Assert.AreEqual(0, _service.UnseenTotal());
            Assert.IsNull(_service.FirstUnseen());
        }
    }
}
