using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BunDauPeo.Core;
using BunDauPeo.Rules;

namespace BunDauPeo.Restaurant
{
    // Quán mới ở phía máy (spec Quán 5.4): bản hiện = state server + thời gian đã trôi (CafeRules.Settle) + món đã bán chưa gửi.
    // Server vẫn quyết định mọi kết quả; bản này chỉ để vẽ.
    public sealed class CafeService
    {
        private readonly PlayerSave _save;
        private readonly GameData _data;
        private readonly Wallet _wallet;
        private readonly IGameServer _server;
        private readonly CommandGate _gate;
        private readonly Func<ServerState, bool> _apply;
        private readonly Func<DateTime> _utcNow;
        private readonly List<string> _onCounter = new();
        private readonly float _daySyncSeconds;
        private ServerState _view;
        private IReadOnlyList<string> _hotDishes = Array.Empty<string>();
        private long _hotDay = -1;
        private DateTime _nextDaySync;

        public CafeService(PlayerSave save, GameData data, Wallet wallet, IGameServer server, CommandGate gate,
            Func<ServerState, bool> apply, Func<DateTime> utcNow, float sellFlushSeconds)
        {
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _server = server ?? throw new ArgumentNullException(nameof(server));
            _gate = gate ?? throw new ArgumentNullException(nameof(gate));
            _apply = apply ?? throw new ArgumentNullException(nameof(apply));
            _utcNow = utcNow ?? throw new ArgumentNullException(nameof(utcNow));
            _daySyncSeconds = sellFlushSeconds;
            Sales = new DishSaleQueue(server, gate, wallet, apply, TakeOne, Rebuild, sellFlushSeconds);
            Rebuild();
        }

        public DishSaleQueue Sales { get; }
        public CafeState State => _view.Cafe;
        public CafeData Data => _data.Cafe;
        public HomeState Home => _save.Home;
        public DateTime UtcNow => _utcNow();
        public IReadOnlyList<string> HotDishes => _hotDishes;
        // Món đang có trên quầy, cho khách chọn.
        public IReadOnlyList<string> OnCounter => _onCounter;

        // Mỗi giây (Tick) và mỗi khi state đổi.
        public event Action Changed;

        public long CounterOf(string dishId) => _view.Cafe.Counter.Find(x => x.Id == dishId).Count;

        public BuildingState Building(string id) => _view.Cafe.Buildings.Find(b => b.Id == id);

        public BuildingData BuildingData(string id) => _data.Cafe.Buildings.Find(b => b.Id == id);

        public long Ready(string id)
        {
            var state = Building(id);
            return state == null ? 0 : CafeRules.Ready(state, BuildingData(id), UtcNow);
        }

        public long SpeedUpGem(string id)
        {
            var state = Building(id);
            return state == null ? 0 : CafeRules.SpeedUpGem(state, _data.Cafe, UtcNow);
        }

        public bool QuestStageOpen(string stageId) => GuestRules.CanEnterQuestStage(_view, _data, stageId);

        // Màn quán gọi mỗi giây.
        public void Tick()
        {
            var now = UtcNow;
            var day = _view.Cafe.DishDay;
            CafeRules.Settle(_view, _data, now, NoId);
            // Sang ngày: món của hôm qua, kể cả phần đã bán chưa kịp gửi, server tính theo luật thư 70%.
            if (_view.Cafe.DishDay != day) Rebuild();
            else Publish();

            // Server giữ thư món thừa và ngày mới, nên phải hỏi nó một lần; còn ở ngày cũ (đồng hồ lệch vài giây) thì hỏi lại sau.
            if (_data.Cafe.Buildings.Count == 0 || MissionRules.DayIndex(now) <= _save.Cafe.DishDay || now < _nextDaySync) return;
            _nextDaySync = now.AddSeconds(_daySyncSeconds);
            _ = Sales.FlushAsync(evenEmpty: true);
        }

        // Dựng lại từ state server vừa áp (GameSession.StateApplied).
        public void Rebuild()
        {
            _view = new ServerState { PlayerExp = _save.PlayerExp, Cafe = (_save.Cafe ?? new CafeState()).Clone() };
            var now = UtcNow;
            CafeRules.Settle(_view, _data, now, NoId);
            var coin = CafeRules.Sell(_view, _data, now, Sales.Unsent());
            var changed = coin != _wallet.PendingSales;
            _wallet.SetPendingSales(coin);
            if (changed) _wallet.NotifyChanged();
            Publish();
        }

        // Mã lệnh server trả lời; null = không có câu trả lời, cổng đã hiện hộp của nó. AlreadyDone cũng là xong.
        public Task<CommandCode?> BuildBuilding(string id) => RunAsync(r => _server.BuildBuildingAsync(r, id));
        public Task<CommandCode?> UpgradeBuilding(string id, int targetLevel) => RunAsync(r => _server.UpgradeBuildingAsync(r, id, targetLevel));
        public Task<CommandCode?> SpeedUpBuilding(string id, long confirmedGem) => RunAsync(r => _server.SpeedUpBuildingAsync(r, id, confirmedGem));
        public Task<CommandCode?> CollectBuilding(string id) => RunAsync(r => _server.CollectBuildingAsync(r, id));
        public Task<CommandCode?> CookDish(int slot, string dishId, int count) => RunAsync(r => _server.CookDishAsync(r, slot, dishId, count));
        public Task<CommandCode?> UnlockFloor(int floor) => RunAsync(r => _server.UnlockFloorAsync(r, floor));

        private async Task<CommandCode?> RunAsync(Func<string, Task<OnlineResult<CommandResponse>>> call)
        {
            // Món đã bán đi trước: Coin và chỗ trống trên quầy server phải khớp với bản đang hiện.
            Sales.Stage();
            var result = await _gate.RunAsync(call);
            // Cổng đã áp state.
            if (result.Status == OnlineStatus.AlreadyDone) return CommandCode.AlreadyDone;
            if (!result.Ok) return null;
            if (result.Value.State != null) _apply(result.Value.State);
            return (CommandCode)result.Value.Code;
        }

        private long TakeOne(string dishId)
        {
            var coin = CafeRules.Sell(_view, _data, UtcNow, new[] { new ItemCount(dishId, 1) });
            if (coin > 0) Publish();
            return coin;
        }

        private void Publish()
        {
            if (_view.Cafe.DishDay != _hotDay)
            {
                _hotDay = _view.Cafe.DishDay;
                _hotDishes = MenuRules.HotDishes(_data.Cafe, _hotDay);
            }

            _onCounter.Clear();
            foreach (var line in _view.Cafe.Counter)
                if (line.Count > 0) _onCounter.Add(line.Id);
            Changed.SafeInvoke();
        }

        // Thư của bản hiện không ai đọc: thư thật do server tạo.
        private static string NoId() => "";
    }
}
