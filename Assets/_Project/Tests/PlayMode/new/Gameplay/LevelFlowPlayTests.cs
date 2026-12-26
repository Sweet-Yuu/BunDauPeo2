using System;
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
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BunDauPeo.PlayModeTests
{
    // Cấp nhân vật đầu-cuối qua game thật (Boot → Lobby, server giả, save tạm): EXP khi vào trận, nâng cấp bằng Coin, vòng đầy đủ.
    public class LevelFlowPlayTests
    {
        private const float SceneTimeout = 30f;
        private const float ButtonTimeout = 15f;

        private string _dir;
        private string _step = "SetUp";
        private LocalGameServer _server;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Assert.IsNull(Object.FindFirstObjectByType<GameBootstrap>(),
                "Đã có GameBootstrap chạy với save thật. Chạy bằng `unity test --mode PlayMode` (Editor đóng).");
            _dir = Path.Combine(Path.GetTempPath(), "bdp-level-" + Path.GetRandomFileName());
            yield return null;
            GameBootstrap.SavePathOverride = Path.Combine(_dir, "save.json");
            _server = new LocalGameServer();
            GameBootstrap.ServerFactory = () => _server;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameBootstrap.SavePathOverride = null;
            GameBootstrap.ServerFactory = null;
            GameLanguage.Current = Language.Vi;
            var bootstrap = Object.FindFirstObjectByType<GameBootstrap>();
            if (bootstrap != null) Object.Destroy(bootstrap.gameObject);
            foreach (var name in new[] { "DevOverlay", "OnlineOverlay" })
            {
                var overlay = GameObject.Find(name);
                if (overlay != null) Object.Destroy(overlay);
            }

            ServiceLocator.Clear();
            yield return null;
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        private string Where(string message) => $"[bước {_step}] {message}";

        private IEnumerator WaitForScene(string name)
        {
            var deadline = Time.realtimeSinceStartup + SceneTimeout;
            while (SceneManager.GetActiveScene().name != name)
            {
                if (Time.realtimeSinceStartup > deadline)
                    Assert.Fail(Where($"chờ scene '{name}', đang ở '{SceneManager.GetActiveScene().name}'. Nút: {UiDriver.DescribeVisibleButtons()}"));
                yield return null;
            }

            yield return null;
            if (name == "Restaurant") ChessSteps.OpenFeatures();
        }

        private IEnumerator ClickWhenReady(string name)
        {
            var inner = UiDriver.WaitForButton(name, ButtonTimeout);
            while (true)
            {
                try
                {
                    if (!inner.MoveNext()) break;
                }
                catch (TimeoutException e)
                {
                    Assert.Fail(Where(e.Message));
                }

                yield return inner.Current;
            }

            var result = UiDriver.Click(name);
            Assert.AreEqual(ClickStatus.Clicked, result.Status, Where(result.ToString()));
            yield return null;
        }

        private IEnumerator BootToLobby()
        {
            SceneManager.LoadScene("Boot");
            yield return WaitForScene(TitleView.TitleScene);
            yield return TitleDriver.TapToEnter(ButtonTimeout);
            yield return WaitForScene("Restaurant");
        }

        // Mở màn Battle đầu: clear các màn Truyện trước nó ở server, có đội, thể lực đầy.
        private StageDefinition PrepareFirstBattle(GameSession session, CombatService combat)
        {
            var stages = combat.Config.Stages.Items;
            var battle = stages.First(st => st.Kind == StageKind.Battle);
            foreach (var st in stages)
            {
                if (st == battle) break;
                _server.State.ClearedStages.Add(st.Id);
            }

            session.ApplyServerState(_server.State);
            ChessSteps.SaveTeam();
            RefillStamina(session, combat);
            return battle;
        }

        private void RefillStamina(GameSession session, CombatService combat)
        {
            _server.State.Stamina = new StaminaState { Current = combat.Stamina.Max, AnchorUtcTicks = 0 };
            session.ApplyServerState(_server.State);
        }

        // Kèm hai lọ EXP nhỏ: đúng 40 EXP cho cấp 1 → 2, giá 120 Coin.
        private void SetServerCoin(GameSession session, long amount)
        {
            _server.State.Coin = amount;
            _server.State.Items.Add(new ItemCount("item_exp_s", 2));
            session.ApplyServerState(_server.State);
        }

        private IEnumerator Enter(CombatService combat, string stageId, Action<ChessBattle> entered = null)
        {
            var enter = combat.EnterStageAsync(stageId, ServiceLocator.Get<FormationService>().Current);
            yield return new WaitUntil(() => enter.IsCompleted);
            Assert.AreEqual(EnterStageStatus.Entered, enter.Result.Status, Where("vào trận"));
            entered?.Invoke(enter.Result.Battle);
        }

        // Quân của mèo trong trận.
        private static ChessPiece PieceOf(ChessBattle battle, string id) =>
            battle.State.Pieces.First(p => p.Side == (int)ChessSide.Player && p.CharacterId == id);

        [UnityTest, Timeout(180000)]
        public IEnumerator EnterStage_GivesExp_AndLevelsUpPlayer()
        {
            _step = "E1 Boot";
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var combat = ServiceLocator.Get<CombatService>();
            var player = ServiceLocator.Get<PlayerLevelService>();
            var battle = PrepareFirstBattle(session, combat);
            var coinBefore = session.Wallet.Get(CurrencyType.Coin);
            Assert.AreEqual(1, player.Level, Where("game mới Lv1"));

            _step = "E2 vào màn tới khi lên cấp";
            for (var i = 0; i < 20 && player.Level < 2; i++)
            {
                yield return Enter(combat, battle.Id);
                RefillStamina(session, combat);
            }

            Assert.AreEqual(2, player.Level, Where("người chơi phải Lv2"));
            var popup = Object.FindFirstObjectByType<LevelUpPopupView>();
            Assert.IsNotNull(popup, Where("Lobby phải có popup lên cấp"));
            Assert.IsTrue(popup.IsOpen, Where("popup lên cấp phải hiện"));
            Assert.AreEqual(coinBefore + 400, session.Wallet.Get(CurrencyType.Coin) - session.Wallet.PendingCoin, Where("thưởng 200 × cấp mới Coin"));
            Assert.AreEqual(_server.State.Coin, session.Wallet.Get(CurrencyType.Coin) - session.Wallet.PendingCoin, Where("Coin là số server giữ"));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator UpgradeCharacter_RaisesStatsAndSpendsCost()
        {
            _step = "U1 Boot, cấp Coin ở server";
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var levels = ServiceLocator.Get<CharacterLevelService>();
            var starter = ServiceLocator.Get<Roster>().GetOwned()[0].Id;
            // Đủ đúng một bậc: nâng xong thì nút phải tắt vì hết lọ và Coin.
            SetServerCoin(session, 120);
            Assert.AreEqual(1, levels.GetLevel(starter), Where("Lv1 lúc đầu"));

            _step = "U2 mở thẻ, bấm Nâng cấp";
            yield return ClickWhenReady("NavTabCharacters_PH_320x120");
            yield return ClickWhenReady("CharacterCard0");
            yield return null;
            var hpBefore = GameObject.Find("HpText").GetComponent<Text>().text;
            yield return ClickWhenReady("LevelUpBtn_PH_760x110");

            _step = "U3 kiểm";
            Assert.AreEqual(2, levels.GetLevel(starter), Where("cấp +1"));
            Assert.AreEqual(2, _server.State.CharacterLevels.Single(l => l.CharacterId == starter).Level, Where("server giữ cấp mới"));
            Assert.AreEqual(0, session.Wallet.Get(CurrencyType.Coin) - session.Wallet.PendingCoin, Where("trừ 120 Coin"));
            Assert.AreEqual(session.Wallet.Get(CurrencyType.Coin) - session.Wallet.PendingCoin, _server.State.Coin, Where("Coin khớp server"));
            StringAssert.Contains($"2/{levels.GetCap(starter)}", GameObject.Find("LevelLineText").GetComponent<Text>().text, Where("dòng cấp"));
            Assert.AreNotEqual(hpBefore, GameObject.Find("HpText").GetComponent<Text>().text, Where("panel hiện HP mới"));
            Assert.IsFalse(GameObject.Find("LevelUpBtn_PH_760x110").GetComponent<Button>().interactable, Where("hết lọ và Coin"));

            // Ảnh đính kèm báo cáo, đặt cuối vì Capture đổi Canvas. Đổi tiếng thì nạp lại scene như MenuView.
            foreach (var language in new[] { Language.Vi, Language.En })
            {
                _step = "U4 chụp " + language;
                GameLanguage.Current = language;
                SceneManager.LoadScene("Restaurant");
                // Đếm khung hình, không đếm giây: nạp scene lâu hơn 0,5 giây thì Canvas chưa vẽ lần nào, raycast không trúng gì.
                for (var i = 0; i < 5; i++) yield return null;
                yield return ClickWhenReady("NavTabCharacters_PH_320x120");
                yield return ClickWhenReady("CharacterCard0");
                yield return new WaitForSecondsRealtime(0.5f);
                ScreenCapture1080.Capture($"te-upgrade-{GameLanguage.Code(language)}.png");
                yield return null; // Canvas về Overlay sau khi chụp
                yield return ClickWhenReady("StarTabBtn_PH_320x90");
                ScreenCapture1080.Capture($"te-star-{GameLanguage.Code(language)}.png");
            }
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator FullLoop_EnterStageWinCollectRewardUpgradeEnterAgain()
        {
            _step = "F1 Boot, vào màn";
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var startCoin = _server.State.Coin;
            var combat = ServiceLocator.Get<CombatService>();
            var levels = ServiceLocator.Get<CharacterLevelService>();
            var battle = PrepareFirstBattle(session, combat);
            var starter = ServiceLocator.Get<FormationService>().Current[0].CharacterId;
            ChessBattle played = null;
            yield return Enter(combat, battle.Id, b => played = b);
            var hpLv1 = PieceOf(played, starter).MaxHp;

            // Trận nhận thưởng dùng đội mạnh để chắc thắng, xong trả cấp về như cũ.
            ChessSteps.LiftTeam();
            RefillStamina(session, combat);
            yield return Enter(combat, battle.Id, b => played = b);

            _step = "F2 thắng, nhận thưởng";
            var gemBefore = _server.State.Gem;
            ChessSteps.Win(played);
            var done = combat.Progress.CompleteAsync(played);
            yield return new WaitUntil(() => done.IsCompleted);
            Assert.AreEqual(StageCompleteStatus.Success, done.Result.Status, Where("nhận thưởng"));
            var gem = battle.FirstClearReward.Concat(battle.RepeatReward).Where(l => l.Type == CurrencyType.Gem).Sum(l => l.Amount);
            Assert.Greater(gem, 0, Where("màn đầu phải có thưởng Gem lần đầu"));
            Assert.AreEqual(gemBefore + gem, session.Wallet.Get(CurrencyType.Gem), Where("Gem lần đầu về ví"));

            _step = "F3 nâng nhân vật";
            _server.State.CharacterLevels.Clear();
            SetServerCoin(session, 1000);
            var up = levels.TryLevelUpAsync(starter);
            yield return new WaitUntil(() => up.IsCompleted);
            Assert.AreEqual(LevelUpStatus.Success, up.Result.Status, Where("nâng cấp"));
            Assert.AreEqual(2, new SaveService(GameBootstrap.SavePathOverride).Load().CharacterLevels.Single(l => l.CharacterId == starter).Level, Where("lưu"));

            _step = "F4 vào lại, chỉ số tăng";
            RefillStamina(session, combat);
            yield return Enter(combat, battle.Id, b => played = b);
            var after = PieceOf(played, starter);
            Assert.Greater(after.MaxHp, hpLv1, Where("HP quân mình tăng sau nâng cấp"));
            var piece = ChessRules.Setup(played.Data, new System.Collections.Generic.List<ChessEnemyData>(),
                new[] { new ChessPlacement { CharacterId = starter, Cell = 0, Level = 2, StarUps = ServiceLocator.Get<StarService>().GetStarUps(starter) } }).Pieces[0];
            Assert.AreEqual(piece.MaxHp, after.MaxHp, Where("HP đúng công thức ở Lv2"));

            _step = "F5 Reset xoá hết";
            Assert.AreEqual(OnlineStatus.Ok, ServiceLocator.Get<GameResetter>().ResetAsync().Result, Where("Reset"));
            Assert.AreEqual(0, session.Save.PlayerExp, Where("EXP sau Reset"));
            Assert.AreEqual(0, session.Save.CharacterLevels.Count, Where("cấp nhân vật sau Reset"));
            Assert.AreEqual(startCoin, session.Wallet.Get(CurrencyType.Coin), Where("Coin sau Reset về StartingCoin"));
        }
    }
}
