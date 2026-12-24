using System.Collections;
using System.IO;
using System.Linq;
using BunDauPeo.Boot;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Playtest;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;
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
        private const string UseButton = "UseButton_PH_200x100", CancelButton = "CancelButton_PH_200x100", LeaveButton = "LeaveButton_PH_340x110";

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
            Assert.IsTrue(Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Any(t => t.text.StartsWith(UiText.Get("chess.won"))));
            AssertViewMatches(view);
            ScreenCapture1080.Capture("t-b-won.png");
            yield return null;
            Click(LeaveButton);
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
            Click("SpeedButton_PH_100x72");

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
            yield return null;
            Click("PauseButton_PH_100x72");
            yield return null;
            ScreenCapture1080.Capture("t-b-pause.png");
            yield return null;

            var mark = view.Battle.State.Checksum();
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreEqual(mark, view.Battle.State.Checksum(), "tạm dừng thì địch không đi");
            Click("ContinueButton_PH_340x110");
            yield return new WaitUntil(() => view.WaitingForPlayer || view.Ended);
        }

        private static Text FloatingNumber() => Object.FindObjectsByType<Text>(FindObjectsSortMode.None)
            .FirstOrDefault(t => t.name.StartsWith("FloatTemplate(Clone)") && t.gameObject.activeInHierarchy);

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
            if (view.Input.SelectedId != move.PieceId)
            {
                var marks = view.Input.Marks();
                // Ô của quân này đang là chỗ nhập thành của Vua đang chọn: chạm một ô trống để bỏ chọn trước.
                if (marks[from] != ChessCellMark.None)
                    Tap(view, Enumerable.Range(0, ChessBoard.Cells).First(c => marks[c] == ChessCellMark.None && view.Battle.State.Pieces.All(p => p.Cell != c)));
                Tap(view, from);
            }

            if (move.Kind != (int)ChessMoveKind.Skill)
            {
                Tap(view, move.To);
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
