using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    public class CommandGateTests
    {
        private readonly List<TaskCompletionSource<bool>> _timers = new();
        private CommandGate _gate;

        [SetUp]
        public void SetUp()
        {
            _timers.Clear();
            // Mỗi lượt gửi nhận một đồng hồ giả; test tự cho hết giờ bằng _timers[i].SetResult.
            _gate = new CommandGate(_ =>
            {
                var timer = new TaskCompletionSource<bool>();
                _timers.Add(timer);
                return timer.Task;
            });
        }

        private static OnlineResult<CommandResponse> Reply(CommandCode code) =>
            OnlineResult<CommandResponse>.Success(new CommandResponse { Code = (int)code });

        private static async Task Until(Func<bool> condition)
        {
            for (var i = 0; i < 2000 && !condition(); i++) await Task.Yield();
            Assert.IsTrue(condition(), "timed out waiting for the gate");
        }

        [Test]
        public async Task Gate_SecondRunWhileBusy_Rejected()
        {
            var hang = new TaskCompletionSource<OnlineResult<CommandResponse>>();
            var calls = 0;
            var first = _gate.RunAsync(_ =>
            {
                calls++;
                return hang.Task;
            });
            Assert.IsTrue(_gate.Busy);

            var second = await _gate.RunAsync(_ =>
            {
                calls++;
                return Task.FromResult(Reply(CommandCode.Ok));
            });

            Assert.IsFalse(second.Ok);
            Assert.AreEqual(OnlineStatus.ServerError, second.Status);
            Assert.AreEqual(1, calls, "the second button press sent nothing");

            hang.SetResult(Reply(CommandCode.Ok));
            Assert.IsTrue((await first).Ok);
            Assert.IsFalse(_gate.Busy);
        }

        // Lệnh nền A mất trả lời, người chơi chạy B: A phải được gửi lại (cùng mã) và ngã ngũ TRƯỚC khi B tới server.
        [Test]
        public async Task StagedLostReply_SettledBeforePlayerCommand_SameRequestId()
        {
            var sent = new List<string>();
            var settled = 0;
            string idA = null;
            Assert.IsTrue(_gate.Stage(id =>
            {
                sent.Add("A" + (idA == null || idA == id ? "" : " mã khác"));
                idA = id;
                return Task.FromResult(sent.Count == 1 ? OnlineResult<CommandResponse>.Fail(OnlineStatus.NetworkError) : Reply(CommandCode.Ok));
            }, _ => settled++));
            Assert.IsFalse(_gate.Stage(_ => Task.FromResult(Reply(CommandCode.Ok)), _ => { }), "chỗ đang có lệnh");

            await _gate.SendStagedAsync();
            Assert.AreEqual(0, settled, "chưa rõ kết quả");

            var b = await _gate.RunAsync(id =>
            {
                Assert.AreNotEqual(idA, id);
                sent.Add("B");
                return Task.FromResult(Reply(CommandCode.Ok));
            });
            await _gate.SendStagedAsync();

            Assert.IsTrue(b.Ok);
            CollectionAssert.AreEqual(new[] { "A", "A", "B" }, sent);
            Assert.AreEqual(1, settled);
        }

        // Lô A xong thì lô kế B (Coin quán gom tiếp) được giữ chỗ ngay trong callback: B mất trả lời phải gửi lại bằng mã CỦA B,
        // không mượn mã của A (server sẽ coi là gói đã nhận) và không đổi mã giữa hai lượt (server sẽ cộng hai lần).
        [Test]
        public async Task StagedNextBatch_LostReply_KeepsItsOwnRequestId()
        {
            string idA = null;
            var idsB = new List<string>();
            var settledB = 0;
            _gate.Stage(id =>
            {
                idA = id;
                return Task.FromResult(Reply(CommandCode.Ok));
            }, _ => _gate.Stage(id =>
            {
                idsB.Add(id);
                return Task.FromResult(idsB.Count == 1 ? OnlineResult<CommandResponse>.Fail(OnlineStatus.NetworkError) : Reply(CommandCode.Ok));
            }, _ => settledB++));

            await _gate.SendStagedAsync();
            Assert.AreEqual(1, idsB.Count, "B was sent right after A in the same pass");
            Assert.AreEqual(0, settledB, "B's reply was lost: not settled");

            await _gate.SendStagedAsync();

            Assert.AreEqual(2, idsB.Count);
            Assert.AreEqual(idsB[0], idsB[1], "the retry keeps B's RequestId");
            Assert.AreNotEqual(idA, idsB[0], "B has its own RequestId");
            Assert.AreEqual(1, settledB);
        }

        [Test]
        public async Task Unstage_LateReplyIsIgnored()
        {
            var late = new TaskCompletionSource<OnlineResult<CommandResponse>>();
            var settled = 0;
            _gate.Stage(_ => late.Task, _ => settled++);
            var send = _gate.SendStagedAsync();

            _gate.Unstage();
            late.SetResult(Reply(CommandCode.Ok));
            await send;

            Assert.AreEqual(0, settled);
            Assert.IsTrue(_gate.StagedSend.IsCompleted);
        }

        [Test]
        public async Task Timeout_ShowsLost_RetrySameRequestId()
        {
            var late = new TaskCompletionSource<OnlineResult<CommandResponse>>();
            var ids = new List<string>();
            Action retry = null;
            _gate.Lost += r => retry = r;

            var run = _gate.RunAsync(id =>
            {
                ids.Add(id);
                return ids.Count == 1 ? late.Task : Task.FromResult(Reply(CommandCode.Ok));
            });
            _timers[0].SetResult(true);
            await Until(() => retry != null);
            Assert.IsFalse(run.IsCompleted, "RunAsync stays open while the box is up");

            retry();
            await Until(() => ids.Count == 2);
            Assert.AreEqual(ids[0], ids[1], "retry resends the same RequestId");

            // Câu trả lời muộn của lượt đầu không làm RunAsync xong lần nữa.
            late.SetResult(Reply(CommandCode.NotEnoughGem));
            var result = await run;
            Assert.AreEqual((int)CommandCode.Ok, result.Value.Code);
            Assert.AreEqual(2, ids.Count);
        }

        [Test]
        public async Task Abort_WhileLostBoxUp_ReleasesGate_RetryIsNoOp()
        {
            var seen = new List<bool>();
            _gate.WaitingChanged += seen.Add;
            Action retry = null;
            _gate.Lost += r => retry = r;
            var calls = 0;

            var run = _gate.RunAsync(_ =>
            {
                calls++;
                return Task.FromResult(OnlineResult<CommandResponse>.Fail(OnlineStatus.NetworkError));
            });
            await Until(() => retry != null);

            _gate.Abort();
            var result = await run;
            retry();

            Assert.AreEqual(OnlineStatus.OtherDevice, result.Status);
            Assert.IsFalse(_gate.Busy, "Busy must not stay stuck after the session is dropped");
            CollectionAssert.AreEqual(new[] { true, false }, seen, "a late Retry press does not turn the wait overlay on");
            Assert.AreEqual(1, calls, "a late Retry press sends nothing");

            var next = await _gate.RunAsync(_ => Task.FromResult(Reply(CommandCode.Ok)));
            Assert.IsTrue(next.Ok, "the next command is accepted");
        }

        [Test]
        public async Task Abort_WhileSending_ReleasesGate()
        {
            var hang = new TaskCompletionSource<OnlineResult<CommandResponse>>();
            var lost = 0;
            _gate.Lost += _ => lost++;

            var run = _gate.RunAsync(_ => hang.Task);
            _gate.Abort();
            var result = await run;

            Assert.AreEqual(OnlineStatus.OtherDevice, result.Status);
            Assert.IsFalse(_gate.Busy);
            Assert.AreEqual(0, lost, "no Lost box for a dropped session");
        }

        [Test]
        public void Abort_WhenIdle_DoesNothing()
        {
            _gate.Abort();
            Assert.IsFalse(_gate.Busy);
        }

        [Test]
        public async Task ServerError_ShowsLost()
        {
            var lost = 0;
            Action retry = null;
            _gate.Lost += r =>
            {
                lost++;
                retry = r;
            };
            var tries = 0;

            var run = _gate.RunAsync(_ =>
                Task.FromResult(++tries == 1 ? OnlineResult<CommandResponse>.Fail(OnlineStatus.ServerError) : Reply(CommandCode.Ok)));
            await Until(() => retry != null);
            Assert.AreEqual(1, lost);
            retry();
            retry();

            Assert.IsTrue((await run).Ok);
            Assert.AreEqual(2, tries, "pressing Retry twice sends once");
        }

        [Test]
        public async Task OtherDevice_NoState_TooOld_RaiseEvents_NoRetry()
        {
            var events = new List<string>();
            _gate.Lost += _ => events.Add("lost");
            _gate.OtherDevice += () => events.Add("other");
            _gate.NoState += () => events.Add("nostate");
            _gate.TooOld += () => events.Add("tooold");

            var other = await _gate.RunAsync(_ => Task.FromResult(Reply(CommandCode.OtherDevice)));
            var none = await _gate.RunAsync(_ => Task.FromResult(Reply(CommandCode.NoState)));
            var old = await _gate.RunAsync(_ => Task.FromResult(OnlineResult<CommandResponse>.Fail(OnlineStatus.ClientTooOld)));

            CollectionAssert.AreEqual(new[] { "other", "nostate", "tooold" }, events, "none of them offers Retry");
            Assert.AreEqual(OnlineStatus.OtherDevice, other.Status);
            Assert.IsFalse(none.Ok);
            Assert.AreEqual(OnlineStatus.ClientTooOld, old.Status);
            Assert.IsFalse(_gate.Busy);
        }

        // Bản gửi trễ: báo state mới cho phiên, trả AlreadyDone, không hiện hộp mạng và không gửi lại.
        [Test]
        public async Task AlreadyDone_HandsOverState_NoRetry()
        {
            var state = new ServerState { Gem = 7 };
            ServerState applied = null;
            var lost = 0;
            var calls = 0;
            _gate.AlreadyDone += s => applied = s;
            _gate.Lost += _ => lost++;

            var result = await _gate.RunAsync(_ =>
            {
                calls++;
                return Task.FromResult(OnlineResult<CommandResponse>.Success(new CommandResponse { Code = (int)CommandCode.AlreadyDone, State = state }));
            });

            Assert.AreEqual(OnlineStatus.AlreadyDone, result.Status);
            Assert.AreSame(state, applied);
            Assert.AreEqual((1, 0), (calls, lost));
        }

        [Test]
        public async Task Rejection_ReturnsSuccessWithCode()
        {
            var events = 0;
            _gate.Lost += _ => events++;
            _gate.OtherDevice += () => events++;

            var result = await _gate.RunAsync(_ => Task.FromResult(Reply(CommandCode.NotEnoughGem)));

            Assert.IsTrue(result.Ok, "the service turns the code into its own status");
            Assert.AreEqual((int)CommandCode.NotEnoughGem, result.Value.Code);
            Assert.AreEqual(0, events);
        }

        [Test]
        public async Task WaitingChanged_Sequence()
        {
            var seen = new List<bool>();
            _gate.WaitingChanged += seen.Add;
            Action retry = null;
            _gate.Lost += r => retry = r;
            var tries = 0;

            var run = _gate.RunAsync(_ =>
                Task.FromResult(++tries == 1 ? OnlineResult<CommandResponse>.Fail(OnlineStatus.NetworkError) : Reply(CommandCode.Ok)));
            await Until(() => retry != null);
            CollectionAssert.AreEqual(new[] { true, false }, seen, "on while sending, off while the box is up");

            retry();
            await run;

            CollectionAssert.AreEqual(new[] { true, false, true, false }, seen);
        }
    }
}
