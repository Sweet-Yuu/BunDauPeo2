using System;
using System.Collections.Generic;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Khách thường của quán mới (spec Quán 3.3), chạy bằng bước 0,1 giây.
    public class CustomerFlowTests
    {
        private const float Step = 0.1f;
        private CafeConfig _config;
        private CustomerFlow _flow;
        private bool[] _blocked;
        private Dictionary<string, int> _stock;
        private List<string> _onCounter;
        private List<(int id, string dish)> _bought;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<CafeConfig>();
            _flow = new CustomerFlow(_config, new System.Random(1));
            _bought = new List<(int, string)>();
            _flow.Bought += (c, dish) => _bought.Add((c.Id, dish));
            _blocked = new bool[CafeLayout.FloorSize * CafeLayout.FloorSize];
            CafeLayout.FillBlocked(new HomeState(), RestaurantTestData.FurnitureCatalog(), _blocked);
            _stock = new Dictionary<string, int>();
            _onCounter = new List<string>();
        }

        private void Stock(string dish, int count)
        {
            _stock[dish] = count;
            _onCounter.Add(dish);
        }

        private bool TryBuy(string dish)
        {
            if (_stock[dish] == 0) return false;
            _stock[dish]--;
            return true;
        }

        private void Run(float seconds, Action each = null)
        {
            for (var t = 0f; t < seconds; t += Step)
            {
                _flow.Tick(Step, _blocked, TryBuy, _onCounter);
                each?.Invoke();
            }
        }

        // Chạy tới khi khách đầu tiên thoả điều kiện; trả về khách đó.
        private CafeCustomer RunUntil(Predicate<CafeCustomer> match, float limit = 120f)
        {
            for (var t = 0f; t < limit; t += Step)
            {
                _flow.Tick(Step, _blocked, TryBuy, _onCounter);
                foreach (var c in _flow.Customers)
                    if (match(c)) return c;
            }

            Assert.Fail("không khách nào tới trạng thái cần");
            return null;
        }

        private void OnlyOneCustomer() => TestData.Edit(_config, so => so.FindProperty("_maxCustomers").intValue = 1);

        [Test]
        public void BuysOnce_ThenSitsOrLeaves()
        {
            OnlyOneCustomer();
            Stock("tea", 100);

            var sitting = RunUntil(c => c.State == CafeCustomerState.Sitting);
            var id = sitting.Id;
            Assert.AreEqual("tea", sitting.DishId);
            Assert.AreEqual((Vector2)CafeLayout.SeatCell(sitting.Table, sitting.Seat), sitting.Cell);

            RunUntil(c => c.Id != id);
            Assert.AreEqual(1, _bought.FindAll(b => b.id == id).Count, "mỗi khách mua đúng một phần");
        }

        [Test]
        public void NoSeat_LeavesAfterBuying()
        {
            // 24 ghế nhưng tối đa 12 khách: cho ngồi rất lâu và nhiều khách để hết ghế.
            TestData.Edit(_config, so =>
            {
                so.FindProperty("_maxCustomers").intValue = 40;
                so.FindProperty("_customerIntervalSeconds").floatValue = 0.5f;
                so.FindProperty("_sitSeconds").vector2Value = new Vector2(10000f, 10000f);
            });
            Stock("tea", 1000);

            var seats = CafeLayout.Tables.Count * CafeLayout.SeatsPerTable;
            Run(120f);
            var sitting = 0;
            foreach (var c in _flow.Customers)
                if (c.State == CafeCustomerState.Sitting) sitting++;
            Assert.AreEqual(seats, sitting);

            var leaving = RunUntil(c => c.State == CafeCustomerState.Leaving);
            Assert.AreEqual("tea", leaving.DishId);
            Assert.AreEqual(-1, leaving.Table);
        }

        [Test]
        public void EmptyCounter_NoCoin_StillEnters()
        {
            OnlyOneCustomer();

            var ordering = RunUntil(c => c.State == CafeCustomerState.Ordering);

            Assert.IsTrue(ordering.FoundNothing);
            var id = ordering.Id;
            RunUntil(c => c.Id != id);
            Assert.AreEqual(0, _bought.Count);
        }

        [Test]
        public void MaxCustomers12()
        {
            TestData.Edit(_config, so => so.FindProperty("_sitSeconds").vector2Value = new Vector2(1000f, 1000f));
            Stock("tea", 1000);
            var most = 0;

            Run(200f, () => most = Mathf.Max(most, _flow.Customers.Count));

            Assert.AreEqual(12, most);
        }

        [Test]
        public void Blocked_ConfusedThenWalksThrough()
        {
            OnlyOneCustomer();
            Stock("tea", 10);
            for (var y = 0; y < 16; y++) _blocked[y * 16 + 11] = true;

            var confused = RunUntil(c => c.State == CafeCustomerState.Confused);
            Assert.AreEqual(15f, confused.Cell.x, 0.01f, "đứng lại ở cửa");
            Run(_config.ConfusedSeconds - 0.3f);
            Assert.AreEqual(CafeCustomerState.Confused, confused.State);

            RunUntil(c => c.State == CafeCustomerState.Ordering);
            Assert.AreEqual(1, _bought.Count, "đi xuyên qua và vẫn mua được");
        }

        // Save hỏng hoặc món đồ to ra sau khi đã đặt: khách vẫn đi qua cửa, không lặp vô hạn.
        [Test, Timeout(20000)]
        public void DoorBlocked_StillEntersAndBuys()
        {
            OnlyOneCustomer();
            Stock("tea", 10);
            for (var y = 0; y < 16; y++) _blocked[y * 16 + 15] = true;
            RunUntil(c => c.State == CafeCustomerState.Ordering);
            Assert.AreEqual(1, _bought.Count);
        }

        [Test]
        public void FurniturePlacedOnPath_Repaths()
        {
            OnlyOneCustomer();
            Stock("tea", 10);
            var walking = RunUntil(c => c.State == CafeCustomerState.Entering && c.Cell.x < 14f);
            // Bít cả hàng đang đi, chừa lối ở hàng khác.
            for (var y = 5; y < 11; y++) _blocked[y * 16 + 11] = true;

            while (walking.State == CafeCustomerState.Entering)
            {
                _flow.Tick(Step, _blocked, TryBuy, _onCounter);
                var at = Vector2Int.RoundToInt(walking.Cell);
                Assert.IsFalse(at.x == 11 && at.y >= 5 && at.y < 11, "đi xuyên đồ vừa đặt");
            }

            Assert.AreEqual(CafeCustomerState.Ordering, walking.State);
        }

        [Test]
        public void TwoCustomers_LastDish_OnlyOneBuys()
        {
            TestData.Edit(_config, so =>
            {
                so.FindProperty("_maxCustomers").intValue = 2;
                so.FindProperty("_customerIntervalSeconds").floatValue = 0f;
                so.FindProperty("_sitSeconds").vector2Value = new Vector2(1000f, 1000f);
            });
            Stock("tea", 1);

            Run(30f);

            Assert.AreEqual(1, _bought.Count);
            Assert.AreEqual(0, _stock["tea"]);
        }

        [Test]
        public void Tick_WalkingAndSitting_NoAllocation()
        {
            Stock("tea", 100000);
            Func<string, bool> buy = TryBuy;
            Run(300f);

            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 600; i++) _flow.Tick(1f / 60f, _blocked, buy, _onCounter);

            // _bought của test này tự lớn lên nên trừ hao; khách đi lại thì không cấp phát.
            Assert.Less(GC.GetAllocatedBytesForCurrentThread() - before, 8192);
        }
    }
}
