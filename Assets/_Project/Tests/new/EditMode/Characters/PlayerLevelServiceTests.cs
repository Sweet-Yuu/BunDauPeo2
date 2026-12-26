using BunDauPeo.Characters;
using BunDauPeo.Core;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Cấp chỉ suy ra từ PlayerSave.PlayerExp (server cộng); service không tự cộng EXP hay thưởng.
    public class PlayerLevelServiceTests
    {
        private PlayerSave _save;
        private LevelConfig _config;
        private int _persists;
        private int _changed;

        [SetUp]
        public void SetUp()
        {
            _save = new PlayerSave();
            _config = ScriptableObject.CreateInstance<LevelConfig>();
            _persists = 0;
            _changed = 0;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        private PlayerLevelService Make()
        {
            var service = new PlayerLevelService(_save, _config, () => { _persists++; return true; });
            service.Changed += () => _changed++;
            return service;
        }

        [Test]
        public void DemoCapNotice_PendingOnlyAtMaxLevel_AndShownOnce()
        {
            var s = Make();
            Assert.IsFalse(s.DemoCapNoticePending);

            s.GainExp(_save, 10_000_000);
            Assert.IsTrue(s.IsMaxLevel);
            Assert.IsTrue(s.DemoCapNoticePending);

            var before = _persists;
            s.MarkDemoCapNoticeSeen();
            Assert.IsFalse(s.DemoCapNoticePending);
            Assert.IsTrue(_save.DemoCapNoticeSeen);
            Assert.Greater(_persists, before);

            s.MarkDemoCapNoticeSeen();
            Assert.AreEqual(before + 1, _persists, "second mark does not save again");
        }

        [Test]
        public void NewSave_IsLevel1WithZeroExp()
        {
            var s = Make();
            Assert.AreEqual((1, 0L, 10L, false), (s.Level, s.Exp, s.ExpToNext, s.IsMaxLevel));
        }

        [Test]
        public void PlayerLevelService_LevelFromStateExp()
        {
            var s = Make();
            _save.PlayerExp = 9;
            Assert.AreEqual((1, 9L, 10L), (s.Level, s.Exp, s.ExpToNext));
            _save.PlayerExp = 10;
            Assert.AreEqual((2, 0L), (s.Level, s.Exp));
            _save.PlayerExp = 10 + 10 + 5;   // Lv1→2→3, 5 dư
            Assert.AreEqual((3, 5L), (s.Level, s.Exp));
            _save.PlayerExp = -5;
            Assert.AreEqual((1, 0L), (s.Level, s.Exp), "broken save");
        }

        [Test]
        public void ExpBeyondMaxLevel_StaysAtMax()
        {
            var s = Make();
            _save.PlayerExp = long.MaxValue;
            Assert.IsTrue(s.IsMaxLevel);
            Assert.AreEqual((30, 0L, 0L), (s.Level, s.Exp, s.ExpToNext));
        }

        // Mọi lệnh đều áp state: chỉ phát Changed khi EXP đổi, vì người nghe vẽ lại cả quán.
        [Test]
        public void NotifyStateApplied_ChangedOnlyWhenExpChanged()
        {
            var s = Make();
            s.NotifyStateApplied();
            Assert.AreEqual(0, _changed);
            s.GainExp(_save, 10);
            Assert.AreEqual(1, _changed);
            s.NotifyStateApplied();
            Assert.AreEqual((1, 0), (_changed, _persists));
        }

        [Test]
        public void LevelRewardBetween_SumsEachLevelReached()
        {
            var s = Make();
            Assert.AreEqual(400, s.LevelRewardBetween(1, 2));
            Assert.AreEqual(400 + 600, s.LevelRewardBetween(1, 3));
            Assert.AreEqual(0, s.LevelRewardBetween(3, 3));
        }

        [Test]
        public void PotionsBetween_MatchesServerRewards()
        {
            var potions = Make().PotionsBetween(9, 12);
            Assert.AreEqual(1, potions.Count);
            Assert.AreEqual(("item_exp_m", 1 + 2 + 2L), (potions[0].Id, potions[0].Count), "level 10: one, levels 11 and 12: two each");
            Assert.AreEqual(0, Make().PotionsBetween(3, 3).Count);
        }

        [Test]
        public void InvalidConfig_IsLevel1()
        {
            TestData.Edit(_config, so => so.FindProperty("_expPerTargetLevel").intValue = 0);
            var s = Make();
            _save.PlayerExp = 500;
            Assert.IsFalse(s.IsConfigValid);
            Assert.AreEqual((1, 0L), (s.Level, s.Exp));
        }
    }
}
