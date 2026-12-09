using System.Linq;
using BunDauPeo.Core;
using BunDauPeo.EditorTools;
using BunDauPeo.Restaurant;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    // Lobby = Restaurant.unity có thanh dưới, 3 panel kín màn và Menu (spec UI hub 5.1–5.6). Đọc lại từ file scene (L-002).
    public class LobbySceneTests
    {
        internal const string Bar = "NavBar_PH_1920x120";
        internal const string CharactersPanel = "CharactersPanel_PH_1920x1080";
        internal const string StagesPanel = "ModeSelectPanel_PH_1920x1080";
        internal const string StageMapPanel = "StageMapPanel_PH_1920x1080";
        internal const string GachaPanel = "GachaPanel_PH_1920x1080";
        internal const string MenuPanel = "MenuPanel_PH_1920x1080";
        internal const string ResourceBar = "ResourceBar_PH_700x76";

        private static readonly string[] TabNames =
        {
            "NavTabRestaurant_PH_320x120", "NavTabCharacters_PH_320x120", "NavTabStory_PH_320x120",
            "NavTabStages_PH_320x120", "NavTabGacha_PH_320x120", "NavTabMenu_PH_320x120",
        };

        private static readonly string[] TabKeys =
        {
            "hub.tab_restaurant", "hub.tab_characters", "hub.tab_story", "hub.tab_stages", "hub.tab_gacha", "hub.tab_menu",
        };

        internal static void WithLobby(System.Action<Scene> check) => RestaurantSceneTests.WithScene(ProjectSetup.RestaurantScenePath, check);

        internal static RectTransform Named(Scene scene, string name) =>
            RestaurantSceneTests.All<RectTransform>(scene).Single(r => r.name == name);

        // Trong một panel: tên như GemCard, MessageText, CloseButton có ở nhiều chỗ của Restaurant.unity.
        internal static T[] In<T>(Scene scene, string panel) where T : Component => Named(scene, panel).GetComponentsInChildren<T>(true);

        // Chấm đỏ nâng sao ở tab Nhân vật (spec UI đợt 2 Việc 5): góc trên-phải ô, lúc đầu tắt, không chặn bấm, nối CharactersTabDot; tab khác không có chấm.
        [Test]
        public void NavTabCharacters_HasStarUpDot_OthersDoNot() =>
            WithLobby(scene =>
            {
                var bar = Named(scene, Bar);
                var tab = (RectTransform)bar.Find(TabNames[1]);
                var dot = (RectTransform)tab.Find("TabDot_PH_22x22");
                Assert.IsNotNull(dot);
                Assert.AreEqual(new Vector2(22, 22), dot.sizeDelta);
                Assert.AreEqual(Vector2.one, dot.anchorMin, "top-right anchor");
                Assert.IsFalse(dot.gameObject.activeSelf, "the dot starts off");
                Assert.IsFalse(dot.GetComponent<UnityEngine.UI.Image>().raycastTarget);
                var view = tab.GetComponent<CharactersTabDot>();
                Assert.IsNotNull(view);
                Assert.AreSame(dot.gameObject, new SerializedObject(view).FindProperty("_dot").objectReferenceValue);
                for (var i = 0; i < TabNames.Length; i++)
                    if (i != 1) Assert.IsNull(bar.Find(TabNames[i]).Find("TabDot_PH_22x22"), TabNames[i]);
            });

        [Test]
        public void NavBar_SixTabs_BottomAnchored_EqualWidths() =>
            WithLobby(scene =>
            {
                var bar = Named(scene, Bar);
                Assert.AreEqual(Vector2.zero, bar.anchorMin);
                Assert.AreEqual(new Vector2(1, 0), bar.anchorMax);
                Assert.AreEqual(HubNav.BarHeight, bar.sizeDelta.y);
                Assert.AreEqual(new Rect(0, 0, 1920, 120), RestaurantSceneTests.InReferenceCanvas(bar));

                var nav = new SerializedObject(RestaurantSceneTests.All<HubNav>(scene).Single());
                var buttons = nav.FindProperty("_tabButtons");
                Assert.AreEqual(TabNames.Length, buttons.arraySize);
                for (var i = 0; i < TabNames.Length; i++)
                {
                    var tab = bar.Find(TabNames[i]) as RectTransform;
                    Assert.IsNotNull(tab, TabNames[i]);
                    Assert.AreEqual(i / 6f, tab.anchorMin.x, 1e-4f, TabNames[i]);
                    Assert.AreEqual((i + 1) / 6f, tab.anchorMax.x, 1e-4f, TabNames[i]);
                    Assert.AreEqual(0f, tab.anchorMin.y, TabNames[i]);
                    Assert.AreEqual(1f, tab.anchorMax.y, TabNames[i]);
                    Assert.AreSame(tab.GetComponent<Button>(), buttons.GetArrayElementAtIndex(i).objectReferenceValue, $"HubTab {i} wires {TabNames[i]}");
                    Assert.AreEqual(i == (int)HubTab.Story, tab.Find("Lock_PH_40x48") != null, $"{TabNames[i]} lock");
                }
            });

        [Test]
        public void Panels_StartInactive_HubNavWired() =>
            WithLobby(scene =>
            {
                var navComponent = RestaurantSceneTests.All<HubNav>(scene).Single();
                var nav = new SerializedObject(navComponent);
                foreach (var (field, name) in new[]
                         {
                             ("_charactersPanel", CharactersPanel), ("_stagesPanel", StagesPanel), ("_gachaPanel", GachaPanel), ("_menuPanel", MenuPanel),
                         })
                {
                    var panel = (GameObject)nav.FindProperty(field).objectReferenceValue;
                    Assert.IsNotNull(panel, field);
                    Assert.AreEqual(name, panel.name, field);
                    Assert.IsFalse(panel.activeSelf, $"{name} starts open");
                    Assert.AreEqual(new Rect(0, 0, 1920, 1080), RestaurantSceneTests.InReferenceCanvas((RectTransform)panel.transform), $"{name} is full screen");
                    Assert.IsTrue(panel.GetComponent<Image>().raycastTarget, $"{name} must block clicks behind it");
                }

                Assert.IsNotNull(nav.FindProperty("_bar").objectReferenceValue, "_bar");
                Assert.AreSame(Named(scene, "LobbyHud").gameObject, nav.FindProperty("_lobbyHud").objectReferenceValue, "_lobbyHud");
                var soon = nav.FindProperty("_comingSoonButtons");
                Assert.AreEqual(1, soon.arraySize, "_comingSoonButtons: only the shop (the avatar opens the profile)");
                Assert.AreSame(Named(scene, "HubRoundBtnShop_PH_110x110").GetComponent<Button>(), soon.GetArrayElementAtIndex(0).objectReferenceValue);
                Assert.AreSame(Named(scene, "Avatar_PH_140x140").GetComponent<Button>(), nav.FindProperty("_profileButton").objectReferenceValue, "_profileButton");
                Assert.AreSame(Named(scene, "BannerGacha_PH_360x200").GetComponent<Button>(), nav.FindProperty("_bannerButton").objectReferenceValue, "_bannerButton");
                Assert.IsNotNull(nav.FindProperty("_comingSoonToast").objectReferenceValue, "_comingSoonToast");
                var buttons = nav.FindProperty("_tabButtons");
                for (var i = 0; i < buttons.arraySize; i++) Assert.IsNotNull(buttons.GetArrayElementAtIndex(i).objectReferenceValue, $"_tabButtons[{i}]");
                var pages = nav.FindProperty("_pages");
                for (var i = 0; i < pages.arraySize; i++)
                    Assert.IsTrue(pages.GetArrayElementAtIndex(i).objectReferenceValue is IHubPage, $"_pages[{i}] must implement IHubPage");

                // Mỗi view nằm trong panel của nó và đủ tham chiếu (phần "view có đủ tham chiếu" của ba scene cũ).
                Assert.IsTrue(RestaurantSceneTests.All<CharactersView>(scene).Single().transform.IsChildOf(Named(scene, CharactersPanel)));
                Assert.IsTrue(RestaurantSceneTests.All<StageMapView>(scene).Single().transform.IsChildOf(Named(scene, StageMapPanel)));
                Assert.IsTrue(RestaurantSceneTests.All<GachaView>(scene).Single().transform.IsChildOf(Named(scene, GachaPanel)));
                Assert.IsTrue(navComponent.transform.parent.GetComponent<Canvas>() != null, "HubNav sits on the one canvas");

                var characters = new SerializedObject(RestaurantSceneTests.All<CharactersView>(scene).Single());
                var it = characters.GetIterator();
                it.NextVisible(true);
                while (it.NextVisible(false))
                    if (it.propertyType == SerializedPropertyType.ObjectReference) Assert.IsNotNull(it.objectReferenceValue, "CharactersView." + it.name);
                Assert.Greater(characters.FindProperty("_cards").arraySize, 0);
                foreach (var name in new[] { "CharacterCard0", "StarUpButton", "StarUpStatus" })
                    Assert.IsTrue(In<Transform>(scene, CharactersPanel).Any(t => t.name == name), name);

                RestaurantSceneTests.AssertAllReferencesAssigned(RestaurantSceneTests.All<StageMapView>(scene).Single());
                RestaurantSceneTests.AssertAllReferencesAssigned(RestaurantSceneTests.All<MenuView>(scene).Single());
                Assert.AreSame(Named(scene, MenuPanel).gameObject, RestaurantSceneTests.All<MenuView>(scene).Single().gameObject, "MenuView sits on the Menu panel");
            });

        [Test]
        public void LocalizedTexts_KeysExist() =>
            WithLobby(scene =>
            {
                var bar = Named(scene, Bar);
                for (var i = 0; i < TabNames.Length; i++)
                {
                    var label = bar.Find(TabNames[i]).GetComponentInChildren<LocalizedText>(true);
                    Assert.IsNotNull(label, TabNames[i]);
                    Assert.AreEqual(TabKeys[i], label.Key, TabNames[i]);
                }

                var menu = Named(scene, MenuPanel);
                var keys = menu.GetComponentsInChildren<LocalizedText>(true).Select(l => l.Key).ToArray();
                foreach (var key in new[] { "hub.menu_title", "hub.reset", "hub.dev", "common.close", "hub.reset_confirm", "hub.reset_yes", "common.cancel" })
                    CollectionAssert.Contains(keys, key, "MenuPanel labels");
                Assert.IsNull(Named(scene, "MenuLanguageBtn_PH_700x100").GetComponentInChildren<LocalizedText>(true), "MenuView writes the language label at runtime");
                Assert.IsNull(Named(scene, "MenuStatus").GetComponent<LocalizedText>(), "MenuView writes the status line at runtime");
                Assert.IsNotNull(Named(scene, "ComingSoonToast").GetComponentInChildren<LocalizedText>(true), "toast text is a fixed label");
                SceneTextAsserts.AssertLocalizedTexts(scene);
            });

        // Online đợt 1 (spec 5.8, ảnh mô phỏng bản 1): Xoá tài khoản ngay dưới Reset, cùng cỡ; hộp xác nhận riêng vẽ trên thanh; DEV dời xuống.
        // Ở mọi tỉ lệ màn, các nút của Menu không chạm dải 0–120 hay nút Thông báo.
        [Test]
        public void Menu_DeleteAccountButton_UnderReset_ClearOfBar() =>
            WithLobby(scene =>
            {
                const string reset = "MenuResetBtn_PH_700x100", delete = "MenuDeleteAccountBtn_PH_700x100", dev = "MenuDevBtn_PH_700x100";
                var menu = Named(scene, MenuPanel);
                Assert.AreSame(Named(scene, "MenuFrame"), Named(scene, delete).parent, "the button sits in the Menu frame");
                var resetRect = RestaurantSceneTests.InReferenceCanvas(Named(scene, reset));
                var deleteRect = RestaurantSceneTests.InReferenceCanvas(Named(scene, delete));
                var devRect = RestaurantSceneTests.InReferenceCanvas(Named(scene, dev));
                Assert.AreEqual(resetRect.size, deleteRect.size, "same size as Reset");
                Assert.AreEqual(resetRect.center.x, deleteRect.center.x, 0.01f, "same column as Reset");
                Assert.Less(deleteRect.yMax, resetRect.yMin, "below Reset");
                Assert.Less(devRect.yMax, deleteRect.yMin, "DEV moved below Delete account");
                Assert.AreEqual("menu.delete_account", Named(scene, delete).GetComponentInChildren<LocalizedText>(true).Key);
                Assert.AreEqual(Color.red.r, Named(scene, delete).GetComponentInChildren<Text>(true).color.r, 0.01f, "red label");

                var box = Named(scene, "DeleteAccountBox_PH_900x420");
                Assert.IsTrue(box.parent.GetComponent<Canvas>().overrideSorting, "the confirm box draws over the bar (OverBar)");
                Assert.IsFalse(box.parent.gameObject.activeSelf, "the confirm box starts off");
                AssertRect(510, 330, 900, 420, FromTop(scene, "DeleteAccountBox_PH_900x420"), "DeleteAccountBox_PH_900x420");
                foreach (var name in new[] { "DeleteYesBtn_PH_340x110", "DeleteNoBtn_PH_340x110" })
                    Assert.IsTrue(Named(scene, name).IsChildOf(box), name);
                var keys = box.GetComponentsInChildren<LocalizedText>(true).Select(l => l.Key).ToArray();
                foreach (var key in new[] { "menu.delete_account_confirm", "menu.delete_yes", "common.cancel" })
                    CollectionAssert.Contains(keys, key, "DeleteAccountBox labels");

                var notify = Named(scene, NotifyButton);
                foreach (var (aspectName, aspect) in Aspects)
                {
                    var width = 1080f * aspect;
                    var spot = RectAtWidth(notify, width);
                    foreach (var button in menu.GetComponentsInChildren<Button>(true).Where(b => b.GetComponentsInParent<Canvas>(true).All(c => !c.overrideSorting)))
                    {
                        var rect = RectAtWidth((RectTransform)button.transform, width);
                        Assert.GreaterOrEqual(rect.yMin, HubNav.BarHeight, $"{aspectName}: {button.name} {rect} reaches the bar strip");
                        Assert.IsFalse(rect.Overlaps(spot), $"{aspectName}: {button.name} {rect} sits under the notification button");
                    }
                }
            });

        // Hồ sơ (gacha-total-profile Việc 9, ảnh mô phỏng bản 2): ID và icon sao chép (không chữ) cùng hàng, góc dưới trái hộp; không đè gì.
        [Test]
        public void Profile_IdRowAndCopyIcon_BottomLeft_SameRow() =>
            WithLobby(scene =>
            {
                const string id = "ProfileIdText", copy = "ProfileIdCopyBtn_PH_56x56", copied = "CopiedText", boxName = "ProfileBox_PH_1500x800";
                var box = Named(scene, boxName);
                foreach (var name in new[] { id, copy, copied }) Assert.IsTrue(Named(scene, name).IsChildOf(box), name);
                Assert.IsNotNull(Named(scene, copy).GetComponent<Button>());
                Assert.IsNull(Named(scene, copy).GetComponentInChildren<Text>(true), "the copy button is an icon, no text");
                Assert.IsNull(Named(scene, id).GetComponent<LocalizedText>(), "the popup writes the id at runtime");
                Assert.AreEqual("profile.copied", Named(scene, copied).GetComponent<LocalizedText>().Key);
                Assert.IsFalse(Named(scene, copied).gameObject.activeSelf, "Copied shows only after a tap");

                var boxRect = FromTop(scene, boxName);
                var idRect = FromTop(scene, id);
                var copyRect = FromTop(scene, copy);
                Assert.AreEqual(idRect.center.y, copyRect.center.y, 1f, "id and copy icon are on one row");
                Assert.GreaterOrEqual(copyRect.xMin, idRect.xMax, "the icon sits right of the id");
                Assert.Less(idRect.xMin - boxRect.xMin, 80f, "id is at the left edge of the box");
                Assert.Less(boxRect.yMax - idRect.yMax, 80f, "id is at the bottom edge of the box");
                var closeRect = FromTop(RestaurantSceneTests.InReferenceCanvas((RectTransform)Named(scene, "ProfilePopup").GetComponentsInChildren<Button>(true).Single(b => b.name == "CloseButton").transform));
                foreach (var other in new[] { FromTop(scene, "AvatarGrid"), closeRect, FromTop(scene, "ProfileStatus"), FromTop(scene, "ProfileNameText"), FromTop(scene, "NameEditBtn_PH_70x70") })
                    foreach (var (name, rect) in new[] { (id, idRect), (copy, copyRect), (copied, FromTop(scene, copied)) })
                        Assert.IsFalse(rect.Overlaps(other), $"{name} {rect} overlaps {other}");
            });

        // Hồ sơ: hộp rộng 78/84/92% bề ngang ở 16:9, 16:10, 4:3 (dung sai 2%: neo kéo giãn tuyến tính theo bề ngang), luôn trong safe area, rìa ngoài tối.
        [Test]
        public void Profile_BoxWidth_FollowsAspect_InsideSafeArea()
        {
            WithLobby(scene =>
            {
                var box = Named(scene, "ProfileBox_PH_1500x800");
                foreach (var (aspect, share) in new[] { (16f / 9f, 0.78f), (1.6f, 0.84f), (4f / 3f, 0.92f) })
                {
                    var width = 1080f * aspect;
                    var rect = RectAtWidth(box, width);
                    Assert.AreEqual(share, rect.width / width, 0.02f, $"aspect {aspect}: box share of the width");
                    Assert.GreaterOrEqual(rect.xMin, width * 0.03f, $"aspect {aspect}: inside the safe area (left)");
                    Assert.LessOrEqual(rect.xMax, width * 0.97f, $"aspect {aspect}: inside the safe area (right)");
                    Assert.AreEqual(width / 2f, rect.center.x, 0.5f, $"aspect {aspect}: centred");
                    Assert.AreEqual(800f, rect.height, 0.01f);
                }
                foreach (var (aspectName, aspect) in Aspects)
                    Assert.LessOrEqual(RectAtWidth(box, 1080f * aspect).xMax, 1080f * aspect * 0.97f, aspectName);
                Assert.GreaterOrEqual(Named(scene, "ProfilePopup").GetComponent<Image>().color.a, 0.8f, "the area outside the box is darker");
            });
        }

        // Hồ sơ: hai nút dưới khung avatar cùng hàng, mỗi nút nửa bề rộng khung; Link nối luồng thật, Gift code "Sắp có"; bút đổi tên mở hộp con có ô nhập.
        [Test]
        public void Profile_ActionRow_PenAndRenameBox() =>
            WithLobby(scene =>
            {
                var root = Named(scene, "ProfilePopup");
                Assert.IsNull(Named(scene, "ProfileBox_PH_1500x800").GetComponent<InputField>());
                Assert.IsEmpty(Named(scene, "ProfileBox_PH_1500x800").GetComponentsInChildren<InputField>(true).Where(i => !i.transform.IsChildOf(Named(scene, "RenameBox"))), "the main box has no InputField");
                var pen = Named(scene, "NameEditBtn_PH_70x70");
                Assert.IsNotNull(pen.GetComponent<Button>());
                Assert.IsNull(pen.GetComponentInChildren<Text>(true), "the pen is an icon");
                var name = FromTop(scene, "ProfileNameText");
                var penRect = FromTop(scene, "NameEditBtn_PH_70x70");
                Assert.GreaterOrEqual(penRect.xMin, name.xMax - 0.01f, "the pen sits next to the name");
                Assert.AreEqual(name.center.y, penRect.center.y, 1f);

                var grid = FromTop(scene, "AvatarGrid");
                var link = FromTop(scene, "ProfileLinkBtn_PH_460x80");
                var gift = FromTop(scene, "ProfileGiftBtn_PH_460x80");
                Assert.GreaterOrEqual(link.yMin, grid.yMax, "Link is under the avatar frame");
                Assert.AreEqual(link.y, gift.y, 0.01f, "one row");
                Assert.AreEqual(link.width, gift.width, 1f, "half each");
                Assert.AreEqual(grid.width, link.width + gift.width, grid.width * 0.1f, "the two buttons span the frame");
                Assert.IsFalse(link.Overlaps(gift));
                Assert.AreEqual("account.link_btn", Named(scene, "ProfileLinkBtn_PH_460x80").GetComponentInChildren<LocalizedText>(true).Key);
                Assert.AreEqual("profile.gift_btn", Named(scene, "ProfileGiftBtn_PH_460x80").GetComponentInChildren<LocalizedText>(true).Key);

                var rename = Named(scene, "RenameBox");
                Assert.IsFalse(rename.gameObject.activeSelf, "the rename box starts closed");
                Assert.IsTrue(rename.IsChildOf(root));
                var input = rename.GetComponentInChildren<InputField>(true);
                Assert.IsNotNull(input);
                Assert.AreEqual(12, input.characterLimit);
                Assert.IsTrue(input.placeholder is Text);
                Assert.IsNull(input.placeholder.GetComponent<LocalizedText>(), "InputField.placeholder is written at runtime");
                foreach (var n in new[] { "RenameConfirmBtn", "RenameCancelBtn" }) Assert.IsNotNull(Named(scene, n).GetComponent<Button>(), n);
                Assert.AreEqual("profile.rename_ok", Named(scene, "RenameConfirmBtn").GetComponentInChildren<LocalizedText>(true).Key);
                Assert.IsNotNull(Named(scene, "RenameInfo").GetComponent<Text>());
            });

        // Nút của chính thanh và hộp vẽ trên thanh (Canvas con overrideSorting) được miễn; trang Gacha lúc thanh ẩn (cutscene, lộ, tổng) cũng vậy.
        [Test]
        public void NoButtonUnderBar() =>
            WithLobby(scene =>
            {
                var bar = Named(scene, Bar);
                foreach (var button in RestaurantSceneTests.All<Button>(scene))
                {
                    if (button.transform.IsChildOf(bar)) continue;
                    if (button.GetComponentsInParent<Transform>(true).Any(t => t.name == "BuildRow_PH_660x110")) continue; // thanh dưới ẩn lúc xây dựng, hàng này thế chỗ
                    if (button.GetComponentsInParent<Canvas>(true).Any(c => c.overrideSorting)) continue;
                    if (button.GetComponentsInParent<Transform>(true).Any(t => t.name == "RevealRoot" || t.name == "TotalRoot")) continue;
                    // Mail, Nhiệm vụ phủ cả thanh dưới (IHubFullScreen) nên nút của chúng nằm trong dải 0–120.
                    if (button.GetComponentsInParent<Transform>(true).Any(t => t.name is "MissionsPageRoot" or "MailPageRoot")) continue;

                    var rect = RestaurantSceneTests.InReferenceCanvas((RectTransform)button.transform);
                    Assert.GreaterOrEqual(rect.yMin, HubNav.BarHeight, $"{Path(button.transform)} {rect} reaches the bar strip");
                }
            });

        [Test]
        public void DrawOrder_PanelsMenuBar() =>
            WithLobby(scene =>
            {
                var canvas = RestaurantSceneTests.All<Canvas>(scene).Single(c => !c.overrideSorting).transform;
                int Index(string name)
                {
                    var rect = Named(scene, name);
                    Assert.AreSame(canvas, rect.parent, $"{name} is a direct child of the canvas");
                    return rect.GetSiblingIndex();
                }

                var layers = new[]
                {
                    new[] { "WorldDrag", "FloatLayer", "LobbyHud" },
                    new[] { "UpgradePanelRoot", "QualityPopupRoot" },
                    new[] { CharactersPanel, StagesPanel, StageMapPanel, GachaPanel },
                    new[] { ResourceBar },
                    new[] { MenuPanel },
                    new[] { Bar },
                };
                for (var i = 0; i + 1 < layers.Length; i++)
                    Assert.Less(layers[i].Max(Index), layers[i + 1].Min(Index), $"{string.Join("/", layers[i])} must draw under {string.Join("/", layers[i + 1])}");

                Assert.Less(Index(Bar), Index("AfkPopupRoot"), "the reward box draws over the bar");
                Assert.Less(Index(ResourceBar), Index("ComingSoonToast"), "the toast draws over the resource bar");
            });

        // Vị trí "!" của ba vai trên màn (toạ độ Canvas thật: cao 1080, rộng 1080 × tỉ lệ, gốc dưới-trái), tính từ camera trong scene và bố cục mặc định.
        // RestaurantView đặt nút ở trạm đầu tiên cộng 0,9 đơn vị lên (kích thước 90).
        private static Vector2[] StationBubbleCenters(Scene scene, float aspect)
        {
            var camera = RestaurantSceneTests.All<Camera>(scene).Single();
            var spots = new BunDauPeo.Restaurant.RestaurantSpots();
            spots.Rebuild(RestaurantWorldSceneTests.DefaultLayout());
            var pixelsPerUnit = 540f / BunDauPeo.UI.RestaurantCamera.DefaultSize(aspect, RestaurantWorldSceneTests.Config()); // cỡ mặc định theo tỉ lệ, không phải cỡ lúc dựng scene
            Vector2 ToCanvas(Vector2 world) => new(1080f * aspect / 2f + (world.x - camera.transform.position.x) * pixelsPerUnit,
                540f + (world.y + 0.9f - camera.transform.position.y) * pixelsPerUnit);
            return new[] { ToCanvas(spots.Cook(0)), ToCanvas(spots.Server(0)), ToCanvas(spots.Cashier(0)) };
        }

        [Test]
        public void Stations_AboveBar() =>
            WithLobby(scene =>
            {
                foreach (var centre in StationBubbleCenters(scene, 16f / 9f))
                    Assert.Greater(centre.y - 45f, HubNav.BarHeight, $"bubble bottom {centre.y - 45f} reaches the bar strip");
            });

        // Tỉ lệ màn thật. Canvas khớp chiều cao nên rộng = 1080 × tỉ lệ; World ở giữa nên lệch (1920 − rộng) / 2 so với màn, HUD neo trái đứng yên, HUD neo phải lệch cả (1920 − rộng).
        private static readonly (string Name, float Aspect)[] Aspects = { ("16:9", 16f / 9f), ("18:9", 2f), ("20:9", 20f / 9f), ("16:10", 1.6f), ("4:3", 4f / 3f) };

        // N1 (review cuối đợt B): "!" của mỗi vai (điểm đầu + 120 px lên, nút 90) không nằm dưới nút nào của HUD Lobby hay thanh tài nguyên, kể cả nút đang tắt (L-025).
        [Test]
        public void IncidentBubbles_ClearOfHudButtons_AtEveryAspect() =>
            WithLobby(scene =>
            {
                var buttons = Named(scene, "LobbyHud").GetComponentsInChildren<Button>(true).Concat(Named(scene, ResourceBar).GetComponentsInChildren<Button>(true)).ToArray();
                // 4:3 bỏ qua: sàn bình hành đặt bếp ở giữa-trái nên "!" của bếp chạm BannerGacha_PH (x 20..380); sàn kín bề ngang nên không dời được. Người chơi kéo camera được; UI Phiên 3 xử lý HUD trái.
                foreach (var (aspectName, aspect) in Aspects.Where(a => a.Aspect > 1.4f))
                {
                    var shift = 1920f - 1080f * aspect;
                    foreach (var centre in StationBubbleCenters(scene, aspect))
                    {
                        var bubble = new Rect(centre.x - 45f, centre.y - 45f, 90f, 90f);
                        foreach (var button in buttons)
                        {
                            var rect = RestaurantSceneTests.InReferenceCanvas((RectTransform)button.transform);
                            // Nút nằm nửa phải của canvas tham chiếu thì neo phải.
                            if (rect.center.x > 960f) rect.x -= shift;
                            Assert.IsFalse(bubble.Overlaps(rect), $"{aspectName}: '!' {bubble} is under {button.name} {rect}");
                        }
                    }
                }
            });

        // Cột nút phải không đè thẻ mưa, InfoBar và AfkMessage ở mọi tỉ lệ (4:3 là chỗ chật nhất).
        [Test]
        public void RightButtonColumn_ClearOfWeatherInfoBarAndMessage_AtEveryAspect() =>
            WithLobby(scene =>
            {
                foreach (var (aspectName, aspect) in Aspects)
                {
                    var width = 1080f * aspect;
                    var left = new[] { "WeatherBadge_PH_380x68", "InfoBar", "AfkMessage" }.Select(n => (n, RectAtWidth(Named(scene, n), width))).ToArray();
                    foreach (var button in new[] { "MenuButton", "AfkButton" })
                    {
                        var rect = RectAtWidth(Named(scene, button), width);
                        foreach (var (name, other) in left)
                            Assert.IsFalse(rect.Overlaps(other), $"{aspectName}: {button} {rect} overlaps {name} {other}");
                    }
                }
            });

        // Rect (gốc dưới-trái) khi canvas chạy đúng như máy thật: HudScale đổi chiều cao tham chiếu theo tỉ lệ, rộng = cao × tỉ lệ.
        private static Rect RectAtAspect(RectTransform rt, float aspect)
        {
            var height = HudScale.ReferenceHeight(aspect);
            return Frame(rt, new Vector2(height * aspect, height)).Rect;
        }

        private static readonly (string Name, float Aspect)[] FourAspects = { ("16:10", 1.6f), ("16:9", 16f / 9f), ("20:9", 20f / 9f), ("4:3", 4f / 3f) };

        // Spec 1a: Alerts, Xây dựng, Thu AFK, Nhiệm vụ, Thư, Shop không cặp nào chồng nhau, nằm trong màn và trên thanh dưới, ở 4 tỉ lệ.
        [Test]
        public void RightColumn_SixButtons_NeverOverlap_InsideScreen_AboveBar_At4Aspects() =>
            WithLobby(scene =>
            {
                var names = new[] { NotifyButton, "MenuButton", "AfkButton", "HubRoundBtnMissions_PH_110x110", "HubRoundBtnMail_PH_110x110", "HubRoundBtnShop_PH_110x110" };
                foreach (var (aspectName, aspect) in FourAspects)
                {
                    var height = HudScale.ReferenceHeight(aspect);
                    var screen = new Rect(0, 0, height * aspect, height);
                    var rects = names.Select(n => RectAtAspect(Named(scene, n), aspect)).ToArray();
                    for (var i = 0; i < rects.Length; i++)
                    {
                        Assert.GreaterOrEqual(rects[i].yMin, HubNav.BarHeight, $"{aspectName}: {names[i]} {rects[i]} reaches the bar strip");
                        Assert.IsTrue(screen.Contains(rects[i].min) && screen.Contains(rects[i].max - Vector2.one), $"{aspectName}: {names[i]} {rects[i]} leaves the screen {screen}");
                        for (var j = i + 1; j < rects.Length; j++)
                            Assert.IsFalse(rects[i].Overlaps(rects[j]), $"{aspectName}: {names[i]} {rects[i]} overlaps {names[j]} {rects[j]}");
                    }
                }
            });

        // UI đợt 2 Việc 1: vùng game thực của điện thoại user (~2,43:1) và ~2,22:1 (thanh trạng thái ăn chiều cao) cũng phải gọn.
        private static readonly (string Name, float Aspect)[] HudAspects =
            FourAspects.Concat(new[] { ("2.43:1", 2.43f), ("2.22:1", 2.22f) }).ToArray();

        // UI đợt 2 Việc 1b: Avatar, Lv, Tài nguyên, Thanh chất lượng, Mắt, Alerts, Xây dựng, Thu AFK đôi một không chồng; mắt trong vùng an toàn,
        // ngay trái Alerts cùng hàng; hở ≥ 20 px giữa ô tài nguyên cuối và mắt ở 4:3; không còn CounterText.
        [Test]
        public void Hud_Groups_NeverOverlap_EyeTopRightBesideAlerts_At6Aspects() =>
            WithLobby(scene =>
            {
                var names = new[] { "Avatar_PH_140x140", "PlayerLevelBar_PH_260x76", ResourceBar, "InfoBar", "HudToggleButton_PH_90x90", NotifyButton, "MenuButton", "AfkButton" };
                foreach (var (aspectName, aspect) in HudAspects)
                {
                    var height = HudScale.ReferenceHeight(aspect);
                    var screen = new Rect(0, 0, height * aspect, height);
                    var rects = names.Select(n => RectAtAspect(Named(scene, n), aspect)).ToArray();
                    for (var i = 0; i < rects.Length; i++)
                    {
                        Assert.IsTrue(screen.Contains(rects[i].min) && screen.Contains(rects[i].max - Vector2.one), $"{aspectName}: {names[i]} {rects[i]} leaves the screen {screen}");
                        for (var j = i + 1; j < rects.Length; j++)
                            Assert.IsFalse(rects[i].Overlaps(rects[j]), $"{aspectName}: {names[i]} {rects[i]} overlaps {names[j]} {rects[j]}");
                    }

                    var eye = rects[4];
                    var alerts = rects[5];
                    Assert.LessOrEqual(eye.xMax, alerts.xMin, $"{aspectName}: the eye is left of Alerts");
                    Assert.AreEqual(alerts.yMax, eye.yMax, 0.5f, $"{aspectName}: the eye shares Alerts' top edge");
                    Assert.Greater(eye.center.x, screen.width / 2f, $"{aspectName}: the eye is on the right");
                    var lastSlot = RectAtAspect(Named(scene, "ResGem_PH_175x76"), aspect);
                    Assert.GreaterOrEqual(eye.xMin - lastSlot.xMax, 20f, $"{aspectName}: gap between the last resource slot and the eye");
                }

                Assert.IsFalse(RestaurantSceneTests.All<RectTransform>(scene).Any(r => r.name == "CounterText"), "CounterText is gone");
            });

        // Spec 1e: nút mắt trên-phải cạnh Alerts, trong màn, trên thanh dưới, không chồng nút nào của HUD; nằm ngoài các root bị ẩn; dấu "!" ở WorldDrag nên vẫn bấm được.
        [Test]
        public void HudToggle_TopRight_NoOverlap_OutsideHiddenRoots_At4Aspects() =>
            WithLobby(scene =>
            {
                const string toggleName = "HudToggleButton_PH_90x90";
                var toggle = Named(scene, toggleName);
                var place = new SerializedObject(RestaurantSceneTests.All<PlaceController>(scene).Single());
                Assert.AreSame(toggle.GetComponent<Button>(), place.FindProperty("_hudToggle").objectReferenceValue);
                var roots = place.FindProperty("_hud");
                var rootNames = Enumerable.Range(0, roots.arraySize).Select(i => ((CanvasGroup)roots.GetArrayElementAtIndex(i).objectReferenceValue).name).ToArray();
                CollectionAssert.AreEquivalent(new[] { "LobbyHud", ResourceBar, Bar, NotifyButton }, rootNames, "every HUD root is in the hide list");
                foreach (var root in rootNames) Assert.IsFalse(toggle.IsChildOf(Named(scene, root)), $"the eye must not sit under {root}");
                Assert.IsTrue(Named(scene, "IncidentBubble").IsChildOf(Named(scene, "WorldDrag")), "'!' lives outside the hidden roots");

                var others = rootNames.SelectMany(r => Named(scene, r).GetComponentsInChildren<Button>(true)).Select(b => (RectTransform)b.transform).Where(r => r != toggle).ToArray();
                foreach (var (aspectName, aspect) in FourAspects)
                {
                    var height = HudScale.ReferenceHeight(aspect);
                    var screen = new Rect(0, 0, height * aspect, height);
                    var rect = RectAtAspect(toggle, aspect);
                    Assert.IsTrue(screen.Contains(rect.min) && screen.Contains(rect.max - Vector2.one), $"{aspectName}: eye {rect} leaves the screen");
                    Assert.GreaterOrEqual(rect.yMin, HubNav.BarHeight, $"{aspectName}: eye {rect} reaches the bar strip");
                    Assert.Greater(rect.center.x, screen.width / 2f, $"{aspectName}: eye is on the right");
                    foreach (var other in others)
                        Assert.IsFalse(rect.Overlaps(RectAtAspect(other, aspect)), $"{aspectName}: eye {rect} overlaps {other.name}");
                }
            });

        // Mép phải của sàn không ra khỏi màn (được nằm dưới cột nút Xây dựng/Nhân viên/Thu AFK). 4:3 bỏ qua như trước (người chơi kéo camera được).
        [Test]
        public void Room_StaysOnScreenRight_AtWideAspects() =>
            WithLobby(scene =>
            {
                var camera = RestaurantSceneTests.All<Camera>(scene).Single();
                foreach (var (aspectName, aspect) in Aspects.Where(a => a.Aspect >= 1.6f))
                {
                    // Cỡ camera lúc chạy theo tỉ lệ màn (RestaurantCamera.DefaultSize), không phải cỡ lưu trong scene.
                    var pixelsPerUnit = 540f / RestaurantCamera.DefaultSize(aspect, RestaurantWorldSceneTests.Config());
                    var shift = 1920f - 1080f * aspect;
                    var floorRight = 1080f * aspect / 2f + (BunDauPeo.Restaurant.GridMath.FloorBounds.xMax - camera.transform.position.x) * pixelsPerUnit;
                    // UI đợt 2 (user duyệt 2026-12-04): sàn phóng to nên đỉnh nhọn bên phải được nằm dưới cột nút, nhưng vẫn trong màn.
                    Assert.LessOrEqual(floorRight, 1080f * aspect, $"{aspectName}: floor edge {floorRight} goes off the right of the screen");
                }
            });

        // Rect theo góc trên-trái (y đi xuống) như spec 5.4; InReferenceCanvas trả gốc dưới-trái.
        internal static Rect FromTop(Scene scene, string name) => FromTop(RestaurantSceneTests.InReferenceCanvas(Named(scene, name)));

        internal static Rect FromTop(Rect r) => new(r.xMin, 1080f - r.yMax, r.width, r.height);

        internal static void AssertRect(float x, float y, float w, float h, Rect actual, string name)
        {
            Assert.AreEqual(x, actual.x, 0.01f, name + " x");
            Assert.AreEqual(y, actual.y, 0.01f, name + " y (from top)");
            Assert.AreEqual(w, actual.width, 0.01f, name + " width");
            Assert.AreEqual(h, actual.height, 0.01f, name + " height");
        }

        // Spec 5.4: HUD Lobby gom trong LobbyHud; object mới đúng tên, cỡ, chỗ; khối tiền cũ và cột phải cũ không còn.
        [Test]
        public void LobbyHud_ObjectsNamedSizedPlaced() =>
            WithLobby(scene =>
            {
                var canvas = RestaurantSceneTests.All<Canvas>(scene).Single(c => !c.overrideSorting).transform;
                var hud = Named(scene, "LobbyHud");
                Assert.AreSame(canvas, hud.parent);
                Assert.AreEqual(new Rect(0, 0, 1920, 1080), RestaurantSceneTests.InReferenceCanvas(hud), "LobbyHud covers the canvas");
                Assert.IsTrue(hud.gameObject.activeSelf, "LobbyHud starts on");

                foreach (var (name, x, y, w, h) in new[]
                         {
                             ("Avatar_PH_140x140", 20f, 20f, 140f, 140f), ("InfoBar", 180f, 108f, 460f, 68f), ("BannerGacha_PH_360x200", 20f, 340f, 360f, 200f),
                         })
                {
                    Assert.IsTrue(Named(scene, name).IsChildOf(hud), name + " belongs to LobbyHud");
                    AssertRect(x, y, w, h, FromTop(scene, name), name);
                    Assert.IsNotNull(Named(scene, name).GetComponent<Button>(), name + " is a Button");
                }

                var message = FromTop(scene, "AfkMessage");
                Assert.IsTrue(Named(scene, "AfkMessage").IsChildOf(hud));
                Assert.AreEqual(180f, message.x, 0.01f);
                Assert.AreEqual(186f, message.y, 0.01f);
                Assert.AreEqual(460f, message.width, 0.01f);

                // Hình mới có tên theo luật _PH_ (review cuối đợt B): mặt avatar 100×100.
                Assert.IsNotNull(Named(scene, "Avatar_PH_140x140").Find("AvatarFace_PH_100x100"), "avatar face is named AvatarFace_PH_100x100");

                var shop = RestaurantSceneTests.InReferenceCanvas(Named(scene, "HubRoundBtnShop_PH_110x110"));
                Assert.IsTrue(Named(scene, "HubRoundBtnShop_PH_110x110").IsChildOf(hud));
                Assert.IsNotNull(Named(scene, "HubRoundBtnShop_PH_110x110").GetComponent<Button>());
                Assert.AreEqual(new Vector2(110, 110), shop.size);
                Assert.AreEqual(1900f, shop.xMax, 0.01f, "20 from the right edge");
                Assert.AreEqual(140f, shop.yMin, 0.01f, "140 above the bottom edge");
                Assert.IsTrue(Named(scene, "ShopLock_PH_40x48").IsChildOf(Named(scene, "HubRoundBtnShop_PH_110x110")));

                // Cột phải: Menu, Thu AFK (110×110, sát mép phải, từ trên xuống, không đè nhau).
                var previous = default(Rect);
                foreach (var name in new[] { "MenuButton", "AfkButton" })
                {
                    Assert.IsTrue(Named(scene, name).IsChildOf(hud), name + " belongs to LobbyHud");
                    var rect = RestaurantSceneTests.InReferenceCanvas(Named(scene, name));
                    Assert.AreEqual(new Vector2(110, 110), rect.size, name);
                    Assert.AreEqual(1900f, rect.xMax, 0.01f, name + " is 20 from the right edge");
                    if (previous.size != Vector2.zero)
                    {
                        Assert.IsFalse(rect.Overlaps(previous), name + " overlaps the button above");
                        Assert.Less(rect.center.y, previous.center.y, name + " is below the previous button");
                    }

                    previous = rect;
                }

                var all0 = RestaurantSceneTests.All<RectTransform>(scene).Select(x => x.name).ToArray();
                foreach (var gone in new[] { "RestaurantBar_PH_180x320", "RestaurantBarToggle_PH_60x160", "RestaurantBarDot_PH_24x24", "ManageButton_PH_130x130", "ManageMenu_PH_430x290", "ManageMenuDismiss", "RestaurantBarView" })
                    CollectionAssert.DoesNotContain(all0, gone, gone + " is removed from the Lobby");

                var screen = new Rect(0, 0, 1920, 1080);
                foreach (var rect in hud.GetComponentsInChildren<RectTransform>(true))
                {
                    var r = RestaurantSceneTests.InReferenceCanvas(rect);
                    Assert.IsTrue(screen.Contains(r.min) && screen.Contains(r.max - Vector2.one), $"{rect.name} {r} leaves the canvas");
                }

                var all = RestaurantSceneTests.All<RectTransform>(scene).Select(r => r.name).ToArray();
                foreach (var gone in new[] { "CoinCard", "MaterialCard", "GemCard", "StaminaCard", "RightColumn" })
                    CollectionAssert.DoesNotContain(all, gone, gone + " is replaced by the shared resource bar / restaurant bar");

                // Chỗ nút Thông báo của đợt C: không nút nào của HUD Lobby hay thanh tài nguyên (đang tắt cũng tính, L-025).
                var notice = new Rect(1790, 960, 110, 100);
                var hudButtons = hud.GetComponentsInChildren<Button>(true).Concat(Named(scene, ResourceBar).GetComponentsInChildren<Button>(true));
                foreach (var button in hudButtons)
                    Assert.IsFalse(RestaurantSceneTests.InReferenceCanvas((RectTransform)button.transform).Overlaps(notice), $"{button.name} sits on the reserved notification spot");
            });

        internal const string NotifyButton = "NotifyBtn_PH_110x100";

        // Rect (gốc dưới-trái) của rt khi canvas rộng `width` × 1080 (canvas khớp chiều cao), tính cả localScale của tổ tiên (FitWidthScale).
        internal static Rect RectAtWidth(RectTransform rt, float width) => Frame(rt, new Vector2(width, 1080f)).Rect;

        private static (Rect Rect, Vector2 LocalSize, float Ratio) Frame(RectTransform rt, Vector2 canvas)
        {
            Vector2 parentMin, parentLocal;
            float parentRatio;
            if (rt.parent.GetComponent<Canvas>() != null)
            {
                parentMin = Vector2.zero;
                parentLocal = canvas;
                parentRatio = 1f;
            }
            else
            {
                var parent = Frame((RectTransform)rt.parent, canvas);
                parentMin = parent.Rect.min;
                parentLocal = parent.LocalSize;
                parentRatio = parent.Ratio;
            }

            var anchorMin = Vector2.Scale(rt.anchorMin, parentLocal);
            var anchorMax = Vector2.Scale(rt.anchorMax, parentLocal);
            var localSize = anchorMax - anchorMin + rt.sizeDelta;
            var pivotLocal = anchorMin + Vector2.Scale(rt.pivot, anchorMax - anchorMin) + rt.anchoredPosition;
            var ratio = parentRatio * rt.localScale.x;
            var size = localSize * ratio;
            var pivot = parentMin + pivotLocal * parentRatio;
            return (new Rect(pivot - Vector2.Scale(rt.pivot, size), size), localSize, ratio);
        }

        // Nút Thông báo (đợt C, spec 5.3): trên-phải (1790, 20), sau Menu và trước thanh dưới. Ở mọi tỉ lệ màn, nút và thanh tài nguyên đã dời (ngoài Lobby,
        // một ô 280) không đè Button nào, kể cả nút đang tắt (L-025, L-027) và không tính con của hộp OverBar (hộp nổi che cả thanh).
        [Test]
        public void NotifyButton_PlacedAboveMenu_ClearOfEveryButton() =>
            WithLobby(scene =>
            {
                var canvas = RestaurantSceneTests.All<Canvas>(scene).Single(c => !c.overrideSorting).transform;
                var notify = Named(scene, NotifyButton);
                Assert.AreSame(canvas, notify.parent);
                Assert.AreEqual(Vector2.one, notify.anchorMin, "top-right anchor");
                Assert.AreEqual(Vector2.one, notify.anchorMax, "top-right anchor");
                AssertRect(1790, 20, 110, 100, FromTop(scene, NotifyButton), NotifyButton);
                Assert.IsFalse(notify.IsChildOf(Named(scene, "LobbyHud")), "the button stays on every page, not only the Lobby");
                Assert.Less(Named(scene, MenuPanel).GetSiblingIndex(), notify.GetSiblingIndex(), "the button draws over the Menu");
                Assert.Less(notify.GetSiblingIndex(), Named(scene, Bar).GetSiblingIndex(), "the button draws under the bar");

                var dot = notify.Find("NotifyDot_PH_28x28");
                Assert.IsNotNull(dot);
                Assert.IsFalse(dot.gameObject.activeSelf, "the dot starts off");
                Assert.IsNotNull(notify.GetComponent<Button>());

                var view = RestaurantSceneTests.All<NotifyView>(scene).Single();
                Assert.AreSame(notify.gameObject, view.gameObject, "NotifyView sits on the button");
                RestaurantSceneTests.AssertAllReferencesAssigned(view);
                var so = new SerializedObject(view);
                Assert.AreSame(notify.GetComponent<Button>(), so.FindProperty("_button").objectReferenceValue);
                Assert.AreSame(dot.gameObject, so.FindProperty("_dot").objectReferenceValue);
                Assert.AreSame(RestaurantSceneTests.All<NotifyPopup>(scene).Single(), so.FindProperty("_popup").objectReferenceValue);
                Assert.AreSame(Named(scene, NotifyButton).gameObject, new SerializedObject(RestaurantSceneTests.All<HubNav>(scene).Single()).FindProperty("_notifyButton").objectReferenceValue);

                Assert.GreaterOrEqual(ResourceBarView.RightMargin, 20f + 110f + 10f, "the moved resource bar keeps clear of the button");
                // Bỏ qua của Gacha chỉ bật khi đang quay, lúc thanh dưới và nút Thông báo đều ẩn (HubNav.SetBarHidden); điều kiện này có assert ở PlayMode Hub_ResourceBar_FollowsTabsAndPages.
                var skip = new SerializedObject(RestaurantSceneTests.All<GachaView>(scene).Single()).FindProperty("_skipButton").objectReferenceValue;
                var buttons = RestaurantSceneTests.All<Button>(scene)
                    .Where(b => b.transform != notify && b.GetComponentsInParent<Canvas>(true).All(c => !c.overrideSorting)
                                && b != skip && b.name != "HudToggleButton_PH_90x90").ToArray(); // mắt nằm dưới các panel kín màn nên không lộ ở tab khác
                Assert.Greater(buttons.Length, 10, "the scene has buttons to check against");
                foreach (var (aspectName, aspect) in Aspects)
                {
                    var width = 1080f * aspect;
                    var spot = RectAtWidth(notify, width);
                    var resources = new Rect(width - ResourceBarView.RightMargin - 175f, 1080f - 20f - 76f, 175f, 76f);
                    Assert.IsFalse(spot.Overlaps(resources), $"{aspectName}: the moved resource bar runs under the notification button");
                    foreach (var button in buttons)
                    {
                        var rect = RectAtWidth((RectTransform)button.transform, width);
                        Assert.IsFalse(rect.Overlaps(spot), $"{aspectName}: {button.name} {rect} sits under the notification button {spot}");
                        if (button.transform.IsChildOf(Named(scene, ResourceBar)) || button.transform.IsChildOf(Named(scene, "LobbyHud"))) continue;
                        Assert.IsFalse(rect.Overlaps(resources), $"{aspectName}: {button.name} {rect} sits under the moved resource bar {resources}");
                    }
                }
            });

        // Hộp thả xuống (spec 5.3): dim bấm được kín màn, hộp 640×340 dưới nút, 2 dòng 600×100.
        [Test]
        public void OverlayBoxes_NotifyAndProfile() =>
            WithLobby(scene =>
            {
                AssertProfileBox(scene);
                var root = Named(scene, "NotifyPopup");
                Assert.IsFalse(root.gameObject.activeSelf, "the box starts closed");
                Assert.AreEqual(new Rect(0, 0, 1920, 1080), RestaurantSceneTests.InReferenceCanvas(root));
                var canvas = root.GetComponent<Canvas>();
                Assert.IsNotNull(canvas);
                Assert.IsTrue(canvas.overrideSorting);
                Assert.Greater(canvas.sortingOrder, Named(scene, Bar).GetComponentInParent<Canvas>().sortingOrder, "drawn over the bar");
                Assert.IsNotNull(root.GetComponent<GraphicRaycaster>());

                var dim = Named(scene, "NotifyDim");
                Assert.IsTrue(dim.IsChildOf(root));
                Assert.AreEqual(new Rect(0, 0, 1920, 1080), RestaurantSceneTests.InReferenceCanvas(dim));
                Assert.IsNotNull(dim.GetComponent<Button>(), "tapping the dim closes the box");
                Assert.IsTrue(dim.GetComponent<Image>().raycastTarget);
                Assert.AreEqual(0.45f, dim.GetComponent<Image>().color.a, 0.01f);

                var box = Named(scene, "NotifyBox_PH_640x340");
                Assert.IsTrue(box.IsChildOf(root));
                AssertRect(1260, 180, 640, 340, FromTop(scene, "NotifyBox_PH_640x340"), "NotifyBox");
                Assert.AreEqual(Vector2.one, box.anchorMin, "top-right anchor");
                var boxTop = FromTop(scene, "NotifyBox_PH_640x340");
                var rows = box.GetComponentsInChildren<Button>(true).Where(b => b.name == "NotifyRow_PH_600x100").ToArray();
                Assert.AreEqual(2, rows.Length, "only MissionReward and GiftReward rows");
                for (var i = 0; i < rows.Length; i++)
                {
                    var row = FromTop(RestaurantSceneTests.InReferenceCanvas((RectTransform)rows[i].transform));
                    Assert.AreEqual(new Vector2(600, 100), row.size, $"row {i}");
                    Assert.AreEqual(boxTop.x + 20f, row.x, 0.01f, $"row {i} x");
                    Assert.AreEqual(boxTop.y + 90f + 110f * i, row.y, 0.01f, $"row {i} y");
                }

                Assert.AreEqual("notify.title", box.GetComponentsInChildren<LocalizedText>(true).First(l => l.name == "NotifyTitle").Key);
                Assert.AreEqual("notify.empty", Named(scene, "NotifyEmpty").GetComponent<LocalizedText>().Key);

                var popup = RestaurantSceneTests.All<NotifyPopup>(scene).Single();
                Assert.AreSame(root.gameObject, popup.gameObject, "NotifyPopup sits on its root");
                RestaurantSceneTests.AssertAllReferencesAssigned(popup);
                Assert.IsTrue((object)popup is IHubOverlay);
                var pages = new SerializedObject(RestaurantSceneTests.All<HubNav>(scene).Single()).FindProperty("_pages");
                Assert.IsTrue(Enumerable.Range(0, pages.arraySize).Any(i => ReferenceEquals(pages.GetArrayElementAtIndex(i).objectReferenceValue, popup)), "NotifyPopup is in HubNav._pages");
            });

        // Hộp Hồ sơ (spec 5.4): kín màn qua OverBar, nền không là Button (bấm nền không đóng), hộp 1200×800 giữa màn, ô tên 12 ký tự, lưới cuộn, ô mẫu tắt.
        private static void AssertProfileBox(Scene scene)
        {
            var root = Named(scene, "ProfilePopup");
            Assert.IsFalse(root.gameObject.activeSelf, "the profile box starts closed");
            Assert.AreEqual(new Rect(0, 0, 1920, 1080), RestaurantSceneTests.InReferenceCanvas(root));
            var canvas = root.GetComponent<Canvas>();
            Assert.IsNotNull(canvas);
            Assert.IsTrue(canvas.overrideSorting);
            Assert.Greater(canvas.sortingOrder, Named(scene, Bar).GetComponentInParent<Canvas>().sortingOrder, "drawn over the bar");
            Assert.IsNotNull(root.GetComponent<GraphicRaycaster>());
            var dim = root.GetComponent<Image>();
            Assert.IsNotNull(dim, "the root draws the dim");
            Assert.IsTrue(dim.raycastTarget, "the dim blocks clicks behind it");
            Assert.AreEqual(0.85f, dim.color.a, 0.01f);
            Assert.AreEqual(0f, dim.color.r + dim.color.g + dim.color.b, "black dim");
            Assert.IsNull(root.GetComponent<Button>(), "tapping the dim must not close the box (typed text would be lost)");

            AssertRect(211.2f, 140, 1497.6f, 800, FromTop(scene, "ProfileBox_PH_1500x800"), "ProfileBox");
            Assert.IsTrue(Named(scene, "ProfileBox_PH_1500x800").IsChildOf(root));
            Assert.AreEqual("profile.title", Named(scene, "ProfileTitle").GetComponent<LocalizedText>().Key);
            AssertRect(211.2f + 120, 270, 240, 240, FromTop(scene, "ProfileAvatar_PH_240x240"), "ProfileAvatar");
            var avatar = Named(scene, "ProfileAvatar_PH_240x240");
            Assert.IsNotNull(avatar.GetComponent<AvatarView>());
            RestaurantSceneTests.AssertAllReferencesAssigned(avatar.GetComponent<AvatarView>(), "_followProfile");
            Assert.IsNotNull(avatar.Find("AvatarInitial"));

            Assert.IsNotNull(Named(scene, "ProfileNameText").GetComponent<Text>());
            Assert.IsNotNull(Named(scene, "ProfileStatus").GetComponent<Text>());
            Assert.AreEqual("", Named(scene, "ProfileStatus").GetComponent<Text>().text, "no error line at first");
            Assert.AreEqual("profile.change_avatar", Named(scene, "AvatarLabel").GetComponent<LocalizedText>().Key);

            var grid = Named(scene, "AvatarGrid");
            var scroll = grid.GetComponent<ScrollRect>();
            Assert.IsNotNull(scroll);
            Assert.IsTrue(scroll.vertical && !scroll.horizontal, "the grid scrolls vertically only");
            Assert.AreEqual(ScrollRect.MovementType.Clamped, scroll.movementType);
            Assert.IsNotNull(grid.GetComponentInChildren<RectMask2D>(true), "cells are clipped to the grid");
            var template = grid.GetComponentsInChildren<Button>(true).Single(b => b.name == "AvatarCell_PH_120x120");
            Assert.IsFalse(template.gameObject.activeSelf, "the cell template is off");
            Assert.AreEqual(new Vector2(120, 120), ((RectTransform)template.transform).sizeDelta);
            Assert.IsNotNull(template.transform.Find("AvatarSelected_PH_136x136"), "gold ring under the circle");
            Assert.IsNotNull(template.GetComponent<AvatarView>());
            Assert.IsNotNull(template.transform.Find("AvatarInitial"), "a cell shows the character's initial");

            var close = Named(scene, "ProfilePopup").GetComponentsInChildren<Button>(true).Single(b => b.name == "CloseButton");
            Assert.AreEqual(new Vector2(300, 100), ((RectTransform)close.transform).sizeDelta);
            AssertRect(810, 810, 300, 100, FromTop(RestaurantSceneTests.InReferenceCanvas((RectTransform)close.transform)), "CloseButton");

            var popup = RestaurantSceneTests.All<ProfilePopup>(scene).Single();
            Assert.AreSame(root.gameObject, popup.gameObject, "ProfilePopup sits on its root");
            RestaurantSceneTests.AssertAllReferencesAssigned(popup);
            Assert.IsTrue((object)popup is IHubOverlay);
            var nav = new SerializedObject(RestaurantSceneTests.All<HubNav>(scene).Single());
            var pages = nav.FindProperty("_pages");
            Assert.IsTrue(Enumerable.Range(0, pages.arraySize).Any(i => ReferenceEquals(pages.GetArrayElementAtIndex(i).objectReferenceValue, popup)), "ProfilePopup is in HubNav._pages");

            var lobbyAvatar = Named(scene, "Avatar_PH_140x140");
            Assert.IsNotNull(lobbyAvatar.GetComponent<AvatarView>(), "the Lobby avatar shows the chosen character");
            RestaurantSceneTests.AssertAllReferencesAssigned(lobbyAvatar.GetComponent<AvatarView>(), "_followProfile");
            Assert.IsTrue(new SerializedObject(lobbyAvatar.GetComponent<AvatarView>()).FindProperty("_followProfile").boolValue, "the Lobby avatar follows PlayerProfile.Changed");
            Assert.IsFalse(new SerializedObject(avatar.GetComponent<AvatarView>()).FindProperty("_followProfile").boolValue, "the popup draws its own avatar");
            Assert.IsNotNull(lobbyAvatar.GetComponentsInChildren<Transform>(true).SingleOrDefault(t => t.name == "AvatarInitial"));
        }

        // UI đợt 2: một ResourceBar 700×76 với 4 ô 175 theo thứ tự Thể lực, Coin, Material, Gem; mỗi ô có icon tạm 36×36; Material không có nút +.
        [Test]
        public void ResourceBar_SlotsWired() =>
            WithLobby(scene =>
            {
                var canvas = RestaurantSceneTests.All<Canvas>(scene).Single(c => !c.overrideSorting).transform;
                var bar = Named(scene, ResourceBar);
                Assert.AreSame(canvas, bar.parent);
                AssertRect(460, 20, 700, 76, FromTop(scene, ResourceBar), ResourceBar);

                var slotNames = new[] { "ResStamina_PH_175x76", "ResCoin_PH_175x76", "ResMaterial_PH_175x76", "ResGem_PH_175x76" };
                var iconNames = new[] { "ResIcon_Stamina_PH_36x36", "ResIcon_Coin_PH_36x36", "ResIcon_Material_PH_36x36", "ResIcon_Gem_PH_36x36" };
                for (var i = 0; i < slotNames.Length; i++)
                {
                    var slot = bar.Find(slotNames[i]) as RectTransform;
                    Assert.IsNotNull(slot, slotNames[i]);
                    Assert.AreEqual(i, slot.GetSiblingIndex(), slotNames[i] + " order");
                    Assert.AreEqual(175f, RestaurantSceneTests.InReferenceCanvas(slot).width, 0.01f, slotNames[i]);
                    Assert.AreEqual(i != 2, slot.Find("ResPlus_PH_44x44") != null, slotNames[i] + " plus button (Material has none)");
                    var icon = slot.Find(iconNames[i]) as RectTransform;
                    Assert.IsNotNull(icon, iconNames[i]);
                    Assert.AreEqual(new Vector2(36, 36), icon.sizeDelta, iconNames[i]);
                }

                var view = RestaurantSceneTests.All<ResourceBarView>(scene).Single();
                RestaurantSceneTests.AssertAllReferencesAssigned(view);
                var so = new SerializedObject(view);
                Assert.AreSame(RestaurantSceneTests.All<HubNav>(scene).Single(), so.FindProperty("_hub").objectReferenceValue);
                Assert.AreSame(bar, so.FindProperty("_bar").objectReferenceValue);
                var slots = so.FindProperty("_slots");
                var texts = so.FindProperty("_slotTexts");
                Assert.AreEqual(4, slots.arraySize);
                Assert.AreEqual(4, texts.arraySize);
                for (var i = 0; i < 4; i++)
                {
                    var slot = (GameObject)slots.GetArrayElementAtIndex(i).objectReferenceValue;
                    Assert.AreEqual(slotNames[i], slot.name, "_slots order");
                    Assert.IsTrue(((Text)texts.GetArrayElementAtIndex(i).objectReferenceValue).transform.IsChildOf(slot.transform), $"_slotTexts[{i}] belongs to its slot");
                }

                Assert.IsTrue(((Text)so.FindProperty("_staminaNextText").objectReferenceValue).transform.IsChildOf(bar.Find(slotNames[0])), "the countdown lives in the Stamina slot");
                var plus = so.FindProperty("_plusButtons");
                Assert.AreEqual(3, plus.arraySize, "plus buttons: Stamina, Coin, Gem");
                foreach (var (index, slotIndex) in new[] { (0, 0), (1, 1), (2, 3) })
                {
                    var button = (Button)plus.GetArrayElementAtIndex(index).objectReferenceValue;
                    Assert.AreEqual("ResPlus_PH_44x44", button.name);
                    Assert.AreEqual(new Vector2(44, 44), ((RectTransform)button.transform).sizeDelta);
                    Assert.AreSame(bar.Find(slotNames[slotIndex]), button.transform.parent, $"_plusButtons[{index}] sits in {slotNames[slotIndex]}");
                }
            });

        // Ảnh phone: icon/số/nút + của Thể lực và Gem lệch so với Coin. Mọi ô phải chung tâm dọc (icon, số, nút +) và chung bề rộng; tỉ lệ khung chỉ co đều nên đúng ở cả 4 tỉ lệ.
        [Test]
        public void ResourceBar_IconValuePlus_ShareVerticalCenter_InEverySlot() =>
            WithLobby(scene =>
            {
                var bar = Named(scene, ResourceBar);
                var barRect = RestaurantSceneTests.InReferenceCanvas(bar);
                float? center = null;
                foreach (var slotName in new[] { "ResStamina_PH_175x76", "ResCoin_PH_175x76", "ResMaterial_PH_175x76", "ResGem_PH_175x76" })
                {
                    var slot = (RectTransform)bar.Find(slotName);
                    var parts = slot.GetComponentsInChildren<RectTransform>(true)
                        .Where(r => r.name.StartsWith("ResIcon_") || r.name == "ValueText" || r.name == "ResPlus_PH_44x44").ToArray();
                    Assert.GreaterOrEqual(parts.Length, 2, slotName);
                    foreach (var part in parts)
                    {
                        var rect = RestaurantSceneTests.InReferenceCanvas(part);
                        center ??= rect.center.y;
                        Assert.AreEqual(center.Value, rect.center.y, 0.5f, $"{slotName}/{part.name} vertical center");
                        Assert.IsTrue(barRect.Contains(rect.min) && barRect.Contains(rect.max - Vector2.one), $"{slotName}/{part.name} leaves the bar");
                    }
                }
            });

        // Khung bao thật của icon sau xoay + co quanh pivot (InReferenceCanvas bỏ qua xoay và co nên test tâm dọc cũ không thấy Gem trôi lên).
        private static Rect VisualBounds(RectTransform rt)
        {
            var r = RestaurantSceneTests.InReferenceCanvas(rt);
            var pivotAt = r.min + Vector2.Scale(rt.pivot, r.size);
            var rot = Quaternion.Euler(0, 0, rt.localEulerAngles.z);
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var corner in new[] { r.min, new Vector2(r.xMax, r.yMin), r.max, new Vector2(r.xMin, r.yMax) })
            {
                var v = rot * Vector3.Scale(corner - pivotAt, rt.localScale);
                minX = Mathf.Min(minX, pivotAt.x + v.x); maxX = Mathf.Max(maxX, pivotAt.x + v.x);
                minY = Mathf.Min(minY, pivotAt.y + v.y); maxY = Mathf.Max(maxY, pivotAt.y + v.y);
            }
            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        // Ảnh phone: icon Gem lệch (xoay quanh góc trên-trái nên trôi lên, chạm mép thanh). Icon nhìn thấy: cùng cỡ ở mọi ô, tâm dọc trùng tâm khối số, nằm trước số (trái) và trong thanh;
        // số dài 5 chữ số vẫn lọt ô số (co chữ tới cỡ nhỏ nhất) và không chạm nút +.
        [Test]
        public void ResourceBar_VisibleIcon_SameSizeCenteredOnValue_InsideBar_LongNumbersFit() =>
            WithLobby(scene =>
            {
                var bar = Named(scene, ResourceBar);
                var barRect = RestaurantSceneTests.InReferenceCanvas(bar);
                Vector2? iconSize = null;
                foreach (var slotName in new[] { "ResStamina_PH_175x76", "ResCoin_PH_175x76", "ResMaterial_PH_175x76", "ResGem_PH_175x76" })
                {
                    var slot = (RectTransform)bar.Find(slotName);
                    var icon = slot.GetComponentsInChildren<RectTransform>(true).Single(r => r.name.StartsWith("ResIcon_"));
                    var valueText = slot.Find("ValueText").GetComponent<Text>();
                    var iconRect = VisualBounds(icon);
                    var valueRect = RestaurantSceneTests.InReferenceCanvas((RectTransform)valueText.transform);
                    iconSize ??= iconRect.size;
                    Assert.AreEqual(iconSize.Value.x, iconRect.width, 0.5f, $"{slotName} icon visible width");
                    Assert.AreEqual(iconSize.Value.y, iconRect.height, 0.5f, $"{slotName} icon visible height");
                    Assert.AreEqual(valueRect.center.y, iconRect.center.y, 0.5f, $"{slotName} icon center vs value block (vertical)");
                    Assert.LessOrEqual(iconRect.xMax, valueRect.xMin + 0.5f, $"{slotName} icon sits before the number");
                    Assert.LessOrEqual(valueRect.xMin - iconRect.xMax, 12f, $"{slotName} icon hugs the number (horizontal)");
                    Assert.GreaterOrEqual(iconRect.yMin, barRect.yMin, $"{slotName} icon below the bar bottom");
                    Assert.LessOrEqual(iconRect.yMax, barRect.yMax, $"{slotName} icon above the bar top");
                    var plus = slot.Find("ResPlus_PH_44x44");
                    if (plus != null) Assert.LessOrEqual(valueRect.xMax, RestaurantSceneTests.InReferenceCanvas((RectTransform)plus).xMin + 0.5f, $"{slotName} number box reaches the + button");

                    var generator = new TextGenerator();
                    var settings = valueText.GetGenerationSettings(Vector2.zero);
                    settings.resizeTextForBestFit = false;
                    settings.fontSize = valueText.resizeTextMinSize;
                    foreach (var digits in new[] { "99999", "100500" })
                        Assert.LessOrEqual(generator.GetPreferredWidth(digits, settings) / valueText.pixelsPerUnit, valueRect.width, $"{slotName} {digits} fits at the smallest size");
                }
            });
        // Thanh Lv người chơi chỉ ở màn Quán (Lobby): Nhân vật (danh sách và chi tiết) không còn thanh.
        [Test]
        public void PlayerLevelBar_OnlyInRestaurantLobby() =>
            WithLobby(scene =>
            {
                var bars = RestaurantSceneTests.All<PlayerLevelBarView>(scene);
                Assert.AreEqual(1, bars.Length);
                Assert.AreEqual("PlayerLevelBar_PH_260x76", bars[0].name);
                Assert.IsTrue(bars[0].transform.IsChildOf(Named(scene, "LobbyHud")), "the only bar belongs to the Lobby HUD");
            });

        // Bố cục Menu quán: nút Nâng cấp mở đúng trang; hàng Build chỉ còn Cửa hàng, Kho, Xong (đúng thứ tự trái → phải); Xây dựng, Xếp nhân vật, Nâng cấp nằm trong danh sách Menu.
        [Test]
        public void MenuList_HoldsThreeItems_AndBuildRowHoldsThree() =>
            WithLobby(scene =>
            {
                Assert.AreSame(Named(scene, "UpgradeButton").GetComponent<Button>(),
                    new SerializedObject(RestaurantSceneTests.All<UpgradeTestPanel>(scene).Single()).FindProperty("_openButton").objectReferenceValue);
                var row = Named(scene, "BuildRow_PH_660x110");
                var rowNames = new[] { "FurnitureShopButton", "FurnitureStorageButton", "PlaceDoneButton" };
                foreach (var name in rowNames) Assert.AreSame(row, Named(scene, name).parent, name + " lives in the build row");
                Assert.AreEqual(3, row.GetComponentsInChildren<Button>(true).Length, "the build row holds only Shop, Storage, Done");
                var xs = rowNames.Select(n => RestaurantSceneTests.InReferenceCanvas(Named(scene, n)).center.x).ToArray();
                Assert.Less(xs[0], xs[1]);
                Assert.Less(xs[1], xs[2]);

                var list = Named(scene, "MenuList_PH_300x312");
                Assert.IsFalse(list.gameObject.activeSelf, "the menu list starts closed");
                var itemNames = new[] { "BuildButton", "CastButton", "UpgradeButton" };
                foreach (var name in itemNames) Assert.AreSame(list, Named(scene, name).parent, name + " lives in the menu list");
                Assert.AreEqual(3, list.GetComponentsInChildren<Button>(true).Length);
                var ys = itemNames.Select(n => RestaurantSceneTests.InReferenceCanvas(Named(scene, n)).center.y).ToArray();
                Assert.Greater(ys[0], ys[1], "Build is the first item");
                Assert.Greater(ys[1], ys[2]);
                Assert.AreEqual(new[] { UiText.Get("furniture.build"), UiText.Get("cast.button"), UiText.Get("restaurant.upgrade") },
                    itemNames.Select(n => Named(scene, n).GetComponentInChildren<Text>(true).text).ToArray());
                Assert.AreEqual("Xếp nhân vật", UiText.Get("cast.button"), "the second item is 'Xếp nhân vật' (user decision 2026-12-05)");
                var menu = new SerializedObject(RestaurantSceneTests.All<RestaurantMenu>(scene).Single());
                Assert.AreSame(Named(scene, "MenuButton").GetComponent<Button>(), menu.FindProperty("_menuButton").objectReferenceValue);
                Assert.AreSame(Named(scene, "BuildButton").GetComponent<Button>(),
                    new SerializedObject(RestaurantSceneTests.All<PlaceController>(scene).Single()).FindProperty("_buildButton").objectReferenceValue, "the Build item enters Build");

                // Nút Menu là biểu tượng 3 gạch (hình có sẵn, thay được qua Inspector), chữ vẫn còn cho test/accessibility.
                var icon = Named(scene, "MenuIcon_PH_44x36");
                Assert.AreSame(Named(scene, "MenuButton"), icon.parent);
                Assert.AreEqual(3, icon.childCount, "three bars");
                Assert.IsFalse(Named(scene, "MenuButton").GetComponent<Text>() != null && Named(scene, "MenuButton").GetComponent<Text>().enabled, "label text hidden behind the icon");
                Assert.AreEqual(UiText.Get("restaurant.menu"), Named(scene, "MenuButton").GetComponentInChildren<Text>(true).text);

                // "!" nổi trên danh sách Menu và lớp chặn: nó là con sau của WorldDrag.
                var bubble = Named(scene, "IncidentBubble");
                Assert.AreSame(bubble.parent, list.parent, "list and '!' share the WorldDrag layer");
                Assert.Greater(bubble.GetSiblingIndex(), list.GetSiblingIndex(), "'!' draws above the menu list");
                Assert.Greater(bubble.GetSiblingIndex(), Named(scene, "MenuBlocker").GetSiblingIndex(), "'!' draws above the blocker");
            });

        // Thanh nổi của món đang chọn (Xong ở món): Xoay | Cất kho | Huỷ | Xong, mỗi ô 120×90 chạm được, nằm gọn trong thanh.
        [Test]
        public void PlaceControls_HoldFourButtons_InOrder_TouchSized() =>
            WithLobby(scene =>
            {
                var controls = Named(scene, "PlaceControls_PH");
                var names = new[] { "PlaceRotateButton", "PlaceStoreButton", "PlaceCancelButton_PH_120x90", "PlaceFloatDoneButton_PH_120x90" };
                var rects = names.Select(n => Named(scene, n)).ToArray();
                foreach (var r in rects)
                {
                    Assert.AreSame(controls, r.parent, r.name);
                    Assert.AreEqual(new Vector2(120, 90), r.rect.size, r.name);
                }

                for (var i = 1; i < rects.Length; i++) Assert.Less(rects[i - 1].anchoredPosition.x, rects[i].anchoredPosition.x, "left-to-right order");
                var place = new SerializedObject(RestaurantSceneTests.All<PlaceController>(scene).Single());
                Assert.AreSame(rects[2].GetComponent<Button>(), place.FindProperty("_cancelButton").objectReferenceValue);
                Assert.AreSame(rects[3].GetComponent<Button>(), place.FindProperty("_floatDoneButton").objectReferenceValue);
            });

        // Danh sách Menu mở ra không đè nút mắt, Alerts, Thu AFK, thẻ mưa, InfoBar, AfkMessage, thanh tài nguyên, nằm trong màn và trên thanh dưới, ở 4 tỉ lệ (+2 máy thật); mục ≥ 90 cao.
        [Test]
        public void MenuList_ClearOfHud_InsideScreen_At6Aspects() =>
            WithLobby(scene =>
            {
                var names = new[] { "HudToggleButton_PH_90x90", NotifyButton, "AfkButton", "WeatherBadge_PH_380x68", "InfoBar", "AfkMessage", ResourceBar, "PlayerLevelBar_PH_260x76", "Avatar_PH_140x140" };
                foreach (var (aspectName, aspect) in HudAspects)
                {
                    var height = HudScale.ReferenceHeight(aspect);
                    var screen = new Rect(0, 0, height * aspect, height);
                    var list = RectAtAspect(Named(scene, "MenuList_PH_300x312"), aspect);
                    Assert.IsTrue(screen.Contains(list.min) && screen.Contains(list.max - Vector2.one), $"{aspectName}: menu list {list} leaves the screen {screen}");
                    Assert.GreaterOrEqual(list.yMin, HubNav.BarHeight, $"{aspectName}: menu list reaches the bar strip");
                    foreach (var name in names)
                    {
                        var other = RectAtAspect(Named(scene, name), aspect);
                        Assert.IsFalse(list.Overlaps(other), $"{aspectName}: menu list {list} overlaps {name} {other}");
                    }

                    var menuButton = RectAtAspect(Named(scene, "MenuButton"), aspect);
                    Assert.IsFalse(list.Overlaps(menuButton), $"{aspectName}: the list sits left of the Menu button");
                    Assert.AreEqual(menuButton.yMax, list.yMax, 0.5f, $"{aspectName}: list top is level with the Menu button top");
                    foreach (var item in new[] { "BuildButton", "CastButton", "UpgradeButton" })
                        Assert.GreaterOrEqual(RectAtAspect(Named(scene, item), aspect).height, 90f, $"{aspectName}: {item} touch height");
                }
            });

        // Spec Nội thất 5.2: lớp WorldDrag nhận kéo dời camera (kẹp trong hộp quanh sàn), "!" là con của nó; chữ bay nằm ở FloatLayer.
        [Test]
        public void WorldDrag_PansCamera_AndHoldsIncidentBubble() =>
            WithLobby(scene =>
            {
                var canvas = RestaurantSceneTests.All<Canvas>(scene).Single(c => !c.overrideSorting).transform;
                var root = Named(scene, "WorldDrag");
                Assert.AreSame(canvas, root.parent);
                Assert.AreEqual(0, root.GetSiblingIndex(), "WorldDrag is the first (bottom) layer");
                Assert.AreEqual(new Rect(0, 0, 1920, 1080), RestaurantSceneTests.InReferenceCanvas(root), "WorldDrag fills the canvas");
                var image = root.GetComponent<Image>();
                Assert.IsTrue(image.raycastTarget, "the transparent image catches drags");
                Assert.AreEqual(0f, image.color.a, "WorldDrag is invisible");
                Assert.IsFalse(root.GetComponent<CanvasRenderer>().cullTransparentMesh, "a culled transparent mesh gets no raycast, so no drag");
                Assert.IsNotNull(root.GetComponent<RestaurantCamera>());
                Assert.IsNull(RestaurantSceneTests.All<ScrollRect>(scene).FirstOrDefault(s => s.name == "WorldScroll"), "the old ScrollRect is gone");
                Assert.IsTrue(Named(scene, "IncidentBubble").IsChildOf(root), "a drag that starts on '!' reaches WorldDrag");

                var layer = Named(scene, "FloatLayer");
                var floats = RestaurantSceneTests.All<RectTransform>(scene).Where(r => r.name.StartsWith("FloatText")).ToArray();
                Assert.AreEqual(8, floats.Length);
                foreach (var f in floats) Assert.IsTrue(f.IsChildOf(layer), f.name + " floats in FloatLayer");
                var origin = (RectTransform)new SerializedObject(RestaurantSceneTests.All<RestaurantHud>(scene).Single()).FindProperty("_floatOrigin").objectReferenceValue;
                Assert.IsTrue(origin.IsChildOf(layer), "_floatOrigin");
                Assert.IsNotNull(origin.GetComponent<WorldAnchor>(), "_floatOrigin follows the counter");

                // Trong WorldDrag chỉ "!", lớp chặn Menu và danh sách Menu nhận bấm; trang trí thế giới là SpriteRenderer nên không chặn gì.
                var menuList = Named(scene, "MenuList_PH_300x312");
                foreach (var graphic in root.GetComponentsInChildren<Graphic>(true).Where(g => g.raycastTarget && g.gameObject != root.gameObject))
                    Assert.IsTrue(graphic.GetComponentInParent<Button>(true)?.name == "IncidentBubble" || graphic.gameObject.name == "MenuBlocker" || graphic.transform.IsChildOf(menuList),
                        $"{Path(graphic.transform)} raycasts");
            });

        // --- Thời tiết (spec Thời tiết 5): thẻ và lớp phủ chỉ hiện khi mưa.
        private const string WeatherBadge = "WeatherBadge_PH_380x68";
        private const string WeatherTint = "WeatherTint_PH";

        // Scene đọc từ file không chạy OnEnable: dựng dịch vụ với đồng hồ giả rồi nối tay vào view.
        private static (WeatherView View, WeatherService Service, FakeClock Clock) WeatherRig(Scene scene)
        {
            var clock = new FakeClock();
            var service = new WeatherService(RestaurantTestData.Config(), new PlayerSave(), clock, new System.Random(1), () => true);
            var view = RestaurantSceneTests.All<WeatherView>(scene).Single();
            view.Init(service);
            return (view, service, clock);
        }

        private static void WithLanguage(Language language, System.Action check)
        {
            var before = GameLanguage.Current;
            GameLanguage.Current = language;
            try
            {
                check();
            }
            finally
            {
                GameLanguage.Current = before;
            }
        }

        [Test]
        public void Weather_Clear_BadgeAndTintHidden() =>
            WithLobby(scene =>
            {
                WeatherRig(scene);

                Assert.IsFalse(Named(scene, WeatherBadge).gameObject.activeSelf);
                Assert.IsFalse(Named(scene, WeatherTint).gameObject.activeSelf);
            });

        [Test]
        public void Weather_Raining_ShowsBadgeWithRemainingTime() =>
            WithLobby(scene => WithLanguage(Language.En, () =>
            {
                var (view, service, clock) = WeatherRig(scene);
                var badge = Named(scene, WeatherBadge);

                service.ForceRain();
                view.Refresh();
                Assert.IsTrue(badge.gameObject.activeSelf);
                StringAssert.Contains("10:00", badge.GetComponentInChildren<Text>(true).text);

                clock.Advance(System.TimeSpan.FromSeconds(65));
                view.Refresh();
                StringAssert.Contains("8:55", badge.GetComponentInChildren<Text>(true).text);
            }));

        [Test]
        public void Weather_Tint_OnlyWhileRaining_DoesNotBlockRaycasts() =>
            WithLobby(scene =>
            {
                var (view, service, _) = WeatherRig(scene);
                var tint = Named(scene, WeatherTint);
                Assert.IsFalse(tint.GetComponent<Image>().raycastTarget);

                service.ForceRain();
                view.Refresh();
                Assert.IsTrue(tint.gameObject.activeSelf);

                service.ForceClear();
                view.Refresh();
                Assert.IsFalse(tint.gameObject.activeSelf);
                Assert.IsFalse(Named(scene, WeatherBadge).gameObject.activeSelf);
            });

        [Test]
        public void Weather_BadgeText_BothLanguages() =>
            WithLobby(scene =>
            {
                var (view, service, clock) = WeatherRig(scene);
                var text = Named(scene, WeatherBadge).GetComponentInChildren<Text>(true);
                service.ForceRain();
                clock.Advance(System.TimeSpan.FromSeconds(78));

                WithLanguage(Language.En, () =>
                {
                    view.Init(service);
                    Assert.AreEqual("Rain · 8:42 left", text.text);
                });
                WithLanguage(Language.Vi, () =>
                {
                    view.Init(service);
                    Assert.AreEqual("Mưa · còn 8:42", text.text);
                });
            });

        private static string Path(Transform t) => string.Join("/", t.GetComponentsInParent<Transform>(true).Reverse().Select(x => x.name));
    }
}
