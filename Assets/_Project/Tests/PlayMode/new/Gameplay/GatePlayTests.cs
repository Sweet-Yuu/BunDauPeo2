using System;
using System.Collections;
using System.IO;
using System.Linq;
using BunDauPeo.Boot;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Playtest;
using BunDauPeo.Rules;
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
    // Tài khoản mới qua game thật: nút tối ở cấp 1, sáng dần theo cấp, trang Đội hình trước trận không bị khoá (spec hành trình 3.3).
    // Ảnh ở D:/bdp_BunDauPeo/shots/ha-*.png để so với khung E, F.
    public class GatePlayTests
    {
        private const float Timeout = 30f;
        private const string Shots = "D:/bdp_BunDauPeo/shots";
        private const string Formation = "FormationButton_PH_110x110", Characters = "NavTabCharacters_PH_320x120";

        private string _dir;
        private LocalGameServer _server;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Assert.IsNull(Object.FindFirstObjectByType<GameBootstrap>(), "Đã có GameBootstrap chạy với save thật. Chạy bằng `unity test --mode PlayMode` (Editor đóng).");
            _dir = Path.Combine(Path.GetTempPath(), "bdp-gate-" + Path.GetRandomFileName());
            yield return null;
            GameBootstrap.SavePathOverride = Path.Combine(_dir, "save.json");
            _server = new LocalGameServer();
            GameBootstrap.ServerFactory = () => _server;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            CafeView.SetNewCafe(false);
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

        private static IEnumerator Until(Func<bool> condition, string what)
        {
            var deadline = Time.realtimeSinceStartup + Timeout;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline) Assert.Fail($"{Timeout}s chờ {what}. Nút: {UiDriver.DescribeVisibleButtons()}");
                yield return null;
            }

            yield return null;
        }

        private static GameSession Session => Object.FindFirstObjectByType<GameBootstrap>().Session;

        private static IEnumerator Boot()
        {
            SceneManager.LoadScene("Boot");
            yield return Until(() => SceneManager.GetActiveScene().name == TitleView.TitleScene, "Tiêu đề");
            yield return TitleDriver.TapToEnter(Timeout);
            yield return Until(() => SceneManager.GetActiveScene().name == "Restaurant", "Lobby");
            Session.SetLanguage(Language.Vi);
            CafeView.SetNewCafe(true);
            yield return null;
        }

        private IEnumerator SetLevel(int level)
        {
            var leveling = ServiceLocator.Get<GameData>().Leveling;
            _server.State.PlayerExp = leveling.ExpToNext.Take(level - 1).Sum();
            Session.ApplyServerState(_server.State);
            var popup = Object.FindFirstObjectByType<LevelUpPopupView>();
            yield return Until(() => popup.IsOpen, "popup lên cấp");
        }

        private static IEnumerator ClosePopup()
        {
            Object.FindFirstObjectByType<LevelUpPopupView>().Close();
            yield return new WaitForSecondsRealtime(0.6f);
        }

        private static Button ButtonOf(string name) =>
            Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Single(b => b.name == name);

        private static void TapLocked(string name)
        {
            var button = ButtonOf(name);
            Assert.IsFalse(button.interactable, name + " còn khoá");
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
        }

        private static IEnumerator Shoot(string name)
        {
            yield return null;
            Directory.CreateDirectory(Shots);
            ScreenCapture1080.Capture($"ha-{name}-16x9.png", Shots);
            yield return null;
            ScreenCapture1080.Capture($"ha-{name}-20x9.png", Shots, 2400, 1080);
            yield return null;
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator Lobby_LocksByLevel_Screenshots()
        {
            yield return Boot();
            TapLocked(Formation);
            Assert.IsTrue(GameObject.Find("LockedToast_PH_500x84").activeSelf, "dòng báo cách mở");
            StringAssert.Contains("3", GameObject.Find("LockedToast_PH_500x84").GetComponentInChildren<Text>().text);
            yield return Shoot("quan-cap1");

            yield return SetLevel(3);
            yield return ClosePopup();
            Assert.IsTrue(ButtonOf(Formation).interactable, "Đội hình mở ở cấp 3");
            Assert.IsTrue(ButtonOf(Characters).interactable);
            TapLocked("HotButton_PH_110x110");
            yield return Shoot("quan-cap3");

            yield return SetLevel(4);
            yield return ClosePopup();
            Assert.IsTrue(ButtonOf("HotButton_PH_110x110").interactable, "Hot mở ở cấp 4");
            yield return new WaitForSecondsRealtime(2.2f);
            yield return Shoot("quan-cap4");

            yield return SetLevel(5);
            yield return new WaitForSecondsRealtime(1f);
            yield return Shoot("popup-cap5");
            yield return ClosePopup();
            Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click("NavTabStages_PH_320x120").Status);
            yield return null;
            TapLocked("ModeLockedHard_PH_440x260");
            StringAssert.Contains("2-10", GameObject.Find("LockedToast_PH_500x84").GetComponentInChildren<Text>().text);
            yield return Shoot("chon-che-do");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator FormationPage_BeforeBattle_OpensAtLevel2()
        {
            yield return Boot();
            yield return SetLevel(2);
            yield return ClosePopup();
            Assert.IsFalse(ServiceLocator.Get<FeatureGate>().IsOpen(FeatureRules.Formation), "nút Đội hình ở sảnh chưa mở");

            var stages = ServiceLocator.Get<CombatService>().Config.Stages.Items;
            var battle = stages.First(s => s.Kind == StageKind.Battle);
            foreach (var stage in stages.TakeWhile(s => s != battle)) _server.State.ClearedStages.Add(stage.Id);
            Session.ApplyServerState(_server.State);
            Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click("NavTabStages_PH_320x120").Status);
            yield return null;
            Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click("ModeMain_PH_820x560").Status);
            yield return null;
            Object.FindFirstObjectByType<StageMapView>(FindObjectsInactive.Include).OpenFormation(battle.Id);
            yield return null;
            Assert.IsTrue(Object.FindFirstObjectByType<FormationPage>(FindObjectsInactive.Include).IsOpen, "trang Đội hình trước trận");
        }

        // Nút DEV lên cấp người chơi: lần chơi thử Quán sau cần nó.
        [UnityTest, Timeout(180000)]
        public IEnumerator DevLevelUp_OpensFeatures()
        {
            yield return Boot();
            var dev = ServiceLocator.Get<DevCommands>().AddPlayerLevelsAsync(3);
            yield return new WaitUntil(() => dev.IsCompleted);
            Assert.IsTrue(dev.Result);
            var gate = ServiceLocator.Get<FeatureGate>();
            Assert.IsTrue(gate.IsOpen(FeatureRules.Missions), "cấp 1 + 3 = 4");
            Assert.IsFalse(gate.IsOpen(FeatureRules.Fishing));
            Assert.AreEqual(3, _server.State.Items.Single(i => i.Id == "item_exp_m").Count, "thưởng lọ của ba cấp");
        }
    }
}
