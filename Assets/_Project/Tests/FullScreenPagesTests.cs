using System.Linq;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    // Mail, Nhiệm vụ, Shop (Gacha) che kín cả màn kể cả thanh dưới; thoát bằng nút Quay lại.
    public class FullScreenPagesTests
    {
        private sealed class FullPage : IHubFullScreen
        {
            public bool Open;
            public bool IsOpen => Open;
            public void Close() => Open = false;
        }

        [Test]
        public void CoversBar_OnlyForOpenFullScreenPage()
        {
            var full = new FullPage();
            var plain = new FakeHubPage { Open = true };
            Assert.IsFalse(HubNav.CoversBar(new IHubPage[] { plain, full }), "closed full-screen page does not cover");
            Assert.IsFalse(HubNav.CoversBar(new IHubPage[] { plain }), "plain page keeps the bar");
            full.Open = true;
            Assert.IsTrue(HubNav.CoversBar(new IHubPage[] { plain, full }));
        }

        [TestCase(HubTab.Gacha, false, false, true)]
        [TestCase(HubTab.Gacha, true, false, false)]
        [TestCase(HubTab.Restaurant, false, false, false)]
        [TestCase(HubTab.Characters, false, false, false)]
        [TestCase(HubTab.Restaurant, false, true, true)]
        public void NavBarCovered_GachaTabOrFullScreenPage(HubTab tab, bool menuOpen, bool fullPageOpen, bool expected) =>
            Assert.AreEqual(expected, HubNav.NavBarCovered(tab, menuOpen, fullPageOpen));

        [TestCase("MissionsPageRoot")]
        [TestCase("MailPageRoot")]
        public void Page_BoxCoversWholeScreen_AndPageIsFullScreen(string rootName) =>
            LobbySceneTests.WithLobby(scene =>
            {
                var root = LobbySceneTests.Named(scene, rootName);
                var box = (RectTransform)root.Find("Box");
                Assert.AreEqual(new Rect(0, 0, 1920, 1080), RestaurantSceneTests.InReferenceCanvas(box), $"{rootName} box reaches the screen bottom");
                var page = root.GetComponentInParent<Canvas>().GetComponentsInChildren<MonoBehaviour>(true).OfType<IHubFullScreen>().ToArray();
                Assert.IsTrue(page.Length >= 2, "Missions and Mail pages implement IHubFullScreen");
            });

        // Rect của `rt` trong toạ độ cục bộ của `root` (đơn vị màn hình, đã tính co của FitWidthScale).
        private static Rect LocalIn(Transform root, RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            var min = root.InverseTransformPoint(c[0]);
            var max = root.InverseTransformPoint(c[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        // Đặt trang ở cỡ (w,h) rồi ép FitWidthScale chạy lại (EditMode không gọi OnRectTransformDimensionsChange).
        private static void Resize(Transform root, int w, int h)
        {
            var rect = (RectTransform)root;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(w, h);
            var fit = root.GetComponentInChildren<FitWidthScale>(true);
            typeof(FitWidthScale).GetMethod("Apply", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(fit, null);
            Canvas.ForceUpdateCanvases();
        }

        [TestCase(1920, 1080)]
        [TestCase(1920, 1200)]
        [TestCase(1440, 1080)]
        [TestCase(2400, 1080)]
        public void Missions_ScrollFillsDownToFooter_AtEveryAspect(int w, int h) =>
            LobbySceneTests.WithLobby(scene =>
            {
                var root = LobbySceneTests.Named(scene, "MissionsPageRoot");
                Resize(root, w, h);
                var s = Mathf.Min(1f, w / 1920f);
                var frame = LocalIn(root, (RectTransform)root.Find("Box/Frame"));
                var scroll = LocalIn(root, (RectTransform)root.Find("Box/Frame/ScrollView"));
                var footer = LocalIn(root, (RectTransform)root.Find("Box/Frame/MissionFooter_PH_1500x80"));
                var claim = LocalIn(root, (RectTransform)root.Find("Box/Frame/MissionClaimAll_PH_380x100"));
                Assert.AreEqual(0f, frame.yMin, 0.5f, "frame reaches the screen bottom");
                var gap = scroll.yMin - Mathf.Max(footer.yMax, claim.yMax);
                Assert.AreEqual(140f * s, gap, 0.5f, "same design gap above the footer, scroll fills the rest");
                if (w == 1920 && h == 1080) Assert.AreEqual(615f, scroll.height, 0.5f, "16:9 unchanged");
            });

        [TestCase(1920, 1080)]
        [TestCase(1920, 1200)]
        [TestCase(1440, 1080)]
        [TestCase(2400, 1080)]
        public void Mail_ListAndDetailFillDown_ButtonsStayInside(int w, int h) =>
            LobbySceneTests.WithLobby(scene =>
            {
                var root = LobbySceneTests.Named(scene, "MailPageRoot");
                Resize(root, w, h);
                var s = Mathf.Min(1f, w / 1920f);
                var list = LocalIn(root, (RectTransform)root.Find("Box/Frame/MailList_PH_620x720"));
                var detail = LocalIn(root, (RectTransform)root.Find("Box/Frame/MailDetail_PH_1100x720"));
                var scroll = LocalIn(root, (RectTransform)root.Find("Box/Frame/MailList_PH_620x720/ScrollView"));
                var count = LocalIn(root, (RectTransform)root.Find("Box/Frame/MailList_PH_620x720/CountText"));
                Assert.AreEqual(230f * s, list.yMin, 0.5f, "list ends one design margin above the bottom");
                Assert.AreEqual(list.yMin, detail.yMin, 0.5f, "detail matches list");
                Assert.GreaterOrEqual(scroll.yMin, count.yMax - 0.5f, "scroll does not overlap the count");
                foreach (var name in new[] { "MailClaimAll_PH_280x80", "MailDeleteRead_PH_280x80" })
                {
                    var button = LocalIn(root, (RectTransform)root.Find($"Box/Frame/MailList_PH_620x720/{name}"));
                    Assert.GreaterOrEqual(button.yMin, list.yMin - 0.5f, name);
                    Assert.LessOrEqual(button.yMax, count.yMin + 0.5f, $"{name} below the count");
                }
                if (w == 1920 && h == 1080) Assert.AreEqual(720f, list.height, 0.5f, "16:9 unchanged");
            });

        [Test]
        public void GachaPanel_HasBackButton_ClearOfScreenEdge() =>
            LobbySceneTests.WithLobby(scene =>
            {
                var back = LobbySceneTests.In<Button>(scene, "GachaPanel_PH_1920x1080").Single(b => b.name == "GachaBackButton");
                var rect = RestaurantSceneTests.InReferenceCanvas((RectTransform)back.transform);
                Assert.GreaterOrEqual(rect.xMin, 0f);
                Assert.GreaterOrEqual(rect.yMin, 0f);
            });
    }
}
