using BunDauPeo.Rules;
using BunDauPeoServer;
using Newtonsoft.Json;

namespace BunDauPeoServer.Tests;

// Giả cho ItchAuth: một danh sách Calls chung để kiểm thứ tự và "không gọi UGS".
public class ItchFakes
{
    public const string ItchToken = "ITCH-ACCESS-TOKEN-xyz";
    public const string Code = "CODE-from-itch-123";
    public const string ServiceToken = "SERVICE-TOKEN-abc";
    public const string KeyIdValue = "KEYID-value";
    public const string KeySecretValue = "KEYSECRET-value";
    public const string Verifier = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQ-._~0123";

    public readonly List<string> Calls = new();
    public readonly List<ItchIdentity> Saved = new();
    public readonly List<string> Logs = new();

    public string? FailAt;                          // tên bước ném lỗi: exchange, profile, revoke, secret, svctoken, link, signin, store
    public bool InvalidGrant;
    public long ItchUserId = 42;
    public string Username = "yuu";
    public LinkOutcome Link = LinkOutcome.Linked;
    public bool? LinkSawPlayerToken;
    public string OwnerPlayerId = "owner-player";
    public string? LastExternalId;

    public ItchAuth Build(string playerId = "me", Func<DateTime>? now = null, ItchRateLimiter? limiter = null,
        string clientId = "client", string redirectUri = "https://x/cb") =>
        new(new Itch(this), new Issuer(this), new Secrets(this), new Store(this), limiter ?? new ItchRateLimiter(),
            playerId, "PLAYER-ACCESS-TOKEN", clientId, redirectUri, now ?? (() => DateTime.UnixEpoch), Logs.Add);

    void Step(string name)
    {
        Calls.Add(name);
        if (FailAt == name) throw new HttpRequestException("boom " + name + " url=https://api.itch.io/?token=" + ItchToken);
    }

    sealed class Itch(ItchFakes f) : IItchApi
    {
        public Task<string> ExchangeCodeAsync(string code, string verifier, string clientId, string redirectUri)
        {
            f.Step("exchange");
            if (f.InvalidGrant) throw new ItchInvalidGrantException();
            return Task.FromResult(ItchToken);
        }
        public Task<ItchProfile> GetProfileAsync(string accessToken)
        {
            f.Step("profile");
            return Task.FromResult(new ItchProfile { Id = f.ItchUserId, Username = f.Username });
        }
        public Task RevokeAsync(string accessToken, string clientId)
        {
            f.Step("revoke");
            return Task.CompletedTask;
        }
    }

    sealed class Secrets(ItchFakes f) : ISecrets
    {
        public Task<string> GetAsync(string name)
        {
            f.Step("secret");
            return Task.FromResult(name == ItchAuth.KeyIdSecret ? KeyIdValue : KeySecretValue);
        }
    }

    sealed class Issuer(ItchFakes f) : IAuthIssuer
    {
        public Task<string> ExchangeServiceTokenAsync(string keyId, string keySecret)
        {
            f.Step("svctoken");
            return Task.FromResult(ServiceToken);
        }
        public Task<LinkOutcome> LinkAsync(string serviceToken, string externalId, string playerAccessToken)
        {
            f.Step("link");
            f.LastExternalId = externalId;
            f.LinkSawPlayerToken = !string.IsNullOrEmpty(playerAccessToken);
            return Task.FromResult(f.Link);
        }
        public Task<PlayerTokens> SignInAsync(string serviceToken, string externalId)
        {
            f.Step("signin");
            return Task.FromResult(new PlayerTokens { IdToken = "OWNER-ID-TOKEN", SessionToken = "OWNER-SESSION", PlayerId = f.OwnerPlayerId });
        }
    }

    sealed class Store(ItchFakes f) : IItchStore
    {
        public Task SaveAsync(ItchIdentity identity)
        {
            f.Step("store");
            f.Saved.Add(identity);
            return Task.CompletedTask;
        }
    }

    public static readonly string[] UgsSteps = { "secret", "svctoken", "link", "signin", "store" };
    public bool CalledUgs => Calls.Any(c => UgsSteps.Contains(c));
}

public class ItchAuthTests
{
    static Task<ItchLoginResponse> Login(ItchAuth auth, int version = ServerProtocol.Version) =>
        auth.LoginAsync(version, ItchFakes.Code, ItchFakes.Verifier);

    [Test]
    public async Task Login_ValidCode_LinkedAndWritesItchKey()
    {
        var f = new ItchFakes();

        var r = await Login(f.Build());

        Assert.That(r.Status, Is.EqualTo(ItchLoginStatus.Linked));
        Assert.That(r.Username, Is.EqualTo("yuu"));
        Assert.That(r.IdToken, Is.Empty);
        Assert.That(f.LastExternalId, Is.EqualTo("itch:42"));
        Assert.That(f.LinkSawPlayerToken, Is.True);
        Assert.That(f.Saved, Has.Count.EqualTo(1));
        Assert.That(f.Saved[0].Id, Is.EqualTo(42));
        Assert.That(f.Saved[0].Username, Is.EqualTo("yuu"));
    }

    [Test]
    public async Task Login_InvalidGrant_InvalidCodeAndNoUgsCall()
    {
        var f = new ItchFakes { InvalidGrant = true };

        var r = await Login(f.Build());

        Assert.That(r.Status, Is.EqualTo(ItchLoginStatus.InvalidCode));
        Assert.That(f.CalledUgs, Is.False);
        Assert.That(f.Saved, Is.Empty);
    }

    [Test]
    public async Task Login_IdentityOwnedByOther_SwitchWithOwnerTokens()
    {
        var f = new ItchFakes { Link = LinkOutcome.Conflict };

        var r = await Login(f.Build(playerId: "me"));

        Assert.That(r.Status, Is.EqualTo(ItchLoginStatus.Switch));
        Assert.That(r.IdToken, Is.EqualTo("OWNER-ID-TOKEN"));
        Assert.That(r.SessionToken, Is.EqualTo("OWNER-SESSION"));
        Assert.That(r.Username, Is.EqualTo("yuu"));
        Assert.That(f.Saved, Is.Empty);   // khoá itch không ghi cho người chưa chuyển
        Assert.That(f.Calls, Does.Contain("revoke"));
    }

    [Test]
    public async Task Login_SamePlayerAgain_LinkedAndPatchesMissingKey()
    {
        var f = new ItchFakes { Link = LinkOutcome.Conflict, OwnerPlayerId = "me" };

        var r = await Login(f.Build(playerId: "me"));

        Assert.That(r.Status, Is.EqualTo(ItchLoginStatus.Linked));
        Assert.That(r.IdToken, Is.Empty);
        Assert.That(f.Saved, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Login_KeyWriteFailsAfterLink_NextCallRecoversAsLinked()
    {
        var f = new ItchFakes { FailAt = "store" };
        var first = await Login(f.Build(playerId: "me"));
        Assert.That(first.Status, Is.EqualTo(ItchLoginStatus.Unavailable));

        // Lần sau: UGS đã liên kết (Conflict, chủ là chính người gọi), khoá được vá.
        f.FailAt = null;
        f.Link = LinkOutcome.Conflict;
        f.OwnerPlayerId = "me";
        var second = await Login(f.Build(playerId: "me"));

        Assert.That(second.Status, Is.EqualTo(ItchLoginStatus.Linked));
        Assert.That(f.Saved, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Login_BadVerifier_RejectedBeforeAnyCall()
    {
        var bad = new[]
        {
            "", null!, new string('a', 42), new string('a', 129),
            new string('a', 42) + "!", new string('a', 42) + " ", new string('a', 42) + "é", new string('a', 42) + "=",
        };
        foreach (var verifier in bad)
        {
            var f = new ItchFakes();
            var r = await f.Build().LoginAsync(ServerProtocol.Version, ItchFakes.Code, verifier);
            Assert.That(r.Status, Is.EqualTo(ItchLoginStatus.InvalidCode), $"verifier: {verifier}");
            Assert.That(f.Calls, Is.Empty, $"verifier: {verifier}");
        }
        foreach (var verifier in new[] { new string('a', 43), new string('A', 128), new string('a', 40) + "-._~" })
            Assert.That(ItchRules.IsValidVerifier(verifier), Is.True, verifier);
    }

    [Test]
    public async Task Login_BadCodeShape_InvalidCodeBeforeAnyCall()
    {
        foreach (var code in new[] { new string('a', ItchRules.MaxCodeLength + 1), "ab cd", "ab\tcd", "ab\ncd", "abé", "ab\u007Fcd" })
        {
            var f = new ItchFakes();
            var r = await f.Build().LoginAsync(ServerProtocol.Version, code, ItchFakes.Verifier);
            Assert.That(r.Status, Is.EqualTo(ItchLoginStatus.InvalidCode), code);
            Assert.That(f.Calls, Is.Empty, code);
        }
        Assert.That(ItchRules.IsValidCode(new string('a', ItchRules.MaxCodeLength)), Is.True);
        Assert.That(ItchRules.IsValidCode("Ab1-_.~"), Is.True);
    }

    [Test]
    public async Task Login_EmptyCode_InvalidCodeBeforeAnyCall()
    {
        var f = new ItchFakes();

        var r = await f.Build().LoginAsync(ServerProtocol.Version, "", ItchFakes.Verifier);

        Assert.That(r.Status, Is.EqualTo(ItchLoginStatus.InvalidCode));
        Assert.That(f.Calls, Is.Empty);
    }

    [Test]
    public async Task Login_ProtocolBelowMin_ClientTooOldBeforeAnyCall()
    {
        var f = new ItchFakes();

        var r = await Login(f.Build(), ServerProtocol.MinProtocolVersion - 1);

        Assert.That(r.Status, Is.EqualTo(ItchLoginStatus.ClientTooOld));
        Assert.That(f.Calls, Is.Empty);
    }

    [Test]
    public async Task Login_ExternalServiceThrowsAtAnyStep_UnavailableAndNothingHalfWritten()
    {
        foreach (var step in new[] { "exchange", "profile", "secret", "svctoken", "link", "store" })
        {
            var f = new ItchFakes { FailAt = step };
            var r = await Login(f.Build());
            Assert.That(r.Status, Is.EqualTo(ItchLoginStatus.Unavailable), step);
            Assert.That(r.IdToken, Is.Empty, step);
            if (step != "store") Assert.That(f.Saved, Is.Empty, step);
        }
        var conflict = new ItchFakes { FailAt = "signin", Link = LinkOutcome.Conflict };
        Assert.That((await Login(conflict.Build())).Status, Is.EqualTo(ItchLoginStatus.Unavailable));
        Assert.That(conflict.Saved, Is.Empty);
    }

    [Test]
    public async Task Login_ProfileFails_StillRevokesToken()
    {
        var f = new ItchFakes { FailAt = "profile" };

        await Login(f.Build());

        Assert.That(f.Calls, Does.Contain("revoke"));
        Assert.That(f.CalledUgs, Is.False);
    }

    [Test]
    public async Task Login_RevokeFails_LoginStillSucceeds()
    {
        var f = new ItchFakes { FailAt = "revoke" };

        var r = await Login(f.Build());

        Assert.That(r.Status, Is.EqualTo(ItchLoginStatus.Linked));
    }

    [Test]
    public async Task Login_RevokedAfterProfileBeforeUgs_AlsoOnSuccess()
    {
        var f = new ItchFakes();

        await Login(f.Build());

        Assert.That(f.Calls.IndexOf("revoke"), Is.GreaterThan(f.Calls.IndexOf("profile")));
        Assert.That(f.Calls.IndexOf("revoke"), Is.LessThan(f.Calls.IndexOf("secret")));
    }

    [Test]
    public async Task Login_SecondCallWithinFiveSeconds_LimitedThenAllowed()
    {
        var f = new ItchFakes();
        var now = DateTime.UnixEpoch;
        var limiter = new ItchRateLimiter();
        var auth = f.Build(now: () => now, limiter: limiter);

        Assert.That((await Login(auth)).Status, Is.EqualTo(ItchLoginStatus.Linked));
        var calls = f.Calls.Count;
        now = now.AddSeconds(4);
        Assert.That((await Login(auth)).Status, Is.EqualTo(ItchLoginStatus.Unavailable));
        Assert.That(f.Calls, Has.Count.EqualTo(calls));   // bị chặn trước khi gọi mạng
        now = now.AddSeconds(2);
        Assert.That((await Login(auth)).Status, Is.EqualTo(ItchLoginStatus.Linked));

        // Giới hạn tính theo người chơi, không chung.
        Assert.That((await Login(f.Build(playerId: "other", now: () => now, limiter: limiter))).Status, Is.EqualTo(ItchLoginStatus.Linked));
    }

    [Test]
    public async Task Login_ConfigEmpty_UnavailableWithoutAnyCall()
    {
        var f = new ItchFakes();

        Assert.That((await Login(f.Build(clientId: ""))).Status, Is.EqualTo(ItchLoginStatus.Unavailable));
        Assert.That((await Login(f.Build(redirectUri: ""))).Status, Is.EqualTo(ItchLoginStatus.Unavailable));
        Assert.That(f.Calls, Is.Empty);
        Assert.That(ItchConfig.IsConfigured, Is.False);   // mã giao để trống ClientId/RedirectUri đến khi user đưa
    }

    [Test]
    public async Task Login_ResponsesAndLogsNeverContainSecrets()
    {
        string[] secrets = { ItchFakes.ItchToken, ItchFakes.Code, ItchFakes.Verifier, ItchFakes.ServiceToken,
            ItchFakes.KeyIdValue, ItchFakes.KeySecretValue, "PLAYER-ACCESS-TOKEN" };
        var cases = new List<ItchFakes>
        {
            new(),
            new() { Link = LinkOutcome.Conflict },
            new() { Link = LinkOutcome.Conflict, OwnerPlayerId = "me" },
            new() { InvalidGrant = true },
        };
        foreach (var step in new[] { "exchange", "profile", "revoke", "secret", "svctoken", "link", "store" })
            cases.Add(new ItchFakes { FailAt = step });

        foreach (var f in cases)
        {
            var r = await Login(f.Build(playerId: "me"));
            // Switch cố ý trả token của CHỦ danh tính (không phải token itch.io/secret); phần còn lại không được chứa bí mật nào.
            var json = JsonConvert.SerializeObject(r) + string.Join("\n", f.Logs);
            foreach (var secret in secrets) Assert.That(json, Does.Not.Contain(secret), $"{f.FailAt}/{r.Status}: {secret}");
            Assert.That(f.Logs, Is.Not.Empty);
        }
    }

    [Test]
    public async Task Login_DtoJson_NumbersFixed()
    {
        var json = JsonConvert.SerializeObject(new ItchLoginResponse { Status = ItchLoginStatus.ClientTooOld });

        Assert.That(json, Does.Contain("\"Status\":4"));
        Assert.That((int)ItchLoginStatus.Linked, Is.EqualTo(0));
        Assert.That((int)ItchLoginStatus.Switch, Is.EqualTo(1));
        Assert.That((int)ItchLoginStatus.InvalidCode, Is.EqualTo(2));
        Assert.That((int)ItchLoginStatus.Unavailable, Is.EqualTo(3));
        Assert.That(ServerProtocol.Version, Is.EqualTo(3));
        Assert.That(ServerProtocol.MinProtocolVersion, Is.EqualTo(3));
        await Task.CompletedTask;
    }

    // ---- Reset giữ khoá itch (spec 7.3) ----

    static readonly DateTime Now = new(2026, 12, 11, 10, 0, 0, DateTimeKind.Utc);

    [Test]
    public async Task Reset_Recreate_KeepsItchKey_DeleteAccountKeepsNothing()
    {
        var store = new FakeStore { State = new ServerState { ActiveSessionId = "sess" } };
        await ServerModule.ResetAsync(store, ServerProtocol.Version, "sess", true, GameDataSource.Data, () => Now);
        Assert.That(store.LastKeep, Is.EqualTo(new[] { "itch" }));

        store = new FakeStore { State = new ServerState { ActiveSessionId = "sess" } };
        await ServerModule.ResetAsync(store, ServerProtocol.Version, "sess", false, GameDataSource.Data, () => Now);
        Assert.That(store.LastKeep, Is.Null);
    }

    [Test]
    public async Task DeleteAllKeys_KeepsListedKeys_AndTerminates()
    {
        var keys = new List<string> { "state", "itch", "save" };
        var deleted = new List<string>();

        await CloudSaveStateStore.DeleteAllKeysAsync(
            () => Task.FromResult<IReadOnlyList<string>>(keys.ToList()),
            k => { keys.Remove(k); deleted.Add(k); return Task.CompletedTask; },
            new[] { "itch" });

        Assert.That(keys, Is.EqualTo(new[] { "itch" }));
        Assert.That(deleted, Is.EquivalentTo(new[] { "state", "save" }));
    }

    [Test]
    public async Task DeleteAllKeys_PhoneWithoutItchKey_DeletesEverythingAsBefore()
    {
        var keys = new List<string> { "state", "save" };

        await CloudSaveStateStore.DeleteAllKeysAsync(
            () => Task.FromResult<IReadOnlyList<string>>(keys.ToList()),
            k => { keys.Remove(k); return Task.CompletedTask; },
            new[] { "itch" });
        Assert.That(keys, Is.Empty);

        keys.AddRange(new[] { "state", "itch" });   // Xoá tài khoản: không giữ gì
        await CloudSaveStateStore.DeleteAllKeysAsync(
            () => Task.FromResult<IReadOnlyList<string>>(keys.ToList()),
            k => { keys.Remove(k); return Task.CompletedTask; });
        Assert.That(keys, Is.Empty);
    }

    [Test]
    public void PlayerIdOf_ReadsSubClaim()
    {
        string B64(string s) => Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(s)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var jwt = B64("{\"alg\":\"x\"}") + "." + B64("{\"sub\":\"player-123\"}") + ".sig";

        Assert.That(HttpAuthIssuer.PlayerIdOf(jwt), Is.EqualTo("player-123"));
    }
}
