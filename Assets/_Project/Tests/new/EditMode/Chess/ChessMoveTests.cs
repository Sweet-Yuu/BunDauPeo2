using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Rules;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Cách đi 6 class và nhập thành (spec Trận cờ 3.1, 4.2).
    public class ChessMoveTests
    {
        private readonly GameData _data = ChessTestData.Data();

        [Test]
        public void King_CenterOfEmptyBoard_8Moves() =>
            AssertMoves("....../....../....../..K.../....../......", 'K', "11 21 31 12 32 13 23 33");

        [Test]
        public void Rook_StopsAtAlly_CapturesFirstEnemy() =>
            AssertMoves("..p.../..p.../....../P.R.../....../..P...", 'R', "21 12 32 42 52 23 24");

        [Test]
        public void Bishop_StopsAtAlly_CapturesFirstEnemy() =>
            AssertMoves(".....p/....p./P...../..B.../.P..../......", 'B', "31 40 13 33 04 44");

        [Test]
        public void Queen_StopsAtAlly_CapturesFirstEnemy() =>
            AssertMoves("..p.../..p.../P.PP../PPQp.p/PPPP../......", 'Q', "32 13 04");

        [Test]
        public void Knight_JumpsOverPieces() =>
            AssertMoves("....../.P.p../.ppp../.pNp../.ppp../.P.p..", 'N', "30 01 41 03 43 34");

        [Test]
        public void Pawn_ForwardOneOnly_NotWhenBlocked()
        {
            AssertMoves("....../....../....../....../..P.../......", 'P', "22");
            AssertMoves("....../....../....../..p.../..P.../......", 'P', "");
            AssertMoves("....../....../....../..K.../..P.../......", 'P', "");
        }

        [Test]
        public void Pawn_CapturesDiagonalForwardOnly() =>
            AssertMoves("....../....../....../.p.p../.pPp../.p.p..", 'P', "12 22 32");

        [Test]
        public void EnemyPawn_MovesTowardRow0() =>
            AssertMoves("....../....../.P.P../..p.../.P.P../......", 'p', "11 21 31");

        [Test]
        public void Castle_ThreeEmpty_KingMovesTwo_RookBeside()
        {
            var s = Castle("....../....../....../....../....../K...R.", 4, 0);
            AssertCells(s, 2, 1);
        }

        [Test]
        public void Castle_TwoEmpty_LeftSide_KingBesideOldRookCell()
        {
            var s = Castle("....../....../....../....../....../.R..K.", 1, 0);
            AssertCells(s, 2, 3);
        }

        [Test]
        public void Castle_OneEmpty_KingMovesOne()
        {
            var s = Castle("....../....../....../....../....../.K.R..", 3, 0);
            AssertCells(s, 2, 1);
        }

        [Test]
        public void Castle_Adjacent_Swap()
        {
            var s = Castle("....../....../....../....../....../..RK..", 2, 0);
            AssertCells(s, 2, 3);
        }

        [Test]
        public void Castle_NotOnHomeRow_Illegal()
        {
            Assert.IsEmpty(Castles("....../....../....../....../K..R../......"), "hàng 1");
            Assert.IsEmpty(Castles("K..R../....../....../....../....../......"), "hàng đầu của địch");
            Assert.IsEmpty(Castles("....../....../....../....../...R../K....."), "khác hàng");
            var s = ChessTestData.Board(_data, "k..r../....../....../....../....../......");
            s.Side = (int)ChessSide.Enemy;
            Assert.AreEqual(1, Castles(s).Count, "địch nhập thành ở hàng 5");
        }

        [Test]
        public void Castle_Blocked_Illegal()
        {
            Assert.IsEmpty(Castles("....../....../....../....../....../K.P.R."), "quân mình chắn");
            Assert.IsEmpty(Castles("....../....../....../....../....../K.p.R."), "quân địch chắn");
            Assert.IsEmpty(Castles("....../....../....../....../....../K...r."), "Xe địch");
        }

        [Test]
        public void Castle_SecondTime_Illegal()
        {
            var s = Castle("k...r./....../....../....../....../K...R.", 4, 0);
            Assert.AreEqual(1, Castles(s).Count, "địch vẫn còn lượt nhập thành của mình");
            Play(s, ChessMoveKind.Move, 'k', 0, 4);
            Assert.IsEmpty(Castles(s));
        }

        [Test]
        public void Castle_AfterKingMovedAndReturned_StillLegal()
        {
            var s = ChessTestData.Board(_data, "k...../....../....../....../....../K...R.");
            Play(s, ChessMoveKind.Move, 'K', 0, 1);
            Play(s, ChessMoveKind.Move, 'k', 0, 4);
            Play(s, ChessMoveKind.Move, 'K', 0, 0);
            Play(s, ChessMoveKind.Move, 'k', 0, 5);
            Assert.AreEqual(1, Castles(s).Count);
        }

        [Test]
        public void Castle_StunnedRook_Illegal()
        {
            var s = ChessTestData.Board(_data, "....../....../....../....../....../K...R.");
            Find(s, 'R').Statuses.Add(new ChessStatus { Kind = (int)ChessEffectKind.Stun, TurnsLeft = 1 });
            Assert.IsEmpty(Castles(s));
        }

        [Test]
        public void LegalMoves_OrderIsStable()
        {
            var s = ChessTestData.Board(_data, "k...../....../..p.../....../.P..../K..R..");
            var keys = ChessRules.LegalMoves(_data, s).Select(m => ((m.PieceId * 10 + m.Kind) * 10 + m.Skill) * 100 + m.To).ToList();
            CollectionAssert.IsNotEmpty(keys);
            CollectionAssert.AreEqual(keys.OrderBy(k => k), keys);
            CollectionAssert.AllItemsAreUnique(keys);
        }

        [Test]
        public void Apply_IllegalMove_Throws_StateUnchanged()
        {
            var s = ChessTestData.Board(_data, "k...../....../....../....../....../K.....");
            var before = s.Checksum();
            var king = Find(s, 'K').Id;
            foreach (var bad in new[]
                     {
                         new ChessMove { PieceId = king, To = ChessBoard.Cell(3, 3) },
                         new ChessMove { PieceId = Find(s, 'k').Id, To = ChessBoard.Cell(0, 4) },
                         new ChessMove { PieceId = 99, To = 1 },
                         new ChessMove { PieceId = king, To = -1 },
                         new ChessMove { Kind = (int)ChessMoveKind.SkipExtra, PieceId = king },
                         new ChessMove { Kind = 9, PieceId = king, To = 1 },
                     })
                Assert.Throws<System.ArgumentException>(() => ChessRules.Apply(_data, s, bad, new List<ChessEvent>()), $"{bad.Kind}/{bad.PieceId}/{bad.To}");
            Assert.AreEqual(before, s.Checksum());
        }

        // Ô viết "cột hàng"; so cả thứ tự (ô tăng dần).
        private void AssertMoves(string rows, char letter, string expected)
        {
            var s = ChessTestData.Board(_data, rows);
            var p = Find(s, letter);
            s.Side = p.Side;
            var cells = ChessRules.LegalMoves(_data, s).Where(m => m.PieceId == p.Id && m.Kind == (int)ChessMoveKind.Move)
                .Select(m => $"{ChessBoard.Column(m.To)}{ChessBoard.Row(m.To)}");
            var sorted = expected.Split(' ').Where(c => c != "").OrderBy(c => c[1]).ThenBy(c => c[0]);
            Assert.AreEqual(string.Join(" ", sorted), string.Join(" ", cells));
        }

        private ChessState Castle(string rows, int rookColumn, int row)
        {
            var s = ChessTestData.Board(_data, rows);
            Play(s, ChessMoveKind.Castle, 'K', rookColumn, row);
            return s;
        }

        private void AssertCells(ChessState s, int kingColumn, int rookColumn)
        {
            Assert.AreEqual(ChessBoard.Cell(kingColumn, 0), Find(s, 'K').Cell, "Vua");
            Assert.AreEqual(ChessBoard.Cell(rookColumn, 0), Find(s, 'R').Cell, "Xe");
        }

        private List<ChessMove> Castles(string rows) => Castles(ChessTestData.Board(_data, rows));

        private List<ChessMove> Castles(ChessState s) =>
            ChessRules.LegalMoves(_data, s).Where(m => m.Kind == (int)ChessMoveKind.Castle).ToList();

        private void Play(ChessState s, ChessMoveKind kind, char letter, int column, int row) =>
            ChessRules.Apply(_data, s, new ChessMove { Kind = (int)kind, PieceId = Find(s, letter).Id, To = ChessBoard.Cell(column, row) }, new List<ChessEvent>());

        private static ChessPiece Find(ChessState s, char letter) => ChessTestData.Find(s, letter);
    }
}
