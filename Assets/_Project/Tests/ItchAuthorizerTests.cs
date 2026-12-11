using System;
using BunDauPeo.Core;
using BunDauPeo.Rules;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Cầu nối itch.io (D-021 Task 6): phần C# thuần của ItchAuthorizer, không trình duyệt, không khung hình.
    public class ItchAuthorizerTests
    {
        private sealed class FakeBrowser : IItchBrowser
        {
            public bool CanOpen = true;
            public string Url, Origin;
            public int Closed;

            public bool Open(string url, string expectedOrigin)
            {
                Url = url;
                Origin = expectedOrigin;
                return CanOpen;
            }

            public string Poll() => null;
            public byte[] Random(int count) => Pkce.SystemRandom(count);
            public void Close() => Closed++;
        }

        private FakeBrowser _browser;
        private double _now;
        private ItchAuthorizer _auth;

        [SetUp]
        public void SetUp()
        {
            _browser = new FakeBrowser();
            _now = 100;
            _auth = new ItchAuthorizer(_browser, () => _now, pump: false,
                clientId: "cid", redirectUri: "https://user.github.io/bundaupeo-itch-callback/callback.html", authorizeUrl: "https://itch.io/user/oauth");
        }

        private string StateOfUrl()
        {
            var i = _browser.Url.IndexOf("&state=", StringComparison.Ordinal);
            return _browser.Url.Substring(i + 7);
        }

        private static string Message(string state, string code = "abc", string error = "", string type = ItchAuthorizer.MessageType) =>
            $"{{\"type\":\"{type}\",\"code\":\"{code}\",\"state\":\"{state}\",\"error\":\"{error}\"}}";

        [Test]
        public void Authorize_BuildsPkceUrl_AndOriginOfRedirect()
        {
            var task = _auth.AuthorizeAsync();

            StringAssert.StartsWith("https://itch.io/user/oauth?client_id=cid&scope=profile%3Ame&redirect_uri=https%3A%2F%2Fuser.github.io", _browser.Url);
            StringAssert.Contains("&response_type=code&code_challenge=", _browser.Url);
            StringAssert.Contains("&code_challenge_method=S256&state=", _browser.Url);
            Assert.AreEqual("https://user.github.io", _browser.Origin);
            Assert.IsFalse(task.IsCompleted);
        }

        [Test]
        public void Accept_RightState_Completes_WithVerifierMatchingChallenge()
        {
            var task = _auth.AuthorizeAsync();
            var challenge = _browser.Url.Split(new[] { "code_challenge=" }, StringSplitOptions.None)[1].Split('&')[0];

            _auth.Accept(Message(StateOfUrl(), "the-code"));

            var result = task.Result;
            Assert.AreEqual(ItchAuthStatus.Ok, result.Status);
            Assert.AreEqual("the-code", result.Code);
            Assert.IsTrue(ItchRules.IsValidVerifier(result.Verifier));
            Assert.AreEqual(challenge, Pkce.Challenge(result.Verifier));
        }

        [Test]
        public void Accept_WrongStateOrType_IsIgnored_StillWaiting()
        {
            var task = _auth.AuthorizeAsync();

            _auth.Accept(Message("not-the-state"));
            _auth.Accept(Message(StateOfUrl(), type: "other"));
            _auth.Accept("not json");
            _auth.Accept(Message(StateOfUrl(), code: ""));

            Assert.IsFalse(task.IsCompleted, "a forged or malformed message must not end the wait");
        }

        [Test]
        public void Accept_AccessDenied_IsCancelled()
        {
            var task = _auth.AuthorizeAsync();
            _auth.Accept(Message(StateOfUrl(), code: "", error: "access_denied"));
            Assert.AreEqual(ItchAuthStatus.Cancelled, task.Result.Status);
        }

        [Test]
        public void Accept_AfterDone_IsIgnored_CodeNotReusable()
        {
            var task = _auth.AuthorizeAsync();
            var state = StateOfUrl();
            _auth.Accept(Message(state, "first"));
            _auth.Accept(Message(state, "second"));
            Assert.AreEqual("first", task.Result.Code);
        }

        [Test]
        public void Tick_After5Minutes_TimesOut()
        {
            var task = _auth.AuthorizeAsync();
            _auth.Tick(_now + ItchAuthorizer.TimeoutSeconds - 1);
            Assert.IsFalse(task.IsCompleted);
            _auth.Tick(_now + ItchAuthorizer.TimeoutSeconds + 1);
            Assert.AreEqual(ItchAuthStatus.Timeout, task.Result.Status);
            Assert.Greater(_browser.Closed, 0);
        }

        [Test]
        public void OpenBlocked_ReturnsBlocked_NothingPending()
        {
            _browser.CanOpen = false;
            Assert.AreEqual(ItchAuthStatus.Blocked, _auth.AuthorizeAsync().Result.Status);
            _auth.Accept(Message("x"));
        }

        [Test]
        public void Paste_ValidCode_Completes_BadCodeIgnored()
        {
            var task = _auth.AuthorizeAsync();
            _auth.SubmitCode("");
            _auth.SubmitCode("has space");
            _auth.SubmitCode(new string('x', 600));
            Assert.IsFalse(task.IsCompleted);

            _auth.SubmitCode("  pasted-code \n");

            Assert.AreEqual("pasted-code", task.Result.Code);
            Assert.IsTrue(ItchRules.IsValidVerifier(task.Result.Verifier));
        }

        [Test]
        public void ReopenOrCancel_EndsOldWait_NewStateEachTime()
        {
            var first = _auth.AuthorizeAsync();
            var firstState = StateOfUrl();
            var second = _auth.AuthorizeAsync();

            Assert.AreEqual(ItchAuthStatus.Cancelled, first.Result.Status, "the old wait ends");
            Assert.AreNotEqual(firstState, StateOfUrl());
            _auth.Accept(Message(firstState));
            Assert.IsFalse(second.IsCompleted, "a message with the old state is ignored");

            _auth.Cancel();
            Assert.AreEqual(ItchAuthStatus.Cancelled, second.Result.Status);
        }
    }
}
