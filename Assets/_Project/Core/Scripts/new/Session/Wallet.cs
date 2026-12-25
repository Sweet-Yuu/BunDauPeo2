using System;
using System.Collections.Generic;

namespace BunDauPeo.Core
{
    public sealed class Wallet
    {
        // Đọc ghi thẳng vào save, không giữ bản sao, để lưu game luôn thấy số mới nhất.
        private readonly PlayerSave _save;

        public event Action Changed;

        public Wallet(PlayerSave save)
        {
            _save = save ?? throw new ArgumentNullException(nameof(save));
        }

        // Gọi khi save bị thay từ bên ngoài (reset), để view nghe Changed vẽ lại.
        public void NotifyChanged() => Changed.SafeInvoke();

        // Coin quán kiếm được mà server chưa nhận; âm khi khoản chi ở quán lớn hơn khoản thu chưa gửi. Không lưu.
        public long PendingCoin { get; private set; }

        // Coin của món đã bán ở quán mới mà server chưa trả (DishSaleQueue đặt). Tách khỏi PendingCoin: RestaurantCoinQueue báo số kia lên server, gộp chung là trả hai lần.
        public long PendingSales { get; private set; }

        // Số người chơi thấy: Coin = bản chép của server + Coin quán chưa gửi, không dưới 0.
        public long Get(CurrencyType type)
        {
            var balance = Balance(type);
            return type == CurrencyType.Coin ? Math.Max(0, balance + PendingCoin + PendingSales) : balance;
        }

        // Không tự báo: người gọi còn áp state rồi mới NotifyChanged, để số hiện không nhảy hai lần.
        public void SetPendingSales(long amount) => PendingSales = amount;

        // Coin và Gem do server giữ (spec Item 8.1): chỉ đổi khi áp ServerState (ServerStateApplier). Hai hàm này luôn ném để lộ chỗ gọi sai.
        public void Add(CurrencyType type, long amount) => throw HeldByServer(type);

        public bool TrySpend(params CurrencyAmount[] costs) =>
            throw HeldByServer(costs is { Length: > 0 } ? costs[0].Type : CurrencyType.Coin);

        private static ArgumentException HeldByServer(CurrencyType type) =>
            new($"{type} is held by the server; it changes only through ServerStateApplier.", nameof(type));

        // Thu (dương) hoặc chi (âm) Coin ở quán cũ; RestaurantCoinQueue báo lên server.
        public void AddPendingCoin(long amount)
        {
            if (amount == 0) return;
            PendingCoin += amount;
            Changed.SafeInvoke();
        }

        // Server đã trả lời lô này: bỏ khỏi số chờ. Không phát Changed vì người gọi áp state mới (hoặc NotifyChanged) ngay sau đó.
        public void SettlePendingCoin(long amount) => PendingCoin -= amount;

        public void ClearPendingCoin() => PendingCoin = 0;

        public bool CanAfford(params CurrencyAmount[] costs) => Plan(costs) != null;

        // Trả null nếu không đủ, ngược lại là số dư còn lại của từng loại bị trừ (rỗng khi không có dòng nào > 0).
        private Dictionary<CurrencyType, long> Plan(CurrencyAmount[] costs)
        {
            var remaining = new Dictionary<CurrencyType, long>();
            if (costs == null) return remaining;

            // Trừ dần vào số dư còn lại của từng loại thay vì cộng gộp chi phí, để các dòng cực lớn không tràn long.
            foreach (var cost in costs)
            {
                if (cost.Amount < 0) return null;
                if (cost.Amount == 0) continue;

                if (!remaining.TryGetValue(cost.Type, out var left)) left = Get(cost.Type);
                if (cost.Amount > left) return null;
                remaining[cost.Type] = left - cost.Amount;
            }

            return remaining;
        }

        private long Balance(CurrencyType type)
        {
            var index = IndexOf(type);
            return index < 0 ? 0 : _save.Balances[index].Amount;
        }

        private int IndexOf(CurrencyType type)
        {
            for (var i = 0; i < _save.Balances.Count; i++)
                if (_save.Balances[i].Type == type) return i;
            return -1;
        }

        // internal: chỉ test đặt số dư thẳng; game đi qua ServerStateApplier.
        internal void Set(CurrencyType type, long amount)
        {
            var entry = new CurrencyAmount(type, amount);
            var index = IndexOf(type);
            if (index < 0) _save.Balances.Add(entry);
            else _save.Balances[index] = entry;
            Changed.SafeInvoke();
        }
    }
}
