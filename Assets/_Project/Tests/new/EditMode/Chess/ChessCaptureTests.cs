using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Rules;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Ăn quân, sát thương, chỉ số theo cấp và luật đội hình (spec Trận cờ 3.1, 4.1, 4.2, 4.4).
    public class ChessCaptureTests
    {
        private GameData _data;
        private List<ChessEvent> _events;

        [SetUp]
        public void SetUp()
        {
            _data = ChessTestData.Data();
            _events = new List<ChessEvent>();
        }

        [Test]
        public void Capture_DefenderSurvives_CountersAndAttackerBounces()
        {
            var s = ChessTestData.Board(_data, "....../....../..k.../....../.N..../K.....");
            Move(s, 'N', 2, 3);
            Assert.AreEqual(267, Find(s, 'k').Hp);
            Assert.AreEqual(103, Find(s, 'N').Hp);
            Assert.AreEqual(ChessBoard.Cell(1, 1), Find(s, 'N').Cell);
            Assert.AreEqual("Struck Struck Bounced", Kinds());
            Assert.AreEqual((33, 15), (_events[0].Value, _events[1].Value));
        }

        [Test]
        public void Capture_DefenderDies_AttackerTakesCell_NoCounter()
        {
            var s = ChessTestData.Board(_data, "k...../....../..p.../....../.N..../K.....");
            Find(s, 'p').Hp = 33;
            Move(s, 'N', 2, 3);
            Assert.IsNull(Find(s, 'p'));
            Assert.AreEqual(118, Find(s, 'N').Hp);
            Assert.AreEqual(ChessBoard.Cell(2, 3), Find(s, 'N').Cell);
            Assert.AreEqual("Struck Died Moved", Kinds());
        }

        [Test]
        public void Capture_AttackerDiesFromCounter_OldCellEmpty()
        {
            var s = ChessTestData.Board(_data, "....../....../..k.../....../.N..../K.....");
            Find(s, 'N').Hp = 15;
            Move(s, 'N', 2, 3);
            Assert.IsNull(Find(s, 'N'));
            Assert.IsNull(s.Pieces.Find(p => p.Cell == ChessBoard.Cell(1, 1)));
            Assert.AreEqual((int)ChessResult.None, s.Result);
            Assert.AreEqual("Struck Struck Died", Kinds());
        }

        [Test]
        public void Damage_Crit_150Percent()
        {
            var s = ChessTestData.Board(_data, "....../....../..k.../....../.N..../K.....");
            s.NoCrit = false;
            Find(s, 'N').Crit = 100;
            Move(s, 'N', 2, 3);
            Assert.AreEqual(250, Find(s, 'k').Hp, "33 × 1,5 = 49,5 → 50");
            Assert.IsTrue(_events[0].Crit);
            Assert.IsFalse(_events[1].Crit, "Vua chí mạng 0%");
        }

        [Test]
        public void Counter_UsesBuffsOfBothSides()
        {
            var s = ChessTestData.Board(_data, "....../....../..k.../....../.N..../K.....");
            Find(s, 'k').Statuses.Add(new ChessStatus { Kind = (int)ChessEffectKind.AttackPercent, Value = 150, TurnsLeft = 2 });
            Find(s, 'N').Statuses.Add(new ChessStatus { Kind = (int)ChessEffectKind.TakenPercent, Value = 50, TurnsLeft = 2 });
            Move(s, 'N', 2, 3);
            Assert.AreEqual(118 - 11, Find(s, 'N').Hp, "15 × 1,5 × 0,5 = 11,25");
        }

        [Test]
        public void Damage_EveryStrikeDrawsOneNumber_EvenAtZeroCrit()
        {
            var s = ChessTestData.Board(_data, "....../....../..k.../....../.N..../K.....");
            Find(s, 'N').Crit = 0;
            var expected = s.Random;
            ChessRandom.Next(ref expected, 100);
            ChessRandom.Next(ref expected, 100);
            Move(s, 'N', 2, 3);
            Assert.AreEqual(expected, s.Random);
        }

        [Test]
        public void Random_SeedZero_StillRandom()
        {
            uint state = 0;
            var drawn = Enumerable.Range(0, 20).Select(_ => ChessRandom.Next(ref state, 100)).ToList();
            Assert.Greater(drawn.Distinct().Count(), 5);
            Assert.That(drawn, Has.All.InRange(0, 99));
        }

        [Test]
        public void Damage_Minimum1()
        {
            var s = ChessTestData.Board(_data, "....../....../..k.../....../.N..../K.....");
            Find(s, 'N').Attack = 1;
            Find(s, 'k').Statuses.Add(new ChessStatus { Kind = (int)ChessEffectKind.TakenPercent, Value = 10, TurnsLeft = 2 });
            Move(s, 'N', 2, 3);
            Assert.AreEqual(299, Find(s, 'k').Hp);
        }

        [Test]
        public void Damage_IntegerRounding_MultipliesInAppliedOrder()
        {
            // 7 × 150% × 150% × 60% = 9,45 → 9; làm tròn từng bước: 11 → 17 → 10.
            var s = ChessTestData.Board(_data, "....../....../..k.../....../.N..../K.....");
            var n = Find(s, 'N');
            n.Attack = 7;
            n.Statuses.Add(new ChessStatus { Kind = (int)ChessEffectKind.AttackPercent, Value = 150, TurnsLeft = 2 });
            n.Statuses.Add(new ChessStatus { Kind = (int)ChessEffectKind.AttackPercent, Value = 150, TurnsLeft = 2 });
            Find(s, 'k').Statuses.Add(new ChessStatus { Kind = (int)ChessEffectKind.TakenPercent, Value = 60, TurnsLeft = 2 });
            Move(s, 'N', 2, 3);
            Assert.AreEqual(291, Find(s, 'k').Hp);
        }

        [Test]
        public void Stats_Level5Star1_Plus18Percent_HpAttackOnly()
        {
            var team = new[] { ChessTestData.Place(ChessClass.King, 0, 0), ChessTestData.Place(ChessClass.Knight, 1, 0, 5, 1) };
            var stage = new StageData { Enemies = { ChessTestData.Enemy(ChessClass.King, 0, 5, 5) } };
            var s = ChessRules.Create(_data, stage, team, 7);
            var n = Find(s, 'N');
            Assert.AreEqual((139, 139, 39, 25), (n.MaxHp, n.Hp, n.Attack, n.Crit), "118 × 1,18 = 139,24; 33 × 1,18 = 38,94");
            Assert.AreEqual((300, 15), (Find(s, 'K').MaxHp, Find(s, 'K').Attack));
            Assert.AreEqual((324, 16), (Find(s, 'k').MaxHp, Find(s, 'k').Attack), "địch cấp 5, không sao");
            Assert.AreEqual("0,0,0,2", string.Join(",", n.Cooldowns));
            Assert.AreEqual((7u, (int)ChessSide.Player, 0), (s.Random, s.Side, s.TurnsUsed));
        }

        [Test]
        public void CheckFormation_KingQueenRookBishopKnight_Valid() =>
            AssertFormation(ChessFormationError.None, P(ChessClass.King, 0, 0), P(ChessClass.Queen, 1, 0), P(ChessClass.Rook, 2, 0), P(ChessClass.Bishop, 3, 0), P(ChessClass.Knight, 4, 1));

        [Test]
        public void CheckFormation_NoKing() =>
            AssertFormation(ChessFormationError.NoKing, P(ChessClass.Rook, 0, 0), P(ChessClass.Pawn, 1, 0));

        [Test]
        public void CheckFormation_TooManyKings() =>
            AssertFormation(ChessFormationError.TooManyKings, P(ChessClass.King, 0, 0), Extra(ChessClass.King, 1));

        [Test]
        public void CheckFormation_TooManyQueens() =>
            AssertFormation(ChessFormationError.TooManyQueens, P(ChessClass.King, 0, 0), P(ChessClass.Queen, 2, 0), Extra(ChessClass.Queen, 1));

        [Test]
        public void CheckFormation_TooManySlots() =>
            AssertFormation(ChessFormationError.TooManySlots, P(ChessClass.King, 0, 0), P(ChessClass.Queen, 1, 0), P(ChessClass.Rook, 2, 0),
                P(ChessClass.Bishop, 3, 0), P(ChessClass.Knight, 4, 0), P(ChessClass.Pawn, 5, 0));

        [Test]
        public void CheckFormation_TooFewPieces() => AssertFormation(ChessFormationError.TooFewPieces, P(ChessClass.King, 0, 0));

        [Test]
        public void CheckFormation_DuplicateCharacter() =>
            AssertFormation(ChessFormationError.DuplicateCharacter, P(ChessClass.King, 0, 0), P(ChessClass.Pawn, 1, 0), P(ChessClass.Pawn, 2, 0));

        [Test]
        public void CheckFormation_BadCell()
        {
            AssertFormation(ChessFormationError.BadCell, P(ChessClass.King, 0, 0), P(ChessClass.Pawn, 0, 2));
            AssertFormation(ChessFormationError.BadCell, P(ChessClass.King, 0, 0), P(ChessClass.Pawn, 0, 0));
            AssertFormation(ChessFormationError.BadCell, P(ChessClass.King, 0, 0), new ChessPlacement { CharacterId = "pawn", Cell = -1 });
        }

        [Test]
        public void CheckFormation_UnknownCharacter()
        {
            AssertFormation(ChessFormationError.UnknownCharacter, P(ChessClass.King, 0, 0), new ChessPlacement { CharacterId = "ghost", Cell = 1 });
            AssertFormation(ChessFormationError.UnknownCharacter, P(ChessClass.King, 0, 0), null);
            Assert.AreEqual(ChessFormationError.NoKing, ChessRules.CheckFormation(_data, null));
            _data.Characters.Add(new CharacterData { Id = "no_class" });
            AssertFormation(ChessFormationError.UnknownCharacter, P(ChessClass.King, 0, 0), new ChessPlacement { CharacterId = "no_class", Cell = 1 });
        }

        private static ChessPlacement P(ChessClass c, int column, int row) => ChessTestData.Place(c, column, row);

        // Nhân vật khác cùng class, để không vướng luật trùng nhân vật.
        private ChessPlacement Extra(ChessClass c, int cell)
        {
            _data.Characters.Add(new CharacterData { Id = "extra", ChessClass = (int)c, Hp = 1, Attack = 1 });
            return new ChessPlacement { CharacterId = "extra", Cell = cell, Level = 1 };
        }

        private void AssertFormation(ChessFormationError expected, params ChessPlacement[] team) =>
            Assert.AreEqual(expected, ChessRules.CheckFormation(_data, team));

        private string Kinds() => string.Join(" ", _events.Select(e => (ChessEventKind)e.Kind));

        private void Move(ChessState s, char letter, int column, int row) =>
            ChessRules.Apply(_data, s, new ChessMove { PieceId = Find(s, letter).Id, To = ChessBoard.Cell(column, row) }, _events);

        private static ChessPiece Find(ChessState s, char letter) => ChessTestData.Find(s, letter);
    }
}
