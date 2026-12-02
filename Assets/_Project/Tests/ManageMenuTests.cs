using System.Linq;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BunDauPeo.Tests.LobbySceneTests;

namespace BunDauPeo.Tests
{
    // Nút Quản lý + menu nổi (spec Nội thất mục 6). Phần bố cục đọc từ Restaurant.unity (L-002); phần hành vi dựng bằng tay (L-029).
    public class ManageMenuTests
    {
        private static readonly string[] MenuButtons = { "StaffButton", "UpgradeButton", "FurnitureShopButton", "FurnitureStorageButton", "BuildButton" };

        [Test]
        public void Menu_HasStaffUpgradeShopStorageButtons_NamesKept() =>
            WithLobby(scene =>
            {
                var menu = Named(scene, "ManageMenu_PH_430x290");
                Assert.IsFalse(menu.gameObject.activeSelf, "the menu starts closed");
                var buttons = menu.GetComponentsInChildren<Button>(true).Select(b => b.name).OrderBy(n => n).ToArray();
                CollectionAssert.AreEqual(MenuButtons.OrderBy(n => n).ToArray(), buttons);
                foreach (var name in MenuButtons) Assert.IsNotNull(Named(scene, name).GetComponent<Button>(), name);

                var view = RestaurantSceneTests.All<ManageMenu>(scene).Single();
                RestaurantSceneTests.AssertAllReferencesAssigned(view);
                Assert.AreSame(Named(scene, "ManageButton_PH_130x130").gameObject, view.gameObject, "ManageMenu lives on the manage button");
                var items = new SerializedObject(view).FindProperty("_items");
                Assert.AreEqual(MenuButtons.Length, items.arraySize);
            });

        [Test]
        public void MenuButtons_OpenTheirPages_AndPagesAreRegisteredInHub() =>
            WithLobby(scene =>
            {
                // Mỗi nút trong menu là nút mở của đúng trang; trang nằm trong HubNav._pages để đóng khi chuyển ô.
                var pages = new SerializedObject(RestaurantSceneTests.All<HubNav>(scene).Single()).FindProperty("_pages");
                var registered = Enumerable.Range(0, pages.arraySize).Select(i => pages.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
                Assert.AreSame(Named(scene, "StaffButton").GetComponent<Button>(),
                    new SerializedObject(RestaurantSceneTests.All<StaffPanel>(scene).Single()).FindProperty("_openButton").objectReferenceValue);
                Assert.AreSame(Named(scene, "UpgradeButton").GetComponent<Button>(),
                    new SerializedObject(RestaurantSceneTests.All<UpgradeTestPanel>(scene).Single()).FindProperty("_openButton").objectReferenceValue);

                var shop = RestaurantSceneTests.All<FurnitureShopPanel>(scene).Single();
                var storage = RestaurantSceneTests.All<FurnitureStoragePanel>(scene).Single();
                Assert.AreSame(Named(scene, "FurnitureShopButton").GetComponent<Button>(), new SerializedObject(shop).FindProperty("_openButton").objectReferenceValue);
                Assert.AreSame(Named(scene, "FurnitureStorageButton").GetComponent<Button>(), new SerializedObject(storage).FindProperty("_openButton").objectReferenceValue);
                CollectionAssert.Contains(registered, shop);
                CollectionAssert.Contains(registered, storage);
                Assert.IsFalse(Named(scene, "FurnitureShopRoot").gameObject.activeSelf);
                Assert.IsFalse(Named(scene, "FurnitureStorageRoot").gameObject.activeSelf);
            });

        [Test]
        public void RightColumn_HasOnlyManageAndAfk() =>
            WithLobby(scene =>
            {
                var bar = Named(scene, "RestaurantBar_PH_180x320");
                var direct = Enumerable.Range(0, bar.childCount).Select(bar.GetChild).Where(c => c.GetComponent<Button>() != null).Select(c => c.name).ToArray();
                CollectionAssert.AreEquivalent(new[] { "ManageButton_PH_130x130", "AfkButton" }, direct);
                Assert.IsNull(bar.Find("StaffButton"));
                Assert.IsNull(bar.Find("UpgradeButton"));
            });

        // Mọi nút của hộp và menu (kể cả đang tắt, L-025) nằm trên vạch 120 px của thanh dưới; tung độ không đổi theo tỉ lệ vì canvas khớp theo chiều cao.
        [Test]
        public void Buttons_DoNotCrossBottomBarLine_AllRatios() =>
            WithLobby(scene =>
            {
                var canvas = RestaurantSceneTests.All<CanvasScaler>(scene).Single();
                Assert.AreEqual(1f, canvas.matchWidthOrHeight, "layout is fixed to the canvas height");
                var bar = Named(scene, "RestaurantBar_PH_180x320");
                var menu = Named(scene, "ManageMenu_PH_430x290");
                foreach (var button in bar.GetComponentsInChildren<Button>(true).Concat(menu.GetComponentsInChildren<Button>(true)))
                {
                    var rect = RestaurantSceneTests.InReferenceCanvas((RectTransform)button.transform);
                    Assert.GreaterOrEqual(rect.yMin, 120f, $"{button.name} {rect} crosses the bottom bar line");
                }

                foreach (var name in new[] { "FurnitureShopRoot", "FurnitureStorageRoot" })
                {
                    var root = Named(scene, name);
                    foreach (var button in root.GetComponentsInChildren<Button>(true))
                        Assert.GreaterOrEqual(RestaurantSceneTests.InReferenceCanvas((RectTransform)button.transform).yMin, 120f, $"{name}/{button.name} crosses the bottom bar line");
                }
            });

        [Test]
        public void ManageMenu_ClearOfRoundHubButtons_AndInsideCanvas() =>
            WithLobby(scene =>
            {
                var menu = RestaurantSceneTests.InReferenceCanvas(Named(scene, "ManageMenu_PH_430x290"));
                Assert.IsTrue(new Rect(0, 0, 1920, 1080).Contains(menu.min) && new Rect(0, 0, 1920, 1080).Contains(menu.max));
                foreach (var name in new[] { "HubRoundBtnShop_PH_110x110", "HubRoundBtnMail_PH_110x110", "HubRoundBtnMissions_PH_110x110" })
                    Assert.IsFalse(menu.Overlaps(RestaurantSceneTests.InReferenceCanvas(Named(scene, name))), $"menu {menu} covers {name}");

                // Menu mở bên trái hộp, không đè nút bật/tắt hay hộp.
                Assert.LessOrEqual(menu.xMax, RestaurantSceneTests.InReferenceCanvas(Named(scene, "RestaurantBar_PH_180x320")).xMin);
            });

        [Test]
        public void Dismiss_IsBelowBarAndToggle_AndStartsClosed() =>
            WithLobby(scene =>
            {
                var dismiss = Named(scene, "ManageMenuDismiss");
                Assert.IsFalse(dismiss.gameObject.activeSelf);
                Assert.AreEqual(new Rect(0, 0, 1920, 1080), RestaurantSceneTests.InReferenceCanvas(dismiss), "covers the whole screen");
                Assert.Less(dismiss.GetSiblingIndex(), Named(scene, "RestaurantBarToggle_PH_60x160").GetSiblingIndex(), "toggle stays clickable");
                Assert.Less(dismiss.GetSiblingIndex(), Named(scene, "RestaurantBar_PH_180x320").GetSiblingIndex(), "the bar and its menu stay clickable");
                Assert.IsTrue(dismiss.GetComponent<Image>().raycastTarget);
            });

        // ---- hành vi (dựng bằng tay) ----

        private sealed class Rig
        {
            public readonly FurnitureUiRig Ui = new();
            public GameObject Bar;
            public GameObject Menu;
            public GameObject Dismiss;
            public Button Manage;
            public Button[] Items;
            public ManageMenu View;

            public Rig()
            {
                Bar = Ui.Child("Bar");
                Manage = Ui.NewButton("Manage", Bar);
                Menu = Ui.Child("Menu", Bar, active: false);
                Dismiss = Ui.Child("Dismiss");
                Dismiss.AddComponent<ClickCatcher>();
                Dismiss.SetActive(false);
                Items = new[] { Ui.NewButton("Staff", Menu), Ui.NewButton("Shop", Menu) };
                View = Manage.gameObject.AddComponent<ManageMenu>();
                var so = new SerializedObject(View);
                so.FindProperty("_manageButton").objectReferenceValue = Manage;
                so.FindProperty("_menu").objectReferenceValue = Menu;
                so.FindProperty("_dismiss").objectReferenceValue = Dismiss.GetComponent<ClickCatcher>();
                so.FindProperty("_items").arraySize = Items.Length;
                for (var i = 0; i < Items.Length; i++) so.FindProperty("_items").GetArrayElementAtIndex(i).objectReferenceValue = Items[i];
                so.ApplyModifiedPropertiesWithoutUndo();
                FurnitureUiRig.Call(View, "OnEnable");
            }
        }

        [Test]
        public void ManageButton_TogglesMenu_AndOutsideClickCloses()
        {
            var rig = new Rig();
            try
            {
                Assert.IsFalse(rig.View.IsOpen);
                rig.Manage.onClick.Invoke();
                Assert.IsTrue(rig.Menu.activeSelf);
                Assert.IsTrue(rig.Dismiss.activeSelf, "the click catcher is live while open");

                rig.Manage.onClick.Invoke();
                Assert.IsFalse(rig.Menu.activeSelf, "pressing again closes");
                Assert.IsFalse(rig.Dismiss.activeSelf);

                rig.Manage.onClick.Invoke();
                rig.Dismiss.GetComponent<ClickCatcher>().OnPointerClick(null);
                Assert.IsFalse(rig.Menu.activeSelf, "clicking outside closes");
            }
            finally
            {
                rig.Ui.Dispose();
            }
        }

        [Test]
        public void ChoosingAnItem_ClosesMenu()
        {
            var rig = new Rig();
            try
            {
                foreach (var item in rig.Items)
                {
                    rig.Manage.onClick.Invoke();
                    Assert.IsTrue(rig.Menu.activeSelf);
                    item.onClick.Invoke();
                    Assert.IsFalse(rig.Menu.activeSelf, item.name + " closes the menu");
                }
            }
            finally
            {
                rig.Ui.Dispose();
            }
        }

        // Hộp quán đóng (hoặc chế độ đặt ẩn hộp) thì ManageButton bị tắt và menu đóng theo; mở hộp lại thấy menu đóng.
        [Test]
        public void ManageMenu_ClosedWhenRestaurantBarCloses()
        {
            var rig = new Rig();
            try
            {
                rig.Manage.onClick.Invoke();
                Assert.IsTrue(rig.Menu.activeSelf);

                FurnitureUiRig.Call(rig.View, "OnDisable");

                Assert.IsFalse(rig.Menu.activeSelf);
                Assert.IsFalse(rig.Dismiss.activeSelf);
                FurnitureUiRig.Call(rig.View, "OnEnable");
                Assert.IsFalse(rig.View.IsOpen, "reopening the bar shows a closed menu");
            }
            finally
            {
                rig.Ui.Dispose();
            }
        }
    }
}
