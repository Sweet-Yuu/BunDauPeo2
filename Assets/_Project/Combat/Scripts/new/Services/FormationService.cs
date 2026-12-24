using System;
using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Rules;

namespace BunDauPeo.Combat
{
    // Đội hình trận cờ đang xếp (spec Trận cờ 4.1, 6). Sửa trên bản nháp; Save mới ghi vào PlayerSave, nên bấm Quay lại là bỏ phần xếp dở
    // và autosave không ghi đội dở. Luật nằm ở ChessRules.CheckFormation, server kiểm lại lúc vào màn.
    public sealed class FormationService
    {
        private readonly PlayerSave _save;
        private readonly Roster _roster;
        private readonly GameData _data;
        private readonly Func<bool> _persist;
        private List<ChessPlacement> _current = new();

        public FormationService(PlayerSave save, Roster roster, GameData data, Func<bool> persist)
        {
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _roster = roster ?? throw new ArgumentNullException(nameof(roster));
            _data = data ?? throw new ArgumentNullException(nameof(data));
            _persist = persist ?? throw new ArgumentNullException(nameof(persist));
            Reload();
        }

        public event Action Changed;

        public IReadOnlyList<ChessPlacement> Current => _current;
        public ChessFormationError Error => ChessRules.CheckFormation(_data, _current);
        // Vì sao lần Place vừa rồi bị từ chối.
        public ChessFormationError Refused { get; private set; }
        public int SlotLimit => _data.Chess.SlotLimit;
        public int SlotsUsed => _current.Sum(p => SlotsOf(p.CharacterId));

        // Bỏ bản nháp, đọc lại đội đã lưu. Quân không còn sở hữu, lạ, hoặc trái luật (save sửa tay, luật đổi) thì bỏ qua, không báo lỗi.
        public void Reload()
        {
            _current = new List<ChessPlacement>();
            foreach (var saved in _save.Formation)
            {
                if (saved == null || !_roster.IsOwned(saved.CharacterId)) continue;
                var next = new List<ChessPlacement>(_current) { At(saved.CharacterId, saved.Cell) };
                if (Excess(next) == ChessFormationError.None) _current = next;
            }

            Refused = ChessFormationError.None;
            Changed.SafeInvoke();
        }

        // Ô đã có quân: quân đang ở trên bàn thì hai quân đổi chỗ, quân từ danh sách thì thay quân đang đứng.
        public bool Place(string id, int cell)
        {
            if (!_roster.IsOwned(id))
            {
                Refused = ChessFormationError.UnknownCharacter;
                return false;
            }

            var from = _current.Find(p => p.CharacterId == id);
            var next = new List<ChessPlacement>();
            foreach (var p in _current)
            {
                if (p == from) next.Add(At(id, cell));
                else if (p.Cell != cell) next.Add(p);
                else if (from != null) next.Add(At(p.CharacterId, from.Cell));
            }

            if (from == null) next.Add(At(id, cell));
            Refused = Excess(next);
            if (Refused != ChessFormationError.None) return false;
            _current = next;
            Changed.SafeInvoke();
            return true;
        }

        public bool Remove(string id)
        {
            if (_current.RemoveAll(p => p.CharacterId == id) == 0) return false;
            Changed.SafeInvoke();
            return true;
        }

        public bool Save()
        {
            _save.Formation = _current.ConvertAll(p => p.Clone());
            return _persist();
        }

        // Xếp dở (chưa có Vua, chưa đủ quân) là được; xếp thừa hoặc sai ô thì không.
        private ChessFormationError Excess(List<ChessPlacement> team)
        {
            var error = ChessRules.CheckFormation(_data, team);
            return error is ChessFormationError.NoKing or ChessFormationError.TooFewPieces ? ChessFormationError.None : error;
        }

        private int SlotsOf(string id)
        {
            var character = _data.Characters.Find(c => c.Id == id);
            return character == null ? 0 : _data.Chess.Classes.Find(c => c.Class == character.ChessClass)?.Slots ?? 0;
        }

        private static ChessPlacement At(string id, int cell) => new() { CharacterId = id, Cell = cell };
    }
}
