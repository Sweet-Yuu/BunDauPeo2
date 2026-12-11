using System;
using System.Threading.Tasks;
using BunDauPeo.Rules;
using UnityEngine;

namespace BunDauPeo.Core
{
    // Phần trình duyệt mà ItchAuthorizer cần (WebGL: ItchBridge.jslib; Editor/test: giả).
    public interface IItchBrowser
    {
        // Mở cửa sổ OAuth ngay trong cú bấm; false = bị chặn. Chỉ nhận message từ expectedOrigin và từ cửa sổ vừa mở.
        bool Open(string url, string expectedOrigin);

        // Message JSON kế tiếp đã qua kiểm origin/source, hoặc null.
        string Poll();

        byte[] Random(int count);

        void Close();
    }

    [Serializable]
    public class ItchBrowserMessage
    {
        public string type = "";
        public string code = "";
        public string state = "";
        public string error = "";
    }

    // OAuth itch.io code + PKCE (spec 6.1, 8.1): sinh verifier/state, mở cửa sổ, nhận mã từ trang trung gian (hoặc dán tay).
    // verifier và state chỉ nằm trong bộ nhớ. Không log code/verifier. Không thread (chạy cả WebGL): chờ bằng Tick từ vòng khung hình.
    public sealed class ItchAuthorizer : IItchAuthorizer
    {
        public const string MessageType = "bdp-itch-oauth";
        public const double TimeoutSeconds = 300;
        private const int MaxPastedLength = 512;

        private readonly IItchBrowser _browser;
        private readonly Func<double> _now;
        private readonly string _clientId, _redirectUri, _authorizeUrl;
        private readonly bool _pump;
        private TaskCompletionSource<ItchAuthResult> _pending;
        private string _verifier, _state;
        private double _deadline;

        // pump = false: test tự gọi Tick/Accept. now: giờ chạy (giây), test giả.
        public ItchAuthorizer(IItchBrowser browser, Func<double> now = null, bool pump = true,
            string clientId = ItchConfig.ClientId, string redirectUri = ItchConfig.RedirectUri, string authorizeUrl = ItchConfig.AuthorizeUrl)
        {
            _browser = browser ?? throw new ArgumentNullException(nameof(browser));
            _now = now ?? (() => Time.realtimeSinceStartupAsDouble);
            _pump = pump;
            _clientId = clientId;
            _redirectUri = redirectUri;
            _authorizeUrl = authorizeUrl;
        }

        // Nguồn gốc (scheme + host) của trang trung gian: trang gửi message về, game chỉ nghe nguồn này.
        public static string OriginOf(string redirectUri) =>
            Uri.TryCreate(redirectUri, UriKind.Absolute, out var uri) ? uri.GetLeftPart(UriPartial.Authority) : "";

        public string BuildUrl(string challenge, string state) =>
            $"{_authorizeUrl}?client_id={Uri.EscapeDataString(_clientId)}&scope={Uri.EscapeDataString("profile:me")}" +
            $"&redirect_uri={Uri.EscapeDataString(_redirectUri)}&response_type=code&code_challenge={challenge}" +
            $"&code_challenge_method=S256&state={state}";

        // Không await gì trước browser.Open: cửa sổ phải mở trong cú bấm.
        public Task<ItchAuthResult> AuthorizeAsync()
        {
            Finish(ItchAuthStatus.Cancelled);
            _verifier = Pkce.NewVerifier(_browser.Random);
            _state = Pkce.NewState(_browser.Random);
            var url = BuildUrl(Pkce.Challenge(_verifier), _state);
            if (!_browser.Open(url, OriginOf(_redirectUri)))
            {
                _verifier = _state = null;
                return Task.FromResult(new ItchAuthResult(ItchAuthStatus.Blocked));
            }

            _pending = new TaskCompletionSource<ItchAuthResult>();
            _deadline = _now() + TimeoutSeconds;
            if (_pump) _ = PumpAsync(_pending);
            return _pending.Task;
        }

        // Một message từ cửa sổ OAuth (đã qua kiểm origin + source ở cầu nối). Sai type/state thì bỏ, vẫn chờ.
        public void Accept(string json)
        {
            if (_pending == null || string.IsNullOrEmpty(json)) return;
            ItchBrowserMessage message;
            try
            {
                message = JsonUtility.FromJson<ItchBrowserMessage>(json);
            }
            catch (ArgumentException)
            {
                return;
            }

            if (message == null || message.type != MessageType || message.state != _state) return;
            if (!string.IsNullOrEmpty(message.error)) Finish(ItchAuthStatus.Cancelled);
            else if (!string.IsNullOrEmpty(message.code)) Complete(message.code);
        }

        public void SubmitCode(string code)
        {
            if (_pending == null || code == null) return;
            code = code.Trim();
            if (code.Length == 0 || code.Length > MaxPastedLength) return;
            foreach (var c in code)
                if (char.IsWhiteSpace(c) || char.IsControl(c)) return;
            Complete(code);
        }

        public void Cancel() => Finish(ItchAuthStatus.Cancelled);

        public void Tick(double now)
        {
            if (_pending != null && now > _deadline) Finish(ItchAuthStatus.Timeout);
        }

        private void Complete(string code)
        {
            var verifier = _verifier;
            var pending = _pending;
            Clear();
            pending.TrySetResult(new ItchAuthResult(ItchAuthStatus.Ok, code, verifier));
        }

        private void Finish(ItchAuthStatus status)
        {
            var pending = _pending;
            if (pending == null) return;
            Clear();
            pending.TrySetResult(new ItchAuthResult(status));
        }

        private void Clear()
        {
            _pending = null;
            _verifier = _state = null;
            _browser.Close();
        }

        private async Task PumpAsync(TaskCompletionSource<ItchAuthResult> mine)
        {
            while (_pending == mine)
            {
                await Awaitable.NextFrameAsync();
                if (_pending != mine) return;
                Tick(_now());
                var message = _pending == mine ? _browser.Poll() : null;
                if (message != null) Accept(message);
            }
        }
    }
}
