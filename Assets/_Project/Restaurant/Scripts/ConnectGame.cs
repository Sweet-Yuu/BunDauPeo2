using System;
using System.Collections.Generic;

namespace BunDauPeo.Restaurant
{
    // Nối cặp (spec redesign 9): lưới ô hình món; hai ô cùng hình nối được bằng đường ≤3 đoạn thẳng đi qua ô trống (kể cả vòng ngoài rìa) thì cùng biến mất.
    // Hết nước đi thì xáo lại các ô còn lại (tối đa `shuffles` lần), hết lần xáo mà vẫn bí thì thua. Ô chỉ là id hình món (-1 = trống), không chữ.
    public sealed class ConnectGame : IMiniGame
    {
        public const int DefaultCols = 8;
        public const int DefaultRows = 6;
        private const int MaxSegments = 3;
        private const int ShuffleTries = 50;
        private const float Epsilon = 1e-4f;
        private const int Empty = -1;

        private static readonly (int Dc, int Dr)[] Directions = { (1, 0), (-1, 0), (0, 1), (0, -1) };

        private readonly int[] _cells;
        private readonly int _cols;
        private readonly int _rows;
        private readonly Random _random;
        private int _selected = -1;

        // `cells` theo hàng (cols × rows), id ≥ 0 hoặc -1 trống. Dùng cho test và cho Create.
        public ConnectGame(int[] cells, int cols, int rows, float timeSeconds, int shuffles, int seed)
        {
            if (cells == null || cols < 1 || rows < 1 || cells.Length != cols * rows) throw new ArgumentException("cells must be cols * rows", nameof(cells));
            _cells = (int[])cells.Clone();
            _cols = cols;
            _rows = rows;
            TimeLeft = timeSeconds;
            ShufflesLeft = shuffles;
            _random = new Random(seed);
            foreach (var id in _cells) if (id >= 0) PairsLeft++;
            PairsLeft /= 2;
            Settle();
        }

        // Bàn ngẫu nhiên 8×6: mỗi trong `kinds` loại món chiếm số ô chẵn, xáo theo seed.
        public static ConnectGame Create(int seed, int kinds, float timeSeconds, int shuffles)
        {
            if (kinds < 1) throw new ArgumentOutOfRangeException(nameof(kinds));
            var cells = new int[DefaultCols * DefaultRows];
            // Mỗi loại một cặp rồi tới loại kế: số ô mỗi loại gần bằng nhau, luôn chẵn vì 48 / 2 = 24 cặp.
            for (var i = 0; i < cells.Length; i++) cells[i] = i / 2 % kinds;
            var random = new Random(seed);
            for (var i = cells.Length - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                (cells[i], cells[j]) = (cells[j], cells[i]);
            }
            return new ConnectGame(cells, DefaultCols, DefaultRows, timeSeconds, shuffles, seed);
        }

        // Độ khó theo thân thiết (spec 6.3): +6 giây mỗi mức.
        public static ConnectGame ForLevel(IconicConfig config, int level, int seed) =>
            Create(seed, config.ConnectKinds, config.ConnectTimeSeconds + config.ConnectTimePerLevel * Math.Max(0, level), config.ConnectShuffles);

        public MiniGameState State { get; private set; } = MiniGameState.Running;
        public float TimeLeft { get; private set; }
        public int ShufflesLeft { get; private set; }
        public int PairsLeft { get; private set; }
        public int Cols => _cols;
        public int Rows => _rows;
        public int CellCount => _cells.Length;
        public int CellId(int index) => _cells[index];
        public bool IsSelected(int index) => _selected == index;

        public void Tick(float dt)
        {
            if (State != MiniGameState.Running || !(dt > 0f)) return;
            TimeLeft -= dt;
            if (TimeLeft <= Epsilon) State = MiniGameState.Lose;
        }

        public void Tap(int index)
        {
            if (State != MiniGameState.Running || index < 0 || index >= _cells.Length || _cells[index] == Empty) return;
            if (_selected == index)
            {
                _selected = -1;
                return;
            }
            if (_selected >= 0 && _cells[_selected] == _cells[index] && CanConnect(_selected, index))
            {
                _cells[_selected] = _cells[index] = Empty;
                _selected = -1;
                PairsLeft--;
                Settle();
                return;
            }
            _selected = index;
        }

        public void Forfeit()
        {
            if (State == MiniGameState.Running) State = MiniGameState.Lose;
        }

        // Còn ít nhất một cặp cùng hình nối được.
        public bool HasMove()
        {
            for (var a = 0; a < _cells.Length; a++)
            {
                if (_cells[a] == Empty) continue;
                for (var b = a + 1; b < _cells.Length; b++)
                    if (_cells[b] == _cells[a] && CanConnect(a, b)) return true;
            }
            return false;
        }

        // Đường từ ô a tới ô b qua ô trống, ≤3 đoạn thẳng; lưới được lót thêm một vòng trống để đi vòng ngoài rìa.
        public bool CanConnect(int a, int b)
        {
            if (a == b || a < 0 || b < 0 || a >= _cells.Length || b >= _cells.Length) return false;
            var visited = new HashSet<(int, int)>();
            var start = (a % _cols, a / _cols);
            var target = (b % _cols, b / _cols);
            var frontier = new List<(int C, int R)> { start };
            visited.Add(start);
            for (var segment = 1; segment <= MaxSegments; segment++)
            {
                var next = new List<(int C, int R)>();
                foreach (var (c0, r0) in frontier)
                {
                    foreach (var (dc, dr) in Directions)
                    {
                        var c = c0 + dc;
                        var r = r0 + dr;
                        while (c >= -1 && c <= _cols && r >= -1 && r <= _rows)
                        {
                            if ((c, r) == target) return true;
                            if (IsOccupied(c, r)) break;
                            if (visited.Add((c, r))) next.Add((c, r));
                            c += dc;
                            r += dr;
                        }
                    }
                }
                frontier = next;
            }
            return false;
        }

        private bool IsOccupied(int c, int r) => c >= 0 && c < _cols && r >= 0 && r < _rows && _cells[r * _cols + c] != Empty;

        // Sau mỗi thay đổi: hết cặp thì thắng; hết nước đi thì xáo (tối đa ShufflesLeft lần), hết lần xáo thì thua.
        private void Settle()
        {
            if (PairsLeft == 0)
            {
                State = MiniGameState.Win;
                return;
            }
            while (!HasMove())
            {
                if (ShufflesLeft <= 0)
                {
                    State = MiniGameState.Lose;
                    return;
                }
                ShufflesLeft--;
                Shuffle();
            }
        }

        // Xáo id của các ô còn lại; thử vài lần để ra bàn có nước đi, hết thử thì giữ bàn cuối (Settle sẽ tính một lần xáo nữa).
        private void Shuffle()
        {
            _selected = -1;
            var slots = new List<int>();
            for (var i = 0; i < _cells.Length; i++) if (_cells[i] != Empty) slots.Add(i);
            var ids = new int[slots.Count];
            for (var i = 0; i < ids.Length; i++) ids[i] = _cells[slots[i]];
            for (var attempt = 0; attempt < ShuffleTries; attempt++)
            {
                for (var i = ids.Length - 1; i > 0; i--)
                {
                    var j = _random.Next(i + 1);
                    (ids[i], ids[j]) = (ids[j], ids[i]);
                }
                for (var i = 0; i < ids.Length; i++) _cells[slots[i]] = ids[i];
                if (HasMove()) return;
            }
        }
    }
}
