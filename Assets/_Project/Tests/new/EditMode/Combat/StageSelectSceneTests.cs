using System.Linq;
using BunDauPeo.Core;
using BunDauPeo.EditorTools;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    public class StageSelectSceneTests
    {
        private static void WithStageSelect(System.Action<UnityEngine.SceneManagement.Scene> check) =>
            RestaurantSceneTests.WithScene(ProjectSetup.RestaurantScenePath, check);

        private static GameObject RootOf(Component popup) =>
            (GameObject)new SerializedObject(popup).FindProperty("_root").objectReferenceValue;

        [Test]
        public void StageSelectScene_ViewAndPopupsWired_NoRawImage() =>
            WithStageSelect(scene =>
            {
                RestaurantSceneTests.AssertAllReferencesAssigned(RestaurantSceneTests.All<StageMapView>(scene).Single());
                RestaurantSceneTests.AssertAllReferencesAssigned(RestaurantSceneTests.All<StageInfoPopup>(scene).Single());
                RestaurantSceneTests.AssertAllReferencesAssigned(RestaurantSceneTests.All<StoryPlaceholderPopup>(scene).Single());
                RestaurantSceneTests.AssertAllReferencesAssigned(RestaurantSceneTests.All<StageNodeView>(scene).Single());

                Assert.AreEqual(0, RestaurantSceneTests.All<RawImage>(scene).Length);
                var canvas = RestaurantSceneTests.All<CanvasScaler>(scene).Single();
                Assert.AreEqual(1f, canvas.matchWidthOrHeight);
                Assert.AreEqual(new Vector2(1920, 1080), canvas.referenceResolution);
            });

        // Đợt B: thẻ tiền của Bản đồ và khối Gem của Gacha nhường chỗ cho thanh tài nguyên chung; hai view vẫn đủ tham chiếu.
        [Test]
        public void OldCurrencyCards_Gone_PanelStillWired() =>
            WithStageSelect(scene =>
            {
                var stages = LobbySceneTests.In<Transform>(scene, LobbySceneTests.StageMapPanel).Select(t => t.name).ToArray();
                foreach (var gone in new[] { "StaminaCard", "MaterialCard", "GemCard" })
                    CollectionAssert.DoesNotContain(stages, gone, "stage map panel still has " + gone);
                var gacha = LobbySceneTests.In<Transform>(scene, LobbySceneTests.GachaPanel).Select(t => t.name).ToArray();
                foreach (var gone in new[] { "GemCard", "GemText" })
                    CollectionAssert.DoesNotContain(gacha, gone, "Gacha panel still has " + gone);

                RestaurantSceneTests.AssertAllReferencesAssigned(RestaurantSceneTests.All<StageMapView>(scene).Single());
                RestaurantSceneTests.AssertAllReferencesAssigned(RestaurantSceneTests.All<GachaView>(scene).Single());
            });

        private static T[] ReadArray<T>(SerializedProperty array) where T : Object
        {
            var items = new T[array.arraySize];
            for (var i = 0; i < items.Length; i++) items[i] = (T)array.GetArrayElementAtIndex(i).objectReferenceValue;
            return items;
        }

        [Test]
        public void StageSelectScene_PopupsStartClosed_BlockClicks() =>
            WithStageSelect(scene =>
            {
                foreach (Component popup in new Component[]
                         {
                             RestaurantSceneTests.All<StageInfoPopup>(scene).Single(),
                             RestaurantSceneTests.All<StoryPlaceholderPopup>(scene).Single(),
                         })
                {
                    var root = RootOf(popup);
                    Assert.IsFalse(root.activeSelf, $"{popup.GetType().Name} starts open");
                    Assert.IsTrue(root.GetComponent<Image>().raycastTarget, $"{popup.GetType().Name} must block clicks behind it");
                    Assert.IsTrue(popup.gameObject.activeSelf, $"{popup.GetType().Name} component must stay on a live object to receive Open");
                }
            });

        // Đội hình thay Chọn đội: Bản đồ mở nó, và nằm trong HubNav._pages để Reset, đổi ngôn ngữ đóng được (L-035).
        [Test]
        public void FormationPageWired_StartsClosed_MapAndHubHoldIt() =>
            WithStageSelect(scene =>
            {
                var page = RestaurantSceneTests.All<FormationPage>(scene).Single();
                RestaurantSceneTests.AssertAllReferencesAssigned(page);
                var root = RootOf(page);
                Assert.IsFalse(root.activeSelf);
                Assert.IsTrue(root.GetComponent<Image>().raycastTarget, "must block clicks behind it");
                Assert.IsTrue(page.gameObject.activeSelf);
                Assert.AreSame(page, new SerializedObject(RestaurantSceneTests.All<StageMapView>(scene).Single()).FindProperty("_formation").objectReferenceValue);
                CollectionAssert.Contains(ReadArray<Object>(new SerializedObject(RestaurantSceneTests.All<HubNav>(scene).Single()).FindProperty("_pages")), page);
                var entry = RestaurantSceneTests.All<FormationEntryButton>(scene).Single();
                RestaurantSceneTests.AssertAllReferencesAssigned(entry);
            });

        // Đợt C, Chọn chế độ (spec 5.2): toạ độ trong spec tính từ góc trên-trái, InReferenceCanvas tính từ góc dưới-trái.
        private static Rect FromTop(RectTransform rect)
        {
            var r = RestaurantSceneTests.InReferenceCanvas(rect);
            return new Rect(r.xMin, 1080f - r.yMax, r.width, r.height);
        }

        [Test]
        public void ModeSelect_PanelTilesPlacedAndWired() =>
            WithStageSelect(scene =>
            {
                var hub = new SerializedObject(RestaurantSceneTests.All<HubNav>(scene).Single());
                var panel = (GameObject)hub.FindProperty("_stagesPanel").objectReferenceValue;
                Assert.AreEqual(LobbySceneTests.StagesPanel, panel.name, "HubNav._stagesPanel is the mode screen");
                Assert.AreEqual("ModeSelectPanel_PH_1920x1080", panel.name);

                RectTransform Tile(string name) => LobbySceneTests.In<RectTransform>(scene, panel.name).Single(t => t.name == name);

                var content = Tile("ModeContent");
                // Component nằm trên panel kín màn (nhận được sự kiện đổi cỡ canvas), co/canh giữa khung con ModeContent.
                var fit = panel.GetComponent<FitWidthScale>();
                Assert.IsNotNull(fit, "the tiles shrink to fit a narrow screen");
                Assert.AreSame(content, fit.Content, "FitWidthScale drives ModeContent");
                Assert.IsNull(content.GetComponent<FitWidthScale>(), "ModeContent is anchored to a point and never gets resize events");
                Assert.AreEqual(new Rect(0, 0, 1920, 1080), FromTop(content), "ModeContent is the 1920x1080 frame");
                Assert.AreEqual(0.75f, FitWidthScale.ScaleFor(1440f), 1e-4f, "4:3");
                Assert.AreEqual(1f, FitWidthScale.ScaleFor(1920f), "16:9");
                Assert.AreEqual(1f, FitWidthScale.ScaleFor(2400f), "wider than 16:9 keeps the size");
                Assert.AreEqual(0f, FitWidthScale.OffsetFor(1440f), 1e-4f, "4:3 fills the width, no offset");
                Assert.AreEqual(0f, FitWidthScale.OffsetFor(1920f), 1e-4f, "16:9 fills the width, no offset");
                Assert.AreEqual(240f, FitWidthScale.OffsetFor(2400f), 1e-4f, "20:9 centres the 1920 frame");

                var main = FromTop(Tile("ModeMain_PH_820x560"));
                Assert.AreEqual(new Rect(100, 200, 820, 560), main, "ModeMain");
                Assert.IsNotNull(Tile("ModeMain_PH_820x560").GetComponent<Button>());
                Assert.AreEqual("stages.mode_main", Tile("ModeMainName").GetComponent<LocalizedText>().Key);
                Assert.IsNull(Tile("ModeMainSub").GetComponent<LocalizedText>(), "the sub line is written by the view");

                var locked = new[]
                {
                    ("ModeLockedHard_PH_440x260", new Vector2(1000, 200), "stages.mode_hard"),
                    ("ModeLockedEvent_PH_440x260", new Vector2(1460, 200), "stages.mode_event"),
                    ("ModeLockedChallenge_PH_440x260", new Vector2(1000, 500), "stages.mode_challenge"),
                    ("ModeLockedArena_PH_440x260", new Vector2(1460, 500), "stages.mode_arena"),
                };
                var view = RestaurantSceneTests.All<ModeSelectView>(scene).Single();
                RestaurantSceneTests.AssertAllReferencesAssigned(view);
                var buttons = ReadArray<Button>(new SerializedObject(view).FindProperty("_lockedButtons"));
                Assert.AreEqual(4, buttons.Length);
                for (var i = 0; i < locked.Length; i++)
                {
                    var (name, position, key) = locked[i];
                    var tile = Tile(name);
                    Assert.AreEqual(new Rect(position, new Vector2(440, 260)), FromTop(tile), name);
                    Assert.AreSame(tile.GetComponent<Button>(), buttons[i], $"_lockedButtons[{i}] is {name}");
                    Assert.IsNull(tile.Find("Lock_PH_40x48"), name + ": dark, no padlock");
                    Assert.AreEqual(i == 0, tile.GetComponent<GateButton>() != null, name + ": only Hard unlocks by feature");
                    var keys = tile.GetComponentsInChildren<LocalizedText>(true).Select(l => l.Key).ToArray();
                    CollectionAssert.Contains(keys, key, name);
                    CollectionAssert.Contains(keys, "hub.coming_soon", name);
                }

                Assert.AreEqual("hub.tab_stages", Tile("ModeTitle").GetComponent<LocalizedText>().Key);
                foreach (var button in LobbySceneTests.In<Button>(scene, panel.name))
                    Assert.GreaterOrEqual(RestaurantSceneTests.InReferenceCanvas((RectTransform)button.transform).yMin, HubNav.BarHeight, $"{button.name} reaches the bar strip");

                var so = new SerializedObject(view);
                Assert.AreSame(RestaurantSceneTests.All<HubNav>(scene).Single(), so.FindProperty("_hub").objectReferenceValue);
                Assert.AreSame(RestaurantSceneTests.All<StageMapView>(scene).Single(), so.FindProperty("_map").objectReferenceValue);
                Assert.AreSame(Tile("ModeMain_PH_820x560").GetComponent<Button>(), so.FindProperty("_mainButton").objectReferenceValue);
            });

        [Test]
        public void StageMap_IsPage_WithBack() =>
            WithStageSelect(scene =>
            {
                var map = LobbySceneTests.Named(scene, LobbySceneTests.StageMapPanel);
                Assert.IsFalse(map.gameObject.activeSelf, "the map starts closed");
                Assert.Greater(map.GetSiblingIndex(), LobbySceneTests.Named(scene, LobbySceneTests.StagesPanel).GetSiblingIndex(), "the map draws over the mode screen");

                var back = LobbySceneTests.In<Button>(scene, LobbySceneTests.StageMapPanel).Single(b => b.name == "BackButton");
                var backRect = (RectTransform)back.transform;
                Assert.AreEqual(new Vector2(0, 1), backRect.anchorMin, "Back sits top-left");
                Assert.GreaterOrEqual(RestaurantSceneTests.InReferenceCanvas(backRect).yMin, HubNav.BarHeight);
                var banner = LobbySceneTests.In<Image>(scene, LobbySceneTests.StageMapPanel).Single(i => i.name == "ChapterBanner_PH_620x120");
                Assert.IsFalse(RestaurantSceneTests.InReferenceCanvas(backRect).Overlaps(RestaurantSceneTests.InReferenceCanvas(banner.rectTransform)), "Back overlaps the chapter banner");

                var view = RestaurantSceneTests.All<StageMapView>(scene).Single();
                Assert.IsTrue(view is IHubPage);
                Assert.IsTrue(view is IResourcePage);
                Assert.AreEqual(ResourceSlots.Stamina, ((IResourcePage)view).Slots);
                var nav = new SerializedObject(RestaurantSceneTests.All<HubNav>(scene).Single());
                Assert.AreSame(view, nav.FindProperty("_stageMap").objectReferenceValue);
                var pages = ReadArray<Object>(nav.FindProperty("_pages"));
                CollectionAssert.Contains(pages, view);
                Assert.AreSame(back, new SerializedObject(view).FindProperty("_backButton").objectReferenceValue);
            });

        [Test]
        public void NodeCenters_SevenNodes_InsideMapArea_NoOverlap()
        {
            const float size = 120f;
            var rects = Enumerable.Range(0, 7).Select(i => new Rect(StageMapView.NodeCenter(i) - Vector2.one * size / 2f, Vector2.one * size)).ToArray();

            foreach (var rect in rects)
            {
                Assert.GreaterOrEqual(rect.yMin, 180f, $"{rect} reaches the top bar");
                Assert.LessOrEqual(rect.yMax, 980f, $"{rect} reaches the DEV strip");
                Assert.GreaterOrEqual(rect.xMin, 0f, $"{rect}");
                Assert.LessOrEqual(rect.xMax, 1920f, $"{rect}");
            }

            for (var i = 0; i < rects.Length; i++)
            for (var j = i + 1; j < rects.Length; j++)
                Assert.IsFalse(rects[i].Overlaps(rects[j]), $"node {i} overlaps node {j}");

            Assert.AreEqual(new Vector2(240, 720), StageMapView.NodeCenter(0));
            Assert.AreEqual(new Vector2(480, 400), StageMapView.NodeCenter(1));
        }

        // M1: ổ khoá ở đỉnh giữa nút; ở mọi vị trí nút nó nằm trong màn, dưới thanh trên và không chạm nút khác.
        [Test]
        public void StageSelectScene_LockIconOnTopOfNode() =>
            WithStageSelect(scene =>
            {
                var node = (RectTransform)RestaurantSceneTests.All<StageNodeView>(scene).Single().transform;
                var lockIcon = (RectTransform)node.Find("LockIcon");
                var nodeRect = RestaurantSceneTests.InReferenceCanvas(node);
                var lockRect = RestaurantSceneTests.InReferenceCanvas(lockIcon);
                Assert.Less((lockRect.center - (nodeRect.center + new Vector2(0, 60))).magnitude, 4f, "LockIcon sits 60 px above the node centre");
                var body = lockIcon.Find("LockBody").GetComponent<Image>();
                Assert.AreEqual(new Color(1f, 0.85f, 0.4f), body.color, "lock body is Gold");

                // NodeCenter dùng gốc trái trên; đổi sang y hướng lên như InReferenceCanvas.
                var offset = lockRect.center - nodeRect.center;
                var nodes = Enumerable.Range(0, 7).Select(i => new Vector2(StageMapView.NodeCenter(i).x, 1080f - StageMapView.NodeCenter(i).y)).ToArray();
                for (var i = 0; i < nodes.Length; i++)
                {
                    var rect = new Rect(nodes[i] + offset - lockRect.size / 2f, lockRect.size);
                    Assert.IsTrue(new Rect(0, 0, 1920, 1080).Contains(rect.min) && rect.yMax <= 1080f - 180f, $"lock {i} {rect} leaves the map area");
                    for (var j = 0; j < nodes.Length; j++)
                    {
                        if (j == i) continue;
                        Assert.IsFalse(rect.Overlaps(new Rect(nodes[j] - nodeRect.size / 2f, nodeRect.size)), $"lock {i} overlaps node {j}");
                    }
                }
            });

        [Test]
        public void StageSelectScene_LocalizedTexts_KeysExistAndNotWrittenByViews() =>
            WithStageSelect(SceneTextAsserts.AssertLocalizedTexts);
    }
}
