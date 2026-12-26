using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Core;
using BunDauPeo.EditorTools;
using BunDauPeo.Missions;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using static BunDauPeo.Tests.CafeTestData;

namespace BunDauPeo.Tests
{
    // Thư món thừa và chấm đỏ của quán mới (spec Quán 3.2, 3.8).
    public class CafeNoticeTests
    {
        private CafeRig _rig;

        [SetUp]
        public void SetUp() => _rig = new CafeRig(DayWithHot(Data(), MilkTea));

        private void SeedKitchen(params ItemCount[] counter) => _rig.Seed(s =>
        {
            AddBuilding(s, Kitchen, 1, _rig.Now);
            s.Cafe.DishDay = s.Cafe.FishDay = MissionRules.DayIndex(_rig.Now);
            s.Cafe.Counter.AddRange(counter);
        });

        private void NextDay()
        {
            _rig.Now = _rig.Now.AddDays(1);
            _rig.Cafe.Tick();
        }

        [Test]
        public void Mail_Leftover_ShowsDishLinesAndCoin()
        {
            SeedKitchen(new ItemCount(MatchaLatte, 6), new ItemCount(MilkTea, 10));
            NextDay();
            var mail = new RewardMailSource(_rig.Save).Items().Single();
            Assert.AreEqual("mail.leftover_title", mail.TitleKey);
            Assert.AreEqual((60 * 6 + 30 * 10) * 70 / 100, mail.Coin);
            Assert.IsTrue(mail.HasAttachments);
            CollectionAssert.AreEquivalent(new[] { (MatchaLatte, 6L), (MilkTea, 10L) }, mail.Dishes.Select(d => (d.Id, d.Count)));

            var config = AssetDatabase.LoadAssetAtPath<CafeConfig>(CafeDataSetup.ConfigPath);
            var latte = CafeViewText.LeftoverLines(mail.Dishes, config).Single(l => l.Contains(config.Dish(MatchaLatte).DisplayName));
            StringAssert.Contains("×6", latte);
            StringAssert.Contains("252", latte);
        }

        [Test]
        public void Mail_WhileOpenAtMidnight_BadgeAppears()
        {
            SeedKitchen(new ItemCount(MilkTea, 10));
            var rewards = new RewardMailService(_rig.Server, _rig.Gate, _rig.Apply);
            // Trong game: GameSession.StateApplied.
            _rig.Cafe.Changed += rewards.NotifyStateApplied;
            using var mail = new MailService(_rig.Save, () => true, new List<IMailSource> { new RewardMailSource(_rig.Save) }, null, null, rewards);
            var dot = false;
            mail.Changed += () => dot = mail.HasRedDot();
            Assert.IsFalse(mail.HasRedDot());
            NextDay();
            Assert.IsTrue(dot, "chấm đỏ hiện mà không cần mở lại trang");
        }

        [Test]
        public void Dot_Build_WhenBuildOrUpgradePossible()
        {
            Assert.IsTrue(CafeDots.Build(_rig.Cafe, ""), "tài khoản mới xây được Bếp");
            Assert.IsFalse(CafeDots.Build(_rig.Cafe, "cấp 4 mở"), "tính năng còn khoá");
            foreach (var id in new[] { Kitchen, Pond, MilkFarm }) Assert.AreEqual(CommandCode.Ok, _rig.Cafe.BuildBuilding(id).Sync(), id);
            Assert.IsFalse(CafeDots.Build(_rig.Cafe, ""), "cấp 1 không còn gì xây hay nâng được");
        }

        [Test]
        public void Dot_Hot_OnNewDay_ClearsAfterOpen()
        {
            SeedKitchen();
            Assert.IsTrue(CafeDots.Hot(_rig.Cafe, ""));
            Assert.IsFalse(CafeDots.Hot(_rig.Cafe, "khoá"));
            CafeDots.MarkHotSeen(_rig.Cafe);
            Assert.IsFalse(CafeDots.Hot(_rig.Cafe, ""));
            NextDay();
            Assert.IsTrue(CafeDots.Hot(_rig.Cafe, ""), "sang ngày thì món Hot đổi");
        }
    }
}
