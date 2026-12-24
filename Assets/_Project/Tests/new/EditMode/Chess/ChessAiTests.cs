using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Rules;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // AI địch mức Dễ và Vừa (spec Trận cờ 5.3).
    public class ChessAiTests
    {
        private readonly GameData _data = ChessTestData.Data();

        [Test]
        public void Choose_AlwaysLegal_200RandomPositions()
        {
            uint random = 11;
            var checkedPositions = 0;
            for (uint seed = 1; checkedPositions < 200; seed++)
            {
                var s = ChessTestData.Start(_data, seed);
                while (s.Result == (int)ChessResult.None && checkedPositions < 200)
                {
                    var legal = ChessRules.LegalMoves(_data, s);
                    if (ChessRandom.Next(ref random, 4) == 0)
                    {
                        CollectionAssert.Contains(legal, ChessAi.Choose(_data, s, checkedPositions % 2), $"seed {seed}, thế {checkedPositions}");
                        checkedPositions++;
                    }
                    ChessRules.Apply(_data, s, legal[ChessRandom.Next(ref random, legal.Count)], null);
                }
            }
        }

        [Test]
        public void Normal_KillsKingWhenPossible()
        {
            // Xe ăn được Hậu còn đầy máu hoặc hạ được Vua: phải hạ Vua.
            var s = Board("k...../....../r....Q/....../....../K.....");
            Find(s, 'K').Hp = 5;
            var m = ChessAi.Choose(_data, s, (int)ChessAiLevel.Normal);
            ChessRules.Apply(_data, s, m, null);
            Assert.AreEqual((int)ChessResult.Lost, s.Result);
        }

        [Test]
        public void Normal_PlayerSide_KillsKingToo()
        {
            var s = Board("k...../....../R....q/....../....../K.....");
            s.Side = (int)ChessSide.Player;
            Find(s, 'k').Hp = 5;
            ChessRules.Apply(_data, s, ChessAi.Choose(_data, s, (int)ChessAiLevel.Normal), null);
            Assert.AreEqual((int)ChessResult.Won, s.Result);
        }

        [Test]
        public void Normal_LooksPastExtraMove()
        {
            // Hậu địch chỉ chạm được Vua người chơi ở nước thứ hai của Lướt đôi.
            var s = Board("k...../....../....q./....../....../..K...");
            var queen = Find(s, 'q');
            queen.Cooldowns = new[] { 9, 9, 0, 9 };
            Find(s, 'K').Hp = 5;
            Assert.IsFalse(ChessRules.LegalMoves(_data, s).Any(x => x.PieceId == queen.Id && x.Kind == 0 && x.To == Find(s, 'K').Cell), "một nước thường không tới");
            for (var i = 0; i < 2; i++) ChessRules.Apply(_data, s, ChessAi.Choose(_data, s, (int)ChessAiLevel.Normal), null);
            Assert.AreEqual((int)ChessResult.Lost, s.Result);
        }

        [Test]
        public void Normal_SameState_SameMove()
        {
            var s = ChessTestData.Start(_data, 5);
            var first = ChessAi.Choose(_data, s, (int)ChessAiLevel.Normal);
            Assert.AreEqual(first, ChessAi.Choose(_data, s.Clone(), (int)ChessAiLevel.Normal));
            s.Random = 999;
            Assert.AreEqual(first, ChessAi.Choose(_data, s, (int)ChessAiLevel.Normal), "Vừa không phụ thuộc số ngẫu nhiên, kể cả chí mạng sắp tới");
        }

        [Test]
        public void Choose_DoesNotChangeState()
        {
            var s = ChessTestData.Start(_data, 5);
            var before = s.Checksum();
            foreach (var level in new[] { (int)ChessAiLevel.Easy, (int)ChessAiLevel.Normal }) ChessAi.Choose(_data, s, level);
            Assert.AreEqual(before, s.Checksum());
            Assert.IsFalse(s.NoCrit);
        }

        [Test]
        public void Easy_SometimesDiffersFromNormal()
        {
            var s = Board("k.r.../...p../....../....../..P.../K....R");
            var normal = ChessAi.Choose(_data, s, (int)ChessAiLevel.Normal);
            var same = 0;
            for (uint seed = 1; seed <= 100; seed++)
            {
                s.Random = seed * 7919;
                if (ChessAi.Choose(_data, s, (int)ChessAiLevel.Easy).Equals(normal)) same++;
            }
            Assert.That(same, Is.InRange(1, 90));
        }

        [Test]
        public void Easy_StillTakesTheWin()
        {
            var s = Board("k...../....../r....Q/....../....../K.....");
            Find(s, 'K').Hp = 5;
            for (uint seed = 1; seed <= 20; seed++)
            {
                var copy = s.Clone();
                copy.Random = seed * 7919;
                ChessRules.Apply(_data, copy, ChessAi.Choose(_data, copy, (int)ChessAiLevel.Easy), null);
                Assert.AreEqual((int)ChessResult.Lost, copy.Result, $"seed {seed}");
            }
        }

        [Test]
        public void Ai_AdvancesTowardKing_WithinTenMoves()
        {
            foreach (ChessAiLevel level in System.Enum.GetValues(typeof(ChessAiLevel)))
            {
                var s = Board("k....r/....../....../....../....../K.....");
                var start = Distance(s);
                var closest = start;
                for (var i = 0; i < 10 && s.Result == (int)ChessResult.None; i++)
                {
                    ChessRules.Apply(_data, s, ChessAi.Choose(_data, s, (int)level), null);
                    closest = System.Math.Min(closest, Distance(s));
                    // Vua người chơi đứng yên: trả lượt ngay cho địch.
                    s.Side = (int)ChessSide.Enemy;
                }
                Assert.Less(closest, start, $"{level}");
                Assert.LessOrEqual(closest, 2, $"{level}");
            }
        }

        // Chưa ai đánh thì s.Random đứng yên: điểm ngẫu nhiên phải khác nhau mỗi lượt, nếu không địch đi qua đi lại tới hết trận.
        [Test]
        public void Easy_NobodyStrikes_StillComesAndFights()
        {
            var passive = new List<uint>();
            for (uint seed = 1; seed <= 60; seed++)
            {
                var s = Board("k...../..p.../....../....../....../K....R");
                s.Side = (int)ChessSide.Player;
                s.Random = seed * 2654435761;
                var before = s.Random;
                // Người chơi chỉ đưa Vua qua lại giữa hai ô.
                while (s.Result == (int)ChessResult.None && s.Random == before)
                {
                    if (s.Side == (int)ChessSide.Player)
                    {
                        var king = Find(s, 'K');
                        var to = ChessBoard.Cell(king.Cell == 0 ? 1 : 0, 0);
                        ChessRules.Apply(_data, s, new ChessMove { PieceId = king.Id, To = to }, null);
                    }
                    else ChessRules.Apply(_data, s, ChessAi.Choose(_data, s, (int)ChessAiLevel.Easy), null);
                }
                if (s.Random == before) passive.Add(seed);
            }
            Assert.IsEmpty(passive, "seed mà địch không đánh đòn nào suốt trận");
        }

        // Hạ Hậu là chắc ăn; hạ Vua chỉ được khi chí mạng. AI không được biết trước đòn nào sẽ chí mạng.
        [Test]
        public void Normal_DoesNotForeseeCrit()
        {
            var s = Board("k...../....../r....Q/....../....../K.....");
            s.NoCrit = false;
            Find(s, 'r').Crit = 50;
            Find(s, 'K').Hp = 40;
            Find(s, 'Q').Hp = 20;
            for (uint seed = 1; seed <= 50; seed++)
            {
                s.Random = seed * 2654435761;
                Assert.AreEqual(Find(s, 'Q').Cell, ChessAi.Choose(_data, s, (int)ChessAiLevel.Normal).To, $"seed {seed}");
            }
        }

        // Chiêu quanh mình dùng được cả khi không trúng ai; AI không được phí lượt vào đó.
        [Test]
        public void Choose_NeverWastesAroundSkill()
        {
            var used = 0;
            for (uint seed = 1; seed <= 60; seed++)
            {
                var s = ChessTestData.Start(_data, seed);
                while (s.Result == (int)ChessResult.None)
                {
                    var m = ChessAi.Choose(_data, s, (int)(seed % 2));
                    var p = s.Pieces.Find(x => x.Id == m.PieceId);
                    if (m.Kind == (int)ChessMoveKind.Skill && m.Skill == ChessRules.UltimateIndex && (p.Class == (int)ChessClass.Rook || p.Promoted))
                    {
                        var c = _data.Characters.Find(x => x.Id == p.CharacterId);
                        var cells = ChessRules.AreaCells(p.Promoted ? c.Promotion.Ultimate : c.Ultimate, p.Cell, m.To);
                        Assert.IsTrue(s.Pieces.Any(q => q.Side != p.Side && cells.Contains(q.Cell)), $"seed {seed}, lượt {s.TurnsUsed}");
                        used++;
                    }
                    ChessRules.Apply(_data, s, m, null);
                }
            }
            Assert.Greater(used, 20, "phải có đủ lần dùng để test có nghĩa");
        }

        // Vua bị vây bởi quân mình đang choáng, chỉ còn Càn quét: không trúng ai thì vẫn phải dùng, vì không có nút bỏ lượt.
        [Test]
        public void Choose_OnlyWastedSkillLeft_UsesIt()
        {
            var data = ChessTestData.Data();
            data.Characters[0].Skills.Clear();
            data.Characters[0].Ultimate = data.Characters[2].Ultimate;
            var s = ChessTestData.Board(data, "kp..../pp..../....../....../....../.....K");
            s.Side = (int)ChessSide.Enemy;
            foreach (var p in s.Pieces.Where(p => p.Class == (int)ChessClass.Pawn))
                p.Statuses.Add(new ChessStatus { Kind = (int)ChessEffectKind.Stun, TurnsLeft = 1 });
            var m = ChessAi.Choose(data, s, (int)ChessAiLevel.Normal);
            Assert.AreEqual(((int)ChessMoveKind.Skill, Find(s, 'k').Id), (m.Kind, m.PieceId));
        }

        private static int Distance(ChessState s) =>
            Find(s, 'r') == null ? 0 : ChessBoard.Distance(Find(s, 'r').Cell, Find(s, 'K').Cell);

        // Tới lượt địch.
        private ChessState Board(string rows)
        {
            var s = ChessTestData.Board(_data, rows);
            s.Side = (int)ChessSide.Enemy;
            return s;
        }

        private static ChessPiece Find(ChessState s, char letter) => ChessTestData.Find(s, letter);
    }
}
