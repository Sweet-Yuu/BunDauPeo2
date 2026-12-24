using System;
using System.Linq;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using static BunDauPeo.Tests.ChessBattleTests;

namespace BunDauPeo.Tests
{
    // Vuốt đặt chiêu, cảnh phóng to, dải Ulti, x2 và tuỳ chọn cutscene (spec Trận cờ 6, khung C, D, E, F).
    public class ChessAimDuelTests
    {
        private const string QueenBoard = "...k../....../..p.../....../....../Q..K..";
        private static readonly DateTime Noon = new(2026, 12, 24, 5, 0, 0, DateTimeKind.Utc);

        [SetUp]
        public void SetUp()
        {
            GameLanguage.Current = Language.Vi;
            ServiceLocator.Clear();
        }

        [TearDown]
        public void TearDown() => ServiceLocator.Clear();

        private static ChessBoardInput Aim()
        {
            var input = new ChessBoardInput(BattleOn(QueenBoard));
            input.Tap(ChessBoard.Cell(0, 0));
            input.StartSkill(ChessRules.UltimateIndex);
            Assert.AreEqual(ChessAimKind.Place, input.AimKind);
            return input;
        }

        [Test]
        public void Aim_DragSnapsToNearestCellInRange()
        {
            var input = Aim();
            Assert.AreEqual(ChessBoard.Cell(2, 2), input.Target, "vào chiêu là có sẵn vùng gần Hậu nhất");
            input.BeginDrag();
            input.Drag(new Vector2(2.9f, 3.2f));
            Assert.AreEqual(ChessBoard.Cell(3, 3), input.Target);
            input.Drag(new Vector2(5f, 5f));
            Assert.AreEqual(ChessBoard.Cell(3, 3), input.Target, "ngoài tầm thì dừng ở ô dùng được gần nhất");
            var marks = input.Marks();
            Assert.AreNotEqual(ChessCellMark.None, marks[ChessBoard.Cell(3, 3)] & ChessCellMark.Area);
            Assert.AreNotEqual(ChessCellMark.None, marks[ChessBoard.Cell(2, 1)] & ChessCellMark.Old, "chỗ cũ nét đứt trong lúc vuốt");
            input.EndDrag();
            Assert.IsTrue(input.Marks().All(m => (m & ChessCellMark.Old) == 0));
            Assert.AreEqual(((int)ChessMoveKind.Skill, ChessBoard.Cell(3, 3)), (input.Confirm().Value.Kind, input.Confirm().Value.To));

            // Góc dưới trái của khung là góc ô (0,0), giữa khung là giữa bốn ô.
            var board = new Rect(-450f, -450f, 900f, 900f);
            Assert.AreEqual(new Vector2(-0.5f, -0.5f), SkillAimView.ToCell(board, new Vector2(-450f, -450f)));
            Assert.AreEqual(new Vector2(2.5f, 2.5f), SkillAimView.ToCell(board, Vector2.zero));
        }

        [Test]
        public void Aim_TapCell_MovesArea()
        {
            var input = Aim();
            Assert.IsNull(input.Tap(ChessBoard.Cell(1, 3)));
            Assert.AreEqual(ChessBoard.Cell(1, 3), input.Target);
            Assert.AreNotEqual(ChessCellMark.None, input.Marks()[ChessBoard.Cell(1, 4)] & ChessCellMark.Area);
            Assert.IsTrue(input.CanConfirm);
        }

        [Test]
        public void Aim_InvalidCell_UseDisabled() => WithScene(view =>
        {
            var input = Aim();
            input.Tap(ChessBoard.Cell(5, 5));
            Assert.IsFalse(input.CanConfirm);
            Assert.IsNull(input.Confirm());
            Assert.AreEqual(ChessRules.UltimateIndex, input.Skill, "vẫn đang đặt chiêu");
            var panel = view.GetComponentInChildren<ChessSkillPanel>(true);
            panel.Show(input.Selected, Real("char_mam_tom"), input);
            Assert.IsFalse(panel.GetComponentsInChildren<Button>().Single(b => b.name.StartsWith("UseButton")).interactable);
            input.Drag(new Vector2(2f, 3f));
            Assert.IsTrue(input.CanConfirm, "vuốt lại thì có vùng");
        });

        [Test]
        public void ExtraMove_CancelButtonReadsSkip() => WithScene(view =>
        {
            var battle = BattleOn(QueenBoard);
            battle.State.ExtraMovePieceId = ChessTestData.Find(battle.State, 'Q').Id;
            var input = new ChessBoardInput(battle);
            var panel = view.GetComponentInChildren<ChessSkillPanel>(true);
            panel.Show(input.Selected, Real("char_mam_tom"), input);
            var buttons = panel.GetComponentsInChildren<Button>();
            Assert.AreEqual("Không đi", Texts(buttons.Single(b => b.name.StartsWith("CancelButton"))).Single());
            Assert.IsFalse(buttons.Any(b => b.name.StartsWith("UseButton")));
            Assert.AreEqual((int)ChessMoveKind.SkipExtra, input.SkipExtra().Value.Kind);
        });

        // ---- x2 và cutscene ----

        [Test]
        public void Speed2_HalvesDurations_Remembered()
        {
            var save = new PlayerSave();
            var saved = 0;
            ServiceLocator.Register(new BattleSettings(save, () => ++saved > 0, () => Noon));
            WithScene(view =>
            {
                view.Begin(ChessBattleUiTests.RealBattle());
                Assert.AreEqual(1f, view.Speed);
                view.transform.root.GetComponentsInChildren<Button>(true).Single(b => b.name == "SpeedButton_PH_104x72").onClick.Invoke();
                Assert.AreEqual(2f, view.Speed, "hai lần nhanh là nửa thời gian");
            });
            Assert.AreEqual((true, 1), (save.BattleFast, saved));

            // Trận sau, đọc lại từ save.
            var loaded = JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(save));
            ServiceLocator.Register(new BattleSettings(loaded, () => true, () => Noon));
            WithScene(view =>
            {
                view.Begin(ChessBattleUiTests.RealBattle());
                Assert.AreEqual(2f, view.Speed);
            });

            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new PlayerSave()), loaded);
            Assert.IsFalse(loaded.BattleFast, "Reset xoá");
        }

        [Test]
        public void Cutscene_OncePerDay_PerCharacter()
        {
            var save = new PlayerSave();
            var settings = new BattleSettings(save, () => true, () => Noon);
            Assert.AreEqual(CutsceneMode.OncePerDay, settings.Cutscene, "mặc định");
            Assert.IsTrue(settings.TakeCutscene("a"));
            Assert.IsFalse(settings.TakeCutscene("a"));
            Assert.IsTrue(settings.TakeCutscene("b"), "mỗi mèo tính riêng");
            settings.Cutscene = CutsceneMode.Always;
            Assert.IsTrue(settings.TakeCutscene("a") && settings.TakeCutscene("a"));
            Assert.AreEqual(2, save.CutsceneDays.Count);
            settings.Cutscene = CutsceneMode.Never;
            Assert.IsFalse(settings.TakeCutscene("c"));

            // Save cũ chưa có các trường này, và save bị ghi số lạ.
            var old = JsonUtility.FromJson<PlayerSave>("{\"Version\":2}");
            Assert.AreEqual((CutsceneMode.OncePerDay, 0), (old.CutsceneMode, old.CutsceneDays.Count));
            old.CutsceneMode = (CutsceneMode)9;
            Assert.AreEqual(CutsceneMode.OncePerDay, new BattleSettings(old, () => true, () => Noon).Cutscene);

            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new PlayerSave()), save);
            Assert.AreEqual((CutsceneMode.OncePerDay, 0), (save.CutsceneMode, save.CutsceneDays.Count), "Reset xoá");
        }

        [Test]
        public void Cutscene_NewDay_ShowsAgain()
        {
            var now = Noon;
            var settings = new BattleSettings(new PlayerSave(), () => true, () => now);
            var newDay = Noon + MissionRules.UntilNextDay(Noon);
            Assert.IsTrue(settings.TakeCutscene("a"));
            now = newDay.AddSeconds(-1);
            Assert.IsFalse(settings.TakeCutscene("a"), "một giây trước giờ đặt lại");
            now = newDay;
            Assert.IsTrue(settings.TakeCutscene("a"));
            now = Noon;
            Assert.IsTrue(settings.TakeCutscene("a"), "giờ máy lùi không làm mất cutscene mãi");
        }

        [Test]
        public void Cutscene_Never_EffectStillPlays() => WithScene(view =>
        {
            view.Begin(ChessBattleUiTests.RealBattle());
            var player = view.transform.root.GetComponentInChildren<ChessEventPlayer>(true);
            var strip = view.transform.root.GetComponentInChildren<UltimateStrip>(true);
            var queen = view.Battle.State.Pieces.Find(p => p.Class == (int)ChessClass.Queen && p.Side == (int)ChessSide.Player);
            var ultimate = new ChessEvent { Kind = (int)ChessEventKind.SkillUsed, PieceId = queen.Id, Skill = ChessRules.UltimateIndex, From = queen.Cell, To = ChessBoard.Cell(2, 3) };
            int Effects() => view.Board.GetComponentsInChildren<FramePlayer>().Count(f => f.name.StartsWith("FxTemplate"));

            player.Init(_ => false);
            player.Play(new[] { ultimate }, view.Battle.State, _ => { }, () => { });
            player.Tick(0.01f, 1f);
            Assert.IsFalse(strip.IsOpen);
            Assert.AreEqual(5, Effects(), "hiệu ứng ở cả 5 ô chữ thập");

            string asked = null;
            player.Init(id => (asked = id) != null);
            player.Play(new[] { ultimate }, view.Battle.State, _ => { }, () => { });
            player.Tick(0.01f, 1f);
            Assert.IsTrue(strip.IsOpen);
            Assert.AreEqual((queen.CharacterId, 5), (asked, Effects()), "dải Ulti trước, hiệu ứng sau");
            player.Tick(UiTuning.Current.Chess.UltimateSeconds, 1f);
            Assert.IsFalse(strip.IsOpen);
            Assert.AreEqual(10, Effects());
        });

        // ---- Cảnh phóng to ----

        [Test]
        public void Duel_StrikeAndCounter_ShareOneScene() => WithScene(view =>
        {
            view.Begin(ChessBattleUiTests.RealBattle());
            var player = view.transform.root.GetComponentInChildren<ChessEventPlayer>(true);
            var duel = view.transform.root.GetComponentInChildren<DuelView>(true);
            var tuning = UiTuning.Current.Chess;
            var mine = view.Board.Piece(view.Battle.State.Pieces.Find(p => p.Side == (int)ChessSide.Player).Id);
            var foePiece = view.Battle.State.Pieces.Find(p => p.Side == (int)ChessSide.Enemy);
            var foe = view.Board.Piece(foePiece.Id);
            ChessEvent Struck(int by, int to, int value, bool crit) => new() { Kind = (int)ChessEventKind.Struck, PieceId = by, OtherId = to, Value = value, Crit = crit, Skill = -1 };
            var myId = view.Battle.State.Pieces.Find(p => p.Side == (int)ChessSide.Player).Id;
            var (myHp, foeHp) = (mine.Hp, foe.Hp);
            var done = false;
            // Địch đánh trước: mèo mình vẫn ở bên trái.
            player.Play(new[] { Struck(foePiece.Id, myId, 7, true), Struck(myId, foePiece.Id, 3, false) }, view.Battle.State, _ => { }, () => done = true);
            player.Tick(0.01f, 1f);
            Assert.IsTrue(duel.IsOpen);
            var left = duel.GetComponentsInChildren<DuelSideView>().Single(s => s.name == "PlayerSide");
            var right = duel.GetComponentsInChildren<DuelSideView>().Single(s => s.name == "EnemySide");
            CollectionAssert.Contains(Texts(left), mine.Character.DisplayName);
            CollectionAssert.Contains(Texts(left), $"{myHp}/{mine.MaxHp}");
            CollectionAssert.Contains(Texts(right), $"{foe.Character.DisplayName} địch");

            player.Tick(tuning.DuelHitSeconds, 1f);
            CollectionAssert.Contains(Texts(left), "−7");
            CollectionAssert.Contains(Texts(left), $"{myHp - 7}/{mine.MaxHp}");
            Assert.IsTrue(left.GetComponentsInChildren<Text>().Any(t => t.name == "CritText"));
            CollectionAssert.Contains(Texts(right), $"{foeHp}/{foe.MaxHp}", "chưa tới lượt đánh trả");
            player.Tick(tuning.DuelCounterSeconds - tuning.DuelHitSeconds, 1f);
            CollectionAssert.Contains(Texts(right), "−3");
            Assert.IsFalse(right.GetComponentsInChildren<Text>().Any(t => t.name == "CritText"));
            Assert.IsFalse(done);
            player.Tick(tuning.DuelSeconds - tuning.DuelCounterSeconds, 1f);
            Assert.IsTrue(done, "cả hai đòn gói trong một cảnh");
            Assert.IsFalse(duel.IsOpen);
            Assert.AreEqual((myHp - 7, foeHp - 3), (mine.Hp, foe.Hp));
        });

        [Test]
        public void MenuCutscene_ThreeOptions_InOrder() => RestaurantSceneTests.WithScene(ProjectSetupPath, scene =>
        {
            var section = RestaurantSceneTests.All<CutsceneOptions>(scene).Single();
            var options = section.GetComponentsInChildren<Button>(true);
            CollectionAssert.AreEqual(new[] { "cutscene.always", "cutscene.daily", "cutscene.never" }, options.Select(o => o.GetComponentInChildren<LocalizedText>(true).Key), "đúng thứ tự CutsceneMode");
        });

        private static string ProjectSetupPath => BunDauPeo.EditorTools.ProjectSetup.RestaurantScenePath;
    }
}
