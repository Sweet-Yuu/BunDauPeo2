using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BunDauPeo.Boot;
using BunDauPeo.Characters;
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
    // Màn Thắng và màn Thua của trận cờ qua UI thật (spec Trận cờ 6, khung G và H), save tạm, server cục bộ.
    public class ChessResultPlayTests
    {
        private const float SceneTimeout = 30f;
        private const float ButtonTimeout = 15f;
        private const float BattleTimeout = 120f;

        private string _dir;
        private string _tuning;
        private LocalGameServer _server;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Assert.IsNull(Object.FindFirstObjectByType<GameBootstrap>(),
                "Đã có GameBootstrap chạy với save thật. Chạy bằng `unity test --mode PlayMode` (Editor đóng).");
            _dir = Path.Combine(Path.GetTempPath(), "bdp-result-" + Path.GetRandomFileName());
            _tuning = JsonUtility.ToJson(UiTuning.Current.Chess);
            yield return null;
            GameBootstrap.SavePathOverride = Path.Combine(_dir, "save.json");
            _server = new LocalGameServer();
            GameBootstrap.ServerFactory = () => _server;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            JsonUtility.FromJsonOverwrite(_tuning, UiTuning.Current.Chess);
            GameBootstrap.SavePathOverride = null;
            GameBootstrap.ServerFactory = null;
            GameLanguage.Current = Language.Vi;
            HubFocus.Clear();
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

        // Thắng màn Battle đầu qua server, trả lời của lệnh nhận thưởng bị mất: màn Thắng báo chưa gửi được thưởng; gửi lại thì thưởng vào đúng một lần.
        [UnityTest, Timeout(240000)]
        public IEnumerator Win_LostResponse_Retry_RewardShownOnce()
        {
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var combat = ServiceLocator.Get<CombatService>();
            var stage = FirstBattle(combat);
            ClearBefore(combat, stage, session);
            ChessSteps.LiftTeam();
            var team = ChessSteps.SaveTeam().Current;
            var gemBefore = session.Wallet.Get(CurrencyType.Gem);

            var enter = combat.EnterStageAsync(stage.Id, team);
            yield return new WaitUntil(() => enter.IsCompleted);
            Assert.AreEqual(EnterStageStatus.Entered, enter.Result.Status);
            ZeroTuning();
            _server.LoseNextReply();
            ChessBattleView.Open(enter.Result.Battle);
            yield return WaitForScene(ChessBattleView.SceneName);
            yield return ChessSteps.WinOnScreen(BattleTimeout);

            var view = View();
            var deadline = Time.realtimeSinceStartup + ButtonTimeout;
            while (!OnlineOverlay.IsShown)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "mất trả lời thì hộp mạng phải hiện");
                yield return null;
            }

            Assert.IsTrue(view.Win.gameObject.activeSelf, "màn Thắng hiện ngay, không chờ server");
            var status = view.Win.GetComponentsInChildren<Text>(true).First(t => t.name == "RewardStatus");
            Assert.AreEqual(UiText.Get("chess.reward_wait"), status.text, "chưa có trả lời thì vùng thưởng chờ");
            Assert.AreEqual(gemBefore, session.Wallet.Get(CurrencyType.Gem), "máy chưa nhận thưởng");

            // Bấm Thử lại: gửi lại cùng requestId, server trả kết quả đã ghi chứ không trao thưởng lần hai.
            // Hộp mạng hiện dần: vài khung đầu nút còn bị bàn cờ che.
            var clickDeadline = Time.realtimeSinceStartup + ButtonTimeout;
            ClickResult retry;
            while ((retry = UiDriver.Click("OnlineRetryBtn_PH_340x110")).Status != ClickStatus.Clicked)
            {
                Assert.Less(Time.realtimeSinceStartup, clickDeadline, retry.ToString());
                yield return null;
            }

            yield return new WaitUntil(() => status.text != UiText.Get("chess.reward_wait"));
            var fixedText = view.Win.GetComponentsInChildren<Text>(true).First(t => t.transform.parent.name == "RewardFixed_PH_620x230");
            Assert.AreNotEqual("", fixedText.text, "thưởng cố định hiện sau khi gửi lại");
            var expected = stage.FirstClearReward.Concat(stage.RepeatReward).Where(l => l.Type == CurrencyType.Gem).Sum(l => l.Amount);
            Assert.AreEqual(gemBefore + expected, session.Wallet.Get(CurrencyType.Gem), "thưởng vào đúng một lần");
            CollectionAssert.Contains(_server.State.ClearedStages, stage.Id);
        }

        // Thua với Coin thừa: gợi ý đầu là lên cấp cho một mèo trong đội; "Đi" mở Nhân vật đúng mèo đó.
        [UnityTest, Timeout(240000)]
        public IEnumerator Lose_TipGoesToCharacter()
        {
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            _server.State.Coin = 1_000_000;
            session.ApplyServerState(_server.State);
            yield return PlayLoss(trialTeam: true);

            var view = View();
            Assert.IsTrue(view.Lose.gameObject.activeSelf);
            var go = view.Lose.GetComponentsInChildren<Button>().First(b => b.name == ChessSteps.TipGoButton && b.gameObject.activeInHierarchy);
            var kingId = ServiceLocator.Get<Roster>().GetOwned().First(c => c.ChessClass == ChessClass.King).Id;
            var click = UiDriver.Click(go);
            Assert.AreEqual(ClickStatus.Clicked, click.Status, click.ToString());
            yield return WaitForScene(BattleView.RestaurantScene);
            yield return null;
            var characters = Object.FindFirstObjectByType<CharactersView>();
            Assert.IsNotNull(characters);
            Assert.AreEqual(kingId, characters.SelectedId, "mở chi tiết đúng mèo của gợi ý");
        }

        // Từ Lobby vào trận thật, thắng, nhận thưởng trên màn Thắng, về bản đồ.
        [UnityTest, Timeout(240000)]
        public IEnumerator Loop_LobbyToRewardAndBack()
        {
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var combat = ServiceLocator.Get<CombatService>();
            var stage = FirstBattle(combat);
            ClearBefore(combat, stage, session);
            ChessSteps.LiftTeam();
            var enter = combat.EnterStageAsync(stage.Id, ChessSteps.SaveTeam().Current);
            yield return new WaitUntil(() => enter.IsCompleted);
            ZeroTuning();
            ChessBattleView.Open(enter.Result.Battle);
            yield return WaitForScene(ChessBattleView.SceneName);
            yield return ChessSteps.WinOnScreen(BattleTimeout);
            var view = View();
            var fixedText = view.Win.GetComponentsInChildren<Text>(true).First(t => t.transform.parent.name == "RewardFixed_PH_620x230");
            yield return new WaitUntil(() => fixedText.text != "");
            Assert.AreEqual(StageStatus.Cleared, combat.Progress.GetStatus(stage.Id));

            var click = UiDriver.Click(ChessSteps.WinMapButton);
            Assert.AreEqual(ClickStatus.Clicked, click.Status, click.ToString());
            yield return WaitForScene(BattleView.RestaurantScene);
            yield return null;
            Assert.IsNotNull(Object.FindFirstObjectByType<StageMapView>());
        }

        // Ảnh t-d2-*: màn Thắng (kể cả phần dư vào thư), màn Thua có và không có gợi ý, mỗi cái Vi và En, khung 16:9 và màn dài.
        [UnityTest, Timeout(600000)]
        public IEnumerator Screens_WinLose_ViEn_Shots()
        {
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var combat = ServiceLocator.Get<CombatService>();
            foreach (var language in new[] { Language.Vi, Language.En })
            {
                var tag = language.ToString().ToLowerInvariant();
                session.SetLanguage(language);

                // Thắng thật qua server rồi chụp, sau đó đổi vùng thưởng sang bản có phần dư vào thư.
                var stage = FirstBattle(combat);
                ClearBefore(combat, stage, session);
                ChessSteps.LiftTeam();
                _server.State.Stamina.Current = 99;
                session.ApplyServerState(_server.State);
                var enter = combat.EnterStageAsync(stage.Id, ChessSteps.SaveTeam().Current);
                yield return new WaitUntil(() => enter.IsCompleted);
                Assert.AreEqual(EnterStageStatus.Entered, enter.Result.Status);
                ZeroTuning();
                ChessBattleView.Open(enter.Result.Battle);
                yield return WaitForScene(ChessBattleView.SceneName);
                yield return ChessSteps.WinOnScreen(BattleTimeout);
                var view = View();
                var fixedText = view.Win.GetComponentsInChildren<Text>(true).First(t => t.transform.parent.name == "RewardFixed_PH_620x230");
                yield return new WaitUntil(() => fixedText.text != "");
                yield return Shots($"t-d2-win-{tag}");
                var mailed = new[] { new ItemCount("item_overflow", 5) };
                var overflow = new StageCompleteResult(StageCompleteStatus.Success, firstClear: true, staminaSpent: 8,
                    fixedReward: new RewardData { Gem = 50, Coin = 300 }, onceReward: new RewardData { Gem = 120 }, mailed: mailed);
                view.Win.ShowReward(ChessResultText.Reward(overflow));
                yield return Shots($"t-d2-win-mail-{tag}");

                // Thua có gợi ý: Coin thừa, Gem thừa, mèo cấp 1.
                SceneManager.LoadScene(BattleView.RestaurantScene);
                yield return WaitForScene(BattleView.RestaurantScene);
                _server.State.Coin = 1_000_000;
                _server.State.CharacterLevels.Clear();
                session.ApplyServerState(_server.State);
                yield return PlayLoss(trialTeam: true, battleShot: $"t-d2-font-after-{tag}");
                yield return Shots($"t-d2-lose-tips-{tag}");

                // Thua không gợi ý: cả đội ra trận, không Coin, không Gem.
                SceneManager.LoadScene(BattleView.RestaurantScene);
                yield return WaitForScene(BattleView.RestaurantScene);
                _server.State.Coin = 0;
                _server.State.Gem = 0;
                session.ApplyServerState(_server.State);
                yield return PlayLoss(trialTeam: false);
                yield return Shots($"t-d2-lose-none-{tag}");
                SceneManager.LoadScene(BattleView.RestaurantScene);
                yield return WaitForScene(BattleView.RestaurantScene);
            }
        }

        // Trận thử (không vé) ở màn cuối chương, đội chỉ Vua (hoặc cả đội): chơi tới khi thua.
        private IEnumerator PlayLoss(bool trialTeam, string battleShot = null)
        {
            var data = ServiceLocator.Get<GameData>();
            var stage = data.Stages.Where(s => s.Enemies.Count > 0).Last(s => s.Id.StartsWith("st_1_"));
            var roster = ServiceLocator.Get<Roster>();
            var team = new List<ChessPlacement>();
            var cell = 0;
            foreach (var cat in roster.GetOwned().OrderByDescending(c => c.ChessClass == ChessClass.King))
            {
                if (cell >= 2 * ChessBoard.Size) break;
                if (trialTeam && team.Count == 1) break;
                team.Add(new ChessPlacement { CharacterId = cat.Id, Cell = cell++ });
            }

            ZeroTuning();
            ChessBattleView.Open(new ChessBattle(data, stage, team, 7u));
            yield return WaitForScene(ChessBattleView.SceneName);
            var view = View();
            if (battleShot != null) yield return Shots(battleShot);
            var deadline = Time.realtimeSinceStartup + BattleTimeout;
            while (!view.Ended)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, $"trận không kết thúc, lượt {view.Battle.State.TurnsUsed}");
                if (view.WaitingForPlayer)
                    yield return ChessBattlePlayTests.Do(view, ChessAi.Choose(view.Battle.Data, view.Battle.State, (int)ChessAiLevel.Normal));
                yield return null;
            }

            Assert.AreEqual((int)ChessResult.Lost, view.Battle.State.Result, "ca này cần một trận thua");
            yield return null;
        }

        private static StageDefinition FirstBattle(CombatService combat) => combat.Config.Stages.Items.First(st => st.Kind == StageKind.Battle);

        // Mở khoá màn bằng cách đánh dấu các màn đứng trước đã qua.
        private void ClearBefore(CombatService combat, StageDefinition stage, GameSession session)
        {
            foreach (var st in combat.Config.Stages.Items)
            {
                if (st.Id == stage.Id) break;
                _server.State.ClearedStages.Add(st.Id);
            }

            session.ApplyServerState(_server.State);
        }

        private static void ZeroTuning()
        {
            var tuning = UiTuning.Current.Chess;
            tuning.EnemyDelay = tuning.MoveSeconds = tuning.StrikeSeconds = tuning.SkillSeconds = tuning.DeathSeconds = tuning.NoticeSeconds = tuning.FloatSeconds = 0f;
            tuning.DuelSeconds = tuning.DuelZoomSeconds = tuning.DuelHitSeconds = tuning.DuelCounterSeconds = tuning.UltimateSeconds = tuning.UltimateSlideSeconds = 0f;
        }

        private static ChessBattleView View() => Object.FindFirstObjectByType<ChessBattleView>();

        private static IEnumerator Shots(string name)
        {
            yield return null;
            ScreenCapture1080.Capture($"{name}.png");
            yield return null;
            ScreenCapture1080.Capture($"{name}-long.png", width: 2340, height: 1080);
            yield return null;
        }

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
