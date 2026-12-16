using System;
using System.Collections;
using System.IO;
using System.Threading.Tasks;
using BunDauPeo.Boot;
using BunDauPeo.Core;
using BunDauPeo.Playtest;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BunDauPeo.PlayModeTests
{
    // Đăng nhập itch.io qua UI thật (D-021 Task 5) với web giả: LocalAccountService + IItchAuthorizer giả giữ tay. Không mạng, không save thật.
    public class ItchPlayTests
    {
        private const float SceneTimeout = 30f;
        private const float ButtonTimeout = 15f;

        // Giữ lượt chờ cho tới khi test gọi Complete: chụp được hộp "Chờ".
        private sealed class ManualAuthorizer : IItchAuthorizer
        {
            private TaskCompletionSource<ItchAuthResult> _tcs;
            public int Calls;
            // Hoàn tất ngay (người chơi "owner" dựng sẵn trong kho).
            public bool Auto;

            public Task<ItchAuthResult> AuthorizeAsync()
            {
                Calls++;
                if (Auto) return Task.FromResult(new ItchAuthResult(ItchAuthStatus.Ok, "code", new string('a', 43)));
                _tcs?.TrySetResult(new ItchAuthResult(ItchAuthStatus.Cancelled));
                _tcs = new TaskCompletionSource<ItchAuthResult>();
                return _tcs.Task;
            }

            public void Complete(ItchAuthStatus status = ItchAuthStatus.Ok) =>
                _tcs?.TrySetResult(new ItchAuthResult(status, "code", new string('a', 43)));

            public void SubmitCode(string code) => Complete();
            public void Cancel() => _tcs?.TrySetResult(new ItchAuthResult(ItchAuthStatus.Cancelled));
        }

        private string _dir;
        private LocalGameServer _server;
        private LocalAccountDirectory _directory;
        private LocalAccountService _account;
        private ManualAuthorizer _auth;
        private bool _refused;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _refused = Object.FindFirstObjectByType<GameBootstrap>() != null;
            Assert.IsFalse(_refused, "Đã có GameBootstrap chạy với save thật. Chạy bằng `unity test --mode PlayMode` (Editor đóng).");
            _dir = Path.Combine(Path.GetTempPath(), "bdp-itch-" + Path.GetRandomFileName());
            yield return null;
            GameBootstrap.SavePathOverride = Path.Combine(_dir, "save.json");
            _server = new LocalGameServer();
            _directory = new LocalAccountDirectory();
            _auth = new ManualAuthorizer();
            // Web giả: chỉ itch.io (userPass tắt), như UgsAccountService trên WebGL khi ItchConfig đã điền.
            _account = new LocalAccountService("local-player", _directory, userPass: false, itch: _auth);
            GameBootstrap.ServerFactory = () => _server;
            GameBootstrap.AccountFactory = () => _account;
            AccountBoxes.PasteDelaySeconds = 20f;
            GameLanguage.Current = Language.Vi;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_refused) yield break;
            GameBootstrap.SavePathOverride = null;
            GameBootstrap.ServerFactory = null;
            GameBootstrap.AccountFactory = null;
            AccountBoxes.PasteDelaySeconds = 20f;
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
            SceneManager.SetActiveScene(SceneManager.CreateScene("ItchPlayEmpty" + Guid.NewGuid().ToString("N")));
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
            if (name == "Restaurant") UseLanguage(Language.Vi);
        }

        // Boot đặt ngôn ngữ theo máy (có thể là Anh): ảnh VI cần đặt lại và vẽ lại nhãn cố định (LocalizedText vẽ ở OnEnable).
        private static void UseLanguage(Language language)
        {
            GameLanguage.Current = language;
            foreach (var label in Object.FindObjectsByType<LocalizedText>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                label.enabled = false;
                label.enabled = true;
            }
        }

        private static IEnumerator ClickWhenReady(string name)
        {
            var inner = UiDriver.WaitForButton(name, ButtonTimeout);
            while (true)
            {
                try
                {
                    if (!inner.MoveNext()) break;
                }
                catch (TimeoutException e)
                {
                    Assert.Fail(e.Message);
                }

                yield return inner.Current;
            }

            var deadline = Time.realtimeSinceStartup + 5f;
            var result = UiDriver.Click(name);
            while (result.Status == ClickStatus.Blocked && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
                result = UiDriver.Click(name);
            }

            Assert.AreEqual(ClickStatus.Clicked, result.Status, result.ToString());
            yield return null;
        }

        private static GameObject Find(string name) => GameObject.Find(name);

        private static bool Shown(string name)
        {
            var go = Find(name);
            return go != null && go.activeInHierarchy;
        }

        private static string TextIn(string box, string child) => Find(box).transform.Find(child).GetComponent<Text>().text;

        private static IEnumerator WaitUntil(Func<bool> condition, string what)
        {
            var deadline = Time.realtimeSinceStartup + 10f;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(condition(), what);
            yield return null;
        }

        private IEnumerator ToTitle(bool vietnamese = true)
        {
            SceneManager.LoadScene("Boot");
            yield return WaitForScene(TitleView.TitleScene);
            yield return null;
            if (vietnamese) UseLanguage(Language.Vi);
        }

        // Tiêu đề (web): nút itch.io, hộp Giới thiệu → Chờ → xong thì vào game như chạm; chụp VI.
        [UnityTest, Timeout(180000)]
        public IEnumerator Web_Title_Intro_Waiting_ThenLinkedEntersGame()
        {
            yield return ToTitle();
            var button = Find(TitleDriver.AccountCorner);
            Assert.IsTrue(button.activeInHierarchy);
            Assert.AreEqual(UiText.Get("account.itch_btn"), button.GetComponentInChildren<Text>().text);
            ScreenCapture1080.Capture("o6b2-title-vi.png");

            yield return ClickWhenReady(TitleDriver.AccountCorner);
            Assert.IsTrue(Shown("ItchBox_PH_900x520"), "web skips the method chooser and opens the itch.io box");
            Assert.IsFalse(Shown("AccountBox_PH_900x600"));
            Assert.AreEqual(UiText.Get("account.itch_title"), TextIn("ItchBox_PH_900x520", "Title"));
            ScreenCapture1080.Capture("o6b2-itch-intro-vi.png");

            yield return ClickWhenReady("ItchPrimaryBtn_PH_380x90");
            Assert.AreEqual(1, _auth.Calls);
            Assert.AreEqual(UiText.Get("account.itch_waiting_title"), TextIn("ItchBox_PH_900x520", "Title"));
            ScreenCapture1080.Capture("o6b2-itch-waiting-vi.png");

            _auth.Complete();
            yield return WaitForScene("Restaurant");
            Assert.IsTrue(_account.IsLinked);
            Assert.IsFalse(AccountBoxes.IsShown);
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Web_Profile_Anonymous_ThenLinked_ShowsName_NoButton()
        {
            yield return ToTitle();
            yield return TitleDriver.TapToEnter(ButtonTimeout);
            yield return WaitForScene("Restaurant");
            yield return ClickWhenReady("Avatar_PH_140x140");
            var accountText = Find("ProfileAccountText").GetComponent<Text>();
            StringAssert.Contains(UiText.Get("account.web_anonymous"), accountText.text);
            var link = Find("ProfileLinkBtn_PH_460x80");
            Assert.IsTrue(link.activeInHierarchy);
            Assert.AreEqual(UiText.Get("account.itch_btn"), link.GetComponentInChildren<Text>().text);
            ScreenCapture1080.Capture("o6b2-profile-anon-vi.png");

            yield return ClickWhenReady("ProfileLinkBtn_PH_460x80");
            yield return ClickWhenReady("ItchPrimaryBtn_PH_380x90");
            _auth.Complete();
            yield return WaitUntil(() => _account.IsLinked && !AccountBoxes.IsShown, "linked and the box closed");

            StringAssert.Contains("itch.io · itch-user", accountText.text);
            Assert.IsFalse(link.activeInHierarchy, "no button once signed in with itch.io");
            Assert.AreEqual("local-player", _account.PlayerId, "same player, progress kept (no switch)");
            ScreenCapture1080.Capture("o6b2-profile-itch-vi.png");
        }

        // itch.io đã thuộc người chơi khác + máy này có tiến độ: hộp Chuyển có tên itch.io; Chuyển → Tiêu đề.
        [UnityTest, Timeout(180000)]
        public IEnumerator Web_Profile_Taken_ConflictBoxNamesItch_SwitchGoesToTitle()
        {
            var owner = new LocalAccountService("owner", _directory, userPass: false, itch: new ManualAuthorizer { Auto = true });
            owner.LinkItchAsync().GetAwaiter().GetResult();
            yield return ToTitle();
            yield return TitleDriver.TapToEnter(ButtonTimeout);
            yield return WaitForScene("Restaurant");
            yield return ClickWhenReady("Avatar_PH_140x140");
            yield return ClickWhenReady("ProfileLinkBtn_PH_460x80");
            yield return ClickWhenReady("ItchPrimaryBtn_PH_380x90");
            _auth.Complete();

            yield return WaitUntil(() => Shown("ConflictBox_PH_900x420"), "conflict box");
            StringAssert.Contains("itch-user", TextIn("ConflictBox_PH_900x420", "Body"));
            ScreenCapture1080.Capture("o6b2-itch-conflict-vi.png");

            yield return ClickWhenReady("ConflictSwitchBtn_PH_340x100");
            yield return WaitForScene(TitleView.TitleScene);
            Assert.AreEqual("owner", _account.PlayerId);
        }

        // Lỗi: bị chặn cửa sổ → dòng lỗi trong hộp, không đổi gì; chụp VI + EN.
        [UnityTest, Timeout(180000)]
        public IEnumerator Web_Blocked_ShowsError_ChangesNothing_EnglishFits()
        {
            yield return ToTitle(vietnamese: false);
            UseLanguage(Language.En);
            yield return ClickWhenReady(TitleDriver.AccountCorner);
            ScreenCapture1080.Capture("o6b2-itch-intro-en.png");
            yield return ClickWhenReady("ItchPrimaryBtn_PH_380x90");
            ScreenCapture1080.Capture("o6b2-itch-waiting-en.png");
            _auth.Complete(ItchAuthStatus.Blocked);

            yield return WaitUntil(() => TextIn("ItchBox_PH_900x520", "Note") == UiText.Get("account.itch_err_blocked"), "blocked message");
            Assert.AreEqual(UiText.Get("account.itch_reopen"), Find("ItchPrimaryBtn_PH_380x90").GetComponentInChildren<Text>().text);
            Assert.IsFalse(_account.IsLinked);
            ScreenCapture1080.Capture("o6b2-itch-blocked-en.png");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Web_WaitingLong_ShowsPasteBox_PasteCompletes()
        {
            AccountBoxes.PasteDelaySeconds = 0.3f;
            yield return ToTitle();
            yield return ClickWhenReady(TitleDriver.AccountCorner);
            yield return ClickWhenReady("ItchPrimaryBtn_PH_380x90");
            yield return WaitUntil(() => Shown("ItchBox_PH_900x700"), "paste box after the delay");
            Assert.IsFalse(Shown("ItchBox_PH_900x520"));
            ScreenCapture1080.Capture("o6b2-itch-paste-vi.png");
            GameLanguage.Current = Language.En;
            AccountBoxes.Hide();

            GameLanguage.Current = Language.Vi;
            yield return ClickWhenReady(TitleDriver.AccountCorner);
            yield return ClickWhenReady("ItchPrimaryBtn_PH_380x90");
            yield return WaitUntil(() => Shown("ItchBox_PH_900x700"), "paste box again");
            Find("ItchPasteInput_PH_700x80").GetComponent<InputField>().text = "pasted-code";
            yield return ClickWhenReady("ItchPasteBtn_PH_270x90");
            yield return WaitForScene("Restaurant");
            Assert.IsTrue(_account.IsLinked);
        }

        // Menu (web, đã đăng nhập itch.io): có Đăng xuất (hộp xác nhận) và dòng itch.io ở Xoá tài khoản; Đăng xuất → Tiêu đề, người chơi ẩn danh mới.
        [UnityTest, Timeout(180000)]
        public IEnumerator Web_Menu_LoggedIn_HasLogout_DeleteNote_LogoutGoesToTitle()
        {
            yield return ToTitle();
            yield return ClickWhenReady(TitleDriver.AccountCorner);
            yield return ClickWhenReady("ItchPrimaryBtn_PH_380x90");
            _auth.Complete();
            yield return WaitForScene("Restaurant");
            yield return ClickWhenReady("NavTabMenu_PH_320x120");
            Assert.IsTrue(Shown("MenuItchLogoutBtn_PH_700x100"));
            ScreenCapture1080.Capture("o6b2-menu-itch-vi.png");
            yield return ClickWhenReady("MenuDeleteAccountBtn_PH_700x100");
            Assert.IsTrue(Shown("ItchNote"), "Delete account box mentions itch.io");
            ScreenCapture1080.Capture("o6b2-menu-delete-itch-vi.png");
            yield return ClickWhenReady("DeleteNoBtn_PH_340x110");

            yield return ClickWhenReady("MenuItchLogoutBtn_PH_700x100");
            Assert.IsTrue(Shown("ItchLogoutBox_PH_900x420"));
            ScreenCapture1080.Capture("o6b2-menu-logout-confirm-vi.png");
            yield return ClickWhenReady("ItchLogoutYesBtn_PH_340x110");
            yield return WaitForScene(TitleView.TitleScene);
            Assert.IsFalse(_account.IsLinked);
            Assert.AreNotEqual("local-player", _account.PlayerId, "a new anonymous player after sign out");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Web_Menu_Anonymous_NoLogout()
        {
            yield return ToTitle();
            yield return TitleDriver.TapToEnter(ButtonTimeout);
            yield return WaitForScene("Restaurant");
            yield return ClickWhenReady("NavTabMenu_PH_320x120");
            Assert.IsFalse(Shown("MenuItchLogoutBtn_PH_700x100"));
            yield return ClickWhenReady("MenuDeleteAccountBtn_PH_700x100");
            Assert.IsFalse(Shown("ItchNote"), "anonymous: no itch.io line");
        }

        // Điện thoại (web tắt): không có nút/hộp itch.io, hộp chọn cách như cũ.
        [UnityTest, Timeout(180000)]
        public IEnumerator Phone_NoItch_ChooserAsBefore()
        {
            _account = new LocalAccountService("local-player", _directory);
            CollectionAssert.DoesNotContain(_account.Available, AccountMethod.Itch);
            yield return ToTitle();
            yield return TitleDriver.TapToEnter(ButtonTimeout);
            yield return WaitForScene("Restaurant");
            yield return TitleRelaunch.Run();
            Assert.AreEqual(UiText.Get("account.row"), Find(TitleDriver.AccountCorner).GetComponentInChildren<Text>().text);
            yield return ClickWhenReady(TitleDriver.AccountCorner);
            yield return ClickWhenReady("AccountMenuSwitchBtn_PH_480x90");
            Assert.IsTrue(Shown("AccountBox_PH_900x600"));
            Assert.IsFalse(Shown("ItchBox_PH_900x520"));
        }
    }
}
