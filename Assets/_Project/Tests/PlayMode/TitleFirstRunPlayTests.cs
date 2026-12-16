using System;
using System.Collections;
using System.IO;
using System.Linq;
using BunDauPeo.Boot;
using BunDauPeo.Core;
using BunDauPeo.Playtest;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BunDauPeo.PlayModeTests
{
    // Tiêu đề lần đầu và nút Tài khoản (spec 2026-12-16 6) trên save tạm, LocalGameServer và LocalAccountService.
    public class TitleFirstRunPlayTests
    {
        private const float SceneTimeout = 30f;
        private const float ButtonTimeout = 15f;
        private const string Strong = "Abcdef1!";
        private const string Guest = "FirstRunGuestBtn_PH_480x90";
        private const string SignIn = "FirstRunSignInBtn_PH_480x90";
        private const string Close = "BoxCloseBtn_PH_100x100";
        private const string Link = "AccountMenuLinkBtn_PH_480x90";
        private const string Switch = "AccountMenuSwitchBtn_PH_480x90";

        private string _dir;
        private LocalGameServer _server;
        private LocalAccountDirectory _directory;
        private LocalAccountService _account;
        private bool _refused;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _refused = Object.FindFirstObjectByType<GameBootstrap>() != null;
            Assert.IsFalse(_refused, "Đã có GameBootstrap chạy với save thật. Chạy bằng `unity test --mode PlayMode` (Editor đóng).");
            _dir = Path.Combine(Path.GetTempPath(), "bdp-title-" + Path.GetRandomFileName());
            yield return null;
            GameBootstrap.SavePathOverride = Path.Combine(_dir, "save.json");
            _server = new LocalGameServer();
            _directory = new LocalAccountDirectory();
            _account = new LocalAccountService("local-player", _directory);
            GameBootstrap.ServerFactory = () => _server;
            GameBootstrap.AccountFactory = () => _account;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_refused) yield break;
            GameBootstrap.SavePathOverride = null;
            GameBootstrap.ServerFactory = null;
            GameBootstrap.AccountFactory = null;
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
            SceneManager.SetActiveScene(SceneManager.CreateScene("TitlePlayEmpty" + Guid.NewGuid().ToString("N")));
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

        private static IEnumerator ToTitle()
        {
            SceneManager.LoadScene("Boot");
            yield return WaitForScene(TitleView.TitleScene);
            yield return null;
        }

        private static IEnumerator ClickWhenReady(string name)
        {
            var deadline = Time.realtimeSinceStartup + ButtonTimeout;
            var result = UiDriver.Click(name);
            while (result.Status != ClickStatus.Clicked)
            {
                if (Time.realtimeSinceStartup > deadline) Assert.Fail(result.ToString());
                yield return null;
                result = UiDriver.Click(name);
            }

            // Hai khung: hộp vừa bật cần một lượt dựng Canvas mới nhận raycast.
            yield return null;
            yield return null;
        }

        private static void ClickNow(string name) =>
            Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click(name).Status, $"{name}: {UiDriver.DescribeVisibleButtons()}");

        private static T Box<T>() where T : Component =>
            Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single();

        private static bool Usable(string name) => UiDriver.FindButtons(name).Count > 0;

        private static bool TextShown(string text) =>
            Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Any(t => t.text == text);

        private static IEnumerator SubmitCredential(string user)
        {
            yield return ClickWhenReady("AccountUserPassBtn_PH_700x90");
            GameObject.Find("CredentialUser_PH_700x80").GetComponent<InputField>().text = user;
            GameObject.Find("CredentialPass_PH_700x80").GetComponent<InputField>().text = Strong;
            ClickNow("CredentialActionBtn_PH_380x90");
        }

        // Vào game một lần bằng Khách rồi tắt mở app: Tiêu đề của "lần sau".
        private static IEnumerator ToSecondTitle()
        {
            yield return ToTitle();
            yield return TitleDriver.TapToEnter(ButtonTimeout);
            yield return WaitForScene("Restaurant");
            yield return TitleRelaunch.Run();
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator FirstRun_Guest_ThenRelaunch_EntersDirectly()
        {
            yield return ToTitle();
            Assert.IsFalse(Usable(TitleDriver.AccountCorner), "no corner button on the first run");
            yield return ClickWhenReady("TapArea");
            Assert.IsTrue(Box<FirstRunBox>().IsShown);
            ClickNow(Guest);
            yield return WaitForScene("Restaurant");
            Assert.IsTrue(ServiceLocator.Get<LocalProgress>().Exists);

            yield return TitleRelaunch.Run();
            Assert.IsTrue(Usable(TitleDriver.AccountCorner));
            ClickNow("TapArea");
            Assert.IsFalse(Box<FirstRunBox>().IsShown, "not asked again");
            yield return WaitForScene("Restaurant");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator FirstRun_SignIn_Cancel_Close_Reopen_ThenSignInEnters()
        {
            var owner = new LocalAccountService("b", _directory);
            Assert.IsTrue(owner.LinkUserPassAsync("abc", Strong).IsCompleted);
            yield return ToTitle();

            yield return ClickWhenReady("TapArea");
            yield return ClickWhenReady(SignIn);
            Assert.IsTrue(AccountBoxes.IsShown);
            Assert.IsFalse(Box<FirstRunBox>().IsShown);
            yield return ClickWhenReady("AccountCancelBtn_PH_300x80");
            Assert.IsTrue(Box<FirstRunBox>().IsShown, "Cancel returns to the first run box");

            yield return ClickWhenReady(Close);
            Assert.IsFalse(Box<FirstRunBox>().IsShown);
            yield return ClickWhenReady("TapArea");
            Assert.IsTrue(Box<FirstRunBox>().IsShown);

            yield return ClickWhenReady(SignIn);
            yield return SubmitCredential("abc");
            yield return WaitForScene("Restaurant");
            Assert.AreEqual("b", _account.PlayerId);
        }

        // Review bước 2: Huỷ khi lệnh đang gửi mở lại hộp lần đầu, Khách chạy song song lượt đổi tài khoản.
        [UnityTest, Timeout(180000)]
        public IEnumerator FirstRun_SignIn_CancelWhileSending_DoesNothing()
        {
            var owner = new LocalAccountService("b", _directory);
            Assert.IsTrue(owner.LinkUserPassAsync("abc", Strong).IsCompleted);
            yield return ToTitle();
            yield return ClickWhenReady("TapArea");
            yield return ClickWhenReady(SignIn);

            _account.SignInGate = new System.Threading.Tasks.TaskCompletionSource<bool>();
            yield return SubmitCredential("abc");
            yield return null;
            const string cancel = "CredentialCancelBtn_PH_300x90";
            Assert.AreEqual(ClickStatus.NotInteractable, UiDriver.Click(cancel).Status, "Cancel is locked while sending");
            // Đường gọi khác (phím Back, test) vẫn không đóng được hộp.
            GameObject.Find(cancel).GetComponent<Button>().onClick.Invoke();
            yield return null;
            Assert.IsTrue(AccountBoxes.IsShown, "box stays open while sending");
            Assert.IsFalse(Box<FirstRunBox>().IsShown, "first run box does not come back");

            _account.SignInGate.SetResult(true);
            _account.SignInGate = null;
            yield return WaitForScene("Restaurant");
            Assert.AreEqual("b", _account.PlayerId);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator FirstRun_Offline_Retry_NoSaveUntilEntered()
        {
            _server.FailNextOn(nameof(IGameServer.SignInAsync), OnlineStatus.NetworkError);
            yield return ToTitle();
            yield return ClickWhenReady("AudioMuteBtn_PH_110x110");
            yield return ClickWhenReady("AudioMuteBtn_PH_110x110");
            yield return ClickWhenReady("TapArea");
            yield return ClickWhenReady(Close);
            Assert.IsFalse(ServiceLocator.Get<LocalProgress>().Exists, "nothing is saved before the player chooses");

            yield return ClickWhenReady("TapArea");
            yield return ClickWhenReady(Guest);
            Assert.IsTrue(OnlineOverlay.IsShown);
            Assert.IsFalse(ServiceLocator.Get<LocalProgress>().Exists, "nothing is saved while offline");

            yield return ClickWhenReady("OnlineRetryBtn_PH_340x110");
            yield return WaitForScene("Restaurant");
            Assert.IsTrue(ServiceLocator.Get<LocalProgress>().Exists);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator FirstRun_DoubleTapGuest_EntersOnce()
        {
            var loads = 0;
            void OnLoaded(Scene scene, LoadSceneMode mode) => loads += scene.name == "Restaurant" ? 1 : 0;
            yield return ToTitle();
            yield return ClickWhenReady("TapArea");
            var guest = UiDriver.FindButtons(Guest).Single();
            SceneManager.sceneLoaded += OnLoaded;
            try
            {
                ClickNow(Guest);
                // Ngón thứ hai trong cùng khung đã trúng nút trước khi hộp thả chạm.
                ExecuteEvents.Execute(guest.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
                yield return WaitForScene("Restaurant");
                for (var i = 0; i < 5; i++) yield return null;
                Assert.AreEqual(1, loads);
                Assert.AreEqual(1, Object.FindObjectsByType<HubNav>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
            }
            finally
            {
                SceneManager.sceneLoaded -= OnLoaded;
            }
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Corner_NotLinked_Link_EntersGame()
        {
            yield return ToSecondTitle();
            yield return ClickWhenReady(TitleDriver.AccountCorner);
            Assert.IsTrue(TextShown(UiText.Get("account.not_linked")));
            Assert.IsTrue(Usable(Link) && Usable(Switch));

            yield return ClickWhenReady(Link);
            yield return ClickWhenReady("AccountCancelBtn_PH_300x80");
            Assert.IsTrue(Box<AccountMenuBox>().IsShown, "Cancel returns to the account box");

            yield return ClickWhenReady(Link);
            yield return SubmitCredential("abc");
            yield return WaitForScene("Restaurant");
            Assert.IsTrue(_account.IsLinked);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Corner_Linked_OnlySwitch_WarnsWhenNeeded()
        {
            yield return ToSecondTitle();
            yield return ClickWhenReady(TitleDriver.AccountCorner);
            yield return ClickWhenReady(Switch);
            Assert.IsTrue(TextShown(UiText.Get("account.warn_lose")), "unlinked progress: warn before switching");
            yield return ClickWhenReady("AccountCancelBtn_PH_300x80");
            yield return ClickWhenReady(Close);

            Assert.IsTrue(_account.LinkUserPassAsync("abc", Strong).IsCompleted);
            yield return ClickWhenReady(TitleDriver.AccountCorner);
            Assert.IsFalse(Usable(Link));
            Assert.IsTrue(Usable(Switch));
            Assert.IsTrue(TextShown(UiText.Format("account.linked", "abc")));
            yield return ClickWhenReady(Switch);
            Assert.IsFalse(TextShown(UiText.Get("account.warn_lose")), "linked progress is safe");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Corner_Offline_ShowsRetry_ThenOpensMenu()
        {
            yield return ToSecondTitle();
            _account.Offline = true;
            yield return ClickWhenReady(TitleDriver.AccountCorner);
            Assert.IsTrue(OnlineOverlay.IsShown);
            Assert.IsFalse(Box<AccountMenuBox>().IsShown);
            Assert.AreEqual(UiText.Get("title.tap_to_start"), GameObject.Find("TapHint").GetComponent<Text>().text);

            _account.Offline = false;
            yield return ClickWhenReady("OnlineRetryBtn_PH_340x110");
            Assert.IsTrue(Box<AccountMenuBox>().IsShown);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator ResetInGame_ShowsFirstRunBoxNextTitle()
        {
            yield return ToTitle();
            yield return TitleDriver.TapToEnter(ButtonTimeout);
            yield return WaitForScene("Restaurant");
            var hub = Object.FindFirstObjectByType<HubNav>();
            yield return ClickWhenReady("NavTabMenu_PH_320x120");
            yield return ClickWhenReady("MenuResetBtn_PH_700x100");
            yield return ClickWhenReady("ResetYesBtn_PH_340x110");
            var deadline = Time.realtimeSinceStartup + SceneTimeout;
            while (Object.FindFirstObjectByType<HubNav>() is var current && (current == null || current == hub))
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "Reset reloads the Lobby");
                yield return null;
            }

            yield return TitleRelaunch.Run();
            // Dấu Reset bật = lần đầu, mà lần đầu thì không có nút góc (spec, bảng nền tảng).
            Assert.IsFalse(Usable(TitleDriver.AccountCorner), "no corner button while the Reset flag is on");
            yield return ClickWhenReady("TapArea");
            Assert.IsTrue(Box<FirstRunBox>().IsShown, "Reset shows the first run box again");
            yield return Shot("title-after-reset");
            ClickNow(Guest);
            yield return WaitForScene("Restaurant");

            yield return TitleRelaunch.Run();
            ClickNow("TapArea");
            Assert.IsFalse(Box<FirstRunBox>().IsShown);
            yield return WaitForScene("Restaurant");
        }

        // Chờ hiệu ứng hộp xong rồi mới chụp.
        private static IEnumerator Shot(string name)
        {
            yield return new WaitForSecondsRealtime(0.5f);
            var path = ScreenCapture1080.Capture(name + ".png");
            Assert.IsFalse(path.StartsWith("ERROR", StringComparison.Ordinal), path);
            yield return null;
            yield return null;
        }

        private static IEnumerator TitleIn(Language language)
        {
            GameLanguage.Current = language;
            var old = Object.FindFirstObjectByType<TitleView>();
            SceneManager.LoadScene(TitleView.TitleScene);
            yield return new WaitUntil(() => Object.FindFirstObjectByType<TitleView>() is var view && view != null && view != old);
            yield return null;
            yield return null;
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Shots_ViAndEn()
        {
            _account = new LocalAccountService("local-player", _directory, google: true);
            yield return ToTitle();
            foreach (var (language, suffix) in new[] { (Language.Vi, "-vi"), (Language.En, "-en") })
            {
                yield return TitleIn(language);
                yield return Shot("title-1a-first" + suffix);
                yield return ClickWhenReady("TapArea");
                yield return Shot("title-1b-firstrun-box" + suffix);
                yield return ClickWhenReady(SignIn);
                yield return Shot("title-2b-signin" + suffix);
                yield return ClickWhenReady("AccountCancelBtn_PH_300x80");
                yield return ClickWhenReady(Guest);
                yield return WaitForScene("Restaurant");

                yield return TitleRelaunch.Run();
                yield return TitleIn(language);
                yield return Shot("title-3a-corner" + suffix);
                yield return ClickWhenReady(TitleDriver.AccountCorner);
                yield return Shot("title-3b-account-menu" + suffix);
                yield return ClickWhenReady(Link);
                yield return Shot("account-choose-google" + suffix);
                yield return ClickWhenReady("AccountCancelBtn_PH_300x80");
                yield return ClickWhenReady(Close);
                Assert.IsTrue(_account.LinkGoogleAsync().IsCompleted);
                yield return ClickWhenReady(TitleDriver.AccountCorner);
                yield return Shot("title-3c-account-linked" + suffix);

                // Lượt ngôn ngữ kế bắt đầu lại như máy mới.
                File.Delete(GameBootstrap.SavePathOverride);
                _server = new LocalGameServer();
                _account = new LocalAccountService("local-player", new LocalAccountDirectory(), google: true);
                yield return TitleRelaunch.Run();
            }
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Web_NoPhoneMethods_NoBox_NoCorner()
        {
            _account = new LocalAccountService("local-player", userPass: false);
            yield return ToTitle();
            Assert.IsFalse(Usable(TitleDriver.AccountCorner));
            ClickNow("TapArea");
            Assert.IsFalse(Box<FirstRunBox>().IsShown);
            yield return WaitForScene("Restaurant");
        }
    }
}
