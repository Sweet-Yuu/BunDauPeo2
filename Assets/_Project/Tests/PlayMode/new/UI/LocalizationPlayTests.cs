using System.Collections;
using System.IO;
using System.Linq;
using BunDauPeo.Boot;
using BunDauPeo.Combat;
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
    // Chữ đọc từ String Table trên đường khởi động thật (spec localization 6.6), save tạm: không chạm save thật.
    public class LocalizationPlayTests
    {
        private const float SceneTimeout = 30f;
        private string _dir;
        private bool _refused;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _refused = Object.FindFirstObjectByType<GameBootstrap>() != null;
            Assert.IsFalse(_refused, "Đã có GameBootstrap chạy với save thật. Chạy bằng `unity test --mode PlayMode` (Editor đóng).");
            _dir = Path.Combine(Path.GetTempPath(), "bdp-l10n-" + Path.GetRandomFileName());
            Directory.CreateDirectory(_dir);
            yield return null;
            GameBootstrap.SavePathOverride = Path.Combine(_dir, "save.json");
            GameBootstrap.ServerFactory = () => new LocalGameServer();
            GameBootstrap.AccountFactory = () => new LocalAccountService("local-player");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_refused) yield break;
            GameBootstrap.SavePathOverride = null;
            GameBootstrap.ServerFactory = null;
            GameBootstrap.AccountFactory = null;
            GameBootstrap.TextLoader = null;
            GameLanguage.Current = Language.Vi;
            var bootstrap = Object.FindFirstObjectByType<GameBootstrap>();
            if (bootstrap != null) Object.Destroy(bootstrap.gameObject);
            ServiceLocator.Clear();
            yield return null;
            var game = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("LocalizationPlayEmpty"));
            if (game.isLoaded) yield return SceneManager.UnloadSceneAsync(game);
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        [UnityTest]
        public IEnumerator Boot_SavedVietnamese_TitleShowsVietnamese()
        {
            Assert.IsTrue(new SaveService(GameBootstrap.SavePath).Save(new PlayerSave { Language = "vi" }));
            GameLanguage.Current = Language.En;
            // Test trước để bảng trong cache thì không bắt được lỗi thứ tự nạp.
            GameText.ResetCache();

            SceneManager.LoadScene("Boot");
            var deadline = Time.realtimeSinceStartup + SceneTimeout;
            while (SceneManager.GetActiveScene().name != TitleView.TitleScene)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "Boot không tới được Tiêu đề");
                yield return null;
            }

            yield return null;
            Assert.AreEqual(0, GameText.SyncLoads, "có chữ đọc trước khi Boot nạp xong bảng (WebGL sẽ hiện #key)");
            var label = Object.FindObjectsByType<LocalizedText>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Single(l => l.Key == "account.guestplay_btn");
            var text = label.GetComponent<Text>();
            text.text = "";
            // Nhãn nằm trong hộp đang ẩn: bật cả chuỗi cha để OnEnable đọc bảng.
            for (var t = label.transform; t != null; t = t.parent) t.gameObject.SetActive(true);

            Assert.AreEqual("Chơi dưới dạng khách", text.text);
            Assert.AreEqual(UiText.Get(label.Key), text.text);
        }

        [UnityTest]
        public IEnumerator Boot_TextLoadNeverReturns_LogsErrorAndStillReachesTitle()
        {
            GameBootstrap.TextLoader = () => new System.Threading.Tasks.TaskCompletionSource<bool>().Task;
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("text tables not loaded"));

            SceneManager.LoadScene("Boot");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == TitleView.TitleScene, "Tiêu đề");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Menu_SwitchLanguage_ReloadsInEnglish()
        {
            Assert.IsTrue(new SaveService(GameBootstrap.SavePath).Save(new PlayerSave { Language = "vi" }));
            SceneManager.LoadScene("Boot");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == TitleView.TitleScene, "Tiêu đề");
            yield return Click("TapArea");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "Restaurant", "Quán");

            // Server giả chưa lưu ngôn ngữ nên vào game là tiếng Anh: ép về Việt rồi nạp lại để nhãn bắt đầu bằng tiếng Việt.
            Assert.IsTrue(Object.FindFirstObjectByType<GameBootstrap>().Session.SetLanguage(Language.Vi));
            yield return ReloadHub(() => SceneManager.LoadScene("Restaurant"));

            yield return Click("NavTabMenu_PH_320x120");
            var chapter = ServiceLocator.Get<CombatService>().Chapters.Get(0);
            var vietnameseTitle = chapter.Title;
            var old = Object.FindFirstObjectByType<HubNav>();
            yield return Click("MenuLanguageBtn_PH_700x100");
            yield return WaitForNewHub(old);

            Assert.AreEqual(Language.En, GameLanguage.Current);
            var reset = Object.FindObjectsByType<LocalizedText>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .First(l => l.Key == "hub.reset" && l.isActiveAndEnabled);
            Assert.AreEqual(UiText.Get("hub.reset"), reset.GetComponent<Text>().text);
            Assert.AreEqual("Reset data", reset.GetComponent<Text>().text);

            yield return Click("MenuCloseBtn_PH_300x90");
            yield return Click("NavTabStages_PH_320x120");
            yield return Click("ModeMain_PH_820x560");
            var title = GameObject.Find("ChapterTitle_PH").GetComponent<Text>().text;
            Assert.AreNotEqual(vietnameseTitle, chapter.Title, "chương phải có tên tiếng Anh khác");
            Assert.AreEqual(GameText.Name(chapter, "title"), title);
        }

        private static IEnumerator ReloadHub(System.Action reload)
        {
            var old = Object.FindFirstObjectByType<HubNav>();
            reload();
            yield return WaitForNewHub(old);
        }

        private static IEnumerator WaitForNewHub(HubNav old)
        {
            yield return WaitFor(() => Object.FindFirstObjectByType<HubNav>() is var hub && hub != null && hub != old, "nạp lại Quán");
        }

        private static IEnumerator WaitFor(System.Func<bool> condition, string what)
        {
            var deadline = Time.realtimeSinceStartup + SceneTimeout;
            while (!condition())
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, $"không tới được: {what}");
                yield return null;
            }
            yield return null;
        }

        private static IEnumerator Click(string name)
        {
            var deadline = Time.realtimeSinceStartup + SceneTimeout;
            var result = UiDriver.Click(name);
            while (result.Status != ClickStatus.Clicked)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, result.ToString());
                yield return null;
                result = UiDriver.Click(name);
            }
            yield return null;
        }
    }
}
