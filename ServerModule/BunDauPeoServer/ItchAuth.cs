using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BunDauPeo.Rules;

namespace BunDauPeoServer;

// itch.io từ chối mã/verifier (invalid_grant, mã dùng lại hoặc hết hạn).
public class ItchInvalidGrantException : Exception
{
}

public class ItchProfile
{
    public long Id;
    public string Username = "";
}

public interface IItchApi
{
    // Ném ItchInvalidGrantException khi itch.io từ chối; lỗi khác (mạng, timeout) ném tự do.
    Task<string> ExchangeCodeAsync(string code, string verifier, string clientId, string redirectUri);
    Task<ItchProfile> GetProfileAsync(string accessToken);
    Task RevokeAsync(string accessToken, string clientId);
}

public class PlayerTokens
{
    public string IdToken = "";
    public string SessionToken = "";
    public string PlayerId = "";
}

public enum LinkOutcome
{
    Linked,
    Conflict,   // externalId đã thuộc người chơi khác
}

public interface IAuthIssuer
{
    Task<string> ExchangeServiceTokenAsync(string keyId, string keySecret);

    // Gắn externalId vào người chơi đang gọi (kèm access token của họ).
    Task<LinkOutcome> LinkAsync(string serviceToken, string externalId, string playerAccessToken);

    // Đăng nhập Custom ID KHÔNG kèm token người chơi: trả token của chủ danh tính.
    Task<PlayerTokens> SignInAsync(string serviceToken, string externalId);
}

public interface ISecrets
{
    Task<string> GetAsync(string name);
}

public interface IItchStore
{
    Task SaveAsync(ItchIdentity identity);
}

// Giới hạn 1 lần/5 giây/người chơi, đếm trong bộ nhớ module.
// shortcut: mỗi instance module có bộ đếm riêng, nhiều instance thì lỏng hơn 5 giây; nâng lên khoá Cloud Save nếu bị lạm dụng.
public class ItchRateLimiter
{
    public static readonly TimeSpan Window = TimeSpan.FromSeconds(5);
    readonly Dictionary<string, DateTime> _last = new();

    public bool TryAcquire(string playerId, DateTime now)
    {
        lock (_last)
        {
            if (_last.Count > 1000)
            {
                foreach (var key in new List<string>(_last.Keys))
                    if (now - _last[key] >= Window) _last.Remove(key);
            }
            if (_last.TryGetValue(playerId, out var t) && now - t < Window) return false;
            _last[playerId] = now;
            return true;
        }
    }
}

// Spec 6.1. Máy chỉ gửi code + verifier; user id/tên lấy từ /profile do chính server gọi.
// KHÔNG log code, verifier, token, secret, response: log chỉ ghi trạng thái và tên kiểu lỗi.
public class ItchAuth
{
    public const string KeyIdSecret = "UGS_SA_KEY_ID";
    public const string KeySecretSecret = "UGS_SA_KEY_SECRET";

    readonly IItchApi _itch;
    readonly IAuthIssuer _issuer;
    readonly ISecrets _secrets;
    readonly IItchStore _store;
    readonly ItchRateLimiter _limiter;
    readonly string _playerId;
    readonly string _playerAccessToken;
    readonly string _clientId;
    readonly string _redirectUri;
    readonly Func<DateTime> _now;
    readonly Action<string> _log;

    public ItchAuth(IItchApi itch, IAuthIssuer issuer, ISecrets secrets, IItchStore store, ItchRateLimiter limiter,
        string playerId, string playerAccessToken, string clientId, string redirectUri, Func<DateTime> now, Action<string> log)
    {
        _itch = itch;
        _issuer = issuer;
        _secrets = secrets;
        _store = store;
        _limiter = limiter;
        _playerId = playerId;
        _playerAccessToken = playerAccessToken;
        _clientId = clientId;
        _redirectUri = redirectUri;
        _now = now;
        _log = log;
    }

    public async Task<ItchLoginResponse> LoginAsync(int protocolVersion, string code, string verifier)
    {
        if (protocolVersion < ServerProtocol.MinProtocolVersion) return Done(ItchLoginStatus.ClientTooOld);
        if (!ItchRules.IsValidCode(code) || !ItchRules.IsValidVerifier(verifier)) return Done(ItchLoginStatus.InvalidCode);
        if (string.IsNullOrEmpty(_clientId) || string.IsNullOrEmpty(_redirectUri)) return Done(ItchLoginStatus.Unavailable);
        if (!_limiter.TryAcquire(_playerId, _now())) return Done(ItchLoginStatus.Unavailable);

        ItchProfile profile;
        try
        {
            profile = await FetchProfileAsync(code, verifier);
        }
        catch (ItchInvalidGrantException)
        {
            return Done(ItchLoginStatus.InvalidCode);
        }
        catch (Exception e)
        {
            return Failed(e);
        }

        try
        {
            var keyId = await _secrets.GetAsync(KeyIdSecret);
            var keySecret = await _secrets.GetAsync(KeySecretSecret);
            var serviceToken = await _issuer.ExchangeServiceTokenAsync(keyId, keySecret);
            var externalId = ItchRules.ExternalId(profile.Id);
            var identity = new ItchIdentity { Id = profile.Id, Username = profile.Username };

            if (await _issuer.LinkAsync(serviceToken, externalId, _playerAccessToken) == LinkOutcome.Linked)
            {
                await _store.SaveAsync(identity);
                return Done(ItchLoginStatus.Linked, profile.Username);
            }

            // Đã có chủ: chủ là chính người gọi (mất trả lời lần trước) thì vá khoá và coi như Linked; người khác thì Switch.
            var owner = await _issuer.SignInAsync(serviceToken, externalId);
            if (owner.PlayerId == _playerId)
            {
                await _store.SaveAsync(identity);
                return Done(ItchLoginStatus.Linked, profile.Username);
            }
            var response = Done(ItchLoginStatus.Switch, profile.Username);
            response.IdToken = owner.IdToken;
            response.SessionToken = owner.SessionToken;
            return response;
        }
        catch (Exception e)
        {
            return Failed(e);
        }
    }

    // Token itch.io chỉ sống trong hàm này: thu hồi ngay sau /profile (cả khi /profile lỗi), không lưu, không log.
    async Task<ItchProfile> FetchProfileAsync(string code, string verifier)
    {
        var token = await _itch.ExchangeCodeAsync(code, verifier, _clientId, _redirectUri);
        try
        {
            return await _itch.GetProfileAsync(token);
        }
        finally
        {
            try { await _itch.RevokeAsync(token, _clientId); }
            catch (Exception) { /* thu hồi hỏng không chặn đăng nhập; token không lưu ở đâu */ }
        }
    }

    ItchLoginResponse Done(ItchLoginStatus status, string username = "")
    {
        _log("ItchLogin: " + status);
        return new ItchLoginResponse { Status = status, Username = username };
    }

    ItchLoginResponse Failed(Exception e)
    {
        _log("ItchLogin: Unavailable (" + e.GetType().Name + ")");
        return new ItchLoginResponse { Status = ItchLoginStatus.Unavailable };
    }
}
