using System;
using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Rules;
using NUnit.Framework;
using UnityEngine;
using static BunDauPeo.Tests.CafeTestData;

namespace BunDauPeo.Tests
{
    // Mèo khách, tầng 2, hai bộ đếm nhiệm vụ mới (spec Quán 3.5, 3.6, 3.8).
    public class GuestRulesTests
    {
        private static readonly DateTime Now = At(0, 9, 0);

        private GameData _data;
        private ServerState _s;

        [SetUp]
        public void SetUp()
        {
            _data = Data();
            _s = State(5);
            CafeRules.Settle(_s, _data, Now, () => "mail");
        }

        private ServerContext Ctx() => new ServerContext { NowUtc = Now, NewId = () => "m1" };

        private CommandCode Deliver(int quest) => GuestRules.Deliver(_s, _data, Ctx(), Guest, quest);

        private int Done => _s.Cafe.Guests.Find(g => g.GuestId == Guest)?.QuestsDone ?? 0;

        private void AssertRejected(CommandCode expected, Func<CommandCode> run, string label = "")
        {
            var before = JsonUtility.ToJson(_s);
            Assert.AreEqual(expected, run(), label);
            Assert.AreEqual(before, JsonUtility.ToJson(_s), label + ": the state is untouched");
        }

        private void FinishFive()
        {
            Give(_s, Milk, 50);
            for (var i = 0; i < 5; i++) Assert.AreEqual(CommandCode.Ok, Deliver(i), "quest " + i);
        }

        [Test]
        public void Deliver_TakesItems_GivesReward_Advances()
        {
            Give(_s, Milk, 12);
            Assert.AreEqual(CommandCode.Ok, Deliver(0));
            Assert.AreEqual((2L, 100L, 3L, 1), (InventoryRules.Count(_s, Milk), _s.Gem, InventoryRules.Count(_s, Ticket), Done));
            AssertRejected(CommandCode.NotEnoughItems, () => Deliver(1), "2 of 10 milk");
        }

        [Test]
        public void Deliver_BelowLevel5_NeedPlayerLevel()
        {
            _s = State(4);
            Give(_s, Milk, 10);
            AssertRejected(CommandCode.NeedPlayerLevel, () => Deliver(0));
            AssertRejected(CommandCode.Invalid, () => GuestRules.Deliver(_s, _data, Ctx(), "nope", 0));
        }

        [Test]
        public void Deliver_OldIndex_Rejected()
        {
            Give(_s, Milk, 30);
            Deliver(0);
            Deliver(1);
            foreach (var old in new[] { 0, 1 }) AssertRejected(CommandCode.AlreadyClaimed, () => Deliver(old), "quest " + old);
        }

        [Test]
        public void Deliver_SkipAhead_Rejected()
        {
            Give(_s, Milk, 50);
            AssertRejected(CommandCode.Locked, () => Deliver(1));
            foreach (var index in new[] { -1, 6, 99 }) AssertRejected(CommandCode.Invalid, () => Deliver(index), "index " + index);
        }

        [Test]
        public void Deliver_RewardOverCap_GoesToMail()
        {
            _data.Cafe.Guests[0].Quests[0].RewardItems.Add(new ItemCount(Fish, 25));
            Give(_s, Milk, 10);
            Give(_s, Tea, 280);
            Assert.AreEqual(CommandCode.Ok, Deliver(0));
            Assert.AreEqual((20L, 1), (InventoryRules.Count(_s, Fish), _s.RewardMails.Count), "the 10 milk given away make room first");
            Assert.AreEqual((new ItemCount(Fish, 5), "mail.source.guest", Guest), (_s.RewardMails[0].Items[0], _s.RewardMails[0].SourceKey, _s.RewardMails[0].SourceArg));
        }

        // Quà có Id lạ (dữ liệu hỏng): từ chối trước khi lấy đồ của người chơi.
        [Test]
        public void Deliver_UnknownReward_TakesNothing()
        {
            _data.Cafe.Guests[0].Quests[0].RewardItems.Add(new ItemCount("nope", 1));
            Give(_s, Milk, 10);
            AssertRejected(CommandCode.UnknownItem, () => Deliver(0));
        }

        [Test]
        public void Battle_NeedsClearedStage()
        {
            _data.Cafe.Guests[0].Quests[0] = BattleQuest("order_1");
            AssertRejected(CommandCode.NotCleared, () => Deliver(0));
            _s.ClearedStages.Add("order_1");
            Assert.AreEqual(CommandCode.Ok, Deliver(0));
            Assert.AreEqual((100L, 1), (_s.Gem, Done));
        }

        [Test]
        public void QuestStage_OpenOnlyWhenCurrent()
        {
            _data.Cafe.Guests[0].Quests[1] = BattleQuest("order_1");
            Give(_s, Milk, 10);
            bool Open(string id) => GuestRules.CanEnterQuestStage(_s, _data, id);
            Assert.IsFalse(Open("order_1"), "quest 0 comes first");
            Deliver(0);
            Assert.IsTrue(Open("order_1"));
            Assert.IsFalse(Open("other") || Open("") || Open(null));

            _s.PlayerExp = 0;
            Assert.IsFalse(Open("order_1"), "the guest does not visit below level 5");
            _s = State(5);
            _s.Cafe.Guests.Add(new GuestProgress { GuestId = Guest, QuestsDone = 2 });
            Assert.IsFalse(Open("order_1"), "done");
        }

        [Test]
        public void Hidden_AfterFiveQuests_WithGoldFish_Once()
        {
            var guest = _data.Cafe.Guests[0];
            FinishFive();
            Assert.IsFalse(GuestRules.HiddenReady(_s, guest), "no fish yet");
            AssertRejected(CommandCode.NotEnoughItems, () => Deliver(5));
            Give(_s, Gold, 2);
            Assert.IsTrue(GuestRules.HiddenReady(_s, guest));
            Assert.AreEqual(CommandCode.Ok, Deliver(5));
            Assert.AreEqual((1L, 600L, true, 5), (InventoryRules.Count(_s, Gold), _s.Gem, _s.Cafe.Guests[0].HiddenDone, Done));
            Assert.IsFalse(GuestRules.HiddenReady(_s, guest));
            AssertRejected(CommandCode.AlreadyClaimed, () => Deliver(5));
        }

        [Test]
        public void Hidden_BeforeFive_Rejected()
        {
            Give(_s, Gold, 1);
            Give(_s, Milk, 40);
            for (var i = 0; i < 4; i++) Deliver(i);
            Assert.IsFalse(GuestRules.HiddenReady(_s, _data.Cafe.Guests[0]));
            AssertRejected(CommandCode.Locked, () => Deliver(5));
        }

        // Mèo khách không có nhiệm vụ ẩn: không được nhận quà rỗng hay "xong" một thứ không có.
        [Test]
        public void Hidden_NotDefined_Rejected()
        {
            FinishFive();
            _data.Cafe.Guests[0].Hidden = new QuestData();
            Assert.IsFalse(GuestRules.HiddenReady(_s, _data.Cafe.Guests[0]));
            AssertRejected(CommandCode.Invalid, () => Deliver(5));
        }

        [Test]
        public void Hidden_BattleKind_NeedsClearedStage()
        {
            var guest = _data.Cafe.Guests[0];
            guest.Hidden = BattleQuest("order_1");
            Assert.IsFalse(GuestRules.CanEnterQuestStage(_s, _data, "order_1"), "after the five quests only");
            FinishFive();
            Assert.IsTrue(GuestRules.CanEnterQuestStage(_s, _data, "order_1"));
            Assert.IsFalse(GuestRules.HiddenReady(_s, guest));
            AssertRejected(CommandCode.NotCleared, () => Deliver(5));
            _s.ClearedStages.Add("order_1");
            Assert.IsTrue(GuestRules.HiddenReady(_s, guest));
            Assert.AreEqual(CommandCode.Ok, Deliver(5));
            Assert.IsFalse(GuestRules.CanEnterQuestStage(_s, _data, "order_1"));
        }

        // Cùng một món ghi hai dòng: phải đủ cho cả hai, không phải đủ từng dòng.
        [Test]
        public void Deliver_SameItemOnTwoLines_NeedsBoth()
        {
            _data.Cafe.Guests[0].Quests[0].Needs.Add(new ItemCount(Milk, 10));
            Give(_s, Milk, 19);
            AssertRejected(CommandCode.NotEnoughItems, () => Deliver(0));
            Give(_s, Milk, 1);
            Assert.AreEqual(CommandCode.Ok, Deliver(0));
            Assert.AreEqual(0, InventoryRules.Count(_s, Milk));
        }

        // ---- Tầng 2 ----

        [Test]
        public void UnlockFloor_InOrder_EachWithItsPrice()
        {
            _data.Cafe.FloorCoinCosts.Add(20_000);
            _s.Coin = 30_000;
            AssertRejected(CommandCode.Invalid, () => CafeRules.UnlockFloor(_s, _data, 3), "floor 2 first");
            Assert.AreEqual((CommandCode.Ok, CommandCode.Ok), (CafeRules.UnlockFloor(_s, _data, 2), CafeRules.UnlockFloor(_s, _data, 3)));
            Assert.AreEqual((0L, 2), (_s.Coin, _s.Cafe.UnlockedFloors));
        }

        [Test]
        public void UnlockFloor2_10000Coin_Once()
        {
            CommandCode Unlock(int floor) => CafeRules.UnlockFloor(_s, _data, floor);
            _s.Coin = 9_999;
            AssertRejected(CommandCode.NotEnoughCoin, () => Unlock(2));
            _s.Coin = 25_000;
            foreach (var floor in new[] { -1, 0, 1, 3 }) AssertRejected(CommandCode.Invalid, () => Unlock(floor), "floor " + floor);
            Assert.AreEqual(CommandCode.Ok, Unlock(2));
            Assert.AreEqual((15_000L, 1), (_s.Coin, _s.Cafe.UnlockedFloors));
            AssertRejected(CommandCode.AlreadyClaimed, () => Unlock(2));
        }

        // ---- Bộ đếm nhiệm vụ ----

        private int Progress(int counter)
        {
            _data.Missions.Clear();
            _data.Missions.Add(new MissionData { Id = "m", Tab = 1, Counter = counter, Target = 1 });
            return MissionRules.View(_s, _data, Now, null).Single().Progress;
        }

        [Test]
        public void Mission_CookEver_CountsOnFirstCook()
        {
            var hot = MenuRules.HotDishes(_data.Cafe, _s.Cafe.DishDay)[0];
            AddBuilding(_s, Kitchen, 1, Now);
            foreach (var item in new[] { Milk, Tea, Fish }) Give(_s, item, 5);
            Assert.AreEqual(0, Progress(MissionRules.CounterCookEver));
            Assert.AreEqual(CommandCode.Ok, CafeRules.Cook(_s, _data, Now, 0, hot, 1));
            Assert.AreEqual(1, Progress(MissionRules.CounterCookEver));

            CafeRules.Settle(_s, _data, Now.AddDays(2), () => "mail");
            Assert.AreEqual(1, Progress(MissionRules.CounterCookEver), "the food is gone, the mission is not");
        }

        [Test]
        public void Mission_BuildingUpgradeEver_CountsWhenJobStarts()
        {
            _s = State(9, 2000);
            Give(_s, Blueprint2, 1);
            CafeRules.Build(_s, _data, Now, Pond);
            Assert.AreEqual(0, Progress(MissionRules.CounterBuildingUpgradeEver), "building it is not an upgrade");
            CafeRules.Settle(_s, _data, Now.AddMinutes(1), () => "mail");
            Assert.AreEqual(CommandCode.Ok, CafeRules.Upgrade(_s, _data, Now.AddMinutes(1), Pond, 2));
            Assert.AreEqual(1, Progress(MissionRules.CounterBuildingUpgradeEver));
            CafeRules.Settle(_s, _data, Now.AddHours(5), () => "mail");
            Assert.AreEqual(1, Progress(MissionRules.CounterBuildingUpgradeEver));
        }
    }
}
