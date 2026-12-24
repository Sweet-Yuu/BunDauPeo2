using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using BunDauPeo.Boot;
using BunDauPeo.Characters;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Playtest;
using BunDauPeo.Restaurant;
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
    // Vòng Combat trọn vẹn qua UI thật: Boot → bản đồ → đội hình → trận cờ → thưởng → nạp lại save. Chạy trên save tạm.
    // Cùng fixture (chung save tạm và guard) có thêm các test panel DEV: mở từ Menu của hub, luồng xác nhận Reset, Reset thất bại.
    public class SmokeLoopTests
    {
        private const float SceneTimeout = 30f;
        private const float ButtonTimeout = 15f;
        private const float BattleTimeout = 60f;

        private string _dir;
        private string _savePath;
        private string _realSaveHash;
        private string _step = "SetUp";
        private bool _refused;
        private LocalGameServer _server;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // Chạy từ Test Runner trong Editor không có -runTests nên Boot đã chạy với save thật (L-023): dừng trước khi đụng gì.
            _refused = Object.FindFirstObjectByType<GameBootstrap>() != null;
            Assert.IsFalse(_refused, "Đã có GameBootstrap chạy với save thật (Play từ Boot trong Editor). Chạy smoke test bằng `unity test --mode PlayMode` (Editor đóng), không chạy từ Test Runner.");
            _dir = Path.Combine(Path.GetTempPath(), "bdp-smoke-" + Path.GetRandomFileName());
            _savePath = Path.Combine(_dir, "save.json");
            _realSaveHash = HashRealSave();
            yield return null; // Play đã chạy hẳn rồi mới đặt override và nạp Boot
            GameBootstrap.SavePathOverride = _savePath;
            // Menu Online Mode có thể đang để UGS: test không bao giờ chạm mạng (spec 5.12).
            _server = new LocalGameServer();
            GameBootstrap.ServerFactory = () => _server;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_refused) yield break; // bản Boot đang chạy là của người chơi, không phải của test: không huỷ, không xoá
            GameBootstrap.SavePathOverride = null;
            GameBootstrap.ServerFactory = null;
            GameLanguage.Current = Language.Vi;
            ChessSteps.RestoreTuning();
            var bootstrap = Object.FindFirstObjectByType<GameBootstrap>();
            if (bootstrap != null) Object.Destroy(bootstrap.gameObject); // DontDestroyOnLoad nên không tự mất
            foreach (var name in new[] { "DevOverlay", "OnlineOverlay" }) // dựng bằng code, cũng DontDestroyOnLoad
            {
                var overlay = GameObject.Find(name);
                if (overlay != null) Object.Destroy(overlay);
            }
            ServiceLocator.Clear();
            yield return null;
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
            Assert.AreEqual(_realSaveHash, HashRealSave(), "save thật đã bị đổi");
        }

        // Ảnh quán ở 4 tỉ lệ, cỡ cũ (3,9 · Home −2,1) và mới (cỡ mặc định theo tỉ lệ · Home −2,5) cho user duyệt (UI đợt 2, Việc 3).
        // Trang Nhiệm vụ che thanh dưới: muốn bấm thanh thì đóng trang bằng nút Quay lại của nó.
        private static void CloseMissionsPage()
        {
            var root = GameObject.Find("MissionsPageRoot");
            if (root == null || !root.activeInHierarchy) return;
            UiDriver.Click(UiDriver.FindButtons("CloseButton").First(b => b.transform.IsChildOf(root.transform)));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Restaurant_Screenshots_ZoomBeforeAfter_FourAspects()
        {
            _step = "chụp zoom quán";
            yield return BootToLobby();
            var main = Camera.main;
            var config = ServiceLocator.Get<RestaurantService>().Config;
            foreach (var (name, aspect) in new[] { ("169", 16f / 9f), ("1610", 1.6f), ("209", 20f / 9f), ("43", 4f / 3f) })
            {
                var width = Mathf.RoundToInt(1080f * aspect);
                main.orthographicSize = 3.9f;
                main.transform.position = new Vector3(0f, -2.1f, -10f);
                yield return null;
                Assert.IsFalse(ScreenCapture1080.Capture($"zoom-before-{name}.png", width: width, height: 1080).StartsWith("ERROR"), Where("chụp trước " + name));
                main.orthographicSize = RestaurantCamera.DefaultSize(aspect, config);
                main.transform.position = new Vector3(RestaurantCamera.Home.x, RestaurantCamera.Home.y, -10f);
                yield return null;
                Assert.IsFalse(ScreenCapture1080.Capture($"zoom-after-{name}.png", width: width, height: 1080).StartsWith("ERROR"), Where("chụp sau " + name));
            }
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator FullLoop_NewGame_Stage1_AutoWin_RewardsAndSaveReload()
        {
            _step = "1 nạp Boot";
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            Assert.IsNotNull(session, Where("GameBootstrap không có Session"));
            Assert.IsTrue(session.IsNewGame, Where("save tạm phải là game mới"));
            var newGame = LoadNewGameConfig();
            foreach (CurrencyType type in Enum.GetValues(typeof(CurrencyType)))
                Assert.AreEqual(newGame.StartingCurrency.Where(l => l.Type == type).Sum(l => l.Amount), session.Wallet.Get(type),
                    Where($"ví {type} lúc mới"));

            var combat = ServiceLocator.Get<CombatService>();
            // "Màn 1" là màn Battle đầu tiên; các màn Truyện đứng trước nó phải qua trước (màn sau chỉ mở khi màn trước đã clear).
            var stages = combat.Config.Stages.Items;
            var battleIndex = stages.Select((st, i) => (st, i)).First(x => x.st.Kind == StageKind.Battle).i;
            var stage1 = stages[battleIndex];
            var stage2 = stages[battleIndex + 1];
            var walletBefore = Enum.GetValues(typeof(CurrencyType)).Cast<CurrencyType>().ToDictionary(t => t, t => session.Wallet.Get(t));
            var staminaBefore = combat.Stamina.Current; // đọc một lần để chốt số thô (L-021)
            Assert.AreEqual(combat.Stamina.Max, staminaBefore, Where("game mới phải đầy thể lực"));

            // Bản đồ là panel của Lobby: bấm ô Màn chơi của thanh dưới.
            _step = "2 vào bản đồ";
            yield return ClickWhenReady("NavTabStages_PH_320x120");
            yield return ClickWhenReady("ModeMain_PH_820x560");

            _step = "3 chọn màn 1";
            for (var i = 0; i < battleIndex; i++)
            {
                yield return ClickWhenReady("Node" + i);
                yield return ClickWhenReady("ContinueButton");
                Assert.AreEqual(StageStatus.Cleared, combat.Progress.GetStatus(stages[i].Id), Where($"màn Truyện {i} chưa clear"));
            }
            yield return ClickWhenReady("Node" + battleIndex);
            ChessSteps.LiftTeam();

            _step = "4 vào trận";
            yield return StartChess();

            _step = "5 đánh tới khi thắng";
            yield return ChessSteps.WinOnScreen(BattleTimeout);
            // Kết quả gửi server ở nền sau khi chữ Thắng hiện.
            var claimed = Time.realtimeSinceStartup + ButtonTimeout;
            while (combat.Progress.GetStatus(stage1.Id) != StageStatus.Cleared)
            {
                if (Time.realtimeSinceStartup > claimed) Assert.Fail(Where("thắng mà màn 1 chưa được tính"));
                yield return null;
            }

            _step = "6 kiểm kết quả";
            Assert.AreEqual(staminaBefore - stage1.StaminaCost, combat.Stamina.Current, Where("thể lực sau trận"));
            foreach (var type in walletBefore.Keys)
                Assert.AreEqual(walletBefore[type] + stage1.FirstClearReward.Concat(stage1.RepeatReward).Where(l => l.Type == type).Sum(l => l.Amount),
                    session.Wallet.Get(type) - (type == CurrencyType.Coin ? session.Wallet.PendingCoin : 0), Where($"thưởng một lần + cố định {type}"));
            Assert.AreEqual(StageStatus.Cleared, combat.Progress.GetStatus(stage1.Id), Where("màn 1"));
            Assert.AreEqual(StageStatus.Available, combat.Progress.GetStatus(stage2.Id), Where("màn 2 phải mở"));
            Assert.Contains(stage1.Id, session.Save.ClearedStages.ToList());
            var shot = ScreenCapture1080.Capture("smoke-result.png");
            Assert.IsFalse(shot.StartsWith("ERROR:"), Where(shot));
            Assert.IsTrue(File.Exists(shot), Where("ảnh chụp không có: " + shot));
            Debug.Log("Smoke test screenshot: " + shot);

            _step = "7 về bản đồ";
            yield return ClickWhenReady(ChessSteps.WinMapButton);
            yield return WaitForScene(BattleView.RestaurantScene);

            // So từng trường chứ không so cả JSON: quán còn chạy ngầm và đổi DailyPresence, Coin chờ gửi trong bộ nhớ sau lần lưu cuối.
            _step = "8 nạp lại save";
            var loaded = new SaveService(_savePath).Load();
            Assert.IsNotNull(loaded, Where("không đọc lại được save tạm"));
            var loadedWallet = new Wallet(loaded);
            foreach (CurrencyType type in Enum.GetValues(typeof(CurrencyType)))
                Assert.AreEqual(session.Wallet.Get(type) - (type == CurrencyType.Coin ? session.Wallet.PendingCoin : 0), loadedWallet.Get(type), Where($"ví {type} trong save"));
            CollectionAssert.AreEqual(session.Save.ClearedStages, loaded.ClearedStages, Where("ClearedStages trong save"));
            CollectionAssert.AreEqual(session.Save.OwnedCharacterIds, loaded.OwnedCharacterIds, Where("nhân vật trong save"));
            CollectionAssert.AreEqual(session.Save.Formation.Select(p => (p.CharacterId, p.Cell)), loaded.Formation.Select(p => (p.CharacterId, p.Cell)), Where("đội hình trong save"));
            Assert.AreEqual(staminaBefore - stage1.StaminaCost, loaded.Stamina.Current, Where("thể lực trong save"));
        }

        // Nâng sao qua màn Nhân vật thật: trừ mảnh, tăng sao, vào save; Reset xoá sạch và màn đang mở vẽ lại (Review Focus 1).
        [UnityTest, Timeout(180000)]
        public IEnumerator Characters_StarUp_SavesAndResetClears()
        {
            _step = "C1 Boot";
            yield return BootToLobby();
            var roster = ServiceLocator.Get<Roster>();
            var stars = ServiceLocator.Get<StarService>();
            var starter = roster.GetOwned()[0].Id;
            var startStars = stars.GetStars(starter);
            var cost = stars.GetNextCost(starter);
            Assert.Greater(cost, 0, Where("nhân vật đầu đã tối đa sao, không thử nâng được"));

            _step = "C2 cấp mảnh, mở màn Nhân vật";
            ServerFragments(Object.FindFirstObjectByType<GameBootstrap>().Session, starter, cost);
            yield return ClickWhenReady("NavTabCharacters_PH_320x120");

            _step = "C3 bấm thẻ đầu và nút nâng";
            yield return ClickWhenReady("CharacterCard0");
            yield return ClickWhenReady("StarTabBtn_PH_320x90");
            Assert.IsTrue(StarUpButton().interactable, Where("đủ mảnh mà nút nâng bị tắt"));
            yield return ClickWhenReady("StarUpButton");
            Assert.AreEqual(startStars + 1, stars.GetStars(starter), Where("sao sau khi nâng"));
            Assert.AreEqual(0, roster.GetFragments(starter), Where("mảnh phải bị trừ đúng giá"));
            Assert.IsFalse(StarUpButton().interactable, Where("hết mảnh mà nút nâng vẫn bấm được"));

            _step = "C4 nạp lại save";
            var loaded = new SaveService(_savePath).Load();
            Assert.IsNotNull(loaded, Where("không đọc lại được save tạm"));
            Assert.IsTrue(loaded.StarUps.Any(e => e.CharacterId == starter && e.Count == 1), Where("StarUps không vào save"));

            _step = "C5 Reset";
            var card = GameObject.Find("CharacterCard0");
            var settings = ServiceLocator.Get<CharacterListSettings>();
            settings.Set(new CharacterListPrefs { IconInfo = CharacterIconInfo.Stars });
            var info = card.transform.Find("NameText").GetComponent<Text>();
            StringAssert.Contains(new string('★', startStars + 1), info.text, Where("thẻ phải hiện sao mới trước khi Reset"));
            Assert.AreEqual(OnlineStatus.Ok, Done(ServiceLocator.Get<GameResetter>().ResetAsync()), Where("Reset thất bại"));
            Assert.AreEqual(startStars, stars.GetStars(starter), Where("sao sau Reset"));
            Assert.AreEqual(0, roster.GetFragments(starter), Where("mảnh sau Reset"));
            yield return null;
            StringAssert.DoesNotContain(new string('★', startStars + 1), info.text, Where("thẻ vẫn hiện sao cũ sau Reset"));
            Assert.AreEqual("", Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(t => t.name == "StarUpStatus").text, Where("dòng trạng thái còn chữ cũ sau Reset"));
        }

        private static Button StarUpButton() => GameObject.Find("StarUpButton").GetComponent<Button>();

        // Nút nâng chỉ bấm được khi đủ mảnh và chưa 5★: đi từ không có mảnh tới 5★ bằng đúng số mảnh mỗi bậc.
        [UnityTest, Timeout(180000)]
        public IEnumerator Characters_StarUpButton_FollowsFragmentsUntilMaxStars()
        {
            _step = "M1 Boot, mở màn Nhân vật";
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var roster = ServiceLocator.Get<Roster>();
            var stars = ServiceLocator.Get<StarService>();
            var starter = roster.GetOwned()[0].Id;
            Assert.AreEqual(0, roster.GetFragments(starter), Where("nhân vật đầu phải chưa có mảnh"));
            yield return ClickWhenReady("NavTabCharacters_PH_320x120");
            yield return ClickWhenReady("CharacterCard0");
            yield return ClickWhenReady("StarTabBtn_PH_320x90");
            Assert.IsFalse(StarUpButton().interactable, Where("không có mảnh mà nút nâng bấm được"));

            _step = "M2 nâng từng bậc";
            while (stars.GetNextCost(starter) > 0)
            {
                var before = stars.GetStars(starter);
                ServerFragments(session, starter, stars.GetNextCost(starter) - 1);
                yield return null;
                Assert.IsFalse(StarUpButton().interactable, Where($"thiếu 1 mảnh ở {before}★ mà nút nâng bấm được"));
                ServerFragments(session, starter, 1);
                yield return null;
                yield return ClickWhenReady("StarUpButton");
                Assert.AreEqual(before + 1, stars.GetStars(starter), Where($"sao sau khi nâng từ {before}★"));
            }

            _step = "M3 đã tối đa";
            Assert.AreEqual(StarConfig.MaxStars, stars.GetStars(starter), Where("phải tới 5★"));
            Assert.IsFalse(StarUpButton().interactable, Where("đã 5★ mà nút nâng bấm được"));
        }

        // Lưu lỗi thì dòng trạng thái phải báo "chưa lưu", không báo thành công (view không tự viết chữ "Đã lên").
        [UnityTest, Timeout(180000)]
        public IEnumerator Characters_StarUp_PersistFails_ShowsNotSaved()
        {
            _step = "P1 Boot, cấp mảnh";
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var roster = ServiceLocator.Get<Roster>();
            var stars = ServiceLocator.Get<StarService>();
            var starter = roster.GetOwned()[0].Id;
            var startStars = stars.GetStars(starter);
            ServerFragments(session, starter, stars.GetNextCost(starter));
            yield return ClickWhenReady("NavTabCharacters_PH_320x120");
            yield return ClickWhenReady("CharacterCard0");
            yield return ClickWhenReady("StarTabBtn_PH_320x90");

            _step = "P2 khoá file save rồi nâng";
            Assert.IsTrue(session.Persist(), Where("ghi save tạm"));
            var locked = new FileStream(_savePath, FileMode.Open, FileAccess.Read, FileShare.None);
            try
            {
                LogAssert.Expect(LogType.Error, new Regex("Save failed"));
                yield return ClickWhenReady("StarUpButton");
            }
            finally
            {
                locked.Dispose();
            }

            Assert.AreEqual(UiText.Get("characters.not_saved"), GameObject.Find("StarUpStatus").GetComponent<Text>().text,
                Where("lưu lỗi mà dòng trạng thái không báo chưa lưu"));
            Assert.AreEqual(startStars + 1, stars.GetStars(starter), Where("lưu lỗi vẫn phải áp dụng trong bộ nhớ"));
        }

        // Thắng trận thật qua server: thưởng hiện trong ví là thưởng server trả (Gem do server cộng, Material máy cộng một lần từ payload).
        [UnityTest, Timeout(180000)]
        public IEnumerator Battle_WinShowsServerReward()
        {
            _step = "W1 Boot, mở màn Battle đầu";
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var combat = ServiceLocator.Get<CombatService>();
            var server = (LocalGameServer)ServiceLocator.Get<IGameServer>();
            var stages = combat.Config.Stages.Items;
            var battle = stages.First(st => st.Kind == StageKind.Battle);
            foreach (var st in stages)
            {
                if (st == battle) break;
                server.State.ClearedStages.Add(st.Id);
            }

            session.ApplyServerState(server.State);
            ChessSteps.LiftTeam();
            var team = ChessSteps.SaveTeam().Current;
            var gemBefore = session.Wallet.Get(CurrencyType.Gem);
            var coinBefore = server.State.Coin;

            _step = "W2 vào trận qua server";
            var enter = combat.EnterStageAsync(battle.Id, team);
            yield return new WaitUntil(() => enter.IsCompleted);
            Assert.AreEqual(EnterStageStatus.Entered, enter.Result.Status, Where("vào trận"));
            var played = enter.Result.Battle;
            Assert.AreEqual(server.State.PendingTicket, played.Ticket, Where("vé trận là vé server giữ"));

            _step = "W3 thắng";
            ChessSteps.Win(played);

            _step = "W4 nhận thưởng";
            var done = combat.Progress.CompleteAsync(played);
            yield return new WaitUntil(() => done.IsCompleted);
            var result = done.Result;
            Assert.AreEqual(StageCompleteStatus.Success, result.Status, Where("nhận thưởng"));
            Assert.IsTrue(result.FirstClear, Where("lần đầu"));
            foreach (var line in battle.FirstClearReward)
                Assert.IsTrue(result.Rewards.Any(r => r.Type == line.Type && r.Amount >= line.Amount), Where($"thưởng {line.Type} từ server"));
            Assert.AreEqual(server.State.Gem, session.Wallet.Get(CurrencyType.Gem), Where("Gem trên máy khớp server"));
            Assert.AreEqual(gemBefore + battle.FirstClearReward.Concat(battle.RepeatReward).Where(l => l.Type == CurrencyType.Gem).Sum(l => l.Amount),
                session.Wallet.Get(CurrencyType.Gem), Where("Gem thưởng"));
            Assert.Greater(battle.FirstClearReward.Sum(l => l.Amount), 0, Where("màn đầu phải có thưởng lần đầu"));
            Assert.AreEqual(coinBefore + battle.FirstClearReward.Concat(battle.RepeatReward).Where(l => l.Type == CurrencyType.Coin).Sum(l => l.Amount),
                session.Wallet.Get(CurrencyType.Coin) - session.Wallet.PendingCoin, Where("Coin thưởng cộng một lần"));
            CollectionAssert.Contains(server.State.ClearedStages, battle.Id);
        }

        // --- Menu của hub (spec UI hub 5.6, 5.7): Reset, Ngôn ngữ, đường về sau trận.

        // Hub của lần nạp Restaurant mới: HubNav cũ bị huỷ cuối khung nạp, nên chờ tới khi tìm thấy cái khác.
        private IEnumerator WaitForNewHub(HubNav old)
        {
            var deadline = Time.realtimeSinceStartup + SceneTimeout;
            while (true)
            {
                var hub = Object.FindFirstObjectByType<HubNav>();
                if (hub != null && hub != old)
                {
                    // Test hub không dựa vào tỉ lệ khách đến ngẫu nhiên (iconic/sự kiện): tắt lượt bốc, test iconic tự gọi Spawn.
                    try { ServiceLocator.Get<RestaurantService>().Simulation.ArrivalHook = null; }
                    catch (System.InvalidOperationException) { }
                    yield break;
                }
                if (Time.realtimeSinceStartup > deadline) Assert.Fail(Where($"{SceneTimeout}s chờ Restaurant nạp lại. Nút: {UiDriver.DescribeVisibleButtons()}"));
                yield return null;
            }
        }

        // Từ thông tin màn tới trận cờ: đội xếp sẵn, bấm Chuẩn bị đội hình rồi Vào trận.
        private IEnumerator StartChess()
        {
            ChessSteps.SaveTeam();
            yield return ClickWhenReady(ChessSteps.PrepareButton);
            yield return ClickWhenReady(ChessSteps.StartButton);
            yield return WaitForScene(ChessBattleView.SceneName);
        }

        private IEnumerator LeaveChess()
        {
            yield return ClickWhenReady(ChessSteps.PauseButton);
            yield return ClickWhenReady(ChessSteps.LeaveButton);
            yield return ClickWhenReady(ChessSteps.LeaveYesButton);
            yield return WaitForScene(BattleView.RestaurantScene);
        }

        // Mở bản đồ, qua các màn Truyện đứng trước, bấm màn Battle đầu tiên: dừng ở thông tin màn.
        private IEnumerator OpenInfoOfFirstBattle(CombatService combat)
        {
            yield return ClickWhenReady("NavTabStages_PH_320x120");
            yield return ClickWhenReady("ModeMain_PH_820x560");
            var stages = combat.Config.Stages.Items;
            var battleIndex = stages.Select((st, i) => (st, i)).First(x => x.st.Kind == StageKind.Battle).i;
            for (var i = 0; i < battleIndex; i++)
            {
                yield return ClickWhenReady("Node" + i);
                yield return ClickWhenReady("ContinueButton");
            }

            yield return ClickWhenReady("Node" + battleIndex);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Hub_Menu_Reset_CancelKeeps_ConfirmClears()
        {
            _step = "R1 Boot";
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var roster = session.Roster;
            var starter = roster.GetOwned()[0].Id;
            var newGems = session.Wallet.Get(CurrencyType.Gem);
            var newTeam = roster.GetBattleTeam().Select(c => c.Id).ToList();
            var newFragments = roster.GetFragments(starter);

            _step = "R2 chơi: +Gem, +mảnh, đổi đội";
            ServerGem(session, 1000);
            roster.AddFragments(starter, 7);
            if (roster.GetBattleTeam().Count == 0) roster.AddToTeam(starter);
            else roster.RemoveFromTeam(starter);
            Assert.IsTrue(session.Persist(), Where("ghi save tạm"));
            var played = session.Wallet.Get(CurrencyType.Gem);

            _step = "R3 Gacha → Menu → Reset → Huỷ";
            yield return ClickWhenReady("NavTabGacha_PH_320x120");
            yield return ClickWhenReady("NavTabMenu_PH_320x120");
            yield return ClickWhenReady("MenuResetBtn_PH_700x100");
            Assert.AreEqual(played, session.Wallet.Get(CurrencyType.Gem), Where("mới bấm Reset dữ liệu mà đã reset: bỏ qua bước xác nhận (D-005)"));
            Assert.AreEqual(1, UiDriver.FindButtons("ResetYesBtn_PH_340x110").Count, Where("hộp xác nhận Reset phải hiện"));
            yield return ClickWhenReady("ResetNoBtn_PH_340x110");
            Assert.AreEqual(played, session.Wallet.Get(CurrencyType.Gem), Where("Huỷ mà vẫn reset"));
            yield return WaitPopupHidden();
            Assert.AreEqual(0, UiDriver.FindButtons("ResetYesBtn_PH_340x110").Count, Where("Huỷ phải đóng hộp xác nhận"));
            Assert.IsTrue(File.Exists(_savePath), Where("Huỷ mà file save mất"));
            Assert.AreEqual(1, UiDriver.FindButtons("MenuResetBtn_PH_700x100").Count, Where("Huỷ xong Menu vẫn mở"));

            _step = "R4 Reset → Xoá hết";
            yield return ClickWhenReady("MenuResetBtn_PH_700x100");
            var oldHub = Object.FindFirstObjectByType<HubNav>();
            yield return ClickWhenReady("ResetYesBtn_PH_340x110");
            yield return WaitForNewHub(oldHub);

            _step = "R5 kiểm game mới";
            Assert.AreEqual(newGems, session.Wallet.Get(CurrencyType.Gem), Where("Gem sau Xoá hết"));
            CollectionAssert.AreEqual(newTeam, roster.GetBattleTeam().Select(c => c.Id).ToList(), Where("đội sau Xoá hết"));
            Assert.AreEqual(newFragments, roster.GetFragments(starter), Where("mảnh sau Xoá hết"));
            var hub = Object.FindFirstObjectByType<HubNav>();
            Assert.AreEqual(HubTab.Restaurant, hub.State.Current, Where("sau Xoá hết phải về Lobby"));
            Assert.IsFalse(hub.State.MenuOpen, Where("sau Xoá hết Menu không được mở"));
            foreach (var panel in new[] { "CharactersPanel_PH_1920x1080", "ModeSelectPanel_PH_1920x1080", "StageMapPanel_PH_1920x1080", "GachaPanel_PH_1920x1080", "MenuPanel_PH_1920x1080" })
                Assert.IsNull(GameObject.Find(panel), Where($"{panel} còn bật sau Xoá hết"));
            Assert.IsFalse(HubPending.TryTake(out _, out _), Where("Xoá hết không được để lại ô chờ"));
            var loaded = new SaveService(_savePath).Load();
            Assert.IsNotNull(loaded, Where("sau Reset phải có file save mới"));
            Assert.AreEqual(newGems, new Wallet(loaded).Get(CurrencyType.Gem), Where("Gem trong file save sau Reset"));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Hub_Menu_Language_KeepsTabAndPersists()
        {
            _step = "G1 Boot (Việt)";
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var combat = ServiceLocator.Get<CombatService>();
            // Máy dev có thể là tiếng Anh: ép về tiếng Việt rồi nạp lại để nhãn bắt đầu bằng tiếng Việt.
            Assert.IsTrue(session.SetLanguage(Language.Vi), Where("SetLanguage(Vi)"));
            SceneManager.LoadScene("Restaurant");
            yield return null;
            yield return WaitForScene("Restaurant");

            _step = "G2 Màn chơi";
            yield return ClickWhenReady("NavTabStages_PH_320x120");

            _step = "G3 Menu → Ngôn ngữ";
            yield return ClickWhenReady("NavTabMenu_PH_320x120");
            Assert.AreEqual("Ngôn ngữ: Tiếng Việt", GameObject.Find("MenuLanguageBtn_PH_700x100").GetComponentInChildren<Text>().text, Where("nhãn Ngôn ngữ trước khi đổi"));
            var oldHub = Object.FindFirstObjectByType<HubNav>();
            yield return ClickWhenReady("MenuLanguageBtn_PH_700x100");
            yield return WaitForNewHub(oldHub);
            yield return null; // LocalizedText.OnEnable của scene mới

            _step = "G4 kiểm sau khi nạp lại";
            var hub = Object.FindFirstObjectByType<HubNav>();
            Assert.AreEqual(Language.En, GameLanguage.Current, Where("GameLanguage"));
            Assert.AreEqual(HubTab.Stages, hub.State.Current, Where("đổi ngôn ngữ phải ở lại ô Màn chơi"));
            Assert.IsTrue(hub.State.MenuOpen, Where("đổi ngôn ngữ xong Menu phải còn mở"));
            Assert.AreEqual("Language: English", GameObject.Find("MenuLanguageBtn_PH_700x100").GetComponentInChildren<Text>().text, Where("nhãn Ngôn ngữ"));
            Assert.AreEqual("Restaurant", GameObject.Find("NavTabRestaurant_PH_320x120").GetComponentInChildren<Text>().text, Where("nhãn ô Quán phải theo tiếng Anh"));

            _step = "G5 nạp lại save tạm";
            var loaded = new SaveService(_savePath).Load();
            Assert.IsNotNull(loaded, Where("không đọc lại được save tạm"));
            Assert.AreEqual("en", loaded.Language, Where("Language trong save"));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Hub_BattleBack_OpensStageMap()
        {
            _step = "B1 Boot, vào trận màn Battle đầu";
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var combat = ServiceLocator.Get<CombatService>();
            yield return OpenInfoOfFirstBattle(combat);
            yield return StartChess();

            _step = "B2 Tạm dừng → Rời trận: về Lobby với bản đồ mở sẵn";
            yield return LeaveChess();
            var hub = Object.FindFirstObjectByType<HubNav>();
            Assert.IsNotNull(hub, Where("Restaurant nạp mà không có HubNav"));
            Assert.AreEqual(HubTab.Stages, hub.State.Current, Where("về từ trận phải ở ô Màn chơi"));
            Assert.IsFalse(hub.State.MenuOpen, Where("về từ trận không mở Menu"));
            Assert.IsNotNull(GameObject.Find("StageMapPanel_PH_1920x1080"), Where("bản đồ phải bật sẵn"));
        }

        // Đợt C, Chọn chế độ (spec 5.2): ô Màn chơi → Chọn chế độ; ô khoá ra "Sắp có"; Chương chính → Bản đồ → Quay lại; về từ trận mở sẵn Bản đồ.
        [UnityTest, Timeout(180000)]
        public IEnumerator Hub_ModeSelect_MapBackAndBattleReturn()
        {
            const string modePanel = "ModeSelectPanel_PH_1920x1080", mapPanel = "StageMapPanel_PH_1920x1080";
            _step = "M1 Boot, ô Màn chơi → Chọn chế độ";
            yield return BootToLobby();
            yield return ClickWhenReady("NavTabStages_PH_320x120");
            Assert.IsTrue(FindAny(modePanel).activeSelf, Where("ô Màn chơi phải mở Chọn chế độ"));
            Assert.IsFalse(FindAny(mapPanel).activeSelf, Where("ô Màn chơi không được mở thẳng Bản đồ"));

            _step = "M2 bốn ô khoá → Sắp có";
            foreach (var name in new[] { "ModeLockedHard_PH_440x260", "ModeLockedEvent_PH_440x260", "ModeLockedChallenge_PH_440x260", "ModeLockedArena_PH_440x260" })
            {
                FindAny("ComingSoonToast").SetActive(false);
                yield return ClickWhenReady(name);
                Assert.IsTrue(FindAny("ComingSoonToast").activeSelf, Where($"{name} phải hiện dòng Sắp có"));
                Assert.IsFalse(FindAny(mapPanel).activeSelf, Where($"{name} không được mở Bản đồ"));
            }

            _step = "M3 Chương chính → Bản đồ, chỉ Thể lực";
            yield return ClickWhenReady("ModeMain_PH_820x560");
            Assert.IsTrue(FindAny(mapPanel).activeSelf, Where("Chương chính phải mở Bản đồ"));
            yield return null;
            Assert.AreEqual("Stamina", ShownSlots(), Where("Bản đồ chỉ hiện Thể lực"));

            _step = "M4 Quay lại → Chọn chế độ";
            yield return ClickWhenReady("BackButton");
            Assert.IsFalse(FindAny(mapPanel).activeSelf, Where("Quay lại phải đóng Bản đồ"));
            Assert.IsTrue(FindAny(modePanel).activeSelf, Where("Quay lại phải về Chọn chế độ"));

            _step = "M5 Bản đồ → ô Quán → ô Màn chơi: luôn về Chọn chế độ";
            yield return ClickWhenReady("ModeMain_PH_820x560");
            yield return ClickWhenReady("NavTabRestaurant_PH_320x120");
            Assert.IsFalse(FindAny(mapPanel).activeSelf, Where("ô Quán phải đóng Bản đồ"));
            yield return ClickWhenReady("NavTabStages_PH_320x120");
            Assert.IsTrue(FindAny(modePanel).activeSelf);
            Assert.IsFalse(FindAny(mapPanel).activeSelf, Where("ô Màn chơi từ Quán phải về Chọn chế độ, không phải Bản đồ"));
            yield return ClickWhenReady("ModeMain_PH_820x560");
            yield return ClickWhenReady("NavTabStages_PH_320x120");
            Assert.IsFalse(FindAny(mapPanel).activeSelf, Where("bấm ô Màn chơi khi đang ở Bản đồ phải về Chọn chế độ"));

            _step = "M6 về từ trận mở sẵn Bản đồ";
            var oldHub = Object.FindFirstObjectByType<HubNav>();
            HubNav.OpenOnNextLoad(HubTab.Stages, false, stageMap: true);
            SceneManager.LoadScene("Restaurant");
            yield return WaitForNewHub(oldHub);
            yield return null;
            Assert.AreEqual(HubTab.Stages, Object.FindFirstObjectByType<HubNav>().State.Current, Where("ô chờ phải mở ô Màn chơi"));
            Assert.IsTrue(FindAny(mapPanel).activeSelf, Where("ô chờ có stageMap phải mở Bản đồ"));
            Assert.IsTrue(FindAny(modePanel).activeSelf, Where("Chọn chế độ còn bật dưới Bản đồ"));
            yield return ClickWhenReady("BackButton");
            Assert.IsFalse(FindAny(mapPanel).activeSelf, Where("Quay lại sau khi về từ trận"));
            // Chọn chế độ bật lúc nạp scene, trước khi CanvasScaler co canvas: scale vẫn phải theo bề rộng thật (màn batch 4:3 → 0.75).
            var panelRect = (RectTransform)FindAny(modePanel).transform;
            var scale = panelRect.Find("ModeContent").localScale.x;
            Assert.Less(panelRect.rect.width, 1900f, Where("ca này cần màn hẹp hơn 16:9"));
            Assert.AreEqual(FitWidthScale.ScaleFor(panelRect.rect.width), scale, 1e-3f, Where("scale của khung sau khi về từ trận"));
        }

        // Alerts chỉ còn thưởng chưa nhận (spec 2026-12-04 Việc 2): chấm theo thưởng, hộp tối đa 2 dòng, dòng tới đúng trang, qua raycast thật (L-036).
        [UnityTest, Timeout(300000)]
        public IEnumerator Hub_Notify_DotAndRowsGoToRightPlace()
        {
            const string notify = "AlertBtn_PH_110x100", dot = "NotifyDot_PH_28x28", row = "NotifyRow_PH_600x100", popup = "NotifyPopup";
            _step = "N1 Boot, game mới: thưởng nhiệm vụ chưa nhận làm chấm đỏ và đúng một dòng";
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var restaurant = ServiceLocator.Get<RestaurantService>();
            var hub = Object.FindFirstObjectByType<HubNav>();
            var missions = ServiceLocator.Get<BunDauPeo.Missions.MissionService>();
            var gifts = ServiceLocator.Get<BunDauPeo.Missions.GiftService>();
            Assert.Greater(missions.ClaimableCount(BunDauPeo.Missions.MissionService.TabDaily) + missions.ClaimableCount(BunDauPeo.Missions.MissionService.TabNewbie), 0, Where("game mới phải có thưởng nhiệm vụ"));
            yield return new WaitForSecondsRealtime(0.7f);
            Assert.IsTrue(FindAny(dot).activeSelf, Where("có thưởng chưa nhận mà chấm không bật"));
            yield return ClickWhenReady(notify);
            var rows = UiDriver.FindButtons(row).OrderBy(b => b.transform.GetSiblingIndex()).ToList();
            Assert.AreEqual(1 + (gifts.ClaimableCount > 0 ? 1 : 0), rows.Count, Where("số dòng = số loại thưởng còn"));
            Assert.AreEqual(UiText.Get("notify.mission_reward"), rows[0].GetComponentInChildren<Text>().text, Where("dòng 1 là thưởng nhiệm vụ"));
            Assert.IsFalse(FindAny("NotifyEmpty").activeSelf, Where("có thưởng mà dòng trống vẫn bật"));
            Assert.IsTrue(FindAny("LobbyHud").activeSelf, Where("hộp nổi không được đổi bố cục Lobby"));
            yield return ClickWhenReady("NotifyDim");
            yield return WaitPopupHidden();
            Assert.IsFalse(FindAny(popup).activeSelf, Where("bấm nền mờ phải đóng hộp"));

            // Thể lực đầy, đủ mảnh không còn làm chấm đỏ hay thêm dòng.
            _step = "N2 thể lực đầy không còn lên Alerts";
            ServerStamina(session, ServiceLocator.Get<CombatService>().Stamina.Max);
            yield return new WaitForSecondsRealtime(0.7f);
            yield return ClickWhenReady(notify);
            Assert.AreEqual(rows.Count, UiDriver.FindButtons(row).Count, Where("thể lực không được thêm dòng"));
            yield return ClickWhenReady("NotifyDim");

            // Mỗi lần đứng ở ô Màn chơi rồi mới bấm (Shop ẩn thanh dưới và nút Thông báo): đích phải tự kéo về ô của nó.
            _step = "N4 bấm dòng thưởng nhiệm vụ mở trang Nhiệm vụ";
            yield return ClickWhenReady("NavTabStages_PH_320x120");
            yield return ClickWhenReady(notify);
            var current = UiDriver.FindButtons(row).OrderBy(b => b.transform.GetSiblingIndex()).ToList();
            var result = UiDriver.Click(current[0]);
            Assert.AreEqual(ClickStatus.Clicked, result.Status, Where(result.ToString()));
            yield return null;
            yield return null;
            yield return WaitPopupHidden();
            Assert.IsFalse(FindAny(popup).activeSelf, Where("bấm dòng phải đóng hộp"));
            Assert.AreEqual(HubTab.Restaurant, hub.State.Current, Where("thưởng nhiệm vụ phải về ô Quán"));
            Assert.IsTrue(FindAny("MissionsPageRoot").activeInHierarchy, Where("phải mở trang Nhiệm vụ"));
            Assert.IsFalse(FindAny("NavBar_PH_1920x120").activeSelf, Where("trang Nhiệm vụ che thanh dưới"));
            var missionsRoot = FindAny("MissionsPageRoot").transform;
            UiDriver.Click(UiDriver.FindButtons("CloseButton").First(b => b.transform.IsChildOf(missionsRoot)));
            yield return null;
            Assert.IsTrue(FindAny("NavBar_PH_1920x120").activeSelf, Where("đóng trang Nhiệm vụ thì thanh dưới hiện lại"));

            _step = "N5 Menu mở: nút vẫn bấm được, bấm dòng thì Menu đóng";
            yield return ClickWhenReady("NavTabMenu_PH_320x120");
            Assert.IsTrue(FindAny("MenuPanel_PH_1920x1080").activeSelf);
            yield return ClickWhenReady(notify);
            Assert.IsTrue(FindAny(popup).activeSelf, Where("hộp phải mở được trên Menu"));
            var menuRows = UiDriver.FindButtons(row).OrderBy(b => b.transform.GetSiblingIndex()).ToList();
            var menuResult = UiDriver.Click(menuRows[0]);
            Assert.AreEqual(ClickStatus.Clicked, menuResult.Status, Where(menuResult.ToString()));
            yield return null;
            Assert.IsFalse(FindAny("MenuPanel_PH_1920x1080").activeSelf, Where("bấm dòng phải đóng Menu"));
            Assert.AreEqual(HubTab.Restaurant, hub.State.Current);
            CloseMissionsPage();
            yield return null;
            yield return ClickWhenReady("NavTabRestaurant_PH_320x120");

            _step = "N6 nhận hết thưởng: chấm tắt, hộp trống; thưởng hết ngay trước khi bấm dòng vẫn không lỗi";
            yield return ClickWhenReady(notify);
            var stale = UiDriver.FindButtons(row).OrderBy(b => b.transform.GetSiblingIndex()).ToList();
            foreach (var tab in new[] { BunDauPeo.Missions.MissionService.TabDaily, BunDauPeo.Missions.MissionService.TabNewbie })
            {
                if (missions.ClaimableCount(tab) == 0) continue;
                var claim = missions.ClaimAllAsync(tab);
                while (!claim.IsCompleted) yield return null;
            }

            if (gifts.ClaimableCount > 0)
            {
                var claimGifts = gifts.ClaimAllAsync();
                while (!claimGifts.IsCompleted) yield return null;
            }

            var staleResult = UiDriver.Click(stale[0]);
            Assert.AreEqual(ClickStatus.Clicked, staleResult.Status, Where(staleResult.ToString()));
            yield return null;
            Assert.AreEqual(HubTab.Restaurant, hub.State.Current, Where("thưởng đã nhận vẫn phải về ô Quán"));
            yield return WaitPopupHidden();
            Assert.IsFalse(FindAny(popup).activeSelf, Where("hộp phải đóng"));
            // Nút Thông báo ẩn cùng thanh dưới khi trang Nhiệm vụ mở nên chấm chỉ cập nhật sau khi đóng trang.
            CloseMissionsPage();
            yield return new WaitForSecondsRealtime(0.7f);
            Assert.IsFalse(FindAny(dot).activeSelf, Where("nhận hết mà chấm vẫn bật"));
            CloseMissionsPage();
            yield return null;
            yield return ClickWhenReady("NavTabRestaurant_PH_320x120");
            yield return ClickWhenReady(notify);
            Assert.IsTrue(FindAny("NotifyEmpty").activeSelf, Where("không còn thưởng phải ghi dòng trống"));
            yield return ClickWhenReady("NotifyDim");

            _step = "N7 Gacha quay: nút ẩn cùng thanh";
            ServerGem(session, 5000);
            yield return ClickWhenReady("NavTabGacha_PH_320x120");
            Assert.IsTrue(FindAny(notify).activeInHierarchy, Where("trang roll phải có nút Thông báo"));
            yield return ClickWhenReady("TenButton");
            yield return null;
            Assert.IsFalse(FindAny(notify).activeInHierarchy, Where("đang lộ nhân vật mà nút Thông báo còn hiện"));

            _step = "N8 Pull again tại Total trừ Gem và quay lại; Cancel về trang roll";
            yield return WaitForGachaTotal();
            Assert.IsFalse(FindAny("TotalWarningText").GetComponent<UnityEngine.UI.Text>().text.Length > 0, Where("đủ Gem thì dòng cảnh báo phải rỗng"));
            var gemAtTotal = session.Wallet.Get(CurrencyType.Gem);
            yield return ClickWhenReady("TotalPullAgainButton");
            Assert.IsFalse(FindAny("TotalRoot").activeInHierarchy, Where("Pull again phải ẩn Total"));
            var gemAfterAgain = session.Wallet.Get(CurrencyType.Gem);
            Assert.Less(gemAfterAgain, gemAtTotal, Where("Pull again phải trừ Gem"));
            yield return WaitForGachaTotal();
            yield return ClickWhenReady("TotalCancelButton");
            yield return null;
            Assert.IsFalse(FindAny("TotalRoot").activeInHierarchy, Where("Cancel phải ẩn Total"));
            Assert.AreEqual(gemAfterAgain, session.Wallet.Get(CurrencyType.Gem), Where("Cancel không được trừ Gem"));
            Assert.IsTrue(FindAny(notify).activeInHierarchy, Where("Cancel phải về trang roll"));

            _step = "N9 thiếu Gem tại Total: cảnh báo hiện, Quay tiếp xám và không trừ Gem";
            ServerGem(session, 900 - session.Wallet.Get(CurrencyType.Gem));
            yield return ClickWhenReady("TenButton");
            yield return WaitForGachaTotal();
            Assert.IsTrue(FindAny("TotalWarningText").GetComponent<UnityEngine.UI.Text>().text.Contains("900"), Where("hết Gem thì cảnh báo phải ghi số Gem cần"));
            Assert.IsFalse(FindAny("TotalPullAgainButton").GetComponent<UnityEngine.UI.Button>().interactable, Where("hết Gem thì Quay tiếp phải xám"));
            Assert.AreEqual(0L, session.Wallet.Get(CurrencyType.Gem), Where("lượt quay tiếp bị chặn không được trừ Gem"));
            yield return ClickWhenReady("TotalCancelButton");

            _step = "N10 lịch sử quay: 10 dòng/trang, trang 2 mở được, Đóng về trang roll";
            yield return ClickWhenReady("HistoryButton");
            var historyBox = FindAny("HistoryPopup").transform.Find("GachaHistoryBox_PH_1200x800");
            var pageText = historyBox.Find("PageText").GetComponent<UnityEngine.UI.Text>();
            StringAssert.Contains(" 1/", pageText.text, Where("mở lịch sử thì ở trang 1"));
            Assert.IsFalse(historyBox.Find("HistoryPrevButton_PH_90x60").GetComponent<UnityEngine.UI.Button>().interactable, Where("trang 1 thì nút lùi xám"));
            var firstRow = historyBox.Find("HistoryRow_PH_1100x48");
            Assert.IsTrue(firstRow.gameObject.activeSelf, Where("có lượt quay thì dòng đầu hiện"));
            Assert.IsNotEmpty(firstRow.Find("NameText").GetComponent<UnityEngine.UI.Text>().text, Where("dòng đầu có tên"));
            yield return ClickWhenReady("HistoryNextButton_PH_90x60");
            StringAssert.Contains(" 2/", pageText.text, Where("bấm ▶ sang trang 2"));
            yield return ClickWhenReady("CloseButton");
            yield return WaitPopupHidden();
            Assert.IsFalse(FindAny("HistoryPopup").activeInHierarchy, Where("Đóng phải tắt hộp lịch sử"));
        }

        // Đợt C, Hồ sơ (spec 5.4): tên và avatar giữ qua nạp lại save. Reset (đường DEV) lúc hộp mở và ô tên đang gõ dở: hộp đóng, chữ dở không vào save mới
        // (Review Focus 1, L-035). Mở hộp, bấm ô, bấm Đóng qua raycast thật (L-036); bàn phím không giả được nên chữ gõ gán thẳng vào ô, rồi bấm Xác nhận qua raycast. Luật đổi tên 30 ngày: lần đầu miễn phí, lần hai bị khoá, Reset xong đổi lại được.
        [UnityTest, Timeout(300000)]
        public IEnumerator Hub_Profile_NameAvatarPersistAndReset()
        {
            const string avatarButton = "Avatar_PH_140x140", popup = "ProfilePopup", nameInput = "NameInput_PH_560x90", pen = "NameEditBtn_PH_70x70", confirm = "RenameConfirmBtn", cell = "AvatarCell_PH_120x120", ring = "AvatarSelected_PH_136x136";
            _step = "P1 Boot, game mới chưa có tên";
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var profile = ServiceLocator.Get<PlayerProfile>();
            var owned = session.Roster.GetOwned();
            Assert.GreaterOrEqual(owned.Count, 2, Where("game mới cần ít nhất 2 nhân vật để chọn ô thứ hai"));
            Assert.AreEqual("", profile.Name, Where("game mới chưa có tên"));
            Assert.AreEqual("", profile.AvatarId, Where("game mới chưa có avatar"));
            AssertAvatarShows(null, Where("avatar Lobby của game mới"));

            _step = "P2 bấm avatar → hộp mở, quán không đổi bố cục";
            yield return ClickWhenReady(avatarButton);
            Assert.IsTrue(FindAny(popup).activeSelf, Where("bấm avatar mà hộp Hồ sơ không mở"));
            Assert.IsTrue(FindAny("LobbyHud").activeSelf, Where("hộp nổi không được đổi bố cục Lobby"));
            Assert.AreEqual(UiText.Get("profile.default_name"), FindAny("ProfileNameText").GetComponent<Text>().text, Where("chưa đặt tên thì hiện tên mặc định"));
            Assert.IsFalse(FindAny("RenameBox").activeSelf, Where("hộp đổi tên đóng lúc đầu"));

            _step = "P2b dòng ID, Sao chép (Online đợt 1)";
            StringAssert.Contains(_server.PlayerId, FindAny("ProfileIdText").GetComponent<Text>().text, Where("dòng ID có PlayerId đầy đủ"));
            Assert.IsFalse(FindAny("CopiedText").activeSelf, Where("chưa bấm Sao chép"));
            GUIUtility.systemCopyBuffer = "";
            yield return ClickWhenReady("ProfileIdCopyBtn_PH_56x56");
            Assert.AreEqual(_server.PlayerId, GUIUtility.systemCopyBuffer, Where("clipboard có ID"));
            Assert.IsTrue(FindAny("CopiedText").activeSelf, Where("hiện Đã chép"));

            _step = "P3 đổi tên lần đầu (trim, cắt 12 ký tự), lần hai bị khoá, chọn avatar ô thứ hai";
            yield return ClickWhenReady(pen);
            Assert.IsTrue(FindAny("RenameBox").activeSelf, Where("bấm bút phải mở hộp đổi tên"));
            var input = FindAny(nameInput).GetComponent<InputField>();
            Assert.AreEqual(UiText.Get("profile.default_name"), input.placeholder.GetComponent<Text>().text, Where("ô trống phải hiện tên mặc định"));
            Assert.AreEqual(UiText.Get("profile.rename_free"), FindAny("RenameInfo").GetComponent<Text>().text, Where("lần đầu: dòng miễn phí"));
            input.text = "0123456789ABCDEF"; // InputField.characterLimit tự cắt còn 12
            yield return ClickWhenReady(confirm);
            Assert.AreEqual("0123456789AB", profile.Name, Where("tên dài phải bị trim và cắt còn 12 ký tự trước khi lưu"));
            Assert.IsFalse(FindAny("RenameBox").activeSelf, Where("đổi xong hộp con đóng"));
            Assert.AreEqual("0123456789AB", FindAny("ProfileNameText").GetComponent<Text>().text, Where("tên hiện trên hộp chính"));
            Assert.AreEqual(30, profile.NameDaysLeft, Where("vừa đổi: còn đủ 30 ngày"));
            yield return ClickWhenReady(pen);
            Assert.IsFalse(input.interactable, Where("đang khoá: ô nhập tắt"));
            Assert.IsFalse(FindAny(confirm).GetComponent<Button>().interactable, Where("đang khoá: Xác nhận tắt"));
            StringAssert.Contains("30", FindAny("RenameInfo").GetComponent<Text>().text, Where("dòng Còn 30 ngày"));
            yield return ClickWhenReady("RenameCancelBtn");
            Assert.IsFalse(FindAny("RenameBox").activeSelf, Where("Huỷ đóng hộp con"));
            Assert.AreEqual("0123456789AB", profile.Name, Where("Huỷ không đổi tên"));
            // FindButtons không đảm bảo thứ tự; ô được thêm theo thứ tự sở hữu nên xếp theo vị trí trong lưới.
            var cells = UiDriver.FindButtons(cell).OrderBy(b => b.transform.GetSiblingIndex()).ToList();
            Assert.AreEqual(owned.Count, cells.Count, Where("mỗi nhân vật đã sở hữu một ô"));
            var click = UiDriver.Click(cells[1], cell);
            Assert.AreEqual(ClickStatus.Clicked, click.Status, Where(click.ToString()));
            yield return null;
            Assert.AreEqual(owned[1].Id, profile.AvatarId, Where("bấm ô thứ hai phải chọn nhân vật thứ hai"));
            for (var i = 0; i < cells.Count; i++)
                Assert.AreEqual(i == 1, cells[i].transform.Find(ring).gameObject.activeSelf, Where($"viền vàng của ô {i}"));
            AssertAvatarShows(owned[1], Where("avatar Lobby sau khi chọn"));

            _step = "P4 Đóng hộp, nạp lại save";
            yield return ClickWhenReady("CloseButton");
            yield return WaitPopupHidden();
            Assert.IsFalse(FindAny(popup).activeSelf, Where("Đóng phải tắt hộp"));
            Assert.AreEqual("0123456789AB", profile.Name, Where("tên giữ nguyên"));
            var saved = new SaveService(_savePath).Load();
            Assert.AreEqual("0123456789AB", saved.PlayerName, Where("tên trong file save"));
            Assert.AreNotEqual(0L, saved.NameChangedUtcTicks, Where("mốc đổi tên trong file save"));
            Assert.AreEqual(owned[1].Id, saved.AvatarCharacterId, Where("avatar trong file save"));

            _step = "P5 mở hộp đổi tên, gõ dở 'Zed', Reset đường DEV";
            yield return ClickWhenReady(avatarButton);
            yield return ClickWhenReady(pen);
            input = FindAny(nameInput).GetComponent<InputField>();
            input.text = "Zed";
            var oldHub = Object.FindFirstObjectByType<HubNav>();
            Assert.AreEqual(OnlineStatus.Ok, Done(DevOverlay.ResetAll()), Where("Reset"));
            Assert.IsFalse(PopupMotion.IsShown(FindAny(popup)), Where("Reset phải đóng hộp Hồ sơ trước khi chạy"));
            Assert.AreEqual("", profile.Name, Where("tên sau Reset phải về mặc định"));
            Assert.AreEqual("", profile.AvatarId, Where("avatar sau Reset phải về trống"));
            SceneManager.LoadScene(BattleView.RestaurantScene);
            yield return WaitForNewHub(oldHub);
            yield return null;
            yield return null;
            Assert.AreEqual("", profile.Name, Where("chữ gõ dở không được ghi vào save mới"));
            AssertAvatarShows(null, Where("avatar Lobby sau Reset"));
            var after = new SaveService(_savePath).Load();
            Assert.AreEqual("", after.PlayerName, Where("tên trong file save sau Reset"));
            Assert.AreEqual("", after.AvatarCharacterId, Where("avatar trong file save sau Reset"));
            Assert.AreEqual(0L, after.NameChangedUtcTicks, Where("Reset xoá mốc đổi tên"));
            Assert.AreEqual(0, profile.NameDaysLeft, Where("Reset xong đổi tên lại được"));
        }

        // Ảnh Hồ sơ ở 16:9, 16:10, 4:3, 20:9 (và hộp đổi tên) ra D:/bdp_BunDauPeo/shots/profile-*.png cho user duyệt. Capture dựng Canvas theo cỡ camera đích;
        // HudScale/safe area thật của máy chỉ có trên thiết bị, nên ảnh 4:3 offline không phản ánh hết CanvasScaler.
        [UnityTest, Timeout(300000)]
        public IEnumerator Profile_Screenshots_Aspects()
        {
            _step = "S1 Boot, mở Hồ sơ";
            yield return BootToLobby();
            ServiceLocator.Get<PlayerProfile>().SetName("Bé Peo");
            yield return ClickWhenReady("Avatar_PH_140x140");
            yield return null;
            foreach (var (tag, width) in new[] { ("16x9", 1920), ("16x10", 1728), ("4x3", 1440), ("20x9", 2400) })
            {
                _step = "S2 chụp " + tag;
                var path = ScreenCapture1080.Capture($"profile-{tag}.png", null, width, 1080);
                Assert.IsFalse(path.StartsWith("ERROR"), Where(path));
                yield return null;
            }

            _step = "S3 hộp đổi tên";
            yield return ClickWhenReady("NameEditBtn_PH_70x70");
            Assert.IsFalse(ScreenCapture1080.Capture("profile-rename.png").StartsWith("ERROR"), Where("chụp hộp đổi tên"));
        }

        // Ảnh thiết kế lại quán (Phiên 3) ở 16:9 ra D:/bdp_BunDauPeo/shots/redesign-*.png: Lobby ở Lv1/10/20/40, màn Chất lượng, Cửa hàng lọc (Cần Lv X), và đo khung/batches ở Lv40 (sàn 16×16 + sân 6).
        [UnityTest, Timeout(600000)]
        public IEnumerator Restaurant_Redesign_Screenshots_And_Perf()
        {
            _step = "D1 Boot";
            yield return BootToLobby();
            var level = ServiceLocator.Get<PlayerLevelService>();
            foreach (var target in new[] { 1, 10, 20, 40 })
            {
                _step = "D2 Lobby Lv" + target;
                var guard = 0;
                while (level.Level < target && guard++ < 100) ServerExp(Math.Max(1, level.ExpToNext));
                for (var i = 0; i < 4; i++) yield return null;
                yield return DismissLevelUp();
                Assert.IsFalse(ScreenCapture1080.Capture($"redesign-lobby-lv{target}.png").StartsWith("ERROR"), Where("chụp Lobby Lv" + target));
                if (target == 1) yield return QualityAndShopShots();
                if (target == 40)
                {
                    Object.FindFirstObjectByType<RestaurantFloorView>(FindObjectsInactive.Include).Apply(16, 6); // đo cỡ tối đa dù cấp tối đa của config thấp hơn
                    for (var i = 0; i < 4; i++) yield return null;
                    Assert.IsFalse(ScreenCapture1080.Capture("redesign-lobby-16x16.png").StartsWith("ERROR"), Where("chụp 16x16"));
#if UNITY_EDITOR
                    var times = new List<float>();
                    for (var i = 0; i < 120; i++)
                    {
                        yield return null;
                        times.Add(Time.unscaledDeltaTime * 1000f);
                    }

                    times.Sort();
                    var path = Path.Combine(Path.GetDirectoryName(ScreenCapture1080.Capture("redesign-perf-probe.png")) ?? ".", "redesign-perf.txt");
                    File.WriteAllText(path, $"Lv40 16x16+yard6: frame ms (editor, no vsync) median {times[times.Count / 2]:F2}, p95 {times[(int)(times.Count * 0.95)]:F2}, max {times[times.Count - 1]:F2}; batches {UnityEditor.UnityStats.batches}, setPass {UnityEditor.UnityStats.setPassCalls}, tris {UnityEditor.UnityStats.triangles}, active SpriteRenderers {Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Length}\n");
#endif
                }
            }
        }

        private IEnumerator QualityAndShopShots()
        {
            _step = "D3 màn Chất lượng";
            var quality = Object.FindFirstObjectByType<QualityPopup>(FindObjectsInactive.Include);
            quality.Open();
            for (var i = 0; i < 3; i++) yield return null;
            Assert.IsFalse(ScreenCapture1080.Capture("redesign-quality.png").StartsWith("ERROR"), Where("chụp Chất lượng"));
            quality.Buy(QualityCategory.Hygiene);
            for (var i = 0; i < 3; i++) yield return null;
            Assert.IsFalse(ScreenCapture1080.Capture("redesign-shop-hygiene.png").StartsWith("ERROR"), Where("chụp Shop lọc"));
            Object.FindFirstObjectByType<FurnitureShopPanel>(FindObjectsInactive.Include).ClearFilter();
            for (var i = 0; i < 3; i++) yield return null;
            Assert.IsFalse(ScreenCapture1080.Capture("redesign-shop-all.png").StartsWith("ERROR"), Where("chụp Shop tất cả"));
            Object.FindFirstObjectByType<FurnitureShopPanel>(FindObjectsInactive.Include).Close();
            Object.FindFirstObjectByType<PlaceController>(FindObjectsInactive.Include).Exit();
            yield return null;
        }

        // Popup lên cấp (có thể xếp hàng nhiều cái) che màn: bấm OK tới khi hết.
        private IEnumerator DismissLevelUp()
        {
            for (var guard = 0; guard < 60; guard++)
            {
                var ok = GameObject.Find("LevelUpOkBtn_PH_320x100");
                if (ok == null)
                {
                    yield return null;
                    if (GameObject.Find("LevelUpOkBtn_PH_320x100") == null) yield break;
                    continue;
                }

                ok.GetComponent<Button>().onClick.Invoke();
                yield return null;
            }
        }

        // Ảnh quán ở 4 tỉ lệ (cột nút phải không chồng), HUD ẩn bằng nút mắt, popup Xếp nhân vật: D:/bdp_BunDauPeo/shots/restaurant-*.png.
        [UnityTest, Timeout(300000)]
        public IEnumerator Restaurant_Screenshots_Aspects_HudToggle_Cast()
        {
            _step = "R1 Boot, quán";
            yield return BootToLobby();
            foreach (var (tag, width) in new[] { ("16x9", 1920), ("16x10", 1728), ("4x3", 1440), ("20x9", 2400) })
            {
                _step = "R2 chụp " + tag;
                Assert.IsFalse(ScreenCapture1080.Capture($"restaurant-{tag}.png", null, width, 1080).StartsWith("ERROR"), Where("chụp " + tag));
                yield return null;
            }

            _step = "R2b Menu quán mở ở 4 tỉ lệ";
            yield return ClickWhenReady("MenuButton");
            foreach (var (tag, width) in new[] { ("16x9", 1920), ("16x10", 1728), ("4x3", 1440), ("20x9", 2400) })
            {
                yield return null;
                Assert.IsFalse(ScreenCapture1080.Capture($"restaurant-menu-open-{tag}.png", null, width, 1080).StartsWith("ERROR"), Where("chụp Menu mở " + tag));
            }

            yield return ClickWhenReady("MenuButton");

            _step = "R3 nút mắt";
            yield return ClickWhenReady("HudEyeToggleBtn_PH_90x90");
            yield return null;
            Assert.IsFalse(FindAny("LobbyHud").GetComponent<CanvasGroup>().interactable, Where("HUD phải ẩn"));
            Assert.IsFalse(ScreenCapture1080.Capture("restaurant-hud-hidden.png").StartsWith("ERROR"), Where("chụp HUD ẩn"));
            yield return ClickWhenReady("HudEyeToggleBtn_PH_90x90");
            Assert.IsTrue(FindAny("LobbyHud").GetComponent<CanvasGroup>().interactable, Where("HUD phải hiện lại"));

            _step = "R4 Xếp nhân vật";
            yield return OpenMenuItem("CastButton");
            yield return null;
            Assert.IsFalse(ScreenCapture1080.Capture("restaurant-cast.png").StartsWith("ERROR"), Where("chụp popup"));
        }

        // Avatar Lobby: chưa chọn → không chữ; đã chọn → chữ cái đầu. Màu nền hình tự có màu gốc, không nhuộm theo độ hiếm.
        private static void AssertAvatarShows(CharacterDefinition character, string message)
        {
            var initial = FindAny("Avatar_PH_140x140").transform.Find("AvatarFace_PH_100x100/AvatarInitial").GetComponent<Text>().text;
            Assert.AreEqual(AvatarRule.Initial(character), initial, message + " (chữ cái đầu)");
        }

        // --- Vòng ô của hub, thanh Gacha, Reset lỗi trong Menu, ảnh chụp cho playtest (spec UI hub 7).

        private static readonly string[] HubPanels = { "CharactersPanel_PH_1920x1080", "ModeSelectPanel_PH_1920x1080", "GachaPanel_PH_1920x1080" };

        // GameObject.Find bỏ qua object đang tắt, mà ở đây cần đọc cả trạng thái tắt.
        private static GameObject FindAny(string name) =>
            Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(t => name.EndsWith("*") ? t.name.StartsWith(name.TrimEnd('*')) : t.name == name).gameObject; // "Tên*" = theo tiền tố (tên ảnh có kích thước)

        private void AssertOnlyPanelOpen(string open)
        {
            foreach (var panel in HubPanels)
                Assert.AreEqual(panel == open, FindAny(panel).activeSelf, Where($"{panel} phải {(panel == open ? "bật" : "tắt")}"));
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator Hub_TabLoop_OpensEachPanel()
        {
            _step = "T1 Boot";
            yield return BootToLobby();
            var restaurant = ServiceLocator.Get<RestaurantService>();
            var hub = Object.FindFirstObjectByType<HubNav>();
            AssertOnlyPanelOpen(null);
            Assert.IsTrue(restaurant.IsPresent, Where("vào Lobby mà quán không có mặt"));

            _step = "T2 Nhân vật, Màn chơi, Gacha";
            foreach (var (tab, panel, expected) in new[]
                     {
                         ("NavTabCharacters_PH_320x120", HubPanels[0], HubTab.Characters),
                         ("NavTabStages_PH_320x120", HubPanels[1], HubTab.Stages),
                         ("NavTabGacha_PH_320x120", HubPanels[2], HubTab.Gacha),
                     })
            {
                yield return ClickWhenReady(tab);
                AssertOnlyPanelOpen(panel);
                Assert.AreEqual(expected, hub.State.Current, Where($"{tab} không đổi ô hiện tại"));
                Assert.IsTrue(restaurant.IsPresent, Where($"mở {panel} mà quán rời đi: sự cố và chuyên cần sẽ dừng"));
            }

            _step = "T2b Shop vẫn hiện thanh dưới, ô Quán về Quán";
            Assert.IsTrue(FindAny("NavBar_PH_1920x120").activeSelf, Where("Shop phải hiện thanh dưới"));
            yield return ClickWhenReady("NavTabRestaurant_PH_320x120");
            Assert.AreEqual(HubTab.Restaurant, hub.State.Current, Where("Quay lại của Shop về ô Quán"));
            AssertOnlyPanelOpen(null);
            yield return ClickWhenReady("NavTabStages_PH_320x120");

            _step = "T3 Cốt truyện mở panel riêng, rồi về Màn chơi";
            yield return ClickWhenReady("NavTabStory_PH_320x120");
            Assert.AreEqual(HubTab.Story, hub.State.Current, Where("ô Cốt truyện đổi ô hiện tại"));
            Assert.IsTrue(FindAny("StoryPanel").activeSelf, Where("panel Cốt truyện mở"));
            AssertOnlyPanelOpen(null);
            yield return ClickWhenReady("NavTabStages_PH_320x120");
            Assert.IsFalse(FindAny("StoryPanel").activeSelf, Where("đổi ô thì panel Cốt truyện đóng"));
            AssertOnlyPanelOpen(HubPanels[1]);

            _step = "T4 Menu mở rồi Quán";
            yield return ClickWhenReady("NavTabMenu_PH_320x120");
            Assert.IsTrue(FindAny("MenuPanel_PH_1920x1080").activeSelf, Where("ô Menu phải mở Menu"));
            yield return ClickWhenReady("NavTabRestaurant_PH_320x120");
            AssertOnlyPanelOpen(null);
            Assert.IsFalse(FindAny("MenuPanel_PH_1920x1080").activeSelf, Where("bấm ô Quán phải đóng Menu"));
            Assert.AreEqual(HubTab.Restaurant, hub.State.Current);
            Assert.IsTrue(restaurant.IsPresent);

            // Review Focus 1: trang của quán đang mở mà bấm ô khác thì trang phải đóng qua IHubPage.Close().
            _step = "T5 Xếp nhân vật → Cancel";
            yield return OpenMenuItem("CastButton");
            Assert.IsTrue(FindAny("CastPanelRoot").activeSelf, Where("CastButton không mở popup Xếp nhân vật"));
            yield return ClickWhenReady("CastCancelButton");
            Assert.IsFalse(FindAny("CastPanelRoot").activeSelf, Where("Cancel phải đóng popup"));

        }

        private static readonly string[] ResourceSlotNames = { "Stamina", "Coin", "Gem" };

        // Các ô tài nguyên đang hiện (tính cả cha bị tắt), ví dụ "Stamina,Coin". Rỗng khi cả thanh tắt.
        private static string ShownSlots() =>
            string.Join(",", ResourceSlotNames.Where(n => FindAny($"Res{n}_PH_175x76").activeInHierarchy));

        // Nút trùng tên (ResPlus_PH_44x44 có 3 cái) thì UiDriver báo Ambiguous: bấm thẳng bằng sự kiện click.
        private static void ClickDirect(Button button) =>
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);

        // Cửa hàng, Kho nằm ở hàng nút dưới màn của chế độ Xây dựng: vào Build từ Menu quán trước khi bấm chúng.
        private IEnumerator EnterBuildMode()
        {
            if (!FindAny("BuildRow_PH_660x110").activeSelf) yield return OpenMenuItem("BuildButton");
        }

        // Xây dựng, Xếp nhân vật, Nâng cấp là ba mục của danh sách Menu quán: bấm nút Menu rồi bấm mục.
        // Mục Nâng cấp ẩn khỏi danh sách (Kattery v2, spec Item 8.3) nhưng trang còn mở từ bảng Chất lượng: gọi thẳng nút.
        private static void OpenUpgradePage() => FindAny("UpgradeButton").GetComponent<Button>().onClick.Invoke();

        private IEnumerator OpenMenuItem(string item)
        {
            yield return ClickWhenReady("MenuButton");
            Assert.IsTrue(FindAny("MenuList_PH_300x420").activeSelf, Where("nút Menu phải mở danh sách"));
            yield return ClickWhenReady(item);
            Assert.IsFalse(FindAny("MenuList_PH_300x420").activeSelf, Where("chọn một mục phải đóng danh sách"));
        }

        // Spec UI hub B mục 7: thanh tài nguyên đổi theo ô và theo trang đang mở; avatar, Shop, nút + báo Sắp có; banner mở Gacha.
        [UnityTest, Timeout(240000)]
        public IEnumerator Hub_ResourceBar_FollowsTabsAndPages()
        {
            _step = "B1 Boot, Lobby";
            yield return BootToLobby();
            var hub = Object.FindFirstObjectByType<HubNav>();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            ServerGem(session, 5000);
            var bar = (RectTransform)FindAny("ResourceBar_PH_700x76").transform;
            yield return null;
            Assert.AreEqual("Stamina,Coin,Gem", ShownSlots(), Where("Lobby phải hiện 3 ô, không Vật liệu"));
            Assert.AreEqual(0f, bar.anchorMin.x, Where("Lobby: thanh neo trái, cạnh avatar"));
            Assert.IsTrue(FindAny("LobbyHud").activeSelf, Where("Lobby phải bật LobbyHud"));
            Assert.AreEqual($"{session.Wallet.Get(CurrencyType.Gem)}",FindAny("ResGem_PH_175x76").GetComponentInChildren<Text>().text, Where("ô Gem phải ghi số trong ví"));

            _step = "B2 Nhân vật → Coin";
            yield return ClickWhenReady("NavTabCharacters_PH_320x120");
            yield return null;
            Assert.AreEqual("Coin", ShownSlots(), Where("Nhân vật chỉ hiện Coin"));
            Assert.AreEqual(1f, bar.anchorMin.x, Where("ngoài Lobby thanh neo trên-phải"));
            Assert.IsFalse(FindAny("LobbyHud").activeSelf, Where("rời Lobby phải tắt LobbyHud"));

            _step = "B3 Màn chơi → Thể lực, Popup màn và Chọn đội vẫn Thể lực";
            yield return ClickWhenReady("NavTabStages_PH_320x120");
            yield return null;
            Assert.AreEqual("Stamina", ShownSlots(), Where("Chọn chế độ chỉ hiện Thể lực"));
            yield return ClickWhenReady("ModeMain_PH_820x560");
            yield return null;
            Assert.AreEqual("Stamina", ShownSlots(), Where("Bản đồ chỉ hiện Thể lực"));
            var stages = ServiceLocator.Get<CombatService>().Config.Stages.Items;
            var battleIndex = stages.Select((st, i) => (st, i)).First(x => x.st.Kind == StageKind.Battle).i;
            for (var i = 0; i < battleIndex; i++)
            {
                yield return ClickWhenReady("Node" + i);
                yield return ClickWhenReady("ContinueButton");
            }

            yield return ClickWhenReady("Node" + battleIndex);
            yield return null;
            Assert.AreEqual("Stamina", ShownSlots(), Where("mở Popup màn vẫn hiện Thể lực"));
            yield return ClickWhenReady(ChessSteps.PrepareButton);
            yield return null;
            Assert.IsFalse(FindAny("ResourceBar_PH_700x76").activeInHierarchy, Where("Đội hình chiếm cả màn: thanh tài nguyên ẩn"));
            yield return CloseFormation();

            _step = "B4 Gacha → Gem, quay → thanh ẩn cùng thanh dưới, về trang roll → hiện lại";
            yield return ClickWhenReady("NavTabGacha_PH_320x120");
            yield return null;
            Assert.AreEqual("Gem", ShownSlots(), Where("trang roll chỉ hiện Gem"));
            yield return ClickWhenReady("TenButton");
            yield return null;
            Assert.IsFalse(FindAny("NavBar_PH_1920x120").activeSelf, Where("đang lộ mà thanh dưới còn hiện"));
            Assert.IsFalse(FindAny("ResourceBar_PH_700x76").activeInHierarchy, Where("đang lộ mà thanh tài nguyên còn hiện"));
            Assert.IsFalse(FindAny("AlertBtn_PH_110x100").activeSelf, Where("đang lộ mà nút Thông báo còn hiện"));
            yield return null;
            // Điều kiện để ca LobbySceneTests (nút đè nút) bỏ qua nút Bỏ qua của Gacha: nó chỉ bật khi thanh dưới và nút Thông báo đang ẩn.
            if (FindAny("SkipButton").activeSelf)
                Assert.IsFalse(FindAny("NavBar_PH_1920x120").activeSelf || FindAny("AlertBtn_PH_110x100").activeSelf, Where("nút Bỏ qua bật mà thanh dưới hoặc nút Thông báo còn hiện"));
            typeof(GachaView).GetMethod("Dismiss", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(Object.FindFirstObjectByType<GachaView>(), null);
            yield return null;
            yield return null;
            Assert.AreEqual("Gem", ShownSlots(), Where("về trang roll thanh tài nguyên phải hiện lại"));

            _step = "B5 Quán → Nâng cấp chỉ Coin, Nhân viên không hiện";
            yield return ClickWhenReady("NavTabRestaurant_PH_320x120");
            yield return null;
            Assert.AreEqual("Stamina,Coin,Gem", ShownSlots(), Where("về Quán phải hiện lại 3 ô"));
            Assert.IsTrue(FindAny("LobbyHud").activeSelf, Where("về Quán phải bật lại LobbyHud"));
            OpenUpgradePage();
            yield return null;
            Assert.AreEqual("Coin", ShownSlots(), Where("trang Nâng cấp chỉ hiện Coin"));
            var coinText = FindAny("ResCoin_PH_175x76").transform.Find("ValueText").GetComponent<Text>();
            Assert.AreEqual($"{session.Wallet.Get(CurrencyType.Coin)}", coinText.text, Where("trang Nâng cấp ghi số Coin trong ví"));
            ServerCoin(session, 7);
            yield return null;
            Assert.AreEqual($"{session.Wallet.Get(CurrencyType.Coin)}", coinText.text, Where("số Coin cập nhật theo ví"));
            Assert.IsFalse(FindAny("LobbyHud").activeSelf, Where("mở trang của quán phải tắt LobbyHud"));
            yield return ClickWhenReady("NavTabRestaurant_PH_320x120");
            yield return null;
            Assert.IsTrue(FindAny("LobbyHud").activeSelf, Where("đóng trang phải bật lại LobbyHud"));

            _step = "B6 Menu → thanh tắt";
            yield return ClickWhenReady("NavTabMenu_PH_320x120");
            yield return null;
            Assert.AreEqual("", ShownSlots(), Where("Menu không hiện ô nào"));
            yield return ClickWhenReady("NavTabRestaurant_PH_320x120");
            yield return null;

            _step = "B7 Shop, nút + → Sắp có (avatar mở Hồ sơ)";
            var toast = FindAny("ComingSoonToast");
            foreach (var name in new[] { "HubRoundBtnShop_PH_110x110" })
            {
                toast.SetActive(false);
                yield return ClickWhenReady(name);
                Assert.IsTrue(toast.activeSelf, Where($"{name} phải hiện Sắp có"));
            }

            var plus = bar.GetComponentsInChildren<Button>(false).Where(b => b.name == "ResPlus_PH_44x44").ToArray();
            Assert.AreEqual(3, plus.Length, Where("Lobby có 3 nút + (Thể lực, Coin, Gem)"));
            foreach (var button in plus)
            {
                toast.SetActive(false);
                ClickDirect(button);
                Assert.IsTrue(toast.activeSelf, Where($"nút + trong {button.transform.parent.name} phải hiện Sắp có"));
            }

            _step = "B8 banner → ô Gacha";
            yield return ClickWhenReady("BannerGacha_PH_360x200");
            Assert.AreEqual(HubTab.Gacha, hub.State.Current, Where("banner phải mở ô Gacha"));
        }

        // Lăn chuột đi qua đúng đường của uGUI (raycast → thứ trên cùng → IScrollHandler): trên quán thì zoom, có trang Nhân viên mở che thì không.
        // Một nấc lăn như InputSystemUIInputModule chuẩn hoá: raw / scrollWheelDeltaPerTick × scrollDeltaPerTick (module trong scene, mặc định 6), không phải số thô.
        private void ScrollAtCenter(float ticks)
        {
            var module = UnityEngine.EventSystems.EventSystem.current.currentInputModule as UnityEngine.InputSystem.UI.InputSystemUIInputModule;
            Assert.IsNotNull(module, Where("scene phải dùng InputSystemUIInputModule"));
            var y = ticks * module.scrollDeltaPerTick;
            var es = UnityEngine.EventSystems.EventSystem.current;
            var data = new UnityEngine.EventSystems.PointerEventData(es) { position = new Vector2(Screen.width / 2f, Screen.height / 2f), scrollDelta = new Vector2(0f, y) };
            var hits = new List<UnityEngine.EventSystems.RaycastResult>();
            es.RaycastAll(data, hits);
            Assert.Greater(hits.Count, 0, Where("không có gì dưới con trỏ"));
            data.pointerCurrentRaycast = hits[0];
            UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, data, UnityEngine.EventSystems.ExecuteEvents.scrollHandler);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Lobby_MouseWheel_ZoomsRestaurant_ButNotUnderAnOpenPage()
        {
            _step = "Z1 Lobby, lăn trên quán";
            yield return BootToLobby();
            var camera = FindAny("WorldDrag").GetComponent<RestaurantCamera>();
            var size = camera.Camera.orthographicSize;
            ScrollAtCenter(1f);
            var oneTick = camera.Camera.orthographicSize;
            Assert.LessOrEqual(oneTick, size * 0.95f, Where("MỘT nấc lăn phải phóng to ít nhất ~5%"));
            Assert.GreaterOrEqual(oneTick, size * 0.80f, Where("MỘT nấc lăn không được quá mạnh (>20%)"));

            _step = "Z2 mở trang Nhiệm vụ, lăn";
            yield return ClickWhenReady("HubRoundBtnMissions_PH_110x110");
            yield return null;
            var zoomed = camera.Camera.orthographicSize;
            ScrollAtCenter(-1f);
            Assert.AreEqual(zoomed, camera.Camera.orthographicSize, 1e-6f, Where("trang đang mở thì lăn không zoom quán phía sau"));
        }

        // Hệ số mỗi nấc phải đi qua API của module (ConvertPointerEventScrollDeltaToTicks), không tự chia: scrollDeltaPerTick < 1 vẫn là một nấc.
        [UnityTest, Timeout(180000)]
        public IEnumerator Lobby_MouseWheel_OneTick_WithSmallScrollDeltaPerTick_StillOneTick()
        {
            _step = "Z3 scrollDeltaPerTick nhỏ";
            yield return BootToLobby();
            var module = UnityEngine.EventSystems.EventSystem.current.currentInputModule as UnityEngine.InputSystem.UI.InputSystemUIInputModule;
            var saved = module.scrollDeltaPerTick;
            var camera = FindAny("WorldDrag").GetComponent<RestaurantCamera>();
            try
            {
                module.scrollDeltaPerTick = 0.5f;
                var size = camera.Camera.orthographicSize;
                ScrollAtCenter(1f);
                Assert.AreEqual(size / 1.127f, camera.Camera.orthographicSize, size * 0.01f, Where("một nấc vẫn phóng ~12,7% dù scrollDeltaPerTick = 0,5"));
            }
            finally { module.scrollDeltaPerTick = saved; }
        }

        // Bố cục Xây dựng: Lobby không còn thanh quán/menu Quản lý; Xây dựng ẩn HUD và thanh dưới, hiện lưới + hàng nút dưới; Xong trả lại; Reset không để lại gì.
        [UnityTest, Timeout(180000)]
        public IEnumerator Hub_BuildMode_HidesHudAndNav_ShowsRowAndGrid_ExitRestores()
        {
            _step = "K1 Boot, Lobby: ba nút phải, không còn thanh/menu";
            yield return BootToLobby();
            foreach (var gone in new[] { "RestaurantBar_PH_180x320", "RestaurantBarToggle_PH_60x160", "ManageButton_PH_130x130", "ManageMenu_PH_430x290" })
                Assert.IsNull(GameObject.Find(gone), Where(gone + " phải không còn"));
            foreach (var name in new[] { "MenuButton", "HudEyeToggleBtn_PH_90x90" })
                Assert.IsTrue(FindAny(name).activeInHierarchy, Where(name + " phải hiện ở Lobby"));
            Assert.IsFalse(FindAny("BuildRow_PH_660x110").activeSelf, Where("hàng nút Xây dựng ẩn ở Lobby"));
            Assert.IsFalse(FindAny("BuildGrid_PH_*").activeSelf, Where("lưới ẩn ở Lobby"));

            _step = "K1b Menu: nút mở/đóng, bấm ngoài chỉ đóng";
            Assert.IsFalse(FindAny("MenuList_PH_300x420").activeSelf, Where("danh sách Menu đóng lúc đầu"));
            yield return ClickWhenReady("MenuButton");
            Assert.IsTrue(FindAny("MenuList_PH_300x420").activeSelf, Where("bấm Menu phải mở danh sách"));
            yield return ClickWhenReady("MenuButton");
            Assert.IsFalse(FindAny("MenuList_PH_300x420").activeSelf, Where("bấm Menu lần nữa phải đóng"));
            yield return ClickWhenReady("MenuButton");
            var centerBefore = Object.FindFirstObjectByType<RestaurantCamera>().Center;
            // Chạm giữa màn: raycast thật phải rơi vào MenuBlocker (không vào lớp kéo camera), rồi gửi cú bấm vào đúng nó.
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = new Vector2(Screen.width * 0.4f, Screen.height * 0.5f) }, hits);
            Assert.IsNotEmpty(hits, Where("không raycast trúng gì"));
            Assert.AreEqual("MenuBlocker", hits[0].gameObject.name, Where("lớp trên cùng giữa màn phải là MenuBlocker"));
            ExecuteEvents.Execute(hits[0].gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
            yield return null;
            Assert.IsFalse(FindAny("MenuList_PH_300x420").activeSelf, Where("bấm ngoài phải đóng"));
            Assert.IsFalse(FindAny("BuildRow_PH_660x110").activeSelf, Where("bấm ngoài không vào Build"));
            Assert.AreEqual(centerBefore, Object.FindFirstObjectByType<RestaurantCamera>().Center, Where("bấm ngoài không dời camera"));

            _step = "K2 Xây dựng → HUD + thanh dưới ẩn, lưới + hàng dưới hiện";
            yield return OpenMenuItem("BuildButton");
            yield return null;
            Assert.IsTrue(FindAny("BuildRow_PH_660x110").activeSelf, Where("hàng nút dưới phải hiện"));
            Assert.IsTrue(FindAny("BuildGrid_PH_*").activeSelf, Where("lưới ô phải hiện"));
            Assert.AreEqual(0f, FindAny("LobbyHud").GetComponent<CanvasGroup>().alpha, Where("HUD Lobby phải ẩn"));
            Assert.AreEqual(0f, FindAny("NavBar_PH_1920x120").GetComponent<CanvasGroup>().alpha, Where("thanh dưới phải ẩn"));
            foreach (var name in new[] { "FurnitureShopButton", "FurnitureStorageButton", "PlaceDoneButton" })
                Assert.IsTrue(FindAny(name).activeInHierarchy, Where(name + " phải hiện trong hàng dưới"));

            _step = "K3 Xong → trả HUD và thanh dưới";
            yield return ClickWhenReady("PlaceDoneButton");
            yield return null;
            Assert.IsFalse(FindAny("BuildRow_PH_660x110").activeSelf, Where("thoát: hàng dưới ẩn"));
            Assert.IsFalse(FindAny("BuildGrid_PH_*").activeSelf, Where("thoát: lưới ẩn"));
            Assert.AreEqual(1f, FindAny("LobbyHud").GetComponent<CanvasGroup>().alpha, Where("thoát: HUD về"));
            Assert.AreEqual(1f, FindAny("NavBar_PH_1920x120").GetComponent<CanvasGroup>().alpha, Where("thoát: thanh dưới về"));

            _step = "K4 Menu → Reset → Xoá hết → Lobby sạch";
            yield return ClickWhenReady("NavTabMenu_PH_320x120");
            yield return ClickWhenReady("MenuResetBtn_PH_700x100");
            var oldHub = Object.FindFirstObjectByType<HubNav>();
            yield return ClickWhenReady("ResetYesBtn_PH_340x110");
            yield return WaitForNewHub(oldHub);
            yield return null;
            Assert.IsFalse(FindAny("BuildRow_PH_660x110").activeSelf, Where("sau Reset hàng dưới ẩn"));
            Assert.IsTrue(FindAny("MenuButton").activeInHierarchy, Where("sau Reset nút Menu vẫn ở Lobby"));
        }

        // Nội thất (spec Nội thất mục 6): Xây dựng → Cửa hàng → Mua và đặt → Xong; điểm Trang trí làm chất lượng đổi. Coin cộng qua Wallet của session
        // (DevOverlay không có trong PlayMode, L-024).
        [UnityTest, Timeout(180000)]
        public IEnumerator Furniture_BuyPlaceDone_RaisesDecorPoints()
        {
            _step = "F1 Boot, Coin qua Wallet";
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var service = ServiceLocator.Get<RestaurantService>();
            ServerCoin(Object.FindFirstObjectByType<GameBootstrap>().Session, 100000);
            Assert.AreEqual(0.0, service.Quality.Score(QualityCategory.Decor), 0.001, Where("chưa đặt món nào thì điểm Trang trí là 0"));

            _step = "F2 Xây dựng → Cửa hàng";
            yield return EnterBuildMode();
            Assert.IsTrue(FindAny("BuildRow_PH_660x110").activeSelf, Where("bấm Xây dựng phải hiện hàng nút dưới"));
            yield return ClickWhenReady("FurnitureShopButton");
            Assert.IsTrue(FindAny("FurnitureShopRoot").activeSelf, Where("Cửa hàng phải mở"));

            _step = "F3 Mua và đặt → chế độ đặt";
            ClickDirect(FindAny("FurnitureShopRoot").transform.Find("Box/FurnitureCard0/SecondaryButton").GetComponent<Button>());
            yield return null;
            Assert.IsFalse(FindAny("FurnitureShopRoot").activeSelf, Where("Mua và đặt phải đóng Cửa hàng"));
            Assert.IsTrue(FindAny("PlaceControls_PH").activeSelf, Where("phải vào chế độ đặt, hiện ba nút nổi"));
            Assert.IsTrue(FindAny("BuildRow_PH_660x110").activeSelf, Where("chế độ đặt hiện hàng nút dưới"));
            Assert.IsTrue(FindAny("PlaceInfoPanel_PH_380x240").activeSelf, Where("thanh Trang trí thay InfoBar"));
            Assert.IsFalse(FindAny("InfoBar").activeSelf, Where("InfoBar ẩn khi đặt"));

            _step = "F4 Xong → điểm Trang trí > 0, HUD về";
            yield return ClickWhenReady("PlaceDoneButton");
            yield return null;
            Assert.IsFalse(FindAny("PlaceControls_PH").activeSelf, Where("Xong phải thoát chế độ đặt"));
            Assert.IsFalse(FindAny("BuildRow_PH_660x110").activeSelf, Where("thoát chế độ đặt: hàng nút dưới ẩn"));
            Assert.IsTrue(FindAny("InfoBar").activeSelf);
            Assert.Greater(service.Quality.Score(QualityCategory.Decor), 0.0, Where("món trang trí đã đặt phải cộng điểm Trang trí"));
            Assert.AreEqual(1, service.Furniture.Layout().FindAll(p => !p.Def.IsFunctional).Count, Where("một món trang trí trên sàn"));
        }

        // Tắt mở scene giữ bố cục (và file save giữ nội thất); Reset Save Data xoá sạch nội thất (D-005).
        [UnityTest, Timeout(180000)]
        public IEnumerator Furniture_ReloadKeepsPlacement_AndResetClearsIt()
        {
            _step = "G1 Boot, mua và đặt qua service";
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            ServerCoin(session, 100000);
            var coinBefore = ((LocalGameServer)ServiceLocator.Get<IGameServer>()).State.Coin;
            var furniture = ServiceLocator.Get<RestaurantService>().Furniture;
            var def = FurnitureViewText.DecorItems(furniture.Catalog)[0];
            var buy = furniture.BuyAsync(def.Id, place: true);
            yield return new WaitUntil(() => buy.IsCompleted);
            Assert.AreEqual(FurnitureStatus.Success, buy.Result.Status, Where("mua và đặt"));
            Assert.AreEqual(coinBefore - def.CoinCost, ((LocalGameServer)ServiceLocator.Get<IGameServer>()).State.Coin, Where("server trừ đúng giá"));
            var placed = furniture.Layout().Find(p => p.Def.Id == def.Id);

            _step = "G2 nạp lại Restaurant";
            var oldHub = Object.FindFirstObjectByType<HubNav>();
            SceneManager.LoadScene("Restaurant");
            yield return WaitForNewHub(oldHub);
            yield return null;
            furniture = ServiceLocator.Get<RestaurantService>().Furniture;
            var again = furniture.Layout().Find(p => p.Def.Id == def.Id);
            Assert.AreEqual((placed.Col, placed.Row, placed.Rotation), (again.Col, again.Row, again.Rotation), Where("nạp lại scene: món vẫn ở ô cũ"));
            Assert.AreEqual(1, new SaveService(_savePath).Load().Furniture.Placed.FindAll(p => p.DefId == def.Id).Count, Where("file save giữ vị trí món"));
            Assert.IsNotNull(FindAny($"{def.Id}_0_PH_100x100"), Where("món hiện trên sàn sau khi nạp lại"));

            _step = "G3 Menu → Reset → Xoá hết → nội thất mất";
            yield return ClickWhenReady("NavTabMenu_PH_320x120");
            yield return ClickWhenReady("MenuResetBtn_PH_700x100");
            oldHub = Object.FindFirstObjectByType<HubNav>();
            yield return ClickWhenReady("ResetYesBtn_PH_340x110");
            yield return WaitForNewHub(oldHub);
            yield return null;
            Assert.AreEqual(0, session.Save.Furniture.Owned.Count, Where("Reset phải xoá nội thất đã mua"));
            Assert.AreEqual(0, session.Save.Furniture.Placed.Count, Where("Reset phải xoá vị trí"));
            Assert.AreEqual(0, new SaveService(_savePath).Load().Furniture.Owned.Count, Where("file save sau Reset không còn nội thất"));
        }

        // Mô phỏng module nhập như PointerInputModule (L-036): raycast thật tại điểm nhấn, pointerDown lên đối tượng trúng, khi kéo mà đối tượng nhấn
        // không phải đối tượng kéo thì pointerUp và huỷ click, rồi thả. `under` là thứ người chơi định chạm: raycast không trúng nó nghĩa là nó bị che.
        private static IEnumerator Swipe(Vector2 from, Vector2 delta, Transform under)
        {
            var es = EventSystem.current;
            var e = new PointerEventData(es) { button = PointerEventData.InputButton.Left, position = from, pressPosition = from };
            var hits = new List<RaycastResult>();
            // Canvas dựng mesh ở khung sau khi scene nạp: đợi tối đa 60 khung cho tới khi raycast trúng.
            for (var wait = 0; wait < 60; wait++)
            {
                es.RaycastAll(e, hits);
                if (hits.Count > 0) break;
                yield return null;
            }

            Assert.IsNotEmpty(hits, $"swipe starts on nothing at {from} (screen {Screen.width}x{Screen.height})");
            var over = hits[0].gameObject;
            Assert.IsTrue(over.transform.IsChildOf(under), $"swipe at {from} (screen {Screen.width}x{Screen.height}) lands on {over.name}, not {under.name}: covered");
            e.pointerCurrentRaycast = e.pointerPressRaycast = hits[0];
            e.rawPointerPress = over;
            e.pointerPress = ExecuteEvents.ExecuteHierarchy(over, e, ExecuteEvents.pointerDownHandler) ?? ExecuteEvents.GetEventHandler<IPointerClickHandler>(over);
            e.eligibleForClick = true;
            e.pointerDrag = ExecuteEvents.GetEventHandler<IDragHandler>(over);
            Assert.IsNotNull(e.pointerDrag, $"{over.name} has no drag handler up its parents");
            ExecuteEvents.Execute(e.pointerDrag, e, ExecuteEvents.initializePotentialDrag);
            ExecuteEvents.Execute(e.pointerDrag, e, ExecuteEvents.beginDragHandler);
            e.dragging = true;
            const int steps = 10;
            for (var i = 1; i <= steps; i++)
            {
                var next = from + delta * (i / (float)steps);
                e.delta = next - e.position;
                e.position = next;
                if (e.pointerPress != e.pointerDrag)
                {
                    if (e.pointerPress != null) ExecuteEvents.Execute(e.pointerPress, e, ExecuteEvents.pointerUpHandler);
                    e.eligibleForClick = false;
                    e.pointerPress = null;
                    e.rawPointerPress = null;
                }

                ExecuteEvents.Execute(e.pointerDrag, e, ExecuteEvents.dragHandler);
                yield return null;
            }

            if (e.pointerPress != null) ExecuteEvents.Execute(e.pointerPress, e, ExecuteEvents.pointerUpHandler);
            if (e.eligibleForClick && e.pointerPress != null && e.pointerPress == ExecuteEvents.GetEventHandler<IPointerClickHandler>(over))
                ExecuteEvents.Execute(e.pointerPress, e, ExecuteEvents.pointerClickHandler);
            ExecuteEvents.Execute(e.pointerDrag, e, ExecuteEvents.endDragHandler);
        }

        // Spec UI hub B 5.2, Review Focus 1: vuốt dời quán và kẹp ở mép.
        [UnityTest, Timeout(180000)]
        public IEnumerator Hub_WorldDrag_PansAndClamps()
        {
            _step = "D1 Boot, Lobby, kéo 300 px sang trái";
            yield return BootToLobby();
            var restaurant = ServiceLocator.Get<RestaurantService>();
            var drag = FindAny("WorldDrag");
            var worldCamera = drag.GetComponent<RestaurantCamera>();
            var limit = restaurant.Config.PanLimit;
            Assert.AreEqual(worldCamera.HomePoint.x, worldCamera.Center.x, 0.01f, Where("mở Lobby camera phải ở giữa"));
            var centre = new Vector2(Screen.width / 2f, Screen.height / 2f);
            yield return Swipe(centre, new Vector2(-300f, 0f), drag.transform);
            yield return null;
            Assert.Greater(worldCamera.Center.x, worldCamera.HomePoint.x + 0.01f, Where("vuốt sang trái mà camera không dời sang phải"));

            _step = "D2 kéo 5000 px: dừng ở mép";
            yield return Swipe(centre, new Vector2(-5000f, 0f), drag.transform);
            yield return null;
            Assert.AreEqual(worldCamera.HomePoint.x + limit, worldCamera.Center.x, 0.01f, Where("kéo quá mép phải dừng ở mép"));
            yield return Swipe(centre, new Vector2(5000f, 5000f), drag.transform);
            yield return null;
            Assert.AreEqual(worldCamera.HomePoint.x - limit, worldCamera.Center.x, 0.01f, Where("kéo quá mép trái"));
            Assert.AreEqual(worldCamera.HomePoint.y - limit, worldCamera.Center.y, 0.01f, Where("vuốt lên quá mép thì dừng ở mép dưới"));
            worldCamera.FocusOn(worldCamera.HomePoint);
            yield return null;

        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Hub_GachaPull_HidesBar_UntilBackOnRollPage()
        {
            _step = "H1 Boot, Gacha";
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            ServerGem(session, 5000);
            yield return ClickWhenReady("NavTabGacha_PH_320x120");
            Assert.IsTrue(FindAny("NavBar_PH_1920x120").activeSelf, Where("Shop hiện thanh dưới ở trang roll"));

            _step = "H2 Quay 10 → thanh ẩn";
            yield return ClickWhenReady("TenButton");
            yield return null;
            Assert.IsFalse(FindAny("NavBar_PH_1920x120").activeSelf, Where("đang lộ nhân vật mà thanh còn hiện"));

            _step = "H3 về trang roll → thanh hiện lại";
            // Đường tới đây (cutscene, chạm từng thẻ, trang tổng) cần chuột thật; gọi thẳng hàm Thôi của GachaView, nơi trả lượt quay.
            typeof(GachaView).GetMethod("Dismiss", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(Object.FindFirstObjectByType<GachaView>(), null);
            yield return null;
            Assert.IsTrue(FindAny("NavBar_PH_1920x120").activeSelf, Where("về trang roll: thanh dưới phải hiện lại"));
        }

        // Reset lỗi trong Menu (ResetFailed): file save bị khoá nên xoá thất bại. Hộp đóng, dòng trạng thái báo lỗi và không hứa
        // "dữ liệu giữ nguyên"; Menu còn mở; thử lại sau khi nhả khoá thì reset được.
        [UnityTest, Timeout(180000)]
        public IEnumerator Hub_Menu_ResetFails_ShowsError_KeepsMenu_RetryWorks()
        {
            _step = "F1 Boot, +Gem";
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var startGems = session.Wallet.Get(CurrencyType.Gem);
            ServerGem(session, 1000);
            Assert.IsTrue(session.Persist(), Where("ghi save tạm"));
            var played = session.Wallet.Get(CurrencyType.Gem);

            _step = "F2 Menu → Reset → Xoá hết khi file bị khoá";
            yield return ClickWhenReady("NavTabMenu_PH_320x120");
            yield return ClickWhenReady("MenuResetBtn_PH_700x100");
            var locked = new FileStream(_savePath, FileMode.Open, FileAccess.Read, FileShare.None); // File.Delete sẽ ném IOException
            try
            {
                LogAssert.Expect(LogType.Error, new Regex("Reset failed"));
                LogAssert.Expect(LogType.Error, new Regex("Save failed"));
                LogAssert.Expect(LogType.Error, new Regex("MenuView: Reset Save Data FAILED"));
                yield return ClickWhenReady("ResetYesBtn_PH_340x110");
                Assert.AreNotEqual(played, startGems, Where("setup"));
                Assert.AreEqual(startGems, session.Wallet.Get(CurrencyType.Gem), Where("server đã xoá thì bộ nhớ không được giữ dữ liệu cũ (D-005 luật 5)"));
                yield return WaitPopupHidden();
                Assert.AreEqual(0, UiDriver.FindButtons("ResetYesBtn_PH_340x110").Count, Where("reset thất bại thì hộp xác nhận phải đóng"));
                Assert.AreEqual(1, UiDriver.FindButtons("MenuResetBtn_PH_700x100").Count, Where("reset thất bại thì Menu phải còn mở"));
                var status = GameObject.Find("MenuStatus").GetComponent<Text>().text;
                Assert.AreEqual(MenuViewText.ResetFailed(), status, Where("dòng trạng thái phải báo Reset chưa xong"));
                StringAssert.DoesNotContain("giữ nguyên", status, Where("câu lỗi không được hứa dữ liệu giữ nguyên"));
            }
            finally
            {
                locked.Dispose();
            }

            _step = "F3 thử lại sau khi nhả khoá";
            yield return ClickWhenReady("MenuResetBtn_PH_700x100");
            var oldHub = Object.FindFirstObjectByType<HubNav>();
            yield return ClickWhenReady("ResetYesBtn_PH_340x110");
            yield return WaitForNewHub(oldHub);
            Assert.AreEqual(startGems, session.Wallet.Get(CurrencyType.Gem), Where("thử lại phải reset được"));
        }

        // Ảnh cho lần dừng playtest đợt B: mọi panel và trang con ở tiếng Việt rồi tiếng Anh, ra D:/bdp_BunDauPeo/shots/hubb-<màn>[-en].png
        // (tên hubb- để không ghi đè ảnh hub- của đợt A).
        // Đi cả đường đóng trang bằng ô khác (Lịch sử quay), nên cũng là smoke test của IHubPage.
        // Ảnh đợt C (hubc-) cùng thư mục: prefix "hubc".
        private IEnumerator Shot(string screen, string suffix, string prefix = "hubb")
        {
            yield return null;
            yield return null;
            var path = ScreenCapture1080.Capture($"{prefix}-{screen}{suffix}.png");
            Assert.IsFalse(path.StartsWith("ERROR", StringComparison.Ordinal), Where(path));
        }

        private IEnumerator ShootAllPages(string suffix)
        {
            var combat = ServiceLocator.Get<CombatService>();
            _step = "S Lobby" + suffix;
            yield return Shot("lobby", suffix);

            var drag = FindAny("WorldDrag");
            var worldCamera = drag.GetComponent<RestaurantCamera>();
            var centre = new Vector2(Screen.width / 2f, Screen.height / 2f);
            yield return Swipe(centre, new Vector2(-Screen.width * 0.3f, -Screen.height * 0.2f), drag.transform);
            yield return Shot("lobby-dragged", suffix);
            worldCamera.FocusOn(worldCamera.HomePoint);

            yield return OpenMenuItem("BuildButton");
            yield return Shot("build-mode", suffix);
            yield return ClickWhenReady("PlaceDoneButton");
            yield return ClickWhenReady("NavTabCharacters_PH_320x120");
            yield return Shot("characters", suffix);
            yield return ClickWhenReady("NavTabStages_PH_320x120");
            yield return Shot("modes", suffix);
            yield return Shot("mode-select", suffix, "hubc");
            yield return ClickWhenReady("ModeMain_PH_820x560");
            yield return Shot("stages", suffix);
            yield return Shot("stage-map-back", suffix, "hubc");

            var stages = combat.Config.Stages.Items;
            var battleIndex = stages.Select((st, i) => (st, i)).First(x => x.st.Kind == StageKind.Battle).i;
            for (var i = 0; i < battleIndex; i++)
            {
                yield return ClickWhenReady("Node" + i);
                if (i == 0) yield return Shot("story", suffix);
                yield return ClickWhenReady("ContinueButton");
            }

            yield return ClickWhenReady("Node" + battleIndex);
            yield return Shot("stage-info", suffix);
            yield return ClickWhenReady(ChessSteps.PrepareButton);
            yield return Shot("team", suffix);
            yield return CloseFormation();

            _step = "S Gacha" + suffix;
            yield return ClickWhenReady("NavTabGacha_PH_320x120");
            yield return Shot("gacha", suffix);
            yield return ClickWhenReady("HistoryButton");
            yield return Shot("gacha-history", suffix);
            // Lịch sử quay là hộp vẽ trên thanh: đóng bằng nút Đóng của hộp rồi mới bấm được thanh.
            yield return ClickWhenReady("CloseButton");

            _step = "S Quán" + suffix;
            yield return ClickWhenReady("NavTabRestaurant_PH_320x120");
            yield return OpenMenuItem("CastButton");
            yield return Shot("cast", suffix);
            yield return ClickWhenReady("CastCancelButton");
            OpenUpgradePage();
            yield return Shot("upgrade", suffix);
            yield return ClickWhenReady("NavTabRestaurant_PH_320x120");

            _step = "S Menu" + suffix;
            yield return ClickWhenReady("NavTabMenu_PH_320x120");
            yield return Shot("menu", suffix);
            yield return Shot("menu", suffix, "online1");
            yield return ClickWhenReady("MenuResetBtn_PH_700x100");
            yield return Shot("reset", suffix);
            yield return ClickWhenReady("ResetNoBtn_PH_340x110");
            yield return ClickWhenReady("MenuDeleteAccountBtn_PH_700x100");
            yield return Shot("delete-account", suffix, "online1");
            yield return ClickWhenReady("DeleteNoBtn_PH_340x110");
            yield return ClickWhenReady("NavTabRestaurant_PH_320x120");

            yield return ShootProfile(suffix);
            yield return ShootNotify(suffix);
            yield return ShootOnline3(suffix);
        }

        // Ảnh đợt 3 (online3-): Nhiệm vụ (Ngày, Tân thủ có dòng Nhận/Đã nhận/khoá), hộp thể lực, Hộp thư, ba hộp tài khoản, Hồ sơ có dòng Tài khoản.
        private IEnumerator ShootOnline3(string suffix)
        {
            _step = "S Nhiệm vụ" + suffix;
            yield return ClickWhenReady("HubRoundBtnMissions_PH_110x110");
            yield return Shot("missions-daily", suffix, "online3");
            var tabs = UiDriver.FindButtons("MissionTab_PH_300x80").OrderBy(b => b.transform.GetSiblingIndex()).ToList();
            Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click(tabs[1]).Status, Where("tab Tân thủ"));
            yield return null;
            // Đặt tên ở ShootProfile nên new_name nhận được: nhận một dòng để ảnh có cả Nhận (dòng khác), Đã nhận và Đi tới.
            var rows = Object.FindObjectsByType<MissionRowView>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var claim = rows.FirstOrDefault(r => r.State == MissionButtonState.Claim);
            if (claim != null)
            {
                Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click(claim.Button).Status, Where("nhận một dòng"));
                yield return new WaitForSecondsRealtime(0.8f);
            }

            yield return Shot("missions-newbie", suffix, "online3");
            var confirm = FindAny("StaminaCapConfirm").GetComponent<StaminaCapConfirm>();
            _ = confirm.AskAsync(950, 49, 999, 51);
            yield return Shot("stamina-cap", suffix, "online3");
            confirm.Cancel();
            yield return ClickWhenReady("CloseButton");

            _step = "S Hộp thư" + suffix;
            yield return ClickWhenReady("HubRoundBtnMail_PH_110x110");
            yield return Shot("mail", suffix, "online3");
            yield return ClickWhenReady("CloseButton");

            _step = "S Hộp tài khoản" + suffix;
            yield return ClickWhenReady("Avatar_PH_140x140");
            yield return Shot("profile-account", suffix, "online3");
            yield return ClickWhenReady("ProfileLinkBtn_PH_460x80");
            yield return Shot("account-choose", suffix, "online3");
            yield return ClickWhenReady("AccountUserPassBtn_PH_700x90");
            GameObject.Find("CredentialUser_PH_700x80").GetComponent<InputField>().text = "ab";
            yield return ClickWhenReady("CredentialActionBtn_PH_380x90");
            yield return Shot("account-credential", suffix, "online3");
            yield return ClickWhenReady("CredentialCancelBtn_PH_300x90");
            // Hộp chuyển tài khoản chỉ hiện khi Google báo Conflict (Editor không có Google): mở thẳng để chụp bố cục.
            AccountBoxes.ShowLink(AccountBoxes.NewFlow(() => {}, 
    ServiceLocator.Get<IAccountService>(), ServiceLocator.Get<AccountSwitcher>(), ServiceLocator.Get<LocalProgress>()));
            var view = (AccountBoxesView)typeof(AccountBoxes).GetField("_view", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
            typeof(AccountBoxes).GetMethod("Show", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { view.Conflict });
            yield return Shot("account-conflict", suffix, "online3");
            AccountBoxes.Hide();
            yield return ClickWhenReady("CloseButton");
        }

        // Ảnh đợt C: Hồ sơ có tên và avatar, rồi Lobby với avatar đã đổi. Chạy trên save tạm.
        private IEnumerator ShootProfile(string suffix)
        {
            _step = "S Hồ sơ" + suffix;
            var profile = ServiceLocator.Get<PlayerProfile>();
            var owned = Object.FindFirstObjectByType<GameBootstrap>().Session.Roster.GetOwned();
            Assert.GreaterOrEqual(owned.Count, 3, Where("save thử cần ít nhất 3 nhân vật"));
            Assert.IsTrue(profile.SetName("Bé Peo"), Where("đặt tên"));
            Assert.IsTrue(profile.SetAvatar(owned[2].Id), Where("đặt avatar"));
            yield return ClickWhenReady("Avatar_PH_140x140");
            yield return Shot("profile", suffix, "hubc");
            yield return Shot("profile", suffix, "online1");
            yield return ClickWhenReady("CloseButton");
            yield return Shot("lobby-avatar", suffix, "hubc");
        }

        // Ảnh: hộp Alerts có thưởng (game mới) rồi trống sau khi nhận hết.
        private IEnumerator ShootNotify(string suffix)
        {
            const string notify = "AlertBtn_PH_110x100";
            _step = "S Thông báo có thưởng" + suffix;
            var missions = ServiceLocator.Get<BunDauPeo.Missions.MissionService>();
            yield return new WaitForSecondsRealtime(0.7f);
            yield return ClickWhenReady(notify);
            // Lượt tiếng Anh thừa hưởng save đã nhận hết ở lượt tiếng Việt: chỉ chụp ảnh "có thưởng" khi còn thưởng.
            if (UiDriver.FindButtons("NotifyRow_PH_600x100").Count > 0) yield return Shot("notify-full", suffix, "hubc");
            yield return ClickWhenReady("NotifyDim");

            _step = "S Thông báo trống" + suffix;
            foreach (var tab in new[] { BunDauPeo.Missions.MissionService.TabDaily, BunDauPeo.Missions.MissionService.TabNewbie })
            {
                if (missions.ClaimableCount(tab) == 0) continue;
                var claim = missions.ClaimAllAsync(tab);
                while (!claim.IsCompleted) yield return null;
            }

            yield return new WaitForSecondsRealtime(0.7f);
            yield return ClickWhenReady(notify);
            yield return Shot("notify-empty", suffix, "hubc");
            yield return ClickWhenReady("NotifyDim");
        }

        // Game mới chưa có nhân viên nên Lobby trống người: thêm người từ catalog, xếp đủ ba vai, rồi chờ (tối đa 45 giây) tới khi có khách đang ăn
        // để ảnh thấy người đi, đĩa món và bóng trạng thái. Chạy trên save tạm của fixture, không đụng save thật.
        private IEnumerator SeedRestaurantForShots(GameBootstrap bootstrap)
        {
            var catalog = (CharacterCatalog)typeof(GameBootstrap).GetField("_catalog", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(bootstrap);
            var roster = bootstrap.Session.Roster;
            foreach (var character in catalog.Items)
                if (roster.GetOwned().Count < 6) roster.Add(character.Id);

            var restaurant = ServiceLocator.Get<RestaurantService>();
            var owned = roster.GetOwned();
            roster.SetCast(owned.Select(c => c.Id));

            var deadline = Time.realtimeSinceStartup + 45f;
            while (Time.realtimeSinceStartup < deadline && !restaurant.Simulation.Customers.Any(c => c.State == CustomerState.Eating)) yield return null;
        }

        [Ignore("8be3186 HUD Quán mới phạm luật bố cục: ở 640x480 BannerGacha_PH_360x200 che điểm kéo quán giữa màn. Chờ user chỉnh bố cục trong scene (user chốt 2026-12-23).")]
        [UnityTest, Timeout(360000)]
        public IEnumerator Hub_Screenshots_VietnameseAndEnglish()
        {
            _step = "S0 Boot → Tiêu đề (Việt, English)";
            SceneManager.LoadScene("Boot");
            yield return WaitForScene(TitleView.TitleScene);
            var bootstrap = Object.FindFirstObjectByType<GameBootstrap>();
            // Chưa có session trước khi chạm (ngôn ngữ Tiêu đề lấy từ bản đệm): đổi thẳng ngôn ngữ đang hiện.
            foreach (var (language, titleSuffix) in new[] { (Language.Vi, ""), (Language.En, "-en") })
            {
                GameLanguage.Current = language;
                yield return ReloadTitle();
                yield return Shot("title", titleSuffix, "hubc");
            }

            _step = "S0b Tiêu đề Đang kết nối… và hộp Không kết nối được";
            foreach (var (language, suffix) in new[] { (Language.Vi, ""), (Language.En, "-en") })
            {
                GameLanguage.Current = language;
                yield return ReloadTitle();
                _server.LoadGate = new System.Threading.Tasks.TaskCompletionSource<bool>();
                yield return TitleDriver.TapToEnter(ButtonTimeout);
                yield return Shot("title-connecting", suffix, "online1");
                _server.FailNext(OnlineStatus.NetworkError);
                _server.LoadGate.SetResult(true);
                _server.LoadGate = null;
                yield return WaitForButtonStep(OnlineRetry);
                yield return Shot("connect-failed", suffix, "online1");
                OnlineOverlay.Hide();

                // Bản đợt cũ: server từ chối Bootstrap (ClientTooOld), hộp Cần cập nhật không có nút (spec con 7.2).
                _server.ProtocolVersion = 1;
                // Lần chạm trước đã qua bước Bootstrap: bỏ trạng thái đó để Bootstrap chạy lại và bị từ chối.
                ServiceLocator.Get<IGameStarter>().Shutdown();
                yield return ReloadTitle();
                yield return TitleDriver.TapToEnter(ButtonTimeout);
                var tooOldDeadline = Time.realtimeSinceStartup + SceneTimeout;
                while (!OnlineOverlay.IsShown && Time.realtimeSinceStartup < tooOldDeadline) yield return null;
                Assert.IsTrue(OnlineOverlay.IsShown, Where("hộp Cần cập nhật không hiện"));
                yield return Shot("too-old", suffix, "online2");
                _server.ProtocolVersion = ServerProtocol.Version;
                OnlineOverlay.Hide();
            }

            _step = "S0 vào Lobby (Việt)";
            GameLanguage.Current = Language.Vi;
            yield return ReloadTitle();
            yield return TitleDriver.TapToEnter(ButtonTimeout);
            yield return WaitForScene("Restaurant");
            var session = bootstrap.Session;
            // L-064: lượt khách tới có thể bốc popup sự kiện ngẫu nhiên trong 45 giây chờ khách ăn; tắt trước khi chờ.
            ServiceLocator.Get<RestaurantService>().Simulation.ArrivalHook = null;
            yield return SeedRestaurantForShots(bootstrap);
            Assert.IsTrue(session.SetLanguage(Language.Vi), Where("SetLanguage(Vi)"));
            var oldHub = Object.FindFirstObjectByType<HubNav>();
            SceneManager.LoadScene("Restaurant");
            yield return WaitForNewHub(oldHub);
            yield return null;
            yield return ShotWaitOverlay("");
            yield return ShootAllPages("");

            _step = "S0 đổi English";
            Assert.IsTrue(session.SetLanguage(Language.En), Where("SetLanguage(En)"));
            oldHub = Object.FindFirstObjectByType<HubNav>();
            SceneManager.LoadScene("Restaurant");
            yield return WaitForNewHub(oldHub);
            yield return null;
            yield return ShotWaitOverlay("-en");
            yield return ShootAllPages("-en");
        }

        // Màn chờ sau 0,5 giây (spec con 7.1): giữ một lệnh server bằng DelayNext, chụp khi ô xoay đã hiện, rồi thả lệnh.
        private IEnumerator ShotWaitOverlay(string suffix)
        {
            _step = "S Màn chờ" + suffix;
            var open = new System.Threading.Tasks.TaskCompletionSource<bool>();
            _server.DelayNext(open);
            var run = ServiceLocator.Get<CommandGate>().RunAsync(id => _server.DevAddGemAsync(id, 1));
            yield return new WaitForSecondsRealtime(WaitOverlay.ShowAfterSeconds + 0.3f);
            Assert.IsTrue(WaitOverlay.IsSpinnerShown, Where("màn chờ chưa hiện sau 0,5 giây"));
            yield return Shot("wait", suffix, "online2");
            open.SetResult(true);
            var deadline = Time.realtimeSinceStartup + SceneTimeout;
            while (!run.IsCompleted && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(run.IsCompleted, Where("lệnh giữ không xong"));
            yield return null;
        }

#if UNITY_EDITOR
        // --- Panel DEV (DevOverlay): chỉ tự dựng lúc Play khởi động khi chưa có service (L-024), nên test dựng tay sau khi Boot xong.

        private IEnumerator BootWithDevOverlay()
        {
            yield return BootToLobby();
            DevOverlay.Build();
            Assert.IsNotNull(GameObject.Find("DevOverlay"), Where("DevOverlay không dựng được"));
        }

        // Panel DEV mở từ Menu → DEV (nút "Cài đặt" ở góc đã bỏ).
        private IEnumerator OpenDevPanel()
        {
            yield return ClickWhenReady("NavTabMenu_PH_320x120");
            yield return ClickWhenReady("MenuDevBtn_PH_700x100");
        }

        // Mọi nút trong panel Cài đặt (kể cả nút của hộp xác nhận đang tắt) không đè nhau (L-027): thêm nút DEV mới sai chỗ thì đỏ.
        private void AssertDevPanelButtonsDoNotOverlap()
        {
            var buttons = GameObject.Find("DevOverlay").transform.Find("SettingsPanel").GetComponentsInChildren<Button>(true);
            Assert.Greater(buttons.Length, 0, Where("panel Cài đặt không có nút nào"));
            for (var i = 0; i < buttons.Length; i++)
                for (var j = i + 1; j < buttons.Length; j++)
                    Assert.IsFalse(ScreenRect(buttons[i]).Overlaps(ScreenRect(buttons[j])),
                        Where($"nút DEV '{buttons[i].name}' {ScreenRect(buttons[i])} đè '{buttons[j].name}' {ScreenRect(buttons[j])}"));
        }

        private static Rect ScreenRect(Button button)
        {
            var corners = new Vector3[4];
            ((RectTransform)button.transform).GetWorldCorners(corners);
            var canvas = button.GetComponentInParent<Canvas>(true).rootCanvas;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var a = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            var b = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator DevOverlay_OpensFromMenu_AndFromBattlePause()
        {
            _step = "D1 Boot";
            yield return BootWithDevOverlay();
            Assert.AreEqual(0, UiDriver.FindButtons("Chiến đấu thử").Count, Where("panel DEV không được mở sẵn"));

            _step = "D2 Menu → DEV mở panel, Đóng trả về Menu";
            yield return OpenDevPanel();
            Assert.AreEqual(1, UiDriver.FindButtons("Chiến đấu thử").Count, Where("Menu → DEV phải mở panel"));
            AssertDevPanelButtonsDoNotOverlap();
            yield return ClickWhenReady("ĐóngButton");
            Assert.AreEqual(0, UiDriver.FindButtons("Chiến đấu thử").Count, Where("Đóng phải tắt panel DEV"));
            Assert.AreEqual(1, UiDriver.FindButtons("MenuDevBtn_PH_700x100").Count, Where("Menu vẫn mở sau khi đóng panel DEV"));

            _step = "D3 trận, Menu tạm dừng → Cài đặt";
            yield return ClickWhenReady("MenuDevBtn_PH_700x100");
            yield return ClickWhenReady("Chiến đấu thử");
            yield return WaitForScene(BattleView.BattleScene);
            yield return WaitForButtonStep("MenuButton");
            yield return ClickWhenReady("MenuButton");
            yield return ClickWhenReady("SettingsButton");
            Assert.AreEqual(1, UiDriver.FindButtons("Chiến đấu thử").Count, Where("Cài đặt trong Menu tạm dừng phải mở panel DEV"));
            yield return ClickWhenReady("ĐóngButton");
            yield return ClickWhenReady("ResumeButton");
        }

        private static IEnumerable<Text> AllTexts() => Object.FindObjectsByType<Text>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

        private const string LanguageLabel = "BannerGacha_PH_360x200";

        [UnityTest, Timeout(180000)]
        public IEnumerator LanguageSwitch_ToEnglish_ReloadsPersistsAndResetGoesEnglish()
        {
            _step = "L1 Boot";
            yield return BootWithDevOverlay();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            // Boot mặc định tiếng Anh: ép về tiếng Việt và nạp lại Restaurant để bước sau chứng minh được việc nạp lại.
            Assert.IsTrue(session.SetLanguage(Language.Vi), Where("SetLanguage(Vi)"));
            SceneManager.LoadScene("Restaurant");
            yield return null;
            yield return WaitForScene("Restaurant");
            yield return WaitForButtonStep("MenuButton");
            // 8be3186: nút Menu không còn chữ (user bỏ icon/nhãn), nên đo việc nạp lại bằng chữ của banner Gacha.
            Assert.AreEqual(UiText.Get("hub.banner_gacha"), GameObject.Find(LanguageLabel).GetComponentInChildren<Text>().text, Where("nhãn trước khi đổi"));

            _step = "L2 bấm LanguageButton";
            yield return OpenDevPanel();
            yield return ClickWhenReady("LanguageButton");

            _step = "L3 chờ scene nạp lại";
            var expected = UiText.Get("hub.banner_gacha");
            var deadline = Time.realtimeSinceStartup + SceneTimeout;
            string label = null;
            while (label != expected)
            {
                label = GameObject.Find(LanguageLabel)?.GetComponentInChildren<Text>()?.text;
                if (Time.realtimeSinceStartup > deadline) Assert.Fail(Where($"banner Gacha đang là '{label}', cần '{expected}'"));
                yield return null;
            }

            Assert.AreEqual(Language.En, GameLanguage.Current, Where("Current"));
            Assert.AreEqual("en", session.Save.Language, Where("save"));

            _step = "L4 Reset về tiếng Anh";
            Assert.AreEqual(OnlineStatus.Ok, Done(ServiceLocator.Get<GameResetter>().ResetAsync()), Where("Reset"));
            Assert.AreEqual("", session.Save.Language, Where("Reset phải xoá lựa chọn ngôn ngữ"));
            Assert.AreEqual(Language.En, GameLanguage.Current, Where("sau Reset phải là tiếng Anh"));
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator DevOverlay_Reset_NeedsConfirmation_CancelKeepsData()
        {
            _step = "D1 Boot";
            yield return BootWithDevOverlay();
            var wallet = Object.FindFirstObjectByType<GameBootstrap>().Session.Wallet;
            var startGems = wallet.Get(CurrencyType.Gem);

            _step = "D2 +Gem";
            yield return OpenDevPanel();
            yield return ClickWhenReady($"+{DevOverlay.GemGrant} Gem");
            var played = startGems + DevOverlay.GemGrant;
            Assert.AreEqual(played, wallet.Get(CurrencyType.Gem), Where("Gem sau khi cộng"));

            _step = "D3 bấm Reset dữ liệu";
            yield return ClickWhenReady("Reset dữ liệuButton");
            Assert.AreEqual(played, wallet.Get(CurrencyType.Gem), Where("mới bấm Reset dữ liệu mà đã reset: bỏ qua bước xác nhận (D-005)"));
            Assert.AreEqual(1, UiDriver.FindButtons("Xoá hết").Count, Where("hộp xác nhận phải hiện"));

            _step = "D4 Huỷ";
            yield return ClickWhenReady("Huỷ");
            Assert.AreEqual(played, wallet.Get(CurrencyType.Gem), Where("Huỷ mà vẫn reset"));
            Assert.AreEqual(0, UiDriver.FindButtons("Xoá hết").Count, Where("Huỷ phải đóng hộp xác nhận"));

            _step = "D5 Xoá hết";
            yield return ClickWhenReady("Reset dữ liệuButton");
            Assert.AreEqual(played, wallet.Get(CurrencyType.Gem), Where("bấm Reset lần hai mà đã reset"));
            yield return ClickWhenReady("Xoá hết");
            Assert.AreEqual(startGems, wallet.Get(CurrencyType.Gem), Where("Xoá hết phải đưa Gem về lúc mới"));
            Assert.AreEqual(0, UiDriver.FindButtons("Reset dữ liệuButton").Count, Where("reset thành công thì panel phải đóng"));
        }

        // Id có trong catalog mà game mới không cấp: cho ca "ảnh chụp đội mang người không còn sở hữu sau Reset".
        private static string UnownedCharacterId(GameBootstrap bootstrap)
        {
            var catalog = (CharacterCatalog)typeof(GameBootstrap).GetField("_catalog", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(bootstrap);
            return catalog.Items.First(c => !bootstrap.Session.Roster.IsOwned(c.Id)).Id;
        }

        private static FormationPage Formation() => Object.FindFirstObjectByType<FormationPage>(FindObjectsInactive.Include);

        private IEnumerator CloseFormation()
        {
            var back = Formation().transform.GetComponentsInChildren<Button>(true).Single(b => b.name == "BackButton");
            yield return null;
            var result = UiDriver.Click(back);
            Assert.AreEqual(ClickStatus.Clicked, result.Status, Where(result.ToString()));
            yield return null;
            Assert.IsFalse(Formation().IsOpen, Where("Quay lại phải đóng Đội hình"));
        }

        // Mở Đội hình của màn Battle đầu, bấm thẻ đầu rồi một ô: có một quân xếp dở, chưa lưu.
        private IEnumerator DraftOneCat()
        {
            yield return OpenInfoOfFirstBattle(ServiceLocator.Get<CombatService>());
            yield return ClickWhenReady(ChessSteps.PrepareButton);
            yield return null;
            var card = Formation().GetComponentsInChildren<FormationCardView>().First(c => c.name == "CharacterCard0");
            var result = UiDriver.Click(card.Button);
            Assert.AreEqual(ClickStatus.Clicked, result.Status, Where(result.ToString()));
            result = UiDriver.Click(Formation().GetComponentInChildren<ChessBoardView>().CellAt(0).GetComponent<Button>());
            Assert.AreEqual(ClickStatus.Clicked, result.Status, Where(result.ToString()));
            Assert.AreEqual(1, ServiceLocator.Get<FormationService>().Current.Count, Where("bấm thẻ rồi bấm ô phải đặt được mèo, nếu không ca này không thử gì"));
        }

        // Reset ở panel DEV không nạp lại scene, nên Đội hình mở dở phải đóng trước khi xoá; đội dở không được lọt vào save mới (D-005).
        [UnityTest, Timeout(180000)]
        public IEnumerator DevOverlay_Reset_ClosesOpenFormation_DropsDraft()
        {
            _step = "N1 Boot, Đội hình (dở)";
            yield return BootWithDevOverlay();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            yield return DraftOneCat();

            _step = "N2 DEV → Reset → Xoá hết";
            DevOverlay.OpenSettings();
            yield return null;
            yield return ClickWhenReady("Reset dữ liệuButton");
            yield return ClickWhenReady("Xoá hết");
            Assert.IsFalse(Formation().IsOpen, Where("Reset phải đóng Đội hình trước khi xoá"));
            Assert.IsEmpty(ServiceLocator.Get<FormationService>().Current, Where("đội dở sau Reset"));
            Assert.IsEmpty(session.Save.Formation, Where("đội trong save sau Reset"));
        }

        // Đổi ngôn ngữ ở DEV lưu cả save và nạp lại scene: đội xếp dở không được ghi vào.
        [UnityTest, Timeout(180000)]
        public IEnumerator DevOverlay_Language_OpenFormation_DraftNotSaved()
        {
            _step = "M1 Boot (Việt), Đội hình (dở)";
            yield return BootWithDevOverlay();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            Assert.IsTrue(session.SetLanguage(Language.Vi), Where("SetLanguage(Vi)"));
            SceneManager.LoadScene("Restaurant");
            yield return null;
            yield return WaitForScene("Restaurant");
            yield return DraftOneCat();

            _step = "M2 DEV → Ngôn ngữ";
            DevOverlay.OpenSettings();
            yield return null;
            var oldHub = Object.FindFirstObjectByType<HubNav>();
            yield return ClickWhenReady("LanguageButton");
            yield return WaitForNewHub(oldHub);

            _step = "M3 kiểm file save";
            var loaded = new SaveService(_savePath).Load();
            Assert.IsNotNull(loaded, Where("không đọc lại được save tạm"));
            Assert.AreEqual("en", loaded.Language, Where("Language trong save"));
            Assert.IsEmpty(loaded.Formation, Where("đội xếp dở lọt vào file save"));
        }

        // Đường của người chơi (spec Trận cờ 6, khung A và C): thông tin màn → Đội hình → xếp bằng cách bấm → Vào trận.
        [UnityTest, Timeout(180000)]
        public IEnumerator Formation_FromStage_EntersBattle()
        {
            _step = "F1 mở Đội hình từ màn Battle đầu";
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var combat = ServiceLocator.Get<CombatService>();
            var staminaBefore = combat.Stamina.Current;
            yield return OpenInfoOfFirstBattle(combat);
            ScreenCapture1080.Capture("t-c-stage-info.png");
            yield return null;
            ScreenCapture1080.Capture("t-c-stage-info-long.png", width: 2340, height: 1080);
            yield return null;
            yield return ClickWhenReady(ChessSteps.PrepareButton);
            yield return null;
            Assert.IsTrue(Formation().IsOpen, Where("Đội hình phải mở"));
            Assert.AreEqual(ClickStatus.NotInteractable, UiDriver.Click(ChessSteps.StartButton).Status, Where("đội trống: Vào trận phải xám"));

            _step = "F2 xếp từng mèo";
            var board = Formation().GetComponentInChildren<ChessBoardView>();
            var formation = ServiceLocator.Get<FormationService>();
            var owned = session.Roster.GetOwned().OrderByDescending(c => c.ChessClass == ChessClass.King).ToList();
            var cell = 0;
            foreach (var cat in owned)
            {
                var card = Formation().GetComponentsInChildren<FormationCardView>().First(c => c.Row.Character.Id == cat.Id);
                Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click(card.Button).Status, Where("thẻ " + cat.Id));
                Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click(board.CellAt(cell).GetComponent<Button>()).Status, Where("ô " + cell));
                yield return null;
                if (formation.Current.Any(p => p.CharacterId == cat.Id && p.Cell == cell)) cell++;
            }

            Assert.AreEqual(ChessFormationError.None, formation.Error, Where("đội xếp xong"));
            ScreenCapture1080.Capture("t-c-formation.png");
            yield return null;
            ScreenCapture1080.Capture("t-c-formation-long.png", width: 2340, height: 1080);
            yield return null;

            _step = "F3 vào trận";
            yield return ClickWhenReady(ChessSteps.StartButton);
            yield return WaitForScene(ChessBattleView.SceneName);
            var battle = Object.FindFirstObjectByType<ChessBattleView>().Battle;
            Assert.IsNotEmpty(battle.Ticket, Where("trận thật có vé của server"));
            CollectionAssert.AreEquivalent(session.Save.Formation.Select(p => (p.CharacterId, p.Cell)),
                battle.State.Pieces.Where(p => p.Side == (int)ChessSide.Player).Select(p => (p.CharacterId, p.Cell)), Where("quân trên bàn là đội vừa xếp"));
            Assert.AreEqual(staminaBefore - battle.Stage.StaminaCost, combat.Stamina.Current, Where("thể lực"));
        }

        // Mở từ Lobby: không có quân địch, nút dưới là Lưu, bấm thì đội vào save mà không vào trận.
        [UnityTest, Timeout(180000)]
        public IEnumerator Formation_FromLobby_NoEnemies_SaveButton()
        {
            _step = "L1 mở Đội hình từ Lobby";
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            yield return ClickWhenReady("FormationButton_PH_110x110");
            yield return null;
            Assert.IsTrue(Formation().IsOpen, Where("Đội hình phải mở"));
            Assert.AreEqual(UiText.Get("formation.save"), GameObject.Find(ChessSteps.StartButton).GetComponentInChildren<Text>().text.Split('\n')[0], Where("chữ trên nút"));

            _step = "L2 xếp hai mèo rồi Lưu"; // một mình Vua chưa đủ quân nên nút Lưu còn khoá
            var board = Formation().GetComponentInChildren<ChessBoardView>();
            var team = session.Roster.GetOwned().OrderByDescending(c => c.ChessClass == ChessClass.King).Take(2).Select(c => c.Id).ToList();
            for (var cell = 0; cell < team.Count; cell++)
            {
                var card = Formation().GetComponentsInChildren<FormationCardView>().First(c => c.Row.Character.Id == team[cell]);
                Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click(card.Button).Status, Where("thẻ " + team[cell]));
                Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click(board.CellAt(cell).GetComponent<Button>()).Status, Where("ô " + cell));
                yield return null;
            }

            Assert.AreEqual(team.Count, board.Pieces.Count, Where("chỉ có quân của mình, không có địch"));
            yield return ClickWhenReady(ChessSteps.StartButton);
            CollectionAssert.AreEqual(team.Select((id, i) => (id, i)), session.Save.Formation.Select(p => (p.CharacterId, p.Cell)), Where("đội trong save"));
            Assert.IsTrue(Formation().IsOpen, Where("Lưu xong vẫn ở Đội hình"));
        }

        // Quét ở thông tin màn (spec Trận cờ 6, khung C): có vé, đã qua màn thì trả thưởng cố định ngay, không vào trận.
        [UnityTest, Timeout(180000)]
        public IEnumerator Stage_Sweep_GivesReward()
        {
            _step = "Q1 chưa có vé";
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var combat = ServiceLocator.Get<CombatService>();
            var stage = combat.Config.Stages.Items.First(st => st.Kind == StageKind.Battle);
            foreach (var st in combat.Config.Stages.Items)
            {
                _server.State.ClearedStages.Add(st.Id);
                if (st == stage) break;
            }

            session.ApplyServerState(_server.State);
            yield return OpenInfoOfFirstBattle(combat);
            Assert.AreEqual(ClickStatus.NotInteractable, UiDriver.Click("SweepButton_PH_580x130").Status, Where("không vé: Quét phải xám"));

            ScreenCapture1080.Capture("t-d1-sweep-locked.png");
            yield return null;

            _step = "Q2 có 2 vé";
            _server.State.Items.Add(new ItemCount(ServerHandlers.SweepTicketId, 2));
            session.ApplyServerState(_server.State);
            yield return ClickWhenReady("CancelButton");
            yield return ClickWhenReady("Node" + combat.Config.Stages.Items.ToList().IndexOf(stage));
            var coin = _server.State.Coin;
            var stamina = combat.Stamina.Current;
            ScreenCapture1080.Capture("t-d1-sweep-ready.png");
            yield return null;
            yield return ClickWhenReady("SweepButton_PH_580x130");
            yield return null;

            Assert.AreEqual(1, combat.Progress.SweepTickets, Where("mất một vé"));
            Assert.AreEqual(stamina - stage.StaminaCost, combat.Stamina.Current, Where("thể lực"));
            Assert.AreEqual(coin + stage.RepeatReward.Where(l => l.Type == CurrencyType.Coin).Sum(l => l.Amount), _server.State.Coin, Where("Coin cố định"));
            Assert.AreEqual("Restaurant", SceneManager.GetActiveScene().name, Where("quét không vào trận"));
            ScreenCapture1080.Capture("t-c-sweep.png");
            yield return null;
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator DevOverlay_ResetFails_KeepsPanelOpen_ShowsError_OldDataGone()
        {
            _step = "D1 Boot";
            yield return BootWithDevOverlay();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var wallet = session.Wallet;
            var startGems = wallet.Get(CurrencyType.Gem);

            _step = "D2 +Gem và khoá file save";
            yield return OpenDevPanel();
            yield return ClickWhenReady($"+{DevOverlay.GemGrant} Gem");
            var played = startGems + DevOverlay.GemGrant;
            Assert.IsTrue(session.Persist(), Where("ghi save tạm"));
            var locked = new FileStream(_savePath, FileMode.Open, FileAccess.Read, FileShare.None); // File.Delete sẽ ném IOException
            try
            {
                _step = "D3 Xoá hết khi file bị khoá";
                yield return ClickWhenReady("Reset dữ liệuButton");
                LogAssert.Expect(LogType.Error, new Regex("Reset failed"));
                LogAssert.Expect(LogType.Error, new Regex("Save failed"));
                LogAssert.Expect(LogType.Error, new Regex("DevOverlay: Reset Save Data FAILED"));
                yield return ClickWhenReady("Xoá hết");
                Assert.AreNotEqual(played, startGems, Where("setup"));
                Assert.AreEqual(startGems, wallet.Get(CurrencyType.Gem), Where("server đã xoá thì bộ nhớ không được giữ dữ liệu cũ (D-005 luật 5)"));
                Assert.AreEqual(1, UiDriver.FindButtons("Xoá hết").Count, Where("reset thất bại thì không được đóng panel như thành công"));
                Assert.IsTrue(AllTexts().Any(t => t.text.Contains("RESET THẤT BẠI")), Where("phải báo lỗi trên panel"));
                Assert.IsFalse(AllTexts().Any(t => t.text.Contains("giữ nguyên")), Where("câu lỗi không được hứa dữ liệu giữ nguyên (ResetToDefaults có thể đã ghi đè bộ nhớ)"));
            }
            finally
            {
                locked.Dispose();
            }

            _step = "D4 thử lại sau khi nhả khoá";
            yield return ClickWhenReady("Xoá hết");
            Assert.AreEqual(startGems, wallet.Get(CurrencyType.Gem), Where("thử lại phải reset được"));
            Assert.AreEqual(0, UiDriver.FindButtons("Reset dữ liệuButton").Count, Where("reset thành công thì panel phải đóng"));
        }
#endif

        // Hộp ở Quán ẩn dần (PopupMotion, D-022 bước 3+4) rồi mới tắt gốc.
        private static IEnumerator WaitPopupHidden()
        {
            yield return new WaitForSecondsRealtime(PopupTweenSettings.Load().HideDuration + 0.05f);
        }

        private string Where(string message) => $"[bước {_step}] {message}";

        private IEnumerator WaitForScene(string name)
        {
            var deadline = Time.realtimeSinceStartup + SceneTimeout;
            while (SceneManager.GetActiveScene().name != name)
            {
                if (Time.realtimeSinceStartup > deadline)
                    Assert.Fail(Where($"{SceneTimeout}s chờ scene '{name}', đang ở '{SceneManager.GetActiveScene().name}'. Nút: {UiDriver.DescribeVisibleButtons()}"));
                yield return null;
            }
            yield return null; // để Awake/Start/Update đầu của scene chạy
        }

        // Mở app: Boot nạp Tiêu đề; chạm TapArea qua raycast thật (L-036) rồi mới vào Lobby.

        // Phiên 4: khách iconic Cô Mai qua UI thật. Thắng → thưởng + thân thiết; thua → khách đi, thân thiết giảm.
        [UnityTest, Timeout(180000)]
        public IEnumerator Iconic_CoMai_Help_Win_Rewards_Lose_GuestLeaves()
        {
            _step = "I1 nạp quán";
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var service = ServiceLocator.Get<RestaurantService>();
            Assert.IsNotNull(service.Iconic, Where("quán phải có IconicDirector"));
            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var screen = Object.FindFirstObjectByType<MemoryGameScreen>(FindObjectsInactive.Include);
            var intro = Object.FindFirstObjectByType<IconicIntroPopup>(FindObjectsInactive.Include);
            var cards = (Button[])typeof(MemoryGameScreen).GetField("_cards", flags).GetValue(screen);

            _step = "I2 khách tới";
            service.Iconic.Spawn("co_mai");
            yield return null;
            yield return null;
            Assert.AreEqual(1, service.Iconic.Guests.Count, Where("Cô Mai tới sau thời gian tối thiểu"));
            var guest = service.Iconic.Guests[0];
            Assert.AreEqual("co_mai", guest.Definition.Id);
            Assert.IsTrue(service.Iconic.HasWaiting);
            Assert.IsTrue(UiDriver.Click(UiDriver.FindButtons("HelpButton_PH_140x56").First()).Status == ClickStatus.Clicked, Where("bấm Giúp"));
            yield return null;
            Assert.IsTrue(intro.IsOpen, Where("popup giới thiệu mở"));
            var coinBefore = session.Wallet.Get(CurrencyType.Coin);
            UiDriver.Click(IconicButton(intro, "PlayButton"));
            yield return null;
            Assert.IsTrue(screen.IsOpen, Where("màn Lật hình mở"));
            Assert.AreEqual(IconicGuestState.Playing, guest.State);

            _step = "I3 thắng";
            var game = (MemoryGame)typeof(MemoryGameScreen).GetField("_game", flags).GetValue(screen);
            foreach (var pair in Enumerable.Range(0, game.CardCount).GroupBy(game.CardId))
                foreach (var index in pair)
                {
                    Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click(cards[index]).Status, Where("bấm thẻ " + index));
                    yield return null;
                }
            Assert.AreEqual(IconicGuestState.Eating, guest.State, Where("thắng → khách ăn"));
            Assert.AreEqual(service.Config.Iconic.WinPoints, service.Affinity.Points("co_mai"), Where("điểm thân thiết"));
            Assert.GreaterOrEqual(session.Wallet.Get(CurrencyType.Coin) - coinBefore, guest.Definition.RewardCoin, Where("thưởng Coin"));
            UiDriver.Click(IconicButton(screen, "CloseButton"));
            yield return null;
            Assert.IsFalse(screen.IsOpen, Where("đóng màn kết quả"));

            _step = "I4 thua";
            for (var i = 0; i < 40 && service.Iconic.Guests.Count > 0; i++) service.Iconic.Tick(1f, true);
            Assert.AreEqual(0, service.Iconic.Guests.Count, Where("khách ăn xong rồi đi"));
            service.Iconic.Spawn("co_mai");
            yield return null;
            yield return null;
            Assert.AreEqual(1, service.Iconic.Guests.Count, Where("Cô Mai tới lần hai"));
            var before = service.Affinity.Points("co_mai");
            var help2 = UiDriver.Click(UiDriver.FindButtons("HelpButton_PH_140x56").First());
            Assert.AreEqual(ClickStatus.Clicked, help2.Status, Where("bấm Giúp lần hai: " + help2));
            yield return null;
            Assert.IsTrue(intro.IsOpen, Where("popup giới thiệu lần hai"));
            UiDriver.Click(IconicButton(intro, "PlayButton"));
            yield return null;
            UiDriver.Click(IconicButton(screen, "QuitButton"));
            yield return null;
            UiDriver.Click(IconicButton(screen, "YesButton"));
            yield return null;
            Assert.AreEqual(0, service.Iconic.Guests.Count, Where("bỏ ván → khách đi"));
            Assert.Less(service.Affinity.Points("co_mai"), before, Where("thân thiết giảm"));
        }

        // Ảnh 16:9 cho user duyệt Phiên 4 (ra D:/bdp_BunDauPeo/shots/iconic-*.png).
        [UnityTest, Timeout(180000)]
        public IEnumerator Iconic_Screenshots_16x9()
        {
            _step = "S1 nạp quán";
            yield return BootToLobby();
            var service = ServiceLocator.Get<RestaurantService>();
            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var screen = Object.FindFirstObjectByType<MemoryGameScreen>(FindObjectsInactive.Include);
            var intro = Object.FindFirstObjectByType<IconicIntroPopup>(FindObjectsInactive.Include);
            var cards = (Button[])typeof(MemoryGameScreen).GetField("_cards", flags).GetValue(screen);
            service.Iconic.Spawn("co_mai");
            yield return null;
            yield return null;
            Shot("iconic-1-guest-in-restaurant"); yield return null; yield return null;
            yield return null;
            var helpClick = UiDriver.Click(UiDriver.FindButtons("HelpButton_PH_140x56").First());
            Assert.AreEqual(ClickStatus.Clicked, helpClick.Status, helpClick.ToString());
            yield return null;
            Shot("iconic-2-intro-popup"); yield return null; yield return null;
            UiDriver.Click(IconicButton(intro, "PlayButton"));
            yield return null;
            var game = (MemoryGame)typeof(MemoryGameScreen).GetField("_game", flags).GetValue(screen);
            var groups = Enumerable.Range(0, game.CardCount).GroupBy(game.CardId).Select(g => g.ToArray()).ToArray();
            Shot("iconic-3-memory-start"); yield return null; yield return null;
            var guest = service.Iconic.Guests[0];
            for (var g = 0; g < groups.Length; g++)
            {
                foreach (var index in groups[g])
                {
                    Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click(cards[index]).Status, "thẻ " + index);
                    yield return null;
                }
                if (g == 1) Shot("iconic-4-memory-midgame"); yield return null; yield return null; // hai cặp đầu đã khớp
            }
            Assert.AreEqual(IconicGuestState.Eating, guest.State, $"chưa thắng: lượt {game.TurnsLeft}, giờ {game.TimeLeft}, khớp {Enumerable.Range(0, game.CardCount).Count(game.IsMatched)}");
            Shot("iconic-5-memory-result"); yield return null; yield return null;
            UiDriver.Click(IconicButton(screen, "CloseButton"));
            yield return null;
            for (var i = 0; i < 40 && service.Iconic.Guests.Count > 0; i++) service.Iconic.Tick(1f, true);
            service.Events.Tick(service.Config.Iconic.EventGapAfterIconicSeconds + 1f, true);
            service.Events.Spawn(0.0);
            yield return null;
            yield return null;
            Assert.IsNotNull(service.Events.Active, Where("sự kiện mở"));
            Shot("iconic-6-event-popup"); yield return null; yield return null;
            service.Events.Choose(service.Events.Active.Definition.Choices.Length - 1);
            yield return null;
            yield return OpenMenuItem("RegularsButton");
            yield return null;
            Shot("iconic-7-regulars-profile"); yield return null; yield return null;
        }

        // Phiên 5: Chú Tư (Nối cặp) qua UI thật: giúp → chơi → nối hết cặp → thắng.
        [UnityTest, Timeout(180000)]
        public IEnumerator Iconic_ChuTu_Connect_Win()
        {
            _step = "C1 nạp quán";
            yield return BootToLobby();
            var service = ServiceLocator.Get<RestaurantService>();
            var intro = Object.FindFirstObjectByType<IconicIntroPopup>(FindObjectsInactive.Include);
            var screen = Object.FindFirstObjectByType<ConnectGameScreen>(FindObjectsInactive.Include);
            yield return OpenMiniGame(service, intro, "chu_tu");
            Assert.IsTrue(screen.IsOpen, Where("màn Nối cặp mở"));
            var guest = service.Iconic.Guests[0];
            var game = (ConnectGame)typeof(ConnectGameScreen).GetField("_game", Flags).GetValue(screen);
            var cells = (Button[])typeof(ConnectGameScreen).GetField("_cells", Flags).GetValue(screen);

            _step = "C2 nối hết";
            for (var guard = 0; guard < 200 && game.State == MiniGameState.Running; guard++)
            {
                (int A, int B)? move = null;
                for (var a = 0; a < game.CellCount && move == null; a++)
                    for (var b = a + 1; b < game.CellCount && move == null; b++)
                        if (game.CellId(a) >= 0 && game.CellId(a) == game.CellId(b) && game.CanConnect(a, b)) move = (a, b);
                Assert.IsTrue(move.HasValue, Where("còn nước đi"));
                Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click(cells[move.Value.A]).Status, Where("bấm ô"));
                Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click(cells[move.Value.B]).Status, Where("bấm ô"));
                yield return null;
            }
            Assert.AreEqual(MiniGameState.Win, game.State, Where("thắng"));
            Assert.AreEqual(IconicGuestState.Eating, guest.State, Where("thắng → khách ăn"));
            Assert.AreEqual(service.Config.Iconic.WinPoints, service.Affinity.Points("chu_tu"), Where("điểm thân thiết"));
        }

        // Phiên 5: Thầy Khoa (Wordle) qua UI thật: gõ đáp án bằng bàn phím trên màn → thắng; một từ ngoài bộ từ bị từ chối.
        [UnityTest, Timeout(180000)]
        public IEnumerator Iconic_ThayKhoa_Wordle_Win()
        {
            _step = "W1 nạp quán";
            yield return BootToLobby();
            var service = ServiceLocator.Get<RestaurantService>();
            var intro = Object.FindFirstObjectByType<IconicIntroPopup>(FindObjectsInactive.Include);
            var screen = Object.FindFirstObjectByType<WordleGameScreen>(FindObjectsInactive.Include);
            yield return OpenMiniGame(service, intro, "thay_khoa");
            Assert.IsTrue(screen.IsOpen, Where("màn Wordle mở") + " guest=" + service.Iconic.Guests.FirstOrDefault()?.State + " frame=" + FrameOf(screen).IsOpen + " intro=" + intro.IsOpen);
            var guest = service.Iconic.Guests[0];
            var game = (WordleGame)typeof(WordleGameScreen).GetField("_game", Flags).GetValue(screen);
            var keys = (Button[])typeof(WordleGameScreen).GetField("_letterKeys", Flags).GetValue(screen);
            var enter = (Button)typeof(WordleGameScreen).GetField("_enterKey", Flags).GetValue(screen);

            _step = "W2 từ lạ";
            foreach (var c in "QQQQQ") UiDriver.Click(keys[c - 'A']);
            UiDriver.Click(enter);
            yield return null;
            Assert.AreEqual(0, game.GuessCount, Where("từ ngoài bộ từ không tính lượt"));

            _step = "W3 đáp án";
            for (var i = 0; i < 5; i++) UiDriver.Click(UiDriver.FindButtons("Key_Back").First());
            foreach (var c in game.Answer) Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click(keys[c - 'A']).Status, Where("phím " + c));
            UiDriver.Click(enter);
            yield return null;
            Assert.AreEqual(MiniGameState.Win, game.State, Where("thắng"));
            Assert.AreEqual(IconicGuestState.Eating, guest.State, Where("thắng → khách ăn"));
        }

        // Ảnh 16:9 Phiên 5 (D:/bdp_BunDauPeo/shots/p5-*.png): Nối cặp, Wordle, hồ sơ 3 khách, đoạn cốt truyện.
        // Phiên 5c: popup "Cốt truyện mới!" (Huỷ giữ Mới, chấm đỏ, Alerts), màn Cốt truyện (hub, trang Khách quen, trang rỗng), Xem đánh dấu đã xem.
        [UnityTest, Timeout(240000)]
        public IEnumerator Iconic_StoryHub_UnlockPopup_Pages_And_Seen_Flag()
        {
            _step = "S1 nạp quán";
            yield return BootToLobby();
            var service = ServiceLocator.Get<RestaurantService>();
            service.Simulation.ArrivalHook = null;
            var hub = Object.FindFirstObjectByType<HubNav>();
            var presenter = Object.FindFirstObjectByType<StoryUnlockPresenter>(FindObjectsInactive.Include);
            var player = Object.FindFirstObjectByType<StoryPlayerPopup>(FindObjectsInactive.Include);
            var mai = service.Config.Iconic.Customers.First(c => c.Id == "co_mai");
            var storyDot = FindAny("StoryTabDot_PH_22x22");
            Assert.IsFalse(storyDot.activeSelf, Where("chưa có đoạn mới thì không chấm đỏ"));

            _step = "S2 popup mở khoá";
            for (var i = 0; i < 3; i++) service.Affinity.Win(mai);
            yield return null;
            yield return null;
            Assert.IsTrue(presenter.IsOpen, Where("lên mức Quen thì hiện popup Cốt truyện mới"));
            Shot("p5c-4-unlock-popup"); yield return null; yield return null;
            Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click(UiDriver.FindButtons("StoryUnlockCancelButton").First()).Status, Where("bấm Huỷ"));
            yield return null;
            Assert.IsFalse(presenter.IsOpen, Where("Huỷ đóng popup"));
            Assert.AreEqual(1, service.Affinity.UnseenCount("co_mai"), Where("Huỷ vẫn giữ đoạn chưa xem"));
            Assert.IsTrue(storyDot.activeSelf, Where("chấm đỏ ở ô Cốt truyện"));
            Assert.IsNotNull(IconicText.StoryNewAlert(service), Where("có dòng Alerts"));

            _step = "S3 hub";
            Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click(UiDriver.FindButtons("NavTabStory_PH_320x120").First()).Status, Where("ô Cốt truyện mở khoá"));
            yield return null;
            yield return null;
            Assert.AreEqual(HubTab.Story, hub.State.Current);
            Assert.IsFalse(FindAny("ComingSoonToast").activeSelf, Where("không còn Sắp có"));
            Shot("p5c-1-story-hub"); yield return null; yield return null;
            var eventsClick = UiDriver.Click(UiDriver.FindButtons("StoryEventsCard").First());
            Assert.AreEqual(ClickStatus.Clicked, eventsClick.Status, Where(eventsClick.ToString()));
            yield return null;
            Assert.IsTrue(FindAny("ComingSoonToast").activeSelf, Where("thẻ Sự kiện khoá báo Sắp có"));

            _step = "S4 trang Màn đánh";
            var progress = ServiceLocator.Get<CombatService>().Progress;
            UiDriver.Click(UiDriver.FindButtons("StoryBattleCard").First());
            yield return null;
            Assert.IsTrue(FindAny("StoryBattleRoot").activeSelf, Where("Màn đánh mở trang truyện màn"));
            Assert.IsFalse(UiDriver.FindButtons("StoryBattlePlay0").Any(b => b.gameObject.activeInHierarchy), Where("chưa thắng màn nào: mọi dòng khoá"));
            Shot("d4-b1-story-battle-locked"); yield return null; yield return null;
            UiDriver.Click(UiDriver.FindButtons("StoryBattleBackButton").First());
            yield return null;
            // Thắng màn 1-1 lần đầu: popup "Cốt truyện mới!" (Huỷ giữ Mới), rồi xem ở trang Màn đánh.
            Object.FindFirstObjectByType<GameBootstrap>().Session.Save.ClearedStages.Add("st_1_1");
            Assert.AreEqual(1, progress.StoryUnseen(), Where("1 truyện màn chưa xem"));
            Assert.IsTrue(storyDot.activeSelf, Where("truyện màn chưa xem bật chấm đỏ"));
            UiDriver.Click(UiDriver.FindButtons("StoryBattleCard").First());
            yield return null;
            yield return null;
            var battleWatch = UiDriver.FindButtons("StoryBattlePlay0").First();
            Assert.IsTrue(battleWatch.gameObject.activeInHierarchy, Where("dòng 1-1 mở"));
            Assert.IsFalse(UiDriver.FindButtons("StoryBattlePlay1").Any(b => b.gameObject.activeInHierarchy), Where("dòng 1-2 còn khoá"));
            Shot("d4-b1-story-battle-open"); yield return null; yield return null;
            Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click(battleWatch).Status, Where("bấm Xem truyện màn"));
            yield return null;
            Assert.IsTrue(player.IsOpen, Where("trang phát truyện màn"));
            UiDriver.Click(UiDriver.FindButtons("StoryPlayerRoot").First());
            yield return null;
            Assert.IsFalse(player.IsOpen);
            Assert.AreEqual(0, progress.StoryUnseen(), Where("xem xong = đã xem"));
            UiDriver.Click(UiDriver.FindButtons("StoryBattleBackButton").First());
            yield return null;
            Assert.IsTrue(FindAny("StoryHubRoot").activeSelf, Where("Quay lại về hub"));

            _step = "S5 trang Khách quen";
            UiDriver.Click(UiDriver.FindButtons("StoryRegularsCard").First());
            yield return null;
            yield return null;
            Assert.IsTrue(FindAny("StoryRegularsRoot").activeSelf);
            var watch = UiDriver.FindButtons("StoryPlay0_0").First();
            Assert.IsTrue(watch.gameObject.activeInHierarchy, Where("đoạn 1 của Cô Mai đã mở"));
            Assert.IsFalse(UiDriver.FindButtons("StoryPlay0_1").Any(b => b.gameObject.activeInHierarchy), Where("đoạn 2 còn khoá"));
            Shot("p5c-2-story-regulars"); yield return null; yield return null;
            Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click(watch).Status, Where("bấm Xem"));
            yield return null;
            Assert.IsTrue(player.IsOpen, Where("trang phát visual novel"));
            UiDriver.Click(UiDriver.FindButtons("StoryPlayerRoot").First());
            yield return null;
            Assert.IsFalse(player.IsOpen);
            Assert.AreEqual(0, service.Affinity.UnseenCount("co_mai"), Where("xem hết = đã xem"));
            Assert.IsFalse(storyDot.activeSelf, Where("hết đoạn mới thì tắt chấm đỏ"));
            Assert.IsNull(IconicText.StoryNewAlert(service), Where("hết dòng Alerts"));
        }

        // Hình-1: ảnh Tiêu đề, Quán, Trận để so diện mạo trước/sau; nếu user (hoặc phiên thử) thả hình thật thì kiểm Image/nội thất đã nhận hình đó.
        [UnityTest, Timeout(240000)]
        public IEnumerator Art_Appearance_Shots_AndTrialArtPickedUp()
        {
            const string TrialUi = "Assets/_Project/Art/new/UI/NavTabGacha.png";
            const string TrialTable = "Assets/_Project/Art/new/Restaurant/Furniture_table_r0.png";
            var trial = System.IO.File.Exists(TrialUi) && System.IO.File.Exists(TrialTable);
            var tag = trial ? "h1-trial-" : "h1-";

            _step = "H1 Tiêu đề";
            SceneManager.LoadScene("Boot");
            yield return WaitForScene(TitleView.TitleScene);
            yield return null; yield return null;
            Shot(tag + "title");
            yield return TitleDriver.TapToEnter(ButtonTimeout);
            yield return WaitForScene("Restaurant");
            ServiceLocator.Get<RestaurantService>().Simulation.ArrivalHook = null;
            for (var i = 0; i < 20; i++) yield return null;

            _step = "H2 Quán";
            Shot(tag + "restaurant"); yield return null; yield return null;
            if (trial)
            {
                var tab = GameObject.Find("NavTabGacha_PH_320x120");
                Assert.IsNotNull(tab, Where("ô Gacha thanh dưới"));
                Assert.AreEqual("NavTabGacha", tab.GetComponent<Image>().sprite.name, Where("hình UI thật đã nhận"));
                var art = GameObject.Find("Table0").transform.Find("Art");
                Assert.IsNotNull(art, Where("bàn 0 dùng hình"));
                Assert.AreEqual("Furniture_table_r0", art.GetComponent<SpriteRenderer>().sprite.name, Where("hình bàn thật thắng _PH"));
            }

            _step = "H3 Trận";
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var combat = ServiceLocator.Get<CombatService>();
            var stages = combat.Config.Stages.Items;
            var battleIndex = stages.Select((st, i) => (st, i)).First(x => x.st.Kind == StageKind.Battle).i;
            yield return ClickWhenReady("NavTabStages_PH_320x120");
            yield return ClickWhenReady("ModeMain_PH_820x560");
            for (var i = 0; i < battleIndex; i++)
            {
                yield return ClickWhenReady("Node" + i);
                yield return ClickWhenReady("ContinueButton");
            }

            yield return ClickWhenReady("Node" + battleIndex);
            yield return StartChess();
            for (var i = 0; i < 30; i++) yield return null;
            Shot(tag + "battle"); yield return null; yield return null;
        }

        // Âm-3 (Đợt 5): FxLayer có trong scene Quán, hạt chạy rồi tự tắt, hộp có PopupSound, ảnh hiệu ứng vào shots/d5-*.png.
        [UnityTest, Timeout(240000)]
        public IEnumerator Fx_Layer_Bursts_Run_And_Expire()
        {
            _step = "F1 nạp quán";
            yield return BootToLobby();
            ServiceLocator.Get<RestaurantService>().Simulation.ArrivalHook = null;
            var layer = FxLayer.Current;
            Assert.IsNotNull(layer, Where("FxLayer có trong scene Quán"));
            Assert.Greater(Object.FindObjectsByType<PopupSound>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, 0, Where("hộp OverBar có PopupSound"));

            _step = "F2 hạt";
            Assert.IsTrue(layer.PlayAtScreen(FxId.Confetti, new Vector2(Screen.width / 2f, Screen.height * 0.7f)));
            Assert.IsTrue(layer.PlayAtScreen(FxId.LevelUp, new Vector2(Screen.width / 2f, Screen.height / 2f)));
            Assert.IsTrue(layer.PlayAtScreen(FxId.CoinBurst, new Vector2(Screen.width * 0.25f, Screen.height * 0.8f)));
            Assert.IsTrue(layer.PlayAtScreen(FxId.PlacePuff, new Vector2(Screen.width * 0.7f, Screen.height * 0.4f)));
            for (var i = 0; i < 12; i++) yield return null;
            Assert.AreEqual(4, layer.ActiveCount, Where("bốn vụ đang chạy"));
            Shot("d5-fx-bursts"); yield return null; yield return null;

            _step = "F3 hết đời";
            yield return new WaitForSecondsRealtime(3f);
            Assert.AreEqual(0, layer.ActiveCount, Where("hết đời thì tự tắt"));

            _step = "F4 mưa lặp rồi tạnh";
            Assert.IsTrue(layer.PlayAtScreen(FxId.Rain, new Vector2(Screen.width / 2f, Screen.height)));
            for (var i = 0; i < 30; i++) yield return null;
            Assert.AreEqual(1, layer.ActiveCount);
            Shot("d5-fx-rain"); yield return null; yield return null;
            layer.StopAll(FxId.Rain);
            Assert.AreEqual(0, layer.ActiveCount);
        }

        // Đợt 4 (D-020): popup truyện màn khi về quán sau lần thắng đầu (Huỷ giữ Mới), chững Lv20 (popup một lần, Lv 20 MAX), thẻ Chương 3 Sắp có.
        [UnityTest, Timeout(240000)]
        public IEnumerator Demo_StageStoryPopup_LevelCap_And_ComingSoonCard()
        {
            _step = "T1 nạp quán";
            yield return BootToLobby();
            var service = ServiceLocator.Get<RestaurantService>();
            service.Simulation.ArrivalHook = null;
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var progress = ServiceLocator.Get<CombatService>().Progress;
            var presenter = Object.FindFirstObjectByType<StoryUnlockPresenter>(FindObjectsInactive.Include);

            _step = "T2 popup truyện màn";
            session.Save.ClearedStages.Add("st_1_1");
            progress.QueueStoryPopup("st_1_1");
            yield return null;
            yield return null;
            Assert.IsTrue(presenter.IsOpen, Where("thắng lần đầu: hiện popup Cốt truyện mới"));
            Shot("d4-b2-stage-unlock-popup"); yield return null; yield return null;
            UiDriver.Click(UiDriver.FindButtons("StoryUnlockCancelButton").First());
            yield return null;
            Assert.IsFalse(presenter.IsOpen);
            Assert.IsTrue(progress.IsStoryNew("st_1_1"), Where("Huỷ vẫn giữ Mới"));
            progress.QueueStoryPopup("st_1_1");
            yield return null;
            yield return null;
            Assert.IsTrue(presenter.IsOpen);
            UiDriver.Click(UiDriver.FindButtons("StoryUnlockCancelButton").First());
            yield return null;

            _step = "T3 Lv20";
            var level = ServiceLocator.Get<PlayerLevelService>();
            var guard = 0;
            while (!level.IsMaxLevel && guard++ < 100) ServerExp(Math.Max(1, level.ExpToNext));
            for (var i = 0; i < 4; i++) yield return null;
            yield return DismissLevelUp();
            for (var i = 0; i < 4; i++) yield return null;
            Assert.IsTrue(presenter.IsOpen, Where("đạt Lv20: popup cấp tối đa"));
            Shot("d4-c-level-cap-popup"); yield return null; yield return null;
            UiDriver.Click(UiDriver.FindButtons("StoryUnlockWatchButton").First());
            yield return null;
            Assert.IsFalse(presenter.IsOpen);
            Assert.IsTrue(session.Save.DemoCapNoticeSeen);
            for (var i = 0; i < 10; i++) yield return null;
            Assert.IsFalse(presenter.IsOpen, Where("popup cấp tối đa chỉ một lần"));
            var maxText = Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Any(x => x.gameObject.activeInHierarchy && x.text == "Lv 20 MAX");
            Assert.IsTrue(maxText, Where("thanh cấp ghi Lv 20 MAX"));
            Shot("d4-c-lv-max"); yield return null; yield return null;

            _step = "T4 bản đồ chương cuối";
            foreach (var s in ServiceLocator.Get<CombatService>().Config.Stages.Items.Where(s => s != null && s.Id.StartsWith("st_1_"))) 
                if (!session.Save.ClearedStages.Contains(s.Id)) session.Save.ClearedStages.Add(s.Id);
            yield return ClickWhenReady("NavTabStages_PH_320x120");
            yield return ClickWhenReady("ModeMain_PH_820x560");
            for (var i = 0; i < 6; i++) yield return null;
            // Mở bản đồ ở chương đang chơi: xong chương 1 thì vào thẳng chương 2 (chương cuối).
            Assert.IsTrue(FindAny("DemoEndCard_PH_620x120").activeSelf, Where("chương cuối hiện thẻ Chương 3 Sắp có"));
            Shot("d4-c-map-coming-soon"); yield return null; yield return null;
        }

        // Phiên 5d: lên mức 4 → popup "Cốt truyện mới!" nêu quà, món vào Kho đúng một lần, hiện trong Kho và đặt được ngoài sân/sàn.
        [UnityTest, Timeout(240000)]
        public IEnumerator Iconic_StoryGift_Level4_PopupNamesGift_StorageShowsIt_PlaceWorks()
        {
            _step = "G1 nạp quán";
            yield return BootToLobby();
            var service = ServiceLocator.Get<RestaurantService>();
            service.Simulation.ArrivalHook = null;
            var presenter = Object.FindFirstObjectByType<StoryUnlockPresenter>(FindObjectsInactive.Include);
            var mai = service.Config.Iconic.Customers.First(c => c.Id == "co_mai");
            Assert.AreEqual("gift_flower_pot", mai.GiftFurnitureId);

            _step = "G2 lên mức 4";
            for (var i = 0; i < 28; i++) service.Affinity.Win(mai);
            Assert.AreEqual(1, service.Furniture.OwnedCount("gift_flower_pot"), Where("quà vào Kho ngay khi mở đoạn 4"));
            var giftShown = false;
            for (var n = 0; n < 4; n++)
            {
                yield return null;
                yield return null;
                Assert.IsTrue(presenter.IsOpen, Where($"popup đoạn {n + 1}"));
                var giftLine = FindAny("StoryUnlockGift");
                if (n == 3)
                {
                    giftShown = giftLine.activeSelf;
                    Assert.IsTrue(giftShown, Where("đoạn 4 nêu quà"));
                    StringAssert.Contains(service.Furniture.Catalog.Items.First(d => d.Id == "gift_flower_pot").DisplayName, giftLine.GetComponent<Text>().text);
                    Shot("p5d-gift-unlock-popup"); yield return null; yield return null;
                }
                else Assert.IsFalse(giftLine.activeSelf, Where($"đoạn {n + 1} không có quà"));
                UiDriver.Click(UiDriver.FindButtons("StoryUnlockCancelButton").First());
            }
            for (var i = 0; i < 5; i++) service.Affinity.Win(mai);
            Assert.AreEqual(1, service.Furniture.OwnedCount("gift_flower_pot"), Where("không nhận hai lần"));

            _step = "G3 Kho";
            yield return EnterBuildMode();
            yield return ClickWhenReady("FurnitureStorageButton");
            yield return null;
            yield return null;
            Shot("p5d-gift-storage"); yield return null; yield return null;
            Assert.IsTrue(FurnitureViewText.StorageItems(service.Furniture.Catalog, service.Furniture.OwnedCount).Any(d => d.Id == "gift_flower_pot"));
            Assert.IsFalse(FurnitureViewText.ShopItems(service.Furniture.Catalog).Any(d => d.Id == "gift_flower_pot"), Where("Cửa hàng không bán quà"));

            _step = "G4 đặt";
            Assert.AreEqual(FurnitureStatus.Success, service.Furniture.Place("gift_flower_pot").Status);
            yield return null;
            yield return null;
            Shot("p5d-gift-placed"); yield return null; yield return null;
            Assert.AreEqual(1, service.Furniture.PlacedCount("gift_flower_pot"));
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator Iconic_Phase5_Screenshots_16x9()
        {
            _step = "P1 nạp quán";
            yield return BootToLobby();
            var service = ServiceLocator.Get<RestaurantService>();
            var intro = Object.FindFirstObjectByType<IconicIntroPopup>(FindObjectsInactive.Include);

            var connect = Object.FindFirstObjectByType<ConnectGameScreen>(FindObjectsInactive.Include);
            yield return OpenMiniGame(service, intro, "chu_tu", () => Shot("p5-1-connect-intro"));
            var cGame = (ConnectGame)typeof(ConnectGameScreen).GetField("_game", Flags).GetValue(connect);
            var cells = (Button[])typeof(ConnectGameScreen).GetField("_cells", Flags).GetValue(connect);
            Shot("p5-2-connect-start"); yield return null; yield return null;
            for (var n = 0; n < 6; n++)
            {
                (int A, int B)? move = null;
                for (var a = 0; a < cGame.CellCount && move == null; a++)
                    for (var b = a + 1; b < cGame.CellCount && move == null; b++)
                        if (cGame.CellId(a) >= 0 && cGame.CellId(a) == cGame.CellId(b) && cGame.CanConnect(a, b)) move = (a, b);
                UiDriver.Click(cells[move.Value.A]);
                if (n < 5) UiDriver.Click(cells[move.Value.B]);
                yield return null;
            }
            Shot("p5-3-connect-selected"); yield return null; yield return null;
            UiDriver.Click(IconicButton(FrameOf(connect), "QuitButton"));
            yield return null;
            UiDriver.Click(IconicButton(FrameOf(connect), "YesButton"));
            yield return null;
            UiDriver.Click(IconicButton(FrameOf(connect), "CloseButton"));
            yield return null;
            for (var i = 0; i < 40 && service.Iconic.Guests.Count > 0; i++) service.Iconic.Tick(1f, true);

            var wordle = Object.FindFirstObjectByType<WordleGameScreen>(FindObjectsInactive.Include);
            yield return OpenMiniGame(service, intro, "thay_khoa");
            var wGame = (WordleGame)typeof(WordleGameScreen).GetField("_game", Flags).GetValue(wordle);
            var keys = (Button[])typeof(WordleGameScreen).GetField("_letterKeys", Flags).GetValue(wordle);
            var enter = (Button)typeof(WordleGameScreen).GetField("_enterKey", Flags).GetValue(wordle);
            foreach (var word in new[] { "SAUCE", "SPICE" })
            {
                if (word == wGame.Answer) continue;
                foreach (var c in word) UiDriver.Click(keys[c - 'A']);
                UiDriver.Click(enter);
                yield return null;
            }
            foreach (var c in "TAS") UiDriver.Click(keys[c - 'A']);
            yield return null;
            Shot("p5-4-wordle"); yield return null; yield return null;

            _step = "P2 hồ sơ";
            UiDriver.Click(IconicButton(FrameOf(wordle), "QuitButton"));
            yield return null;
            UiDriver.Click(IconicButton(FrameOf(wordle), "YesButton"));
            yield return null;
            UiDriver.Click(IconicButton(FrameOf(wordle), "CloseButton"));
            yield return null;
            _step = "P1b sự kiện";
            for (var i = 0; i < 40 && service.Iconic.Guests.Count > 0; i++) service.Iconic.Tick(1f, true);
            Assert.IsTrue(service.Events.Spawn(0.0), Where("mở sự kiện"));
            Assert.IsFalse(service.Events.ChoiceAvailable(1), Where("lựa chọn miễn phí khoá khi mục chưa đạt ngưỡng"));
            yield return null;
            yield return null;
            Shot("p5b-1-event-locked-choice"); yield return null; yield return null;
            service.Events.Choose(service.Events.Active.Definition.Choices.Length - 1);
            yield return null;

            var customers = service.Config.Iconic.Customers;
            for (var i = 0; i < 9; i++) service.Affinity.Win(customers.First(c => c.Id == "co_mai"));
            for (var i = 0; i < 4; i++) service.Affinity.Win(customers.First(c => c.Id == "chu_tu"));
            service.StoryUnlocks.Clear(); // popup mở khoá có test riêng; ở đây chỉ chụp Hồ sơ
            yield return OpenMenuItem("RegularsButton");
            yield return null;
            var rows = Object.FindObjectsByType<GuestProfileRow>(FindObjectsSortMode.None).Where(r => r.gameObject.activeInHierarchy).OrderByDescending(r => ((RectTransform)r.transform).anchoredPosition.y).ToArray();
            Assert.AreEqual(3, rows.Length, Where("3 thẻ khách"));
            for (var i = 0; i < rows.Length; i++)
            {
                Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click(rows[i].Button).Status, Where("chọn khách " + i));
                yield return null;
                Shot("p5-" + (5 + i) + "-profile-guest" + (i + 1)); yield return null; yield return null;
            }

            _step = "P5b cốt truyện";
            UiDriver.Click(rows[0].Button);
            yield return null;
            var player = Object.FindFirstObjectByType<StoryPlayerPopup>();
            Assert.IsFalse(player.IsOpen, Where("trình phát đóng trước khi bấm"));
            Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click(UiDriver.FindButtons("Story0").First()).Status, Where("bấm Xem lại đoạn 1"));
            yield return null;
            Assert.IsTrue(player.IsOpen, Where("hồ sơ phát visual novel"));
            yield return null;
            Shot("p5b-2-story-player"); yield return null; yield return null;
            UiDriver.Click(UiDriver.FindButtons("StoryPlayerRoot").First());
            yield return null;
            Assert.IsFalse(player.IsOpen, Where("hết đoạn một dòng thì đóng"));
        }

        private static readonly BindingFlags Flags = BindingFlags.NonPublic | BindingFlags.Instance;

        private static MiniGameFrame FrameOf(MonoBehaviour screen) => (MiniGameFrame)screen.GetType().GetField("_frame", Flags).GetValue(screen);

        // Khách `id` tới → bấm Giúp → bấm Chơi. `beforePlay` chạy khi popup giới thiệu đang mở (để chụp).
        private IEnumerator OpenMiniGame(RestaurantService service, IconicIntroPopup intro, string id, System.Action beforePlay = null)
        {
            service.Iconic.Spawn(id);
            yield return null;
            yield return null;
            Assert.AreEqual(id, service.Iconic.Guests[0].Definition.Id, Where("khách tới"));
            Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click(UiDriver.FindButtons("HelpButton_PH_140x56").First()).Status, Where("bấm Giúp"));
            yield return null;
            Assert.IsTrue(intro.IsOpen, Where("popup giới thiệu mở"));
            if (beforePlay != null)
            {
                yield return null;
                beforePlay();
                yield return null;
            }
            UiDriver.Click(IconicButton(intro, "PlayButton"));
            yield return null;
        }

        private static void Shot(string name) =>
            Assert.IsFalse(ScreenCapture1080.Capture(name + ".png").StartsWith("ERROR"), name);

        // Popup và màn Lật hình giữ _root riêng (không phải con của object mang script): lấy nút theo _root.
        private static Button IconicButton(MonoBehaviour view, string name)
        {
            var root = (GameObject)view.GetType().GetField("_root", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(view);
            var button = UiDriver.FindButtons(name).FirstOrDefault(b => b.transform.IsChildOf(root.transform));
            Assert.IsNotNull(button, $"không có nút {name} dưới {root.name} (active={root.activeInHierarchy}). Đang hiện: {UiDriver.DescribeVisibleButtons()}");
            return button;
        }

        private IEnumerator BootToLobby()
        {
            SceneManager.LoadScene("Boot");
            yield return WaitForScene(TitleView.TitleScene);
            yield return TitleDriver.TapToEnter(ButtonTimeout);
            yield return WaitForScene("Restaurant");
        }

        // Review Focus 3: chạm Tiêu đề hai lần liền thì Restaurant chỉ nạp một lần; đổi ngôn ngữ nạp thẳng Restaurant, không qua Tiêu đề.
        [UnityTest, Timeout(180000)]
        public IEnumerator Title_TapEntersLobby()
        {
            _step = "T1 Boot → Tiêu đề";
            SceneManager.LoadScene("Boot");
            yield return WaitForScene(TitleView.TitleScene);
            Assert.AreEqual(0, Object.FindObjectsByType<HubNav>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, Where("Tiêu đề chưa có Lobby"));
            Assert.AreEqual("Touch to start", GameObject.Find("TapHint").GetComponent<Text>().text, Where("game mới: tiếng Anh"));
            // VersionText user để ẩn; view vẫn ghi số phiên bản (spec 2026-12-16 5.3).
            var version = Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(t => t.name == "VersionText");
            StringAssert.Contains(Application.version, version.text, Where("số phiên bản"));

            _step = "T1b ảnh Tiêu đề";
            yield return null;
            yield return null;
            var shotEn = ScreenCapture1080.Capture("hubc-title-en.png");
            Assert.IsFalse(shotEn.StartsWith("ERROR", StringComparison.Ordinal), Where(shotEn));
            GameLanguage.Current = Language.Vi;
            yield return ReloadTitle();
            yield return null;
            var shotVi = ScreenCapture1080.Capture("hubc-title.png");
            Assert.IsFalse(shotVi.StartsWith("ERROR", StringComparison.Ordinal), Where(shotVi));
            GameLanguage.Current = Language.En;

            _step = "T2 chạm hai lần";
            var loads = new List<string>();
            void OnLoaded(Scene scene, LoadSceneMode mode) => loads.Add(scene.name);
            SceneManager.sceneLoaded += OnLoaded;
            try
            {
                yield return WaitForButtonStep("TapArea");
                Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click("TapArea").Status, Where("chạm lần 1: hộp lần đầu"));
                yield return null;
                yield return null;
                Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click("FirstRunGuestBtn_PH_480x90").Status, Where("bấm Khách"));
                Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click("TapArea").Status, Where("chạm lần nữa cùng khung"));
                yield return null;
                var third = UiDriver.Click("TapArea");
                Assert.IsTrue(third.Status == ClickStatus.Clicked || third.Status == ClickStatus.NotFound, Where($"chạm lần 3 khung kế: {third}"));
                yield return WaitForScene("Restaurant");
                for (var i = 0; i < 5; i++) yield return null;

                Assert.AreEqual(1, loads.Count(n => n == "Restaurant"), Where($"Restaurant nạp {loads.Count(n => n == "Restaurant")} lần: {string.Join(",", loads)}"));
                Assert.AreEqual(1, Object.FindObjectsByType<HubNav>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, Where("đúng một HubNav"));

                _step = "T3 đổi ngôn ngữ không qua Tiêu đề";
                loads.Clear();
                var oldHub = Object.FindFirstObjectByType<HubNav>();
                yield return ClickWhenReady("NavTabMenu_PH_320x120");
                yield return ClickWhenReady("MenuLanguageBtn_PH_700x100");
                yield return WaitForNewHub(oldHub);
                CollectionAssert.DoesNotContain(loads, TitleView.TitleScene, Where("đổi ngôn ngữ không được nạp Tiêu đề"));
                Assert.AreEqual("Restaurant", SceneManager.GetActiveScene().name, Where("vẫn ở Lobby"));
            }
            finally
            {
                SceneManager.sceneLoaded -= OnLoaded;
            }
        }

        // --- Online đợt 1: Tiêu đề kết nối, hộp mạng (OnlineOverlay).

        private const string OnlineRetry = "OnlineRetryBtn_PH_340x110";

        // Gem và thể lực do server giữ (spec con 4.3): test đổi chúng ở server trong bộ nhớ rồi áp vào session như một lệnh vừa xong.
        private static void ServerGem(GameSession session, long amount)
        {
            var server = (LocalGameServer)ServiceLocator.Get<IGameServer>();
            server.State.Gem += amount;
            session.ApplyServerState(server.State);
        }

        private static void ServerCoin(GameSession session, long amount)
        {
            var server = (LocalGameServer)ServiceLocator.Get<IGameServer>();
            server.State.Coin += amount;
            session.ApplyServerState(server.State);
        }

        private static void ServerExp(long amount)
        {
            var server = (LocalGameServer)ServiceLocator.Get<IGameServer>();
            server.State.PlayerExp += amount;
            Object.FindFirstObjectByType<GameBootstrap>().Session.ApplyServerState(server.State);
        }

        // Mảnh nhân vật do server giữ: cộng ở server trong bộ nhớ rồi áp vào session (lệnh nâng sao kiểm mảnh ở server).
        private static void ServerFragments(GameSession session, string id, long amount)
        {
            var server = (LocalGameServer)ServiceLocator.Get<IGameServer>();
            // Mảnh là Item nhóm Fragment (Kattery v2, spec Item 5.1).
            var itemId = session.Roster.FragmentItemOf(id);
            var list = server.State.Items;
            var index = list.FindIndex(i => i.Id == itemId);
            var total = (index < 0 ? 0 : list[index].Count) + amount;
            var entry = new ItemCount(itemId, total);
            if (index < 0) list.Add(entry);
            else list[index] = entry;
            session.ApplyServerState(server.State);
        }

        private static void ServerStamina(GameSession session, int current)
        {
            var server = (LocalGameServer)ServiceLocator.Get<IGameServer>();
            var full = current >= ServiceLocator.Get<CombatService>().Stamina.Max;
            server.State.Stamina = new StaminaState { Current = current, AnchorUtcTicks = full ? 0 : System.DateTime.UtcNow.Ticks };
            session.ApplyServerState(server.State);
        }

        private static string OnlineTitleText() => GameObject.Find("OnlineTitle")?.GetComponent<Text>().text;

        private IEnumerator ReloadTitle()
        {
            var old = Object.FindFirstObjectByType<TitleView>();
            SceneManager.LoadScene(TitleView.TitleScene);
            while (Object.FindFirstObjectByType<TitleView>() == null || Object.FindFirstObjectByType<TitleView>() == old) yield return null;
            yield return null;
        }

        private static PlayerSave ServerSave(LocalGameServer server) => JsonUtility.FromJson<PlayerSave>(server.StoredSave);

        // Server giả hoàn tất mọi lệnh ngay, nên lệnh async của game đã xong khi trả về.
        private OnlineStatus Done(System.Threading.Tasks.Task<OnlineStatus> task)
        {
            Assert.IsTrue(task.IsCompleted, Where("lệnh chưa xong với server giả"));
            return task.Result;
        }

        // Review Focus 2: Reset lúc mất mạng không xoá gì, hộp Mất kết nối hiện; Thử lại thì Reset chạy đúng một lần.
        [UnityTest, Timeout(180000)]
        public IEnumerator Hub_Reset_Offline_ShowsBoxThenResetsOnce()
        {
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var newCoins = session.Wallet.Get(CurrencyType.Coin);
            ServerCoin(session, 7);
            Assert.IsTrue(session.Persist(), Where("ghi bản đệm"));
            var resets = 0;
            session.ResetCompleted += () => resets++;

            _step = "O1 mất mạng, Reset → Xoá hết";
            _server.FailNextOn(nameof(IGameServer.ResetPlayerAsync), OnlineStatus.NetworkError);
            yield return ClickWhenReady("NavTabMenu_PH_320x120");
            yield return ClickWhenReady("MenuResetBtn_PH_700x100");
            yield return ClickWhenReady("ResetYesBtn_PH_340x110");
            Assert.IsTrue(OnlineOverlay.IsShown, Where("hộp Mất kết nối"));
            Assert.AreEqual(UiText.Get("online.lost_title"), OnlineTitleText(), Where("chữ hộp"));
            Assert.AreEqual(newCoins + 7, session.Wallet.Get(CurrencyType.Coin), Where("Coin còn"));
            Assert.AreEqual(newCoins + 7, new Wallet(new SaveService(_savePath).Load()).Get(CurrencyType.Coin), Where("bản đệm còn"));
            Assert.AreEqual(0, resets, Where("chưa reset"));

            _step = "O2 có mạng, Thử lại";
            var oldHub = Object.FindFirstObjectByType<HubNav>();
            yield return ClickWhenReady(OnlineRetry);
            yield return WaitForNewHub(oldHub);
            Assert.IsFalse(OnlineOverlay.IsShown, Where("hộp đóng"));
            Assert.AreEqual(1, resets, Where("ResetCompleted đúng một lần"));
            Assert.AreEqual(newCoins, session.Wallet.Get(CurrencyType.Coin), Where("game mới"));
            Assert.AreEqual(newCoins, _server.State.Coin, Where("server có game mới"));
        }

        // Xoá tài khoản: Huỷ thì không đổi gì; Xoá → về Tiêu đề; chạm → người chơi mới, game mới.
        [UnityTest, Timeout(180000)]
        public IEnumerator Hub_Menu_DeleteAccount_ReturnsToTitleAsNewGame()
        {
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var newCoins = session.Wallet.Get(CurrencyType.Coin);
            ServerCoin(session, 7);
            Assert.IsTrue(session.Persist(), Where("ghi bản đệm"));
            var oldId = _server.PlayerId;

            _step = "X1 Xoá tài khoản → Huỷ";
            yield return ClickWhenReady("NavTabMenu_PH_320x120");
            yield return ClickWhenReady("MenuDeleteAccountBtn_PH_700x100");
            Assert.AreEqual(1, UiDriver.FindButtons("DeleteYesBtn_PH_340x110").Count, Where("hộp xác nhận hiện"));
            yield return ClickWhenReady("DeleteNoBtn_PH_340x110");
            yield return WaitPopupHidden();
            Assert.AreEqual(0, UiDriver.FindButtons("DeleteYesBtn_PH_340x110").Count, Where("Huỷ đóng hộp"));
            Assert.AreEqual(oldId, _server.PlayerId, Where("Huỷ không xoá"));
            Assert.AreEqual(newCoins + 7, session.Wallet.Get(CurrencyType.Coin), Where("Huỷ không đổi gì"));

            _step = "X2 Xoá tài khoản → Xoá";
            yield return ClickWhenReady("MenuDeleteAccountBtn_PH_700x100");
            yield return ClickWhenReady("DeleteYesBtn_PH_340x110");
            yield return WaitForScene(TitleView.TitleScene);
            Assert.IsFalse(ServiceLocator.Get<IGameStarter>().IsStarted, Where("session đã bỏ"));
            Assert.IsNull(_server.StoredSave, Where("server không còn save"));
            Assert.IsNull(new SaveService(_savePath).Load(), Where("bản đệm đã xoá"));

            _step = "X3 chạm → người chơi mới";
            yield return TitleDriver.TapToEnter(ButtonTimeout);
            yield return WaitForScene("Restaurant");
            Assert.AreNotEqual("", _server.PlayerId, Where("đã đăng nhập lại"));
            Assert.AreNotEqual(oldId, _server.PlayerId, Where("ID mới"));
            var fresh = Object.FindFirstObjectByType<GameBootstrap>().Session;
            Assert.IsTrue(fresh.IsNewGame, Where("game mới"));
            Assert.AreEqual(newCoins, fresh.Wallet.Get(CurrencyType.Coin), Where("Coin game mới"));
        }

        // Review Focus 1 và 4: lỗi ở từng bước thì Thử lại chạy tiếp từ bước đó; chạm thêm hay Thử lại hai lần chỉ dựng session một lần.
        [UnityTest, Timeout(180000)]
        public IEnumerator Title_ConnectFailsAtEachStep_RetryEntersOnce()
        {
            _step = "C0 server đã có save";
            _server.Seed(JsonUtility.ToJson(new PlayerSave { PlayerName = "seeded" }));
            SceneManager.LoadScene("Boot");
            yield return WaitForScene(TitleView.TitleScene);
            var loads = new List<string>();
            void OnLoaded(Scene scene, LoadSceneMode mode) => loads.Add(scene.name);
            SceneManager.sceneLoaded += OnLoaded;
            try
            {
                var failedTitle = UiText.Get("online.connect_failed_title");

                _step = "C1 đăng nhập lỗi";
                _server.FailNextOn(nameof(IGameServer.SignInAsync), OnlineStatus.NetworkError);
                yield return TitleDriver.TapToEnter(ButtonTimeout);
                Assert.IsTrue(OnlineOverlay.IsShown, Where("hộp Không kết nối được"));
                Assert.AreEqual(failedTitle, OnlineTitleText(), Where("chữ hộp"));
                Assert.AreEqual(ClickStatus.Blocked, UiDriver.Click("TapArea").Status, Where("hộp chặn chạm Tiêu đề"));
                Assert.AreEqual("", _server.PlayerId, Where("chưa đăng nhập"));
                Assert.AreEqual(0, _server.BootstrapCalls, Where("chưa gọi Bootstrap"));

                _step = "C2 Bootstrap lỗi";
                _server.FailNextOn(nameof(IGameServer.BootstrapAsync), OnlineStatus.NetworkError);
                yield return ClickWhenReady(OnlineRetry);
                Assert.IsTrue(OnlineOverlay.IsShown, Where("hộp hiện lại"));
                Assert.AreEqual(failedTitle, OnlineTitleText(), Where("chữ hộp"));
                var playerId = _server.PlayerId;
                Assert.AreNotEqual("", playerId, Where("đã đăng nhập"));
                Assert.AreEqual(1, _server.BootstrapCalls, Where("Bootstrap một lần (lỗi)"));

                _step = "C3 tải save lỗi";
                _server.FailNextOn(nameof(IGameServer.LoadSaveAsync), OnlineStatus.NetworkError);
                yield return ClickWhenReady(OnlineRetry);
                Assert.IsTrue(OnlineOverlay.IsShown, Where("hộp hiện lại"));
                Assert.AreEqual(2, _server.BootstrapCalls, Where("Bootstrap gọi lại sau lần lỗi"));
                Assert.AreEqual(playerId, _server.PlayerId, Where("không đăng nhập lại thành người chơi mới"));

                _step = "C4 Thử lại hai lần liền, chạm Tiêu đề khi đang kết nối";
                _server.LoadGate = new System.Threading.Tasks.TaskCompletionSource<bool>();
                Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click(OnlineRetry).Status, Where("Thử lại lần 1"));
                Assert.AreNotEqual(ClickStatus.Clicked, UiDriver.Click(OnlineRetry).Status, Where("Thử lại lần 2: hộp đã đóng"));
                Assert.AreEqual(UiText.Get("online.connecting"), GameObject.Find("TapHint").GetComponent<Text>().text, Where("Đang kết nối…"));
                Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click("TapArea").Status, Where("chạm khi đang kết nối"));
                Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click("TapArea").Status, Where("chạm lần nữa"));
                yield return null;
                Assert.AreEqual(0, loads.Count(n => n == "Restaurant"), Where("chưa vào khi save chưa tải xong"));
                _server.LoadGate.SetResult(true);
                _server.LoadGate = null;
                yield return WaitForScene("Restaurant");
                for (var i = 0; i < 5; i++) yield return null;

                Assert.AreEqual(1, loads.Count(n => n == "Restaurant"), Where($"Restaurant nạp {loads.Count(n => n == "Restaurant")} lần: {string.Join(",", loads)}"));
                Assert.AreEqual(1, Object.FindObjectsByType<HubNav>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length, Where("đúng một HubNav"));
                Assert.AreEqual(3, _server.BootstrapCalls, Where("tải save lỗi thì lấy lại cả state, đúng một lần"));
                Assert.AreEqual(playerId, _server.PlayerId, Where("cùng người chơi"));
                Assert.IsFalse(OnlineOverlay.IsShown, Where("hộp đóng"));
                var save = Object.FindFirstObjectByType<GameBootstrap>().Session.Save;
                Assert.AreEqual("seeded", save.PlayerName, Where("dùng save trên server"));
                Assert.AreEqual(LoadNewGameConfig().StarterCharacters.Length, save.OwnedCharacterIds.Count, Where("server phát bù đủ mèo khởi đầu cho tài khoản cũ (spec Trận cờ 3.3)"));
            }
            finally
            {
                SceneManager.sceneLoaded -= OnLoaded;
            }
        }

        // Đẩy save lỗi liên tục 30 giây: hộp Mất kết nối chặn mọi chạm; có mạng lại thì Thử lại đẩy bản mới và đóng hộp.
        [UnityTest, Timeout(180000)]
        public IEnumerator Hub_ConnectionLost_BoxBlocksThenRetry()
        {
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var sync = ServiceLocator.Get<CloudSync>();

            _step = "L1 mất mạng, đổi save, tua 31 giây";
            _server.FailNext(OnlineStatus.NetworkError, 100);
            session.Save.DemoCapNoticeSeen = true; // phần save máy giữ (Coin không còn nằm trong bản đẩy)
            Assert.IsTrue(session.Persist(), Where("ghi bản đệm"));
            sync.Tick(CloudSync.DebounceSeconds);
            sync.Tick(CloudSync.LostAfterSeconds - CloudSync.DebounceSeconds + 1f);
            yield return null;
            Assert.IsTrue(OnlineOverlay.IsShown, Where("hộp Mất kết nối"));
            Assert.AreEqual(UiText.Get("online.lost_title"), OnlineTitleText(), Where("chữ hộp"));

            _step = "L2 hộp chặn thanh dưới";
            var hub = Object.FindFirstObjectByType<HubNav>();
            var tab = hub.State.Current;
            Assert.AreEqual(ClickStatus.Blocked, UiDriver.Click("NavTabGacha_PH_320x120").Status, Where("ô Gacha bị che"));
            Assert.AreEqual(tab, hub.State.Current, Where("panel không đổi"));

            _step = "L3 có mạng, Thử lại";
            _server.FailNext(OnlineStatus.Ok, 0);
            yield return ClickWhenReady(OnlineRetry);
            yield return null;
            Assert.IsFalse(OnlineOverlay.IsShown, Where("hộp đóng"));
            Assert.IsTrue(ServerSave(_server).DemoCapNoticeSeen, Where("server có bản mới"));
        }

        // Quán cũ (spec Item 7.6): khách trả tiền → HUD tăng ngay, tạm dừng app → server cộng đúng số đó, một lần.
        [UnityTest, Timeout(180000)]
        public IEnumerator Restaurant_CustomersPay_CoinReachesServer()
        {
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var before = _server.State.Coin;

            _step = "RC1 chờ khách trả tiền";
            var end = Time.realtimeSinceStartup + 90f;
            var runner = Object.FindFirstObjectByType<RestaurantRunner>();
            try
            {
                while (session.Wallet.PendingCoin <= 0 && Time.realtimeSinceStartup < end) yield return null;
                runner.enabled = false; // không ai trả thêm trong lúc so số
                var earned = session.Wallet.PendingCoin;
                Assert.Greater(earned, 0, Where("phải có khách trả tiền"));
                var shown = session.Wallet.Get(CurrencyType.Coin);
                Assert.AreEqual(_server.State.Coin + earned, shown, Where("HUD = server + chờ gửi"));

                _step = "RC2 tạm dừng app → báo server";
                Object.FindFirstObjectByType<GameBootstrap>().SendMessage("OnApplicationPause", true);
                for (var i = 0; i < 30 && session.Wallet.PendingCoin > 0; i++) yield return null;
                Assert.AreEqual(0, session.Wallet.PendingCoin, Where("đã gửi hết"));
                Assert.AreEqual(shown, _server.State.Coin, Where("server cộng đủ, một lần"));
                Assert.Greater(_server.State.Coin, before, Where("Coin server tăng"));
                Assert.AreEqual(shown, session.Wallet.Get(CurrencyType.Coin), Where("số hiện không đổi khi gửi xong"));
            }
            finally
            {
                runner.enabled = true;
            }
        }

        // Máy khác ghi save: hộp Tài khoản đang dùng ở máy khác; Về màn Tiêu đề bỏ thay đổi chưa đẩy, chạm lại thì lấy bản trên server.
        [UnityTest, Timeout(180000)]
        public IEnumerator OtherDevice_ReturnsToTitle()
        {
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var sync = ServiceLocator.Get<CloudSync>();
            var flush = sync.FlushAsync();
            while (!flush.IsCompleted) yield return null;
            var serverCoins = _server.State.Coin;

            _step = "D1 máy khác, đổi save, tua 5 giây";
            _server.SimulateOtherDevice();
            session.Save.DemoCapNoticeSeen = true;
            session.Wallet.AddPendingCoin(7);
            Assert.IsTrue(session.Persist(), Where("ghi bản đệm"));
            sync.Tick(CloudSync.DebounceSeconds);
            yield return null;
            Assert.IsTrue(OnlineOverlay.IsShown, Where("hộp máy khác"));
            Assert.AreEqual(UiText.Get("online.other_device_title"), OnlineTitleText(), Where("chữ hộp"));

            _step = "D2 Về màn Tiêu đề";
            yield return ClickWhenReady(OnlineRetry);
            yield return WaitForScene(TitleView.TitleScene);
            Assert.IsFalse(ServiceLocator.Get<IGameStarter>().IsStarted, Where("session đã bỏ"));
            Assert.IsFalse(OnlineOverlay.IsShown, Where("hộp đóng"));

            _step = "D3 chạm vào lại";
            yield return TitleDriver.TapToEnter(ButtonTimeout);
            yield return WaitForScene("Restaurant");
            var again = Object.FindFirstObjectByType<GameBootstrap>().Session;
            Assert.AreEqual(serverCoins, again.Wallet.Get(CurrencyType.Coin), Where("Coin là bản trên server, Coin chờ của phiên cũ đã bỏ"));
            Assert.IsFalse(again.Save.DemoCapNoticeSeen, Where("save là bản trên server"));
        }

        // Review O1 mục 4: Xoá tài khoản lỗi server (không phải mạng) → dòng báo lỗi ở Menu; không mở hộp Mất kết nối chỉ có nút Thử lại,
        // vì module lỗi mãi thì hộp đó kẹt vòng.
        [UnityTest, Timeout(180000)]
        public IEnumerator Hub_Menu_DeleteAccount_ServerError_ShowsError_NoRetryLoop()
        {
            yield return BootToLobby();
            var oldId = _server.PlayerId;

            _step = "E1 lỗi server, Xoá tài khoản → Xoá";
            _server.FailNextOn(nameof(IGameServer.DeleteAccountAsync), OnlineStatus.ServerError);
            yield return ClickWhenReady("NavTabMenu_PH_320x120");
            yield return ClickWhenReady("MenuDeleteAccountBtn_PH_700x100");
            yield return ClickWhenReady("DeleteYesBtn_PH_340x110");
            Assert.IsFalse(OnlineOverlay.IsShown, Where("không mở hộp Mất kết nối"));
            Assert.AreEqual(MenuViewText.DeleteFailed(), GameObject.Find("MenuStatus").GetComponent<Text>().text, Where("dòng báo lỗi"));
            Assert.AreEqual(1, UiDriver.FindButtons("MenuDeleteAccountBtn_PH_700x100").Count, Where("Menu còn mở"));
            Assert.AreEqual(oldId, _server.PlayerId, Where("tài khoản còn"));
        }

        // Review O1 mục 5: hộp Thử lại của Reset không bị sự kiện đẩy save chung (Lost, Restored) đổi nút hay đóng mất.
        [UnityTest, Timeout(180000)]
        public IEnumerator Hub_Reset_Offline_SyncLostDoesNotTakeOverRetry()
        {
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var sync = ServiceLocator.Get<CloudSync>();
            var newCoins = session.Wallet.Get(CurrencyType.Coin);
            var resets = 0;
            session.ResetCompleted += () => resets++;

            _step = "R1 mất mạng, đổi save, Reset → Xoá hết";
            _server.FailNext(OnlineStatus.NetworkError, 100);
            session.Wallet.AddPendingCoin(7);
            Assert.IsTrue(session.Persist(), Where("ghi bản đệm"));
            yield return ClickWhenReady("NavTabMenu_PH_320x120");
            yield return ClickWhenReady("MenuResetBtn_PH_700x100");
            yield return ClickWhenReady("ResetYesBtn_PH_340x110");
            Assert.IsTrue(OnlineOverlay.IsShown, Where("hộp Mất kết nối của Reset"));
            Assert.AreEqual(0, resets, Where("chưa reset"));

            // O2-d: Reset mất mạng có thể đã xoá trên server mà trả lời mất, nên đẩy save dừng tới khi Thử lại xong
            // (đẩy save cũ lúc này sẽ dựng lại dữ liệu vừa Reset): CloudSync không đẩy, không báo Lost, hộp Thử lại ở yên.
            _step = "R2 chờ quá 30 giây, đẩy save đã dừng";
            sync.Tick(CloudSync.DebounceSeconds);
            sync.Tick(CloudSync.LostAfterSeconds);
            yield return null;
            Assert.IsFalse(sync.IsLost, Where("CloudSync dừng nên không báo mất kết nối"));
            Assert.IsTrue(OnlineOverlay.IsShown, Where("hộp còn"));

            _step = "R3 có mạng, Thử lại";
            _server.FailNext(OnlineStatus.Ok, 0);
            var oldHub = Object.FindFirstObjectByType<HubNav>();
            yield return ClickWhenReady(OnlineRetry);
            yield return WaitForNewHub(oldHub);
            Assert.AreEqual(1, resets, Where("Thử lại chạy Reset"));
            Assert.IsFalse(OnlineOverlay.IsShown, Where("hộp đóng"));
            Assert.AreEqual(newCoins, session.Wallet.Get(CurrencyType.Coin), Where("game mới"));
        }

        private IEnumerator WaitForButtonStep(string name)
        {
            var inner = UiDriver.WaitForButton(name, ButtonTimeout);
            while (true)
            {
                try
                {
                    if (!inner.MoveNext()) yield break;
                }
                catch (TimeoutException e)
                {
                    Assert.Fail(Where(e.Message));
                }
                yield return inner.Current;
            }
        }

        // Bấm Bỏ qua khi được phép, chờ tới khi trang Total hiện.
        private IEnumerator WaitForGachaTotal()
        {
            var deadline = Time.realtimeSinceStartup + 60f;
            while (!FindAny("TotalRoot").activeInHierarchy)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, Where("trang Total không hiện sau 60 giây"));
                if (FindAny("SkipButton").activeSelf) UiDriver.Click("SkipButton");
                yield return null;
            }
        }

        // Khách đến quán có thể mở sự kiện ngẫu nhiên (20%) và popup chặn cú bấm; test không liên quan thì chọn mặc định cho đóng.
        private static void DismissRandomEvent()
        {
            EventDirector events;
            try { events = ServiceLocator.Get<RestaurantService>().Events; }
            catch (InvalidOperationException) { return; }
            if (events?.Active != null) events.Choose(events.Active.Definition.Choices.Length - 1);
        }

        private IEnumerator ClickWhenReady(string name)
        {
            yield return WaitForButtonStep(name);
            DismissRandomEvent();
            var result = UiDriver.Click(name);
            Assert.AreEqual(ClickStatus.Clicked, result.Status, Where(result.ToString()));
            yield return null; // cho UI xử lý cú bấm
        }

        private static NewGameConfig LoadNewGameConfig()
        {
#if UNITY_EDITOR
            var guid = UnityEditor.AssetDatabase.FindAssets("t:NewGameConfig").Single();
            return UnityEditor.AssetDatabase.LoadAssetAtPath<NewGameConfig>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
#else
            throw new NotSupportedException("Smoke test chỉ chạy trong Editor.");
#endif
        }

        // Băm mọi file save.json* thật (không có thì băm rỗng) để TearDown biết test có chạm vào save thật không.
        private static string HashRealSave()
        {
            var dir = Application.persistentDataPath;
            var files = Directory.Exists(dir)
                ? Directory.GetFiles(dir).Where(f =>
                {
                    var n = Path.GetFileName(f);
                    return n == "save.json" || n.StartsWith("save.json.", StringComparison.Ordinal);
                }).OrderBy(f => f, StringComparer.Ordinal).ToArray()
                : new string[0];
            using var sha = SHA256.Create();
            foreach (var f in files)
            {
                var name = System.Text.Encoding.UTF8.GetBytes(Path.GetFileName(f));
                sha.TransformBlock(name, 0, name.Length, null, 0);
                var bytes = File.ReadAllBytes(f);
                sha.TransformBlock(bytes, 0, bytes.Length, null, 0);
            }
            sha.TransformFinalBlock(new byte[0], 0, 0);
            return BitConverter.ToString(sha.Hash);
        }

        // Quay miễn phí (spec đợt 3 8.4): nút ×1 đổi thành Quay miễn phí, quay không tốn Gem, rồi nút ×1 lại có giá.
        [UnityTest, Timeout(180000)]
        public IEnumerator Gacha_FreePullButton_ThenBackToPaid()
        {
            _step = "G1 Gacha: nút Quay miễn phí";
            yield return BootToLobby();
            var wallet = ServiceLocator.Get<Wallet>();
            yield return ClickWhenReady("NavTabGacha_PH_320x120");
            var single = UiDriver.FindButtons("SingleButton").Single();
            Assert.AreEqual(UiText.Get("gacha.free_pull"), single.GetComponentInChildren<Text>().text, Where("còn lượt hôm nay: nút ×1 là Quay miễn phí"));
            Assert.IsTrue(GameObject.Find("FreeLeftText_PH_300x50") != null, Where("nhãn Còn 1 lượt miễn phí phải hiện"));
            var gem = wallet.Get(CurrencyType.Gem);

            _step = "G2 bấm Quay miễn phí";
            yield return ClickWhenReady("SingleButton");
            yield return null;
            Assert.AreEqual(gem, wallet.Get(CurrencyType.Gem), Where("quay miễn phí không tốn Gem"));
            typeof(GachaView).GetMethod("Dismiss", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(Object.FindFirstObjectByType<GachaView>(), null);
            yield return null;

            _step = "G3 nút ×1 trở lại có giá";
            single = UiDriver.FindButtons("SingleButton").Single();
            StringAssert.Contains("Gem", single.GetComponentInChildren<Text>().text, Where("hết lượt: nút ×1 có giá Gem"));
            Assert.AreNotEqual(UiText.Get("gacha.free_pull"), single.GetComponentInChildren<Text>().text);
            Assert.IsNull(GameObject.Find("FreeLeftText_PH_300x50"), Where("hết lượt: nhãn tắt"));
        }

        private static string ChapterTitleText() => GameObject.Find("ChapterTitle_PH").GetComponent<Text>().text;

        // Nhiều chương (spec 9, PlayMode a): mở lần đầu ở chapter 1, ▶ sang chapter khoá hiện "???" và ô khoá, ▶ tiếp mờ, ◀ về được. Bấm bằng raycast thật (L-036).
        [UnityTest, Timeout(180000)]
        public IEnumerator ChapterMap_Arrows_LockedChapterShowsUnknown()
        {
            _step = "C1 mở Bản đồ lần đầu";
            yield return BootToLobby();
            var chapters = ServiceLocator.Get<CombatService>().Chapters;
            yield return ClickWhenReady("NavTabStages_PH_320x120");
            yield return ClickWhenReady("ModeMain_PH_820x560");
            yield return WaitForButtonStep("ChapterNext_PH_88x88");
            Assert.AreEqual(chapters.Get(0).Title, ChapterTitleText(), Where("game mới mở ở chapter 1"));
            Assert.AreEqual(ClickStatus.NotInteractable, UiDriver.Click("ChapterPrev_PH_88x88").Status, Where("◀ mờ ở chapter đầu"));
            Assert.IsNull(GameObject.Find("ChapterLockedPanel_PH"), Where("chapter 1 mở: không có ô khoá"));

            _step = "C2 ▶ sang chapter khoá";
            yield return ClickWhenReady("ChapterNext_PH_88x88");
            yield return null;
            Assert.AreEqual(UiText.Get("chapter.locked_title"), ChapterTitleText(), Where("chapter khoá hiện ???"));
            Assert.IsNotNull(GameObject.Find("ChapterLockedPanel_PH"), Where("ô khoá phải hiện"));
            Assert.IsNull(GameObject.Find("Node0"), Where("chapter khoá không dựng nút"));
            Assert.AreEqual(ClickStatus.NotInteractable, UiDriver.Click("ChapterNext_PH_88x88").Status, Where("▶ mờ ở chapter khoá đầu tiên"));

            _step = "C3 ◀ về";
            yield return ClickWhenReady("ChapterPrev_PH_88x88");
            yield return null;
            Assert.AreEqual(chapters.Get(0).Title, ChapterTitleText(), Where("◀ về chapter 1"));
            Assert.IsNotNull(GameObject.Find("Node0"), Where("chapter 1 có nút"));
        }

        // Nhiều chương (PlayMode b): clear chapter 1 thì Bản đồ mở chapter 2 đủ nút; clear tới hết chapter 2 thì mở chapter 3; vào trận chapter 2 (chơi lại) rồi về thì Bản đồ ở chapter 2, không phải chapter mặc định.
        [UnityTest, Timeout(180000)]
        public IEnumerator ChapterMap_ClearChapter1_OpensChapter2_BackFromBattleKeepsChapter()
        {
            _step = "D1 clear chapter 1";
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var combat = ServiceLocator.Get<CombatService>();
            var chapters = combat.Chapters;
            // Thắng thật đã có ở FullLoop; ở đây chỉ cần trạng thái đã clear để đo Bản đồ.
            var server = (LocalGameServer)ServiceLocator.Get<IGameServer>(); // server là nguồn thật: EnterStage kiểm trên state của nó
            foreach (var stage in chapters.Stages(0)) server.State.ClearedStages.Add(stage.Id);
            session.ApplyServerState(server.State);
            yield return ClickWhenReady("NavTabStages_PH_320x120");
            yield return ClickWhenReady("ModeMain_PH_820x560");
            // Demo có 2 chương: chương 2 là chương cuối nên chỉ có ◀.
            yield return WaitForButtonStep("ChapterPrev_PH_88x88");
            Assert.AreEqual(chapters.Get(1).Title, ChapterTitleText(), Where("chapter 1 clear: mở chapter 2"));
            for (var i = 0; i < chapters.Stages(1).Count; i++) Assert.IsNotNull(GameObject.Find("Node" + i), Where($"chapter 2 thiếu Node{i}"));

            _step = "D2 clear tới hết chapter 2, mở lại Bản đồ";
            foreach (var stage in chapters.Stages(1)) server.State.ClearedStages.Add(stage.Id);
            session.ApplyServerState(server.State);
            yield return ClickWhenReady("BackButton");
            yield return ClickWhenReady("ModeMain_PH_820x560");
            yield return null;
            Assert.AreEqual(chapters.Get(1).Title, ChapterTitleText(), Where("hết chương cuối: mở lại ở chương cuối"));
            yield return ClickWhenReady("ChapterPrev_PH_88x88");
            yield return null;
            Assert.AreEqual(chapters.Get(0).Title, ChapterTitleText(), Where("◀ về chapter 1"));
            yield return ClickWhenReady("ChapterNext_PH_88x88");
            yield return null;
            Assert.AreEqual(chapters.Get(1).Title, ChapterTitleText(), Where("▶ về chapter 2"));

            // Chương 2 chưa có quân địch nên chưa vào trận được: đánh chương 1, khi mặc định đang là chương 2.
            _step = "D3 vào trận chapter 1";
            yield return ClickWhenReady("ChapterPrev_PH_88x88");
            yield return null;
            var stage1 = chapters.Stages(0).First(st => st.Kind == StageKind.Battle);
            yield return ClickWhenReady("Node" + chapters.Stages(0).ToList().IndexOf(stage1));
            yield return StartChess();

            _step = "D4 về Bản đồ";
            yield return LeaveChess();
            yield return WaitForButtonStep("ChapterNext_PH_88x88");
            Assert.AreEqual(chapters.Get(0).Title, ChapterTitleText(), Where("về từ Trận: Bản đồ ở chapter của màn vừa chơi (không phải chapter mặc định)"));
        }

        // Review nhánh: Wallet.Changed (vẽ lại Bản đồ) không được đặt lại vị trí cuộn người chơi đã kéo; chỉ mở/đổi chapter mới cuộn tới NEXT.
        [UnityTest, Timeout(180000)]
        public IEnumerator ChapterMap_WalletChanged_KeepsScrollPosition()
        {
            _step = "W1 mở Bản đồ";
            yield return BootToLobby();
            var wallet = ServiceLocator.Get<Wallet>();
            yield return ClickWhenReady("NavTabStages_PH_320x120");
            yield return ClickWhenReady("ModeMain_PH_820x560");
            yield return WaitForButtonStep("ChapterNext_PH_88x88");
            yield return null;
            var content = (RectTransform)GameObject.Find("MapScroll_PH").transform.Find("Map");
            var before = content.anchoredPosition;

            _step = "W2 kéo cuộn rồi đổi ví";
            var dragged = before + new Vector2(55f, 0f);
            content.anchoredPosition = dragged;
            wallet.NotifyChanged();
            yield return null;
            yield return null;
            Assert.AreEqual(dragged, content.anchoredPosition, Where("Wallet.Changed không được đặt lại vị trí cuộn"));

            _step = "W3 đổi chapter thì cuộn lại";
            yield return ClickWhenReady("ChapterNext_PH_88x88");
            yield return null;
            Assert.AreEqual(before, content.anchoredPosition, Where("đổi chapter đặt lại vị trí cuộn"));
        }

        // Không phải cổng: chỉ chạy khi đặt BDP_SHOT_DIR. Chụp Lobby, menu Quản lý, Cửa hàng, Kho, chế độ đặt ở 16:9, 16:10, 4:3 và đo khung/GC của Lobby và Cửa hàng.
        [UnityTest, Timeout(240000)]
        public IEnumerator Furniture_Screenshots_And_Perf()
        {
            var dir = Environment.GetEnvironmentVariable("BDP_SHOT_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("đặt BDP_SHOT_DIR để chụp ảnh và đo");
            var sizes = new[] { ("16x9", 1920, 1080), ("16x10", 1920, 1200), ("4x3", 1440, 1080), ("20x9", 2400, 1080) };
            IEnumerator Shots(string tag)
            {
                yield return null;
                yield return null;
                foreach (var (name, w, h) in sizes)
                {
                    var path = ScreenCapture1080.Capture($"furniture-{tag}-{name}.png", dir, w, h);
                    Assert.IsFalse(path.StartsWith("ERROR", StringComparison.Ordinal), Where(path));
                }
            }

            IEnumerator Measure(string label)
            {
                yield return new WaitForSecondsRealtime(1f);
                using var recorder = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame");
                yield return null;
                const int frames = 300;
                var samples = new long[frames];
                var start = Time.realtimeSinceStartup;
                for (var i = 0; i < frames; i++)
                {
                    yield return null;
                    samples[i] = recorder.LastValue;
                }

                var ms = (Time.realtimeSinceStartup - start) * 1000f / frames;
                Array.Sort(samples);
                Debug.Log($"[PERF] {label}: {ms:0.0} ms/frame, GC median {samples[frames / 2]} B, worst {samples[frames - 1]} B over {frames} frames");
            }

            _step = "S1 Lobby + menu";
            yield return BootToLobby();
            ServerCoin(Object.FindFirstObjectByType<GameBootstrap>().Session, 100000);
            var furniture = ServiceLocator.Get<RestaurantService>().Furniture;
            yield return Shots("lobby");
            yield return Measure("Lobby");
            yield return EnterBuildMode();
            yield return Shots("build-mode");
            yield return Measure("Xây dựng");

            _step = "S2 Cửa hàng";
            yield return ClickWhenReady("FurnitureShopButton");
            yield return Shots("shop");
            yield return Measure("Cửa hàng");

            _step = "S3 đặt";
            ClickDirect(FindAny("FurnitureShopRoot").transform.Find("Box/FurnitureCard0/SecondaryButton").GetComponent<Button>());
            yield return Shots("place");
            yield return ClickWhenReady("PlaceDoneButton");
            var buy = furniture.BuyAsync(FurnitureViewText.DecorItems(furniture.Catalog)[1].Id, place: false);
            yield return new WaitUntil(() => buy.IsCompleted);

            _step = "S4 Kho";
            yield return EnterBuildMode();
            yield return ClickWhenReady("FurnitureStorageButton");
            yield return Shots("storage");
        }

        // Không phải cổng: chỉ chạy khi đặt BDP_SHOT_DIR. Chụp Mail, Nhiệm vụ, Shop (Gacha) toàn màn ở 16:9, 16:10, 4:3, 20:9 và đo khung/GC.
        [UnityTest, Timeout(240000)]
        public IEnumerator FullScreenPages_Screenshots_And_Perf()
        {
            var dir = Environment.GetEnvironmentVariable("BDP_SHOT_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("đặt BDP_SHOT_DIR để chụp ảnh và đo");
            var sizes = new[] { ("16x9", 1920, 1080), ("16x10", 1920, 1200), ("4x3", 1440, 1080), ("20x9", 2400, 1080) };
            IEnumerator Shots(string tag)
            {
                yield return null;
                yield return null;
                foreach (var (name, w, h) in sizes)
                {
                    var path = ScreenCapture1080.Capture($"fullscreen-{tag}-{name}.png", dir, w, h);
                    Assert.IsFalse(path.StartsWith("ERROR", StringComparison.Ordinal), Where(path));
                }
            }

            IEnumerator Measure(string label)
            {
                yield return new WaitForSecondsRealtime(1f);
                using var recorder = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame");
                yield return null;
                const int frames = 300;
                var samples = new long[frames];
                var start = Time.realtimeSinceStartup;
                for (var i = 0; i < frames; i++)
                {
                    yield return null;
                    samples[i] = recorder.LastValue;
                }

                var ms = (Time.realtimeSinceStartup - start) * 1000f / frames;
                Array.Sort(samples);
                Debug.Log($"[PERF] {label}: {ms:0.0} ms/frame, GC median {samples[frames / 2]} B, worst {samples[frames - 1]} B over {frames} frames");
            }

            _step = "F1 Nhiệm vụ";
            yield return BootToLobby();
            yield return ClickWhenReady("HubRoundBtnMissions_PH_110x110");
            yield return Shots("missions");
            yield return Measure("Nhiệm vụ");
            CloseMissionsPage();
            yield return null;

            _step = "F2 Mail";
            yield return ClickWhenReady("HubRoundBtnMail_PH_110x110");
            yield return Shots("mail");
            yield return Measure("Mail");
            var mailRoot = FindAny("MailPageRoot").transform;
            UiDriver.Click(UiDriver.FindButtons("CloseButton").First(b => b.transform.IsChildOf(mailRoot)));
            yield return null;

            _step = "F3 Shop (Gacha)";
            yield return ClickWhenReady("NavTabGacha_PH_320x120");
            yield return Shots("gacha");
            yield return Measure("Shop (Gacha)");
        }

        // Không phải cổng: chỉ chạy khi đặt BDP_SHOT_DIR. Chụp thẻ nhân vật nhận (reveal), trang Total của Gacha và info nhân vật ở 4 tỉ lệ (kiểm căn giữa).
        [UnityTest, Timeout(240000)]
        public IEnumerator GachaReveal_CharacterDetail_Screenshots()
        {
            var dir = Environment.GetEnvironmentVariable("BDP_SHOT_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("đặt BDP_SHOT_DIR để chụp ảnh");
            var sizes = new[] { ("16x9", 1920, 1080), ("16x10", 1920, 1200), ("4x3", 1440, 1080), ("20x9", 2400, 1080) };
            IEnumerator Shots(string tag)
            {
                yield return null;
                yield return null;
                foreach (var (name, w, h) in sizes)
                {
                    var path = ScreenCapture1080.Capture($"center-{tag}-{name}.png", dir, w, h);
                    Assert.IsFalse(path.StartsWith("ERROR", StringComparison.Ordinal), Where(path));
                }
            }

            _step = "G1 reveal";
            yield return BootToLobby();
            ServerGem(Object.FindFirstObjectByType<GameBootstrap>().Session, 5000);
            yield return ClickWhenReady("NavTabGacha_PH_320x120");
            yield return ClickWhenReady("SingleButton");
            var deadline = Time.realtimeSinceStartup + 60f;
            while (!FindAny("RevealPanel").activeInHierarchy)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, Where("RevealPanel không hiện"));
                if (FindAny("SkipButton").activeSelf) UiDriver.Click("SkipButton");
                yield return null;
            }

            yield return new WaitForSecondsRealtime(1f);
            yield return Shots("reveal");

            _step = "G2 total";
            // Chạm màn để sang bước tiếp theo (Input System không có chuột trong test): gọi thẳng Tap của chuỗi rồi Enter.
            var reveal = Object.FindFirstObjectByType<GachaRevealView>();
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var sequence = (GachaRevealSequence)typeof(GachaRevealView).GetField("_sequence", flags).GetValue(reveal);
            if (sequence.Tap()) typeof(GachaRevealView).GetMethod("Enter", flags).Invoke(reveal, null);
            yield return WaitForGachaTotal();
            yield return Shots("total");
            yield return ClickWhenReady("TotalCancelButton");

            _step = "G3 info nhân vật";
            yield return ClickWhenReady("NavTabCharacters_PH_320x120");
            yield return ClickWhenReady("CharacterCard0");
            yield return Shots("detail");
        }

        // Không phải cổng: chỉ chạy khi đặt BDP_SHOT_DIR. Chụp Bản đồ 16:9, 16:10, 4:3 (chapter mở, chapter khoá, nút thủ lĩnh) và đo khung/GC của Bản đồ (docs/studio/performance.md).
        [UnityTest, Timeout(180000)]
        public IEnumerator ChapterMap_Screenshots_And_Perf()
        {
            var dir = Environment.GetEnvironmentVariable("BDP_SHOT_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("đặt BDP_SHOT_DIR để chụp ảnh và đo");
            var sizes = new[] { ("16x9", 1920, 1080), ("16x10", 1920, 1200), ("4x3", 1440, 1080) };
            IEnumerator Shots(string tag)
            {
                yield return null;
                yield return null;
                foreach (var (name, w, h) in sizes)
                {
                    var path = ScreenCapture1080.Capture($"chapter-map-{tag}-{name}.png", dir, w, h);
                    Assert.IsFalse(path.StartsWith("ERROR", StringComparison.Ordinal), Where(path));
                }
            }

            _step = "S1 chapter mở và khoá";
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            var server = (LocalGameServer)ServiceLocator.Get<IGameServer>();
            var chapters = ServiceLocator.Get<CombatService>().Chapters;
            yield return ClickWhenReady("NavTabStages_PH_320x120");
            yield return ClickWhenReady("ModeMain_PH_820x560");
            yield return WaitForButtonStep("ChapterNext_PH_88x88");
            yield return Shots("open");
            yield return ClickWhenReady("ChapterNext_PH_88x88");
            yield return Shots("locked");

            _step = "S2 nút thủ lĩnh + đo";
            for (var c = 0; c < 2; c++)
                foreach (var stage in chapters.Stages(c)) server.State.ClearedStages.Add(stage.Id);
            session.ApplyServerState(server.State);
            yield return ClickWhenReady("BackButton");
            yield return ClickWhenReady("ModeMain_PH_820x560");
            yield return Shots("boss");

            // Đo cả khi tắt StageMapView: phần chênh là của view (nền Editor ~750 B/khung).
            var view = Object.FindFirstObjectByType<StageMapView>();
            foreach (var enabled in new[] { true, false })
            {
                view.enabled = enabled;
                yield return new WaitForSecondsRealtime(1f);
                using var recorder = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame");
                yield return null;
                const int frames = 300;
                var samples = new long[frames];
                var start = Time.realtimeSinceStartup;
                for (var i = 0; i < frames; i++)
                {
                    yield return null;
                    samples[i] = recorder.LastValue;
                }

                var ms = (Time.realtimeSinceStartup - start) * 1000f / frames;
                Array.Sort(samples);
                Debug.Log($"[PERF] Bản đồ view={(enabled ? "bật" : "tắt")}: {ms:F2} ms/khung (gồm chờ vsync), GC mean {samples.Average():F0} B, median {samples[frames / 2]} B, worst {samples[frames - 1]} B, {frames} khung, valid={recorder.Valid}");
            }
            view.enabled = true;
        }

        // Ảnh chụp theo Camera.main phải có sàn của quán Tilemap (ScreenCapture1080 từng dùng camera riêng nên quán lên ảnh lệch hoặc trống).
        [UnityTest, Timeout(180000)]
        public IEnumerator ScreenCapture1080_RendersWorldCameraView()
        {
            _step = "C1 Boot, chụp Lobby 640x360";
            yield return BootToLobby();
            yield return new WaitForSecondsRealtime(1f);
            var dir = Path.Combine(Path.GetTempPath(), "bdp_capture_test");
            var path = ScreenCapture1080.Capture("world.png", dir, 640, 360);
            Assert.IsFalse(path.StartsWith("ERROR", StringComparison.Ordinal), Where(path));
            var tex = new Texture2D(2, 2);
            Assert.IsTrue(tex.LoadImage(File.ReadAllBytes(path)));
            var floor = new Color32[] { new Color32(236, 236, 212, 255), new Color32(228, 228, 202, 255) };
            var hits = 0;
            foreach (var pixel in tex.GetPixels32())
                foreach (var colour in floor)
                    if (Mathf.Abs(pixel.r - colour.r) < 6 && Mathf.Abs(pixel.g - colour.g) < 6 && Mathf.Abs(pixel.b - colour.b) < 6) hits++;
            Object.Destroy(tex);
            Assert.Greater(hits, 300, Where("ảnh chụp không có điểm ảnh của sàn quán"));
        }

        // Không phải cổng: chỉ chạy khi đặt BDP_SHOT_DIR. Chụp Lobby 16:9, 16:10, 4:3 (thường và camera kéo sang hai bên) và đo khung/GC (docs/studio/performance.md).
        [UnityTest, Timeout(180000)]
        public IEnumerator Lobby_Screenshots_And_Perf()
        {
            var dir = Environment.GetEnvironmentVariable("BDP_SHOT_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("đặt BDP_SHOT_DIR để chụp ảnh và đo");
            var sizes = new[] { ("16x9", 1920, 1080), ("16x10", 1920, 1200), ("4x3", 1440, 1080), ("20x9", 2400, 1080) };
            _step = "L1 Boot Lobby";
            yield return BootToLobby();
            var worldCamera = FindAny("WorldDrag").GetComponent<RestaurantCamera>();
            // Có đủ nhân viên để ảnh thấy họ đi lại trên lưới (staff auto), rồi chờ thêm cho họ rời trạm.
            yield return SeedRestaurantForShots(Object.FindFirstObjectByType<GameBootstrap>());
            yield return new WaitForSecondsRealtime(4f);
            foreach (var (tag, offset) in new[] { ("home", Vector2.zero), ("left", new Vector2(-3f, 0f)), ("right", new Vector2(3f, 0f)) })
            {
                worldCamera.FocusOn(worldCamera.HomePoint + offset);
                yield return null;
                yield return null;
                foreach (var (name, w, h) in sizes)
                {
                    var path = ScreenCapture1080.Capture($"restaurant-lobby-{tag}-{name}.png", dir, w, h);
                    Assert.IsFalse(path.StartsWith("ERROR", StringComparison.Ordinal), Where(path));
                }
            }

            worldCamera.FocusOn(worldCamera.HomePoint);
            var restaurantView = Object.FindFirstObjectByType<RestaurantView>();
            foreach (var enabled in new[] { true, false })
            {
                restaurantView.enabled = enabled;
                yield return new WaitForSecondsRealtime(1f);
                using var recorder = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame");
                yield return null;
                const int frames = 300;
                var samples = new long[frames];
                long batches = 0;
                var start = Time.realtimeSinceStartup;
                for (var i = 0; i < frames; i++)
                {
                    yield return null;
                    samples[i] = recorder.LastValue;
                    batches = UnityEditor.UnityStats.batches;
                }

                var ms = (Time.realtimeSinceStartup - start) * 1000f / frames;
                Array.Sort(samples);
                Debug.Log($"[PERF] Lobby RestaurantView={(enabled ? "bật" : "tắt")}: {ms:F2} ms/khung (gồm chờ vsync), GC mean {samples.Average():F0} B, median {samples[frames / 2]} B, worst {samples[frames - 1]} B, batches {batches}, {frames} khung, valid={recorder.Valid}");
            }

            restaurantView.enabled = true;
        }

        // Không phải cổng: chỉ chạy khi đặt BDP_SHOT_DIR. Chụp trang Total của Gacha ở 16:9, 16:10, 4:3, 20:9 và đo khung/GC.
        [UnityTest, Timeout(180000)]
        public IEnumerator GachaTotal_Screenshots_And_Perf()
        {
            var dir = Environment.GetEnvironmentVariable("BDP_SHOT_DIR");
            if (string.IsNullOrEmpty(dir)) Assert.Ignore("đặt BDP_SHOT_DIR để chụp ảnh và đo");
            var sizes = new[] { ("16x9", 1920, 1080), ("16x10", 1920, 1200), ("4x3", 1440, 1080), ("20x9", 2400, 1080) };
            _step = "G1 vào Gacha, quay 10, chờ Total";
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            ServerGem(session, 5000);
            yield return ClickWhenReady("NavTabGacha_PH_320x120");
            yield return ClickWhenReady("TenButton");
            yield return WaitForGachaTotal();
            yield return new WaitForSecondsRealtime(1.5f);
            foreach (var (name, w, h) in sizes)
            {
                var path = ScreenCapture1080.Capture($"gacha-total-{name}.png", dir, w, h);
                Assert.IsFalse(path.StartsWith("ERROR", StringComparison.Ordinal), Where(path));
            }

            using var recorder = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame");
            yield return null;
            const int frames = 300;
            var samples = new long[frames];
            var start = Time.realtimeSinceStartup;
            for (var i = 0; i < frames; i++)
            {
                yield return null;
                samples[i] = recorder.LastValue;
            }

            var ms = (Time.realtimeSinceStartup - start) * 1000f / frames;
            Array.Sort(samples);
            Debug.Log($"[PERF] GachaTotal: {ms:F2} ms/khung (gồm chờ vsync), GC mean {samples.Average():F0} B, median {samples[frames / 2]} B, worst {samples[frames - 1]} B");

            _step = "G2 chụp hộp lịch sử (trang 1) ở 4 tỉ lệ";
            yield return ClickWhenReady("TotalCancelButton");
            yield return ClickWhenReady("HistoryButton");
            yield return new WaitForSecondsRealtime(0.5f);
            foreach (var (name, w, h) in sizes)
            {
                var path = ScreenCapture1080.Capture($"gacha-history-{name}.png", dir, w, h);
                Assert.IsFalse(path.StartsWith("ERROR", StringComparison.Ordinal), Where(path));
            }
        }
    }
}
