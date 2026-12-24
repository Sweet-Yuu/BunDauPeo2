using System;
using System.Threading.Tasks;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.Core
{
    // Cổng một lệnh mỗi lúc cho mọi lệnh server do người chơi bấm (spec con 6.3, 7.1): giữ mã RequestId qua các lần Thử lại,
    // hẹn 10 giây, bật/tắt màn chờ. Lệnh lỗi mạng chờ người chơi bấm Thử lại; kết quả cuối mới trả về cho service.
    public sealed class CommandGate
    {
        public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

        private readonly Func<TimeSpan, Task> _delay;
        private bool _waiting;
        private TaskCompletionSource<bool> _abort;
        private BackgroundCommand _background;
        private Task _backgroundSend;

        // Lệnh nền đã giữ chỗ: mã cố định tới khi server trả lời dứt khoát.
        private sealed class BackgroundCommand
        {
            public readonly string RequestId = Guid.NewGuid().ToString("N");
            public readonly TaskCompletionSource<bool> Abort = new(TaskCreationOptions.RunContinuationsAsynchronously);
            public Func<string, Task<OnlineResult<CommandResponse>>> Call;
            public Action<OnlineResult<CommandResponse>> Settled;
        }

        public CommandGate(Func<TimeSpan, Task> delay) => _delay = delay ?? throw new ArgumentNullException(nameof(delay));

        public bool Busy { get; private set; }

        // true khi bắt đầu gửi, false khi xong hoặc khi mở hộp Mất kết nối, true lại khi Thử lại.
        public event Action<bool> WaitingChanged;

        // Mất kết nối: người nghe mở hộp và gọi retry khi bấm Thử lại (gửi lại cùng RequestId).
        public event Action<Action> Lost;
        public event Action OtherDevice;
        public event Action NoState;
        // Máy cũ hơn server, hoặc số liệu trận khác server (DataMismatch): cùng một hộp Cần cập nhật.
        public event Action TooOld;
        // Lệnh này server đã chạy từ trước: người nghe áp state mới, không ai được gửi lại bằng mã mới.
        public event Action<ServerState> AlreadyDone;

        // Đồng hồ thật, không phụ thuộc timeScale; chờ theo khung hình nên chạy cả WebGL (Task.Delay cần luồng thời gian).
        public static async Task RealtimeDelay(TimeSpan time)
        {
            var end = Time.realtimeSinceStartup + (float)time.TotalSeconds;
            while (Time.realtimeSinceStartup < end) await Awaitable.NextFrameAsync();
        }

        public async Task<OnlineResult<CommandResponse>> RunAsync(Func<string, Task<OnlineResult<CommandResponse>>> call)
        {
            if (call == null) throw new ArgumentNullException(nameof(call));
            // Nút bị gọi hai lần: lần hai không gửi gì.
            if (Busy) return OnlineResult<CommandResponse>.Fail(OnlineStatus.ServerError);

            Busy = true;
            var requestId = Guid.NewGuid().ToString("N");
            var abort = _abort = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            SetWaiting(true);
            try
            {
                if (_backgroundSend != null) await Task.WhenAny(_backgroundSend, abort.Task);
                if (abort.Task.IsCompleted) return OnlineResult<CommandResponse>.Fail(OnlineStatus.OtherDevice);

                // Server chỉ trả lại kết quả đầy đủ cho lệnh cuối: lệnh nền chưa rõ kết quả phải ngã ngũ TRƯỚC khi lệnh này thành lệnh cuối,
                // nếu không lần gửi lại sau chỉ nhận AlreadyDone, hoặc bị cộng tiền lần hai khi mã đã rơi khỏi sổ.
                // while: lô cũ xong thì người giữ chỗ có thể xếp ngay lô kế (phần Coin kiếm thêm), lệnh này cũng cần nó.
                while (_background != null)
                {
                    var background = _background;
                    var answer = await SendUntilAnsweredAsync(background.Call, background.RequestId, abort.Task);
                    if (IsUnknown(answer) || abort.Task.IsCompleted) return answer;
                    var settled = Resolve(answer);
                    Settle(background, settled);
                    // AlreadyDone: lệnh nền đã vào sổ từ trước, lệnh của người chơi vẫn đi tiếp.
                    if (!settled.Ok && settled.Status != OnlineStatus.AlreadyDone) return settled;
                }

                var result = await SendUntilAnsweredAsync(call, requestId, abort.Task);
                return IsUnknown(result) || abort.Task.IsCompleted ? result : Resolve(result);
            }
            finally
            {
                if (_abort == abort) _abort = null;
                Busy = false;
                SetWaiting(false);
            }
        }

        // Gửi, hiện hộp Mất kết nối và gửi lại cùng mã cho tới khi server trả lời dứt khoát.
        private async Task<OnlineResult<CommandResponse>> SendUntilAnsweredAsync(Func<string, Task<OnlineResult<CommandResponse>>> call,
            string requestId, Task abort)
        {
            while (true)
            {
                var result = await AttemptAsync(call, requestId, abort);
                if (abort.IsCompleted) return OnlineResult<CommandResponse>.Fail(OnlineStatus.OtherDevice);
                if (!IsUnknown(result)) return result;
                // Không ai nghe thì không có ai bấm Thử lại: trả lỗi luôn thay vì treo mãi.
                if (Lost == null) return result;
                await WaitForRetryAsync(abort);
                if (abort.IsCompleted) return OnlineResult<CommandResponse>.Fail(OnlineStatus.OtherDevice);
            }
        }

        // Không biết server đã ghi hay chưa.
        private static bool IsUnknown(OnlineResult<CommandResponse> result) =>
            result.Status == OnlineStatus.NetworkError || result.Status == OnlineStatus.ServerError;

        // Giữ chỗ một lệnh không do người chơi bấm (Coin quán); chưa gửi. Lệnh người chơi kế tiếp tự gửi nó trước.
        // settled chạy đúng một lần khi server trả lời dứt khoát, không chạy nếu lệnh bị bỏ. false: chỗ đang có lệnh khác.
        public bool Stage(Func<string, Task<OnlineResult<CommandResponse>>> call, Action<OnlineResult<CommandResponse>> settled)
        {
            if (call == null) throw new ArgumentNullException(nameof(call));
            if (settled == null) throw new ArgumentNullException(nameof(settled));
            if (_background != null) return false;
            _background = new BackgroundCommand { Call = call, Settled = settled };
            return true;
        }

        // Gửi lệnh đã giữ chỗ một lượt, không màn chờ, không hộp Mất kết nối. Cổng bận thì bỏ lượt; mất trả lời thì giữ nguyên mã cho lượt sau.
        public Task SendStagedAsync()
        {
            if (_backgroundSend != null) return _backgroundSend;
            if (Busy || _background == null) return Task.CompletedTask;
            var send = SendOnceAsync(_background);
            if (!send.IsCompleted) _backgroundSend = send;
            return send;
        }

        // Lượt gửi nền đang bay; đã xong khi không có lượt nào.
        public Task StagedSend => _backgroundSend ?? Task.CompletedTask;

        // Bỏ lệnh đã giữ chỗ (Reset, đổi tài khoản): không gửi nữa, câu trả lời muộn bị bỏ qua.
        public void Unstage()
        {
            var background = _background;
            _background = null;
            background?.Abort.TrySetResult(true);
        }

        private async Task SendOnceAsync(BackgroundCommand background)
        {
            try
            {
                // while: như RunAsync, lô cũ xong thì gửi luôn lô kế, nếu không hàng chờ mãi chậm một lô sau một lần mất trả lời.
                while (background != null)
                {
                    var result = await AttemptAsync(background.Call, background.RequestId, background.Abort.Task);
                    if (background.Abort.Task.IsCompleted || IsUnknown(result)) return;
                    Settle(background, Resolve(result));
                    background = _background;
                }
            }
            finally
            {
                _backgroundSend = null;
            }
        }

        private void Settle(BackgroundCommand background, OnlineResult<CommandResponse> result)
        {
            if (_background != background) return;
            _background = null;
            background.Settled.SafeInvoke(result);
        }

        // Phiên bị bỏ (Về Tiêu đề, Shutdown) khi lệnh còn chờ: nhả cổng, nếu không Busy kẹt và mọi lệnh sau bị bỏ im lặng.
        public void Abort()
        {
            Unstage();
            _abort?.TrySetResult(true);
        }

        private async Task<OnlineResult<CommandResponse>> AttemptAsync(Func<string, Task<OnlineResult<CommandResponse>>> call, string requestId, Task abort)
        {
            var sending = SafeCall(call, requestId);
            var timer = _delay(Timeout);
            // Hết giờ thì bỏ câu trả lời muộn của lượt này; server vẫn có thể đã ghi, Thử lại cùng RequestId lấy lại kết quả đó.
            var first = await Task.WhenAny(sending, timer, abort);
            return first == sending ? await sending : OnlineResult<CommandResponse>.Fail(OnlineStatus.NetworkError);
        }

        // IGameServer hứa không ném; nếu vẫn ném thì coi như lỗi server, không để Task lỗi không ai đọc.
        private static async Task<OnlineResult<CommandResponse>> SafeCall(Func<string, Task<OnlineResult<CommandResponse>>> call, string requestId)
        {
            try
            {
                return await call(requestId);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                return OnlineResult<CommandResponse>.Fail(OnlineStatus.ServerError);
            }
        }

        private async Task WaitForRetryAsync(Task abort)
        {
            var retried = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            SetWaiting(false);
            var used = false;
            Lost.SafeInvoke(() =>
            {
                if (used || abort.IsCompleted) return;
                used = true;
                SetWaiting(true);
                retried.TrySetResult(true);
            });
            await Task.WhenAny(retried.Task, abort);
        }

        // Mã từ chối theo luật (không đủ Gem…) trả Success để service đổi sang trạng thái của nó; các mã dưới đây xử lý chung một chỗ.
        private OnlineResult<CommandResponse> Resolve(OnlineResult<CommandResponse> result)
        {
            if (result.Status == OnlineStatus.ClientTooOld)
            {
                TooOld.SafeInvoke();
                return result;
            }

            if (!result.Ok) return result;
            switch ((CommandCode)result.Value.Code)
            {
                case CommandCode.OtherDevice:
                    OtherDevice.SafeInvoke();
                    return OnlineResult<CommandResponse>.Fail(OnlineStatus.OtherDevice);
                case CommandCode.NoState:
                    NoState.SafeInvoke();
                    return OnlineResult<CommandResponse>.Fail(OnlineStatus.ServerError);
                case CommandCode.DataMismatch:
                    TooOld.SafeInvoke();
                    return OnlineResult<CommandResponse>.Fail(OnlineStatus.ClientTooOld);
                case CommandCode.AlreadyDone:
                    AlreadyDone.SafeInvoke(result.Value.State);
                    return OnlineResult<CommandResponse>.Fail(OnlineStatus.AlreadyDone);
                default:
                    return result;
            }
        }

        private void SetWaiting(bool waiting)
        {
            if (_waiting == waiting) return;
            _waiting = waiting;
            WaitingChanged.SafeInvoke(waiting);
        }
    }
}
