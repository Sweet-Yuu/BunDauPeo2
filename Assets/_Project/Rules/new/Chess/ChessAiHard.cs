#nullable disable
using System;
using System.Collections.Generic;

namespace BunDauPeo.Rules
{
    // Mức Khó (spec Trận cờ 5.3): nhìn trước ba nước là nước của mình, nước đáp của địch, rồi nước của mình.
    // Lần đi thêm tính là một trong ba nước, vẫn của bên đó.
    // Số nước giữ lại là cố định và không có đồng hồ, nên mọi máy ra cùng một nước. Mỗi lần chọn tạo một đối tượng, không giữ gì giữa hai lần.
    internal sealed class ChessAiHard
    {
        private const int Plies = 3;
        // Số nước điểm cao nhất được xét tiếp ở nước 1 và 2; nước 3 xét hết. Vượt 100 ms trên điện thoại thì hạ (5, 3) rồi (4, 3).
        private static readonly int[] Keep = { 6, 4 };

        private readonly GameData _data;
        private readonly int _me;
        private readonly ChessState[] _after = { new ChessState(), new ChessState(), new ChessState() };
        private readonly ChessState _afterExtra = new ChessState();

        private struct Candidate
        {
            public ChessMove Move;
            public long Score;   // theo bên đang chọn
            public int Order;
        }

        private ChessAiHard(GameData data, int me)
        {
            _data = data;
            _me = me;
        }

        public static ChessMove Choose(GameData data, ChessState s) => new ChessAiHard(data, s.Side).Choose(s);

        private ChessMove Choose(ChessState s)
        {
            var candidates = Candidates(s, 0);
            var best = candidates[0];
            var bestScore = long.MinValue;
            foreach (var c in candidates)
            {
                // Hạ sàn 1 điểm: nước bằng điểm phải ra điểm thật chứ không phải cận trên do cắt nhánh, thì mới so thứ tự được.
                var score = Reply(s, c.Move, 0, bestScore == long.MinValue ? bestScore : bestScore - 1, long.MaxValue);
                if (score < bestScore || score == bestScore && c.Order > best.Order) continue;
                bestScore = score;
                best = c;
            }
            return best.Move;
        }

        // Điểm của trận sau khi đi move, theo phía mình.
        private long Reply(ChessState s, ChessMove move, int ply, long alpha, long beta)
        {
            var next = _after[ply];
            ChessAi.Try(_data, s, move, next);
            return Search(next, ply + 1, alpha, beta);
        }

        // Bên đi lấy từ trận chứ không đếm chẵn lẻ: được đi thêm thì vẫn bên cũ, đối thủ hết nước đi thì bị qua lượt.
        private long Search(ChessState s, int ply, long alpha, long beta)
        {
            var value = s.Result != (int)ChessResult.None || ply == Plies ? Value(s, _me) : 0;
            // Thắng sớm hơn hơn điểm thắng muộn, thua muộn hơn thua sớm.
            if (s.Result != (int)ChessResult.None) return value + (value > 0 ? Plies - ply : ply - Plies);
            if (ply == Plies) return value;
            var mine = s.Side == _me;
            // Nước cuối của mình: điểm lúc xếp hạng đã là điểm trận sau nước đó, không cần đi lại.
            if (mine && ply == Plies - 1) return Candidates(s, ply)[0].Score;
            var best = mine ? long.MinValue : long.MaxValue;
            foreach (var c in Candidates(s, ply))
            {
                var score = Reply(s, c.Move, ply, alpha, beta);
                if (mine)
                {
                    best = Math.Max(best, score);
                    alpha = Math.Max(alpha, score);
                }
                else
                {
                    best = Math.Min(best, score);
                    beta = Math.Min(beta, score);
                }
                if (alpha >= beta) break;
            }
            return best;
        }

        // Các nước đáng xét của bên đang đi, điểm cao trước, bằng điểm thì theo thứ tự LegalMoves.
        private List<Candidate> Candidates(ChessState s, int ply)
        {
            var moves = ChessRules.LegalMoves(_data, s);
            var list = new List<Candidate>(moves.Count);
            for (var i = 0; i < moves.Count; i++)
                if (!ChessSkills.IsWasted(_data, s, moves[i])) list.Add(Rank(s, moves[i], i, _after[ply]));
            // Chỉ còn nước phí thì vẫn phải đi: không có quyền bỏ lượt.
            if (list.Count == 0) list.Add(Rank(s, moves[0], 0, _after[ply]));
            list.Sort((a, b) => a.Score != b.Score ? b.Score.CompareTo(a.Score) : a.Order.CompareTo(b.Order));
            if (ply < Keep.Length && list.Count > Keep[ply]) list.RemoveRange(Keep[ply], list.Count - Keep[ply]);
            return list;
        }

        private Candidate Rank(ChessState s, ChessMove move, int order, ChessState next)
        {
            ChessAi.Try(_data, s, move, next);
            return new Candidate { Move = move, Order = order, Score = Value(next, s.Side) };
        }

        // Còn được đi thêm thì nước chưa xong: tính theo cách đi thêm tốt nhất cho bên đang đi, như mức Vừa.
        private long Value(ChessState s, int side)
        {
            if (s.ExtraMovePieceId == 0 || s.Result != (int)ChessResult.None) return ChessAi.Evaluate(s, side);
            var best = s.Side == side ? long.MinValue : long.MaxValue;
            foreach (var m in ChessRules.LegalMoves(_data, s))
            {
                ChessAi.Try(_data, s, m, _afterExtra);
                var score = ChessAi.Evaluate(_afterExtra, side);
                best = s.Side == side ? Math.Max(best, score) : Math.Min(best, score);
            }
            return best;
        }
    }
}
