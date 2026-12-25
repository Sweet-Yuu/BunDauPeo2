using System.Collections;
using System.IO;
using System.Linq;
using BunDauPeo.Boot;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Playtest;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BunDauPeo.PlayModeTests
{
    // Trận cờ qua UI thật (Boot → Lobby → nút DEV → scene ChessBattle), save tạm.
    public class ChessBattlePlayTests
    {
        private const float SceneTimeout = 30f;
        private const float ButtonTimeout = 15f;
        private const string UseButton = "UseButton_PH_214x100", CancelButton = "CancelButton_PH_214x100", LeaveButton = "LeaveButton_PH_340x110",
            CastleButton = "CastleButton_PH_450x108";

        private string _dir;
        private string _tuning;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Assert.IsNull(Object.FindFirstObjectByType<GameBootstrap>(),
                "Đã có GameBootstrap chạy với save thật. Chạy bằng `unity test --mode PlayMode` (Editor đóng).");
            _dir = Path.Combine(Path.GetTempPath(), "bdp-chess-" + Path.GetRandomFileName());
            _tuning = JsonUtility.ToJson(UiTuning.Current.Chess);
            yield return null;
            GameBootstrap.SavePathOverride = Path.Combine(_dir, "save.json");
            var server = new LocalGameServer();
            GameBootstrap.ServerFactory = () => server;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            JsonUtility.FromJsonOverwrite(_tuning, UiTuning.Current.Chess);
            GameBootstrap.SavePathOverride = null;
            GameBootstrap.ServerFactory = null;
            GameLanguage.Current = Language.Vi;
            var bootstrap = Object.FindFirstObjectByType<GameBootstrap>();
            if (bootstrap != null) Object.Destroy(bootstrap.gameObject);
            foreach (var name in new[] { "DevOverlay", "OnlineOverlay", "WaitOverlay" })
            {
                var overlay = GameObject.Find(name);
                if (overlay != null) Object.Destroy(overlay);
            }

            ServiceLocator.Clear();
            yield return null;
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        [UnityTest]
        public IEnumerator ChessBattle_PlayStage11_ToWin_ByScript()
        {
            yield return BootToLobby();
            DevOverlay.OpenSettings();
            yield return null;
            Click("Đánh thử màn cờ");
            yield return null;
            Click("ChessPlayButton");
            yield return WaitForScene(ChessBattleView.SceneName);
            var opened = View().Battle;
            Assert.AreEqual("st_1_1", opened.Stage.Id);
            Assert.AreEqual(5, opened.State.Pieces.Count(p => p.Side == (int)ChessSide.Player));

            // Hoạt cảnh rút về 0 giây: test này kiểm cả ván, nhịp thật do ca bấm dồn kiểm.
            var tuning = UiTuning.Current.Chess;
            tuning.EnemyDelay = tuning.MoveSeconds = tuning.StrikeSeconds = tuning.SkillSeconds = tuning.DeathSeconds = tuning.NoticeSeconds = tuning.FloatSeconds = 0f;
            tuning.DuelSeconds = tuning.DuelZoomSeconds = tuning.DuelHitSeconds = tuning.DuelCounterSeconds = tuning.UltimateSeconds = tuning.UltimateSlideSeconds = 0f;

            var data = ServiceLocator.Get<GameData>();
            ChessBattleView.Open(new ChessBattle(data, opened.Stage, DevOverlay.ChessTeam(data, opened.Stage, false), WinningSeed(data, opened.Stage)));
            yield return null;
            yield return WaitForScene(ChessBattleView.SceneName);
            var view = View();
            var battle = view.Battle;
            var deadline = Time.realtimeSinceStartup + 120f;
            while (!view.Ended)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, $"trận không kết thúc, lượt {battle.State.TurnsUsed}");
                if (view.WaitingForPlayer)
                {
                    var before = battle.PlayerMoves.Count;
                    yield return Do(view, ChessAi.Choose(data, battle.State, (int)ChessAiLevel.Normal));
                    Assert.AreEqual(before + 1, battle.PlayerMoves.Count);
                }

                yield return null;
            }

            Assert.AreEqual((int)ChessResult.Won, battle.State.Result);
            Assert.IsTrue(Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Any(t => t.text.StartsWith(UiText.Get("chess.win_title"))));
            AssertViewMatches(view);
            ScreenCapture1080.Capture("t-b-won.png");
            yield return null;
            Click(ChessSteps.WinMapButton);
            yield return WaitForScene(BattleView.RestaurantScene);
        }

        // Review Focus 2: chạm liên tục, kể cả lúc hoạt cảnh đang chạy, không được ghi thêm nước hay làm hình lệch trận.
        [UnityTest]
        public IEnumerator ChessBattle_SpamTaps_StateMatchesView()
        {
            yield return BootToLobby();
            var data = ServiceLocator.Get<GameData>();
            var stage = data.Stages.Find(s => s.Id == "st_1_4");
            var team = DevOverlay.ChessTeam(data, stage, true);
            const uint Seed = 11;
            ChessBattleView.Open(new ChessBattle(data, stage, team, Seed));
            yield return WaitForScene(ChessBattleView.SceneName);
            var view = View();
            Click("SpeedButton_PH_104x72");

            var random = new System.Random(7);
            var names = new[] { UseButton, CancelButton };
            var tapsWhileLocked = 0;
            var end = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < end && !view.Ended)
            {
                for (var i = 0; i < 6 && !view.Ended; i++)
                {
                    var locked = !view.WaitingForPlayer;
                    var before = view.Battle.PlayerMoves.Count;
                    if (i < 4) UiDriver.Click(view.Board.CellAt(random.Next(ChessBoard.Cells)).GetComponent<Button>());
                    else if (i == 4) UiDriver.Click(names[random.Next(names.Length)]);
                    else
                    {
                        var skills = Object.FindObjectsByType<ChessSkillButton>(FindObjectsSortMode.None);
                        if (skills.Length > 0) UiDriver.Click(skills[random.Next(skills.Length)].GetComponent<Button>());
                    }

                    if (!locked) continue;
                    tapsWhileLocked++;
                    Assert.AreEqual(before, view.Battle.PlayerMoves.Count, "nước ghi thêm khi hoạt cảnh đang chạy");
                }

                yield return null;
            }

            while (!view.WaitingForPlayer && !view.Ended) yield return null;
            Assert.Greater(view.Battle.PlayerMoves.Count, 3, "bấm ngẫu nhiên phải ra được vài nước");
            Assert.Greater(tapsWhileLocked, 50);
            AssertViewMatches(view);
            var replay = ChessReplay.Run(data, stage, team, Seed, view.Battle.PlayerMoves);
            Assert.AreEqual(view.Battle.State.Checksum(), replay.Checksum, "chạy lại các nước đã ghi phải ra đúng trận");
        }

        // Số quân địch trong trận đúng bằng số gõ ở asset màn (spec 3.1, user 2026-12-25); màn do nút dev nhớ từ test trước nên không ghim màn. Ảnh ô thông tin của Vua địch để user xem.
        [UnityTest]
        public IEnumerator ChessBattle_EnemyNumbersAreTheTypedOnes()
        {
            yield return BootToLobby();
            DevOverlay.OpenSettings();
            yield return null;
            Click("Đánh thử màn cờ");
            yield return null;
            Click("ChessTeamButton");
            GameLanguage.Current = Language.Vi;
            Click("ChessPlayButton");
            yield return WaitForScene(ChessBattleView.SceneName);
            var view = View();
            yield return new WaitUntil(() => view.WaitingForPlayer);

            foreach (var e in view.Battle.Stage.Enemies)
            {
                var piece = view.Battle.State.Pieces.Find(p => p.Side == (int)ChessSide.Enemy && p.Cell == ChessBoard.Cell(e.Column, e.Row));
                Assert.AreEqual((e.Hp, e.Hp, e.Attack, e.CritPercent), (piece.Hp, piece.MaxHp, piece.Attack, piece.Crit), e.CharacterId);
            }

            var king = view.Battle.State.Pieces.Find(p => p.Side == (int)ChessSide.Enemy && p.Class == (int)ChessClass.King);
            Tap(view, king.Cell);
            yield return null;
            ScreenCapture1080.Capture($"chi-so-dich-{view.Battle.Stage.Id}.png");
            yield return null;
        }

        // Ảnh so với mockup khung B, B2 và hộp nút dev; mỗi ảnh kèm điều phải thấy trên màn.
        [UnityTest]
        public IEnumerator ChessBattle_Screens_SelectSkillEnemy()
        {
            yield return BootToLobby();
            DevOverlay.OpenSettings();
            yield return null;
            Click("Đánh thử màn cờ");
            yield return null;
            ScreenCapture1080.Capture("t-b-dev.png");
            yield return null; // Capture đổi Canvas, chờ một khung mới bấm tiếp
            Click("ChessTeamButton");
            for (var i = 1; i < 4; i++) Click("ChessStageButton");
            GameLanguage.Current = Language.Vi;
            Click("ChessPlayButton");
            yield return WaitForScene(ChessBattleView.SceneName);
            var view = View();
            Assert.AreEqual("st_1_4", view.Battle.Stage.Id);
            yield return new WaitUntil(() => view.WaitingForPlayer);

            var knight = view.Battle.State.Pieces.Find(p => p.Side == (int)ChessSide.Player && p.Class == (int)ChessClass.Knight);
            Tap(view, knight.Cell);
            yield return null;
            Assert.IsTrue(view.Input.Marks().Any(m => m != ChessCellMark.None));
            ScreenCapture1080.Capture("t-b-select.png");
            yield return null; // Capture đổi Canvas, chờ một khung mới bấm tiếp

            var usable = Enumerable.Range(0, 4).First(view.Input.CanUse);
            Click($"SkillButton{usable}");
            yield return null;
            Assert.AreEqual(usable, view.Input.Skill);
            ScreenCapture1080.Capture("t-b-skill.png");
            yield return null; // Capture đổi Canvas, chờ một khung mới bấm tiếp
            Click(CancelButton);

            var enemy = view.Battle.State.Pieces.First(p => p.Side == (int)ChessSide.Enemy);
            Tap(view, enemy.Cell);
            yield return null;
            Assert.AreEqual(enemy.Id, view.Input.SelectedId);
            ScreenCapture1080.Capture("t-b-enemy.png");
            yield return null;

            var data = ServiceLocator.Get<GameData>();
            var deadline = Time.realtimeSinceStartup + 90f;
            while (FloatingNumber() == null)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "không thấy số sát thương nào");
                Assert.IsFalse(view.Ended);
                if (view.WaitingForPlayer) yield return Do(view, ChessAi.Choose(data, view.Battle.State, (int)ChessAiLevel.Normal));
                yield return null;
            }

            yield return new WaitForSecondsRealtime(0.15f);
            ScreenCapture1080.Capture("t-b-hit.png");
            yield return Shots("t-d1-duel");
            // Cảnh phóng to che cả màn 1,5 giây, chưa bấm tạm dừng được.
            var duel = Object.FindFirstObjectByType<DuelView>(FindObjectsInactive.Include);
            yield return new WaitUntil(() => !duel.IsOpen);
            Click("PauseButton_PH_104x72");
            yield return null;
            ScreenCapture1080.Capture("t-b-pause.png");
            yield return null;

            var mark = view.Battle.State.Checksum();
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreEqual(mark, view.Battle.State.Checksum(), "tạm dừng thì địch không đi");
            Click("ContinueButton_PH_340x110");
            yield return new WaitUntil(() => view.WaitingForPlayer || view.Ended);
        }

        // Vua ở D1, Xe ở A1, giữa trống; Mã ở E2. Mỗi mèo chỉ có một nên trận thật chưa bao giờ có hai Xe cùng bên.
        private static ChessBattle CastleBattle(GameData data)
        {
            var stage = data.Stages.Find(s => s.Id == "st_1_4");
            ChessPlacement Place(string id, int column, int row) => new() { CharacterId = id, Cell = ChessBoard.Cell(column, row), Level = stage.RecommendedLevel };
            return new ChessBattle(data, stage, new[] { Place("char_long_doi", 3, 0), Place("char_mam_tom", 0, 0), Place("char_cha_com", 4, 1) }, 5);
        }

        private static ChessPiece Mine(ChessBattleView view, ChessClass c) => view.Battle.State.Pieces.Find(p => p.Side == (int)ChessSide.Player && p.Class == (int)c);

        // Chụp 16:9 và 19,5:9; mỗi lần chụp chờ một khung vì Capture đổi Canvas.
        private static IEnumerator Shots(string name)
        {
            yield return null;
            ScreenCapture1080.Capture($"{name}.png");
            yield return null;
            ScreenCapture1080.Capture($"{name}-long.png", width: 2340, height: 1080);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Menu_CutsceneRow_ShotsAndPick()
        {
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            foreach (var language in new[] { Language.En, Language.Vi })
            {
                session.SetLanguage(language);
                SceneManager.LoadScene("Restaurant");
                yield return null;
                yield return WaitForScene("Restaurant");
                yield return new WaitForSecondsRealtime(0.5f);
                Click("NavTabMenu_PH_320x120");
                yield return new WaitForSecondsRealtime(0.5f);
                yield return Shots($"t-d1-menu-{language}".ToLowerInvariant());
            }

            var row = Object.FindFirstObjectByType<CutsceneOptions>();
            row.GetComponentsInChildren<Button>().Last().onClick.Invoke();
            Assert.AreEqual(CutsceneMode.Never, ServiceLocator.Get<BattleSettings>().Cutscene);
        }

        [UnityTest]
        public IEnumerator ChessBattle_CastleButton_MovesBoth()
        {
            yield return BootToLobby();
            ChessBattleView.Open(CastleBattle(ServiceLocator.Get<GameData>()));
            yield return WaitForScene(ChessBattleView.SceneName);
            var view = View();
            var king = Mine(view, ChessClass.King);
            var rook = Mine(view, ChessClass.Rook);
            Tap(view, king.Cell);
            yield return Shots("t-d1-castle-button");
            Tap(view, rook.Cell);
            Assert.IsEmpty(view.Battle.PlayerMoves, "chạm Xe chỉ là chọn Xe");
            yield return null;
            Click(CastleButton);
            var (kingCell, rookCell) = (view.Input.CastleKingCell, view.Input.CastleRookCell);
            yield return Shots("t-d1-castle-ghost");
            Click(UseButton);
            Assert.AreEqual((int)ChessMoveKind.Castle, view.Battle.PlayerMoves.Single().Kind);
            Assert.AreEqual((kingCell, rookCell), (king.Cell, rook.Cell));
            yield return new WaitUntil(() => view.WaitingForPlayer || view.Ended);
            AssertViewMatches(view);
        }

        [UnityTest]
        public IEnumerator ChessBattle_HoldSkill_ShowsTip_ReleaseHides()
        {
            yield return BootToLobby();
            ChessBattleView view = null;
            EffectTipView tip = null;
            foreach (var language in new[] { Language.En, Language.Vi })
            {
                // Đổi tiếng trước khi mở: trong trận không đổi ngôn ngữ được.
                GameLanguage.Current = language;
                ChessBattleView.Open(CastleBattle(ServiceLocator.Get<GameData>()));
                yield return null;
                yield return WaitForScene(ChessBattleView.SceneName);
                view = View();
                tip = view.GetComponentInChildren<EffectTipView>(true);
                Tap(view, Mine(view, ChessClass.Knight).Cell);
                yield return Shots($"t-d1-battle-{language}");
                var button = GameObject.Find("SkillButton3");
                yield return Press(button, () => Assert.IsTrue(tip.IsOpen), $"t-d1-tip-{language}");
                Assert.IsFalse(tip.IsOpen);
                Assert.AreEqual(-1, view.Input.Skill, "giữ không được vào chiêu");
            }

            // Khung R: nhiều trạng thái và đang choáng. Sửa thẳng trận: chỉ để xem hình.
            var knight = Mine(view, ChessClass.Knight);
            var kinds = new[] { (ChessEffectKind.Stun, 0), (ChessEffectKind.TakenPercent, 150), (ChessEffectKind.AttackPercent, 150), (ChessEffectKind.TakenPercent, 50), (ChessEffectKind.CritBonus, 50) };
            for (var i = 0; i < 10; i++) knight.Statuses.Add(new ChessStatus { Kind = (int)kinds[i % 5].Item1, Value = kinds[i % 5].Item2, TurnsLeft = 1 + i % 3 });
            knight.Cooldowns[1] = 3;
            view.Board.Piece(knight.Id).Bind(knight, ServiceLocator.Get<Roster>().GetOwned().First(c => c.Id == knight.CharacterId), false);
            Tap(view, knight.Cell);
            yield return Shots("t-d1-status");
            var icon = view.GetComponentsInChildren<ChessStatusIcon>().First();
            yield return Press(icon.gameObject, () => Assert.IsTrue(tip.IsOpen), "t-d1-status-tip");
            Assert.IsFalse(tip.IsOpen);
            Tap(view, view.Battle.State.Pieces.First(p => p.Side == (int)ChessSide.Enemy).Cell);
            yield return Shots("t-d1-enemy");
        }

        // Giữ tay thật lâu hơn ngưỡng, kiểm và chụp lúc đang giữ, rồi thả (thả xong Button vẫn nhận một lần bấm như trên máy thật).
        private static IEnumerator Press(GameObject target, System.Action whileHeld, string shot)
        {
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerDownHandler);
            yield return new WaitForSecondsRealtime(UiTuning.Current.Chess.HoldSeconds + 0.2f);
            whileHeld();
            yield return Shots(shot);
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerClickHandler);
        }

        [UnityTest]
        public IEnumerator Skill_DragArea_Confirm_HitsCells()
        {
            yield return BootToLobby();
            var data = ServiceLocator.Get<GameData>();
            var stage = data.Stages.Find(s => s.Id == "st_1_4");
            var battle = new ChessBattle(data, stage, DevOverlay.ChessTeam(data, stage, true), 5);
            var queenPiece = battle.State.Pieces.Find(p => p.Side == (int)ChessSide.Player && p.Class == (int)ChessClass.Queen);
            queenPiece.Cooldowns[ChessRules.UltimateIndex] = 0;
            ChessBattleView.Open(battle);
            yield return WaitForScene(ChessBattleView.SceneName);
            var view = View();
            Tap(view, queenPiece.Cell);
            yield return null;
            UiDriver.Click(GameObject.Find("SkillButton3").GetComponent<Button>());
            Assert.AreEqual(ChessAimKind.Place, view.Input.AimKind);
            var before = view.Input.Target;
            var goal = battle.LegalMoves().Last(m => m.PieceId == queenPiece.Id && m.Kind == (int)ChessMoveKind.Skill && m.Skill == ChessRules.UltimateIndex && m.To != before).To;

            // Kéo thật qua EventSystem: chạm ở ô đang ngắm, kéo tới ô đích.
            var from = view.Board.CellAt(before);
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, position = OnScreen(from) };
            var handler = ExecuteEvents.GetEventHandler<IDragHandler>(from.gameObject);
            Assert.IsNotNull(handler, "đang đặt chiêu thì bàn nhận kéo");
            ExecuteEvents.Execute(handler, pointer, ExecuteEvents.beginDragHandler);
            pointer.position = OnScreen(view.Board.CellAt(goal));
            ExecuteEvents.Execute(handler, pointer, ExecuteEvents.dragHandler);
            Assert.AreEqual(goal, view.Input.Target);
            yield return Shots("t-d1-aim");
            ExecuteEvents.Execute(handler, pointer, ExecuteEvents.endDragHandler);

            var hit = ChessRules.AreaCells(data.Characters.Find(c => c.Id == queenPiece.CharacterId).Ultimate, queenPiece.Cell, goal);
            var targets = battle.State.Pieces.Where(p => p.Side == (int)ChessSide.Enemy && hit.Contains(p.Cell)).ToDictionary(p => p, p => p.Hp);
            Assert.IsNotEmpty(targets);
            Click(UseButton);
            Assert.IsNull(ExecuteEvents.GetEventHandler<IDragHandler>(from.gameObject), "hết đặt chiêu thì thôi nhận kéo, chạm lệch tay vẫn là bấm");
            foreach (var pair in targets) Assert.Less(pair.Key.Hp, pair.Value, $"ô {pair.Key.Cell}");
            yield return new WaitUntil(() => Object.FindAnyObjectByType<UltimateStrip>().IsOpen);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Shots("t-d1-ulti");
            yield return new WaitUntil(() => view.WaitingForPlayer || view.Ended);
            AssertViewMatches(view);
        }

        [UnityTest]
        public IEnumerator ChessBattle_Auto_PlaysToEnd()
        {
            yield return BootToLobby();
            var data = ServiceLocator.Get<GameData>();
            var stage = data.Stages.Find(s => s.Id == "st_1_1");
            ServiceLocator.Get<BattleSettings>().Fast = true;
            ChessBattleView.Open(new ChessBattle(data, stage, DevOverlay.ChessTeam(data, stage, true), 3));
            yield return WaitForScene(ChessBattleView.SceneName);
            var view = View();
            Assert.IsTrue(view.WaitingForPlayer);
            Click("AutoButton_PH_204x72");
            Assert.IsFalse(view.WaitingForPlayer);
            var enemy = view.Battle.State.Pieces.First(p => p.Side == (int)ChessSide.Enemy);
            Tap(view, enemy.Cell);
            Assert.AreEqual(enemy.Id, view.Input.SelectedId, "vẫn chạm xem được");
            yield return Shots("t-d1-auto");

            Time.timeScale = 1f;
            var deadline = Time.realtimeSinceStartup + 240f;
            while (!view.Ended)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, $"trận Auto chưa xong, lượt {view.Battle.State.TurnsUsed}");
                yield return null;
            }

            Assert.AreEqual((int)ChessResult.Won, view.Battle.State.Result);
            var battle = view.Battle;
            Assert.AreEqual(battle.State.Checksum(), ChessReplay.Run(data, stage, battle.Team, battle.Seed, battle.PlayerMoves).Checksum, "server chơi lại ra đúng trận này");
        }

        private static Vector2 OnScreen(ChessCellView cell)
        {
            var canvas = cell.GetComponentInParent<Canvas>().rootCanvas;
            return RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, cell.Rect.position);
        }

        // Đánh thường: số nằm trong cảnh phóng to. Chiêu: số bay trên bàn.
        private static Text FloatingNumber() => Object.FindObjectsByType<Text>(FindObjectsSortMode.None)
            .FirstOrDefault(t => (t.name.StartsWith("FloatTemplate(Clone)") || t.name.StartsWith("DamageText")) && t.gameObject.activeInHierarchy);

        private static void AssertViewMatches(ChessBattleView view)
        {
            var state = view.Battle.State;
            CollectionAssert.AreEquivalent(state.Pieces.Select(p => p.Id), view.Board.Pieces.Keys);
            foreach (var p in state.Pieces)
            {
                var piece = view.Board.Pieces[p.Id];
                Assert.AreEqual((p.Cell, p.Hp, p.MaxHp), (piece.Cell, piece.Hp, piece.MaxHp), $"quân {p.Id}");
                Assert.Less(Vector2.Distance(view.Board.Position(p.Cell), piece.Rect.anchoredPosition), 0.1f, $"quân {p.Id}");
            }
        }

        // Hạt giống mà AI mức Vừa cầm quân mình thắng được, tính trước không qua màn hình.
        private static uint WinningSeed(GameData data, StageData stage)
        {
            for (uint seed = 1; seed <= 30; seed++)
            {
                var battle = new ChessBattle(data, stage, DevOverlay.ChessTeam(data, stage, false), seed);
                while (!battle.IsOver)
                {
                    if (battle.IsPlayerTurn) battle.Play(ChessAi.Choose(data, battle.State, (int)ChessAiLevel.Normal));
                    else battle.PlayEnemy();
                }

                if (battle.State.Result == (int)ChessResult.Won) return seed;
            }

            Assert.Fail("không hạt giống nào từ 1 tới 30 thắng được màn 1-1");
            return 0;
        }

        // Bấm đúng như người chơi: chọn quân, rồi ô; chiêu thì thêm nút chiêu và nút Dùng.
        internal static IEnumerator Do(ChessBattleView view, ChessMove move)
        {
            if (move.Kind == (int)ChessMoveKind.SkipExtra)
            {
                Click(CancelButton);
                yield break;
            }

            var from = view.Battle.State.Pieces.Find(p => p.Id == move.PieceId).Cell;
            if (view.Input.SelectedId != move.PieceId) Tap(view, from);
            if (move.Kind == (int)ChessMoveKind.Move)
            {
                Tap(view, move.To);
                yield break;
            }

            if (move.Kind == (int)ChessMoveKind.Castle)
            {
                yield return null;
                Click(CastleButton);
                yield return null;
                Tap(view, move.To);
                Click(UseButton);
                yield break;
            }

            // Nút chiêu rồi ô chi tiết vừa bật phải qua một khung mới nhận bấm.
            yield return null;
            Click($"SkillButton{move.Skill}");
            yield return null;
            Tap(view, move.To);
            Click(UseButton);
        }

        private static void Tap(ChessBattleView view, int cell)
        {
            var result = UiDriver.Click(view.Board.CellAt(cell).GetComponent<Button>());
            Assert.AreEqual(ClickStatus.Clicked, result.Status, result.ToString());
        }

        private static void Click(string name)
        {
            var result = UiDriver.Click(name);
            Assert.AreEqual(ClickStatus.Clicked, result.Status, result.ToString());
        }

        private static ChessBattleView View() => Object.FindFirstObjectByType<ChessBattleView>();

        private static IEnumerator WaitForScene(string name)
        {
            var deadline = Time.realtimeSinceStartup + SceneTimeout;
            while (SceneManager.GetActiveScene().name != name)
            {
                if (Time.realtimeSinceStartup > deadline)
                    Assert.Fail($"chờ scene '{name}', đang ở '{SceneManager.GetActiveScene().name}'. Nút: {UiDriver.DescribeVisibleButtons()}");
                yield return null;
            }

            yield return null;
        }

        private static IEnumerator BootToLobby()
        {
            SceneManager.LoadScene("Boot");
            yield return WaitForScene(TitleView.TitleScene);
            yield return TitleDriver.TapToEnter(ButtonTimeout);
            yield return WaitForScene(BattleView.RestaurantScene);
        }
    }
}
