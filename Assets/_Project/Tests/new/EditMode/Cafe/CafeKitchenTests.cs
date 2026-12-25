using System;
using System.Collections.Generic;
using BunDauPeo.Rules;
using NUnit.Framework;
using UnityEngine;
using static BunDauPeo.Tests.CafeTestData;

namespace BunDauPeo.Tests
{
    // Nấu, quầy, bán (spec Quán 3.2, 5.3).
    public class CafeKitchenTests
    {
        private GameData _data;
        private ServerState _s;
        private DateTime _now;

        // Bếp cấp 1 đã xong, 100 mỗi nguyên liệu, ngày có cả Matcha latte và Trà sữa.
        [SetUp]
        public void SetUp()
        {
            _data = Data();
            _s = State(20, 10_000);
            _now = At(DayWithHot(_data, MatchaLatte, MilkTea), 9, 0);
            AddBuilding(_s, Kitchen, 1, _now);
            foreach (var id in new[] { Milk, Tea, Matcha }) Give(_s, id, 100);
            Settle(_now);
        }

        private void Settle(DateTime now) => CafeRules.Settle(_s, _data, now, () => "mail");

        private CommandCode Cook(int slot, string dish, int count) => CafeRules.Cook(_s, _data, _now, slot, dish, count);

        private long Sell(params ItemCount[] sold) => CafeRules.Sell(_s, _data, _now, sold);

        private long OnCounter(string dish) => _s.Cafe.Counter.Find(x => x.Id == dish).Count;

        private void AssertRejected(CommandCode expected, Func<CommandCode> run, string label = "")
        {
            var before = JsonUtility.ToJson(_s);
            Assert.AreEqual(expected, run(), label);
            Assert.AreEqual(before, JsonUtility.ToJson(_s), label + ": the state is untouched");
        }

        [Test]
        public void Cook_TakesIngredients_10PortionsAt30Min()
        {
            Assert.AreEqual(CommandCode.Ok, Cook(1, MatchaLatte, 10));
            Assert.AreEqual((90L, 90L, 100L), (InventoryRules.Count(_s, Milk), InventoryRules.Count(_s, Matcha), InventoryRules.Count(_s, Tea)));
            Assert.AreEqual(new[] { "", MatchaLatte, "" }, _s.Cafe.CookSlots.ConvertAll(k => k.DishId).ToArray());
            Settle(_now.AddMinutes(30).AddTicks(-1));
            Assert.IsEmpty(_s.Cafe.Counter);
        }

        [Test]
        public void Finished_GoesToCounter()
        {
            Cook(0, MatchaLatte, 10);
            Cook(2, MatchaLatte, 4);
            Settle(_now.AddMinutes(30));
            Assert.AreEqual((1, 14L), (_s.Cafe.Counter.Count, OnCounter(MatchaLatte)), "one line per dish");
            Assert.IsTrue(_s.Cafe.CookSlots.TrueForAll(k => k.DishId == "" && k.Count == 0 && k.EndUtcTicks == 0));
        }

        [Test]
        public void Cook_NotHotToday_Rejected()
        {
            Give(_s, Fish, 100);
            Give(_s, Caviar, 100);
            var hot = MenuRules.HotDishes(_data.Cafe, MissionRules.DayIndex(_now));
            foreach (var dish in _data.Cafe.Dishes)
                if (!hot.Contains(dish.Id)) AssertRejected(CommandCode.NotInWindow, () => Cook(0, dish.Id, 1), dish.Id);
        }

        [Test]
        public void Cook_BadRequest_Rejected()
        {
            foreach (var (slot, dish, count) in new[] { (-1, MilkTea, 1), (3, MilkTea, 1), (0, "nope", 1), (0, "", 1), (0, null, 1), (0, MilkTea, 0), (0, MilkTea, -5) })
                AssertRejected(CommandCode.Invalid, () => Cook(slot, dish, count), $"{slot} {dish} {count}");
        }

        [Test]
        public void Cook_OverPortionCap_Rejected()
        {
            foreach (var (level, cap) in new[] { (1, 10), (2, 15), (3, 20) })
            {
                _s.Cafe.Buildings[0].Level = level;
                AssertRejected(CommandCode.Invalid, () => Cook(level - 1, MilkTea, cap + 1), "level " + level);
                Assert.AreEqual(CommandCode.Ok, Cook(level - 1, MilkTea, cap), "level " + level);
            }
        }

        [Test]
        public void Cook_MissingIngredients_NothingTaken()
        {
            InventoryRules.TryRemove(_s, Matcha, 97);
            AssertRejected(CommandCode.NotEnoughItems, () => Cook(0, MatchaLatte, 4), "4 portions, 3 matcha");
            Assert.AreEqual(CommandCode.Ok, Cook(0, MatchaLatte, 3));
        }

        [Test]
        public void Cook_SlotBusy_Busy()
        {
            Cook(0, MilkTea, 1);
            AssertRejected(CommandCode.Busy, () => Cook(0, MilkTea, 1));
            Assert.AreEqual(CommandCode.Ok, Cook(1, MilkTea, 1), "the other slots are free");
        }

        [Test]
        public void Cook_NoKitchen_Locked()
        {
            _s.Cafe.Buildings.Clear();
            AssertRejected(CommandCode.Locked, () => Cook(0, MilkTea, 1));
            CafeRules.Build(_s, _data, _now, Kitchen);
            AssertRejected(CommandCode.Busy, () => Cook(0, MilkTea, 1), "still building");
        }

        [Test]
        public void Cook_WhileKitchenUpgrading_Busy()
        {
            Give(_s, Blueprint2, 1);
            Assert.AreEqual(CommandCode.Ok, CafeRules.Upgrade(_s, _data, _now, Kitchen, 2));
            AssertRejected(CommandCode.Busy, () => Cook(0, MilkTea, 1));
        }

        [Test]
        public void UpgradeKitchen_WithBatch_Busy()
        {
            Give(_s, Blueprint2, 1);
            Cook(2, MilkTea, 1);
            AssertRejected(CommandCode.Busy, () => CafeRules.Upgrade(_s, _data, _now, Kitchen, 2));
            Settle(_now.AddMinutes(30));
            Assert.AreEqual(CommandCode.Ok, CafeRules.Upgrade(_s, _data, _now.AddMinutes(30), Kitchen, 2), "food on the counter does not block");
        }

        // Quầy cấp 1 chứa 40: 35 phần có sẵn, hai mẻ xong lần lượt 6 rồi 3 phần.
        private void FillCounter()
        {
            _s.Cafe.Counter.Add(new ItemCount(MilkTea, 35));
            Cook(1, MatchaLatte, 6);
            _now = _now.AddMinutes(1);
            Cook(0, MilkTea, 3);
            _now = _now.AddMinutes(40);
            Settle(_now);
        }

        [Test]
        public void CounterFull_RestWaitsInSlot_MovesWhenSold()
        {
            FillCounter();
            Assert.AreEqual((35L, 5L), (OnCounter(MilkTea), OnCounter(MatchaLatte)), "the batch that finished first goes first");
            Assert.AreEqual((MilkTea, 3, MatchaLatte, 1), (_s.Cafe.CookSlots[0].DishId, _s.Cafe.CookSlots[0].Count, _s.Cafe.CookSlots[1].DishId, _s.Cafe.CookSlots[1].Count));
            AssertRejected(CommandCode.Busy, () => Cook(1, MilkTea, 1), "the waiting batch keeps its slot");

            Sell(new ItemCount(MilkTea, 2));
            Assert.AreEqual((34L, 6L), (OnCounter(MilkTea), OnCounter(MatchaLatte)));
            Assert.AreEqual(("", 2), (_s.Cafe.CookSlots[1].DishId, _s.Cafe.CookSlots[0].Count));
        }

        // Máy gom nhiều khách mới gửi: món chờ trong Bếp ra quầy giữa chừng cũng được trả, bất kể thứ tự dòng.
        [Test]
        public void Sell_MoreThanCounterCap_PaysWaitingBatchToo()
        {
            foreach (var latteFirst in new[] { true, false })
            {
                SetUp();
                FillCounter();
                var tea = new ItemCount(MilkTea, 38);
                var latte = new ItemCount(MatchaLatte, 6);
                Assert.AreEqual(38 * 30 + 6 * 60, latteFirst ? Sell(latte, tea) : Sell(tea, latte));
                Assert.IsEmpty(_s.Cafe.Counter);
                Assert.IsTrue(_s.Cafe.CookSlots.TrueForAll(k => k.DishId == ""));
            }
        }

        [Test]
        public void Sell_PaysServerPrice_30And60()
        {
            _s.Cafe.Counter.Add(new ItemCount(MilkTea, 5));
            _s.Cafe.Counter.Add(new ItemCount(MatchaLatte, 5));
            Assert.AreEqual(2 * 30 + 3 * 60, Sell(new ItemCount(MilkTea, 1), new ItemCount(MatchaLatte, 3), new ItemCount(MilkTea, 1)));
            Assert.AreEqual((10_240L, 3L, 2L), (_s.Coin, OnCounter(MilkTea), OnCounter(MatchaLatte)));
        }

        [Test]
        public void Sell_MoreThanStock_PaysOnlyStock()
        {
            _s.Cafe.Counter.Add(new ItemCount(MilkTea, 5));
            Cook(0, MilkTea, 10);
            Assert.AreEqual(150, Sell(new ItemCount(MilkTea, long.MaxValue), new ItemCount(MilkTea, long.MaxValue)), "food still cooking is not for sale");
            Assert.AreEqual((0, 10), (_s.Cafe.Counter.Count, _s.Cafe.CookSlots[0].Count));
            Assert.AreEqual(0, Sell(new ItemCount(MilkTea, 1)));
        }

        [Test]
        public void Sell_WhileKitchenUpgrading_Works()
        {
            Give(_s, Blueprint2, 1);
            _s.Cafe.Counter.Add(new ItemCount(MilkTea, 5));
            CafeRules.Upgrade(_s, _data, _now, Kitchen, 2);
            Assert.AreEqual(60, Sell(new ItemCount(MilkTea, 2)));
        }

        [Test]
        public void Sell_UnknownDish_PaysNothing()
        {
            _s.Cafe.Counter.Add(new ItemCount(MilkTea, 5));
            var before = JsonUtility.ToJson(_s);
            Assert.AreEqual(0, Sell(new ItemCount("nope", 5), new ItemCount(null, 5), new ItemCount("", 5), new ItemCount(MilkTea, 0), new ItemCount(MilkTea, -5)));
            Assert.AreEqual(0, CafeRules.Sell(_s, _data, _now, null));
            Assert.AreEqual(before, JsonUtility.ToJson(_s));
        }
    }
}
