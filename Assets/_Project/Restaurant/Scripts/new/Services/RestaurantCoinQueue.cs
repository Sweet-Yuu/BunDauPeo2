using System;
using System.Threading.Tasks;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.Restaurant
{
    // shortcut: gộp Coin quán cũ rồi báo server bằng lệnh tạm ReportRestaurantCoin, xoá khi Quán v2 chạy (spec Item 7.6).
    // Số chờ nằm ở Wallet.PendingCoin và chỉ trong bộ nhớ: app bị tắt khi chưa gửi được thì mất khoản thu (hoặc khoản chi nếu đang âm) đó.
    public sealed class RestaurantCoinQueue
    {
        public const float SendSeconds = 30f;

        private readonly IGameServer _server;
        private readonly CommandGate _gate;
        private readonly Wallet _wallet;
        private readonly Func<ServerState, bool> _apply;
        // Số tiền của lô đã giữ chỗ ở cổng; Coin kiếm thêm chờ lô sau, không đổi lô đã mang RequestId.
        private long _batch;
        // Có người muốn gửi thêm trong lúc lô cũ còn kẹt: lô cũ xong thì giữ chỗ ngay phần còn lại.
        private bool _more;
        private float _timer;
        private bool _suspended;

        public RestaurantCoinQueue(IGameServer server, CommandGate gate, Wallet wallet, Func<ServerState, bool> apply)
        {
            _server = server ?? throw new ArgumentNullException(nameof(server));
            _gate = gate ?? throw new ArgumentNullException(nameof(gate));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _apply = apply ?? throw new ArgumentNullException(nameof(apply));
        }

        public long Pending => _wallet.PendingCoin;

        public void Add(long coin) => _wallet.AddPendingCoin(coin);

        public void Tick(float dt)
        {
            _timer += dt;
            if (_timer < SendSeconds) return;
            _timer = 0f;
            _ = FlushAsync();
        }

        // Giữ chỗ ở cổng mà chưa gửi: lệnh tiêu Coin kế tiếp tự gửi lô này trước. Lô cũ chưa ngã ngũ thì giữ nguyên, phần kiếm thêm giữ chỗ ngay sau nó.
        public void Stage()
        {
            if (_suspended) return;
            _more = _batch > 0;
            if (_more || Pending <= 0) return;
            var amount = Pending;
            if (_gate.Stage(id => _server.ReportRestaurantCoinAsync(id, amount), OnSettled)) _batch = amount;
        }

        // Gửi nền một lượt. Cổng bận thì bỏ lượt; mất trả lời thì lượt sau gửi lại đúng RequestId cũ.
        public Task FlushAsync()
        {
            if (_suspended) return Task.CompletedTask;
            Stage();
            return _gate.SendStagedAsync();
        }

        // Trước Reset, đổi hoặc xoá tài khoản: chờ lượt đang bay xong rồi ngừng gửi, để Coin cũ không vào dữ liệu mới.
        public Task SuspendAsync()
        {
            _suspended = true;
            return _gate.StagedSend;
        }

        public void Resume() => _suspended = false;

        // Reset Save Data (D-005): bỏ cả lô đang giữ chỗ lẫn Coin chưa gửi.
        public void Clear()
        {
            _batch = 0;
            _more = false;
            _timer = 0f;
            _gate.Unstage();
            _wallet.ClearPendingCoin();
        }

        private void OnSettled(OnlineResult<CommandResponse> result)
        {
            // Số bị trần của server chặn cũng bỏ (spec Item 7.6): Coin đúng là số trong state trả về.
            _wallet.SettlePendingCoin(_batch);
            _batch = 0;
            if (result.Ok && (CommandCode)result.Value.Code == CommandCode.Ok && result.Value.State != null)
            {
                _apply(result.Value.State);
                if (_more) Stage();
                return;
            }

            if (result.Status == OnlineStatus.AlreadyDone)
            {
                // Server đã cộng lô này và cổng đã áp state; chỉ còn vẽ lại ví và xếp phần kiếm thêm.
                _wallet.NotifyChanged();
                if (_more) Stage();
                return;
            }

            Debug.LogWarning($"{nameof(RestaurantCoinQueue)}: report refused ({result.Status}, code {result.Value?.Code})");
            _wallet.NotifyChanged();
        }
    }
}
