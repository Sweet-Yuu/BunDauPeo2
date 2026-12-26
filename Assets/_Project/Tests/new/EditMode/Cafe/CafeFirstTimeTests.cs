using System;
using BunDauPeo.Rules;
using NUnit.Framework;
using static BunDauPeo.Tests.CafeTestData;

namespace BunDauPeo.Tests
{
    // Ưu đãi lần đầu của quán (spec hành trình 6.2): mẻ nấu đầu, quà công trình mới, lượt câu đầu.
    public class CafeFirstTimeTests
    {
        private GameData _data;
        private DateTime _now;
        private int _ids;

        [SetUp]
        public void SetUp()
        {
            _data = Data();
            _data.Cafe.FirstCookSeconds = 10;
            foreach (var b in _data.Cafe.Buildings)
                if (b.Kind == (int)BuildingKind.Farm) b.FirstBuildGift = 10;
            _now = At(DayWithHot(_data, MilkTea), 9, 0);
            _ids = 0;
        }

        private ServerContext Ctx(DateTime now) => new ServerContext { NowUtc = now, NewId = () => "id" + ++_ids, Random = new Random(1) };

        [Test]
        public void FirstCookEver_10s_SecondCook_1800s()
        {
            var s = State();
            AddBuilding(s, Kitchen, 1, _now);
            s.Items.Add(new ItemCount(Milk, 10));
            s.Items.Add(new ItemCount(Tea, 10));
            foreach (var (slot, seconds) in new[] { (0, 10), (1, 1800) })
            {
                Assert.AreEqual(CommandCode.Ok, ServerHandlers.CookDish(s, _data, Ctx(_now), slot, MilkTea, 1).Code);
                Assert.AreEqual(_now.AddSeconds(seconds).Ticks, s.Cafe.CookSlots[slot].EndUtcTicks, "slot " + slot);
            }
        }

        // Thanh tiến độ của mẻ đầu chạy theo 10 giây, không theo 30 phút.
        [Test]
        public void FirstCook_ProgressBar_Uses10Seconds()
        {
            var rig = new CafeRig(DayWithHot(Data(), MilkTea));
            rig.Data.Cafe.FirstCookSeconds = 10;
            rig.Seed(s =>
            {
                AddBuilding(s, Kitchen, 1, rig.Now);
                s.Cafe.DishDay = s.Cafe.FishDay = MissionRules.DayIndex(rig.Now);
                Give(s, Milk, 10);
                Give(s, Tea, 10);
            });
            Assert.AreEqual(CommandCode.Ok, rig.Cafe.CookDish(0, MilkTea, 1).Sync());
            rig.Now = rig.Now.AddSeconds(1);
            Assert.AreEqual(CommandCode.Ok, rig.Cafe.CookDish(1, MilkTea, 1).Sync());
            Assert.AreEqual(10, rig.Cafe.CookSecondsOf(rig.Cafe.State.CookSlots[0]));
            Assert.AreEqual(1800, rig.Cafe.CookSecondsOf(rig.Cafe.State.CookSlots[1]));
        }

        [Test]
        public void FirstBuild_Farm_Gives10_UpgradeGivesNone()
        {
            var s = State(20, 100_000);
            s.Items.Add(new ItemCount(Blueprint2, 1));
            var r = ServerHandlers.BuildBuilding(s, _data, Ctx(_now), Pond);
            Assert.AreEqual(CommandCode.Ok, r.Code);
            Assert.AreEqual(10, InventoryRules.Count(s, Fish), "given when the build starts");
            Assert.AreEqual(CommandCode.Invalid, ServerHandlers.BuildBuilding(s, _data, Ctx(_now), Pond).Code, "one building, one gift");

            var done = _now.AddSeconds(60);
            Assert.AreEqual(CommandCode.Ok, ServerHandlers.UpgradeBuilding(s, _data, Ctx(done), Pond, 2).Code);
            Assert.AreEqual(10, InventoryRules.Count(s, Fish));
            Assert.AreEqual(CommandCode.Ok, ServerHandlers.BuildBuilding(s, _data, Ctx(done), Kitchen).Code);
            Assert.AreEqual(1, s.Items.Count, "the kitchen gives nothing");
        }

        [Test]
        public void FirstBuild_InventoryFull_RestToMail()
        {
            var s = State();
            s.Items.Add(new ItemCount(Milk, _data.IngredientCap - 4));
            Assert.AreEqual(CommandCode.Ok, ServerHandlers.BuildBuilding(s, _data, Ctx(_now), Pond).Code);
            Assert.AreEqual(4, InventoryRules.Count(s, Fish));
            Assert.AreEqual((1, ServerHandlers.MailSourceBuild), (s.RewardMails.Count, s.RewardMails[0].SourceKey));
            CollectionAssert.AreEqual(new[] { new ItemCount(Fish, 6) }, s.RewardMails[0].Items);
        }

        [Test]
        public void FirstFishingEver_NoTurnUsed_SecondUsesTurn()
        {
            var s = State();
            AddBuilding(s, Pond, 1, _now);
            for (var used = 0; used <= _data.Cafe.FishTurnsPerDay; used++)
            {
                Assert.AreEqual(CommandCode.Ok, ServerHandlers.FishStart(s, _data, Ctx(_now)).Code);
                Assert.AreEqual(used, s.Cafe.FishUsed);
            }

            Assert.AreEqual(CommandCode.NoTurns, ServerHandlers.FishStart(s, _data, Ctx(_now)).Code, "one free turn, then the usual five");
        }
    }
}
