using BunDauPeo.Restaurant;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Cỡ camera mặc định theo tỉ lệ màn (spec UI đợt 2, Việc 3), sàn bình hành rộng ≈2,5× cao (spec Thiết kế lại quán 5.5). Màn tham chiếu 1080 cao; thanh nav chiếm từ y = 960 xuống đáy.
    public class RestaurantCameraSizeTests
    {
        private static readonly (string name, float aspect, float size)[] Cases =
        {
            ("4:3", 4f / 3f, 4.8375f), ("16:10", 16f / 10f, 4.05f), ("16:9", 16f / 9f, 4.05f), ("20:9", 20f / 9f, 4.05f),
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
        public void FloorStaysOnScreen_AndAboveNav_AtDefaultSize([Values(8, 10, 12, 16)] int floorSize)
        {
            var config = Config();
            var floor = GridMath.FloorBoundsFor(floorSize);
            var home = RestaurantCamera.HomeFor(floorSize);
            foreach (var (name, aspect, _) in Cases)
            {
                var size = RestaurantCamera.DefaultSize(aspect, config, floorSize);
                var pixelsPerUnit = 540f / size;
                var halfWidth = 540f * aspect;
                Assert.LessOrEqual((floor.xMax - home.x) * pixelsPerUnit, halfWidth + 1f, $"{name}: right corner");
                Assert.LessOrEqual((home.x - floor.xMin) * pixelsPerUnit, halfWidth + 1f, $"{name}: left corner");
                var bottomFromTop = 540f + (home.y - floor.yMin) * pixelsPerUnit;
                Assert.Less(bottomFromTop, 960f, $"{name}: floor bottom must clear the nav bar");
            }
        }
    }
}
