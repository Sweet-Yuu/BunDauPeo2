using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Rules;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Hồi chiêu, đếm lượt hiệu ứng, phong cấp, hết nước đi và kết thúc trận (spec Trận cờ 3.2, 4.2, 4.3, 4.5).
    public class ChessTurnTests
    {
        private readonly GameData _data = ChessTestData.Data();
        private readonly List<ChessEvent> _events = new List<ChessEvent>();

        [SetUp]
        public void SetUp() => _events.Clear();

        // ---- Hồi chiêu ----

        [Test]
        public void Cooldown3_NeedsThreeOwnMoves()
        {
            var s = Board("k...../....../....../....../....../N....K");
            Skill(s, 'K', 0, 5, 0);
            Shuffle(s, 'k');
            for (var waited = 0; waited < 3; waited++)
            {
                Assert.IsFalse(CanUse(s, 'K', 0), $"mới chờ {waited} nước");
                Shuffle(s, 'N', 'k');
            }
            Assert.IsTrue(CanUse(s, 'K', 0));
        }

        [Test]
        public void Ultimate_StartsAt2_SkillsReady()
        {
            var stage = new StageData { Enemies = { ChessTestData.Enemy(ChessClass.King, 0, 5) } };
            var s = ChessRules.Create(_data, stage, new[] { ChessTestData.Place(ChessClass.King, 0, 0), ChessTestData.Place(ChessClass.Pawn, 4, 0) }, 1);
            Assert.IsTrue(CanUse(s, 'P', 0));
            for (var waited = 0; waited < 2; waited++)
            {
                Assert.IsFalse(CanUse(s, 'P', 3), $"mới chờ {waited} nước");
                Shuffle(s, 'K', 'k');
            }
            Assert.IsTrue(CanUse(s, 'P', 3));
        }

        [Test]
        public void Cooldown_CountsOwnSideOnly()
        {
            var s = Board("k...../....../....../....../....../N....K");
            Find(s, 'K').Cooldowns[3] = 5;
            Find(s, 'k').Cooldowns[3] = 5;
            Shuffle(s, 'N');
            Assert.AreEqual((4, 5), (Find(s, 'K').Cooldowns[3], Find(s, 'k').Cooldowns[3]));
            Shuffle(s, 'k');
            Assert.AreEqual((4, 4), (Find(s, 'K').Cooldowns[3], Find(s, 'k').Cooldowns[3]));
        }

        // ---- Hiệu ứng ----

        [Test]
        public void Buff2Turns_LastsTwoOwnMovesAfterCast()
        {
            var s = Board("k...../....../....../....../....../N....K");
            Skill(s, 'N', 1, 0, 0);
            var left = new List<int>();
            for (var i = 0; i < 3; i++)
            {
                left.Add(Find(s, 'N').Statuses.Sum(x => x.TurnsLeft));
                Shuffle(s, 'k', 'K');
            }
            Assert.AreEqual("2 1 0", string.Join(" ", left));
        }

        // User 2026-12-24, hỏi Nguyền giúp đánh đau hơn trong mấy lượt: "2 lượt". Đếm lượt của bên đặt.
        [TestCase(false)]
        [TestCase(true)]
        public void Curse_TwoFullTurnsOfTheCaster(bool enemyCasts)
        {
            var (bishop, king, attacker, victim, otherKing) = enemyCasts ? ('b', 'k', 'r', 'R', 'K') : ('B', 'K', 'R', 'r', 'k');
            var s = Board(enemyCasts ? "K...../....../....../..R..r/....../b....k" : "k...../....../....../..r..R/....../B....K");
            if (enemyCasts) s.Side = (int)ChessSide.Enemy;
            Skill(s, bishop, 1, 2, 2);
            var turns = new List<string>();
            for (var i = 0; i < 3; i++)
            {
                Shuffle(s, otherKing);
                var struck = s.Clone();
                Move(struck, attacker, 2, 2);
                turns.Add($"{Find(s, victim).Statuses.Sum(x => x.TurnsLeft)}:{170 - Find(struck, victim).Hp}");
                Shuffle(s, king);
            }
            Assert.AreEqual("2:44 1:44 0:29", string.Join(" ", turns), "lượt còn lại : sát thương ở ba lượt kế của bên đặt");
        }

        // User 2026-12-24: "lượt đầu bên tiên làm choáng thì đến lượt bên hậu (choáng) - tiên (vẫn choáng) - rồi đến hậu (lượt này mới hết choáng)".
        [TestCase(false)]
        [TestCase(true)]
        public void Stun_HoldsThroughStunnersNextTurn_EndsAtOwnersSecondTurn(bool enemyStuns)
        {
            var (rook, king, knight, otherKing) = enemyStuns ? ('r', 'k', 'N', 'K') : ('R', 'K', 'n', 'k');
            var s = Board(enemyStuns ? "K...../....../....../..N.../.r..../.....k" : "k...../....../....../..n.../.R..../.....K");
            if (enemyStuns) s.Side = (int)ChessSide.Enemy;
            Skill(s, rook, 1, 2, 2);
            Assert.IsFalse(CanAct(s, knight), "lượt đầu của bên bị choáng: không đi, không chiêu");
            Assert.IsTrue(CanAct(s, otherKing), "quân khác vẫn đi");
            Shuffle(s, otherKing);

            var struck = s.Clone();
            Find(struck, rook).Cell = ChessBoard.Cell(2, 1);
            _events.Clear();
            Move(struck, rook, 2, 2);
            Assert.AreEqual((118 - 15 - 29, 170), (Find(struck, knight).Hp, Find(struck, rook).Hp), "lượt kế của bên gây choáng: không đánh trả");
            Assert.AreEqual("Struck Bounced", Kinds());

            Shuffle(s, king);
            Assert.IsEmpty(Find(s, knight).Statuses);
            Assert.IsTrue(CanAct(s, knight), "lượt thứ hai của bên bị choáng: hết choáng ngay đầu lượt");
        }

        [Test]
        public void Stun_Again_RestartsNotStacked()
        {
            var s = Board("k...../....../....../..n.../.R..../.....K");
            Skill(s, 'R', 1, 2, 2);
            Shuffle(s, 'k');
            Find(s, 'R').Cooldowns[1] = 0;
            Skill(s, 'R', 1, 2, 2);
            Assert.AreEqual(1, Find(s, 'n').Statuses.Count, "cái cũ hết cùng nước này, chỉ còn cái mới");
            Assert.IsFalse(CanAct(s, 'n'));
            Shuffle(s, 'k');
            Assert.AreEqual(1, Find(s, 'n').Statuses.Count, "vẫn choáng qua lượt kế của bên gây choáng");
            Shuffle(s, 'K');
            Assert.IsTrue(CanAct(s, 'n'), "không dài hơn một lần choáng");
        }

        [Test]
        public void Stun_ExtraMove_DoesNotEndItEarly()
        {
            var s = Board("k....q/....../....../..n.../.R..../Q....K");
            Skill(s, 'R', 1, 2, 2);
            Skill(s, 'q', 2, 4, 5);
            Skip(s, 'q');
            Assert.AreEqual(1, Find(s, 'n').Statuses.Count, "đồng đội đi hai lần");
            Skill(s, 'Q', 2, 0, 1);
            Assert.AreEqual(1, Find(s, 'n').Statuses.Count, "bên gây choáng mới đi lần một");
            Skip(s, 'Q');
            Assert.IsTrue(CanAct(s, 'n'));
        }

        [Test]
        public void CritBonus_TakesHighest_Max100()
        {
            // 25% + mức cao nhất 40% = 65%: đếm trên 2000 đòn; cộng dồn cả hai mức (95%) hoặc lấy mức sau (35%) đều lệch xa.
            var s = Board("k...../....../....../....../....../N....K");
            var n = Find(s, 'N');
            var king = Find(s, 'k');
            s.NoCrit = false;
            n.Statuses.Add(new ChessStatus { Kind = (int)ChessEffectKind.CritBonus, Value = 40, TurnsLeft = 2 });
            n.Statuses.Add(new ChessStatus { Kind = (int)ChessEffectKind.CritBonus, Value = 10, TurnsLeft = 2 });
            Assert.That(Crits(s, n, king), Is.InRange(1200, 1400));
            n.Statuses.Add(new ChessStatus { Kind = (int)ChessEffectKind.CritBonus, Value = 90, TurnsLeft = 2 });
            Assert.AreEqual(2000, Crits(s, n, king));
        }

        [Test]
        public void ZeroCrit_NeverCrits()
        {
            var s = Board("k...../....../....../....../....../N....K");
            s.NoCrit = false;
            Find(s, 'N').Crit = 0;
            Assert.AreEqual(0, Crits(s, Find(s, 'N'), Find(s, 'k')));
        }

        // ---- Phong cấp ----

        [Test]
        public void Pawn_ReachesLastRow_BecomesQueen_Hp150Attack150_Heal50_StatusesCleared()
        {
            var s = Board("....k./P...../....../....../....../.....K");
            var p = Find(s, 'P');
            p.Hp = 20;
            p.Statuses.Add(new ChessStatus { Kind = (int)ChessEffectKind.TakenPercent, Value = 150, TurnsLeft = 2 });
            Move(s, 'P', 0, 5);
            Assert.AreEqual(((int)ChessClass.Queen, 105, 27, 20 + 53, 10, true), (p.Class, p.MaxHp, p.Attack, p.Hp, p.Crit, p.Promoted));
            Assert.IsEmpty(p.Statuses);
            Assert.AreEqual("Moved Promoted Healed", Kinds());
            Assert.AreEqual((int)ChessSide.Enemy, s.Side, "nước phong cấp là nước của lượt");
        }

        [Test]
        public void Pawn_PromotesBySideStepOrCapture()
        {
            var side = Board("....k./P...../....../....../....../.....K");
            Skill(side, 'P', 2, 1, 5);
            Assert.IsTrue(side.Pieces.Single(p => p.Side == 0 && p.Class != (int)ChessClass.King).Promoted, "Bước ngang");

            var capture = Board(".r..k./P...../....../....../....../.....K");
            Find(capture, 'r').Hp = 1;
            Move(capture, 'P', 1, 5);
            Assert.AreEqual(ChessBoard.Cell(1, 5), capture.Pieces.Single(p => p.Promoted).Cell, "ăn chéo");

            var enemy = Board("k...../....../....../....../..p.../.....K");
            enemy.Side = (int)ChessSide.Enemy;
            Move(enemy, 'p', 2, 0);
            Assert.AreEqual((int)ChessSide.Enemy, enemy.Pieces.Single(p => p.Promoted).Side, "Tốt địch ở hàng 0");

            var bounced = Board(".r..k./P...../....../....../....../.....K");
            Move(bounced, 'P', 1, 5);
            Assert.IsFalse(bounced.Pieces.Any(p => p.Promoted), "bị đẩy về ô cũ thì chưa tới hàng cuối");
        }

        [Test]
        public void Promoted_OnlyUltimate_Cooldown3_ReadyNextMove()
        {
            var s = Board("....k./P...../....../....../....../.....K");
            Find(s, 'P').Cooldowns = new[] { 3, 3, 3, 5 };
            Move(s, 'P', 0, 5);
            Move(s, 'k', 3, 5);
            var queen = s.Pieces.Single(p => p.Promoted);
            var skills = ChessRules.LegalMoves(_data, s).Where(m => m.PieceId == queen.Id && m.Kind == (int)ChessMoveKind.Skill).ToList();
            Assert.AreEqual("3", string.Join(" ", skills.Select(m => m.Skill)), "mất 3 Kĩ năng, Ulti mới dùng được ngay nước sau");
            ChessRules.Apply(_data, s, skills[0], _events);
            Assert.AreEqual(3, queen.Cooldowns[3]);
        }

        [Test]
        public void Promotion_IgnoresQueenLimit()
        {
            var s = Board("....k./P...../....../....../....../Q....K");
            Move(s, 'P', 0, 5);
            Assert.AreEqual(2, s.Pieces.Count(p => p.Side == 0 && p.Class == (int)ChessClass.Queen));
        }

        // ---- Kết thúc ----

        [Test]
        public void EnemyKingDies_Won()
        {
            var s = Board("k...../....../....../....../....../R....K");
            Find(s, 'k').Hp = 29;
            Move(s, 'R', 0, 5);
            Assert.AreEqual(((int)ChessResult.Won, 0), (s.Result, ChessRules.LegalMoves(_data, s).Count));
            Assert.AreEqual("Struck Died Finished", Kinds());
        }

        [Test]
        public void LoneKing_KeepsPlaying()
        {
            var s = Board("k...../....../....../....../....p./.....K");
            Find(s, 'p').Hp = 1;
            Move(s, 'K', 4, 1);
            Shuffle(s, 'k', 'K', 'k');
            Assert.AreEqual((2, (int)ChessResult.None), (s.Pieces.Count, s.Result));
        }

        [Test]
        public void TurnsUsed_CountsBothSides()
        {
            var s = Board("k...../....../....../....../....../.....K");
            Assert.AreEqual(0, s.TurnsUsed);
            Shuffle(s, 'K');
            Assert.AreEqual(0, s.TurnsUsed);
            Shuffle(s, 'k');
            Assert.AreEqual(1, s.TurnsUsed);
        }

        [Test]
        public void Turn50Ends_Lost()
        {
            var s = Board("k...../....../....../....../....../.....K");
            for (var i = 0; i < 49; i++) Shuffle(s, 'K', 'k');
            Shuffle(s, 'K');
            Assert.AreEqual((49, (int)ChessResult.None), (s.TurnsUsed, s.Result), "người chơi còn trọn nước thứ 50");
            Shuffle(s, 'k');
            Assert.AreEqual((50, (int)ChessResult.Lost), (s.TurnsUsed, s.Result));
        }

        // Review Focus 4.
        [Test]
        public void NoMoves_PassesWithEvent()
        {
            var s = Board("k...../....../....../....../....../.....K");
            Stun(s, 'k', 1);
            Shuffle(s, 'K');
            Assert.AreEqual("Moved TurnPassed", Kinds());
            Assert.AreEqual((int)ChessSide.Enemy, _events[1].Value);
            Assert.AreEqual(((int)ChessSide.Player, 1), (s.Side, s.TurnsUsed));
            Assert.AreEqual(1, Find(s, 'k').Statuses.Count, "qua lượt rồi vẫn choáng tới đầu lượt sau");
            Shuffle(s, 'K');
            Assert.AreEqual(((int)ChessSide.Enemy, 1), (s.Side, s.TurnsUsed), "lượt thứ hai không bị qua nữa");
            Assert.IsTrue(CanAct(s, 'k'));
        }

        [Test]
        public void OnlySkillLeft_DoesNotPass()
        {
            var s = Board("k...../....../..p.../..P.../....../.....K");
            Stun(s, 'k', 5);
            Shuffle(s, 'K');
            Assert.AreEqual((int)ChessSide.Enemy, s.Side, "Tốt bị chặn nhưng còn chiêu");
            Assert.That(ChessRules.LegalMoves(_data, s).Select(m => m.Kind), Is.All.EqualTo((int)ChessMoveKind.Skill));
        }

        [Test]
        public void BothSidesStuck_EndsAtTurn50()
        {
            var s = Board("k...../....../..p.../....../..P.../.....K");
            foreach (var p in s.Pieces.Where(p => p.Class == (int)ChessClass.Pawn)) p.Cooldowns = new[] { 999, 999, 999, 999 };
            Stun(s, 'k', 999);
            Stun(s, 'K', 999);
            Move(s, 'P', 2, 2);
            Assert.AreEqual((50, (int)ChessResult.Lost), (s.TurnsUsed, s.Result));
            Assert.AreEqual(50 + 49, _events.Count(e => e.Kind == (int)ChessEventKind.TurnPassed));
            Assert.AreEqual((int)ChessEventKind.Finished, _events.Last().Kind);
        }

        // Review Focus 5.
        [Test]
        public void PlayerKingDiesFromCounter_LostImmediately()
        {
            var s = Board("k...../....../....../....../....r./.....K");
            Find(s, 'K').Hp = 29;
            Move(s, 'K', 4, 1);
            Assert.AreEqual(((int)ChessResult.Lost, 0, (int)ChessSide.Player), (s.Result, s.TurnsUsed, s.Side));
            Assert.AreEqual("Struck Struck Died Finished", Kinds());
        }

        [Test]
        public void EnemyKingDiesInAreaUltimate_WonNoExtraMove()
        {
            // Ulti vùng có thêm "hạ thì đi thêm": Vua địch chết giữa vùng thì dừng ngay, quân sau trong vùng không bị xét nữa.
            var data = ChessTestData.Data();
            data.Characters[1].Ultimate.Effects.Add(new ChessEffectData { Kind = (int)ChessEffectKind.ExtraMoveOnKill });
            var s = ChessTestData.Board(data, "....../..r.../..k.../....../....../Q....K");
            Find(s, 'k').Hp = 1;
            ChessRules.Apply(data, s, new ChessMove { Kind = (int)ChessMoveKind.Skill, PieceId = Find(s, 'Q').Id, Skill = 3, To = ChessBoard.Cell(2, 3) }, _events);
            Assert.AreEqual(((int)ChessResult.Won, 0, 170), (s.Result, s.ExtraMovePieceId, Find(s, 'r').Hp));
            Assert.AreEqual("SkillUsed Struck Died Finished", Kinds());
        }

        // ---- Trợ giúp ----

        private ChessState Board(string rows) => ChessTestData.Board(_data, rows);

        private bool CanUse(ChessState s, char letter, int skill) =>
            ChessRules.LegalMoves(_data, s).Any(m => m.PieceId == Find(s, letter).Id && m.Kind == (int)ChessMoveKind.Skill && m.Skill == skill);

        private void Skill(ChessState s, char letter, int skill, int column, int row) =>
            ChessRules.Apply(_data, s, new ChessMove { Kind = (int)ChessMoveKind.Skill, PieceId = Find(s, letter).Id, Skill = skill, To = ChessBoard.Cell(column, row) }, _events);

        private void Move(ChessState s, char letter, int column, int row) =>
            ChessRules.Apply(_data, s, new ChessMove { PieceId = Find(s, letter).Id, To = ChessBoard.Cell(column, row) }, _events);

        // Mỗi quân đi một nước vô hại lần lượt: ô trống đầu tiên đi được.
        private void Shuffle(ChessState s, params char[] letters)
        {
            foreach (var letter in letters)
                ChessRules.Apply(_data, s, ChessRules.LegalMoves(_data, s).First(m =>
                    m.PieceId == Find(s, letter).Id && m.Kind == (int)ChessMoveKind.Move && s.Pieces.All(p => p.Cell != m.To)), _events);
        }

        // Như vừa bị choáng ở nước này.
        private static void Stun(ChessState s, char letter, int turns) =>
            Find(s, letter).Statuses.Add(new ChessStatus { Kind = (int)ChessEffectKind.Stun, TurnsLeft = turns, Fresh = true, FromFoe = true });

        private bool CanAct(ChessState s, char letter) => ChessRules.LegalMoves(_data, s).Any(m => m.PieceId == Find(s, letter).Id);

        private void Skip(ChessState s, char letter) =>
            ChessRules.Apply(_data, s, new ChessMove { Kind = (int)ChessMoveKind.SkipExtra, PieceId = Find(s, letter).Id, To = Find(s, letter).Cell }, _events);

        // Số đòn chí mạng trong 2000 lần đánh Vua địch từ cùng một chỗ.
        private int Crits(ChessState s, ChessPiece from, ChessPiece king)
        {
            from.Cell = ChessBoard.Cell(1, 3);
            _events.Clear();
            for (var i = 0; i < 2000; i++)
            {
                king.Hp = king.MaxHp;
                from.Hp = from.MaxHp;
                s.Side = (int)ChessSide.Player;
                s.TurnsUsed = 0;
                var kept = new List<ChessStatus>(from.Statuses);
                ChessRules.Apply(_data, s, new ChessMove { PieceId = from.Id, To = king.Cell }, _events);
                from.Statuses.Clear();
                from.Statuses.AddRange(kept);
            }
            return _events.Count(e => e.Kind == (int)ChessEventKind.Struck && e.PieceId == from.Id && e.Crit);
        }

        private string Kinds() => string.Join(" ", _events.Select(e => (ChessEventKind)e.Kind));

        private static ChessPiece Find(ChessState s, char letter) => ChessTestData.Find(s, letter);
    }
}
