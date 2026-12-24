using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Rules;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // 24 chiêu và Ulti phong cấp (spec Trận cờ 3.2, 4.2). Use() kiểm luôn CD sau khi dùng.
    public class ChessSkillTests
    {
        private readonly GameData _data = ChessTestData.Data();
        private readonly List<ChessEvent> _events = new List<ChessEvent>();

        [SetUp]
        public void SetUp() => _events.Clear();

        // ---- Vua ----

        [Test]
        public void Rally_Range2_AllyOrSelf_Attack150()
        {
            var s = Board("k...../....../...N../..B.../....../K...R.");
            Assert.AreEqual("00 22", Targets(s, 'K', 0), "Vua, Tượng cách 2 ô chéo; Mã cách 3 và Xe cách 4 thì không");
            Use(s, 'K', 0, 2, 2, 3);
            AssertStatus(s, 'B', ChessEffectKind.AttackPercent, 150);
        }

        [Test]
        public void Rally_Stacks_225Percent()
        {
            var s = Board("k...../....../..r.../....../.N..../K.....");
            Use(s, 'K', 0, 1, 1, 3);
            Step(s, 'k', 1, 5);
            Find(s, 'K').Cooldowns[0] = 0;
            Use(s, 'K', 0, 1, 1, 3);
            Step(s, 'k', 0, 5);
            Step(s, 'N', 2, 3);
            Assert.AreEqual(170 - 74, Find(s, 'r').Hp, "33 × 1,5 × 1,5 = 74,25");
        }

        [Test]
        public void Fortress_IncludesKing_3x3Only()
        {
            var s = Board("k...../....../....../...N../.pB.../.KR.P.");
            Use(s, 'K', 1, 1, 0, 4);
            foreach (var letter in "KBR") AssertStatus(s, letter, ChessEffectKind.TakenPercent, 60);
            foreach (var letter in "NPp") Assert.IsEmpty(Find(s, letter).Statuses, $"{letter}");
        }

        [Test]
        public void StepBack_MovesLikeKnight()
        {
            var s = Board("k...../....../....../....../PP..../KP....");
            Assert.AreEqual("21 12", Targets(s, 'K', 2));
            Use(s, 'K', 2, 1, 2, 3);
            Assert.AreEqual(ChessBoard.Cell(1, 2), Find(s, 'K').Cell);
        }

        [Test]
        public void Command_ReducesUltimateToo_NotSelf()
        {
            var s = Board("k....R/....../....../....../....../K.....");
            Find(s, 'R').Cooldowns = new[] { 4, 2, 5, 7 };
            Assert.AreEqual("55", Targets(s, 'K', 3));
            Use(s, 'K', 3, 5, 5, 6);
            Assert.AreEqual("0,0,1,3", string.Join(",", Find(s, 'R').Cooldowns), "giảm 3, rồi cuối nước giảm 1 như mọi chiêu của bên mình");
        }

        // ---- Hậu ----

        [Test]
        public void Pierce_BlockedByPiece()
        {
            var s = Board("k...../....../p..p../....../.P..../Q..r.K");
            Assert.AreEqual("30 03", Targets(s, 'Q', 0), "chéo bị Tốt mình chắn");
            Use(s, 'Q', 0, 3, 0, 3);
            Assert.AreEqual(170 - 24, Find(s, 'r').Hp);
            Assert.AreEqual("10", Targets(Board("k...../....../....../....../....../Qpr..K"), 'Q', 0), "Xe đứng sau Tốt");
            Assert.AreEqual("", Targets(Board("k...../..p.../....../....../....../Q...rK"), 'Q', 0), "ngoài tầm");
        }

        [Test]
        public void Momentum_Self_Attack150()
        {
            var s = Board("k...../....../....../....../....../Q....K");
            Assert.AreEqual("00", Targets(s, 'Q', 1));
            Use(s, 'Q', 1, 0, 0, 4);
            AssertStatus(s, 'Q', ChessEffectKind.AttackPercent, 150);
        }

        [Test]
        public void DoubleDash_FirstMoveCaptured_NoSecond()
        {
            var s = Board("k...../....../....../Q..r../....../.....K");
            Use(s, 'Q', 2, 3, 2, 4);
            Assert.AreEqual((0, (int)ChessSide.Enemy), (s.ExtraMovePieceId, s.Side), "Xe còn sống nhưng đã vào đánh");
        }

        [Test]
        public void DoubleDash_SecondMayCapture()
        {
            var s = Board("k...../....../....../Q...../....../..p..K");
            Do(s, 'Q', ChessMoveKind.Skill, 2, 2, 2);
            Assert.AreEqual((Find(s, 'Q').Id, (int)ChessSide.Player), (s.ExtraMovePieceId, s.Side));
            Step(s, 'Q', 2, 0);
            Assert.AreEqual((70 - 40, 0, (int)ChessSide.Enemy), (Find(s, 'p').Hp, s.ExtraMovePieceId, s.Side));
            Assert.AreEqual(4, Find(s, 'Q').Cooldowns[2]);
        }

        [Test]
        public void DoubleDash_SkipExtra_EndsTurn()
        {
            var s = Board("k...../....../....../Q...../....../.....K");
            Do(s, 'Q', ChessMoveKind.Skill, 2, 2, 2);
            Do(s, 'Q', ChessMoveKind.SkipExtra, 0, 2, 2);
            Assert.AreEqual(((int)ChessSide.Enemy, ChessBoard.Cell(2, 2), 4), (s.Side, Find(s, 'Q').Cell, Find(s, 'Q').Cooldowns[2]));
        }

        [Test]
        public void BladeStorm_Cross_90Percent_NotAllies()
        {
            var s = Board("k...../...r../..nBb./...p../....../Q....K");
            Use(s, 'Q', 3, 3, 3, 7);
            Assert.AreEqual((170 - 36, 118 - 36, 100 - 36, 70 - 36, 100),
                (Find(s, 'r').Hp, Find(s, 'n').Hp, Find(s, 'b').Hp, Find(s, 'p').Hp, Find(s, 'B').Hp));
            Assert.AreEqual("32 23 33 43 34", Cells(ChessRules.AreaCells(_data.Characters[1].Ultimate, 0, ChessBoard.Cell(3, 3))));
        }

        // ---- Xe ----

        [Test]
        public void Shelter_IgnoresBlockers()
        {
            var s = Board("k.B.../....../..p.../....../.N..../..R.PK");
            Assert.AreEqual("20 40 50 25", Targets(s, 'R', 0), "cùng hàng hoặc cột, kể cả chính Xe; Mã ở ô chéo thì không");
            Use(s, 'R', 0, 2, 5, 4);
            AssertStatus(s, 'B', ChessEffectKind.TakenPercent, 50);
        }

        [Test]
        public void Ram_Adjacent_50Percent_Stuns()
        {
            var s = Board("k...../....../....../..n.../.R.b../p....K");
            Assert.AreEqual("00 22", Targets(s, 'R', 1));
            Use(s, 'R', 1, 2, 2, 5);
            Assert.AreEqual(118 - 15, Find(s, 'n').Hp, "14,5 → 15");
            AssertStatus(s, 'n', ChessEffectKind.Stun, 0, 1);
        }

        [Test]
        public void DiagonalGlide_Max2_Blocked()
        {
            var s = Board("k...../....P./p...../....../..R.../...p.K");
            Assert.AreEqual("10 30 12 32 03 43", Targets(s, 'R', 2));
            Use(s, 'R', 2, 4, 3, 3);
            Assert.AreEqual(ChessBoard.Cell(4, 3), Find(s, 'R').Cell);
        }

        [Test]
        public void Sweep_HitsThroughPieces_NotAllies()
        {
            var s = Board("k.r.../..n.../..P.../b.RPp./.p..../.....K");
            Use(s, 'R', 3, 2, 2, 7);
            Assert.AreEqual((170 - 17, 118 - 17, 100 - 17, 70), (Find(s, 'r').Hp, Find(s, 'n').Hp, Find(s, 'b').Hp, Find(s, 'P').Hp));
            Assert.AreEqual("70 53", string.Join(" ", s.Pieces.Where(p => p.Side == 1 && p.Class == (int)ChessClass.Pawn).Select(p => p.Hp)), "Tốt chéo không trúng");
        }

        [Test]
        public void Sweep_KillingOne_StillHitsTheRest()
        {
            var s = Board("k...../....../..b.../..n.../..R.pp/..r..K");
            Find(s, 'r').Hp = 1;
            Find(s, 'n').Hp = 1;
            Use(s, 'R', 3, 2, 1, 7);
            Assert.AreEqual("83 53 53", string.Join(" ", new[] { Find(s, 'b') }.Concat(s.Pieces.Where(p => p.Side == 1 && p.Class == (int)ChessClass.Pawn)).Select(p => p.Hp)));
            Assert.IsNull(Find(s, 'r'));
            Assert.IsNull(Find(s, 'n'));
        }

        // ---- Tượng ----

        [Test]
        public void Mend_Range2_15Percent()
        {
            var s = Board("k...../....../...R../..N.../....../B....K");
            Assert.AreEqual("00 22", Targets(s, 'B', 0));
            Find(s, 'N').Hp = 50;
            Use(s, 'B', 0, 2, 2, 4);
            Assert.AreEqual(50 + 18, Find(s, 'N').Hp, "118 × 15% = 17,7");
        }

        [Test]
        public void Curse_DiagonalOnly_150Percent()
        {
            var s = Board("k....r/....n./....../....../....../B.p..K");
            Assert.AreEqual("44", Targets(s, 'B', 1), "Tốt cùng hàng không được; Xe cách 5 ô và bị chắn");
            Assert.AreEqual("", Targets(Board("k....r/....../....../....../....../B....K"), 'B', 1), "5 ô là quá tầm");
            Assert.AreEqual("11", Targets(Board("k...../....../...n../....../.p..../B....K"), 'B', 1), "bị Tốt chắn");
            Use(s, 'B', 1, 4, 4, 4);
            AssertStatus(s, 'n', ChessEffectKind.TakenPercent, 150);
        }

        [Test]
        public void StraightGlide_Max2()
        {
            var s = Board("k...../....../....../....../P...../B....K");
            Assert.AreEqual("10 20", Targets(s, 'B', 2));
            Use(s, 'B', 2, 2, 0, 3);
            Assert.AreEqual(ChessBoard.Cell(2, 0), Find(s, 'B').Cell);
        }

        [Test]
        public void Smite_NoDamage_HealsAlliesOnly_NotAboveMax()
        {
            var s = Board("k...../..N.../.pR.../....../....../B....K");
            Assert.AreEqual("00 10 40 01 11 41", Targets(Board("k...../....../....../....../....../B....K"), 'B', 3), "tối đa 4 ô, chọn được cả ô trống cạnh quân mình");
            foreach (var p in s.Pieces) p.Hp = 60;
            Find(s, 'N').Hp = 100;
            Use(s, 'B', 3, 2, 3, 7);
            Assert.AreEqual((60 + 68, 118, 60, 60), (Find(s, 'R').Hp, Find(s, 'N').Hp, Find(s, 'p').Hp, Find(s, 'B').Hp));
            Assert.AreEqual(18, _events.Single(e => e.Kind == (int)ChessEventKind.Healed && e.PieceId == Find(s, 'N').Id).Value, "ghi đúng phần hồi thật");
            Assert.IsFalse(_events.Any(e => e.Kind == (int)ChessEventKind.Struck));
        }

        // ---- Mã ----

        [Test]
        public void Stomp_Adjacent_80Percent()
        {
            var s = Board("k...../....../....../r.p.../.N.p../.....K");
            Assert.AreEqual("02 22", Targets(s, 'N', 0));
            Use(s, 'N', 0, 0, 2, 3);
            Assert.AreEqual(170 - 26, Find(s, 'r').Hp);
        }

        [Test]
        public void Stalk_Self_Crit50()
        {
            var s = Board("k...../....../....../....../.N..../.....K");
            Use(s, 'N', 1, 1, 1, 4);
            AssertStatus(s, 'N', ChessEffectKind.CritBonus, 50);
        }

        [Test]
        public void KnightDash_PassesOverPieces_RookDashDoesNot()
        {
            const string rows = "k...../....../P...../p...../P...../{0}Pp..K";
            Assert.AreEqual("20 30 02", Targets(Board(string.Format(rows, "N")), 'N', 2), "qua quân mình và địch, tối đa 3 ô, không vào ô quân mình");
            Assert.AreEqual("", Targets(Board(string.Format(rows, "B")), 'B', 2));
            Use(Board(string.Format(rows, "N")), 'N', 2, 3, 0, 3);
        }

        [Test]
        public void FinalPounce_Kill_GrantsExtraMove()
        {
            var s = Board("k...../....../..n.../....../.N..../.....K");
            Find(s, 'n').Hp = 50;
            Assert.AreEqual("23", Targets(s, 'N', 3));
            Do(s, 'N', ChessMoveKind.Skill, 3, 2, 3);
            Assert.IsNull(Find(s, 'n'));
            Assert.AreEqual((Find(s, 'N').Id, ChessBoard.Cell(1, 1)), (s.ExtraMovePieceId, Find(s, 'N').Cell), "đứng yên, được đi thêm");
            Step(s, 'N', 3, 2);
            Assert.AreEqual(((int)ChessSide.Enemy, 7), (s.Side, Find(s, 'N').Cooldowns[3]));
        }

        [Test]
        public void FinalPounce_NoKill_NoExtra()
        {
            var s = Board("k...../....../..n.../....../.N..../.....K");
            Use(s, 'N', 3, 2, 3, 7);
            Assert.AreEqual((118 - 50, 0), (Find(s, 'n').Hp, s.ExtraMovePieceId));
        }

        [Test]
        public void ExtraMove_CannotUseSkill()
        {
            var s = Board("k...../....../..n.../....../.N..../K...R.");
            Find(s, 'n').Hp = 1;
            Do(s, 'N', ChessMoveKind.Skill, 3, 2, 3);
            var moves = ChessRules.LegalMoves(_data, s);
            Assert.That(moves.Select(m => m.PieceId), Is.All.EqualTo(Find(s, 'N').Id), "chỉ chính quân đó, không nhập thành");
            Assert.AreEqual("Move SkipExtra", string.Join(" ", moves.Select(m => (ChessMoveKind)m.Kind).Distinct()));
        }

        [Test]
        public void ExtraMove_NowhereToGo_NotGranted()
        {
            var s = Board("k...../....../....../.P..../..P.../N....K");
            var foe = new ChessPiece { Id = 9, Class = (int)ChessClass.Pawn, Side = 1, Cell = ChessBoard.Cell(1, 1), Hp = 1, MaxHp = 70, CharacterId = "pawn", Cooldowns = new int[4] };
            s.Pieces.Add(foe);
            _data.Characters[4].Ultimate.Range = (int)ChessRange.Any;
            try { Do(s, 'N', ChessMoveKind.Skill, 3, 1, 1); }
            finally { _data.Characters[4].Ultimate.Range = (int)ChessRange.KnightJump; }
            Assert.AreEqual((0, (int)ChessSide.Enemy), (s.ExtraMovePieceId, s.Side));
        }

        // ---- Tốt ----

        [Test]
        public void Guard_Self_Taken50()
        {
            var s = Board("k...../....../....../....../.P..../.....K");
            Use(s, 'P', 0, 1, 1, 4);
            AssertStatus(s, 'P', ChessEffectKind.TakenPercent, 50);
        }

        [Test]
        public void Jab_Adjacent_90Percent()
        {
            var s = Board("k...../....../....../....../.P.n../.r...K");
            Assert.AreEqual("10", Targets(s, 'P', 1), "đánh được cả phía sau");
            Use(s, 'P', 1, 1, 0, 3);
            Assert.AreEqual(170 - 16, Find(s, 'r').Hp);
        }

        [Test]
        public void SideStep_OneStepAnyDirection()
        {
            var s = Board("k...../....../....../....../.P..../.....K");
            Assert.AreEqual("00 10 20 01 21 02 12 22", Targets(s, 'P', 2));
            Use(s, 'P', 2, 0, 0, 3);
        }

        [Test]
        public void NeverGiveUp_Heal50_Taken40()
        {
            var s = Board("k...../....../....../....../.P..../.....K");
            Find(s, 'P').Hp = 10;
            Use(s, 'P', 3, 1, 1, 6);
            Assert.AreEqual(45, Find(s, 'P').Hp);
            AssertStatus(s, 'P', ChessEffectKind.TakenPercent, 40);
        }

        [Test]
        public void CrownedWrath_RowColumnDiagonals_80Percent()
        {
            var s = Board("k..r../P....n/....../....../.....b/.....K");
            Do(s, 'P', ChessMoveKind.Skill, 2, 1, 5);
            Do(s, 'k', ChessMoveKind.Skill, 1, 0, 5);
            var queen = s.Pieces.Find(p => p.Promoted);
            Do(s, queen, ChessMoveKind.Skill, 3, queen.Cell);
            Assert.AreEqual((170 - 22, 118, 100 - 22), (Find(s, 'r').Hp, Find(s, 'n').Hp, Find(s, 'b').Hp), "27 × 80% = 21,6; Mã không nằm trên hàng, cột hay đường chéo");
            Assert.AreEqual(3, queen.Cooldowns[3]);
        }

        // ---- Luật chung của chiêu ----

        [Test]
        public void DamageSkill_NoCounter_CasterStays()
        {
            var s = Board("k...../....../....../....../.Nr.../.....K");
            Use(s, 'N', 0, 2, 1, 3);
            Assert.AreEqual((118, ChessBoard.Cell(1, 1)), (Find(s, 'N').Hp, Find(s, 'N').Cell));
            Assert.AreEqual("SkillUsed Struck", string.Join(" ", _events.Select(e => (ChessEventKind)e.Kind)));
        }

        [Test]
        public void AreaSkill_NoTarget_NotLegal()
        {
            var s = Board(".....k/....../....../....../Q...../.R...K");
            Assert.AreEqual("10", Targets(s, 'R', 3), "Càn quét quanh mình: dùng được dù không trúng ai (user 2026-12-24)");
            Assert.AreEqual("", Targets(s, 'Q', 3), "Bão kiếm: Vua địch ngoài mọi vùng trong tầm");
            Assert.AreEqual("", Targets(s, 'R', 1), "Húc");
            Assert.AreEqual("01", Targets(s, 'Q', 1), "chiêu lên bản thân thì luôn dùng được");
        }

        [Test]
        public void AroundSkill_NoTarget_StillCostsTurnAndCooldown()
        {
            var s = Board(".....k/....../....../....../Q...../.R...K");
            Use(s, 'R', 3, 1, 0, 7);
            Assert.AreEqual("SkillUsed", string.Join(" ", _events.Select(e => (ChessEventKind)e.Kind)));
        }

        [Test]
        public void MoveSkill_CapturesWithCounter()
        {
            var s = Board("k...../....../....../r...../....../B....K");
            Use(s, 'B', 2, 0, 2, 3);
            Assert.AreEqual((170 - 25, 100 - 29, 0), (Find(s, 'r').Hp, Find(s, 'B').Hp, Find(s, 'B').Cell));
        }

        [Test]
        public void MissingSkill_NeverLegal()
        {
            var data = ChessTestData.Data();
            data.Characters[0].Skills.Clear();
            data.Characters[0].Ultimate = new ChessSkillData();
            var s = ChessTestData.Board(data, "k...../....../....../....../....../K.....");
            Assert.That(ChessRules.LegalMoves(data, s).Select(m => m.Kind), Is.All.EqualTo((int)ChessMoveKind.Move));
        }

        [Test]
        public void RangeCells_ShowsReachEvenWithoutTarget()
        {
            var s = Board("k...../....../....../....../.P..../Q....K");
            Assert.AreEqual("10 20 30 01 11 02 03", Cells(ChessRules.RangeCells(_data, s, Find(s, 'Q').Id, 0)));
            Assert.AreEqual("00", Cells(ChessRules.RangeCells(_data, s, Find(s, 'Q').Id, 1)), "chiêu lên bản thân");
            Assert.AreEqual("10 20 01 21 02 12 22", Cells(ChessRules.RangeCells(_data, s, Find(s, 'P').Id, 2)), "chiêu di chuyển, trừ ô quân mình");
            Assert.IsEmpty(ChessRules.RangeCells(_data, s, Find(s, 'Q').Id, 7));
        }

        // ---- Trợ giúp ----

        private ChessState Board(string rows) => ChessTestData.Board(_data, rows);

        private string Targets(ChessState s, char letter, int skill) =>
            Cells(ChessRules.LegalMoves(_data, s).Where(m => m.Kind == (int)ChessMoveKind.Skill && m.Skill == skill && m.PieceId == Find(s, letter).Id).Select(m => m.To));

        private static string Cells(IEnumerable<int> cells) => string.Join(" ", cells.Select(c => $"{ChessBoard.Column(c)}{ChessBoard.Row(c)}"));

        private void Use(ChessState s, char letter, int skill, int column, int row, int cooldown)
        {
            var p = Find(s, letter);
            Do(s, p, ChessMoveKind.Skill, skill, ChessBoard.Cell(column, row));
            Assert.AreEqual(cooldown, p.Cooldowns[skill], "CD");
            Assert.AreEqual((int)ChessSide.Enemy, s.Side);
        }

        private void Step(ChessState s, char letter, int column, int row) => Do(s, letter, ChessMoveKind.Move, 0, column, row);

        private void Do(ChessState s, char letter, ChessMoveKind kind, int skill, int column, int row) => Do(s, Find(s, letter), kind, skill, ChessBoard.Cell(column, row));

        private void Do(ChessState s, ChessPiece p, ChessMoveKind kind, int skill, int cell) =>
            ChessRules.Apply(_data, s, new ChessMove { Kind = (int)kind, PieceId = p.Id, Skill = skill, To = cell }, _events);

        private static void AssertStatus(ChessState s, char letter, ChessEffectKind kind, int value, int turns = 2)
        {
            var status = Find(s, letter).Statuses.Single();
            Assert.AreEqual((kind, value, turns), ((ChessEffectKind)status.Kind, status.Value, status.TurnsLeft), $"{letter}");
        }

        private static ChessPiece Find(ChessState s, char letter) => ChessTestData.Find(s, letter);
    }
}
