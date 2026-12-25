using System;
using System.Threading.Tasks;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using NUnit.Framework;
using static BunDauPeo.Tests.CafeTestData;

namespace BunDauPeo.Tests
{
    // Bán món gộp rồi gửi (spec Quán 5.3), chạy với CafeService và server giả thật luật.
    public class DishSaleQueueTests
    {
        private CafeRig _rig;

        [SetUp]
        public void SetUp()
        {
            _rig = new CafeRig(DayWithHot(Data(), MilkTea));
            _rig.Seed(s =>
            {
                AddBuilding(s, Kitchen, 1, _rig.Now);
                s.Cafe.DishDay = MissionRules.DayIndex(_rig.Now);
                s.Cafe.Counter.Add(new ItemCount(MilkTea, 5));
            });
        }

        private DishSaleQueue Sales => _rig.Cafe.Sales;

        private void AssertCoin(long server, long pending)
        {
            Assert.AreEqual(server, _rig.Server.State.Coin, "server");
            Assert.AreEqual(pending, Sales.PendingCoin, "chờ gửi");
            Assert.AreEqual(server + pending, _rig.Wallet.Get(CurrencyType.Coin), "ví hiện = server + chờ gửi");
        }

        [Test]
        public void Flush_Every15Seconds_OnlyWhenSold()
        {
            Sales.Tick(20f);
            Assert.AreEqual(0, _rig.Server.CommandCalls, "chưa bán thì không gửi");

            Assert.IsTrue(Sales.TrySell(MilkTea));
            Assert.IsTrue(Sales.TrySell(MilkTea));
            Sales.Tick(14f);
            Assert.AreEqual(0, _rig.Server.CommandCalls);
            AssertCoin(server: 0, pending: 60);
            Assert.AreEqual(3, _rig.Cafe.CounterOf(MilkTea), "quầy hiện trừ ngay");

            Sales.Tick(1f);
            Assert.AreEqual(1, _rig.Server.CommandCalls);
            AssertCoin(server: 60, pending: 0);
            Assert.AreEqual(3, _rig.Cafe.CounterOf(MilkTea));

            Sales.Tick(30f);
            Assert.AreEqual(1, _rig.Server.CommandCalls);
        }

        [Test]
        public void SoldOut_TrySellFalse()
        {
            for (var i = 0; i < 5; i++) Assert.IsTrue(Sales.TrySell(MilkTea));
            Assert.IsFalse(Sales.TrySell(MilkTea));
            Assert.IsFalse(Sales.TrySell(FishSoup));
            AssertCoin(server: 0, pending: 150);
            Assert.AreEqual(0, _rig.Cafe.OnCounter.Count);
        }

        [Test]
        public void Flush_BeforeOtherCommands()
        {
            Sales.TrySell(MilkTea);

            Assert.AreEqual(CommandCode.Ok, _rig.Cafe.BuildBuilding(Pond).Sync());

            Assert.AreEqual(2, _rig.Server.CommandCalls);
            AssertCoin(server: 30, pending: 0);
        }

        [Test]
        public void Fail_KeepsPending_SameRequest()
        {
            Sales.TrySell(MilkTea);
            _rig.Server.LoseNextReply();
            Sales.FlushAsync().Sync();
            Assert.AreEqual(30, _rig.Server.State.Coin, "server đã ghi, máy chưa biết");
            Assert.AreEqual(30, Sales.PendingCoin);

            Sales.TrySell(MilkTea);
            Sales.FlushAsync().Sync();

            AssertCoin(server: 60, pending: 0);
            Assert.AreEqual(3, _rig.Cafe.CounterOf(MilkTea), "không trừ quầy hai lần");
        }

        [Test]
        public void AlreadyDone_DropsPending_FollowsServer()
        {
            Sales.TrySell(MilkTea);
            _rig.Server.LoseNextReply();
            Sales.FlushAsync().Sync();
            // Lệnh khác chen vào nên mã của lô bán không còn là lệnh cuối.
            _rig.Server.DevAddCoinAsync("other", 100).Sync();

            Sales.FlushAsync().Sync();

            AssertCoin(server: 130, pending: 0);
            Assert.AreEqual(4, _rig.Cafe.CounterOf(MilkTea));
        }

        [Test]
        public void ServerPaysLess_DisplayFollowsServer()
        {
            for (var i = 0; i < 4; i++) Sales.TrySell(MilkTea);
            Assert.AreEqual(120, Sales.PendingCoin);
            // Máy khác đã bán bớt.
            _rig.Server.State.Cafe.Counter[0] = new ItemCount(MilkTea, 1);

            Sales.FlushAsync().Sync();

            AssertCoin(server: 30, pending: 0);
            Assert.AreEqual(0, _rig.Cafe.CounterOf(MilkTea));
        }

        [Test]
        public void SoldWhileSending_KeptForNextBatch()
        {
            Sales.TrySell(MilkTea);
            var gate = new TaskCompletionSource<bool>();
            _rig.Server.DelayNext(gate);
            var sending = Sales.FlushAsync();
            Sales.TrySell(MilkTea);
            Assert.AreEqual(60, Sales.PendingCoin);

            gate.SetResult(true);
            Assert.IsTrue(sending.Wait(1000));

            AssertCoin(server: 30, pending: 30);
            Assert.AreEqual(3, _rig.Cafe.CounterOf(MilkTea));
        }

        [Test]
        public void Quit_FlushesOnPause()
        {
            Sales.TrySell(MilkTea);

            // GameBootstrap.SaveAndFlush gọi thẳng, không chờ đủ 15 giây.
            Sales.FlushAsync().Sync();

            AssertCoin(server: 30, pending: 0);
        }

        [Test]
        public void Suspended_SellsNothing_ClearDropsPending()
        {
            Sales.TrySell(MilkTea);
            Sales.SuspendAsync().Sync();
            Assert.IsFalse(Sales.TrySell(MilkTea));
            Sales.FlushAsync().Sync();
            Assert.AreEqual(0, _rig.Server.CommandCalls);

            Sales.Clear();
            Sales.Resume();

            Assert.AreEqual(0, Sales.PendingCoin);
            Sales.Tick(60f);
            Assert.AreEqual(0, _rig.Server.CommandCalls);
        }

        [Test]
        public void OldRestaurantCoin_NotReportedTwice()
        {
            var coins = new RestaurantCoinQueue(_rig.Server, _rig.Gate, _rig.Wallet, _rig.Apply);
            Sales.TrySell(MilkTea);

            coins.FlushAsync().Sync();

            Assert.AreEqual(0, _rig.Server.CommandCalls, "tiền bán món không nằm trong Coin quán cũ");
            AssertCoin(server: 0, pending: 30);
        }
    }
}
