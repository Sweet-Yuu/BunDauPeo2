using System;
using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.EditorTools;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BunDauPeo.Tests
{
    // Trận cờ phía màn hình: ghi nước, chọn quân, dấu trên bàn, chữ, và scene đã dựng.
    public class ChessBattleTests
    {
        [SetUp]
        public void SetUp() => GameLanguage.Current = Language.Vi;

        private static ChessBattle Battle(uint seed = 1, params ChessEnemyData[] enemies)
        {
            var stage = new StageData { Id = "st", RecommendedLevel = 1, AiLevel = (int)ChessAiLevel.Easy };
            stage.Enemies.AddRange(enemies.Length > 0 ? enemies : new[] { ChessTestData.Enemy(ChessClass.King, 3, 5), ChessTestData.Enemy(ChessClass.Pawn, 2, 4) });
            return new ChessBattle(ChessTestData.Data(), stage, Team, seed);
        }

        private static readonly List<ChessPlacement> Team = new()
        {
            ChessTestData.Place(ChessClass.King, 3, 0), ChessTestData.Place(ChessClass.Rook, 0, 0), ChessTestData.Place(ChessClass.Knight, 1, 0),
        };

        // Bàn dựng sẵn thay cho đội hình thật, để có đúng thế cờ cần thử.
        private static ChessBattle BattleOn(string rows)
        {
            var battle = Battle();
            var board = ChessTestData.Board(battle.Data, rows);
            battle.State.Pieces.Clear();
            battle.State.Pieces.AddRange(board.Pieces);
            battle.State.Random = board.Random;
            battle.State.NoCrit = true;
            return battle;
        }

        // Xe (0,0) nhìn thẳng thấy Tốt địch (0,3); Mã địch (4,4) ngoài tầm.
        private const string RookBoard = "...k../....n./p...../....../....../R..K..";
        private static readonly int RookCell = ChessBoard.Cell(0, 0), PawnCell = ChessBoard.Cell(0, 3), KnightCell = ChessBoard.Cell(4, 4);

        private static ChessState PlayToEnd(ChessBattle battle)
        {
            for (var i = 0; i < 400 && !battle.IsOver; i++)
            {
                if (battle.IsPlayerTurn) battle.Play(ChessAi.Choose(battle.Data, battle.State, (int)ChessAiLevel.Normal));
                else battle.PlayEnemy();
            }

            return battle.State;
        }

        [Test]
        public void ChessBattle_Play_RecordsOnlyPlayerMoves()
        {
            var battle = Battle();
            Assert.Throws<InvalidOperationException>(() => battle.PlayEnemy());
            var move = battle.LegalMoves()[0];
            Assert.IsNotEmpty(battle.Play(move));
            Assert.AreEqual(1, battle.PlayerMoves.Count);
            Assert.AreEqual(move, battle.PlayerMoves[0]);
            Assert.IsFalse(battle.IsPlayerTurn);
            Assert.Throws<InvalidOperationException>(() => battle.Play(move));
            battle.PlayEnemy();
            Assert.AreEqual(1, battle.PlayerMoves.Count, "nước của địch không ghi: máy chủ tự tính lại");
        }

        [Test]
        public void ChessBattle_RecordedMoves_ReplayGivesSameChecksum()
        {
            for (uint seed = 1; seed <= 5; seed++)
            {
                var battle = Battle(seed);
                var end = PlayToEnd(battle);
                var replay = ChessReplay.Run(battle.Data, battle.Stage, Team, seed, battle.PlayerMoves);
                Assert.AreEqual(end.Checksum(), replay.Checksum, $"seed {seed}");
                Assert.AreEqual(end.Result == (int)ChessResult.Won ? ChessReplayStatus.Won : ChessReplayStatus.Lost, replay.Status, $"seed {seed}");
            }
        }

        [Test]
        public void Tap_RedFramedEnemy_Attacks()
        {
            var input = new ChessBoardInput(BattleOn(RookBoard));
            Assert.IsNull(input.Tap(RookCell), "chạm quân mình là chọn");
            Assert.AreEqual(ChessCellMark.Attack, input.Marks()[PawnCell]);
            Assert.AreEqual(ChessCellMark.Move, input.Marks()[ChessBoard.Cell(0, 1)]);

            var move = input.Tap(PawnCell);
            Assert.AreEqual((int)ChessMoveKind.Move, move.Value.Kind);
            Assert.AreEqual(PawnCell, move.Value.To);
        }

        [Test]
        public void Tap_OtherEnemy_ShowsInfo()
        {
            var input = new ChessBoardInput(BattleOn(RookBoard));
            input.Tap(RookCell);
            Assert.AreEqual(ChessCellMark.None, input.Marks()[KnightCell]);
            Assert.IsNull(input.Tap(KnightCell), "địch không viền đỏ thì chỉ xem");
            Assert.AreEqual(KnightCell, input.Selected.Cell);
            Assert.IsTrue(input.Marks().All(m => m == ChessCellMark.None), "xem địch thì không hiện ô đi");
        }

        [Test]
        public void Hold_AnyEnemy_ShowsInfo()
        {
            foreach (var cell in new[] { PawnCell, KnightCell })
            {
                var battle = BattleOn(RookBoard);
                var input = new ChessBoardInput(battle);
                input.Tap(RookCell);
                input.Hold(cell);
                Assert.AreEqual(cell, input.Selected.Cell);
                Assert.IsEmpty(battle.PlayerMoves);
            }
        }

        // Review Focus 2: bấm dồn khi hoạt cảnh đang chạy không được thành nước thứ hai.
        [Test]
        public void Tap_WhileEventsPlaying_Ignored()
        {
            var battle = BattleOn(RookBoard);
            var input = new ChessBoardInput(battle);
            input.Tap(RookCell);
            input.Lock();
            for (var cell = 0; cell < ChessBoard.Cells; cell++) Assert.IsNull(input.Tap(cell));
            input.StartSkill(0);
            Assert.AreEqual(-1, input.Skill);
            Assert.IsNull(input.Confirm());
            Assert.IsNull(input.SkipExtra());

            battle.Play(battle.LegalMoves()[0]);
            input.Refresh();
            Assert.IsTrue(input.Locked, "tới lượt địch vẫn khoá");
            battle.PlayEnemy();
            input.Refresh();
            Assert.IsFalse(input.Locked);
        }

        [Test]
        public void Skill_PickCell_NeedsConfirm_CancelKeepsTurn()
        {
            var battle = BattleOn(RookBoard);
            var input = new ChessBoardInput(battle);
            input.Tap(RookCell);
            const int Sweep = 3;
            input.StartSkill(Sweep);
            Assert.AreEqual(Sweep, input.Skill);
            Assert.IsTrue(input.CanConfirm, "chiêu quanh mình chỉ có một chỗ dùng nên chọn sẵn");
            Assert.AreNotEqual(ChessCellMark.None, input.Marks()[PawnCell] & ChessCellMark.Area);
            input.Cancel();
            Assert.IsNull(input.Confirm());
            Assert.IsEmpty(battle.PlayerMoves);

            input.StartSkill(Sweep);
            var move = input.Confirm().Value;
            Assert.AreEqual(((int)ChessMoveKind.Skill, Sweep), (move.Kind, move.Skill));
            Assert.IsNotEmpty(battle.Play(move));
        }

        [Test]
        public void ExtraMove_OnlyThatPieceMoves_CanSkip()
        {
            var battle = BattleOn("...k../....../....../....../....../Q..K..");
            var input = new ChessBoardInput(battle);
            var queen = ChessBoard.Cell(0, 0);
            input.Tap(queen);
            input.StartSkill(2);
            Assert.IsFalse(input.CanConfirm);
            input.Tap(ChessBoard.Cell(0, 2));
            battle.Play(input.Confirm().Value);
            input.Refresh();

            Assert.IsTrue(input.ExtraMove);
            Assert.AreEqual(ChessBoard.Cell(0, 2), input.Selected.Cell, "quân đi thêm được chọn sẵn");
            battle.Play(input.SkipExtra().Value);
            Assert.IsFalse(battle.IsPlayerTurn);
        }

        [Test]
        public void TurnCounter_StartsAt00Of50()
        {
            var battle = Battle();
            Assert.AreEqual("00/50", ChessViewText.Turns(battle.State.TurnsUsed, battle.Data.Chess.TurnLimit));
        }

        [Test]
        public void StatusLine_ListsEveryStatusWithTurnsLeft()
        {
            var piece = new ChessPiece();
            Assert.AreEqual("Không có hiệu ứng", ChessViewText.StatusLine(piece));
            piece.Statuses.Add(new ChessStatus { Kind = (int)ChessEffectKind.CritBonus, Value = 50, TurnsLeft = 2 });
            piece.Statuses.Add(new ChessStatus { Kind = (int)ChessEffectKind.TakenPercent, Value = 60, TurnsLeft = 1 });
            Assert.AreEqual("+50% chí mạng, còn 2 lượt\nNhận 60% sát thương, còn 1 lượt", ChessViewText.StatusLine(piece));
            piece.Statuses.Clear();
            piece.Statuses.Add(new ChessStatus { Kind = (int)ChessEffectKind.Stun, TurnsLeft = 1 });
            Assert.AreEqual("Choáng tới đầu lượt sau của bên này", ChessViewText.StatusLine(piece), "không ghi số: choáng kéo qua lượt đối thủ");
        }

        // ---- Scene đã dựng ----

        private static void WithScene(Action<ChessBattleView> check) => RestaurantSceneTests.WithScene(ProjectSetup.ChessBattleScenePath,
            scene => check(scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ChessBattleView>(true)).Single()));

        private static CharacterDefinition Real(string id) =>
            AssetDatabase.LoadAssetAtPath<CharacterDefinition>($"Assets/_Project/Characters/Data/new/Characters/{id}.asset");

        private static string[] Texts(Component root) =>
            root.GetComponentsInChildren<Text>().Where(t => t.gameObject.activeInHierarchy).Select(t => t.text).ToArray();

        [Test]
        public void SkillPanel_CooldownShowsMovesLeft() => WithScene(view =>
        {
            var battle = BattleOn(RookBoard);
            var input = new ChessBoardInput(battle);
            input.Tap(RookCell);
            input.Selected.Cooldowns[1] = 3;
            input.Refresh();
            var panel = view.GetComponentInChildren<ChessSkillPanel>(true);
            panel.Show(input.Selected, Real("char_mam_tom"), input);

            var texts = Texts(panel);
            CollectionAssert.Contains(texts, "Còn chờ 3 nước");
            CollectionAssert.Contains(texts, "3");
            Assert.AreEqual(4, panel.GetComponentsInChildren<ChessSkillButton>().Length);
            Assert.IsFalse(panel.GetComponentsInChildren<ChessSkillButton>()[1].GetComponent<Button>().interactable);
        });

        [Test]
        public void SkillPanel_AroundSkill_NeverSaysNoTarget() => WithScene(view =>
        {
            // Quân đang choáng: chiêu xám, nhưng chiêu quanh mình không đòi mục tiêu.
            var input = new ChessBoardInput(BattleOn(RookBoard));
            input.Tap(RookCell);
            input.Selected.Statuses.Add(new ChessStatus { Kind = (int)ChessEffectKind.Stun, TurnsLeft = 1 });
            input.Refresh();
            var panel = view.GetComponentInChildren<ChessSkillPanel>(true);
            panel.Show(input.Selected, Real("char_mam_tom"), input);
            var sweep = panel.GetComponentsInChildren<ChessSkillButton>()[3];
            CollectionAssert.Contains(Texts(sweep), Real("char_mam_tom").ChessUltimate.Description);
            Assert.IsFalse(sweep.GetComponent<Button>().interactable);
        });

        [Test]
        public void SkillPanel_Enemy_ViewOnly() => WithScene(view =>
        {
            var input = new ChessBoardInput(BattleOn(RookBoard));
            input.Hold(KnightCell);
            var panel = view.GetComponentInChildren<ChessSkillPanel>(true);
            panel.Show(input.Selected, Real("char_cha_com"), input);
            CollectionAssert.Contains(Texts(panel), "Chỉ để xem");
            Assert.IsTrue(panel.GetComponentsInChildren<Button>().All(b => !b.interactable));
        });

        [Test]
        public void UnitCard_ShowsClassText() => WithScene(view =>
        {
            var card = view.GetComponentInChildren<ChessUnitCard>(true);
            var piece = ChessTestData.Find(BattleOn(RookBoard).State, 'R');
            piece.Hp = 94;
            card.Show(piece, Real("char_mam_tom"), 4);
            CollectionAssert.Contains(Texts(card), "Class: <color=#1F5EBF>Xe</color> · Máu 94/170");
            Assert.AreEqual(6, Enumerable.Range(1, 6).Select(c => UiPalette.Current.Chess.ClassText((ChessClass)c)).Distinct().Count(), "mỗi class một màu");

            piece.Side = (int)ChessSide.Enemy;
            card.Show(piece, Real("char_mam_tom"), 4);
            CollectionAssert.Contains(Texts(card), "Xe địch · cấp 4");
        });

        [Test]
        public void Scene_HasNoMissingReferences() => WithScene(view =>
        {
            foreach (var behaviour in view.transform.root.GetComponentsInChildren<MonoBehaviour>(true)
                         .Concat(AssetDatabase.LoadAssetAtPath<GameObject>(ChessBattleBuilder.PiecePrefabPath).GetComponentsInChildren<MonoBehaviour>(true)))
            {
                if (behaviour.GetType().Name.StartsWith("Chess") == false && behaviour is not FramePlayer) continue;
                var property = new SerializedObject(behaviour).GetIterator();
                while (property.NextVisible(true))
                    if (property.propertyType == SerializedPropertyType.ObjectReference)
                        Assert.IsNotNull(property.objectReferenceValue, $"{behaviour.name} ({behaviour.GetType().Name}).{property.propertyPath}");
            }
        });

        // Mô tả dài nhất vẫn nằm trọn trong ô chiêu, ở cả hai ngôn ngữ, với chữ không nhỏ hơn 16.
        [Test]
        public void SkillLine_FitsBox_BothLanguages() => WithScene(view =>
        {
            var line = view.GetComponentsInChildren<Text>(true).First(t => t.name == "SkillLine");
            foreach (var language in new[] { Language.Vi, Language.En })
            {
                GameLanguage.Current = language;
                foreach (var skill in LocalizationTablesTests.Assets(typeof(ChessSkillDefinition)).Cast<ChessSkillDefinition>())
                {
                    var settings = line.GetGenerationSettings(line.rectTransform.rect.size);
                    settings.resizeTextForBestFit = false;
                    settings.fontSize = 16;
                    settings.scaleFactor = 1f;
                    var height = new TextGenerator().GetPreferredHeight(skill.Description, settings);
                    Assert.LessOrEqual(height, line.rectTransform.rect.height, $"{language} {skill.name}: {skill.Description}");
                }
            }

            GameLanguage.Current = Language.Vi;
        });

        // Ô số i phải nằm đúng chỗ: hàng 0 ở dưới cùng, cột 0 ở bên trái.
        [Test]
        public void Scene_CellsInBoardOrder() => WithScene(view =>
        {
            var board = view.Board;
            Assert.Less(board.Position(ChessBoard.Cell(0, 0)).y, board.Position(ChessBoard.Cell(0, 5)).y);
            Assert.Less(board.Position(ChessBoard.Cell(0, 0)).x, board.Position(ChessBoard.Cell(5, 0)).x);
            for (var i = 0; i < ChessBoard.Cells; i++)
                Assert.AreEqual($"Cell_{ChessBoard.Column(i)}_{ChessBoard.Row(i)}", board.CellAt(i).name);
        });

        // ---- Quân cờ và hoạt ảnh ----

        [Test]
        public void FramePlayer_FrameAt_LoopsAndClamps()
        {
            foreach (var (seconds, loop, frame) in new[] { (0f, true, 0), (0.13f, true, 1), (0.5f, true, 0), (0.13f, false, 1), (0.5f, false, 3), (9f, false, 3), (-1f, true, 0) })
                Assert.AreEqual(frame, FramePlayer.FrameAt(seconds, 8f, 4, loop), $"{seconds} loop {loop}");
            Assert.AreEqual(0, FramePlayer.FrameAt(1f, 8f, 0, true));
        }

        [Test]
        public void FramePlayer_EmptyClip_CallsDoneNoError()
        {
            var player = new GameObject("p", typeof(Image)).AddComponent<FramePlayer>();
            try
            {
                var done = 0;
                player.Play(null, 1f, () => done++);
                player.Play(ScriptableObject.CreateInstance<FrameClip>(), 1f, () => done++);
                Assert.AreEqual(2, done);
                Assert.IsFalse(player.Playing);
                player.Tick(1f);
            }
            finally
            {
                Object.DestroyImmediate(player.gameObject);
            }
        }

        private static void WithPiece(bool enemy, Action<ChessPieceView> check)
        {
            var view = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ChessBattleBuilder.PiecePrefabPath)).GetComponent<ChessPieceView>();
            try
            {
                var piece = new ChessPiece { Id = 1, Cell = 14, Hp = 50, MaxHp = 100, Side = (int)(enemy ? ChessSide.Enemy : ChessSide.Player) };
                view.Bind(piece, Real("char_cha_com"), enemy);
                check(view);
            }
            finally
            {
                Object.DestroyImmediate(view.gameObject);
            }
        }

        [Test]
        public void PieceView_Face_LeftFlips_SameColumnKeeps() => WithPiece(false, view =>
        {
            view.Face(ChessBoard.Cell(3, 0), ChessBoard.Cell(1, 2));
            Assert.IsFalse(view.FacingRight);
            view.Face(ChessBoard.Cell(1, 2), ChessBoard.Cell(1, 5));
            Assert.IsFalse(view.FacingRight, "cùng cột giữ hướng cũ");
            view.Face(ChessBoard.Cell(1, 5), ChessBoard.Cell(2, 5));
            Assert.IsTrue(view.FacingRight);
            Assert.AreEqual(Vector3.one, view.transform.localScale, "chỉ lật hình, không lật thanh máu");
        });

        [Test]
        public void PieceView_StartFacing_PlayerRight_EnemyLeft()
        {
            WithPiece(false, view => Assert.IsTrue(view.FacingRight));
            WithPiece(true, view => Assert.IsFalse(view.FacingRight));
        }

        [Test]
        public void PieceView_NoClassIcon()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChessBattleBuilder.PiecePrefabPath);
            var names = prefab.GetComponentsInChildren<Transform>(true).Select(t => t.name).ToArray();
            Assert.IsEmpty(names.Where(n => n.Contains("Class") || n.Contains("Icon")));
            Assert.AreEqual(1, prefab.GetComponentsInChildren<FramePlayer>(true).Length);
        }

        [Test]
        public void ProjectClips_HaveAllFramesAndSpeeds()
        {
            var cat = Real("char_cha_com").Animations;
            foreach (var (clip, frames, loop) in new[]
                     {
                         (cat.Idle, 2, true), (cat.Walk, 4, true), (cat.Attack, 4, false), (cat.Hurt, 3, false),
                         (cat.Cast, 4, false), (cat.Down, 4, false), (cat.Promote, 4, false),
                     })
            {
                Assert.AreEqual((frames, loop, 8f), (clip.Frames.Count, clip.Loop, clip.FramesPerSecond), clip.name);
                Assert.IsTrue(clip.Frames.All(f => f != null), clip.name);
            }

            foreach (var skill in LocalizationTablesTests.Assets(typeof(ChessSkillDefinition)).Cast<ChessSkillDefinition>())
            {
                Assert.AreEqual((4, false, 12f), (skill.Effect.Frames.Count, skill.Effect.Loop, skill.Effect.FramesPerSecond), skill.name);
                Assert.IsNotNull(skill.Icon, skill.name);
            }
        }

        // ---- Nút dev ----

        [Test]
        public void DevTrialTeams_AreLegalAtStageLevel()
        {
            var data = ServerDataExport.BuildFromProject(out _);
            var stage = data.Stages.Find(s => s.Id == "st_1_4");
            foreach (var queen in new[] { false, true })
            {
                var team = DevOverlay.ChessTeam(data, stage, queen);
                Assert.AreEqual(5, team.Count);
                Assert.AreEqual(ChessFormationError.None, ChessRules.CheckFormation(data, team), $"queen {queen}");
                Assert.IsTrue(team.All(t => t.Level == stage.RecommendedLevel));
                Assert.AreEqual(queen, team.Any(t => data.Characters.Find(c => c.Id == t.CharacterId).ChessClass == (int)ChessClass.Queen));
            }
        }
    }
}
