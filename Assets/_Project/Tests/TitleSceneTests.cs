using System.Linq;
using BunDauPeo.EditorTools;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    public class TitleSceneTests
    {
        private const string Corner = "TitleAccountBtn_PH_220x110";
        private const string Speaker = "AudioMuteBtn_PH_110x110";

        private static readonly string[] BoxButtons =
        {
            "FirstRunSignInBtn_PH_480x90", "FirstRunGuestBtn_PH_480x90", "BoxCloseBtn_PH_100x100",
            "AccountMenuLinkBtn_PH_480x90", "AccountMenuSwitchBtn_PH_480x90", "BoxCloseBtn_PH_100x100",
        };

        private static void WithTitle(System.Action<Scene> check) => RestaurantSceneTests.WithScene(ProjectSetup.TitleScenePath, check);

        private static LocalizedText LabelOf(Scene scene, string name) => LobbySceneTests.Named(scene, name).GetComponent<LocalizedText>();

        // Scene đọc lại từ file (L-002): bố cục spec 2026-12-16 5.3, 5.4.
        [Test]
        public void Scene_HasSpeakerButton_TopRight_AndSoundBank() =>
            WithTitle(scene =>
            {
                var speaker = LobbySceneTests.Named(scene, Speaker);
                Assert.IsNotNull(speaker.GetComponent<AudioMuteButton>());
                Assert.AreEqual(new Vector2(1, 1), speaker.anchorMin, "anchored top-right");

                var corner = LobbySceneTests.Named(scene, Corner);
                Assert.AreEqual(new Vector2(1, 1), corner.anchorMin);
                Assert.AreEqual(new Vector2(1, 1), corner.anchorMax);
                Assert.AreEqual(new Vector2(-150, -20), corner.anchoredPosition, "left of the speaker");
                Assert.AreEqual(new Vector2(220, 110), corner.sizeDelta);
                Assert.AreEqual("account.row", corner.GetComponentInChildren<LocalizedText>(true).Key);

                Assert.IsNotNull(RestaurantSceneTests.All<TitleView>(scene).Single());
            });

        [Test]
        public void Scene_ObjectsPlacedAndWired() =>
            WithTitle(scene =>
            {
                Assert.AreEqual(1, RestaurantSceneTests.All<Camera>(scene).Length);
                var systems = RestaurantSceneTests.All<EventSystem>(scene);
                Assert.AreEqual(1, systems.Length);
                Assert.IsNotNull(systems[0].GetComponent<InputSystemUIInputModule>());
                Assert.IsNull(systems[0].GetComponent<StandaloneInputModule>());

                var scaler = RestaurantSceneTests.All<CanvasScaler>(scene).Single();
                Assert.AreEqual(new Vector2(1920, 1080), scaler.referenceResolution);
                Assert.AreEqual(1f, scaler.matchWidthOrHeight, 0.0001f);

                // Logo chữ và số phiên bản user đã ẩn: chỉ còn đó, không kiểm đang hiện.
                Assert.AreEqual("title.game_name", LabelOf(scene, "GameNameText").Key);
                Assert.AreSame(LobbySceneTests.Named(scene, "Logo_PH_900x300"), LobbySceneTests.Named(scene, "GameNameText").parent, "GameNameText sits in the logo box");

                var hint = LobbySceneTests.FromTop(scene, "TapHint");
                Assert.AreEqual(1014f, hint.center.x, 0.5f, "TapHint centre x");
                Assert.AreEqual(953f, hint.center.y, 0.5f, "TapHint centre y");
                Assert.AreEqual(812f, hint.width, 0.5f, "TapHint width");

                var version = LobbySceneTests.Named(scene, "VersionText");
                Assert.AreEqual(new Vector2(1, 0), version.anchorMin, "VersionText anchored bottom-right");
                Assert.AreEqual(new Vector2(1, 0), version.anchorMax);
                Assert.IsNull(version.GetComponent<LocalizedText>(), "the view writes the version at runtime");

                var tap = LobbySceneTests.Named(scene, "TapArea");
                Assert.AreEqual(Vector2.zero, tap.anchorMin);
                Assert.AreEqual(Vector2.one, tap.anchorMax);
                // Dung sai: đặt offset bằng số thực để lại phần dư cỡ 0,00003 px.
                Assert.AreEqual(0f, tap.offsetMin.magnitude, 0.01f);
                Assert.AreEqual(0f, tap.offsetMax.magnitude, 0.01f);
                Assert.IsNotNull(tap.GetComponent<Button>());
                Assert.IsTrue(tap.GetComponent<Image>().raycastTarget, "TapArea catches every touch");

                var order = new[] { "TapArea", Corner, Speaker, "FirstRunBox_PH_920x600", "AccountMenuBox_PH_920x600" }
                    .Select(n => LobbySceneTests.Named(scene, n)).ToArray();
                for (var i = 1; i < order.Length; i++)
                {
                    Assert.AreSame(order[0].parent, order[i].parent);
                    Assert.Less(order[i - 1].GetSiblingIndex(), order[i].GetSiblingIndex(), $"{order[i - 1].name} is below {order[i].name}");
                }

                foreach (var box in new[] { order[3], order[4] })
                {
                    Assert.IsTrue(PrefabUtility.IsPartOfPrefabInstance(box.gameObject), $"{box.name} is a prefab instance");
                    Assert.IsFalse(box.gameObject.activeSelf, $"{box.name} starts hidden");
                }

                Assert.IsFalse(RestaurantSceneTests.All<Transform>(scene).Any(t => t.name == "box"), "the trial box is gone");

                foreach (var image in RestaurantSceneTests.All<Image>(scene)
                             .Where(i => i.transform != tap && i.GetComponent<Button>() == null && i.name != "BoxDim"))
                    Assert.IsFalse(image.raycastTarget, $"{image.name} must not take touches");
                foreach (var text in RestaurantSceneTests.All<Text>(scene))
                    Assert.IsFalse(text.raycastTarget, $"{text.name} must not take touches");

                RestaurantSceneTests.AssertAllReferencesAssigned(RestaurantSceneTests.All<TitleView>(scene).Single());
                Assert.IsTrue(TableKeys.Ui.Contains("title.game_name") && TableKeys.Ui.Contains("title.tap_to_start"));
            });

        // "Đang kết nối…" thay chỗ "Chạm để bắt đầu" trên cùng dòng TapHint; hộp mạng là OnlineOverlay, không nằm trong scene.
        [Test]
        public void Scene_Buttons_AreTapAccountSpeakerAndBoxButtons() =>
            WithTitle(scene =>
            {
                Assert.IsNull(LabelOf(scene, "TapHint"), "TitleView writes TapHint (tap to start, then connecting), so no LocalizedText");
                var buttons = RestaurantSceneTests.All<Button>(scene);
                var inBox = buttons.Where(b => b.GetComponentInParent<TitleBox>(true) != null).ToArray();
                CollectionAssert.AreEquivalent(new[] { "TapArea", Corner, Speaker }, buttons.Except(inBox).Select(b => b.name));
                CollectionAssert.AreEquivalent(BoxButtons, inBox.Select(b => b.name));
                Assert.IsTrue(TableKeys.Ui.Contains("online.connecting"), "online.connecting key");
            });
    }
}
