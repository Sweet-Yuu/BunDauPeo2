using BunDauPeo.UI;
using NUnit.Framework;

namespace BunDauPeo.Tests
{
    // Popup "Cốt truyện mới!" chỉ hiện khi đang xem quán và không popup nào khác mở (nhất là Kết quả mini game): bảng chân trị của luật chặn.
    public class StoryUnlockPresenterTests
    {
        [Test]
        public void Free_OnlyWhenWatchingAndNothingElseIsOpen() =>
            Assert.IsFalse(StoryUnlockPresenter.Blocked(watching: true, eventOpen: false, introOpen: false, playerOpen: false, popupOpen: false));

        [TestCase(false, false, false, false, false, TestName = "not watching (result popup, mini game, another page)")]
        [TestCase(true, true, false, false, false, TestName = "event popup open")]
        [TestCase(true, false, true, false, false, TestName = "intro popup open")]
        [TestCase(true, false, false, true, false, TestName = "story player open")]
        [TestCase(true, false, false, false, true, TestName = "unlock popup already open")]
        public void Blocked_WhenAnythingElseIsOpen(bool watching, bool eventOpen, bool introOpen, bool playerOpen, bool popupOpen) =>
            Assert.IsTrue(StoryUnlockPresenter.Blocked(watching, eventOpen, introOpen, playerOpen, popupOpen));
    }
}
