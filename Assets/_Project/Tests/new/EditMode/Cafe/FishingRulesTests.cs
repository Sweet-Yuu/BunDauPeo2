using System;
using System.Collections.Generic;
using BunDauPeo.Rules;
using NUnit.Framework;
using UnityEngine;
using static BunDauPeo.Tests.CafeTestData;

namespace BunDauPeo.Tests
{
    // Câu cá và bán cá (spec Quán 3.4).
    public class FishingRulesTests
    {
        private GameData _data;
        private ServerState _s;
        private System.Random _random;
        private int _ids;

        [SetUp]
        public void SetUp()
        {
            _data = Data();
            _s = State();
            _s.Cafe.FishedEver = true;
            _random = new System.Random(12345);
            _ids = 0;
            AddBuilding(_s, Pond, 1, At(0, 8, 0));
        }

        private ServerContext Ctx(DateTime now) => new ServerContext { NowUtc = now, Random = _random, NewId = () => "t" + ++_ids };

        private CommandCode Start(DateTime now, out string ticket, out string item)
        {
            CafeRules.Settle(_s, _data, now, () => "mail");
            return FishingRules.Start(_s, _data, Ctx(now), out ticket, out item);
        }

        private CommandCode Sell(string id, long count, DateTime now, out long coin)
        {
            CafeRules.Settle(_s, _data, now, () => "mail");
            return FishingRules.SellFish(_s, _data, now, id, count, out coin);
        }

        [Test]
        public void Turns_5PerDay_ResetAtVietnamMidnight()
        {
            for (var i = 0; i < 5; i++) Assert.AreEqual(CommandCode.Ok, Start(At(0, 9, i), out _, out _), "turn " + i);
            var before = JsonUtility.ToJson(_s);
            Assert.AreEqual(CommandCode.NoTurns, Start(At(0, 23, 59), out var ticket, out var item));
            Assert.AreEqual(("", "", before), (ticket, item, JsonUtility.ToJson(_s)));
            Assert.AreEqual(CommandCode.Ok, Start(At(1, 0, 0), out _, out _));
            Assert.AreEqual(1, _s.Cafe.FishUsed);
        }

        [Test]
        public void Start_NeedsFishPond()
        {
            _s.Cafe.Buildings.Clear();
            Assert.AreEqual(CommandCode.Locked, Start(At(0, 9, 0), out _, out _));
            CafeRules.Build(_s, _data, At(0, 9, 0), Pond);
            Assert.AreEqual(CommandCode.Locked, Start(At(0, 9, 0), out _, out _), "not finished yet");
            Assert.AreEqual(CommandCode.Ok, Start(At(0, 9, 1), out _, out _));
        }

        [Test]
        public void Start_WhilePondUpgrading_Works()
        {
            _s = State(9, 2000);
            AddBuilding(_s, Pond, 1, At(0, 9, 0));
            Give(_s, Blueprint2, 1);
            CafeRules.Upgrade(_s, _data, At(0, 9, 0), Pond, 2);
            Assert.AreEqual(1, _s.Cafe.Buildings[0].Level, "setup");
            Assert.AreEqual(CommandCode.Ok, Start(At(0, 9, 0), out _, out _));
        }

        [Test]
        public void Finish_WrongTicket_Rejected()
        {
            Start(At(0, 9, 0), out _, out _);
            var before = JsonUtility.ToJson(_s);
            foreach (var ticket in new[] { null, "", "nope" })
                Assert.AreEqual(CommandCode.TicketMismatch, FishingRules.Finish(_s, _data, ticket, true), "ticket " + ticket);
            Assert.AreEqual(before, JsonUtility.ToJson(_s));
        }

        [Test]
        public void Finish_TwiceSameTicket_OneFish()
        {
            Start(At(0, 9, 0), out var ticket, out var item);
            Assert.AreEqual(CommandCode.Ok, FishingRules.Finish(_s, _data, ticket, true));
            Assert.AreEqual(CommandCode.TicketMismatch, FishingRules.Finish(_s, _data, ticket, true));
            Assert.AreEqual(CommandCode.TicketMismatch, FishingRules.Finish(_s, _data, "", true), "the cleared ticket is empty, and empty never matches");
            Assert.AreEqual(1, InventoryRules.Count(_s, item));
        }

        [Test]
        public void Finish_NotCaught_TurnUsed_NoFish()
        {
            Start(At(0, 9, 0), out var ticket, out _);
            Assert.AreEqual(CommandCode.Ok, FishingRules.Finish(_s, _data, ticket, false));
            Assert.AreEqual((0, 1, "", ""), (_s.Items.Count, _s.Cafe.FishUsed, _s.Cafe.FishTicket, _s.Cafe.FishItemId));
        }

        [Test]
        public void FishTicket_FromYesterday_StillFinishes()
        {
            Start(At(0, 23, 59), out var ticket, out var item);
            CafeRules.Settle(_s, _data, At(1, 0, 1), () => "mail");
            Assert.AreEqual(CommandCode.Ok, FishingRules.Finish(_s, _data, ticket, true));
            Assert.AreEqual((1L, 0), (InventoryRules.Count(_s, item), _s.Cafe.FishUsed), "today's turns are untouched");
        }

        [Test]
        public void Weights_65_28_7_Within2Percent()
        {
            _data.Cafe.FishTurnsPerDay = int.MaxValue;
            const int rolls = 20_000;
            var seen = new Dictionary<string, int>();
            for (var i = 0; i < rolls; i++)
            {
                Start(At(0, 9, 0), out _, out var item);
                seen.TryGetValue(item, out var n);
                seen[item] = n + 1;
            }

            foreach (var (item, percent) in new[] { (Silver, 32.5), (Perch, 32.5), (Koi, 14.0), (Puffer, 14.0), (Gold, 7.0) })
                Assert.AreEqual(percent, seen[item] * 100.0 / rolls, 2.0, item);
        }

        // Độ hiếm không có con nào thì bỏ khỏi tổng, không ra lượt trống.
        [Test]
        public void Weights_RarityWithoutFish_IsSkipped()
        {
            _data.Cafe.FishTurnsPerDay = int.MaxValue;
            _data.Cafe.Fish.RemoveAll(f => f.ItemId != Gold);
            for (var i = 0; i < 50; i++)
            {
                Assert.AreEqual(CommandCode.Ok, Start(At(0, 9, 0), out _, out var item));
                Assert.AreEqual(Gold, item);
            }

            _data.Cafe.Fish.Clear();
            Assert.AreEqual(CommandCode.Invalid, Start(At(0, 9, 0), out _, out _));
        }

        // Ngày mà con cá này được (hoặc không được) giá.
        private DateTime HotDay(string fish, bool hot)
        {
            for (var day = 0; ; day++)
                if (MenuRules.HotFish(_data.Cafe, MissionRules.DayIndex(At(day, 9, 0))) == fish == hot) return At(day, 9, 0);
        }

        [Test]
        public void Sell_Common20_Rare60_HotTimes3()
        {
            foreach (var (fish, price) in new[] { (Silver, 20), (Perch, 20), (Koi, 60), (Puffer, 60) })
                foreach (var hot in new[] { false, true })
                {
                    _s = State();
                    Give(_s, fish, 3);
                    Assert.AreEqual(CommandCode.Ok, Sell(fish, 2, HotDay(fish, hot), out var coin), fish);
                    Assert.AreEqual((2L * price * (hot ? 3 : 1), coin, 1L), (coin, _s.Coin, InventoryRules.Count(_s, fish)), fish + " hot " + hot);
                }
        }

        [Test]
        public void Sell_Legendary_Rejected()
        {
            Give(_s, Gold, 1);
            Give(_s, Milk, 1);
            foreach (var id in new[] { Gold, Milk, "nope", null })
                Assert.AreEqual(CommandCode.Invalid, Sell(id, 1, At(0, 9, 0), out _), "id " + id);
            Assert.AreEqual((1L, 1L, 0L), (InventoryRules.Count(_s, Gold), InventoryRules.Count(_s, Milk), _s.Coin));
        }

        [Test]
        public void Sell_MoreThanOwned_Rejected()
        {
            Give(_s, Koi, 2);
            Assert.AreEqual(CommandCode.NotEnoughItems, Sell(Koi, 3, At(0, 9, 0), out _));
            foreach (var count in new[] { 0L, -1L }) Assert.AreEqual(CommandCode.Invalid, Sell(Koi, count, At(0, 9, 0), out _), "count " + count);
            Assert.AreEqual((2L, 0L), (InventoryRules.Count(_s, Koi), _s.Coin));
        }

        [Test]
        public void Fish_NotCountedInIngredientCap()
        {
            Give(_s, Milk, 300);
            Start(At(0, 9, 0), out var ticket, out var item);
            Assert.AreEqual(CommandCode.Ok, FishingRules.Finish(_s, _data, ticket, true));
            Assert.AreEqual((1L, 300L), (InventoryRules.Count(_s, item), InventoryRules.IngredientsUsed(_s, _data)), "a full ingredient store does not lose the fish");
        }
    }
}
