using System;
using System.IO;
using System.Linq;
using BunDauPeo.EditorTools;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    public class RestaurantSceneTests
    {
        // Mở scene từ đĩa (L-002) và chỉ đóng nếu test là bên mở nó.
        internal static void WithScene(string path, Action<Scene> check)
        {
            var wasOpen = SceneManager.GetSceneByPath(path).isLoaded;
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                check(scene);
            }
            finally
            {
                if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
            }
        }

        internal static T[] All<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();

        // Mọi tham chiếu [SerializeField] của component phải có giá trị; mảng không rỗng và không phần tử null.
        // optionalFields: field được phép để trống (ví dụ _hpText của phe ta).
        internal static void AssertAllReferencesAssigned(Component component, params string[] optionalFields)
        {
            var so = new SerializedObject(component);
            var property = so.GetIterator();
            var checkedAny = false;
            for (var enter = true; property.NextVisible(enter); enter = false)
            {
                if (property.propertyPath == "m_Script" || System.Array.IndexOf(optionalFields, property.propertyPath) >= 0) continue;
                checkedAny = true;
                if (property.isArray)
                {
                    Assert.Greater(property.arraySize, 0, $"{component.GetType().Name}.{property.propertyPath} is empty");
                    for (var i = 0; i < property.arraySize; i++)
                        Assert.IsNotNull(property.GetArrayElementAtIndex(i).objectReferenceValue, $"{component.GetType().Name}.{property.propertyPath}[{i}]");
                }
                else
                {
                    Assert.AreEqual(SerializedPropertyType.ObjectReference, property.propertyType, property.propertyPath);
                    Assert.IsNotNull(property.objectReferenceValue, $"{component.GetType().Name}.{property.propertyPath}");
                }
            }

            Assert.IsTrue(checkedAny, component.GetType().Name);
        }

        [Test]
        public void RestaurantScene_HasCameraAndEventSystemWithInputSystemModule() =>
            WithScene(ProjectSetup.RestaurantScenePath, scene =>
            {
                Assert.AreEqual(1, All<Camera>(scene).Length);
                Assert.AreEqual(1, All<EventSystem>(scene).Length);
                Assert.AreEqual(1, All<InputSystemUIInputModule>(scene).Length);
                Assert.AreEqual(0, All<StandaloneInputModule>(scene).Length);
            });

        [Test]
        public void RestaurantScene_ViewAndHudAreWired_AndUseOnlyImageAndText() =>
            WithScene(ProjectSetup.RestaurantScenePath, scene =>
            {
                Assert.AreEqual(1, All<Canvas>(scene).Count(c => !c.overrideSorting), "one main canvas; boxes drawn over the bar own a child Canvas");
                AssertAllReferencesAssigned(All<RestaurantView>(scene).Single());
                AssertAllReferencesAssigned(All<RestaurantHud>(scene).Single());
                Assert.AreEqual(0, All<RawImage>(scene).Length);
            });

        [Test]
        public void RestaurantScene_CastPanelWired() =>
            WithScene(ProjectSetup.RestaurantScenePath, scene => AssertAllReferencesAssigned(All<CastPanel>(scene).Single()));

        [Test]
        public void RestaurantScene_UpgradePanelWired() =>
            WithScene(ProjectSetup.RestaurantScenePath, scene => AssertAllReferencesAssigned(All<UpgradeTestPanel>(scene).Single()));

        [Test]
        public void RestaurantScene_FurniturePanelsAndPlaceControllerWired() =>
            WithScene(ProjectSetup.RestaurantScenePath, scene =>
            {
                var shop = All<FurnitureShopPanel>(scene).Single();
                var storage = All<FurnitureStoragePanel>(scene).Single();
                var place = All<PlaceController>(scene).Single();
                AssertAllReferencesAssigned(shop, "_cards", "_emptyNotice");
                AssertAllReferencesAssigned(storage, "_cards");
                AssertAllReferencesAssigned(place);
                // Thẻ là class lồng nên đọc từng trường: Cửa hàng có Cost + Secondary, Kho không cần.
                foreach (var (panel, isShop) in new[] { ((Component)shop, true), (storage, false) })
                {
                    var cards = new SerializedObject(panel).FindProperty("_cards");
                    Assert.AreEqual(4, cards.arraySize, panel.GetType().Name);
                    for (var i = 0; i < cards.arraySize; i++)
                    {
                        var card = cards.GetArrayElementAtIndex(i);
                        foreach (var field in new[] { "Root", "Icon", "Name", "Info", "Primary" })
                            Assert.IsNotNull(card.FindPropertyRelative(field).objectReferenceValue, $"{panel.GetType().Name}.card{i}.{field}");
                        if (!isShop) continue;
                        Assert.IsNotNull(card.FindPropertyRelative("Cost").objectReferenceValue, $"shop card{i}.Cost");
                        Assert.IsNotNull(card.FindPropertyRelative("Secondary").objectReferenceValue, $"shop card{i}.Secondary");
                    }
                }

                Assert.IsNull(new SerializedObject(shop).FindProperty("_emptyNotice").objectReferenceValue, "the Shop lists every item: no empty notice");
                var notice = (GameObject)new SerializedObject(storage).FindProperty("_emptyNotice").objectReferenceValue;
                Assert.AreEqual(UiText.Get("furniture.storage_empty"), notice.GetComponent<Text>().text, "storage empty notice text");
                Assert.IsTrue(notice.transform.IsChildOf(Named(scene, "FurnitureStorageRoot")), "the notice sits inside the Storage box");
                Assert.AreSame(place, new SerializedObject(shop).FindProperty("_place").objectReferenceValue);
                Assert.AreSame(place, new SerializedObject(storage).FindProperty("_place").objectReferenceValue);

                // PlaceController nằm trong LobbyHud: hub tắt LobbyHud thì chế độ đặt tự thoát (OnDisable).
                Assert.IsTrue(place.transform.IsChildOf(Named(scene, "LobbyHud")), "PlaceController lives in LobbyHud");
                // Hàng nút dưới màn và lưới ô: PlaceController bật khi xây dựng, tắt khi thoát.
                var placeSo = new SerializedObject(place);
                Assert.AreSame(Named(scene, "BuildRow_PH_660x110").gameObject, placeSo.FindProperty("_buildRow").objectReferenceValue);
                var gridLayer = All<Transform>(scene).Single(t => t.name.StartsWith("BuildGrid_PH_"));
                Assert.AreSame(gridLayer.gameObject, placeSo.FindProperty("_grid").objectReferenceValue);
                Assert.IsFalse(Named(scene, "BuildRow_PH_660x110").gameObject.activeSelf, "the build row starts hidden");
                Assert.IsFalse(gridLayer.gameObject.activeSelf, "the grid starts hidden");

                // Hai hộp đóng lúc mở scene, là hộp giữa 1200×800 và chặn bấm phía sau.
                foreach (var (rootName, boxSize) in new[] { ("FurnitureShopRoot", new Vector2(1200, 800)), ("FurnitureStorageRoot", new Vector2(1200, 800)) })
                {
                    var root = Named(scene, rootName);
                    Assert.IsFalse(root.gameObject.activeSelf, $"{rootName} starts closed");
                    Assert.IsTrue(root.GetComponent<Image>().raycastTarget, $"{rootName} must block clicks behind it");
                    Assert.AreEqual(boxSize, InReferenceCanvas(Named(scene, rootName).Find("Box") as RectTransform).size, $"{rootName} box");
                }
            });

        // Độ sáng tương đối đơn giản (đủ để so chữ với nền, không cần đúng chuẩn WCAG).
        private static float Luma(Color c) => 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;

        [Test]
        public void RestaurantScene_PopupsWired() =>
            WithScene(ProjectSetup.RestaurantScenePath, scene =>
            {
                var afk = All<AfkPopup>(scene).Single();
                var quality = All<QualityPopup>(scene).Single();
                AssertAllReferencesAssigned(afk);
                AssertAllReferencesAssigned(quality, "_rows");
                Assert.AreEqual(BunDauPeo.Restaurant.QualityScore.CategoryCount, new SerializedObject(quality).FindProperty("_rows").arraySize, "nine rows");

                // Mở scene là đóng: popup chỉ hiện khi view gọi Show hoặc người chơi bấm thẻ sao.
                foreach (var popup in new Component[] { afk, quality })
                {
                    var root = (GameObject)new SerializedObject(popup).FindProperty("_root").objectReferenceValue;
                    Assert.IsFalse(root.activeSelf, $"{popup.GetType().Name} starts open");
                    Assert.IsTrue(root.GetComponent<Image>().raycastTarget, $"{popup.GetType().Name} must block clicks behind it");
                }

                // Thẻ sao ở HUD là nút mở QualityPopup.
                var opener = (Button)new SerializedObject(quality).FindProperty("_openButton").objectReferenceValue;
                Assert.AreEqual("InfoBar", opener.name);
                Assert.IsTrue(opener.targetGraphic.raycastTarget, "the star card must be clickable");

                // Popup sáng như màn quán: nền hộp sáng, mọi chữ không nằm trên nút phải tối hơn nền ít nhất 0,45 độ sáng; hộp nằm trong Canvas.
                var canvas = new Rect(0, 0, 1920, 1080);
                foreach (var boxName in new[] { "AfkPopupBox", "QualityPopupBox" })
                {
                    var box = Named(scene, boxName);
                    var rect = InReferenceCanvas(box);
                    Assert.IsTrue(canvas.Contains(rect.min) && canvas.Contains(rect.max - Vector2.one), $"{boxName} {rect} leaves the canvas");
                    var boxColor = box.GetComponent<Image>().color;
                    Assert.Greater(Luma(boxColor), 0.8f, $"{boxName} must be a light card");
                    foreach (var text in box.GetComponentsInChildren<Text>(true))
                    {
                        // Popup đóng nên cả nhánh inactive: phải tìm cả đối tượng tắt.
                        if (text.GetComponentInParent<Button>(true) != null) continue;
                        Assert.Greater(Luma(boxColor) - Luma(text.color), 0.45f, $"{boxName}/{text.name} is hard to read on the card");
                    }
                }
            });

        private static RectTransform Named(Scene scene, string name) =>
            All<RectTransform>(scene).First(r => r.name == name);

        // Rect trong hệ Canvas tham chiếu 1920×1080 (gốc dưới trái), tính từ neo và offset đã lưu: không phụ thuộc kích thước Game view lúc mở scene.
        internal static Rect InReferenceCanvas(RectTransform rt)
        {
            var parent = rt.parent.GetComponent<Canvas>() != null ? new Rect(0, 0, 1920, 1080) : InReferenceCanvas((RectTransform)rt.parent);
            var anchorMin = parent.min + Vector2.Scale(rt.anchorMin, parent.size);
            var anchorMax = parent.min + Vector2.Scale(rt.anchorMax, parent.size);
            var size = anchorMax - anchorMin + rt.sizeDelta;
            var pivotPosition = anchorMin + Vector2.Scale(rt.pivot, anchorMax - anchorMin) + rt.anchoredPosition;
            return new Rect(pivotPosition - Vector2.Scale(rt.pivot, size), size);
        }

        // Thứ tự vẽ dưới Canvas gốc: vị trí trong danh sách chiều sâu mọi RectTransform (kể cả đang tắt), không phụ thuộc rect là con trực tiếp của Canvas (D-023).
        internal static int DrawIndex(Scene scene, RectTransform rect) =>
            DrawIndex(All<Canvas>(scene).Single(c => !c.overrideSorting).transform, rect);

        private static int DrawIndex(Transform canvas, RectTransform rect)
        {
            var index = System.Array.IndexOf(canvas.GetComponentsInChildren<RectTransform>(true), rect);
            Assert.GreaterOrEqual(index, 0, $"{rect.name} is not under {canvas.name}");
            return index;
        }

        [Test]
        public void DrawIndex_FollowsDepthFirstOrder()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas)).transform;
            try
            {
                RectTransform Make(string name, Transform parent)
                {
                    var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
                    rect.SetParent(parent, false);
                    return rect;
                }

                var a = Make("A", canvas);
                var a1 = Make("A1", a);
                var a2 = Make("A2", a);
                var b = Make("B", canvas);
                var order = new[] { a, a1, a2, b };
                CollectionAssert.AreEqual(order.Select(r => r.name), order.OrderBy(r => DrawIndex(canvas, r)).Select(r => r.name));

                b.SetAsFirstSibling();
                Assert.Less(DrawIndex(canvas, b), DrawIndex(canvas, a), "B now draws under A");
                Assert.Greater(DrawIndex(canvas, a2), DrawIndex(canvas, a1), "a later sibling draws over an earlier one");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canvas.gameObject);
            }
        }

        [Test]
        public void RestaurantScene_HudAndColumnInsideCanvas() =>
            WithScene(ProjectSetup.RestaurantScenePath, scene =>
            {
                var canvas = new Rect(0, 0, 1920, 1080);
                foreach (var name in new[] { "LobbyHud", "MenuButton", "MenuList_PH_300x420", "BuildRow_PH_660x110" })
                {
                    var rect = InReferenceCanvas(Named(scene, name));
                    Assert.IsTrue(canvas.Contains(rect.min) && canvas.Contains(rect.max - Vector2.one), $"{name} {rect} leaves the 1920x1080 canvas");
                }

                // Cột phải: Menu, Thu AFK (cỡ chạm ≥ 110); danh sách Menu: Xây dựng, Xếp nhân vật, Nâng cấp (cao ≥ 90); hàng dưới màn lúc xây dựng: Cửa hàng, Kho, Xong.
                foreach (var name in new[] { "MenuButton", "BuildButton", "CastButton", "UpgradeButton", "FurnitureShopButton", "FurnitureStorageButton", "PlaceDoneButton" })
                {
                    var rect = InReferenceCanvas(Named(scene, name));
                    Assert.GreaterOrEqual(Mathf.Min(rect.width, rect.height), 90f, name + " touch size");
                }

                var rowRect = InReferenceCanvas(Named(scene, "BuildRow_PH_660x110"));
                Assert.AreEqual(960f, rowRect.center.x, 0.5f, "row is centred");
                foreach (var name in new[] { "FurnitureShopButton", "FurnitureStorageButton", "PlaceDoneButton" })
                {
                    var rect = InReferenceCanvas(Named(scene, name));
                    Assert.IsTrue(rowRect.Contains(rect.min) && rowRect.Contains(rect.max - Vector2.one), name + " leaves the build row");
                }
            });

        // R1 (UI đợt 2): thanh chất lượng một hàng 460×68 ngay dưới thanh Lv, bên phải avatar; thông báo AFK ngay dưới nó; không đè thanh quán.
        // N1: banner Gacha nằm ngoài sàn (ở 16:9), như ảnh mô phỏng.
        [Test]
        public void RestaurantScene_InfoBarAndBannerClearOfFloorAndColumn() =>
            WithScene(ProjectSetup.RestaurantScenePath, scene =>
            {
                var bar = InReferenceCanvas(Named(scene, "InfoBar"));
                var avatar = InReferenceCanvas(Named(scene, "Avatar_PH_140x140"));
                var resources = InReferenceCanvas(Named(scene, "PlayerLevelBar_PH_260x76"));
                var column = InReferenceCanvas(Named(scene, "MenuButton"));
                Assert.AreEqual(new Vector2(460, 68), bar.size, "InfoBar is one row");
                Assert.GreaterOrEqual(bar.xMin, avatar.xMax, "InfoBar is right of the avatar");
                Assert.LessOrEqual(bar.yMax, resources.yMin, "InfoBar sits under the level bar");
                Assert.Less(bar.xMax, column.xMin, "InfoBar stops before the right button column");

                // Sàn nằm trong thế giới (camera), không còn trong hệ Canvas: sàn không bị thanh phủ được kiểm bằng ảnh chụp và test camera.
                Assert.IsFalse(bar.Overlaps(column));
            });

        // Spec 5.6: người = bóng + hình mèo (Figure/Body), chân là gốc; chỉ khách có bóng trạng thái với hai biểu tượng.
        [Test]
        public void ActorTemplates_HaveShadowFigureBubble() =>
            WithScene(ProjectSetup.RestaurantScenePath, scene =>
            {
                Transform Find(string name) => All<Transform>(scene).First(t => t.name == name);
                foreach (var name in new[] { "CustomerTemplate", "CastWalker_PH_69x119" })
                {
                    var template = Find(name);
                    Assert.IsNotNull(template.GetComponent<UnityEngine.Rendering.SortingGroup>(), name + " sorts as one group");
                    foreach (var path in new[] { "Shadow", "Figure/Body" })
                        Assert.IsNotNull(template.Find(path)?.GetComponent<SpriteRenderer>(), $"{name}/{path}");
                    Assert.AreEqual(Vector3.zero, template.Find("Figure").localPosition, name + "/Figure sways around the feet");
                }

                var bubble = Find("CustomerTemplate").Find("StatusBubble_PH_64x44");
                Assert.IsNotNull(bubble);
                Assert.IsFalse(bubble.gameObject.activeSelf, "bubble starts hidden");
                Assert.IsNotNull(bubble.Find("FoodDots"));
                Assert.IsNotNull(bubble.Find("PayCoin"));
                Assert.IsNull(Find("CastWalker_PH_69x119").Find("StatusBubble_PH_64x44"), "only customers wear a bubble");
                Assert.IsNotNull(Find("CastWalker_PH_69x119").Find("NameText"), "the worker keeps a name label");
            });

        [Test]
        public void RestaurantScene_IsThirdInBuildSettings_AfterBootAndTitle()
        {
            var scenes = EditorBuildSettings.scenes;
            Assert.GreaterOrEqual(scenes.Length, 3);
            Assert.AreEqual(ProjectSetup.BootScenePath, scenes[0].path);
            Assert.AreEqual(ProjectSetup.TitleScenePath, scenes[1].path);
            Assert.AreEqual(ProjectSetup.RestaurantScenePath, scenes[2].path);
            Assert.IsTrue(scenes[2].enabled);
        }

        [Test]
        public void DevOverlay_SceneTargetsAreInBuildSettings()
        {
            var enabled = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => Path.GetFileNameWithoutExtension(s.path)).ToArray();
            Assert.IsNotEmpty(DevOverlay.SceneNames);
            foreach (var name in DevOverlay.SceneNames) CollectionAssert.Contains(enabled, name);
        }

        [Test]
        public void RestaurantScene_LocalizedTexts_KeysExistAndNotWrittenByViews() =>
            WithScene(ProjectSetup.RestaurantScenePath, SceneTextAsserts.AssertLocalizedTexts);
    }
}
