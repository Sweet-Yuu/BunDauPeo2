using System;
using System.Collections.Generic;
using BunDauPeo.Rules;
using NUnit.Framework;
using UnityEngine;
using static BunDauPeo.Tests.CafeTestData;

namespace BunDauPeo.Tests
{
    // 0 giờ Việt Nam: món thừa thành một thư 70% (spec Quán 3.2, 5.1).
    public class CafeMidnightTests
    {
        private GameData _data;
        private ServerState _s;
        private int _day;
        private int _mails;

        [SetUp]
        public void SetUp()
        {
            _data = Data();
            _s = State(20);
            _mails = 0;
            _day = DayWithHot(_data, MatchaLatte, MilkTea);
            AddBuilding(_s, Kitchen, 1, At(_day, 8, 0));
            foreach (var id in new[] { Milk, Tea, Matcha }) Give(_s, id, 50);
            Settle(At(_day, 9, 0));
        }

        private void Settle(DateTime now) => CafeRules.Settle(_s, _data, now, () => "mail" + _mails++);

        private void CookAt(DateTime now, int slot, string dish, int count) =>
            Assert.AreEqual(CommandCode.Ok, CafeRules.Cook(_s, _data, now, slot, dish, count));

        [Test]
        public void Leftover_Counter_70Percent()
        {
            _s.Cafe.Counter.Add(new ItemCount(MatchaLatte, 6));
            _s.Cafe.Counter.Add(new ItemCount(MilkTea, 10));
            var midnight = At(_day + 1, 0, 0);
            Settle(midnight);

            Assert.AreEqual(1, _s.RewardMails.Count);
            var mail = _s.RewardMails[0];
            Assert.AreEqual(("mail0", "mail.source.leftover", 462L, midnight.Ticks), (mail.Id, mail.SourceKey, mail.Coin, mail.CreatedUtcTicks));
            CollectionAssert.AreEqual(new[] { new ItemCount(MatchaLatte, 6), new ItemCount(MilkTea, 10) }, mail.Dishes);
            Assert.IsEmpty(mail.Items);
            Assert.AreEqual((0, 0L), (_s.Cafe.Counter.Count, _s.Coin), "the Coin waits in the mail");
        }

        // Làm tròn xuống trên tổng, không theo từng món.
        [Test]
        public void Leftover_RoundsDownOnTheTotal()
        {
            foreach (var dish in _data.Cafe.Dishes) dish.Price = 3;
            _s.Cafe.Counter.Add(new ItemCount(MatchaLatte, 1));
            _s.Cafe.Counter.Add(new ItemCount(MilkTea, 1));
            Settle(At(_day + 1, 0, 0));
            Assert.AreEqual(4, _s.RewardMails[0].Coin, "70% of 6 is 4.2; 2.1 + 2.1 cut per dish would be the same, so 3 dishes next");
            _s.Cafe.Counter.AddRange(new[] { new ItemCount(MatchaLatte, 1), new ItemCount(MilkTea, 1), new ItemCount(FishSoup, 1) });
            Settle(At(_day + 2, 0, 0));
            Assert.AreEqual(6, _s.RewardMails[1].Coin, "70% of 9");
            foreach (var dish in _data.Cafe.Dishes) dish.Price = 5;
            _s.Cafe.Counter.AddRange(new[] { new ItemCount(MatchaLatte, 1), new ItemCount(MilkTea, 1) });
            Settle(At(_day + 3, 0, 0));
            Assert.AreEqual(7, _s.RewardMails[2].Coin, "70% of 10; 3.5 cut per dish would be 6");
        }

        [Test]
        public void Leftover_IncludesCookingBatch()
        {
            _s.Cafe.Counter.Add(new ItemCount(MilkTea, 3));
            CookAt(At(_day, 23, 50), 0, MilkTea, 10);
            CookAt(At(_day, 23, 10), 2, MatchaLatte, 1);
            Settle(At(_day + 1, 0, 1));
            CollectionAssert.AreEqual(new[] { new ItemCount(MilkTea, 13), new ItemCount(MatchaLatte, 1) }, _s.RewardMails[0].Dishes);
            Assert.AreEqual((13 * 30 + 60) * 70 / 100, _s.RewardMails[0].Coin);
        }

        // Review Focus 2: nấu lúc 23:50, đang nâng Ao và có farm, ba ngày sau mới mở.
        [Test]
        public void Leftover_AwayThreeDays_OneMail_PriceOfCookDay()
        {
            CookAt(At(_day, 23, 50), 0, MatchaLatte, 10);
            var back = At(_day + 3, 8, 0);
            Assert.IsFalse(MenuRules.HotDishes(_data.Cafe, MissionRules.DayIndex(back)).Contains(MatchaLatte), "setup: another menu today");
            Settle(back);
            Settle(back.AddHours(1));
            Assert.AreEqual((1, 420L), (_s.RewardMails.Count, _s.RewardMails[0].Coin));
            Assert.IsEmpty(_s.Cafe.Counter);
        }

        [Test]
        public void Leftover_Empty_NoMail()
        {
            for (var i = 1; i < 4; i++) Settle(At(_day + i, 0, 0));
            Assert.IsEmpty(_s.RewardMails);
            Assert.AreEqual(0, _mails, "no id is spent either");
        }

        [Test]
        public void Leftover_ClaimMail_AddsCoinOnce()
        {
            _s.Cafe.Counter.Add(new ItemCount(MilkTea, 10));
            Settle(At(_day + 1, 0, 0));
            var claimed = InventoryRules.ClaimMail(_s, _data, "mail0");
            Assert.AreEqual((true, 210L, true, 210L, 0), (claimed.Found, claimed.Coin, claimed.MailEmptied, _s.Coin, _s.RewardMails.Count));
            Assert.IsFalse(InventoryRules.ClaimMail(_s, _data, "mail0").Found);
            Assert.AreEqual(210, _s.Coin);
        }

        // Thư có cả Coin lẫn Item mà kho đầy: Coin nhận một lần, Item ở lại.
        [Test]
        public void ClaimMail_CoinAndItems_FullInventory_CoinOnlyOnce()
        {
            _s.RewardMails.Add(new RewardMail { Id = "m", Coin = 50, Items = { new ItemCount(Fish, 5) } });
            Give(_s, Fish, 150);
            var first = InventoryRules.ClaimMail(_s, _data, "m");
            Assert.AreEqual((50L, 0, false, 50L), (first.Coin, first.Stored.Count, first.MailEmptied, _s.Coin));
            var again = InventoryRules.ClaimMail(_s, _data, "m");
            Assert.AreEqual((0L, 0, 50L, 5L), (again.Coin, again.Stored.Count, _s.Coin, _s.RewardMails[0].Items[0].Count));
        }

        [Test]
        public void Midnight_VietnamTime_Not_Utc()
        {
            _s.Cafe.Counter.Add(new ItemCount(MilkTea, 1));
            var midnightUtc = At(_day + 1, 0, 0);
            Assert.AreEqual((17, 0), (midnightUtc.Hour, midnightUtc.Minute), "setup");
            Settle(midnightUtc.AddMinutes(-1));
            Assert.AreEqual((1, 0), (_s.Cafe.Counter.Count, _s.RewardMails.Count), "16:59 UTC is still the same day");
            Settle(midnightUtc);
            Assert.AreEqual((0, 1), (_s.Cafe.Counter.Count, _s.RewardMails.Count));
        }

        [Test]
        public void Midnight_FreesAllSlots()
        {
            // Quầy đầy nên một mẻ xong còn chờ, một mẻ đang nấu.
            _s.Cafe.Counter.Add(new ItemCount(MilkTea, 40));
            CookAt(At(_day, 22, 0), 0, MilkTea, 5);
            CookAt(At(_day, 23, 45), 1, MatchaLatte, 5);
            Settle(At(_day, 23, 50));
            Assert.AreEqual(5, _s.Cafe.CookSlots[0].Count, "setup: waiting");
            var midnight = At(_day + 1, 0, 0);
            Settle(midnight);
            Assert.AreEqual(3, _s.Cafe.CookSlots.Count);
            Assert.IsTrue(_s.Cafe.CookSlots.TrueForAll(k => k.DishId == "" && k.Count == 0 && k.EndUtcTicks == 0));
            var today = MenuRules.HotDishes(_data.Cafe, MissionRules.DayIndex(midnight)).Find(id => id != TeaFish && id != FishSoup);
            foreach (var line in _data.Cafe.Dishes.Find(x => x.Id == today).Ingredients) Give(_s, line.Id, 5);
            CookAt(midnight, 0, today, 1);
        }

        [Test]
        public void Midnight_WhileAwayAndUpgradeDone_BothApplied()
        {
            Give(_s, Blueprint2, 1);
            _s.Coin = 2000;
            AddBuilding(_s, Pond, 1, At(_day, 22, 0));
            Assert.AreEqual(CommandCode.Ok, CafeRules.Upgrade(_s, _data, At(_day, 22, 0), Pond, 2));
            CookAt(At(_day, 23, 50), 0, MilkTea, 10);

            // Ao xong lúc 2:00; 8 phút một con, tới 3:00 là 7 con.
            var back = At(_day + 1, 3, 0);
            Settle(back);
            var pond = _s.Cafe.Buildings.Find(b => b.Id == Pond);
            Assert.AreEqual((2, 7L), (pond.Level, CafeRules.Ready(pond, _data.Cafe.Buildings.Find(b => b.Id == Pond), back)));
            Assert.AreEqual((1, 210L), (_s.RewardMails.Count, _s.RewardMails[0].Coin));

            // Ba ngày thì đầy tới trần, không quá.
            Settle(At(_day + 3, 9, 0));
            Assert.AreEqual(30, CafeRules.Ready(pond, _data.Cafe.Buildings.Find(b => b.Id == Pond), At(_day + 3, 9, 0)));
        }
    }
}
