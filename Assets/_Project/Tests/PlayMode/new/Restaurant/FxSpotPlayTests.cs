using System;
using System.Collections;
using System.IO;
using System.Linq;
using BunDauPeo.Boot;
using BunDauPeo.Characters;
using BunDauPeo.Core;
using BunDauPeo.Playtest;
using BunDauPeo.Restaurant;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace BunDauPeo.PlayModeTests
{
    // D-023 mục 8: hiệu ứng vẽ trong màn của nó. Mưa dưới trang Gacha, hộp Lên cấp chạy khi hiện và dừng khi đóng, gọi lại/đóng giữa chừng không kẹt.
    public class FxSpotPlayTests
    {
        private const float SceneTimeout = 30f;
        private const float ButtonTimeout = 15f;

        private string _dir;
        private string _step = "SetUp";
        private LocalGameServer _server;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Assert.IsNull(Object.FindFirstObjectByType<GameBootstrap>(),
                "Đã có GameBootstrap chạy với save thật. Chạy bằng `unity test --mode PlayMode` (Editor đóng).");
            _dir = Path.Combine(Path.GetTempPath(), "bdp-fxspot-" + Path.GetRandomFileName());
            yield return null;
            GameBootstrap.SavePathOverride = Path.Combine(_dir, "save.json");
            _server = new LocalGameServer();
            GameBootstrap.ServerFactory = () => _server;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameBootstrap.SavePathOverride = null;
            GameBootstrap.ServerFactory = null;
            GameLanguage.Current = Language.Vi;
            var bootstrap = Object.FindFirstObjectByType<GameBootstrap>();
            if (bootstrap != null) Object.Destroy(bootstrap.gameObject);
            foreach (var name in new[] { "DevOverlay", "OnlineOverlay" })
            {
                var overlay = GameObject.Find(name);
                if (overlay != null) Object.Destroy(overlay);
            }

            ServiceLocator.Clear();
            yield return null;
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        private string Where(string message) => $"[bước {_step}] {message}";

        private IEnumerator WaitForScene(string name)
        {
            var deadline = Time.realtimeSinceStartup + SceneTimeout;
            while (SceneManager.GetActiveScene().name != name)
            {
                if (Time.realtimeSinceStartup > deadline)
                    Assert.Fail(Where($"chờ scene '{name}', đang ở '{SceneManager.GetActiveScene().name}'. Nút: {UiDriver.DescribeVisibleButtons()}"));
                yield return null;
            }

            yield return null;
            if (name == "Restaurant") ChessSteps.OpenFeatures();
        }

        private IEnumerator ClickWhenReady(string name)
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
                    Assert.Fail(Where(e.Message));
                }

                yield return inner.Current;
            }

            var result = UiDriver.Click(name);
            Assert.AreEqual(ClickStatus.Clicked, result.Status, Where(result.ToString()));
            yield return null;
        }

        private IEnumerator BootToLobby()
        {
            SceneManager.LoadScene("Boot");
            yield return WaitForScene(TitleView.TitleScene);
            yield return TitleDriver.TapToEnter(ButtonTimeout);
            yield return WaitForScene("Restaurant");
        }

        private IEnumerator Shot(string name)
        {
            yield return null;
            yield return null;
            var path = ScreenCapture1080.Capture(name + ".png");
            Assert.IsFalse(path.StartsWith("ERROR", StringComparison.Ordinal), Where(path));
            yield return null;
            yield return null; // L-058: sau Capture, Canvas tạm chưa khôi phục trong khung đó
        }

        private static Transform Canvas() => SceneManager.GetActiveScene().GetRootGameObjects().Single(g => g.name == "Canvas").transform;

        private static FxSpot Spot(string name) => Canvas().GetComponentsInChildren<FxSpot>(true).Single(s => s.name == name);

        // Thứ tự vẽ dưới Canvas: vị trí trong danh sách chiều sâu (như RestaurantSceneTests.DrawIndex).
        private static int Draw(Transform t) => Array.IndexOf(Canvas().GetComponentsInChildren<Transform>(true), t);

        private static bool Playing(Component spot) => spot.GetComponentsInChildren<UiFxBurst>(true).Any(b => b.IsPlaying);

        private IEnumerator WaitUntil(Func<bool> condition, string what, float seconds = 10f)
        {
            var deadline = Time.realtimeSinceStartup + seconds;
            while (!condition())
            {
                Assert.Less(Time.realtimeSinceStartup, deadline, Where($"chờ {what}"));
                yield return null;
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator FxSpots_PlayInsideTheirScreen()
        {
            _step = "1 Boot, mưa";
            yield return BootToLobby();
            var service = ServiceLocator.Get<RestaurantService>();
            service.Simulation.ArrivalHook = null; // không khách tới giữa chừng: sự kiện ngẫu nhiên có thể che nút
            var rain = Spot("FxRainSpot");
            Assert.IsFalse(rain.gameObject.activeInHierarchy, Where("chưa mưa thì điểm mưa tắt theo lớp mưa"));
            service.Weather.ForceRain();
            yield return WaitUntil(() => rain.gameObject.activeInHierarchy && Playing(rain), "mưa chạy");
            yield return Shot("d023-fx-rain-lobby");

            _step = "2 trang Gacha che mưa";
            yield return ClickWhenReady("NavTabGacha_PH_320x120");
            var gacha = Canvas().GetComponentsInChildren<Transform>(true).First(t => t.name == "GachaPanel_PH_1920x1080");
            Assert.Less(Draw(rain.transform), Draw(gacha), Where("mưa vẽ dưới trang Gacha"));
            yield return Shot("d023-fx-rain-gacha");

            _step = "3 lộ thẻ Gacha";
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            _server.State.Gem += 5000;
            session.ApplyServerState(_server.State);
            yield return ClickWhenReady("TenButton");
            var reveals = new[] { "FxRevealLowSpot", "FxRevealMidSpot", "FxRevealTopSpot" }.Select(Spot).ToArray();
            yield return WaitUntil(() => reveals.Any(s => s.gameObject.activeInHierarchy && Playing(s)), "hiệu ứng lộ thẻ", 40f);
            Assert.IsTrue(reveals.Count(s => s.gameObject.activeInHierarchy) >= 1, Where("ít nhất một điểm lộ thẻ chạy"));
            yield return Shot("d023-fx-gacha-reveal");
            // Bỏ qua tới trang Total rồi huỷ (không trừ Gem), như SmokeLoopTests.WaitForGachaTotal.
            yield return WaitUntil(() =>
            {
                if (UiDriver.FindButtons("SkipButton").Count > 0) UiDriver.Click("SkipButton");
                var total = GameObject.Find("TotalRoot");
                return total != null && total.activeInHierarchy;
            }, "trang Total", 60f);
            for (var i = 0; i < 3; i++) yield return null; // L-058: trang Total vừa bật cần vài khung để nhận raycast
            yield return ClickWhenReady("TotalCancelButton");
            yield return ClickWhenReady("NavTabRestaurant_PH_320x120");

            _step = "4 Play() hai lần liền không kẹt";
            var coin = Spot("FxCoinSpot");
            coin.Play();
            coin.Play();
            yield return null;
            Assert.IsTrue(coin.gameObject.activeInHierarchy && Playing(coin), Where("gọi hai lần liền vẫn chạy"));
            yield return WaitUntil(() => !Playing(coin), "hiệu ứng xu hết đời");
            coin.Play();
            yield return null;
            Assert.IsTrue(Playing(coin), Where("gọi lại sau khi hết đời chạy lại từ đầu"));

            _step = "5 hộp Lên cấp: hiện là chạy, đóng giữa chừng thì dừng, mở lại chạy lại";
            var levelUpRoot = Canvas().GetComponentsInChildren<Transform>(true).First(t => t.name == "LevelUpPopupRoot").gameObject;
            var levelUp = Spot("FxLevelUpSpot");
            Assert.IsFalse(levelUp.gameObject.activeInHierarchy, Where("hộp đóng thì hiệu ứng không chạy"));
            var config = ServiceLocator.Get<LevelConfig>();
            session.Save.PlayerExp = config.ExpToNext(1);
            session.Wallet.NotifyChanged();
            yield return null;
            yield return null;
            Assert.IsTrue(Object.FindFirstObjectByType<LevelUpPopupView>().IsOpen, Where("popup lên cấp hiện"));
            yield return WaitUntil(() => levelUp.gameObject.activeInHierarchy && Playing(levelUp), "hiệu ứng Lên cấp chạy");
            yield return Shot("d023-fx-levelup");
            yield return ClickWhenReady("LevelUpOkBtn_PH_320x100");
            yield return WaitUntil(() => !levelUpRoot.activeInHierarchy, "hộp Lên cấp đóng");
            Assert.IsFalse(Playing(levelUp), Where("hộp đóng thì hiệu ứng dừng, không kẹt"));
            PopupMotion.Open(levelUpRoot);
            yield return WaitUntil(() => Playing(levelUp), "hiệu ứng Lên cấp chạy lại khi mở lại");

            _step = "6 hết mưa";
            service.Weather.ForceClear();
            yield return WaitUntil(() => !rain.gameObject.activeInHierarchy, "lớp mưa tắt");
            Assert.IsFalse(Playing(rain), Where("hết mưa thì hiệu ứng mưa dừng"));
        }
    }
}
