using System;
using System.Threading.Tasks;
using BunDauPeo.Core;
using BunDauPeo.Rules;

namespace BunDauPeo.Characters
{
    // Nâng cấp bằng Coin qua lệnh server (spec Item 7.2, 8.3); server giữ cấp và trần cấp, máy chỉ đọc bản chép. Mẫu theo StarService.
    public sealed class CharacterLevelService
    {
        private readonly PlayerSave _save;
        private readonly Roster _roster;
        private readonly Wallet _wallet;
        private readonly CharacterCatalog _catalog;
        private readonly LevelConfig _config;
        private readonly IGameServer _server;
        private readonly CommandGate _gate;
        private readonly Func<ServerState, bool> _apply;
        private readonly Action _stagePendingCoin;

        public bool IsConfigValid { get; }

        // apply chép state server vào PlayerSave và báo view (Wallet, Roster); trả false khi lưu bản đệm thất bại.
        // stagePendingCoin: báo Coin quán đang chờ ngay trước lệnh, để server có đủ số Coin người chơi thấy.
        public CharacterLevelService(PlayerSave save, Roster roster, Wallet wallet, CharacterCatalog catalog,
            LevelConfig config, IGameServer server, CommandGate gate, Func<ServerState, bool> apply, Action stagePendingCoin = null)
        {
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _roster = roster ?? throw new ArgumentNullException(nameof(roster));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _server = server ?? throw new ArgumentNullException(nameof(server));
            _gate = gate ?? throw new ArgumentNullException(nameof(gate));
            _apply = apply ?? throw new ArgumentNullException(nameof(apply));
            _stagePendingCoin = stagePendingCoin;
            IsConfigValid = _config.Validate().Count == 0;
        }

        public int MaxLevel => _config.CharacterLevelCap;

        // Không có mục = cấp 1; kẹp trong 1..trần phòng khi config hạ trần.
        public int GetLevel(string id)
        {
            if (id == null || !_catalog.TryGet(id, out _)) return 1;
            var index = _save.CharacterLevels.FindIndex(e => e.CharacterId == id);
            return index < 0 ? 1 : Math.Clamp(_save.CharacterLevels[index].Level, 1, Math.Max(1, MaxLevel));
        }

        // Giá Coin theo cấp đích GetLevel(id) + 1.
        public long GetNextCost(string id) => (long)_config.CoinPerTargetLevel * (GetLevel(id) + 1);

        // Cùng điều kiện với TryLevelUpAsync (chấm đỏ, nút Nâng cấp): bấm được là gửi được lệnh.
        public bool CanLevelUp(string id) => Check(id) == LevelUpStatus.Success;

        public LevelUpStatus Check(string id)
        {
            if (!IsConfigValid) return LevelUpStatus.InvalidConfig;
            if (id == null || !_catalog.TryGet(id, out _)) return LevelUpStatus.Unknown;
            if (!_roster.IsOwned(id)) return LevelUpStatus.NotOwned;
            if (GetLevel(id) >= MaxLevel) return LevelUpStatus.MaxLevel;
            return _wallet.Get(CurrencyType.Coin) < GetNextCost(id) ? LevelUpStatus.NotEnoughCoin : LevelUpStatus.Success;
        }

        // Máy kiểm trước để không gửi lệnh thừa; server tính lại, trừ Coin và là bản chính.
        public async Task<LevelUpResult> TryLevelUpAsync(string id)
        {
            var check = Check(id);
            if (check != LevelUpStatus.Success) return Rejected(check, id);

            _stagePendingCoin?.Invoke();
            var result = await _gate.RunAsync(requestId => _server.LevelUpCharacterAsync(requestId, id));
            // Lỗi mạng cuối cùng (hộp mạng đã hiện) hoặc phiên hỏng: không đổi gì.
            if (!result.Ok) return Rejected(LevelUpStatus.Offline, id);

            var response = result.Value;
            switch ((CommandCode)response.Code)
            {
                case CommandCode.Ok:
                    if (response.State == null) return Rejected(LevelUpStatus.Offline, id);
                    var saved = _apply(response.State);
                    return new LevelUpResult { Status = LevelUpStatus.Success, LevelAfter = GetLevel(id), Saved = saved };
                case CommandCode.NotOwned: return Rejected(LevelUpStatus.NotOwned, id);
                case CommandCode.MaxLevel: return Rejected(LevelUpStatus.MaxLevel, id);
                case CommandCode.NotEnoughCoin: return Rejected(LevelUpStatus.NotEnoughCoin, id);
                default: return Rejected(LevelUpStatus.InvalidConfig, id);
            }
        }

        private LevelUpResult Rejected(LevelUpStatus status, string id) =>
            new() { Status = status, LevelAfter = GetLevel(id), Saved = false };
    }
}
