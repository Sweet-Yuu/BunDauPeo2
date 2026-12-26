using System;
using System.Threading.Tasks;
using BunDauPeo.Core;
using BunDauPeo.Rules;

namespace BunDauPeo.Restaurant
{
    // Mua nội thất trên server (spec Item 7.3): server trừ Coin và ghi món, áp state trả về là món vào save.
    public sealed class FurniturePurchase
    {
        private readonly IGameServer _server;
        private readonly CommandGate _gate;
        private readonly Func<ServerState, bool> _apply;
        private readonly Action _stagePendingCoin;

        public FurniturePurchase(IGameServer server, CommandGate gate, Func<ServerState, bool> apply, Action stagePendingCoin = null)
        {
            _server = server ?? throw new ArgumentNullException(nameof(server));
            _gate = gate ?? throw new ArgumentNullException(nameof(gate));
            _apply = apply ?? throw new ArgumentNullException(nameof(apply));
            _stagePendingCoin = stagePendingCoin;
        }

        public async Task<FurnitureStatus> PayAsync(string id)
        {
            _stagePendingCoin?.Invoke();
            var result = await _gate.RunAsync(requestId => _server.BuyFurnitureAsync(requestId, id));
            // Đã mua từ bản gửi trước: cổng đã áp state có món đó, mua lại là trừ Coin hai lần.
            if (result.Status == OnlineStatus.AlreadyDone) return FurnitureStatus.Success;
            if (!result.Ok) return FurnitureStatus.Offline;

            switch ((CommandCode)result.Value.Code)
            {
                case CommandCode.Ok:
                    if (result.Value.State == null) return FurnitureStatus.Offline;
                    _apply(result.Value.State);
                    return FurnitureStatus.Success;
                case CommandCode.NotEnoughCoin: return FurnitureStatus.NotEnoughCurrency;
                case CommandCode.Locked: return FurnitureStatus.LevelTooLow;
                default: return FurnitureStatus.UnknownFurniture;
            }
        }
    }
}
