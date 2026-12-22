using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using Unity.Services.Authentication;
using Unity.Services.CloudCode;
using Unity.Services.CloudSave;
using Unity.Services.Core;
using UnityEngine;
using PlayerLoadOptions = Unity.Services.CloudSave.Models.Data.Player.LoadOptions;
using ProtectedRead = Unity.Services.CloudSave.Models.Data.Player.ProtectedReadAccessClassOptions;

namespace BunDauPeo.Online
{
    // IAccountService trên UGS Authentication (3.8.1): tên đăng nhập + mật khẩu; Google ở Google qua IGoogleTokenProvider (Sign in with Google, khớp hằng GoogleTypeId bên dưới).
    // Không bao giờ ép liên kết (cờ force của SDK): danh tính đã thuộc người khác thì trả Conflict để UI hỏi chuyển tài khoản.
    public sealed class UgsAccountService : IAccountService
    {
        private const string Log = "[Account]";
        private const string GoogleTypeId = "google-play-games";

        private readonly string _environment;
        private readonly List<string> _names = new();
        private readonly List<AccountMethod> _available = new();
        private readonly IGoogleTokenProvider _google;
        private readonly IItchAuthorizer _itch;
        private const double SwitchTokenSeconds = 120;
        // Token của chủ danh tính itch.io (Switch): chỉ trong bộ nhớ, bỏ khi dùng/đổi người/quá hạn.
        private string _switchId, _switchSession;
        private DateTime _switchExpires;

        // google = null: nền tảng chưa có SDK Google (Editor, WebGL hiện tại) nên không có nút Google.
        public UgsAccountService(string environment, IGoogleTokenProvider google = null, bool allowUserPass = true, IItchAuthorizer itch = null)
        {
            _environment = string.IsNullOrEmpty(environment) ? throw new ArgumentException("environment is required", nameof(environment)) : environment;
            _google = google;
            _itch = itch;
            // Bản web chỉ ẩn danh (D-021): allowUserPass = false thì không còn cách liên kết nào.
            if (google != null) _available.Add(AccountMethod.Google);
            if (allowUserPass) _available.Add(AccountMethod.UserPass);
            // itch.io chưa có OAuth app (ItchConfig trống) thì không có nút: web vẫn chơi ẩn danh.
            if (itch != null && ItchConfig.IsConfigured) _available.Add(AccountMethod.Itch);
        }

        public bool IsLinked => _names.Count > 0;
        public IReadOnlyList<string> LinkedNames => _names;
        public IReadOnlyList<AccountMethod> Available => _available;
        public string ItchName { get; private set; }
        public event Action Changed;

        public async Task RefreshAsync()
        {
            try
            {
                await ReadNamesAsync();
            }
            catch (Exception e)
            {
                // Giữ danh sách cũ: lần vào Hồ sơ sau, hay lần đăng nhập sau, đọc lại.
                Debug.LogWarning($"{Log} refresh failed: {e.Message}");
            }
        }

        private async Task ReadNamesAsync()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized || !AuthenticationService.Instance.IsSignedIn) return;
            var info = await AuthenticationService.Instance.GetPlayerInfoAsync();
            _names.Clear();
            foreach (var identity in info.Identities)
                if (identity.TypeId == GoogleTypeId) _names.Add("Google");
            if (!string.IsNullOrEmpty(info.Username)) _names.Add(info.Username);
            await ReadItchAsync();
        }

        // Hộp Tài khoản đọc IsLinked ngay sau lệnh này: đọc danh tính lỗi thì trả lỗi (Thử lại), không báo "Chưa liên kết" sai.
        public async Task<AccountResult> EnsureSignedInAsync()
        {
            try
            {
                await UgsGameServer.EnsureInitializedAsync(_environment);
                if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
                await ReadNamesAsync();
            }
            catch (Exception e)
            {
                var status = UgsErrors.MapAccount(e, AccountMethod.UserPass, signIn: true);
                Debug.LogWarning($"{Log} anonymous sign in or identity read failed ({status}): {e.Message}");
                return new AccountResult(status);
            }

            return new AccountResult(AccountStatus.Ok);
        }

        // Khoá Protected "itch" do module ghi (Task 3): {id, username}. Không có khoá = chưa liên kết.
        private async Task ReadItchAsync()
        {
            var items = await CloudSaveService.Instance.Data.Player.LoadAsync(
                new HashSet<string> { ServerProtocol.ItchKey }, new PlayerLoadOptions(new ProtectedRead()));
            ItchName = null;
            if (!items.TryGetValue(ServerProtocol.ItchKey, out var item)) return;
            var identity = JsonUtility.FromJson<ItchIdentity>(item.Value.GetAsString());
            ItchName = string.IsNullOrEmpty(identity?.Username) ? "itch.io" : identity.Username;
            _names.Add(ItchName);
        }

        public Task<AccountResult> LinkUserPassAsync(string user, string pass) =>
            LinkAsync(AccountMethod.UserPass, user, () => AuthenticationService.Instance.AddUsernamePasswordAsync(user, pass));

        // Token lấy trước khi đụng tới UGS: đóng hộp chọn tài khoản Google không để lại gì dở.
        public async Task<AccountResult> LinkGoogleAsync()
        {
            var token = await TokenAsync(false);
            if (token.Status != AccountStatus.Ok) return new AccountResult(token.Status);
            return await LinkAsync(AccountMethod.Google, "Google", () => AuthenticationService.Instance.LinkWithGoogleAsync(token.Value));
        }

        public Task<AccountResult> SignInUserPassAsync(string user, string pass) =>
            SignInAsync(AccountMethod.UserPass, () => AuthenticationService.Instance.SignInWithUsernamePasswordAsync(user, pass));

        public async Task<AccountResult> SignInGoogleAsync()
        {
            var token = await TokenAsync(true);
            if (token.Status != AccountStatus.Ok) return new AccountResult(token.Status);
            return await SignInAsync(AccountMethod.Google, () => AuthenticationService.Instance.SignInWithGoogleAsync(token.Value));
        }

        private async Task<(AccountStatus Status, string Value)> TokenAsync(bool signIn)
        {
            if (_google == null) return (AccountStatus.Unavailable, null);
            try
            {
                var token = await _google.GetIdTokenAsync();
                return string.IsNullOrEmpty(token) ? (AccountStatus.Unavailable, null) : (AccountStatus.Ok, token);
            }
            catch (Exception e)
            {
                return (UgsErrors.MapAccount(e, AccountMethod.Google, signIn), null);
            }
        }

        private async Task<AccountResult> LinkAsync(AccountMethod method, string expectedName, Func<Task> link)
        {
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized || !AuthenticationService.Instance.IsSignedIn)
                    return new AccountResult(AccountStatus.Unavailable);
                await link();
            }
            catch (Exception e)
            {
                var status = UgsErrors.MapAccount(e, method, signIn: false);
                Debug.LogWarning($"{Log} link {method} failed ({status}): {e.Message}");
                // Mất trả lời: server đã liên kết nhưng máy nhận lỗi. Đọc lại; đã có đúng tên thì coi như thành công (Thử lại không báo "Tên đã được dùng").
                if (status is AccountStatus.UsernameTaken or AccountStatus.Unavailable or AccountStatus.Offline)
                {
                    await RefreshAsync();
                    if (!AccountRules.HasLinkedName(_names, expectedName)) return new AccountResult(status);
                    Changed.SafeInvoke();
                    return new AccountResult(AccountStatus.Ok);
                }

                return new AccountResult(status);
            }

            await RefreshAsync();
            Changed.SafeInvoke();
            return new AccountResult(AccountStatus.Ok);
        }

        // SDK chỉ cho đăng nhập khi đã đăng xuất: đăng xuất giữ token phiên ẩn danh, lỗi thì đăng nhập ẩn danh lại bằng token đó
        // để không để phiên nửa vời. Mất mạng đúng lúc đó thì Tiêu đề (UgsGameServer.SignInAsync) đăng nhập lại.
        private async Task<AccountResult> SignInAsync(AccountMethod method, Func<Task> signIn)
        {
            var auth = AuthenticationService.Instance;
            var wasSignedIn = false;
            try
            {
                await UgsGameServer.EnsureInitializedAsync(_environment);
                wasSignedIn = auth.IsSignedIn;
                if (wasSignedIn) auth.SignOut(false);
                await signIn();
            }
            catch (Exception e)
            {
                if (wasSignedIn && !auth.IsSignedIn)
                {
                    try
                    {
                        await auth.SignInAnonymouslyAsync();
                    }
                    catch (Exception restore)
                    {
                        Debug.LogWarning($"{Log} cannot restore previous session: {restore.Message}");
                    }
                }

                var status = UgsErrors.MapAccount(e, method, signIn: true);
                Debug.LogWarning($"{Log} sign in {method} failed ({status}): {e.Message}");
                return new AccountResult(status);
            }

            await RefreshAsync();
            Changed.SafeInvoke();
            return new AccountResult(AccountStatus.Ok);
        }

        public async Task<AccountResult> LinkItchAsync()
        {
            if (_itch == null || !ItchConfig.IsConfigured) return new AccountResult(AccountStatus.Unavailable);
            // Cửa sổ itch.io mở trước (trong cú bấm, trước mọi await); đăng nhập ẩn danh nếu chưa thì làm trong lúc người chơi cho phép.
            var auth = await _itch.AuthorizeAsync();
            if (auth.Status != ItchAuthStatus.Ok) return new AccountResult(LocalAccountService.AuthFailure(auth.Status));

            try
            {
                // Tiêu đề chưa đăng nhập ẩn danh lần nào: đăng nhập trước để có người chơi nhận liên kết.
                await UgsGameServer.EnsureInitializedAsync(_environment);
                if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"{Log} itch link: cannot sign in ({e.Message})");
                return new AccountResult(UgsErrors.MapAccount(e, AccountMethod.Itch, signIn: false));
            }

            ItchLoginResponse response;
            try
            {
                // Chỉ code + verifier (server không tin gì khác từ máy). Không log hai giá trị này.
                response = await CloudCodeService.Instance.CallModuleEndpointAsync<ItchLoginResponse>(
                    ServerProtocol.Module, ServerProtocol.ItchLogin,
                    new Dictionary<string, object>
                    {
                        { "protocolVersion", ServerProtocol.Version }, { "code", auth.Code }, { "verifier", auth.Verifier },
                    });
            }
            catch (Exception e)
            {
                var status = UgsErrors.MapAccount(e, AccountMethod.Itch, signIn: false);
                Debug.LogWarning($"{Log} itch link failed ({status})");
                // Mất trả lời: server đã gắn nhưng máy nhận lỗi. Đọc lại; đã có khoá itch thì coi như thành công.
                if (status is AccountStatus.Failed or AccountStatus.Offline)
                {
                    await RefreshAsync();
                    if (ItchName != null)
                    {
                        Changed.SafeInvoke();
                        return new AccountResult(AccountStatus.Ok);
                    }
                }

                return new AccountResult(status);
            }

            switch (response?.Status)
            {
                case ItchLoginStatus.Linked:
                    await RefreshAsync();
                    Changed.SafeInvoke();
                    return new AccountResult(AccountStatus.Ok);
                case ItchLoginStatus.Switch when !string.IsNullOrEmpty(response.IdToken) && !string.IsNullOrEmpty(response.SessionToken):
                    _switchId = response.IdToken;
                    _switchSession = response.SessionToken;
                    _switchExpires = DateTime.UtcNow.AddSeconds(SwitchTokenSeconds);
                    return new AccountResult(AccountStatus.Conflict, response.Username);
                default:
                    Debug.LogWarning($"{Log} itch link refused ({response?.Status})");
                    return new AccountResult(AccountStatus.Failed);
            }
        }

        public void CancelItch() => _itch?.Cancel();
        public void SubmitItchCode(string code) => _itch?.SubmitCode(code);

        public Task<AccountResult> SignOutItchAsync()
        {
            try
            {
                // clearSessionToken: lần mở sau là người chơi ẩn danh mới; người chơi itch.io còn nguyên trên server.
                AuthenticationService.Instance.SignOut(true);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"{Log} itch sign out failed: {e.Message}");
                return Task.FromResult(new AccountResult(AccountStatus.Failed));
            }

            _names.Clear();
            ItchName = null;
            Changed.SafeInvoke();
            return Task.FromResult(new AccountResult(AccountStatus.Ok));
        }

        public async Task<AccountResult> SignInItchAsync()
        {
            var id = _switchId;
            var session = _switchSession;
            var fresh = DateTime.UtcNow <= _switchExpires;
            _switchId = _switchSession = null;
            if (!fresh || string.IsNullOrEmpty(id) || string.IsNullOrEmpty(session)) return new AccountResult(AccountStatus.Failed);
            return await SignInAsync(AccountMethod.Itch, () =>
            {
                AuthenticationService.Instance.ProcessAuthenticationTokens(id, session);
                return Task.CompletedTask;
            });
        }
    }
}
