using BunDauPeo.Restaurant;
using BunDauPeo.UI;
using NUnit.Framework;
using UnityEngine;

namespace BunDauPeo.Tests
{
    // Cỡ camera mặc định ở 16:9 (luật 2026-12-09: chỉ kiểm 16:9). Quán = sàn + phòng bếp ngoài + sân chữ L (spec Thiết kế lại quán 5.6.1); khung tham chiếu 1080 cao, thanh nav chiếm từ y = 960 xuống đáy.
    public class RestaurantCameraSizeTests
    {
        private const float Aspect = 16f / 9f;

        private static RestaurantConfig Config() => RestaurantTestData.Config();

        [Test]
        public void DefaultSize_FitsFloorHeightAndWidth_NeverBelowMin()
        {
            var config = Config();
            var floor = GridMath.RestaurantBounds;
            var size = RestaurantCamera.DefaultSize(Aspect, config);
            Assert.GreaterOrEqual(size, config.MinCameraSize);
            Assert.GreaterOrEqual(size * Aspect, floor.width / 2f, "đủ rộng cho nửa sàn");
            Assert.AreEqual((floor.height + RestaurantCamera.ContentBelowFloor + RestaurantCamera.ContentAboveFloor) / 1.73f, size, 1e-4f, "10×10 ở 16:9 bị chiều cao quyết định");
        }

        [Test]
        public void FloorStaysOnScreen_AboveNav_AndQueueVisible_At16x9([Values(8, 10, 12, 16)] int floorSize, [Values(2, 6)] int yardDepth)
        {
            var config = Config();
            var floor = GridMath.RestaurantBoundsFor(floorSize, yardDepth);
            var home = RestaurantCamera.HomeFor(floorSize, yardDepth);
            var size = RestaurantCamera.DefaultSize(Aspect, config, floorSize, yardDepth);
            var pixelsPerUnit = 540f / size;
            var halfWidth = 540f * Aspect;
            Assert.LessOrEqual((floor.xMax - home.x) * pixelsPerUnit, halfWidth + 1f, "right corner");
            Assert.LessOrEqual((home.x - floor.xMin) * pixelsPerUnit, halfWidth + 1f, "left corner");
            var bottomFromTop = 540f + (home.y - floor.yMin) * pixelsPerUnit;
            Assert.Less(bottomFromTop, 960f, "floor bottom must clear the nav bar");
            // Hàng chờ trước cổng (đỉnh nội dung phía trên sàn) vẫn trong màn.
            var topFromTop = 540f - (floor.yMax + RestaurantCamera.ContentAboveFloor - home.y) * pixelsPerUnit;
            Assert.Greater(topFromTop, 0f, "queue above the gate must stay on screen");
        }
    }
}
