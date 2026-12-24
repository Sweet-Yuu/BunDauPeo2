#nullable disable
using System;
using System.Collections.Generic;

namespace BunDauPeo.Rules
{
    // Lưu dạng số trong StageData.AiLevel: chỉ thêm ở cuối.
    public enum ChessAiLevel { Easy, Normal, Hard }

    // AI nhìn trọn một nước của bên mình (spec Trận cờ 5.3): thử từng nước bằng đúng luật, chấm điểm bàn cờ, lấy nước cao nhất.
    // Điểm là số nguyên, đơn vị 1/1000 quân. Đổi số ở đây là đổi kết quả chơi lại: máy và server phải cùng bản.
    public static class ChessAi
    {
        private const long WinScore = 100_000_000;
        private const int KingValue = 10_000;
        private const int PromotedValue = 7_000;
        private const int PawnRowValue = 250;
        private const int BuffValue = 120;
        private const int DebuffValue = 600;
        private const int DistanceValue = 90;   // kéo quân về phía Vua đối phương để AI không câu giờ
        private const int EasyNoise = 2_000;
        private const uint NoiseSalt = 0x9E3779B9;

        // Không đổi s và không dùng tới s.Random, nên không biết trước chí mạng. Khó chỉ dành cho nút Auto của người chơi (StageDefinition.Validate chặn ở địch).
        public static ChessMove Choose(GameData data, ChessState s, int level)
        {
            if (level == (int)ChessAiLevel.Hard) return ChessAiHard.Choose(data, s);
            var moves = ChessRules.LegalMoves(data, s);
            if (moves.Count == 0) throw new InvalidOperationException("no legal move: the battle is over");
            // Trộn cả số lượt: chưa ai đánh thì s.Random đứng yên, điểm ngẫu nhiên lặp lại sẽ làm địch đi qua đi lại mãi.
            var noise = s.Random ^ unchecked((uint)(s.TurnsUsed + 1) * NoiseSalt);
            var best = moves[0];
            var bestScore = long.MinValue;
            var next = new ChessState();
            var afterExtra = new ChessState();
            foreach (var m in moves)
            {
                // Chỉ còn nước phí thì giữ moves[0]: không có quyền bỏ lượt.
                if (ChessSkills.IsWasted(data, s, m)) continue;
                Try(data, s, m, next);
                var score = Score(data, next, s.Side, afterExtra);
                if (level == (int)ChessAiLevel.Easy) score += ChessRandom.Next(ref noise, EasyNoise);
                if (score <= bestScore) continue;
                bestScore = score;
                best = m;
            }
            return best;
        }

        internal static void Try(GameData data, ChessState s, ChessMove m, ChessState next)
        {
            next.CopyFrom(s);
            next.NoCrit = true;
            ChessRules.ApplyLegal(data, next, m, null);
        }

        // Còn được đi thêm thì nước chưa xong: tính theo cách đi thêm tốt nhất.
        private static long Score(GameData data, ChessState s, int side, ChessState afterExtra)
        {
            if (s.ExtraMovePieceId == 0) return Evaluate(s, side);
            var best = long.MinValue;
            foreach (var m in ChessRules.LegalMoves(data, s))
            {
                Try(data, s, m, afterExtra);
                best = Math.Max(best, Evaluate(afterExtra, side));
            }
            return best;
        }

        internal static long Evaluate(ChessState s, int side)
        {
            if (s.Result != (int)ChessResult.None)
                return s.Result == (int)ChessResult.Won == (side == (int)ChessSide.Player) ? WinScore : -WinScore;
            ChessPiece enemyKing = null;
            foreach (var p in s.Pieces)
                if (p.Side != side && p.Class == (int)ChessClass.King) enemyKing = p;
            long total = 0;
            foreach (var p in s.Pieces)
            {
                var isKing = p.Class == (int)ChessClass.King;
                long value = isKing ? (long)KingValue * p.Hp / p.MaxHp : Value(p) * (500 + 500L * p.Hp / p.MaxHp) / 1000;
                if (p.Class == (int)ChessClass.Pawn) value += PawnRowValue * Math.Abs(ChessBoard.Row(p.Cell) - ChessBoard.HomeRow(p.Side));
                foreach (var status in p.Statuses) value += IsDebuff(status) ? -DebuffValue : BuffValue;
                if (p.Side != side) total -= value;
                else total += isKing || enemyKing == null ? value : value - DistanceValue * ChessBoard.Distance(p.Cell, enemyKing.Cell);
            }
            return total;
        }

        private static int Value(ChessPiece p)
        {
            if (p.Promoted) return PromotedValue;
            switch ((ChessClass)p.Class)
            {
                case ChessClass.Queen: return 9_000;
                case ChessClass.Rook: return 5_000;
                case ChessClass.Knight: return 4_000;
                case ChessClass.Bishop: return 3_500;
                default: return 1_500;
            }
        }

        private static bool IsDebuff(ChessStatus status)
        {
            switch ((ChessEffectKind)status.Kind)
            {
                case ChessEffectKind.Stun: return true;
                case ChessEffectKind.TakenPercent: return status.Value > 100;
                case ChessEffectKind.AttackPercent: return status.Value < 100;
                default: return false;
            }
        }
    }
}
