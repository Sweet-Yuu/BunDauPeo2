using System.Collections.Generic;
using BunDauPeo.Rules;

namespace BunDauPeo.Combat
{
    // Một dòng của bảng thắng (spec Trận cờ 6, khung G): chỉ số của một mèo bên người chơi.
    public sealed class BattleStatRow
    {
        public string CharacterId = "";
        public int Dealt;
        public int Taken;
        public int Healed;
        public int Kills;

        // MVP xếp theo số này (gây + hồi).
        public int Score => Dealt + Healed;
    }

    // Cộng dồn sự kiện của cả hai bên thành thống kê từng mèo của người chơi. Máu theo dõi từ đầu trận nên đòn dư máu chỉ tính phần máu còn lại.
    public sealed class BattleStats
    {
        private readonly Dictionary<int, int> _hp = new();
        private readonly Dictionary<int, BattleStatRow> _rows = new();
        private readonly List<BattleStatRow> _list = new();

        // start là trận lúc chưa đi nước nào. Quân đã chết vẫn ở lại bảng.
        public BattleStats(ChessState start)
        {
            foreach (var p in start.Pieces)
            {
                _hp[p.Id] = p.Hp;
                if (p.Side != (int)ChessSide.Player) continue;
                var row = new BattleStatRow { CharacterId = p.CharacterId };
                _rows[p.Id] = row;
                _list.Add(row);
            }
        }

        public IReadOnlyList<BattleStatRow> Rows => _list;

        // Gây + hồi cao nhất; bằng nhau thì nhiều quân hạ hơn, vẫn bằng thì mèo xếp trước. Không có mèo nào thì null.
        public BattleStatRow Mvp
        {
            get
            {
                BattleStatRow best = null;
                foreach (var row in _list)
                    if (best == null || row.Score > best.Score || row.Score == best.Score && row.Kills > best.Kills) best = row;
                return best;
            }
        }

        public void Add(ChessEvent e)
        {
            switch ((ChessEventKind)e.Kind)
            {
                case ChessEventKind.Struck:
                    var applied = System.Math.Min(e.Value, _hp.TryGetValue(e.OtherId, out var left) ? left : e.Value);
                    _hp[e.OtherId] = System.Math.Max(0, left - applied);
                    if (_rows.TryGetValue(e.PieceId, out var attacker)) attacker.Dealt += applied;
                    if (_rows.TryGetValue(e.OtherId, out var target)) target.Taken += applied;
                    break;
                case ChessEventKind.Healed:
                    _hp[e.PieceId] = (_hp.TryGetValue(e.PieceId, out var hp) ? hp : 0) + e.Value;
                    if (_rows.TryGetValue(e.OtherId, out var healer)) healer.Healed += e.Value;
                    break;
                case ChessEventKind.Died:
                    if (_rows.TryGetValue(e.OtherId, out var killer)) killer.Kills++;
                    break;
            }
        }
    }
}
