using System;
using System.Threading.Tasks;
using BunDauPeo.Core;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Coin quán cũ gộp rồi báo server (spec Item 7.6): không mất khi mạng lỗi, không cộng hai lần khi mất trả lời.
    public class RestaurantCoinQueueTests
    {
        private DateTime _now;
        private PlayerSave _save;
        private Wallet _wallet;
        private CommandGate _gate;
        private LocalGameServer _server;
        private RestaurantCoinQueue _queue;

        [SetUp]
        public void SetUp()
        {
            _now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var data = new GameData { RestaurantCoinPerMinuteCap = 6000 };
            data.FurniturePrices.Add(new FurniturePriceData { Id = "plant", CoinCost = 4 });
            _server = new LocalGameServer(() => _now, data);
            _server.SignInAsync().Sync();
            _server.BootstrapAsync().Sync();
            _save = new PlayerSave();
            _wallet = new Wallet(_save);
            _gate = new CommandGate(_ => new TaskCompletionSource<bool>().Task);
            _queue = new RestaurantCoinQueue(_server, _gate, _wallet, Apply);
        }

        private bool Apply(ServerState state)
        {
            ServerStateApplier.Apply(_save, state);
            _wallet.NotifyChanged();
            return true;
        }

        private void AssertCoin(long server, long pending)
        {
            Assert.AreEqual(server, _server.State.Coin, "server");
            Assert.AreEqual(pending, _queue.Pending, "pending");
            Assert.AreEqual(server + pending, _wallet.Get(CurrencyType.Coin), "ví hiện = server + chờ gửi");
        }

        [Test]
        public void RestaurantCoinQueue_Batches30s()
        {
            _queue.Add(10);
            _queue.Tick(10f);
            _queue.Add(5);
            _queue.Tick(19f);
            Assert.AreEqual(0, _server.CommandCalls, "chưa đủ 30 giây");
            AssertCoin(server: 0, pending: 15);

            _queue.Tick(1f);

            Assert.AreEqual(1, _server.CommandCalls, "hai khoản, một lệnh");
            AssertCoin(server: 15, pending: 0);

            _queue.Tick(RestaurantCoinQueue.SendSeconds);
            Assert.AreEqual(1, _server.CommandCalls, "không có gì chờ thì không gửi");
        }

        [Test]
        public void RestaurantCoinQueue_FlushOnLeave()
        {
            _queue.Add(10);

            _queue.FlushAsync().Sync();

            AssertCoin(server: 10, pending: 0);
        }

        [Test]
        public void RestaurantCoinQueue_NetworkFail_KeepsPending()
        {
            _server.FailNextOn(nameof(IGameServer.ReportRestaurantCoinAsync), OnlineStatus.NetworkError);
            _queue.Add(10);
            _queue.FlushAsync().Sync();
            Assert.AreEqual(10, _queue.Pending);

            _queue.Add(5);
            _queue.FlushAsync().Sync();
            AssertCoin(server: 15, pending: 0);
        }

        // Sau một lần mất trả lời, mọi lượt gửi kế tiếp phải gửi hết, không chậm mãi một lô.
        [Test]
        public void LostReply_ThenGoodNetwork_EveryTickSendsEverything()
        {
            _server.LoseNextReply();
            _queue.Add(10);
            _queue.FlushAsync().Sync();

            for (var tick = 1; tick <= 3; tick++)
            {
                _queue.Add(10);
                _queue.Tick(RestaurantCoinQueue.SendSeconds);
                AssertCoin(server: 10 + 10 * tick, pending: 0);
            }
        }

        // Server đã cộng lô này từ bản gửi trước: bỏ phần chờ, không gửi lại, không hiện Coin hai lần.
        [Test]
        public void AlreadyDone_DropsTheBatch_CoinCountedOnce()
        {
            _queue.Add(10);
            _server.State.Coin = 10;
            Apply(_server.State); // cổng áp state kèm mã AlreadyDone
            _server.FailNextOn(nameof(IGameServer.ReportRestaurantCoinAsync), OnlineStatus.AlreadyDone);

            _queue.FlushAsync().Sync();
            AssertCoin(server: 10, pending: 0);

            _queue.Add(5);
            _queue.FlushAsync().Sync();
            AssertCoin(server: 15, pending: 0);
        }

        // Món đã mua từ bản gửi trước: báo thành công, không trừ Coin lần nữa.
        [Test]
        public void Furniture_AlreadyDone_IsSuccess_NotPaidAgain()
        {
            _server.State.Coin = 10;
            _server.FailNextOn(nameof(IGameServer.BuyFurnitureAsync), OnlineStatus.AlreadyDone);

            Assert.AreEqual(FurnitureStatus.Success, new FurniturePurchase(_server, _gate, Apply).PayAsync("plant").Sync());
            Assert.AreEqual(10, _server.State.Coin);
        }

        [Test]
        public void RestaurantCoinQueue_Reset_ClearsPending()
        {
            _server.FailNextOn(nameof(IGameServer.ReportRestaurantCoinAsync), OnlineStatus.NetworkError);
            _queue.Add(10);
            _queue.FlushAsync().Sync();
            var calls = _server.CommandCalls;

            _queue.Clear();
            _queue.FlushAsync().Sync();

            Assert.AreEqual(calls, _server.CommandCalls, "lô cũ cũng bị bỏ, không gửi lại");
            AssertCoin(server: 0, pending: 0);
        }

        [Test]
        public void Suspend_SendsNothing_UntilResume()
        {
            _queue.Add(10);
            _queue.SuspendAsync().Sync();
            _queue.FlushAsync().Sync();
            Assert.AreEqual(0, _server.CommandCalls);

            _queue.Resume();
            _queue.FlushAsync().Sync();
            AssertCoin(server: 10, pending: 0);
        }

        // Tình huống tiền quan trọng nhất: server đã cộng lô Coin mà trả lời mất, người chơi mua đồ (ghi đè LastRequestId), rồi lô được gửi lại.
        [Test]
        public void LostReply_ThenPlayerCommand_CoinAddedOnce()
        {
            _server.LoseNextReply();
            _queue.Add(10);
            _queue.FlushAsync().Sync();
            Assert.AreEqual((10L, 10L), (_server.State.Coin, _queue.Pending), "setup: server đã cộng, máy chưa biết");

            var bought = new FurniturePurchase(_server, _gate, Apply, _queue.Stage).PayAsync("plant").Sync();

            Assert.AreEqual(FurnitureStatus.Success, bought);
            AssertCoin(server: 6, pending: 0);

            _now = _now.AddMinutes(5);
            _queue.FlushAsync().Sync();
            _queue.Tick(RestaurantCoinQueue.SendSeconds);
            AssertCoin(server: 6, pending: 0);
        }

        // Lô A kẹt, kiếm thêm rồi mua món cần cả hai khoản: HUD hiện đủ thì mua phải được, mỗi khoản cộng đúng một lần.
        [Test]
        public void StuckBatch_CoinEarnedAfterIt_IsSentBeforeThePurchase()
        {
            _server.LoseNextReply();
            _queue.Add(1);
            _queue.FlushAsync().Sync();
            _queue.Add(3);

            Assert.AreEqual(FurnitureStatus.Success, new FurniturePurchase(_server, _gate, Apply, _queue.Stage).PayAsync("plant").Sync());

            AssertCoin(server: 0, pending: 0);
            Assert.AreEqual(4, _server.CommandCalls, "A, A gửi lại, phần còn lại, lệnh mua");
        }

        // Coin vừa kiếm chưa gửi vẫn tiêu được ngay: lệnh mua gửi lô chờ trước.
        [Test]
        public void SpendingCommand_SendsPendingFirst()
        {
            _queue.Add(4);

            Assert.AreEqual(FurnitureStatus.Success, new FurniturePurchase(_server, _gate, Apply, _queue.Stage).PayAsync("plant").Sync());

            AssertCoin(server: 0, pending: 0);
        }

        [Test]
        public async Task PlayerCommand_WhileReportInFlight_WaitsForIt()
        {
            var hold = new TaskCompletionSource<bool>();
            _server.DelayNext(hold);
            _queue.Add(10);
            var flush = _queue.FlushAsync();

            var buy = new FurniturePurchase(_server, _gate, Apply, _queue.Stage).PayAsync("plant");
            Assert.IsFalse(buy.IsCompleted);
            hold.SetResult(true);

            Assert.AreEqual(FurnitureStatus.Success, await buy);
            await flush;
            AssertCoin(server: 6, pending: 0);
        }
    }
}
