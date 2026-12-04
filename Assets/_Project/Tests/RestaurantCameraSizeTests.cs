using BunDauPeo.Restaurant;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Cỡ camera mặc định theo tỉ lệ màn (spec UI đợt 2, Việc 3). Màn tham chiếu 1080 cao; thanh nav chiếm từ y = 960 xuống đáy.
    public class RestaurantCameraSizeTests
    {
        private static readonly (string name, float aspect, float size)[] Cases =
        {
            ("4:3", 4f / 3f, 3.9f), ("16:10", 16f / 10f, 3.3f), ("16:9", 16f / 9f, 3.3f), ("20:9", 20f / 9f, 3.3f),
        };

        private static RestaurantConfig Config() => RestaurantTestData.Config();

        [Test]
        public void DefaultSize_FitsFloorWidthButNeverBelowMin()
        {
            var config = Config();
            foreach (var (name, aspect, size) in Cases)
                Assert.AreEqual(size, RestaurantCamera.DefaultSize(aspect, config), 1e-4f, name);
        }

        [Test]
        public void FloorStaysOnScreen_AndAboveNav_AtDefaultSize()
        {
            var config = Config();
            var floor = GridMath.FloorBounds;
            foreach (var (name, aspect, _) in Cases)
            {
                var size = RestaurantCamera.DefaultSize(aspect, config);
                var pixelsPerUnit = 540f / size;
                var halfWidth = 540f * aspect;
                Assert.LessOrEqual((floor.xMax - RestaurantCamera.Home.x) * pixelsPerUnit, halfWidth + 1f, $"{name}: right corner");
                Assert.LessOrEqual((RestaurantCamera.Home.x - floor.xMin) * pixelsPerUnit, halfWidth + 1f, $"{name}: left corner");
                var bottomFromTop = 540f + (RestaurantCamera.Home.y - floor.yMin) * pixelsPerUnit;
                Assert.Less(bottomFromTop, 960f, $"{name}: floor bottom must clear the nav bar");
            }
        }
    }
}
