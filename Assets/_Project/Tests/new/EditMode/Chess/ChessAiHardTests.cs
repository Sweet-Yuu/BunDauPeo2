using System.Linq;
using BunDauPeo.Rules;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // AI Khó của nút Auto (spec Trận cờ 5.3): nhìn trước ba nước, mọi máy ra cùng một nước.
    public class ChessAiHardTests
    {
        private const int Hard = (int)ChessAiLevel.Hard;

        private readonly GameData _data = ChessTestData.Data();

        private ChessState Board(string rows, ChessSide side)
        {
            var s = ChessTestData.Board(_data, rows);
            s.Side = (int)side;
            return s;
        }

        [Test]
        public void Hard_AlwaysLegal_RandomPositions()
        {
            uint random = 11;
            var checkedPositions = 0;
            for (uint seed = 1; checkedPositions < 60; seed++)
            {
                var s = ChessTestData.Start(_data, seed);
                while (s.Result == (int)ChessResult.None && checkedPositions < 60)
                {
                    var legal = ChessRules.LegalMoves(_data, s);
                    if (ChessRandom.Next(ref random, 8) == 0)
                    {
                        CollectionAssert.Contains(legal, ChessAi.Choose(_data, s, Hard), $"seed {seed}, thế {checkedPositions}");
                        checkedPositions++;
                    }
                    ChessRules.Apply(_data, s, legal[ChessRandom.Next(ref random, legal.Count)], null);
                }
            }
        }

        [Test]
        public void Hard_KillsKingWhenPossible()
        {
            foreach (var side in new[] { ChessSide.Player, ChessSide.Enemy })
            {
                var rows = side == ChessSide.Player ? "k...../....../R....q/....../....../K....." : "k...../....../r....Q/....../....../K.....";
                var s = Board(rows, side);
                ChessTestData.Find(s, side == ChessSide.Player ? 'k' : 'K').Hp = 5;
                ChessRules.Apply(_data, s, ChessAi.Choose(_data, s, Hard), null);
                Assert.AreEqual((int)(side == ChessSide.Player ? ChessResult.Won : ChessResult.Lost), s.Result);
            }
        }

        [Test]
        public void Hard_WinsNow_NotLater()
        {
            // Vua địch choáng nên nước nào của mình rồi cũng hạ được nó ở lần đi sau; nước đó đứng trước trong LegalMoves.
            var s = Board("k...../....../R...../....../....../K.....", ChessSide.Player);
            foreach (var p in s.Pieces) p.Cooldowns = new[] { 9, 9, 9, 9 };
            var king = ChessTestData.Find(s, 'k');
            king.Hp = 1;
            king.Statuses.Add(new ChessStatus { Kind = (int)ChessEffectKind.Stun, TurnsLeft = 5 });
            Assert.AreNotEqual(king.Cell, ChessRules.LegalMoves(_data, s)[0].To);
            ChessRules.Apply(_data, s, ChessAi.Choose(_data, s, Hard), null);
            Assert.AreEqual((int)ChessResult.Won, s.Result);
        }

        [Test]
        public void Hard_SkipsWastedSkill()
        {
            // Mọi ô Vua bước tới đều bị Xe địch bắt. Tung Càn quét vào chỗ trống thì đứng yên được, nhưng đó là nước phí nên không được chọn.
            var data = ChessTestData.Data();
            data.Characters[0].Skills.Clear();
            data.Characters[0].Ultimate = data.Characters[2].Ultimate;
            var s = ChessTestData.Board(data, ".r...k/....../....../....../.....r/K.....");
            foreach (var p in s.Pieces) p.Cooldowns = new[] { 9, 9, 9, 9 };
            var king = ChessTestData.Find(s, 'K');
            king.Hp = 1;
            king.Cooldowns = new int[4];
            Assert.IsTrue(ChessRules.LegalMoves(data, s).Any(m => m.Kind == (int)ChessMoveKind.Skill), "chiêu quanh mình luôn dùng được");
            Assert.AreEqual((int)ChessMoveKind.Move, ChessAi.Choose(data, s, Hard).Kind);
        }

        [Test]
        public void Hard_AvoidsMoveThatLosesKingNextReply()
        {
            // Tốt mình đang chắn Xe địch nhắm Vua còn 5 máu; chéo bên phải có Tốt địch để ăn. Vừa ham ăn, Khó phải giữ Vua.
            var s = Board("k..r../....p./...P../....../....../...K..", ChessSide.Player);
            foreach (var p in s.Pieces) p.Cooldowns = new[] { 9, 9, 9, 9 };
            ChessTestData.Find(s, 'K').Hp = 5;
            ChessTestData.Find(s, 'p').Hp = 1;
            Assert.IsTrue(LosesKing(s, ChessAi.Choose(_data, s, (int)ChessAiLevel.Normal)), "thế thử phải là bẫy với mức Vừa");
            Assert.IsFalse(LosesKing(s, ChessAi.Choose(_data, s, Hard)));
        }

        private bool LosesKing(ChessState before, ChessMove move)
        {
            var s = before.Clone();
            ChessRules.Apply(_data, s, move, null);
            return s.Result == (int)ChessResult.None && ChessRules.LegalMoves(_data, s).Any(reply =>
            {
                var next = s.Clone();
                ChessRules.Apply(_data, next, reply, null);
                return next.Result == (int)ChessResult.Lost;
            });
        }

        [Test]
        public void Hard_SameState_SameMove()
        {
            for (uint seed = 1; seed <= 5; seed++)
            {
                var s = ChessTestData.Start(_data, seed);
                var first = ChessAi.Choose(_data, s, Hard);
                Assert.AreEqual(first, ChessAi.Choose(_data, s.Clone(), Hard));
                s.Random = 999;
                Assert.AreEqual(first, ChessAi.Choose(_data, s, Hard), "không phụ thuộc số ngẫu nhiên, kể cả chí mạng sắp tới");
            }
        }

        [Test]
        public void Hard_DoesNotChangeState()
        {
            var s = ChessTestData.Start(_data, 5);
            var before = s.Checksum();
            ChessAi.Choose(_data, s, Hard);
            Assert.AreEqual(before, s.Checksum());
            Assert.IsFalse(s.NoCrit);
        }

        [Test]
        public void Hard_ExtraMove_ReturnsLegal()
        {
            // Hậu còn nợ lần đi thứ hai của Lướt đôi: chỉ được đi tiếp chính nó, và phải hạ Vua nếu với tới.
            var s = Board("..k.../....../....Q./....../....../K.....", ChessSide.Player);
            var queen = ChessTestData.Find(s, 'Q');
            ChessTestData.Find(s, 'k').Hp = 5;
            s.ExtraMovePieceId = queen.Id;
            var move = ChessAi.Choose(_data, s, Hard);
            CollectionAssert.Contains(ChessRules.LegalMoves(_data, s), move);
            Assert.AreEqual(queen.Id, move.PieceId);
            ChessRules.Apply(_data, s, move, null);
            Assert.AreEqual((int)ChessResult.Won, s.Result);
        }

        [Test]
        public void HardParity_10Games_ChecksumMatches() =>
            Assert.AreEqual(ChessTestData.HardParityExpected, ChessTestData.HardParityChecksum(), ChessTestData.HardParityHelp);
    }
}
