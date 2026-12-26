using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BunDauPeo.Core;
using BunDauPeo.Rules;

namespace BunDauPeo.Characters
{
    // Nâng cấp bằng lọ EXP + Coin qua lệnh server (spec hành trình 5.2); server giữ cấp, máy đọc bản chép và tính trước bằng cùng hàm ở Rules. Mẫu theo StarService.
    public sealed class CharacterLevelService
    {
        private readonly PlayerSave _save;
        private readonly Roster _roster;
        private readonly Wallet _wallet;
        private readonly CharacterCatalog _catalog;
        private readonly GameData _data;
        private readonly IGameServer _server;
        private readonly CommandGate _gate;
        private readonly Func<ServerState, bool> _apply;
        private readonly Action _stagePendingCoin;

        public bool IsConfigValid { get; }

        // apply chép state server vào PlayerSave và báo view (Wallet, Roster); trả false khi lưu bản đệm thất bại.
        // stagePendingCoin: báo Coin quán đang chờ ngay trước lệnh, để server có đủ số Coin người chơi thấy.
        public CharacterLevelService(PlayerSave save, Roster roster, Wallet wallet, CharacterCatalog catalog,
            GameData data, IGameServer server, CommandGate gate, Func<ServerState, bool> apply, Action stagePendingCoin = null)
        {
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _roster = roster ?? throw new ArgumentNullException(nameof(roster));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _server = server ?? throw new ArgumentNullException(nameof(server));
            _gate = gate ?? throw new ArgumentNullException(nameof(gate));
            _apply = apply ?? throw new ArgumentNullException(nameof(apply));
            _stagePendingCoin = stagePendingCoin;
            IsConfigValid = data.Leveling.CharacterLevelCaps.Count > 0;
        }

        // Trần cấp hiện tại của con này: tăng mỗi lần thăng cấp.
        public int GetCap(string id) => CharacterLevelRules.Cap(_data.Leveling, Entry(id).Ascension);

        // Không có mục = cấp 1; kẹp trong 1..trần phòng khi config hạ trần.
        public int GetLevel(string id)
        {
            if (id == null || !_catalog.TryGet(id, out _)) return 1;
            return Math.Min(Entry(id).Level, GetCap(id));
        }

        // Coin để lên cấp kế. Có đủ lọ thì là giá của nhóm lọ sẽ dùng (lọ to dư EXP nên đắt hơn), chưa đủ thì là giá của phần EXP còn thiếu.
        public long GetNextCost(string id)
        {
            var entry = Entry(id);
            var plan = PlanNextLevel(entry, out _);
            return plan.Level > entry.Level ? plan.Coin : (CharacterLevelRules.ExpToNext(_data.Leveling, entry.Level) - entry.Exp) * _data.Leveling.CoinPerExp;
        }

        // Cùng điều kiện với TryLevelUpAsync (chấm đỏ, nút Nâng cấp): bấm được là gửi được lệnh.
        public bool CanLevelUp(string id) => Check(id) == LevelUpStatus.Success;

        public LevelUpStatus Check(string id)
        {
            if (!IsConfigValid) return LevelUpStatus.InvalidConfig;
            if (id == null || !_catalog.TryGet(id, out _)) return LevelUpStatus.Unknown;
            if (!_roster.IsOwned(id)) return LevelUpStatus.NotOwned;
            var entry = Entry(id);
            if (entry.Level >= GetCap(id)) return LevelUpStatus.MaxLevel;
            var plan = PlanNextLevel(entry, out _);
            if (plan.Level <= entry.Level) return LevelUpStatus.NotEnoughItems;
            return _wallet.Get(CurrencyType.Coin) < plan.Coin ? LevelUpStatus.NotEnoughCoin : LevelUpStatus.Success;
        }

        private CharacterLevelEntry Entry(string id) => CharacterLevelRules.EntryOf(_save.CharacterLevels, id);

        // Một lần bấm = một cấp. Chưa tính Coin, để phân biệt được thiếu lọ với thiếu Coin; không đủ lọ thì Level của kết quả không cao hơn cấp hiện tại.
        private PotionPlan PlanNextLevel(CharacterLevelEntry entry, out List<ItemCount> potions)
        {
            potions = CharacterLevelRules.PickOneLevel(_data, entry, _save.Items, long.MaxValue);
            return CharacterLevelRules.Plan(_data, entry, potions);
        }

        // Máy kiểm trước để không gửi lệnh thừa; server tính lại, trừ lọ và Coin và là bản chính.
        public async Task<LevelUpResult> TryLevelUpAsync(string id)
        {
            var check = Check(id);
            if (check != LevelUpStatus.Success) return Rejected(check, id);

            PlanNextLevel(Entry(id), out var potions);
            _stagePendingCoin?.Invoke();
            var result = await _gate.RunAsync(requestId => _server.LevelUpCharacterAsync(requestId, id, potions));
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
                case CommandCode.NotEnoughItems: return Rejected(LevelUpStatus.NotEnoughItems, id);
                default: return Rejected(LevelUpStatus.InvalidConfig, id);
            }
        }

        private LevelUpResult Rejected(LevelUpStatus status, string id) =>
            new() { Status = status, LevelAfter = GetLevel(id), Saved = false };
    }
}
