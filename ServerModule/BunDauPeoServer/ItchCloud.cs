using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using BunDauPeo.Rules;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudSave.Model;

namespace BunDauPeoServer;

// Phần chạm mạng/dịch vụ thật của ItchAuth. dotnet test không chạm các lớp này (test dùng giao diện giả).
// CHƯA XÁC MINH bằng UGS/itch.io thật (Task 1 chờ user): đường dẫn, tiêu đề, tên field dưới đây là theo tài liệu đọc được và
// phải đối chiếu khi thử ở `development`. Không lớp nào log gì; ngoại lệ HttpRequestException có thể chứa URL, nên ItchAuth chỉ log tên kiểu.

public class HttpItchApi : IItchApi
{
    const string Base = "https://api.itch.io";
    readonly HttpClient _http;

    public HttpItchApi(HttpClient http) => _http = http;

    public async Task<string> ExchangeCodeAsync(string code, string verifier, string clientId, string redirectUri)
    {
        using var response = await _http.PostAsync(Base + "/oauth/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["client_id"] = clientId,
            ["code"] = code,
            ["code_verifier"] = verifier,
            ["redirect_uri"] = redirectUri,
        }));
        var body = await response.Content.ReadAsStringAsync();
        // 4xx = itch.io từ chối mã/verifier (invalid_grant); 5xx và mạng = lỗi dịch vụ.
        if ((int)response.StatusCode is >= 400 and < 500) throw new ItchInvalidGrantException();
        response.EnsureSuccessStatusCode();
        var token = JObject.Parse(body)["access_token"]?.Value<string>();
        if (string.IsNullOrEmpty(token)) throw new InvalidOperationException("itch.io token response without access_token");
        return token;
    }

    public async Task<ItchProfile> GetProfileAsync(string accessToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, Base + "/profile");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        using var response = await _http.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var user = JObject.Parse(await response.Content.ReadAsStringAsync())["user"]
            ?? throw new InvalidOperationException("itch.io profile without user");
        return new ItchProfile { Id = user["id"]!.Value<long>(), Username = user["username"]?.Value<string>() ?? "" };
    }

    public async Task RevokeAsync(string accessToken, string clientId)
    {
        using var response = await _http.PostAsync(Base + "/oauth/revoke", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = clientId,
            ["token"] = accessToken,
        }));
        response.EnsureSuccessStatusCode();
    }
}

public class HttpAuthIssuer : IAuthIssuer
{
    // Phiên bản endpoint Token Exchange (v1/v2) chưa xác minh (spec 6.2).
    const string ExchangeUrl = "https://services.api.unity.com/auth/v1/token-exchange";
    const string CustomIdUrl = "https://player-auth.services.api.unity.com/v1/authentication/server/custom-id";

    readonly HttpClient _http;
    readonly IExecutionContext _ctx;

    public HttpAuthIssuer(HttpClient http, IExecutionContext ctx)
    {
        _http = http;
        _ctx = ctx;
    }

    public async Task<string> ExchangeServiceTokenAsync(string keyId, string keySecret)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"{ExchangeUrl}?projectId={_ctx.ProjectId}&environmentId={_ctx.EnvironmentId}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes(keyId + ":" + keySecret)));
        request.Content = new StringContent("{}", Encoding.UTF8, "application/json");
        using var response = await _http.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return JObject.Parse(await response.Content.ReadAsStringAsync())["accessToken"]?.Value<string>()
            ?? throw new InvalidOperationException("token exchange without accessToken");
    }

    public async Task<LinkOutcome> LinkAsync(string serviceToken, string externalId, string playerAccessToken)
    {
        using var response = await PostCustomIdAsync(serviceToken, externalId, playerAccessToken);
        if (response.StatusCode == System.Net.HttpStatusCode.Conflict) return LinkOutcome.Conflict;
        response.EnsureSuccessStatusCode();
        return LinkOutcome.Linked;
    }

    public async Task<PlayerTokens> SignInAsync(string serviceToken, string externalId)
    {
        using var response = await PostCustomIdAsync(serviceToken, externalId, null);
        response.EnsureSuccessStatusCode();
        var json = JObject.Parse(await response.Content.ReadAsStringAsync());
        var idToken = json["idToken"]?.Value<string>() ?? throw new InvalidOperationException("custom-id without idToken");
        return new PlayerTokens
        {
            IdToken = idToken,
            SessionToken = json["sessionToken"]?.Value<string>() ?? "",
            PlayerId = PlayerIdOf(idToken),
        };
    }

    Task<HttpResponseMessage> PostCustomIdAsync(string serviceToken, string externalId, string? playerAccessToken)
    {
        var body = new JObject { ["externalId"] = externalId };
        if (playerAccessToken != null) body["accessToken"] = playerAccessToken;
        var request = new HttpRequestMessage(HttpMethod.Post, CustomIdUrl)
        {
            Content = new StringContent(body.ToString(Formatting.None), Encoding.UTF8, "application/json"),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", serviceToken);
        request.Headers.Add("ProjectId", _ctx.ProjectId);
        request.Headers.Add("UnityEnvironment", _ctx.EnvironmentName);
        return _http.SendAsync(request);
    }

    // Người chơi UGS = claim "sub" của idToken (JWT; chỉ đọc, không kiểm chữ ký vì token vừa do UGS trả trực tiếp qua HTTPS).
    public static string PlayerIdOf(string jwt)
    {
        var payload = jwt.Split('.')[1].Replace('-', '+').Replace('_', '/');
        payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
        return JObject.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(payload)))["sub"]?.Value<string>() ?? "";
    }
}

public class CloudSecrets : ISecrets
{
    readonly IExecutionContext _ctx;
    readonly IGameApiClient _api;

    public CloudSecrets(IExecutionContext ctx, IGameApiClient api)
    {
        _ctx = ctx;
        _api = api;
    }

    public async Task<string> GetAsync(string name) => (await _api.SecretManager.GetSecret(_ctx, name)).Value;
}

// Khoá "itch" lớp Protected, cùng cách khoá "state"; ghi đè không cần write lock (không có trạng thái cạnh tranh).
public class CloudSaveItchStore : IItchStore
{
    readonly IExecutionContext _ctx;
    readonly IGameApiClient _api;

    public CloudSaveItchStore(IExecutionContext ctx, IGameApiClient api)
    {
        _ctx = ctx;
        _api = api;
    }

    public Task SaveAsync(ItchIdentity identity) =>
        _api.CloudSaveData.SetProtectedItemAsync(_ctx, _ctx.ServiceToken, _ctx.ProjectId, _ctx.PlayerId,
            new SetItemBody(ServerProtocol.ItchKey, StateJson.To(identity), null));
}
