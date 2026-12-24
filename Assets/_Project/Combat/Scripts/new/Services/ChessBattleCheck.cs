using System;
using System.Collections.Generic;
using System.Diagnostics;
using BunDauPeo.Rules;

namespace BunDauPeo.Combat
{
    // Nút dev "Kiểm trận cờ": 20 ván Auto (Khó) gặp địch Vừa, đo thời gian mỗi nước và gộp trạng thái cuối thành một số.
    // Cùng màn, cùng đội mà số khác nhau giữa hai máy là AI đã chọn khác nước.
    public sealed class ChessBattleCheck
    {
        public const int Games = 20;

        public uint Checksum { get; private set; }
        public int Wins { get; private set; }
        public Timing Normal { get; } = new();
        public Timing Hard { get; } = new();

        // Trả số ván đang chạy sau mỗi nước của người chơi, để nơi gọi nghỉ một khung hình.
        public IEnumerable<int> Run(GameData data, StageData stage, IReadOnlyList<ChessPlacement> team, int games = Games)
        {
            for (var game = 1; game <= games; game++)
            {
                var s = ChessRules.Create(data, stage, team, (uint)game);
                while (s.Result == (int)ChessResult.None)
                {
                    var mine = s.Side == (int)ChessSide.Player;
                    var watch = Stopwatch.StartNew();
                    var move = ChessAi.Choose(data, s, (int)(mine ? ChessAiLevel.Hard : ChessAiLevel.Normal));
                    (mine ? Hard : Normal).Add(watch.Elapsed.TotalMilliseconds);
                    ChessRules.Apply(data, s, move, null);
                    if (mine) yield return game;
                }

                if (s.Result == (int)ChessResult.Won) Wins++;
                Checksum = unchecked(Checksum * 31 + s.Checksum());
            }
        }

        public override string ToString() => $"Khó: {Hard}\nVừa: {Normal}\nThắng {Wins} ván · checksum {Checksum}";

        public sealed class Timing
        {
            private double _total;
            private int _count;

            public double Longest { get; private set; }

            public void Add(double milliseconds)
            {
                _total += milliseconds;
                _count++;
                Longest = Math.Max(Longest, milliseconds);
            }

            public override string ToString() => $"trung bình {_total / Math.Max(1, _count):F1} ms, lâu nhất {Longest:F1} ms ({_count} nước)";
        }
    }
}
