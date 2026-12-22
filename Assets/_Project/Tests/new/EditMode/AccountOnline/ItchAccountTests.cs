using System.Collections.Generic;
using System.Threading.Tasks;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Đăng nhập itch.io (D-021 Task 4): PKCE và luật AccountFlow chạy bằng giả, chưa có trình duyệt.
    public class ItchAccountTests
    {
        private sealed class FakeAuthorizer : IItchAuthorizer
        {
            public void SubmitCode(string code) { }
            public void Cancel() { }
            public ItchAuthStatus Status = ItchAuthStatus.Ok;
            public int Calls;

            public Task<ItchAuthResult> AuthorizeAsync()
            {
                Calls++;
                return Task.FromResult(new ItchAuthResult(Status, "code", new string('a', 43)));
            }
        }

        private LocalAccountDirectory _directory;
        private FakeAuthorizer _auth;
        private LocalAccountService _owner;
        private LocalAccountService _anonymous;
        private List<string> _calls;
        private bool _hasProgress;

        [SetUp]
        public void SetUp()
        {
            _directory = new LocalAccountDirectory();
            _auth = new FakeAuthorizer();
            _owner = new LocalAccountService("b", _directory, userPass: false, itch: _auth);
            _owner.LinkItchAsync().GetAwaiter().GetResult();
            _anonymous = new LocalAccountService("a", _directory, userPass: false, itch: _auth);
            _calls = new List<string>();
            _hasProgress = true;
            _auth.Calls = 0;
        }

        private AccountFlow Flow() => new(_anonymous, new AccountSwitcher(async signIn =>
        {
            _calls.Add("stopSync");
            var result = await signIn();
            if (result.Ok) _calls.Add("shutdown");
            return result;
        }), () => _calls.Add("title"), () => _hasProgress);

        private static AccountResult Run(Task<AccountResult> task) => task.GetAwaiter().GetResult();

        // RFC 7636 phụ lục B.
        [Test]
        public void Pkce_Challenge_MatchesRfcVector()
        {
            Assert.AreEqual("E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM", Pkce.Challenge("dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk"));
        }

        [Test]
        public void Pkce_Verifier_IsValidForServer_StateLongAndDifferent()
        {
            var verifier = Pkce.NewVerifier(Pkce.SystemRandom);
            Assert.IsTrue(ItchRules.IsValidVerifier(verifier), "server rejects anything else before any network call");
            var a = Pkce.NewState(Pkce.SystemRandom);
            var b = Pkce.NewState(Pkce.SystemRandom);
            Assert.GreaterOrEqual(a.Length, 21, "16 bytes in base64url");
            Assert.AreNotEqual(a, b);
            Assert.AreNotEqual(verifier, Pkce.NewVerifier(Pkce.SystemRandom));
        }

        [Test]
        public void Link_FirstTime_Ok_NameShown()
        {
            _anonymous.ItchAccount = "fresh";
            Assert.AreEqual(AccountStatus.Ok, Run(Flow().LinkAsync(AccountMethod.Itch, "", "")).Status);
            Assert.IsTrue(_anonymous.IsLinked);
            Assert.AreEqual("fresh", _anonymous.ItchName);
        }

        [Test]
        public void Link_Taken_WithProgress_ConflictCarriesName_CancelCallsNothing()
        {
            var flow = Flow();
            var result = Run(flow.LinkAsync(AccountMethod.Itch, "", ""));

            Assert.AreEqual(AccountStatus.Conflict, result.Status);
            Assert.AreEqual("itch-user", result.Detail);
            Assert.AreEqual("a", _anonymous.PlayerId);
            CollectionAssert.IsEmpty(_calls, "Cancel = nothing more is called");
        }

        [Test]
        public void Link_Taken_ThenSwitch_SignsOutThenInThenTitle()
        {
            var flow = Flow();
            Run(flow.LinkAsync(AccountMethod.Itch, "", ""));

            Assert.AreEqual(AccountStatus.Ok, Run(flow.SignInAsync(AccountMethod.Itch, "", "", confirmedLoss: true)).Status);

            CollectionAssert.AreEqual(new[] { "stopSync", "shutdown", "title" }, _calls);
            Assert.AreEqual("b", _anonymous.PlayerId);
            Assert.AreEqual("itch-user", _anonymous.ItchName);
        }

        [Test]
        public void Link_Taken_NoProgress_SwitchesWithoutAsking()
        {
            _hasProgress = false;

            Assert.AreEqual(AccountStatus.Ok, Run(Flow().LinkAsync(AccountMethod.Itch, "", "")).Status);

            Assert.AreEqual("b", _anonymous.PlayerId);
            CollectionAssert.AreEqual(new[] { "stopSync", "shutdown", "title" }, _calls);
        }

        [Test]
        public void Link_AuthorizerFailures_MapAndChangeNothing()
        {
            var expected = new Dictionary<ItchAuthStatus, AccountStatus>
            {
                { ItchAuthStatus.Cancelled, AccountStatus.Cancelled },
                { ItchAuthStatus.Blocked, AccountStatus.Blocked },
                { ItchAuthStatus.Timeout, AccountStatus.TimedOut },
            };
            foreach (var pair in expected)
            {
                _auth.Status = pair.Key;
                Assert.AreEqual(pair.Value, Run(Flow().LinkAsync(AccountMethod.Itch, "", "")).Status, pair.Key.ToString());
            }

            Assert.IsFalse(_anonymous.IsLinked);
            Assert.AreEqual("a", _anonymous.PlayerId);
            CollectionAssert.IsEmpty(_calls);
        }

        [Test]
        public void Link_Offline_NoHalfState_SignInWithoutPendingFails()
        {
            _anonymous.Offline = true;
            Assert.AreEqual(AccountStatus.Offline, Run(Flow().LinkAsync(AccountMethod.Itch, "", "")).Status);
            _anonymous.Offline = false;

            Assert.IsFalse(_anonymous.IsLinked);
            Assert.AreEqual(AccountStatus.Failed, Run(Flow().SignInAsync(AccountMethod.Itch, "", "", confirmedLoss: true)).Status, "no held token");
            Assert.AreEqual("a", _anonymous.PlayerId, "a failed switch keeps the current player");
            CollectionAssert.DoesNotContain(_calls, "title");
        }

        [Test]
        public void Link_LostReply_RetryIsOk_NotConflict()
        {
            _hasProgress = false;
            var fresh = new LocalAccountService("c", _directory, userPass: false, itch: _auth) { ItchAccount = "other" };
            fresh.LoseNextLinkReply = true;

            Assert.AreEqual(AccountStatus.Offline, Run(fresh.LinkItchAsync()).Status);
            Assert.AreEqual(AccountStatus.Ok, Run(fresh.LinkItchAsync()).Status, "already linked to this player");
            Assert.AreEqual("other", fresh.ItchName.Length > 0 ? fresh.ItchName : "");
        }

        [Test]
        public void NoAuthorizer_ItchNotAvailable()
        {
            var phone = new LocalAccountService("p", _directory);

            CollectionAssert.DoesNotContain(phone.Available, AccountMethod.Itch);
            Assert.AreEqual(AccountStatus.Unavailable, Run(phone.LinkItchAsync()).Status);
        }
    }
}
