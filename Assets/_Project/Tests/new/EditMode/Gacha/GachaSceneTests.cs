using System;
using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Boot;
using BunDauPeo.EditorTools;
using BunDauPeo.Gacha;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    public class GachaSceneTests
    {
        // Mở scene từ đĩa (L-002) và chỉ đóng nếu test là bên mở nó.
        private static void WithScene(string path, Action<Scene> check)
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

        private static T[] All<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();

        [Test]
        public void GachaScene_ViewIsWired_AndUsesOnlyImageAndText() =>
            WithScene(ProjectSetup.RestaurantScenePath, scene =>
            {
                Assert.AreEqual(1, All<Canvas>(scene).Count(c => !c.overrideSorting), "one main canvas; boxes drawn over the bar own a child Canvas");
                var view = All<GachaView>(scene).Single();
                var so = new SerializedObject(view);
                foreach (var field in new[]
                         {
                             "_banner", "_characters", "_singleButton", "_tenButton", "_skipButton", "_historyButton",
                             "_bannerNameText", "_pityText", "_messageText", "_revealView", "_totalView", "_historyPopup",
                         })
                    Assert.IsNotNull(so.FindProperty(field).objectReferenceValue, field);

                var banner = (GachaBannerDefinition)so.FindProperty("_banner").objectReferenceValue;
                Assert.AreEqual(AssetDatabase.LoadAssetAtPath<GachaBannerDefinition>(ProjectSetup.BannerPath).Id, banner.Id);
                Assert.AreEqual(0, All<RawImage>(scene).Length);
            });

        [Test]
        public void GachaScene_HasRevealTotalAndPopupsWired() =>
            WithScene(ProjectSetup.RestaurantScenePath, scene =>
            {
                var reveal = new SerializedObject(All<GachaRevealView>(scene).Single());
                foreach (var field in new[] { "_root", "_commonAnimator", "_legendaryAnimator", "_revealPanel", "_flash", "_portrait", "_nameText", "_starsText" })
                    Assert.IsNotNull(reveal.FindProperty(field).objectReferenceValue, "reveal " + field);

                var total = new SerializedObject(All<GachaTotalView>(scene).Single());
                foreach (var field in new[] { "_root", "_grid", "_iconTemplate", "_cancelButton", "_pullAgainButton", "_pullAgainLabel", "_warningText" })
                    Assert.IsNotNull(total.FindProperty(field).objectReferenceValue, "total " + field);
                Assert.IsNull(total.FindProperty("_okButton"), "OK button is gone");
                Assert.IsFalse(All<Transform>(scene).Any(t => t.name == "RollAgainPopup"), "the roll-again popup is gone");

                var history = new SerializedObject(All<GachaHistoryPopup>(scene).Single());
                foreach (var field in new[] { "_root", "_emptyText", "_pageText", "_prevButton", "_nextButton", "_closeButton" })
                    Assert.IsNotNull(history.FindProperty(field).objectReferenceValue, "history " + field);
            });

        // Hộp Lịch sử quay nền tối như các hộp Gacha khác (user chốt 2026-11-12) nhưng có viền sáng để thấy rõ trên nền mờ.
        [Test]
        public void GachaScene_HistoryBox_DarkWithLightBorder() =>
            WithScene(ProjectSetup.RestaurantScenePath, scene =>
            {
                var box = All<RectTransform>(scene).Single(r => r.name == "GachaHistoryBox_PH_1200x800");
                var fill = box.GetComponent<Image>().color;
                var outline = box.GetComponent<Outline>();
                Assert.IsNotNull(outline, "history box has a border");
                Assert.GreaterOrEqual(outline.effectColor.a, 0.8f, "border is visible");
                Assert.Greater(outline.effectColor.grayscale, fill.grayscale + 0.4f, "border is clearly lighter than the box");
                Assert.GreaterOrEqual(Mathf.Abs(outline.effectDistance.x), 3f, "border is thick enough to see");
            });

        [Test]
        public void GachaScene_CutscenePrefabsAreInstanced_WithTheirControllers() =>
            WithScene(ProjectSetup.RestaurantScenePath, scene =>
            {
                var reveal = new SerializedObject(All<GachaRevealView>(scene).Single());
                var common = (Animator)reveal.FindProperty("_commonAnimator").objectReferenceValue;
                var legendary = (Animator)reveal.FindProperty("_legendaryAnimator").objectReferenceValue;
                Assert.AreEqual("Assets/_Project/Gacha/Animations/new/Summoning/CommonSummon.controller", AssetDatabase.GetAssetPath(common.runtimeAnimatorController));
                Assert.AreEqual("Assets/_Project/Gacha/Animations/new/Summoning/LegendarySummon.controller", AssetDatabase.GetAssetPath(legendary.runtimeAnimatorController));
            });

        [Test]
        public void GachaScene_TotalGridIsFiveColumns() =>
            WithScene(ProjectSetup.RestaurantScenePath, scene =>
            {
                var total = new SerializedObject(All<GachaTotalView>(scene).Single());
                var grid = ((RectTransform)total.FindProperty("_grid").objectReferenceValue).GetComponent<GridLayoutGroup>();
                Assert.AreEqual(GridLayoutGroup.Constraint.FixedColumnCount, grid.constraint);
                Assert.AreEqual(5, grid.constraintCount);
            });

        // G4: nút Bỏ qua (chỉ hiện lúc mở thẻ) ở góc trên phải, xa nút Quay ở góc dưới phải.
        [Test]
        public void GachaScene_SkipButtonTopRight() =>
            WithScene(ProjectSetup.RestaurantScenePath, scene =>
            {
                var skip = All<Button>(scene).Single(b => b.name == "SkipButton");
                var rect = RestaurantSceneTests.InReferenceCanvas((RectTransform)skip.transform);
                Assert.GreaterOrEqual(rect.xMin, 1500f, "SkipButton must sit in the right part of the screen");
                Assert.LessOrEqual(1080f - rect.yMax, 140f, "SkipButton must hug the top edge, clear of the pull buttons at the bottom right");
            });

        // MessageText... trùng tên với màn quán và bản đồ nên chỉ tìm trong panel Gacha.
        private static RectTransform In(Scene scene, string name) =>
            LobbySceneTests.In<RectTransform>(scene, LobbySceneTests.GachaPanel).Single(r => r.name == name);

        private static Rect InHistory(Scene scene, string name) => RestaurantSceneTests.InReferenceCanvas(
            All<RectTransform>(scene).Single(r => r.name == name && r.GetComponentInParent<GachaHistoryPopup>(true) != null));

        private static Rect Box(Scene scene, string name) => RestaurantSceneTests.InReferenceCanvas(In(scene, name));

        // G1: mọi khối trang banner nằm trong màn, không đè nhau và các nút/dòng báo nằm trên vạch 120 px của thanh dưới.
        [Test]
        public void GachaScene_BannerPageBlocksInCorners() =>
            WithScene(ProjectSetup.RestaurantScenePath, scene =>
            {
                var screen = new Rect(0, 0, 1920, 1080);
                // Banner kín panel nằm dưới mọi khối khác (mục 5 index 2), nên không tính đè nhau với nó.
                var names = new[] { "BannerPanel", "GachaBanner_PH_1920x1080", "SingleButton", "TenButton", "HistoryButton", "MessageText" };
                var rects = names.Select(n => Box(scene, n)).ToArray();
                for (var i = 0; i < names.Length; i++)
                {
                    Assert.IsTrue(screen.Contains(rects[i].min) && screen.Contains(rects[i].max - Vector2.one), $"{names[i]} {rects[i]} leaves the screen");
                    for (var j = i + 1; j < names.Length; j++)
                        if (i != 1 && j != 1)
                            Assert.IsFalse(Overlap(rects[i], rects[j]), $"{names[i]} {rects[i]} overlaps {names[j]} {rects[j]}");
                }

                foreach (var i in new[] { 2, 3, 4, 5 })
                    Assert.GreaterOrEqual(rects[i].yMin, HubNav.BarHeight, $"{names[i]} reaches the bar strip");

                var panel = In(scene, "BannerPanel");
                foreach (var child in new[] { "BannerNameText", "PityText" })
                {
                    var rect = RestaurantSceneTests.InReferenceCanvas(In(scene, child));
                    Assert.AreSame(panel, In(scene, child).parent, child + " belongs to BannerPanel");
                    Assert.IsTrue(rects[0].Contains(rect.min) && rects[0].Contains(rect.max - Vector2.one), child + " leaves BannerPanel");
                }

                Assert.LessOrEqual(rects[0].xMax, 800f, "BannerPanel is top left");
                Assert.GreaterOrEqual(rects[0].yMin, 900f, "BannerPanel is at the top");
                Assert.IsFalse(All<Image>(scene).Single(i => i.name == "GachaBanner_PH_1920x1080").raycastTarget, "the banner must not block touches");
                Assert.AreEqual(new Vector2(300, 160), rects[2].size);
                Assert.AreEqual(new Vector2(300, 160), rects[3].size);
                Assert.Greater(rects[3].xMin, rects[2].xMin, "TenButton is right of SingleButton");
                Assert.GreaterOrEqual(rects[2].yMin, rects[3].yMin - 1f);
                Assert.Greater(rects[4].yMin, rects[2].yMax - 1f, "HistoryButton sits above the pull buttons");
                Assert.Greater(rects[3].xMin, 1500f, "pull buttons are bottom right");
            });

        // Spec UI hub 5.4: banner kéo kín panel (kể cả phần dưới thanh), nút quay trên vạch, GachaView biết HubNav để ẩn thanh lúc lộ.
        [Test]
        public void Banner_FillsPanel() =>
            WithScene(ProjectSetup.RestaurantScenePath, scene =>
            {
                var banner = In(scene, "GachaBanner_PH_1920x1080");
                Assert.AreSame(LobbySceneTests.Named(scene, LobbySceneTests.GachaPanel), banner.parent, "the banner is a direct child of the Gacha panel");
                Assert.AreEqual(Vector2.zero, banner.anchorMin);
                Assert.AreEqual(Vector2.one, banner.anchorMax);
                Assert.AreEqual(Vector2.zero, banner.offsetMin);
                Assert.AreEqual(Vector2.zero, banner.offsetMax);
                Assert.AreEqual(0, banner.GetSiblingIndex(), "the banner draws under everything else in the panel");
                foreach (var name in new[] { "SingleButton", "TenButton" })
                    Assert.GreaterOrEqual(Box(scene, name).yMin, HubNav.BarHeight, $"{name} reaches the bar strip");

                var hub = new SerializedObject(All<GachaView>(scene).Single()).FindProperty("_hub").objectReferenceValue;
                Assert.IsNotNull(hub, "GachaView._hub");
                Assert.AreSame(All<HubNav>(scene).Single(), hub);
            });

        private static bool Overlap(Rect a, Rect b) => a.xMin < b.xMax - 1 && b.xMin < a.xMax - 1 && a.yMin < b.yMax - 1 && b.yMin < a.yMax - 1;

        // G2, G3: thẻ nhân vật mở ra căn giữa (ảnh trên, tên và sao dưới, cùng tâm panel), trang tổng gọn trong khung.
        [Test]
        public void GachaScene_RevealCentered_TotalInsidePanel() =>
            WithScene(ProjectSetup.RestaurantScenePath, scene =>
            {
                var panel = Box(scene, "RevealPanel");
                Assert.AreEqual(GachaSceneBuilder.RevealPanelSize, panel.size);
                var portrait = RestaurantSceneTests.InReferenceCanvas((RectTransform)All<RectTransform>(scene).Single(r => r.name == "RevealPanel").Find("Portrait"));
                Assert.AreEqual(new Vector2(660, 660), portrait.size);
                Assert.AreEqual(panel.center.x, portrait.center.x, 1f, "Portrait is centered horizontally");
                Assert.IsTrue(panel.Contains(portrait.min) && panel.Contains(portrait.max - Vector2.one));
                var parts = new List<Rect> { portrait };
                foreach (var name in new[] { "NameText", "StarsText" })
                {
                    var rect = All<RectTransform>(scene).Where(r => r.name == name && r.GetComponentInParent<GachaRevealView>(true) != null)
                        .Select(RestaurantSceneTests.InReferenceCanvas).Single();
                    Assert.IsTrue(panel.Contains(rect.min) && panel.Contains(rect.max - Vector2.one), name + " leaves RevealPanel");
                    Assert.AreEqual(panel.center.x, rect.center.x, 1f, name + " is centered horizontally");
                    Assert.Less(rect.yMax, portrait.yMin + 1f, name + " is below Portrait");
                    parts.Add(rect);
                }

                var top = parts.Max(r => r.yMax);
                var bottom = parts.Min(r => r.yMin);
                Assert.AreEqual(panel.center.y, (top + bottom) / 2f, 40f, "Reveal card group is centered vertically in the panel");

                var total = Box(scene, "TotalPanel");
                Assert.AreEqual(new Vector2(1500, 740), total.size);
                var grid = All<GridLayoutGroup>(scene).Single(g => g.GetComponentsInParent<Transform>(true).All(t => t.name != "CastPanelRoot" && t.name != "FormationRoot"));
                var gridRect = RestaurantSceneTests.InReferenceCanvas((RectTransform)grid.transform);
                Assert.IsTrue(total.Contains(gridRect.min) && total.Contains(gridRect.max - Vector2.one), "Grid leaves TotalPanel");
                Assert.AreEqual(new Vector2(230, 250), grid.cellSize);
                // 10 ô = 5 cột × 2 hàng phải vừa khung lưới.
                Assert.LessOrEqual(2 * grid.cellSize.y + grid.spacing.y, gridRect.height);
                Assert.LessOrEqual(5 * grid.cellSize.x + 4 * grid.spacing.x, gridRect.width);
                var cancel = Box(scene, "TotalCancelButton");
                var pullAgain = Box(scene, "TotalPullAgainButton");
                var warning = Box(scene, "TotalWarningText");
                foreach (var button in new[] { cancel, pullAgain })
                {
                    Assert.IsFalse(Overlap(button, total), "Total buttons must sit below TotalPanel");
                    Assert.Less(button.yMax, total.yMin + 1f);
                    Assert.GreaterOrEqual(button.yMin, GachaSceneBuilder.TotalButtonMargin - 1f, "buttons sit TotalButtonMargin above the frame bottom (the bar is hidden during a pull)");
                    Assert.LessOrEqual(button.yMax, warning.yMin + 1f, "warning line sits above the button row");
                    Assert.GreaterOrEqual(button.xMin, 0f);
                    Assert.LessOrEqual(button.xMax, 1920f);
                }
                Assert.IsFalse(Overlap(cancel, pullAgain), "Cancel and Pull again must not overlap");
                Assert.Less(cancel.center.x, pullAgain.center.x, "Cancel on the left, Pull again on the right (game-design, L-056)");
                Assert.IsFalse(Overlap(warning, total), "warning line must not cover TotalPanel");
                Assert.AreEqual("Kết quả quay", All<Text>(scene).Single(t => t.name == "TitleText" && t.GetComponentInParent<GachaTotalView>(true) != null).text);
            });

        private static readonly (string Name, float Aspect)[] FourAspects = { ("16:10", 1.6f), ("16:9", 16f / 9f), ("20:9", 20f / 9f), ("4:3", 4f / 3f) };

        // Gacha Total hết tràn: ở 4 tỉ lệ (kể cả màn dài đã hạ chiều cao tham chiếu) khung kết quả, cảnh báo và hai nút nằm trọn trên thanh dưới.
        [Test]
        public void GachaTotal_FitsScreen_AtFourAspects() =>
            WithScene(ProjectSetup.RestaurantScenePath, scene =>
            {
                var frame = All<RectTransform>(scene).Single(r => r.name == "TotalFrame");
                var fit = frame.parent.GetComponent<FitWidthScale>();
                Assert.IsNotNull(fit, "FitWidthScale on the frame's parent");
                Assert.AreSame(frame, fit.Content);
                Assert.AreEqual(GachaSceneBuilder.TotalFrameHeight, fit.DesignHeight);
                var frameRect = RestaurantSceneTests.InReferenceCanvas(frame);
                var parts = new[] { "TotalPanel", "TotalWarningText", "TotalCancelButton", "TotalPullAgainButton" }.Select(n => (n, r: Box(scene, n))).ToArray();
                var cancelBox = Box(scene, "TotalCancelButton");
                var pullBox = Box(scene, "TotalPullAgainButton");
                foreach (var (aspectName, aspect) in FourAspects)
                {
                    Assert.LessOrEqual(cancelBox.xMax, pullBox.xMin, $"{aspectName}: Cancel must sit left of Pull again, no overlap");
                    var height = HudScale.ReferenceHeight(aspect);
                    var width = height * aspect;
                    var available = height; // thanh dưới ẩn lúc quay: khung Total dùng cả chiều cao
                    var scale = FitWidthScale.ScaleFor(width, available, fit.DesignHeight);
                    var offset = FitWidthScale.OffsetFor(width, scale);
                    foreach (var (name, r) in parts)
                    {
                        Assert.GreaterOrEqual(offset + scale * (r.xMin - frameRect.xMin), -0.5f, $"{aspectName}: {name} runs off the left");
                        Assert.LessOrEqual(offset + scale * (r.xMax - frameRect.xMin), width + 0.5f, $"{aspectName}: {name} runs off the right");
                        Assert.LessOrEqual(scale * (frameRect.yMax - r.yMin), available + 0.5f, $"{aspectName}: {name} runs under the bar");
                        Assert.GreaterOrEqual(scale * (frameRect.yMax - r.yMax), -0.5f, $"{aspectName}: {name} runs over the top");
                    }
                }
            });

        // Hộp lịch sử: 10 dòng, trang và Đóng nằm trọn trong hộp, không chồng nhau, nút trang và Đóng không bị dòng che.
        [Test]
        public void GachaHistory_RowsAndButtons_InsideBox_NoOverlap() =>
            WithScene(ProjectSetup.RestaurantScenePath, scene =>
            {
                var box = Box(scene, "GachaHistoryBox_PH_1200x800");
                var rows = All<RectTransform>(scene).Where(r => r.name == "HistoryRow_PH_1100x48").Select(RestaurantSceneTests.InReferenceCanvas).ToArray();
                Assert.AreEqual(GachaHistoryPages.PageSize, rows.Length);
                var buttons = new[] { "HistoryPrevButton_PH_90x60", "HistoryNextButton_PH_90x60", "CloseButton" }
                    .Select(n => InHistory(scene, n)).ToArray();
                var pageText = InHistory(scene, "PageText");
                foreach (var r in rows.Concat(buttons).Append(pageText))
                    Assert.IsTrue(box.Contains(r.min) && box.Contains(r.max - Vector2.one), "inside GachaHistoryBox");
                foreach (var r in buttons.Append(pageText))
                    foreach (var row in rows)
                        Assert.IsFalse(Overlap(r, row), "pager/close buttons are not covered by rows");
                Assert.IsFalse(Overlap(buttons[0], buttons[1]) || Overlap(buttons[0], buttons[2]) || Overlap(buttons[1], buttons[2]));
                Assert.IsFalse(Overlap(buttons[0], pageText) || Overlap(buttons[1], pageText));
                var texts = All<Text>(scene).Where(t => t.GetComponentInParent<GachaHistoryPopup>(true) != null && t.name == "NameText").ToArray();
                Assert.AreEqual(GachaHistoryPages.PageSize, texts.Length);
            });

        [Test]
        public void BootScene_StartSceneIsTitle() =>
            WithScene(ProjectSetup.BootScenePath, scene =>
            {
                var bootstrap = All<GameBootstrap>(scene).Single();
                Assert.AreEqual("Title", new SerializedObject(bootstrap).FindProperty("_startScene").stringValue);
            });

        [Test]
        public void GachaScene_LocalizedTexts_KeysExistAndNotWrittenByViews() =>
            WithScene(ProjectSetup.RestaurantScenePath, SceneTextAsserts.AssertLocalizedTexts);
    }
}
