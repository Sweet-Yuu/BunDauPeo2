using System.Collections;
using System.IO;
using System.Linq;
using BunDauPeo.Boot;
using BunDauPeo.Core;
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

            SceneManager.LoadScene("Boot");
            var deadline = Time.realtimeSinceStartup + SceneTimeout;
            while (SceneManager.GetActiveScene().name != TitleView.TitleScene)
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, "Boot không tới được Tiêu đề");
                yield return null;
            }

            yield return null;
            var label = Object.FindObjectsByType<LocalizedText>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Single(l => l.Key == "account.guestplay_btn");
            var text = label.GetComponent<Text>();
            text.text = "";
            // Nhãn nằm trong hộp đang ẩn: bật cả chuỗi cha để OnEnable đọc bảng.
            for (var t = label.transform; t != null; t = t.parent) t.gameObject.SetActive(true);

            Assert.AreEqual("Chơi dưới dạng khách", text.text);
            Assert.AreEqual(UiText.Get(label.Key), text.text);
        }
    }
}
