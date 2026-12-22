using System.Linq;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    // Khung nội dung của trang Nhân vật (danh sách, info) và Menu: nằm trọn trên thanh dưới và cân hai bên ở mọi tỉ lệ màn,
    // kể cả màn dài đã phóng HUD (HudScale hạ chiều cao tham chiếu xuống 900).
    public class PageFitTests
    {
        private static readonly (string Name, float Aspect)[] Aspects =
            { ("16:9", 16f / 9f), ("16:10", 1.6f), ("4:3", 4f / 3f), ("18:9", 2f), ("20:9", 20f / 9f) };

        [TestCase("CharactersListFrame")]
        [TestCase("CharactersDetailFrame")]
        [TestCase("MenuFrame")]
        public void Frame_AboveBar_Balanced_AtEveryAspect(string frameName) =>
            LobbySceneTests.WithLobby(scene =>
            {
                var frame = LobbySceneTests.Named(scene, frameName);
                var outer = (RectTransform)frame.parent;
                var fit = outer.GetComponent<FitWidthScale>();
                Assert.IsNotNull(fit, $"{frameName}: FitWidthScale on its parent");
                Assert.AreSame(frame, fit.Content);
                Assert.AreEqual(HubNav.BarHeight, outer.offsetMin.y, $"{frameName} sits above the bar");
                Assert.AreEqual(frame.sizeDelta.y, fit.DesignHeight, $"{frameName} fits by height too");

                var frameRect = RestaurantSceneTests.InReferenceCanvas(frame);
                var graphics = frame.GetComponentsInChildren<Graphic>(true).Where(g => g.transform != frame).ToArray();
                Assert.IsNotEmpty(graphics);
                var minX = float.MaxValue; var maxX = float.MinValue; var maxDown = float.MinValue;
                foreach (var g in graphics)
                {
                    var r = RestaurantSceneTests.InReferenceCanvas((RectTransform)g.transform);
                    minX = Mathf.Min(minX, r.xMin - frameRect.xMin);
                    maxX = Mathf.Max(maxX, r.xMax - frameRect.xMin);
                    maxDown = Mathf.Max(maxDown, frameRect.yMax - r.yMin);
                }

                foreach (var (aspectName, aspect) in Aspects)
                {
                    var height = HudScale.ReferenceHeight(aspect);
                    var width = height * aspect;
                    var available = height - HubNav.BarHeight;
                    var scale = FitWidthScale.ScaleFor(width, available, fit.DesignHeight, fit.FrameWidth);
                    var offset = FitWidthScale.OffsetFor(width, scale, fit.FrameWidth);
                    var left = offset + scale * minX;
                    var right = width - (offset + scale * maxX);
                    Assert.GreaterOrEqual(left, -0.5f, $"{aspectName}: {frameName} runs off the left");
                    Assert.GreaterOrEqual(right, -0.5f, $"{aspectName}: {frameName} runs off the right");
                    Assert.LessOrEqual(scale * maxDown, available + 0.5f, $"{aspectName}: {frameName} runs under the bar");
                    Assert.AreEqual(left, right, 40f, $"{aspectName}: {frameName} is lopsided (left {left}, right {right})");
                }
            });

        // Căn giữa: tâm nội dung chính (mọi Graphic trong khung, trừ nền phủ kín khung) trùng tâm vùng khả dụng (trên thanh dưới) ở 4 tỉ lệ, sai số 40 px.
        [TestCase("CharactersDetailFrame")]
        [TestCase("TotalFrame")]
        public void FrameContent_Centered_InAvailableArea_AtFourAspects(string frameName) =>
            LobbySceneTests.WithLobby(scene =>
            {
                var frame = LobbySceneTests.Named(scene, frameName);
                var fit = frame.parent.GetComponent<FitWidthScale>();
                Assert.IsTrue(fit.CenterVertically, $"{frameName} centers vertically");
                var frameRect = RestaurantSceneTests.InReferenceCanvas(frame);
                var graphics = frame.GetComponentsInChildren<Graphic>(true)
                    .Where(g => g.transform != frame && g.GetComponentsInParent<Transform>(true).All(t => t.name != "IconTemplate")).ToArray();
                Assert.IsNotEmpty(graphics);
                var rects = graphics.Select(g => RestaurantSceneTests.InReferenceCanvas((RectTransform)g.transform)).ToArray();
                var box = Rect.MinMaxRect(rects.Min(r => r.xMin), rects.Min(r => r.yMin), rects.Max(r => r.xMax), rects.Max(r => r.yMax));
                foreach (var (aspectName, aspect) in new[] { ("16:9", 16f / 9f), ("16:10", 1.6f), ("20:9", 20f / 9f), ("4:3", 4f / 3f) })
                {
                    var height = HudScale.ReferenceHeight(aspect);
                    var width = height * aspect;
                    var available = height - ((RectTransform)frame.parent).offsetMin.y; // Total: không chừa thanh dưới
                    var scale = FitWidthScale.ScaleFor(width, available, fit.DesignHeight, fit.FrameWidth);
                    var centerX = FitWidthScale.OffsetFor(width, scale, fit.FrameWidth) + scale * (box.center.x - frameRect.xMin);
                    var centerDown = -FitWidthScale.VerticalOffsetFor(available, scale, fit.DesignHeight) + scale * (frameRect.yMax - box.center.y);
                    Assert.AreEqual(width / 2f, centerX, 40f, $"{aspectName}: {frameName} content is off-center horizontally");
                    Assert.AreEqual(available / 2f, centerDown, 40f, $"{aspectName}: {frameName} content is off-center vertically");
                }
            });
    }
}