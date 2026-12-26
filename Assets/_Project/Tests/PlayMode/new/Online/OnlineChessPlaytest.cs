using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using BunDauPeo.Boot;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Online;
using BunDauPeo.Playtest;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using NUnit.Framework;
using Unity.Services.Authentication;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace BunDauPeo.PlayModeTests
{
    // Trận cờ trên UGS THẬT (môi trường development), kế hoạch Trận cờ Task 12 "Kiểm server": một tài khoản ẩn danh thử,
    // luôn xoá ở TearDown. Explicit: bộ thường không chạm mạng. Chạy tay (Editor đóng), lọc đúng tên class (L-100):
    // unity test . --mode PlayMode --filter BunDauPeo.PlayModeTests.OnlineChessPlaytest ... Kết quả ghi log với tiền tố [PTC].
    // Hồ sơ SDK riêng + SavePathOverride vào thư mục tạm: không đụng phiên ẩn danh hay save.json của người dùng trên máy này.
    // Kiểm bằng dữ liệu server trả về (Bootstrap, CommandResponse.State), không chỉ nhìn UI.
    [Explicit("Chạm UGS development, tạo tài khoản thật")]
    public class OnlineChessPlaytest
    {
        private const string Env = "development";
        private const string Profile = "bdp_playtest_chess";
        private const float SceneTimeout = 60f;

        private string _dir;
        private bool _refused;
        private bool _deleted;
        private string _playerId = "";
        private FaultServer _server;
        private readonly List<string> _warnings = new();

        private static void Log(string item, string result) => Debug.Log($"[PTC] {item}: {result}");

        private static IEnumerator Wait(Task task, float seconds = 60f)
        {
            var deadline = Time.realtimeSinceStartup + seconds;
            while (!task.IsCompleted)
            {
                if (Time.realtimeSinceStartup > deadline) Assert.Fail($"{seconds}s chờ tác vụ mạng");
                yield return null;
            }

            if (task.IsFaulted) throw task.Exception.GetBaseException();
        }

        private void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Warning || type == LogType.Error || type == LogType.Exception) _warnings.Add($"{type}: {message}");
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _refused = Object.FindFirstObjectByType<GameBootstrap>() != null;
            Assert.IsFalse(_refused, "Đã có GameBootstrap chạy. Chạy bằng `unity test` (Editor đóng).");
            _dir = Path.Combine(Path.GetTempPath(), "bdp-ptc-" + Path.GetRandomFileName());
            yield return null;
            yield return Wait(UgsGameServer.EnsureInitializedAsync(Env));
            if (AuthenticationService.Instance.IsSignedIn) AuthenticationService.Instance.SignOut(false);
            AuthenticationService.Instance.SwitchProfile(Profile);
            AuthenticationService.Instance.ClearSessionToken();
            GameBootstrap.SavePathOverride = Path.Combine(_dir, "save.json");
            GameBootstrap.ServerFactory = () => _server = new FaultServer(new UgsGameServer(Env));
            Application.logMessageReceived += OnLog;
        }

        // Xoá tài khoản thử kể cả khi test đỏ; không xoá được thì ghi mã để người chạy xoá tay.
        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_refused) yield break;
            Application.logMessageReceived -= OnLog;
            if (!_deleted && _server != null && !string.IsNullOrEmpty(_server.PlayerId))
            {
                var id = _server.PlayerId;
                var delete = _server.DeleteAccountAsync();
                var deadline = Time.realtimeSinceStartup + 60f;
                while (!delete.IsCompleted && Time.realtimeSinceStartup < deadline) yield return null;
                if (delete.IsCompleted && delete.Result == OnlineStatus.Ok) Log("dọn", $"đã xoá tài khoản thử {id}");
                else
                {
                    // Xoá dữ liệu hỏng (vd. chưa có phiên): thử xoá riêng tài khoản đăng nhập.
                    var direct = AuthenticationService.Instance.IsSignedIn ? AuthenticationService.Instance.DeleteAccountAsync() : Task.CompletedTask;
                    deadline = Time.realtimeSinceStartup + 60f;
                    while (!direct.IsCompleted && Time.realtimeSinceStartup < deadline) yield return null;
                    Log("dọn", direct.IsCompleted && !direct.IsFaulted
                        ? $"xoá dữ liệu lỗi; đã xoá riêng tài khoản {id} (dữ liệu Cloud Save có thể còn)"
                        : $"SÓT TÀI KHOẢN THỬ, PlayerId={id}");
                }
            }
            else if (!_deleted && !string.IsNullOrEmpty(_playerId)) Log("dọn", $"SÓT TÀI KHOẢN THỬ, PlayerId={_playerId}");

            GameBootstrap.SavePathOverride = null;
            GameBootstrap.ServerFactory = null;
            GameLanguage.Current = Language.Vi;
            var bootstrap = Object.FindFirstObjectByType<GameBootstrap>();
            if (bootstrap != null) Object.Destroy(bootstrap.gameObject);
            foreach (var name in new[] { "DevOverlay", "OnlineOverlay", "WaitOverlay", "AccountBoxes" })
            {
                var overlay = GameObject.Find(name);
                if (overlay != null) Object.Destroy(overlay);
            }

            ServiceLocator.Clear();
            yield return null;
            var game = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("PtcEmpty" + Guid.NewGuid().ToString("N").Substring(0, 6)));
            if (game.isLoaded) yield return SceneManager.UnloadSceneAsync(game);
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        private static IEnumerator WaitForScene(string name)
        {
            var deadline = Time.realtimeSinceStartup + SceneTimeout;
            while (SceneManager.GetActiveScene().name != name)
            {
                if (Time.realtimeSinceStartup > deadline)
                    Assert.Fail($"{SceneTimeout}s chờ scene '{name}', đang ở '{SceneManager.GetActiveScene().name}'. Nút: {UiDriver.DescribeVisibleButtons()}");
                yield return null;
            }

            yield return null;
        }

        // Như người chơi mở lại app: bỏ session, nạp Tiêu đề, chạm vào. Cùng tài khoản (token SDK giữ), cùng bản đệm save.
        private IEnumerator Reopen()
        {
            ServiceLocator.Get<IGameStarter>().Shutdown();
            OnlineOverlay.Hide();
            SceneManager.LoadScene(TitleView.TitleScene);
            yield return WaitForScene(TitleView.TitleScene);
            yield return TitleDriver.TapToEnter(30f);
            yield return WaitForScene("Restaurant");
        }

        // Trạng thái server hiện tại qua Bootstrap của chính máy này (cùng người, cùng đối tượng server: không giành phiên của ai).
        private IEnumerator ReadState(Action<BootstrapResponse> done)
        {
            var boot = _server.BootstrapAsync();
            yield return Wait(boot);
            Assert.IsTrue(boot.Result.Ok, $"Bootstrap: {boot.Result.Status}");
            done(boot.Result.Value);
        }

        // Trận thắng còn chờ gửi trong session đang chạy.
        private static string UnsentTicket() => Object.FindFirstObjectByType<GameBootstrap>().Session.Save.UnsentWin.Ticket;

        private static long Count(ServerState s, string id) => s.Items.Where(i => i.Id == id).Sum(i => i.Count);

        private static bool IsOpen(GameData data, HashSet<string> cleared, StageData stage)
        {
            var index = data.Stages.IndexOf(stage);
            return index == 0 || cleared.Contains(stage.Id) || cleared.Contains(data.Stages[index - 1].Id);
        }

        private static long Median(IEnumerable<long> values)
        {
            var sorted = values.OrderBy(v => v).ToList();
            var mid = sorted.Count / 2;
            return sorted.Count % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2;
        }

        private static bool TryWin(ChessBattle battle)
        {
            var guard = 0;
            while (!battle.IsOver && guard++ < 1000)
            {
                if (battle.IsPlayerTurn) battle.Play(battle.ChooseForPlayer());
                else battle.PlayEnemy();
            }

            return battle.State.Result == (int)ChessResult.Won;
        }

        private static void PlayToWin(ChessBattle battle)
        {
            var guard = 0;
            while (!battle.IsOver && guard++ < 1000)
            {
                if (battle.IsPlayerTurn) battle.Play(battle.ChooseForPlayer());
                else battle.PlayEnemy();
            }

            Assert.AreEqual((int)ChessResult.Won, battle.State.Result,
                $"AI Khó của người chơi không thắng được {battle.Stage.Id} (kết quả {battle.State.Result}, lượt {battle.State.TurnsUsed}, {battle.PlayerMoves.Count} nước)");
        }

        private IEnumerator Enter(StageData stage, Action<ChessBattle> done)
        {
            var combat = ServiceLocator.Get<CombatService>();
            var team = ChessSteps.SaveTeam().Current;
            var sw = Stopwatch.StartNew();
            var enter = combat.EnterStageAsync(stage.Id, team);
            yield return Wait(enter);
            Assert.AreEqual(EnterStageStatus.Entered, enter.Result.Status, "vào trận");
            Log("thời gian", $"EnterStage {stage.Id} từ máy tới khi có trận: {sw.ElapsedMilliseconds} ms");
            done(enter.Result.Battle);
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator Chess_1_to_6()
        {
            // --- mục 1: tài khoản mới ra game mới, không cảnh báo lệch DataHash ---
            SceneManager.LoadScene("Boot");
            yield return WaitForScene(TitleView.TitleScene);
            yield return TitleDriver.TapToEnter(30f);
            yield return WaitForScene("Restaurant");
            _playerId = _server.PlayerId;
            Assert.IsNotEmpty(_playerId);
            var data = ServiceLocator.Get<GameData>();
            var expectedHash = DataHash.Of(GameDataBuilder.ToJson(data));
            BootstrapResponse boot0 = null;
            yield return ReadState(b => boot0 = b);
            Assert.AreEqual(expectedHash, boot0.DataHash, "DataHash server khác bản build này");
            Assert.IsFalse(_warnings.Any(w => w.Contains("differs from this build")), "game đã cảnh báo lệch DataHash lúc vào");
            var s0 = boot0.State;
            Assert.AreEqual(ServerState.CurrentVersion, s0.Version);
            Assert.AreEqual(data.NewGame.StartingGem, s0.Gem, "Gem game mới");
            CollectionAssert.AreEquivalent(data.NewGame.StarterCharacterIds, s0.OwnedCharacterIds, "nhân vật khởi đầu");
            Assert.IsEmpty(s0.ClearedStages);
            Assert.IsEmpty(s0.PendingTicket);
            Log("mục 1", $"ĐẠT: tài khoản {_playerId} ra game mới (Gem {s0.Gem}, {s0.OwnedCharacterIds.Count} mèo, thể lực {s0.Stamina.Current}), DataHash {boot0.DataHash} khớp bản build, không cảnh báo lệch");

            var stage = data.Stages.First(s => s.Kind == (int)StageKind.Battle && s.Enemies.Count > 0);
            var sweep = ServerHandlers.SweepTicketId;
            ServerState before = null, after = null;

            // --- mục 2: vào 1-1, thắng bằng nước hợp lệ, nhận thưởng cố định + một lần đúng số trong dữ liệu ---
            ChessBattle battle = null;
            yield return Enter(stage, b => battle = b);
            yield return ReadState(b => before = b.State);
            Assert.AreEqual(battle.Ticket, before.PendingTicket, "vé server giữ là vé máy nhận");
            Assert.AreEqual(stage.Id, before.PendingStageId);
            Assert.AreEqual(s0.Stamina.Current - stage.StaminaCost, before.Stamina.Current, "thể lực trừ đúng một lần lúc vào trận");
            PlayToWin(battle);
            var sw = Stopwatch.StartNew();
            var complete = ServiceLocator.Get<CombatService>().Progress.CompleteAsync(battle);
            yield return Wait(complete);
            Log("thời gian", $"CompleteStage {stage.Id} từ máy tới khi nhận thưởng: {sw.ElapsedMilliseconds} ms ({battle.PlayerMoves.Count} nước)");
            var result = complete.Result;
            Assert.AreEqual(StageCompleteStatus.Success, result.Status, "nhận thưởng");
            Assert.IsTrue(result.FirstClear);
            Assert.AreEqual(stage.Repeat.Gem, result.Fixed.Gem, "thưởng cố định (Gem) trong payload");
            Assert.AreEqual(stage.FirstClear.Gem, result.Once.Gem, "thưởng một lần (Gem) trong payload");
            yield return ReadState(b => after = b.State);
            var gem1 = stage.Repeat.Gem + stage.FirstClear.Gem;
            Assert.AreEqual(before.Gem + gem1, after.Gem, "Gem server = trước + cố định + một lần");
            // Coin: Coin quán có thể báo xen vào nên chỉ chặn dưới; màn 1-1 không thưởng Coin.
            Assert.GreaterOrEqual(after.Coin, before.Coin + stage.Repeat.Coin + stage.FirstClear.Coin, "Coin server");
            foreach (var item in stage.Repeat.Items.Concat(stage.FirstClear.Items).GroupBy(i => i.Id))
                Assert.AreEqual(Count(before, item.Key) + item.Sum(i => i.Count), Count(after, item.Key), $"Item {item.Key}");
            CollectionAssert.Contains(after.ClearedStages, stage.Id);
            Assert.IsEmpty(after.PendingTicket, "vé đã dùng");
            Assert.IsEmpty(UnsentTicket(), "trận đã gửi xong thì không còn trận chờ");
            Log("mục 2", $"ĐẠT: thắng {stage.Id} bằng {battle.PlayerMoves.Count} nước; Gem {before.Gem} → {after.Gem} (+{gem1} = {stage.Repeat.Gem} cố định + {stage.FirstClear.Gem} một lần), vé quét {Count(before, sweep)} → {Count(after, sweep)}, màn đã qua");

            // --- mục 3: thắng, mất mạng trước khi gửi, mở lại app → thưởng đúng MỘT lần ---
            // Màn đã qua nên chỉ còn thưởng cố định: đủ để đếm "một lần".
            yield return Enter(stage, b => battle = b);
            yield return ReadState(b => before = b.State);
            PlayToWin(battle);
            _server.Next = Fault.DropBeforeSend;
            complete = ServiceLocator.Get<CombatService>().Progress.CompleteAsync(battle);
            yield return WaitUntilFault(1);
            ServiceLocator.Get<IGameStarter>().Shutdown();
            yield return Wait(complete);
            Assert.AreEqual(StageCompleteStatus.Offline, complete.Result.Status, "mất mạng: Offline, chưa nhận thưởng");
            var cached = new SaveService(GameBootstrap.SavePath).Load();
            Assert.AreEqual(battle.Ticket, cached.UnsentWin.Ticket, "trận thắng phải nằm trong bản đệm trước khi gửi");
            Assert.IsNotEmpty(cached.UnsentWin.Moves, "bản đệm giữ các nước đi");
            yield return ReadState(b => after = b.State);
            Assert.AreEqual(before.Gem, after.Gem, "chưa gửi được thì server chưa trao gì");
            Assert.AreEqual(battle.Ticket, after.PendingTicket, "vé còn chờ trên server");
            yield return Reopen();
            ServerState reopened1 = null;
            yield return ReadState(b => reopened1 = b.State);
            Assert.AreEqual(before.Gem + stage.Repeat.Gem, reopened1.Gem, "mở lại: thưởng cố định về đúng một lần");
            Assert.IsEmpty(reopened1.PendingTicket);
            Assert.IsEmpty(UnsentTicket(), "gửi xong thì xoá trận chờ");
            yield return Reopen();
            ServerState reopened2 = null;
            yield return ReadState(b => reopened2 = b.State);
            Assert.AreEqual(reopened1.Gem, reopened2.Gem, "mở lại lần nữa: không cộng thêm (Gem)");
            Assert.AreEqual(Count(reopened1, sweep), Count(reopened2, sweep), "mở lại lần nữa: không cộng thêm (Item)");
            Log("mục 3", $"ĐẠT: mất mạng trước khi gửi → mở lại → Gem {before.Gem} → {reopened1.Gem} (+{stage.Repeat.Gem}, một lần); mở lại lần nữa vẫn {reopened2.Gem}");

            // --- mục 4: server đã nhận nhưng máy mất câu trả lời → mở lại → một lần ---
            yield return Enter(stage, b => battle = b);
            yield return ReadState(b => before = b.State);
            PlayToWin(battle);
            _server.Next = Fault.LoseReply;
            complete = ServiceLocator.Get<CombatService>().Progress.CompleteAsync(battle);
            yield return WaitUntilFault(2);
            ServiceLocator.Get<IGameStarter>().Shutdown();
            yield return Wait(complete);
            Assert.AreEqual(StageCompleteStatus.Offline, complete.Result.Status, "mất trả lời: máy báo Offline");
            yield return ReadState(b => after = b.State);
            Assert.AreEqual(before.Gem + stage.Repeat.Gem, after.Gem, "server đã trao thưởng khi nhận lệnh");
            Assert.IsEmpty(after.PendingTicket);
            Assert.AreEqual(battle.Ticket, new SaveService(GameBootstrap.SavePath).Load().UnsentWin.Ticket, "máy vẫn tưởng trận chưa gửi được");
            yield return Reopen();
            yield return ReadState(b => reopened1 = b.State);
            Assert.AreEqual(after.Gem, reopened1.Gem, "mở lại: không cộng lần hai (Gem)");
            Assert.AreEqual(Count(after, sweep), Count(reopened1, sweep), "mở lại: không cộng lần hai (Item)");
            Assert.IsEmpty(UnsentTicket(), "vé cũ bị bỏ khỏi bản đệm");
            yield return Reopen();
            yield return ReadState(b => reopened2 = b.State);
            Assert.AreEqual(after.Gem, reopened2.Gem, "mở lại lần nữa: không cộng thêm");
            Log("mục 4", $"ĐẠT: server nhận, máy mất trả lời → mở lại 2 lần → Gem {before.Gem} → {reopened2.Gem} (+{stage.Repeat.Gem}, một lần)");

            // --- mục 5: nước đi giả (danh sách rỗng) → server từ chối, không thưởng ---
            yield return Enter(stage, b => battle = b);
            yield return ReadState(b => before = b.State);
            var forged = _server.CompleteStageAsync(Guid.NewGuid().ToString("N"), battle.Ticket, new List<ChessMove>());
            yield return Wait(forged);
            Assert.IsTrue(forged.Result.Ok, forged.Result.Status.ToString());
            Assert.AreEqual(CommandCode.BattleRejected, (CommandCode)forged.Result.Value.Code, "nước đi giả phải bị từ chối");
            yield return ReadState(b => after = b.State);
            Assert.AreEqual(before.Gem, after.Gem, "không thưởng Gem");
            Assert.AreEqual(Count(before, sweep), Count(after, sweep), "không thưởng Item");
            Assert.IsEmpty(after.PendingTicket, "vé bị huỷ sau một lần thử");
            Log("mục 5", $"ĐẠT: danh sách nước rỗng → BattleRejected, Gem vẫn {after.Gem}, vé bị huỷ");

            // --- mục 7 (user chốt 2026-12-25): thời gian đáp 20 cặp EnterStage/CompleteStage cùng tài khoản ---
            // Đạt khi trung vị CompleteStage hơn trung vị EnterStage không quá 500 ms. Đánh màn dài nhất mà AI thắng được; thua thì ghi và thử màn khác.
            var coldEnter = _server.EnterMs[0];
            var coldComplete = _server.CompleteMs[0];
            var cleared = new HashSet<string>(after.ClearedStages);
            var failedStages = new HashSet<string>();
            var battles = data.Stages.Where(x => x.Kind == (int)StageKind.Battle && x.Enemies.Count > 0).ToList();
            var pairs = new List<(string Stage, int Moves, long Enter, long Complete)>();
            for (var attempt = 0; pairs.Count < 20; attempt++)
            {
                Assert.Less(attempt, 60, "quá 60 lượt mà chưa đủ 20 cặp");
                var candidates = battles.Where(x => !failedStages.Contains(x.Id) && IsOpen(data, cleared, x)).ToList();
                Assert.IsNotEmpty(candidates, "không còn màn nào đánh được");
                var pick = candidates.Last();
                var refill = _server.DevRefillStaminaAsync(Guid.NewGuid().ToString("N"));
                yield return Wait(refill);
                Assert.IsTrue(refill.Result.Ok && (CommandCode)refill.Result.Value.Code == CommandCode.Ok, "lệnh DEV hồi thể lực");
                Object.FindFirstObjectByType<GameBootstrap>().Session.ApplyServerState(refill.Result.Value.State);
                yield return Enter(pick, b => battle = b);
                var enterMs = _server.EnterMs.Last();
                if (!TryWin(battle))
                {
                    failedStages.Add(pick.Id);
                    Log("mục 7", $"lượt {attempt}: AI không thắng {pick.Id} ({battle.PlayerMoves.Count} nước), bỏ lượt này");
                    continue;
                }

                var done7 = ServiceLocator.Get<CombatService>().Progress.CompleteAsync(battle);
                yield return Wait(done7);
                Assert.AreEqual(StageCompleteStatus.Success, done7.Result.Status, $"nhận thưởng {pick.Id}");
                cleared.Add(pick.Id);
                pairs.Add((pick.Id, battle.PlayerMoves.Count, enterMs, _server.CompleteMs.Last()));
            }

            var enters = pairs.Select(p => p.Enter).ToList();
            var completes = pairs.Select(p => p.Complete).ToList();
            var medDiff = Median(completes) - Median(enters);
            Log("mục 7", $"20 cặp (cặp nguội lần đầu của bài, mục 2: Enter {coldEnter} ms, Complete {coldComplete} ms; 20 cặp này đều ấm). " +
                $"EnterStage trung vị {Median(enters)} ms, lớn nhất {enters.Max()} ms; CompleteStage trung vị {Median(completes)} ms, lớn nhất {completes.Max()} ms; " +
                $"chênh trung vị {medDiff} ms (ngưỡng 500). Bỏ cặp đầu: Enter {Median(enters.Skip(1))}, Complete {Median(completes.Skip(1))} ms. " +
                $"Từng cặp (màn/nước/Enter/Complete): {string.Join("; ", pairs.Select(p => $"{p.Stage}/{p.Moves}/{p.Enter}/{p.Complete}"))}");
            Assert.LessOrEqual(medDiff, 500, "trung vị CompleteStage hơn EnterStage quá 500 ms");

            // --- mục 6: Reset, rồi Xoá tài khoản ---
            var reset = ServiceLocator.Get<GameResetter>().ResetAsync();
            yield return Wait(reset);
            Assert.AreEqual(OnlineStatus.Ok, reset.Result);
            Assert.AreEqual(_playerId, _server.PlayerId, "Reset giữ tài khoản");
            yield return ReadState(b => after = b.State);
            Assert.AreEqual(data.NewGame.StartingGem, after.Gem, "Reset về game mới");
            Assert.IsEmpty(after.ClearedStages);
            Log("mục 6 (Reset)", $"ĐẠT: sau Reset Gem {after.Gem}, không còn màn đã qua, cùng PlayerId");
            var delete = ServiceLocator.Get<AccountDeleter>().DeleteAsync();
            yield return Wait(delete);
            Assert.AreEqual(OnlineStatus.Ok, delete.Result);
            _deleted = true;
            Assert.IsEmpty(_server.PlayerId, "đã xoá thì PlayerId rỗng");
            Log("mục 6 (Xoá tài khoản)", $"ĐẠT: đã xoá tài khoản thử {_playerId}");

            Log("thời gian", $"phía server (một lần gọi): EnterStage ms = [{string.Join(", ", _server.EnterMs)}], CompleteStage ms = [{string.Join(", ", _server.CompleteMs)}]");
        }

        // Đếm số lần FaultServer đã làm lỗi lệnh Complete; chờ tới khi đủ rồi mới "tắt app".
        private IEnumerator WaitUntilFault(int count)
        {
            var deadline = Time.realtimeSinceStartup + 60f;
            while (_server.Faults < count)
            {
                if (Time.realtimeSinceStartup > deadline) Assert.Fail("lỗi giả chưa xảy ra sau 60s");
                yield return null;
            }

            // Lệnh LoseReply chờ server trả lời thật rồi mới giả mất; hộp Mất kết nối hiện sau đó.
            yield return null;
        }

        private enum Fault { None, DropBeforeSend, LoseReply }

        // Bọc server thật: chuyển tiếp mọi lệnh, chỉ lệnh CompleteStage kế tiếp có thể bị làm lỗi, và ghi thời gian đáp Enter/Complete.
        private sealed class FaultServer : IGameServer
        {
            private readonly UgsGameServer _inner;

            public FaultServer(UgsGameServer inner) => _inner = inner;

            public Fault Next { get; set; }
            public int Faults { get; private set; }
            public List<long> EnterMs { get; } = new();
            public List<long> CompleteMs { get; } = new();

            public string PlayerId => _inner.PlayerId;
            public Task<OnlineStatus> SignInAsync() => _inner.SignInAsync();
            public Task<OnlineResult<BootstrapResponse>> BootstrapAsync() => _inner.BootstrapAsync();
            public Task<OnlineResult<string>> LoadSaveAsync() => _inner.LoadSaveAsync();
            public Task<OnlineStatus> UploadSaveAsync(string json) => _inner.UploadSaveAsync(json);
            public Task<OnlineResult<string>> LoadActiveSessionIdAsync() => _inner.LoadActiveSessionIdAsync();
            public Task<OnlineResult<ServerState>> ResetPlayerAsync() => _inner.ResetPlayerAsync();
            public Task<OnlineStatus> DeleteAccountAsync() => _inner.DeleteAccountAsync();
            public Task<OnlineResult<CommandResponse>> GachaPullAsync(string requestId, string bannerId, int count) => _inner.GachaPullAsync(requestId, bannerId, count);

            public async Task<OnlineResult<CommandResponse>> EnterStageAsync(string requestId, string stageId, IReadOnlyList<ChessPlacement> team, string dataMark)
            {
                var sw = Stopwatch.StartNew();
                var result = await _inner.EnterStageAsync(requestId, stageId, team, dataMark);
                EnterMs.Add(sw.ElapsedMilliseconds);
                return result;
            }

            public async Task<OnlineResult<CommandResponse>> CompleteStageAsync(string requestId, string ticket, IReadOnlyList<ChessMove> moves)
            {
                var fault = Next;
                Next = Fault.None;
                if (fault == Fault.DropBeforeSend)
                {
                    Faults++;
                    return OnlineResult<CommandResponse>.Fail(OnlineStatus.NetworkError);
                }

                var sw = Stopwatch.StartNew();
                var result = await _inner.CompleteStageAsync(requestId, ticket, moves);
                CompleteMs.Add(sw.ElapsedMilliseconds);
                if (fault != Fault.LoseReply) return result;
                Faults++;
                return OnlineResult<CommandResponse>.Fail(OnlineStatus.NetworkError);
            }

            public Task<OnlineResult<CommandResponse>> SweepStageAsync(string requestId, string stageId) => _inner.SweepStageAsync(requestId, stageId);
            public Task<OnlineResult<CommandResponse>> CompleteStoryAsync(string requestId, string stageId) => _inner.CompleteStoryAsync(requestId, stageId);
            public Task<OnlineResult<CommandResponse>> StarUpAsync(string requestId, string characterId) => _inner.StarUpAsync(requestId, characterId);
            public Task<OnlineResult<CommandResponse>> DevAddGemAsync(string requestId, long amount) => _inner.DevAddGemAsync(requestId, amount);
            public Task<OnlineResult<CommandResponse>> DevRefillStaminaAsync(string requestId) => _inner.DevRefillStaminaAsync(requestId);
            public Task<OnlineResult<CommandResponse>> ClaimMissionAsync(string requestId, string missionId, IReadOnlyList<string> clientDone) => _inner.ClaimMissionAsync(requestId, missionId, clientDone);
            public Task<OnlineResult<CommandResponse>> ClaimAllMissionsAsync(string requestId, int tab, IReadOnlyList<string> clientDone) => _inner.ClaimAllMissionsAsync(requestId, tab, clientDone);
            public Task<OnlineResult<CommandResponse>> GachaFreePullAsync(string requestId, string bannerId) => _inner.GachaFreePullAsync(requestId, bannerId);
            public Task<OnlineResult<CommandResponse>> DevResetMissionsAsync(string requestId) => _inner.DevResetMissionsAsync(requestId);
            public Task<OnlineResult<CommandResponse>> DevAddStaminaAsync(string requestId, int amount) => _inner.DevAddStaminaAsync(requestId, amount);
            public Task<OnlineResult<CommandResponse>> ListGiftsAsync(string lang) => _inner.ListGiftsAsync(lang);
            public Task<OnlineResult<CommandResponse>> ClaimGiftAsync(string requestId, string giftId) => _inner.ClaimGiftAsync(requestId, giftId);
            public Task<OnlineResult<CommandResponse>> ClaimAllGiftsAsync(string requestId) => _inner.ClaimAllGiftsAsync(requestId);
            public Task<OnlineResult<CommandResponse>> LevelUpCharacterAsync(string requestId, string characterId, IReadOnlyList<ItemCount> potions) => _inner.LevelUpCharacterAsync(requestId, characterId, potions);
            public Task<OnlineResult<CommandResponse>> AscendCharacterAsync(string requestId, string characterId) => _inner.AscendCharacterAsync(requestId, characterId);
            public Task<OnlineResult<CommandResponse>> TutorialPullAsync(string requestId) => _inner.TutorialPullAsync(requestId);
            public Task<OnlineResult<CommandResponse>> FinishTutorialAsync(string requestId, string id) => _inner.FinishTutorialAsync(requestId, id);
            public Task<OnlineResult<CommandResponse>> BuyFurnitureAsync(string requestId, string furnitureId) => _inner.BuyFurnitureAsync(requestId, furnitureId);
            public Task<OnlineResult<CommandResponse>> ClaimRewardMailAsync(string requestId, string mailId) => _inner.ClaimRewardMailAsync(requestId, mailId);
            public Task<OnlineResult<CommandResponse>> ClaimAllRewardMailsAsync(string requestId) => _inner.ClaimAllRewardMailsAsync(requestId);
            public Task<OnlineResult<CommandResponse>> ReportRestaurantCoinAsync(string requestId, long amount) => _inner.ReportRestaurantCoinAsync(requestId, amount);
            public Task<OnlineResult<CommandResponse>> DevAddCoinAsync(string requestId, long amount) => _inner.DevAddCoinAsync(requestId, amount);
            public Task<OnlineResult<CommandResponse>> DevGrantItemAsync(string requestId, string itemId, long count) => _inner.DevGrantItemAsync(requestId, itemId, count);
            public Task<OnlineResult<CommandResponse>> BuildBuildingAsync(string requestId, string id) => _inner.BuildBuildingAsync(requestId, id);
            public Task<OnlineResult<CommandResponse>> UpgradeBuildingAsync(string requestId, string id, int targetLevel) => _inner.UpgradeBuildingAsync(requestId, id, targetLevel);
            public Task<OnlineResult<CommandResponse>> SpeedUpBuildingAsync(string requestId, string id, long confirmedGem) => _inner.SpeedUpBuildingAsync(requestId, id, confirmedGem);
            public Task<OnlineResult<CommandResponse>> CollectBuildingAsync(string requestId, string id) => _inner.CollectBuildingAsync(requestId, id);
            public Task<OnlineResult<CommandResponse>> CookDishAsync(string requestId, int slot, string dishId, int count) => _inner.CookDishAsync(requestId, slot, dishId, count);
            public Task<OnlineResult<CommandResponse>> SellDishesAsync(string requestId, IReadOnlyList<ItemCount> sold) => _inner.SellDishesAsync(requestId, sold);
            public Task<OnlineResult<CommandResponse>> FishStartAsync(string requestId) => _inner.FishStartAsync(requestId);
            public Task<OnlineResult<CommandResponse>> FishFinishAsync(string requestId, string ticket, bool caught) => _inner.FishFinishAsync(requestId, ticket, caught);
            public Task<OnlineResult<CommandResponse>> SellFishAsync(string requestId, string itemId, long count) => _inner.SellFishAsync(requestId, itemId, count);
            public Task<OnlineResult<CommandResponse>> DeliverQuestAsync(string requestId, string guestId, int questIndex) => _inner.DeliverQuestAsync(requestId, guestId, questIndex);
            public Task<OnlineResult<CommandResponse>> UnlockFloorAsync(string requestId, int floor) => _inner.UnlockFloorAsync(requestId, floor);
            public Task<OnlineResult<CommandResponse>> DevSkipCafeTimeAsync(string requestId, int seconds) => _inner.DevSkipCafeTimeAsync(requestId, seconds);
            public Task<OnlineResult<CommandResponse>> DevAddPlayerLevelsAsync(string requestId, int levels) => _inner.DevAddPlayerLevelsAsync(requestId, levels);
        }
    }
}
