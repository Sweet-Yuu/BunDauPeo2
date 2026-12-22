using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using BunDauPeo.Boot;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.Playtest;
using BunDauPeo.Rules;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace BunDauPeo.PlayModeTests
{
    // D-022 bước 3+4: hiệu ứng UI chạy bằng DOTween trong game thật (Boot → Lobby, server giả, save tạm).
    public class UiTweenPlayTests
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
            _dir = Path.Combine(Path.GetTempPath(), "bdp-tween-" + Path.GetRandomFileName());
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
            foreach (var name in new[] { "DevOverlay", "OnlineOverlay", "WaitOverlay" })
            {
                var overlay = GameObject.Find(name);
                if (overlay != null) Object.Destroy(overlay);
            }

            ServiceLocator.Clear();
            yield return null;
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        // Review Focus 2: tạm dừng giữa lúc số bay/thanh máu/chớp đang chạy thì mọi thứ đứng yên; bỏ tạm dừng thì chạy tiếp tới hết.
        [UnityTest]
        public IEnumerator Battle_Pause_FreezesEffects()
        {
            _step = "Boot → Lobby";
            yield return BootToLobby();

            _step = "vào trận Battle đầu";
            var combat = ServiceLocator.Get<CombatService>();
            var battle = PrepareFirstBattle(Object.FindFirstObjectByType<GameBootstrap>().Session, combat);
            var enter = combat.EnterStageAsync(battle.Id);
            yield return new WaitUntil(() => enter.IsCompleted);
            Assert.AreEqual(EnterStageStatus.Entered, enter.Result.Status, Where("vào trận"));
            SceneManager.LoadScene(BattleView.BattleScene);
            yield return WaitForScene(BattleView.BattleScene);
            yield return ClickWhenReady("AutoButton");

            _step = "chờ số bay đầu tiên";
            Text floating = null;
            var deadline = Time.realtimeSinceStartup + SceneTimeout;
            while (floating == null)
            {
                if (Time.realtimeSinceStartup > deadline) Assert.Fail(Where("không thấy số bay nào"));
                yield return null;
                floating = Object.FindObjectsByType<Text>(FindObjectsSortMode.None)
                    .FirstOrDefault(t => t.name.StartsWith("FloatTemplate(Clone)") && t.gameObject.activeInHierarchy);
            }

            _step = "tạm dừng";
            Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click("MenuButton").Status, Where("bấm Menu"));
            var view = Object.FindFirstObjectByType<BattleView>();
            Assert.IsTrue(view.IsPaused, Where("popup tạm dừng mở"));
            yield return null;

            var units = Object.FindObjectsByType<BattleUnitView>(FindObjectsSortMode.None);
            var position = floating.rectTransform.anchoredPosition;
            var alpha = floating.color.a;
            var fills = units.Select(u => Field<Image>(u, "_hpFill").fillAmount).ToArray();
            var colors = units.Select(u => Field<Image>(u, "_body").color).ToArray();
            var groups = units.Select(u => u.GetComponent<CanvasGroup>().alpha).ToArray();

            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(position, floating.rectTransform.anchoredPosition, Where("số bay đứng yên khi tạm dừng"));
            Assert.AreEqual(alpha, floating.color.a, Where("số bay không mờ thêm khi tạm dừng"));
            Assert.IsTrue(floating.gameObject.activeSelf, Where("số bay còn hiện khi tạm dừng"));
            for (var i = 0; i < units.Length; i++)
            {
                Assert.AreEqual(fills[i], Field<Image>(units[i], "_hpFill").fillAmount, Where($"thanh máu {units[i].name} đứng yên"));
                Assert.AreEqual(colors[i], Field<Image>(units[i], "_body").color, Where($"màu hình {units[i].name} giữ nguyên"));
                Assert.AreEqual(groups[i], units[i].GetComponent<CanvasGroup>().alpha, Where($"mờ dần {units[i].name} đứng yên"));
            }

            _step = "bỏ tạm dừng";
            yield return ClickWhenReady("ResumeButton");
            Assert.IsFalse(view.IsPaused, Where("đã tiếp tục"));
            var life = BattleView.ActionSeconds(combat.FastEnabled) * UiTuning.Current.Battle.FloatLifeFactor;
            yield return new WaitForSecondsRealtime(life + 0.2f);
            Assert.IsFalse(floating.gameObject.activeSelf && floating.rectTransform.anchoredPosition == position,
                Where("số bay chạy tiếp rồi tắt sau khi bỏ tạm dừng"));
            combat.EndBattle();
        }

        // Review Focus 3: rung chồng rung (lượt mới tới khi đang lệch) bị bỏ, xong về đúng vị trí gốc.
        [UnityTest]
        public IEnumerator Shake_ReturnsToOrigin_IgnoresOverlap()
        {
            _step = "Boot → Lobby";
            yield return BootToLobby();
            Assert.IsNotNull(FxLayer.Current, Where("Lobby có FxLayer"));

            _step = "rung hai lần";
            var rect = (RectTransform)GameObject.Find("NavTabGacha_PH_320x120").transform;
            var origin = rect.anchoredPosition;
            var deny = UiTuning.Current.Shake.Deny;
            Fx.Shake(rect, deny);
            yield return null;
            yield return null;
            Assert.AreNotEqual(origin, rect.anchoredPosition, Where("đang rung thì lệch khỏi gốc"));
            Fx.Shake(rect, deny);
            yield return null;
            Assert.AreEqual(origin.y, rect.anchoredPosition.y, 0.01f, Where("rung chỉ theo chiều ngang"));

            yield return new WaitForSecondsRealtime(deny.Seconds + 0.1f);
            Assert.AreEqual(origin.x, rect.anchoredPosition.x, 0.01f, Where("rung xong về đúng x gốc (lượt chồng không làm trôi)"));
            Assert.AreEqual(origin.y, rect.anchoredPosition.y, 0.01f, Where("rung xong về đúng y gốc"));
        }

        // E9: hết lóe thì lớp lóe trong suốt và thẻ đúng cỡ thật.
        [UnityTest]
        public IEnumerator GachaReveal_FlashEnds_ClearAndFullSize()
        {
            _step = "Boot → Lobby";
            yield return BootToLobby();
            var session = Object.FindFirstObjectByType<GameBootstrap>().Session;
            _server.State.Gem += 5000;
            session.ApplyServerState(_server.State);

            _step = "quay 1 lần tới lúc lộ thẻ";
            yield return ClickWhenReady("NavTabGacha_PH_320x120");
            yield return ClickWhenReady("SingleButton");
            var reveal = Object.FindFirstObjectByType<GachaRevealView>(FindObjectsInactive.Include);
            var panel = Field<GameObject>(reveal, "_revealPanel");
            var flash = Field<Image>(reveal, "_flash");
            var deadline = Time.realtimeSinceStartup + SceneTimeout;
            while (!panel.activeInHierarchy)
            {
                if (Time.realtimeSinceStartup > deadline) Assert.Fail(Where("không tới bước lộ thẻ"));
                yield return null;
            }

            yield return null;
            Assert.Greater(flash.color.a, 0f, Where("đang lóe"));
            yield return new WaitForSecondsRealtime(UiTuning.Current.Gacha.FlashSeconds + 0.1f);
            Assert.AreEqual(0f, flash.color.a, 1e-4f, Where("hết lóe thì trong suốt"));
            Assert.AreEqual(Vector3.one, panel.transform.localScale, Where("thẻ về cỡ thật"));
        }

        // Review Focus 1: đóng Thông báo rồi mở Hồ sơ ngay, hộp đang ẩn không che hay chặn chạm hộp sau.
        [UnityTest]
        public IEnumerator QuanPopup_CloseThenOpenAnother_NoBlock()
        {
            _step = "Boot → Lobby";
            yield return BootToLobby();
            var tween = PopupTweenSettings.Load();

            _step = "mở rồi đóng Thông báo";
            yield return ClickWhenReady("NotifyBtn_PH_110x100");
            var notify = GameObject.Find("NotifyPopup");
            Assert.IsNotNull(notify, Where("hộp Thông báo mở"));
            yield return new WaitForSecondsRealtime(tween.ShowDuration);
            Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click("NotifyDim").Status, Where("bấm nền mờ"));
            Assert.IsFalse(PopupMotion.IsShown(notify), Where("bắt đầu đóng thì không còn tính là mở"));
            Assert.IsTrue(notify.activeSelf, Where("đang ẩn dở thì gốc còn bật"));

            _step = "mở Hồ sơ ngay, bấm nút trong hộp";
            Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click("Avatar_PH_140x140").Status, Where("bấm avatar xuyên hộp đang ẩn"));
            yield return null;
            var pen = UiDriver.Click("NameEditBtn_PH_70x70");
            Assert.AreEqual(ClickStatus.Clicked, pen.Status, Where(pen.ToString()));
            yield return new WaitForSecondsRealtime(tween.HideDuration + 0.05f);
            Assert.IsFalse(notify.activeSelf, Where("ẩn xong thì gốc Thông báo tắt"));
            Assert.IsTrue(PopupMotion.IsShown(GameObject.Find("ProfilePopup")), Where("Hồ sơ vẫn mở"));
        }

        // Mở lại giữa lúc đang ẩn: hộp hiện đủ (không bị lượt ẩn cũ tắt mất).
        [UnityTest]
        public IEnumerator QuanPopup_ReopenDuringHide_ShowsFull()
        {
            _step = "Boot → Lobby";
            yield return BootToLobby();
            var tween = PopupTweenSettings.Load();

            _step = "mở, đóng, mở lại sau 0.05 s";
            yield return ClickWhenReady("NotifyBtn_PH_110x100");
            var notify = GameObject.Find("NotifyPopup");
            yield return new WaitForSecondsRealtime(tween.ShowDuration);
            Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click("NotifyDim").Status, Where("bấm nền mờ"));
            yield return new WaitForSecondsRealtime(0.05f);
            Assert.IsTrue(notify.activeSelf, Where("lúc mở lại hộp còn đang ẩn dở"));
            Assert.AreEqual(ClickStatus.Clicked, UiDriver.Click("NotifyBtn_PH_110x100").Status, Where("mở lại"));

            yield return new WaitForSecondsRealtime(Mathf.Max(tween.ShowDuration, tween.DimFadeIn) + 0.05f);
            Assert.IsTrue(notify.activeSelf, Where("gốc còn bật"));
            Assert.AreEqual(1f, notify.GetComponent<CanvasGroup>().alpha, 1e-4f, Where("hiện đủ"));
            Assert.AreEqual(Vector3.one, notify.transform.Find("NotifyBox_PH_640x560").localScale, Where("hộp đúng cỡ"));
            Assert.IsTrue(notify.GetComponent<PopupMotion>().IsOpen, Where("IsOpen"));
        }

        // H2 + E16: prefab WaitOverlay, ô xoay hiện sau ShowAfterSeconds và quay; nhả chờ thì tắt hết.
        [UnityTest]
        public IEnumerator WaitOverlay_ShowsSpinnerAfterDelay_AndSpins()
        {
            var owner = new object();
            _step = "bật chờ";
            WaitOverlay.SetWaiting(owner, true);
            try
            {
                Assert.IsTrue(WaitOverlay.IsBlocking, Where("chặn chạm ngay"));
                yield return null;
                Assert.IsFalse(WaitOverlay.IsSpinnerShown, Where("chưa tới ShowAfterSeconds thì ô xoay tắt"));
                yield return new WaitForSecondsRealtime(WaitOverlay.ShowAfterSeconds + 0.1f);
                Assert.IsTrue(WaitOverlay.IsSpinnerShown, Where("quá ShowAfterSeconds thì ô xoay bật"));
                var spinner = GameObject.Find("WaitSpinner_PH_64x64").transform;
                var z = spinner.eulerAngles.z;
                yield return null;
                yield return null;
                Assert.AreNotEqual(z, spinner.eulerAngles.z, Where("ô xoay quay"));
            }
            finally
            {
                WaitOverlay.SetWaiting(owner, false);
            }

            Assert.IsFalse(WaitOverlay.IsBlocking || WaitOverlay.IsSpinnerShown, Where("nhả chờ thì tắt hết"));
        }

        // H1: prefab OnlineOverlay hiện/ẩn ngay (không hiệu ứng), nút Thử lại bấm qua raycast thật gọi đúng hành động.
        [UnityTest]
        public IEnumerator OnlineOverlay_Prefab_ShowHide()
        {
            _step = "Boot → Lobby";
            yield return BootToLobby();

            _step = "hiện Không kết nối được";
            var retried = 0;
            OnlineOverlay.ShowConnectFailed(() => retried++);
            Assert.IsTrue(OnlineOverlay.IsShown, Where("IsShown ngay"));
            yield return null;
            var click = UiDriver.Click("OnlineRetryBtn_PH_340x110");
            Assert.AreEqual(ClickStatus.Clicked, click.Status, Where(click.ToString()));
            Assert.AreEqual(1, retried, Where("Thử lại gọi hành động"));
            OnlineOverlay.Hide();
            Assert.IsFalse(OnlineOverlay.IsShown, Where("Hide tắt ngay"));
        }

        private static T Field<T>(object owner, string name) where T : class =>
            (T)owner.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(owner);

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

        // Màn Battle đầu: clear các màn Truyện trước nó ở server, có đội, thể lực đầy (như LevelFlowPlayTests).
        private StageDefinition PrepareFirstBattle(GameSession session, CombatService combat)
        {
            var stages = combat.Config.Stages.Items;
            var battle = stages.First(st => st.Kind == StageKind.Battle);
            foreach (var st in stages)
            {
                if (st == battle) break;
                _server.State.ClearedStages.Add(st.Id);
            }

            session.ApplyServerState(_server.State);
            var roster = ServiceLocator.Get<BunDauPeo.Characters.Roster>();
            if (roster.GetBattleTeam().Count == 0) roster.AddToTeam(roster.GetOwned()[0].Id);
            _server.State.Stamina = new StaminaState { Current = combat.Stamina.Max, AnchorUtcTicks = 0 };
            session.ApplyServerState(_server.State);
            return battle;
        }
    }
}
