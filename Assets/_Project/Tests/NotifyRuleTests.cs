using System.Linq;
using BunDauPeo.Core;
using BunDauPeo.Missions;
using BunDauPeo.UI;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Alerts chỉ còn thưởng chưa nhận (spec 2026-12-04 Việc 2): MissionReward, GiftReward.
    public class NotifyRuleTests
    {
        [TearDown]
        public void ResetLanguage() => GameLanguage.Current = Language.Vi;

        private static NotifySnapshot Snap(bool daily = false, bool newbie = false, bool gift = false, bool iconic = false, string story = null) => new NotifySnapshot(daily, newbie, gift, iconic, story);

        [Test]
        public void Kinds_RewardsThenIconicWaiting_InOrder() =>
            CollectionAssert.AreEqual(new[] { NotifyKind.MissionReward, NotifyKind.GiftReward, NotifyKind.IconicWaiting, NotifyKind.StoryNew }, System.Enum.GetValues(typeof(NotifyKind)));

        [Test]
        public void Rows_StoryNew_LastRow_LightsTheDot_AndShowsItsLabel()
        {
            var snap = Snap(gift: true, story: "Cốt truyện mới: Cô Mai · Đoạn 2");
            CollectionAssert.AreEqual(new[] { NotifyKind.GiftReward, NotifyKind.StoryNew }, NotifyRule.Rows(snap));
            Assert.IsTrue(NotifyRule.HasAny(Snap(story: "x")));
            Assert.AreEqual("Cốt truyện mới: Cô Mai · Đoạn 2", NotifyRule.Text(NotifyKind.StoryNew, snap));
            Assert.IsFalse(NotifyRule.HasAny(Snap(story: "")), "empty label = no row");
        }

        [Test]
        public void Rows_BothRewards_MissionThenGift()
        {
            CollectionAssert.AreEqual(new[] { NotifyKind.MissionReward, NotifyKind.GiftReward }, NotifyRule.Rows(Snap(daily: true, gift: true)));
            CollectionAssert.AreEqual(new[] { NotifyKind.MissionReward }, NotifyRule.Rows(Snap(newbie: true)), "either tab lights the row");
            CollectionAssert.AreEqual(new[] { NotifyKind.MissionReward }, NotifyRule.Rows(Snap(daily: true, newbie: true)));
            CollectionAssert.AreEqual(new[] { NotifyKind.GiftReward }, NotifyRule.Rows(Snap(gift: true)));
        }

        [Test]
        public void Rows_IconicWaiting_LastRowAndLightsTheDot()
        {
            CollectionAssert.AreEqual(new[] { NotifyKind.IconicWaiting }, NotifyRule.Rows(Snap(iconic: true)));
            CollectionAssert.AreEqual(new[] { NotifyKind.GiftReward, NotifyKind.IconicWaiting }, NotifyRule.Rows(Snap(gift: true, iconic: true)));
            Assert.IsTrue(NotifyRule.HasAny(Snap(iconic: true)));
            Assert.AreEqual("Khách quen đang đợi", NotifyRule.Text(NotifyKind.IconicWaiting, Snap(iconic: true)));
            GameLanguage.Current = Language.En;
            Assert.AreEqual("A regular is waiting", NotifyRule.Text(NotifyKind.IconicWaiting, Snap(iconic: true)));
        }

        [Test]
        public void Rows_NothingToClaim_EmptyAndNoDot()
        {
            Assert.AreEqual(0, NotifyRule.Rows(Snap()).Count);
            Assert.IsFalse(NotifyRule.HasAny(Snap()));
            Assert.IsFalse(NotifyRule.HasAny(default), "default snapshot (no services) shows no dot");
        }

        [Test]
        public void HasAny_DotWhenAnyRewardLeft()
        {
            Assert.IsTrue(NotifyRule.HasAny(Snap(daily: true)));
            Assert.IsTrue(NotifyRule.HasAny(Snap(newbie: true)));
            Assert.IsTrue(NotifyRule.HasAny(Snap(gift: true)));
            Assert.IsTrue(NotifyRule.HasAny(Snap(true, true, true)));
        }

        [Test]
        public void MissionReward_TabChoice_DailyThenNewbie()
        {
            Assert.AreEqual(MissionService.TabDaily, NotifyRule.MissionTab(Snap(daily: true, newbie: true)));
            Assert.AreEqual(MissionService.TabDaily, NotifyRule.MissionTab(Snap(daily: true)));
            Assert.AreEqual(MissionService.TabNewbie, NotifyRule.MissionTab(Snap(newbie: true)));
        }

        [Test]
        public void Text_RewardRows_ViAndEn()
        {
            Assert.AreEqual("Có phần thưởng nhiệm vụ chưa nhận", NotifyRule.Text(NotifyKind.MissionReward, Snap(daily: true)));
            Assert.AreEqual("Có quà chưa nhận", NotifyRule.Text(NotifyKind.GiftReward, Snap(gift: true)));
            GameLanguage.Current = Language.En;
            Assert.AreEqual("Mission rewards to claim", NotifyRule.Text(NotifyKind.MissionReward, Snap(daily: true)));
            Assert.AreEqual("Gifts to claim", NotifyRule.Text(NotifyKind.GiftReward, Snap(gift: true)));
        }

        [Test]
        public void RemovedKinds_NoLongerInTextTable()
        {
            foreach (var key in new[] { "notify.incident", "notify.afk", "notify.stamina_full", "notify.star_up" })
                Assert.IsFalse(UiText.AllEntries.Any(e => e.Key == key), key);
        }
    }
}
