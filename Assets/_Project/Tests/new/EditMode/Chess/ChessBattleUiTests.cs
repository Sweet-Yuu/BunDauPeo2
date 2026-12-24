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
using static BunDauPeo.Tests.ChessBattleTests;
using Object = UnityEngine.Object;

namespace BunDauPeo.Tests
{
    // Màn trận sau chơi thử 1 (spec Trận cờ 6.1, 6.2, 6.4): hiệu ứng dạng icon, giữ để xem, trạng thái, nhập thành bằng nút, tên class.
    public class ChessBattleUiTests
    {
        [SetUp]
        public void SetUp() => GameLanguage.Current = Language.Vi;

        [TearDown]
        public void TearDown() => GameLanguage.Current = Language.Vi;

        private static ChessSkillDefinition Skill(string id) => AssetDatabase.LoadAssetAtPath<ChessSkillDefinition>(ChessDataSetup.SkillPath(id));

        private static ChessSkillDefinition[] AllSkills() => LocalizationTablesTests.Assets(typeof(ChessSkillDefinition)).Cast<ChessSkillDefinition>().ToArray();

        private static string[] ChipTexts(string id) => ChessEffectText.Chips(Skill(id)).Select(c => c.Text).ToArray();

        private static ChessStatus Status(ChessEffectKind kind, int value, int turns = 1) => new() { Kind = (int)kind, Value = value, TurnsLeft = turns };

        // Trận với mèo thật của dự án: màn hình tra tên, hình theo Id thật.
        internal static ChessBattle RealBattle()
        {
            var data = ServerDataExport.BuildFromProject(out _);
            var stage = data.Stages.Find(s => s.Id == "st_1_4");
            return new ChessBattle(data, stage, DevOverlay.ChessTeam(data, stage, true), 1);
        }

        // ---- Hiệu ứng của chiêu ----

        [Test]
        public void Chips_All25Skills_OneOrTwo_WithIconAndText() => WithScene(view =>
        {
            var skills = AllSkills();
            Assert.AreEqual(25, skills.Length);
            var label = view.GetComponentsInChildren<Text>(true).First(t => t.name == "ChipText");
            var room = ((RectTransform)label.transform.parent.parent).rect.width;
            foreach (var language in new[] { Language.Vi, Language.En })
            {
                GameLanguage.Current = language;
                foreach (var skill in skills)
                {
                    var chips = ChessEffectText.Chips(skill);
                    Assert.That(chips.Count, Is.InRange(1, 2), skill.name);
                    foreach (var chip in chips)
                    {
                        Assert.IsNotNull(chip.Icon, skill.name);
                        Assert.IsNotEmpty(chip.Text, skill.name);
                        StringAssert.DoesNotContain("chess.", chip.Text, "thiếu chữ trong bảng");
                    }

                    // Icon 44, cách chữ 4, cách nhau 6: cả hàng phải lọt trong nút với phông của game.
                    var settings = label.GetGenerationSettings(new Vector2(1000f, 60f));
                    settings.scaleFactor = 1f;
                    var width = chips.Sum(c => 48f + new TextGenerator().GetPreferredWidth(c.Text, settings)) + 6f * (chips.Count - 1);
                    Assert.LessOrEqual(width, room, $"{language} {skill.name}: {string.Join(" | ", chips.Select(c => c.Text))}");
                }
            }
        });

        [Test]
        public void Chips_Move_LimitOrClassName()
        {
            CollectionAssert.AreEqual(new[] { "Như Mã" }, ChipTexts("step_back"));
            CollectionAssert.AreEqual(new[] { "Đi 3 ô" }, ChipTexts("knight_dash"));
            CollectionAssert.AreEqual(new[] { "Đi 2 lần" }, ChipTexts("double_dash"));
            CollectionAssert.AreEqual(new[] { "150%", "Đi tiếp" }, ChipTexts("final_pounce"));
            CollectionAssert.AreEqual(new[] { "−3 nước" }, ChipTexts("command"));
            CollectionAssert.AreEqual(new[] { "50%", "Choáng" }, ChipTexts("ram"));
            CollectionAssert.AreEqual(new[] { "50%", "−60%" }, ChipTexts("never_give_up"));
        }

        [Test]
        public void Chips_Curse_NotGuardIcon()
        {
            var curse = ChessEffectText.Chips(Skill("curse"))[0];
            var guard = ChessEffectText.Chips(Skill("guard"))[0];
            Assert.AreEqual(("+50%", "−50%"), (curse.Text, guard.Text));
            Assert.AreNotEqual(curse.Icon, guard.Icon);
            Assert.AreNotEqual(curse.Color, guard.Color);
        }

        [Test]
        public void EffectStyles_EveryKind_HasIconAndColor()
        {
            var palette = UiPalette.Current.Chess;
            foreach (ChessEffectKind kind in Enum.GetValues(typeof(ChessEffectKind)))
            foreach (var value in new[] { 50, 150 })
            {
                var style = palette.Effect(kind, value);
                Assert.IsNotNull(style.Icon, $"{kind} {value}");
                Assert.AreEqual(1f, style.Text.a, $"{kind} {value}");
                Assert.AreNotEqual(Color.black, style.Text, $"{kind} {value}: chưa có dòng trong bảng màu");
            }

            Assert.AreEqual(11, palette.Effects.Select(e => e.Icon).Distinct().Count(), "mỗi hiệu ứng một hình");
        }

        [Test]
        public void EffectTip_ListsEveryEffect_WithTurns() => WithScene(view =>
        {
            var tip = view.GetComponentInChildren<EffectTipView>(true);
            foreach (var language in new[] { Language.En, Language.Vi })
            {
                GameLanguage.Current = language;
                foreach (var skill in AllSkills())
                {
                    var lines = ChessEffectText.Lines(skill);
                    Assert.AreEqual(skill.Effects.Count, lines.Count, skill.name);
                    Assert.IsTrue(lines.All(l => l.Icon != null && l.Text != "" && !l.Text.Contains("chess.") && !l.Title.Contains("chess.")), skill.name);
                    tip.Show(skill.DisplayName, skill.Description, lines, view.Board.CellAt(0).Rect);
                    Assert.AreEqual(lines.Count, Texts(tip).Count(t => lines.Any(l => l.Text == t)), skill.name);
                    foreach (var text in tip.GetComponentsInChildren<Text>().Where(x => x.name.EndsWith("Title")))
                        Assert.GreaterOrEqual(text.rectTransform.rect.height, text.fontSize, $"{skill.name} {text.name}: dòng bị ép, chữ đè nhau");
                }
            }

            var line = ChessEffectText.Lines(Skill("never_give_up"))[1];
            Assert.AreEqual(("Sát thương nhận −60% · 2 lượt", "Chỉ nhận 40% sát thương."), (line.Title, line.Text));
            Assert.AreEqual("Tấn công ×1,5.", ChessEffectText.Lines(Skill("rally"))[0].Text);
            Assert.AreEqual("Đi như Xe, tối đa 3 ô, nhảy qua quân khác.", ChessEffectText.Lines(Skill("knight_dash"))[0].Text);
            Assert.AreEqual("Nguyền +50% · còn 2 lượt", ChessEffectText.Line(Status(ChessEffectKind.TakenPercent, 150, 2)).Title);
            Assert.AreEqual("Choáng", ChessEffectText.Line(Status(ChessEffectKind.Stun, 0)).Title, "không ghi số: choáng kéo qua lượt đối thủ");
            tip.Hide();
            Assert.IsFalse(tip.IsOpen);
        });

        // ---- Nút chiêu ----

        private static CharacterDefinition Rook => Real("char_mam_tom");

        private static (ChessBoardInput Input, ChessSkillButton[] Buttons) Panel(ChessBattleView view, Action<ChessPiece> change)
        {
            var input = new ChessBoardInput(BattleOn(RookBoard));
            input.Tap(RookCell);
            change(input.Selected);
            input.Refresh();
            var panel = view.GetComponentInChildren<ChessSkillPanel>(true);
            panel.Show(input.Selected, Rook, input);
            return (input, panel.GetComponentsInChildren<ChessSkillButton>(true));
        }

        [Test]
        public void SkillButton_Stunned_ShowsStunReason() => WithScene(view =>
        {
            var (_, buttons) = Panel(view, p => p.Statuses.Add(Status(ChessEffectKind.Stun, 0)));
            foreach (var button in buttons)
            {
                CollectionAssert.Contains(Texts(button), "Đang choáng");
                Assert.IsFalse(button.GetComponent<Button>().interactable);
            }
        });

        [Test]
        public void SkillButton_CooldownAndStunned_ShowsNumber() => WithScene(view =>
        {
            var (_, buttons) = Panel(view, p =>
            {
                p.Statuses.Add(Status(ChessEffectKind.Stun, 0));
                p.Cooldowns[0] = 2;
            });
            CollectionAssert.Contains(Texts(buttons[0]), "2");
            CollectionAssert.DoesNotContain(Texts(buttons[0]), "Đang choáng");
            CollectionAssert.Contains(Texts(buttons[0]), "−50%", "hiệu ứng vẫn thấy");
        });

        [Test]
        public void SkillButton_NoTarget_ShowsReason() => WithScene(view =>
        {
            // Húc cần địch ở ô kề; Tốt địch đang cách 3 ô.
            var (input, buttons) = Panel(view, _ => { });
            Assert.IsFalse(input.CanUse(1));
            CollectionAssert.Contains(Texts(buttons[1]), "Chưa có mục tiêu");
            CollectionAssert.DoesNotContain(Texts(buttons[0]), "Chưa có mục tiêu");
        });

        [Test]
        public void HoldSkill_DoesNotStartSkill() => WithScene(view =>
        {
            view.Begin(RealBattle());
            var tip = view.GetComponentInChildren<EffectTipView>(true);
            var usable = Enumerable.Range(0, 4).First(view.Input.CanUse);
            var button = view.GetComponentsInChildren<ChessSkillButton>(true)[usable];
            var hold = button.GetComponent<HoldPress>();

            hold.OnPointerDown(null);
            hold.Tick(UiTuning.Current.Chess.HoldSeconds * 0.5f);
            Assert.IsFalse(tip.IsOpen, "chưa đủ lâu");
            hold.Tick(UiTuning.Current.Chess.HoldSeconds);
            Assert.IsTrue(tip.IsOpen);
            hold.OnPointerUp(null);
            button.GetComponent<Button>().onClick.Invoke();
            Assert.IsFalse(tip.IsOpen, "thả tay là đóng");
            Assert.AreEqual(-1, view.Input.Skill, "lần giữ không tính là bấm chiêu");

            hold.OnPointerDown(null);
            hold.OnPointerUp(null);
            button.GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual(usable, view.Input.Skill, "bấm thường vẫn vào chiêu");
        });

        // ---- Trạng thái và tên class ----

        [Test]
        public void StatusIcons_OnePerStatus_WithTurnsLeft() => WithScene(view =>
        {
            var card = view.GetComponentInChildren<ChessUnitCard>(true);
            var piece = ChessTestData.Find(BattleOn(RookBoard).State, 'R');
            card.Show(piece, Rook, 4);
            CollectionAssert.Contains(Texts(card), "Không có trạng thái");
            Assert.IsEmpty(card.GetComponentsInChildren<ChessStatusIcon>());

            // Hai cái cùng loại vẫn hai icon vì hết ở hai lúc khác nhau.
            piece.Statuses.Add(Status(ChessEffectKind.CritBonus, 50, 2));
            piece.Statuses.Add(Status(ChessEffectKind.CritBonus, 50, 1));
            piece.Statuses.Add(Status(ChessEffectKind.TakenPercent, 150, 3));
            card.Show(piece, Rook, 4);
            var icons = card.GetComponentsInChildren<ChessStatusIcon>();
            CollectionAssert.AreEqual(new[] { "2", "1", "3" }, icons.Select(i => Texts(i).Single()));
            CollectionAssert.DoesNotContain(Texts(card), "Không có trạng thái");
            while (piece.Statuses.Count < 10) piece.Statuses.Add(Status(ChessEffectKind.AttackPercent, 150));
            card.Show(piece, Rook, 4);
            Assert.AreEqual(10, card.GetComponentsInChildren<ChessStatusIcon>().Length);
        });

        [Test]
        public void PieceStatus_StunFirst_ThenPlusCount() => WithPiece(false, view =>
        {
            var palette = UiPalette.Current.Chess;
            var cat = Real("char_cha_com");
            var piece = new ChessPiece { Id = 1, Cell = 14, Hp = 50, MaxHp = 100, Class = (int)ChessClass.Knight };
            Assert.IsFalse(view.GetComponentsInChildren<Image>().Any(i => i.name.StartsWith("PieceStatus")));
            foreach (var (add, sprite, more) in new[]
                     {
                         (Status(ChessEffectKind.CritBonus, 50), palette.Effect(ChessEffectKind.CritBonus, 50).Icon, null),
                         (Status(ChessEffectKind.AttackPercent, 150), palette.Effect(ChessEffectKind.AttackPercent, 150).Icon, "+1"),
                         (Status(ChessEffectKind.TakenPercent, 150), palette.Effect(ChessEffectKind.TakenPercent, 150).Icon, "+2"),
                         (Status(ChessEffectKind.TakenPercent, 50), palette.Effect(ChessEffectKind.TakenPercent, 150).Icon, "+3"),
                         (Status(ChessEffectKind.Stun, 0), palette.Effect(ChessEffectKind.Stun, 0).Icon, "+4"),
                     })
            {
                piece.Statuses.Add(add);
                view.Bind(piece, cat, false);
                Assert.AreEqual(sprite, view.GetComponentsInChildren<Image>().Single(i => i.name.StartsWith("StatusPicture")).sprite, $"{piece.Statuses.Count} trạng thái");
                Assert.AreEqual(more, view.GetComponentsInChildren<Text>().SingleOrDefault(t => t.name == "StatusMore")?.text);
            }
        });

        [Test]
        public void PieceLabel_ClassText_CanTurnOff() => WithPiece(true, view =>
        {
            var tuning = UiTuning.Current.Chess;
            var piece = new ChessPiece { Id = 1, Cell = 14, Hp = 50, MaxHp = 100, Class = (int)ChessClass.Knight };
            var label = view.GetComponentsInChildren<Text>(true).Single(t => t.name == "LabelText");
            try
            {
                view.Bind(piece, Real("char_cha_com"), true);
                Assert.IsTrue(label.gameObject.activeInHierarchy);
                Assert.AreEqual(("Mã", UiPalette.Current.Chess.KnightText), (label.text, label.color));
                tuning.ShowClassText = false;
                view.Bind(piece, Real("char_cha_com"), true);
                Assert.IsFalse(label.gameObject.activeInHierarchy);
            }
            finally
            {
                tuning.ShowClassText = true;
            }
        });

        // ---- Nhập thành ----

        private const string OneRook = "...k../....../....../....../....../R..K.N";
        private const string TwoRooks = "...k../....../....../....../....../R.K.R.";

        [Test]
        public void Tap_RookWhileKingSelected_SelectsRook_NoCastle()
        {
            var battle = BattleOn(OneRook);
            var input = new ChessBoardInput(battle);
            input.Tap(ChessBoard.Cell(3, 0));
            Assert.AreEqual(ChessCellMark.None, input.Marks()[RookCell], "bỏ chấm đi được ở ô Xe");
            Assert.IsNull(input.Tap(RookCell));
            Assert.AreEqual(RookCell, input.Selected.Cell);
        }

        [Test]
        public void CastleButton_OnlyWhenLegal_KingOrRook() => WithScene(view =>
        {
            var input = new ChessBoardInput(BattleOn(OneRook));
            var panel = view.GetComponentInChildren<ChessSkillPanel>(true);
            foreach (var (column, legal) in new[] { (3, true), (0, true), (5, false) })
            {
                input.Tap(ChessBoard.Cell(column, 0));
                Assert.AreEqual(legal, input.CanCastle, $"cột {column}");
                panel.Show(input.Selected, Rook, input);
                Assert.AreEqual(legal, panel.GetComponentsInChildren<Button>().Any(b => b.name == "CastleButton_PH_450x108"), $"nút ở cột {column}");
            }

            input.Tap(ChessBoard.Cell(3, 5));
            Assert.IsFalse(input.CanCastle, "đang xem Vua địch");
            input.Tap(ChessBoard.Cell(3, 0));
            input.Lock();
            Assert.IsFalse(input.CanCastle, "đang phát hoạt cảnh");
            var blocked = new ChessBoardInput(BattleOn("...k../....../....../....../....../RN.K.."));
            blocked.Tap(ChessBoard.Cell(3, 0));
            Assert.IsFalse(blocked.CanCastle, "có quân chắn");
        });

        [Test]
        public void Castle_Confirm_ReturnsCastleMove()
        {
            foreach (var from in new[] { 3, 0 })
            {
                var battle = BattleOn(OneRook);
                var input = new ChessBoardInput(battle);
                input.Tap(ChessBoard.Cell(from, 0));
                input.StartCastle();
                Assert.IsTrue(input.Castling && input.CanConfirm);
                var (king, rook) = (input.CastleKingCell, input.CastleRookCell);
                Assert.AreEqual(ChessCellMark.Castle, input.Marks()[king]);
                Assert.IsEmpty(battle.PlayerMoves, "chưa bấm Dùng");
                input.Cancel();
                Assert.IsNull(input.Confirm());

                input.StartCastle();
                var move = input.Confirm().Value;
                Assert.AreEqual(((int)ChessMoveKind.Castle, RookCell), (move.Kind, move.To));
                battle.Play(move);
                Assert.AreEqual((king, rook), (ChessTestData.Find(battle.State, 'K').Cell, ChessTestData.Find(battle.State, 'R').Cell), "bóng mờ đúng chỗ sẽ đứng");
            }
        }

        [Test]
        public void Castle_TwoRooks_NearestFirst_TapSwitches()
        {
            var input = new ChessBoardInput(BattleOn("...k../....../....../....../....../R...KR"));
            input.Tap(ChessBoard.Cell(4, 0));
            input.StartCastle();
            Assert.AreEqual(ChessBoard.Cell(5, 0), input.Confirm().Value.To, "Xe gần hơn");

            input = new ChessBoardInput(BattleOn(TwoRooks));
            input.Tap(ChessBoard.Cell(2, 0));
            input.StartCastle();
            Assert.IsTrue(input.CanSwitchRook);
            Assert.AreEqual(ChessBoard.Cell(0, 0), input.Confirm().Value.To, "bằng nhau thì Xe bên trái");
            Assert.AreEqual(ChessCellMark.Move, input.Marks()[ChessBoard.Cell(4, 0)], "Xe kia chạm được");
            Assert.IsNull(input.Tap(ChessBoard.Cell(4, 0)));
            Assert.AreEqual(ChessBoard.Cell(4, 0), input.Confirm().Value.To);
            Assert.IsNull(input.Tap(ChessBoard.Cell(3, 3)));
            Assert.IsTrue(input.Castling, "chạm chỗ khác không đổi gì");

            input.Cancel();
            input.Tap(ChessBoard.Cell(4, 0));
            input.StartCastle();
            Assert.IsFalse(input.CanSwitchRook, "chọn Xe thì chỉ nhập thành với Xe đó");
            Assert.AreEqual(ChessBoard.Cell(4, 0), input.Confirm().Value.To);
        }

        // ---- Cách dùng chiêu, xem, bỏ trận ----

        [Test]
        public void AimKind_FromSkillTarget_BannerText()
        {
            var expected = new Dictionary<ChessTarget, string>
            {
                [ChessTarget.Ally] = "Chọn mục tiêu", [ChessTarget.AllyOther] = "Chọn mục tiêu", [ChessTarget.Enemy] = "Chọn mục tiêu", [ChessTarget.Move] = "Chọn mục tiêu",
                [ChessTarget.Cell] = "Vuốt để đặt chiêu", [ChessTarget.Self] = "Bấm Dùng để tung chiêu", [ChessTarget.Around] = "Bấm Dùng để tung chiêu",
            };
            foreach (ChessTarget target in Enum.GetValues(typeof(ChessTarget)))
                Assert.AreEqual(expected[target], ChessViewText.AimBanner(ChessBoardInput.AimKindOf(target)), target.ToString());

            var input = new ChessBoardInput(BattleOn(RookBoard));
            input.Tap(RookCell);
            input.StartSkill(3);
            Assert.AreEqual(ChessAimKind.FromSelf, input.AimKind);
        }

        [Test]
        public void FromSelf_NoHit_UseEnabled()
        {
            // Càn quét khi không địch nào cùng hàng, cột.
            var input = new ChessBoardInput(BattleOn("...k../....n./....../....../....../R.K..."));
            input.Tap(RookCell);
            input.StartSkill(3);
            Assert.IsTrue(input.CanConfirm);
            Assert.AreEqual((int)ChessMoveKind.Skill, input.Confirm().Value.Kind);
        }

        [Test]
        public void View_WhileEnemyTurn_Allowed()
        {
            var battle = BattleOn(RookBoard);
            var input = new ChessBoardInput(battle);
            input.Tap(RookCell);
            var strike = input.Tap(PawnCell).Value;
            input.Lock();
            battle.Play(strike);
            Assert.IsNull(input.Tap(PawnCell));
            Assert.AreEqual(input.Selected.MaxHp, input.Selected.Hp, "hoạt cảnh chưa xong thì chưa lộ máu mới");

            input.Refresh();
            Assert.IsTrue(input.Locked);
            Assert.IsNull(input.Tap(KnightCell));
            Assert.AreEqual(KnightCell, input.Selected.Cell);
            input.Hold(ChessBoard.Cell(3, 0));
            Assert.AreEqual((int)ChessClass.King, input.Selected.Class);
            Assert.IsNull(input.Confirm());
            Assert.AreEqual(1, battle.PlayerMoves.Count);
        }

        [Test]
        public void Leave_AsksConfirm_StaminaNotReturned() => WithScene(view =>
        {
            view.Begin(RealBattle());
            Button Named(string name) => view.transform.root.GetComponentsInChildren<Button>(true).Single(b => b.name == name);
            GameObject ask = Named("LeaveYesButton_PH_340x110").transform.parent.parent.gameObject;
            Named("PauseButton_PH_104x72").onClick.Invoke();
            Assert.IsFalse(ask.activeSelf);
            Named("LeaveButton_PH_340x110").onClick.Invoke();
            Assert.IsTrue(ask.activeSelf, "hỏi lại, chưa rời trận");
            StringAssert.Contains("không được hoàn", UiText.Get("combat.surrender_confirm"));
            Assert.AreEqual("combat.surrender_confirm", ask.GetComponentsInChildren<LocalizedText>(true).Single(t => t.name == "LeaveText").Key);
            Named("LeaveNoButton_PH_340x110").onClick.Invoke();
            Assert.IsFalse(ask.activeSelf);
            Assert.IsFalse(view.Battle.IsOver);
        });

        [Test]
        public void Sweep_Locked_GreyLockReason() => RestaurantSceneTests.WithScene(ProjectSetup.RestaurantScenePath, scene =>
        {
            var popup = RestaurantSceneTests.All<StageInfoPopup>(scene).Single();
            popup.transform.Find("InfoRoot").gameObject.SetActive(true);
            var button = popup.GetComponentsInChildren<Button>(true).Single(b => b.name == "SweepButton_PH_580x130");
            var palette = UiPalette.Current.Chess;
            // Trang Màn chơi đang tắt trong scene nên phải tìm cả vật không hoạt động.
            bool Lock() => button.GetComponentsInChildren<Image>(true).Single(i => i.name.StartsWith("LockIcon")).gameObject.activeSelf;
            string Line() => button.GetComponentsInChildren<Text>(true).Single().text;

            foreach (var (status, reason) in new[]
                     {
                         (StageCompleteStatus.NotEnoughTickets, "Hết vé quét"), (StageCompleteStatus.NotEnoughStamina, "thể lực"), (StageCompleteStatus.NotCleared, "Thắng màn này để mở"),
                     })
            {
                popup.ShowSweep(status, 0, 10);
                Assert.AreEqual(palette.SweepLocked, button.image.color, status.ToString());
                Assert.IsTrue(Lock(), status.ToString());
                StringAssert.Contains(reason, Line());
            }

            popup.ShowSweep(StageCompleteStatus.Success, 3, 10);
            Assert.AreEqual(palette.SweepReady, button.image.color);
            Assert.IsFalse(Lock());
            StringAssert.Contains("1 vé (đang có 3) · 10 thể lực", Line());
        });

        // Bản chơi thử 1 dùng chữ 20, trên điện thoại không đọc được.
        [Test]
        public void BattleTexts_FontAtLeast28() => WithScene(view =>
        {
            var piece = AssetDatabase.LoadAssetAtPath<GameObject>(ChessBattleBuilder.PiecePrefabPath);
            foreach (var text in view.transform.root.GetComponentsInChildren<Text>(true).Concat(piece.GetComponentsInChildren<Text>(true)))
            {
                Assert.GreaterOrEqual(text.fontSize, 28, text.name);
                if (text.resizeTextForBestFit) Assert.GreaterOrEqual(text.resizeTextMinSize, 28, text.name);
            }
        });

        // Coiny chỉ có một độ đậm: FontStyle.Bold là Unity làm đậm giả, nét chữ nhỏ bị nhoè (ảnh t-d1-battle-Vi.png).
        [Test]
        public void BattleTexts_NoFakeBold() => WithScene(view =>
        {
            var piece = AssetDatabase.LoadAssetAtPath<GameObject>(ChessBattleBuilder.PiecePrefabPath);
            foreach (var text in view.transform.root.GetComponentsInChildren<Text>(true).Concat(piece.GetComponentsInChildren<Text>(true)))
                Assert.AreEqual(FontStyle.Normal, text.fontStyle, text.name);
        });

        [Test]
        public void ResultViews_Built_ClosedAtStart() => WithScene(view =>
        {
            Assert.IsNotNull(view.Win);
            Assert.IsNotNull(view.Lose);
            view.Begin(RealBattle());
            Assert.IsFalse(view.Win.gameObject.activeSelf);
            Assert.IsFalse(view.Lose.gameObject.activeSelf);
            Assert.IsFalse(view.Ended);
        });
    }
}
