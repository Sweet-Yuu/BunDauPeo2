using System.Linq;
using BunDauPeo.EditorTools;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static BunDauPeo.Tests.LobbySceneTests;

namespace BunDauPeo.Tests
{
    // Trang của quán (Nhân viên, Chọn người cho ô, Nâng cấp, Chất lượng) kín màn dưới thanh, và các hộp vẽ trên thanh (spec UI hub 5.1, 5.5);
    // `FullScreenPage` dùng chung với PanelPagesTests (trang của Bản đồ và Gacha).
    // Đọc lại từ file Restaurant.unity (L-002).
    public class LobbyPagesTests
    {
        // Trang kín màn: root phủ 1920×1080, nền đặc chặn bấm, vẽ dưới thanh; nút Quay lại ở góc trên-trái nhãn hub.back;
        // mọi nút (kể cả nút đang tắt, L-025) nằm trên vạch; view của trang nằm trong HubNav._pages.
        internal static void FullScreenPage(Scene scene, string rootName, string backPath, System.Type viewType)
        {
            var root = Named(scene, rootName);
            Assert.AreEqual(new Rect(0, 0, 1920, 1080), RestaurantSceneTests.InReferenceCanvas(root), $"{rootName} is full screen");
            var image = root.GetComponent<Image>();
            Assert.IsTrue(image.raycastTarget, $"{rootName} must block clicks behind it");
            Assert.GreaterOrEqual(image.color.a, 0.99f, $"{rootName} must be an opaque page, not a dim");
            Assert.IsFalse(root.GetComponentsInParent<Canvas>(true).Any(c => c.overrideSorting), $"{rootName} must draw under the bar");

            var canvas = root.GetComponentInParent<Canvas>(true).transform;
            var top = root;
            while (top.parent != canvas) top = (RectTransform)top.parent;
            Assert.Less(top.GetSiblingIndex(), Named(scene, Bar).GetSiblingIndex(), $"{rootName} draws under the bar");

            var back = root.Find(backPath) as RectTransform;
            Assert.IsNotNull(back, $"{rootName}/{backPath}");
            Assert.IsNotNull(back.GetComponent<Button>(), $"{backPath} is a button");
            var rect = RestaurantSceneTests.InReferenceCanvas(back);
            Assert.LessOrEqual(rect.xMin, 60f, $"{backPath} {rect} is not at the left");
            Assert.GreaterOrEqual(rect.yMax, 1020f, $"{backPath} {rect} is not at the top");
            Assert.AreEqual("hub.back", back.GetComponentInChildren<LocalizedText>(true).Key, $"{backPath} label");

            foreach (var button in root.GetComponentsInChildren<Button>(true))
            {
                var buttonRect = RestaurantSceneTests.InReferenceCanvas((RectTransform)button.transform);
                Assert.GreaterOrEqual(buttonRect.yMin, HubNav.BarHeight, $"{button.name} {buttonRect} reaches the bar strip");
            }

            var pages = new SerializedObject(RestaurantSceneTests.All<HubNav>(scene).Single()).FindProperty("_pages");
            var registered = Enumerable.Range(0, pages.arraySize).Select(i => pages.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
            Assert.IsTrue(registered.Any(p => p != null && p.GetType() == viewType), $"HubNav._pages lacks {viewType.Name}");
        }

        [Test]
        public void UpgradePage_FullScreen_BackTopLeft() =>
            WithLobby(scene => FullScreenPage(scene, "UpgradePanelRoot", "Box/CloseButton", typeof(UpgradeTestPanel)));

        // Popup Xếp nhân vật (CastPanelRoot): hộp 1200×760 giữa màn, thẻ mẫu 130×150 có dấu chọn, hai nút Cancel/Done; mở từ thanh Xây dựng.
        [Test]
        public void CastPopup_BoxCardAndButtons() =>
            WithLobby(scene =>
            {
                var box = Named(scene, "CastBox_PH_1200x760");
                Assert.AreSame(Named(scene, "CastPanelRoot"), box.parent);
                Assert.AreEqual(new Vector2(1200, 760), RestaurantSceneTests.InReferenceCanvas(box).size);
                var card = Named(scene, "CastCard_PH_130x150");
                Assert.IsFalse(card.gameObject.activeSelf, "the card template starts off");
                Assert.IsNotNull(card.Find("CastTick_PH_36x36"));
                foreach (var name in new[] { "CastCancelButton", "CastDoneButton" })
                    Assert.IsNotNull(box.Find(name)?.GetComponent<Button>(), name);
                var open = Named(scene, "CastButton");
                Assert.AreSame(Named(scene, "BuildRow_PH_1100x110"), open.parent, "opened from the build bar");
                Assert.AreSame(open.GetComponent<Button>(),
                    new SerializedObject(RestaurantSceneTests.All<CastPanel>(scene).Single()).FindProperty("_openButton").objectReferenceValue);
                Assert.IsFalse(Named(scene, "CastPanelRoot").gameObject.activeSelf, "popup starts closed");
            });

        [Test]
        public void UpgradePage_CardsWithBuyButton() =>
            WithLobby(scene =>
            {
                var panel = new SerializedObject(RestaurantSceneTests.All<UpgradeTestPanel>(scene).Single());
                var template = (UpgradeCardView)panel.FindProperty("_cardTemplate").objectReferenceValue;
                Assert.IsNotNull(template, "_cardTemplate");
                Assert.AreEqual("UpgradeCard", template.name);
                Assert.IsNull(template.GetComponent<Button>(), "the card itself is not a Button");
                var card = new SerializedObject(template);
                foreach (var field in new[] { "_nameText", "_levelText", "_costText" })
                {
                    var text = (Text)card.FindProperty(field).objectReferenceValue;
                    Assert.IsNotNull(text, field);
                    Assert.IsTrue(text.transform.IsChildOf(template.transform), field);
                }

                var buy = (Button)card.FindProperty("_buyButton").objectReferenceValue;
                Assert.IsNotNull(buy, "_buyButton");
                Assert.AreEqual("BuyButton_PH_210x80", buy.name);
                Assert.IsTrue(buy.transform.IsChildOf(template.transform));
                Assert.AreEqual(new Vector2(210, 80), RestaurantSceneTests.InReferenceCanvas((RectTransform)buy.transform).size);
                Assert.AreEqual("restaurant.buy", buy.GetComponentInChildren<LocalizedText>(true).Key);

                var slots = panel.FindProperty("_cardSlots");
                Assert.AreEqual(6, slots.arraySize, "3 × 2 card slots");
                for (var i = 0; i < 6; i++)
                {
                    var slot = (RectTransform)slots.GetArrayElementAtIndex(i).objectReferenceValue;
                    Assert.IsNotNull(slot, $"_cardSlots[{i}]");
                    var rect = FromTop(RestaurantSceneTests.InReferenceCanvas(slot));
                    AssertRect(new[] { 120f, 690f, 1260f }[i % 3], new[] { 150f, 550f }[i / 3], 540f, 360f, rect, $"card slot {i}");
                    Assert.GreaterOrEqual(1080f - rect.yMax, HubNav.BarHeight, $"card slot {i} reaches the bar strip");
                }

                var title = In<LocalizedText>(scene, "UpgradePanelRoot").Single(t => t.name == "TitleText");
                Assert.AreEqual("restaurant.upgrade_title", title.Key);
            });

        [Test]
        public void QualityPage_FullScreen_BackTopLeft() =>
            WithLobby(scene => FullScreenPage(scene, "QualityPopupRoot", "QualityPopupBox/CloseButton", typeof(QualityPopup)));

        // Hộp xác nhận và phần thưởng: nền mờ phủ kín màn và vẽ trên thanh (Canvas con overrideSorting), hộp giữ cỡ cũ.
        [Test]
        public void Boxes_DimFullScreen_DrawnOverBar() =>
            WithLobby(scene =>
            {
                var barOrder = Named(scene, Bar).GetComponentInParent<Canvas>().sortingOrder;
                foreach (var (rootName, boxName, size) in new[]
                         {
                             ("AfkPopupRoot", "AfkPopupBox", RestaurantSceneBuilder.AfkPopupSize),
                             ("ResetConfirmRoot", "ResetConfirm_PH_800x420", NavBarBuilder.ResetConfirmSize),
                             ("SmallConfirmRoot", "SmallConfirmBox", StageSelectSceneBuilder.ConfirmSize),
                             ("HistoryPopup", "GachaHistoryBox_PH_1200x800", GachaSceneBuilder.HistoryBoxSize),
                             ("NotifyPopup", "NotifyBox_PH_640x880", new Vector2(640, 880)),
                         })
                {
                    var root = Named(scene, rootName);
                    Assert.AreEqual(new Rect(0, 0, 1920, 1080), RestaurantSceneTests.InReferenceCanvas(root), $"{rootName} dim covers the screen");
                    // Hộp Thông báo để nền mờ ở con NotifyDim (là nút đóng hộp); các hộp khác để ngay trên root.
                    var dim = root.GetComponent<Image>() ?? root.Find("NotifyDim").GetComponent<Image>();
                    Assert.IsTrue(dim.raycastTarget, $"{rootName} dim must block the bar");
                    Assert.Less(dim.color.a, 0.99f, $"{rootName} is a dim, not an opaque page");

                    var canvas = root.GetComponent<Canvas>();
                    Assert.IsNotNull(canvas, $"{rootName} needs its own Canvas to draw over the bar");
                    Assert.IsTrue(canvas.overrideSorting, rootName);
                    Assert.Greater(canvas.sortingOrder, barOrder, $"{rootName} draws under the bar");
                    Assert.IsNotNull(root.GetComponent<GraphicRaycaster>(), $"{rootName} needs a GraphicRaycaster");

                    var box = (RectTransform)root.Find(boxName);
                    Assert.IsNotNull(box, $"{rootName}/{boxName}");
                    Assert.AreEqual(size, RestaurantSceneTests.InReferenceCanvas(box).size, $"{boxName} keeps its old size");
                }
            });
    }
}
