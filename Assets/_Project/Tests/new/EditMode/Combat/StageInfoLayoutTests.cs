using System.Collections.Generic;
using System.Linq;
using BunDauPeo.Combat;
using BunDauPeo.Core;
using BunDauPeo.EditorTools;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace BunDauPeo.Tests
{
    // Bố cục StageInfo (user chốt 2026-12-17): chữ/nút không đè nhau ở 16:9 và màn rộng; số dưới ô thưởng không đè nhau ở VI và EN.
    public class StageInfoLayoutTests
    {
        [TearDown]
        public void TearDown() => GameLanguage.Current = Language.Vi;

        // Hộp cỡ cố định ở giữa màn nên mọi tỉ lệ giống nhau.
        [Test]
        public void StageInfo_TextAndButtons_NoOverlap_InsideBox()
        {
            RestaurantSceneTests.WithScene(ProjectSetup.RestaurantScenePath, scene =>
            {
                var info = RestaurantSceneTests.All<RectTransform>(scene).Single(t => t.name == "StageInfoPopup_PH_1500x840");
                var area = RestaurantSceneTests.InReferenceCanvas(info);
                // Nền của hộp căng kín, không tính.
                var rects = info.Cast<RectTransform>().Where(c => c.anchorMin == c.anchorMax).Select(c => (c.name, Rect: RestaurantSceneTests.InReferenceCanvas(c))).ToArray();
                Assert.GreaterOrEqual(rects.Length, 12);
                foreach (var (name, rect) in rects)
                    Assert.IsTrue(rect.xMin >= area.xMin && rect.xMax <= area.xMax && rect.yMin >= area.yMin && rect.yMax <= area.yMax, $"{name} {rect} ra ngoài hộp {area}");
                for (var i = 0; i < rects.Length; i++)
                for (var j = i + 1; j < rects.Length; j++)
                    Assert.IsFalse(rects[i].Rect.Overlaps(rects[j].Rect), $"{rects[i].name} {rects[i].Rect} đè {rects[j].name} {rects[j].Rect}");
            });
        }
    }
}
