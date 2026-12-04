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
