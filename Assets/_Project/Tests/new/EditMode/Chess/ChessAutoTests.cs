using System;
using System.Linq;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.EditorTools;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using static BunDauPeo.Tests.ChessBattleTests;

namespace BunDauPeo.Tests
{
    // Nút Auto (spec Trận cờ 6.3, khung Q).
    public class ChessAutoTests
    {
        private const string QueenBoard = "...k../....../..p.../....../....../Q..K..";

        [SetUp]
        public void SetUp()
        {
            GameLanguage.Current = Language.Vi;
            ServiceLocator.Clear();
        }

        [TearDown]
        public void TearDown() => ServiceLocator.Clear();

        [Test]
        public void Auto_MovesRecorded_ReplaySameChecksum()
        {
            var battle = ChessBattleUiTests.RealBattle();
            while (!battle.IsOver)
                if (battle.IsPlayerTurn) battle.Play(battle.ChooseForPlayer());
                else battle.PlayEnemy();
            Assert.IsNotEmpty(battle.PlayerMoves);
            var replay = ChessReplay.Run(battle.Data, battle.Stage, battle.Team, battle.Seed, battle.PlayerMoves);
            Assert.AreEqual((battle.State.Checksum(), battle.State.TurnsUsed), (replay.Checksum, replay.TurnsUsed));
            Assert.Throws<InvalidOperationException>(() => battle.ChooseForPlayer(), "trận đã xong");
        }

        [Test]
        public void Auto_On_CancelsAim()
        {
            var input = new ChessBoardInput(BattleOn(QueenBoard));
            input.Tap(ChessBoard.Cell(0, 0));
            input.StartSkill(ChessRules.UltimateIndex);
            Assert.AreEqual(ChessRules.UltimateIndex, input.Skill);
            input.ViewOnly = true;
            Assert.AreEqual((-1, -1, true), (input.Skill, input.Target, input.Locked));
            Assert.IsNull(input.Confirm());
            input.StartSkill(ChessRules.UltimateIndex);
            Assert.AreEqual(-1, input.Skill, "nút chiêu không bấm được");
            Assert.IsFalse(input.CanCastle);
            input.ViewOnly = false;
            Assert.IsFalse(input.Locked);
            Assert.IsTrue(input.CanUse(ChessRules.UltimateIndex), "trả quyền ngay khi đang tới lượt mình");
        }

        [Test]
        public void Auto_TapBoard_OnlyViews()
        {
            var battle = BattleOn(QueenBoard);
            var input = new ChessBoardInput(battle) { ViewOnly = true };
            input.Tap(ChessBoard.Cell(0, 0));
            Assert.AreEqual(ChessTestData.Find(battle.State, 'Q').Id, input.SelectedId);
            Assert.IsNull(input.Tap(ChessBoard.Cell(0, 1)), "ô đi được cũng không đi");
            Assert.AreEqual(0, input.SelectedId);
            input.Hold(ChessBoard.Cell(2, 3));
            Assert.AreEqual(ChessTestData.Find(battle.State, 'p').Id, input.SelectedId);
            Assert.IsTrue(input.Marks().All(m => m == ChessCellMark.None));

            // Còn nợ lần đi thêm: Auto lo, tắt Auto thì tới tay người chơi.
            battle.State.ExtraMovePieceId = ChessTestData.Find(battle.State, 'Q').Id;
            input.Refresh();
            Assert.IsFalse(input.ExtraMove);
            input.ViewOnly = false;
            Assert.IsTrue(input.ExtraMove);
            Assert.AreEqual(battle.State.ExtraMovePieceId, input.SelectedId);
        }

        [Test]
        public void Auto_Off_FinishesMoveThenPlayerTurn() => WithScene(view =>
        {
            var battle = ChessBattleUiTests.RealBattle();
            view.Begin(battle);
            Click(view, Auto);
            Assert.IsFalse(view.WaitingForPlayer);
            CollectionAssert.Contains(Texts(view), "Tự động đánh");
            view.Step(UiTuning.Current.Chess.EnemyDelay / 2f);
            Assert.IsEmpty(battle.PlayerMoves, "nghỉ một nhịp rồi mới đi");
            view.Step(UiTuning.Current.Chess.EnemyDelay);
            Assert.AreEqual(1, battle.PlayerMoves.Count);

            // Tắt giữa hoạt cảnh: nước đang đi chạy nốt, địch đi, rồi tới người chơi.
            Click(view, Auto);
            for (var i = 0; i < 400 && !view.WaitingForPlayer; i++) view.Step(0.1f);
            Assert.IsTrue(view.WaitingForPlayer);
            for (var i = 0; i < 40; i++) view.Step(0.1f);
            Assert.AreEqual(1, battle.PlayerMoves.Count, "tắt rồi thì không tự đi nữa");

            // Bật rồi tắt trước khi hết nhịp: chưa đi nước nào.
            Click(view, Auto);
            Click(view, Auto);
            for (var i = 0; i < 40; i++) view.Step(0.1f);
            Assert.AreEqual(1, battle.PlayerMoves.Count);
            Assert.IsTrue(view.WaitingForPlayer);

            // Tạm dừng thì Auto cũng dừng.
            Click(view, Auto);
            Click(view, "PauseButton_PH_104x72");
            for (var i = 0; i < 40; i++) view.Step(0.1f);
            Assert.AreEqual(1, battle.PlayerMoves.Count);
        });

        [Test]
        public void Auto_Saved_ResetClears()
        {
            var save = new PlayerSave();
            Assert.IsFalse(save.BattleAuto, "mặc định tắt");
            ServiceLocator.Register(new BattleSettings(save, () => true, () => DateTime.UtcNow));
            WithScene(view =>
            {
                view.Begin(ChessBattleUiTests.RealBattle());
                Click(view, Auto);
            });
            Assert.IsTrue(save.BattleAuto);
            var loaded = JsonUtility.FromJson<PlayerSave>(JsonUtility.ToJson(save));
            ServiceLocator.Register(new BattleSettings(loaded, () => true, () => DateTime.UtcNow));
            WithScene(view =>
            {
                var battle = ChessBattleUiTests.RealBattle();
                view.Begin(battle);
                view.Step(UiTuning.Current.Chess.EnemyDelay + 0.01f);
                Assert.AreEqual(1, battle.PlayerMoves.Count, "trận sau tự đánh ngay từ nước đầu");
            });
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(new PlayerSave()), loaded);
            Assert.IsFalse(loaded.BattleAuto);
        }

        // Nút dev "Kiểm trận cờ": chạy hai lần ra một số. Ghi thời gian ra để đo, không đặt ngưỡng vì máy chạy test nhanh chậm khác nhau.
        [Test]
        public void BattleCheck_Stage110_SameChecksum()
        {
            var data = ServerDataExport.BuildFromProject(out _);
            var stage = data.Stages.Find(s => s.Id == "st_1_10");
            var team = DevOverlay.ChessTeam(data, stage, true);
            ChessBattleCheck Run(int games)
            {
                var check = new ChessBattleCheck();
                foreach (var _ in check.Run(data, stage, team, games)) { }
                return check;
            }

            Assert.AreEqual(Run(2).Checksum, Run(2).Checksum);
            TestContext.WriteLine($"CHECK 1-10: {Run(ChessBattleCheck.Games)}");
        }

        private const string Auto = "AutoButton_PH_204x72";

        private static void Click(ChessBattleView view, string name) =>
            view.transform.root.GetComponentsInChildren<Button>(true).Single(b => b.name == name).onClick.Invoke();
    }
}
