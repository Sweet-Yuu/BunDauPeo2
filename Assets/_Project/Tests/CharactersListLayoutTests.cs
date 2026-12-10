using System.Linq;
using BunDauPeo.EditorTools;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BunDauPeo.Tests
{
    // Spec UI đợt 2 Việc 4: danh sách nhân vật đúng 4 thẻ một hàng, lưới 4×3, hàng nào cũng kín tới mép phải.
    public class CharactersListLayoutTests
    {
        private static readonly (string Name, float Aspect)[] FourAspects = { ("16:10", 1.6f), ("16:9", 16f / 9f), ("20:9", 20f / 9f), ("4:3", 4f / 3f) };

        private static RectTransform InPanel(Scene scene, string name) =>
            LobbySceneTests.In<RectTransform>(scene, LobbySceneTests.CharactersPanel).Single(r => r.name == name);

        [Test]
        public void CardGrid_FourColumnsThreeRows_FillsEachRow_AtFourAspects() =>
            RestaurantSceneTests.WithScene(ProjectSetup.RestaurantScenePath, scene =>
            {
                var frameTransform = InPanel(scene, "CharactersListFrame");
                var frame = RestaurantSceneTests.InReferenceCanvas(frameTransform);
                var fit = frameTransform.parent.GetComponent<FitWidthScale>();
                var cards = Enumerable.Range(0, 12).Select(i => RestaurantSceneTests.InReferenceCanvas(InPanel(scene, "CharacterCard" + i))).ToArray();

                for (var i = 0; i < 12; i++)
                {
                    Assert.AreEqual(cards[i / 4 * 4].yMax, cards[i].yMax, 0.5f, $"card {i} shares the row's y");
                    Assert.AreEqual(230f, cards[i].height, 0.5f, $"card {i} height");
                    if (i % 4 != 0) Assert.AreEqual(24f, cards[i].xMin - cards[i - 1].xMax, 0.5f, $"card {i} gap to the left card");
                    if (i >= 4) Assert.Less(cards[i].yMax, cards[i - 4].yMin + 0.5f, $"card {i} sits below the row above");
                }
                Assert.AreEqual(frame.xMin + 40f, cards[0].xMin, 0.5f, "row starts at the left margin");
                Assert.AreEqual(frame.xMax - 40f, cards[3].xMax, 1f, "last card of a row touches the right edge");
                Assert.AreEqual(cards[3].xMax, cards[11].xMax, 0.5f, "every row ends at the same x");

                foreach (var (aspectName, aspect) in FourAspects)
                {
                    var height = HudScale.ReferenceHeight(aspect);
                    var width = height * aspect;
                    var available = height - HubNav.BarHeight;
                    var scale = FitWidthScale.ScaleFor(width, available, fit.DesignHeight);
                    var offset = FitWidthScale.OffsetFor(width, scale);
                    foreach (var r in cards)
                    {
                        Assert.GreaterOrEqual(offset + scale * (r.xMin - frame.xMin), -0.5f, $"{aspectName}: card runs off the left");
                        Assert.LessOrEqual(offset + scale * (r.xMax - frame.xMin), width + 0.5f, $"{aspectName}: card runs off the right");
                        Assert.LessOrEqual(scale * (frame.yMax - r.yMin), available + 0.5f, $"{aspectName}: card runs under the nav bar");
                    }
                }
            });
    }
}
