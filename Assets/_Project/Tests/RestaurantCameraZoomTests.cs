using BunDauPeo.UI;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Lăn chuột/chụm ngón chỉ zoom quán khi không có trang hay popup mở và con trỏ không nằm trên UI.
    public class RestaurantCameraZoomTests
    {
        [TestCase(false, false, true)]
        [TestCase(true, false, false)]
        [TestCase(false, true, false)]
        [TestCase(true, true, false)]
        public void ZoomAllowed_OnlyWhenNoPageAndPointerNotOverUi(bool pageOpen, bool overUi, bool expected) =>
            Assert.AreEqual(expected, RestaurantCamera.ZoomAllowed(pageOpen, overUi));
    }
}
