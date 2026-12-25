using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.Restaurant
{
    // Gom món khách đã mua rồi gửi SellDishes (spec Quán 5.3), theo cách giữ chỗ lệnh nền của RestaurantCoinQueue.
    // Coin hiện ngay qua Wallet.PendingSales. Chỉ nằm trong bộ nhớ: tắt ngang thì món vẫn còn trên quầy ở server, không mất gì.
    public sealed class DishSaleQueue
    {
        private readonly IGameServer _server;
        private readonly CommandGate _gate;
        private readonly Wallet _wallet;
        private readonly Func<ServerState, bool> _apply;
        private readonly Func<string, long> _take;
        private readonly Action _rebuild;
        private readonly float _flushSeconds;
        private readonly List<ItemCount> _pending = new();
        // Lô đã mang RequestId: không đổi nữa, món bán thêm chờ lô sau.
        private List<ItemCount> _batch = new();
        // Coin của _pending, để số hiện không tụt trong lúc áp state của lô trước.
        private long _pendingCoin;
        private bool _staged;
        private bool _more;
        private bool _suspended;
        private float _timer;

        // take: trừ một phần trên quầy đang hiện, trả giá (0 = hết món). rebuild: dựng lại quầy đang hiện từ state server và các món chưa gửi.
        public DishSaleQueue(IGameServer server, CommandGate gate, Wallet wallet, Func<ServerState, bool> apply, Func<string, long> take,
            Action rebuild, float flushSeconds)
        {
            _server = server ?? throw new ArgumentNullException(nameof(server));
            _gate = gate ?? throw new ArgumentNullException(nameof(gate));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _apply = apply ?? throw new ArgumentNullException(nameof(apply));
            _take = take ?? throw new ArgumentNullException(nameof(take));
            _rebuild = rebuild ?? throw new ArgumentNullException(nameof(rebuild));
            _flushSeconds = flushSeconds;
        }

        public long PendingCoin => _wallet.PendingSales;

        public bool TrySell(string dishId)
        {
            var coin = _suspended ? 0 : _take(dishId);
            if (coin <= 0) return false;
            InventoryRules.Merge(_pending, dishId, 1);
            _pendingCoin += coin;
            _wallet.SetPendingSales(_wallet.PendingSales + coin);
            _wallet.NotifyChanged();
            return true;
        }

        // Mọi món server chưa trả tiền, gồm cả lô đang gửi.
        public List<ItemCount> Unsent()
        {
            var all = new List<ItemCount>(_batch);
            foreach (var line in _pending) InventoryRules.Merge(all, line.Id, line.Count);
            return all;
        }

        public void Tick(float dt)
        {
            _timer += dt;
            if (_timer < _flushSeconds) return;
            _timer = 0f;
            if (_staged || _pending.Count > 0) _ = FlushAsync();
        }

        // Giữ chỗ ở cổng mà chưa gửi: lệnh kế tiếp của người chơi tự gửi lô này trước. evenEmpty: qua 0 giờ, gửi rỗng để lấy state ngày mới.
        public void Stage(bool evenEmpty = false)
        {
            if (_suspended) return;
            _more = _staged;
            if (_staged || _pending.Count == 0 && !evenEmpty) return;
            var batch = new List<ItemCount>(_pending);
            if (!_gate.Stage(id => _server.SellDishesAsync(id, batch), OnSettled)) return;
            _batch = batch;
            _staged = true;
            _pending.Clear();
            _pendingCoin = 0;
        }

        // Gửi nền một lượt. Cổng bận thì bỏ lượt; mất trả lời thì lượt sau gửi lại đúng RequestId cũ.
        public Task FlushAsync(bool evenEmpty = false)
        {
            if (_suspended) return Task.CompletedTask;
            Stage(evenEmpty);
            return _gate.SendStagedAsync();
        }

        // Trước Reset, đổi hoặc xoá tài khoản: chờ lượt đang bay xong rồi ngừng.
        public Task SuspendAsync()
        {
            _suspended = true;
            return _gate.StagedSend;
        }

        public void Resume() => _suspended = false;

        // Reset Save Data (D-005).
        public void Clear()
        {
            if (_staged) _gate.Unstage();
            _pending.Clear();
            _pendingCoin = 0;
            _batch = new List<ItemCount>();
            _staged = false;
            _more = false;
            _timer = 0f;
            _wallet.SetPendingSales(0);
        }

        private void OnSettled(OnlineResult<CommandResponse> result)
        {
            // Bỏ lô trước khi áp state: state mới đã gồm tiền của lô.
            _batch = new List<ItemCount>();
            _staged = false;
            if (result.Ok && (CommandCode)result.Value.Code == CommandCode.Ok && result.Value.State != null)
            {
                _wallet.SetPendingSales(_pendingCoin);
                _apply(result.Value.State);
            }
            else if (result.Status != OnlineStatus.AlreadyDone)
            {
                Debug.LogWarning($"{nameof(DishSaleQueue)}: sale refused ({result.Status}, code {result.Value?.Code})");
            }

            // Cả khi vừa áp state: PendingCoin tính lại từ quầy thật và món bán thêm trong lúc chờ.
            _rebuild();
            if (_more) Stage();
        }
    }
}
